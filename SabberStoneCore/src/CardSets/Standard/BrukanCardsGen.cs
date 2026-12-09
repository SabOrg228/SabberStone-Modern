// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BrukanCardsGen
	{
		private const GameTag AutoCastDrawsLeft = (GameTag)115001;
		private static readonly Lazy<Card[]> Minis = new Lazy<Card[]>(() =>
			Cards.All.Where(card => card[GameTag.MINI] > 0 && card.Implemented).ToArray());

		internal static int NatureSpellDamage(Spell spell)
		{
			if (spell.Card[GameTag.SPELL_SCHOOL] != CardEventCounters.NatureSpellSchool)
				return 0;

			// A simultaneous hit such as Tidal Wave uses the board before deaths are processed.
			return 3 * spell.Controller.BoardZone.Count(minion =>
				minion.Card.Id == "BAR_048" && !minion.IsSilenced && !minion.Untouchable);
		}

		internal static bool CastDrawnSpell(Controller controller, IPlayable drawn)
		{
			if (!(drawn is Spell spell))
				return false;

			bool pending = controller[AutoCastDrawsLeft] > 0;
			bool marked = spell.NativeTags.TryGetValue(GameTag.CASTSWHENDRAWN, out int castOnDraw) && castOnDraw > 0;
			if (!pending && !marked)
				return false;

			if (pending)
				controller[AutoCastDrawsLeft]--;

			// Intrinsic Casts When Drawn effects have their own topdeck tasks.
			if (spell.Power?.TopdeckTask != null)
				return false;

			spell.NativeTags.Remove(GameTag.CASTSWHENDRAWN);
			controller.HandZone.Remove(spell);
			new CastRandomSpellTask().Process(controller.Game, controller, spell, spell);
			Generic.Draw(controller);
			return true;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["AV_143"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, new SelfCondition(p => p[Character.HonorablyKilled] == 0)),
					new FlagTask(true, new SummonTask("AV_143", SummonSide.DEATHRATTLE)))
			});
			cards["BAR_048"] = new CardDef();
			cards["GDB_343"] = new CardDef();

			cards["TOY_906"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						Card[] pool = Minis.Value;
						for (int i = 0; i < 2 && !controller.HandZone.IsFull; i++)
						{
							game.OnRandomHappened(true);
							GoldwingMinionsCardsGen.AddToHand(controller, source, pool[game.Random.Next(pool.Length)]);
						}
					})
				}
			});

			cards["SW_447"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) => controller[AutoCastDrawsLeft] += 3)
			});
			cards["VAC_443"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) => controller[AutoCastDrawsLeft]++)
			});
			cards["TTN_845"] = new CardDef(new Power
			{
				PowerTask = GoldwingMinionsCardsGen.Discover(card => card.Type == CardType.SPELL && card.Cost <= 3,
					afterPick: new CustomTask((game, controller, source, picked, stack) =>
					{
						for (int i = 0; i < 2 && !controller.DeckZone.IsFull; i++)
						{
							IPlayable copy = Entity.FromCard(controller, picked.Card, new EntityData
							{
								{ GameTag.CREATOR, source.Id },
								{ GameTag.DISPLAYED_CREATOR, source.Id },
								{ GameTag.CASTSWHENDRAWN, 1 }
							});
							Generic.ShuffleIntoDeck(controller, source, copy);
						}
					}))
			});
		}
	}
}
