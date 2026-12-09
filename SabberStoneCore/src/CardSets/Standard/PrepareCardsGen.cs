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
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// the nine Prepare cards of Escape from Violet Hold. The Prepare action itself is
	/// <see cref="PrepareMechanics"/>; the cards carry only their Battlecry / spell / trigger.
	/// </summary>
	internal static class PrepareCardsGen
	{
		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static bool IsSpellPlayed(Card card) => card.Type == CardType.SPELL;

		/// <summary>Spells played by the controller this turn other than <paramref name="source"/>.</summary>
		private static int OtherSpellsThisTurn(Game g, Controller c, IEntity source) =>
			c.PlayHistory.Count(e => e.Turn == g.Turn && e.SourceCard.Type == CardType.SPELL && e.SourceId != source.Id);

		/// <summary>Summons a random 8-Cost minion of the format pool (implemented ones only).</summary>
		private static void SummonEightCost(Game g, Controller c, IEntity source)
		{
			if (c.BoardZone.IsFull) return;
			Card card = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 8 && p.Implemented);
			if (card == null) return;
			EventMetaData saved = g.CurrentEventData;
			Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(c, card), -1, source);
			g.CurrentEventData = saved;
		}

		/// <summary>Every enemy minion attacks the source (a minion that can't attack doesn't).</summary>
		private static void ForceEnemyAttacks(Game g, Controller c, IEntity source)
		{
			if (!(source is ICharacter attacker)) return;
			EventMetaData saved = g.CurrentEventData;
			try
			{
				foreach (Minion enemy in c.Opponent.BoardZone.GetAll().ToList())
				{
					if (attacker.ToBeDestroyed || attacker.Health <= 0) break;
					if (enemy.ToBeDestroyed || enemy.IsFrozen || enemy.CantAttack || enemy.Zone?.Type != Zone.PLAY) continue;
					Generic.AttackBlock.Invoke(c.Opponent, enemy, attacker, true, false);
				}
			}
			finally
			{
				// Forced attacks run inside the play event; PlayMinion needs its event data back.
				g.CurrentEventData = saved;
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_718] Black Market Auctioneer - Prepare. Whenever you cast a spell, draw a card.
			cards["JAIL_718"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new DrawTask(1)
				}
			});

			// [JAIL_321] Tricksy Improviser - Prepare. Battlecry: If you've cast a spell this turn, cast two random Mage Secrets.
			// CastRandomSecret skips a full Secret zone and an empty pool; a second cast excludes the first.
			cards["JAIL_321"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE,
						new SelfCondition(me => me.Controller.CardsPlayedThisTurn.Any(IsSpellPlayed))),
					new FlagTask(true, new EnqueueTask(2, SpecificTask.CastRandomSecret(CardClass.MAGE))))
			});

			// [CAP_407] Wanted Poster - Discover a minion that costs (5) or more. Give it Prepare.
			// The mark is the entity's PREPARE tag (replay: tag 4354 = 1 on the chosen card).
			cards["CAP_407"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] choices = EmeraldDreamMechanics.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost >= 5);
					if (choices.Length == 0) return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked)
								picked[GameTag.PREPARE] = 1;
						}));
				})
			});

			// [JAIL_435] Rampaging Hound - Prepare. Battlecry: Force all enemy minions to attack this.
			cards["JAIL_435"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ForceEnemyAttacks(g, c, s))
			});

			// [JAIL_444] Sawbones - Prepare. Battlecry: Destroy all your other minions. Draw a card and refresh a Mana for each one destroyed.
			// replay order: mark, draw N, refresh N, then the deaths resolve.
			cards["JAIL_444"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> others = c.BoardZone.GetAll().Where(m => m != s && !(m is Location) && !m.ToBeDestroyed).ToList();
					foreach (Minion m in others)
						m.Destroy();
					for (int i = 0; i < others.Count; i++)
						Generic.Draw(c);
					c.UsedMana = Math.Max(0, c.UsedMana - others.Count);
				})
			});

			// [JAIL_453] Jailbird - Taunt. When you Prepare while holding this, reduce its Cost by the same amount.
			// The reduction is made by the Prepare action (PrepareMechanics.PrepareCard).
			cards["JAIL_453"] = new CardDef();

			// [JAIL_735] Code Violet - Prepare. Summon an 8-Cost minion. If you've cast 3 other spells this turn, do it again.
			cards["JAIL_735"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					SummonEightCost(g, c, s);
					if (OtherSpellsThisTurn(g, c, s) >= 3)
						SummonEightCost(g, c, s);
				})
			});

			// [JAIL_913] Hold Them Off! - Prepare. Give a minion +5/+5 and Lifesteal.
			cards["JAIL_913"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("JAIL_913e", EntityType.TARGET)
			});
			cards["JAIL_913e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(5), Effects.Health_N(5), Effects.Lifesteal)
			});

			// [JAIL_998] Defias Smuggler - Prepare. Battlecry: Give a friendly minion +2 Attack and Rush.
			cards["JAIL_998"] = new CardDef(FriendlyMinionIfAvailable, new Power
			{
				PowerTask = new AddEnchantmentTask("JAIL_998e", EntityType.TARGET)
			});
			cards["JAIL_998e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Rush)
			});
		}
	}
}
