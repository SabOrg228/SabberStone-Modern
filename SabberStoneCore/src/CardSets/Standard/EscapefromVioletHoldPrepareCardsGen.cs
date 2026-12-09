// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>the Prepare cards of Escape from Violet Hold.</summary>
	internal static class EscapefromVioletHoldPrepareCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyDeathrattle = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 },
			{ PlayReq.REQ_TARGET_WITH_DEATHRATTLE, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_912] Soothsayer - Prepare, Taunt. Deathrattle: Restore 6 Health to your hero. Summon a random 6-Cost minion.
			cards["JAIL_912"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new HealTask(6, EntityType.HERO),
					new CustomTask((g, c, s, t, st) =>
						M85.Summon(g, c, s, M85.RandomMinionOfCost(g, 6))))
			});

			// [JAIL_326] Judgment - Prepare. Choose a friendly minion. Set all minions' stats equal to that minion's.
			cards["JAIL_326"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					int attack = target.AttackDamage;
					int health = target.Health;
					foreach (Minion m in M74.Row(c).Concat(M74.Row(c.Opponent)).ToList())
					{
						// Set stats: the new Health is the current Health, damage does not carry over.
						m.Damage = 0;
						Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_326e"), (IPlayable)s, m, attack, health);
					}
				})
			});
			cards["JAIL_326e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(0)) { UseScriptTag = true } });

			// [JAIL_457] Hijacked Securitybot - Prepare. Battlecry: Give your other minions +1/+1.
			cards["JAIL_457"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Where(m => m != s).ToList())
						M74.Enchant(g, s, m, "JAIL_457e");
				})
			});
			cards["JAIL_457e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [JAIL_906] Moragg - Prepare. Deathrattle: Summon a random Demon from your deck. Give it "Deathrattle: Summon Moragg."
			cards["JAIL_906"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable demon = M74.RandomOf(g, c.DeckZone.Where(p =>
						p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DEMON)).ToList());
					if (demon == null)
						return;
					c.DeckZone.Remove(demon);
					Minion summoned = M85.Summon(g, c, s, demon.Card);
					if (summoned != null)
						M74.Enchant(g, s, summoned, "JAIL_906e");
				})
			});
			cards["JAIL_906e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("JAIL_906") });

			// [JAIL_395] Sewer Swimmer - Prepare. Battlecry: Trigger a friendly minion's Deathrattle.
			cards["JAIL_395"] = new CardDef(FriendlyDeathrattle, new Power
			{
				PowerTask = new ActivateDeathrattleTask(EntityType.TARGET)
			});

			// [JAIL_407] Vanessa the Ringleader - Prepare. After you play a card, get a random Battlecry minion. It costs (2) less.
			cards["JAIL_407"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Card card = GoldwingMinionsCardsGen.RandomCard(g, p =>
							p.Type == CardType.MINION && p[GameTag.BATTLECRY] > 0);
						if (card == null)
							return;
						GoldwingMinionsCardsGen.AddToHand(c, s, card);
						M85.ReduceCost(g, s, c.HandZone.LastOrDefault(), 2);
					})
				}
			});

			// [JAIL_721] Tras'tath, Soul Parasite - Prepare, Rush. After you summon a Demon, gain its stats.
			cards["JAIL_721"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Minion demon) || demon == s || !demon.Card.IsRace(Race.DEMON))
							return;
						Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_721e"), (IPlayable)s, s,
							demon.AttackDamage, demon.Health);
					})
				}
			});
			cards["JAIL_721e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });
		}
	}
}
