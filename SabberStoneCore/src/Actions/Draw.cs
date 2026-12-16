#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System;
using SabberStoneCore.Model;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;

namespace SabberStoneCore.Actions
{
	public static partial class Generic
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
	{
		/// <summary>Draws one action may resolve; see <see cref="Game.DrawsThisAction"/>.</summary>
		internal const int MaxDrawsPerAction = 1000;

		// These tokens replace themselves after their topdeck effect. Other topdeck tasks
		// may already draw a card or leave the drawn minion in hand.
		private static bool DrawsReplacement(string id)
		{
			switch (id)
			{
				case "TIME_025t":
				case "MAW_005t":
				case "TTN_450t":
				case "TTN_450t2":
				case "TTN_450t3":
				case "VAC_933t":
				case "CAP_400t2t":
				case "SW_439t":
				case "SW_097t":
				case "DMF_514t":
				case "JAIL_386t":
				case "JAIL_443t":
				case "JAIL_879t":
				case "DAL_582t":
				case "DRG_320t":
				case "JAIL_881t":
				case "ONY_034t":
				case "SW_311t":
				case "ULD_286t":
					return true;
				default:
					return false;
			}
		}

		public static IPlayable DrawCard(Controller c, Card card)
		{
			return DrawCardBlock.Invoke(c, card);
		}

		public static IPlayable Draw(Controller c, IPlayable cardToDraw = null, IPlayable tradedCard = null)
		{
			return DrawInternal(c, cardToDraw, tradedCard);
		}

		public static Func<Controller, Card, IPlayable> DrawCardBlock
			=> delegate (Controller c, Card card)
			{
				IPlayable playable = Entity.FromCard(c, card);
				//c.NumCardsDrawnThisTurn++;
				AddHandPhase.Invoke(c, playable);
				return playable;
			};

		public static Func<Controller, IPlayable, IPlayable> DrawBlock
			=> delegate (Controller c, IPlayable cardToDraw)
			{
				return DrawInternal(c, cardToDraw, null);
			};

		private static IPlayable DrawInternal(Controller c, IPlayable cardToDraw, IPlayable tradedCard)
		{
			// Cap draws per action so TRL_541t cannot keep copying itself into the deck indefinitely.
			// Replace with a proper per-chain budget if a legitimate action ever needs more than this.
			if (++c.Game.DrawsThisAction > MaxDrawsPerAction)
			{
				c.Game.Log(LogLevel.WARNING, BlockType.PLAY, "Draw",
					!c.Game.Logging ? "" : $"More than {MaxDrawsPerAction} draws in one action: the draw chain is stopped.");
				return null;
			}

			if (c.Hero.ToBeDestroyed || c.Opponent.Hero.ToBeDestroyed ||
			    !PreDrawPhase.Invoke(cardToDraw?.Controller ?? c))
				return null;

			cardToDraw = cardToDraw ?? CardSets.Standard.AnomaliesCardsGen.FirstDraw(c);
			IPlayable playable = DrawPhase(c, cardToDraw, tradedCard);
			bool copySpell = CardSets.Standard.TitansClosingCardsGen.RecordSpellDraw(c, playable);
				//c.NumCardsToDraw--; 

				bool added = AddHandPhase.Invoke(c, playable);
				if (!added)
					CardSets.Standard.StartOfGameCardsGen.KeepOverdrawn(c, playable); // Godfrey
				CardSets.Standard.DeckMechanics.OnDrawn(c, playable); // Legion's Power, refill
				if (added)
				{
					// DrawTrigger vs TOPDECK ?? not sure which one is first

					Game game = c.Game;

					game.TaskQueue.StartEvent();
					game.TriggerManager.OnDrawTrigger(playable);
					game.ProcessTasks();
					game.TaskQueue.EndEvent();

					// A draw trigger (Transmogrifier) can replace the entity, including its type and topdeck effect.
					playable = game.IdEntityDic[playable.Id];
					if (playable.Zone != c.HandZone)
						return playable;
					if (copySpell)
						CardSets.Standard.TitansClosingCardsGen.CopyDrawnSpell(game, c, playable);
					if (playable.Zone != c.HandZone || CardSets.Standard.BrukanCardsGen.CastDrawnSpell(c, playable))
						return playable;
					ISimpleTask task = playable.Power?.TopdeckTask;
					if (task != null)
					{
						if (game.History)
						{
							// TODO: triggerkeyword: TOPDECK
							game.PowerHistory.Add(
								PowerHistoryBuilder.BlockStart(BlockType.TRIGGER, playable.Id, "", 0, 0));
						}

						// a Casts When Drawn spell leaves the hand; a minion with "When you draw this"
						// (Flame Leviathan, Sea Reaver, Aranasi Broodmother) stays in it.
						bool replace = DrawsReplacement(playable.Card.Id);
						if (playable.Card.Type == CardType.SPELL || replace)
							c.SetasideZone.Add(c.HandZone.Remove(playable));

						game.Log(LogLevel.INFO, BlockType.TRIGGER, "TOPDECK",
							!game.Logging ? "" : $"{playable}'s TOPDECK effect is activated.");

						task.Process(game, c, playable, null);
						// A when-drawn task can kill minions; resolve their deaths before the draw returns.
						game.DeathProcessingAndAuraUpdate();

						if (game.History)
							game.PowerHistory.Add(
								PowerHistoryBuilder.BlockEnd());
						if (replace)
							Draw(c);
					}
				}

			return playable;
		}

		private static Func<Controller, bool> PreDrawPhase
			=> delegate (Controller c)
			{
				// Casts When Drawn can request another draw before the outer action resolves lethal damage.
				if (c.Hero.ToBeDestroyed || c.Opponent.Hero.ToBeDestroyed)
					return false;
				CardSets.Standard.DeckMechanics.TopUpPortal(c); // Kil'jaeden's deck never runs out
				if (c.DeckZone.IsEmpty)
				{
					int fatigueDamage = c.Hero.Fatigue == 0 ? 1 : c.Hero.Fatigue + 1;
					DamageCharFunc(c.Hero, c.Hero, fatigueDamage, false);
					return false;
				}
				return true;
			};

		internal const GameTag DrawnOnTurn = (GameTag)90972;

		private static IPlayable DrawPhase(Controller c, IPlayable cardToDraw, IPlayable tradedCard = null)
		{
			Controller deckOwner = cardToDraw?.Controller ?? c;
			IPlayable playable = deckOwner.DeckZone.Draw(cardToDraw);
			if (playable != null)
				CardSets.Standard.CeaselessCardsGen.RecordDraw(c.Game);
			if (deckOwner != c)
				playable.Controller = c;

			// Trade inserts the source after the replacement is removed, so a full
			// deck never exceeds its capacity. This happens before AddHandPhase and
			// draw triggers can inspect the deck.
			if (tradedCard != null)
			{
				int insertPosition = c.Game.Random.Next(c.DeckZone.Count + 1);
				c.DeckZone.Add(tradedCard, insertPosition);
				tradedCard[GameTag.ZONE] = (int)Zone.DECK;
			}

			if (((Playable)playable).InfuseProgress > 0) playable[(GameTag)90021] = 1;

			c.Game.Log(LogLevel.INFO, BlockType.ACTION, "DrawPhase", !c.Game.Logging ? "" : $"{c.Name} draws {playable}");

			c.NumCardsDrawnThisTurn++;
			if (c.Game.Step != Step.BEGIN_DRAW)
				CardSets.Standard.ToyCardsGen.OnCardDrawn(c, playable);
			c.LastCardDrawn = playable.Id;
			playable[DrawnOnTurn] = c.Game.Turn;

			return playable;
		}

		public static IPlayable Draw(Controller c, int index)
		{
			if (c.Hero.ToBeDestroyed || c.Opponent.Hero.ToBeDestroyed)
				return null;
			IPlayable playable = c.DeckZone.Remove(index);
			bool copySpell = CardSets.Standard.TitansClosingCardsGen.RecordSpellDraw(c, playable);
			if (playable != null)
				CardSets.Standard.CeaselessCardsGen.RecordDraw(c.Game);
			if (((Playable)playable).InfuseProgress > 0) playable[(GameTag)90021] = 1;
			c.Game.Log(LogLevel.INFO, BlockType.ACTION, "DrawPhase", !c.Game.Logging ? "" : $"{c.Name} draws {playable}");

			c.NumCardsDrawnThisTurn++;
			if (c.Game.Step != Step.BEGIN_DRAW)
				CardSets.Standard.ToyCardsGen.OnCardDrawn(c, playable);
			c.LastCardDrawn = playable.Id;
			playable[DrawnOnTurn] = c.Game.Turn;

			bool added = AddHandPhase.Invoke(c, playable);
			if (!added)
				CardSets.Standard.StartOfGameCardsGen.KeepOverdrawn(c, playable); // Godfrey
			if (added)
			{
				// DrawTrigger vs TOPDECK ?? not sure which one is first

				Game game = c.Game;

				game.TaskQueue.StartEvent();
				game.TriggerManager.OnDrawTrigger(playable);
				game.ProcessTasks();
				game.TaskQueue.EndEvent();
				playable = game.IdEntityDic[playable.Id];
				if (playable.Zone != c.HandZone)
					return playable;
				if (copySpell)
					CardSets.Standard.TitansClosingCardsGen.CopyDrawnSpell(game, c, playable);
				if (playable.Zone != c.HandZone || CardSets.Standard.BrukanCardsGen.CastDrawnSpell(c, playable))
					return playable;
				ISimpleTask task = playable.Power?.TopdeckTask;
				if (task != null)
				{
					if (game.History)
					{
						// TODO: triggerkeyword: TOPDECK
						game.PowerHistory.Add(
							PowerHistoryBuilder.BlockStart(BlockType.TRIGGER, playable.Id, "", 0, 0));
					}

					// a Casts When Drawn spell leaves the hand; a minion with "When you draw this"
					// (Flame Leviathan, Sea Reaver, Aranasi Broodmother) stays in it.
					bool replace = DrawsReplacement(playable.Card.Id);
					if (playable.Card.Type == CardType.SPELL || replace)
						c.SetasideZone.Add(c.HandZone.Remove(playable));

					game.Log(LogLevel.INFO, BlockType.TRIGGER, "TOPDECK",
						!game.Logging ? "" : $"{playable}'s TOPDECK effect is activated.");

					task.Process(game, c, playable, null);
					// A when-drawn task can kill minions; resolve their deaths before the draw returns.
					game.DeathProcessingAndAuraUpdate();

					if (game.History)
						game.PowerHistory.Add(
							PowerHistoryBuilder.BlockEnd());
					if (replace)
						Draw(c);
				}
			}

			return playable;
		}
	}
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member
}
