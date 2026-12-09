// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SummonCardsGen
	{
		private const int Nature = 4;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		/// <summary>A minion summoned to the right; null when there is no room or it did not stay.</summary>
		private static Minion SummonMinion(Game g, Controller c, IEntity source, Card card)
		{
			if (card == null || c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, card, new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion.Zone?.Type == Zone.PLAY ? minion : null;
		}

		/// <summary>Summons <paramref name="amount"/> random <paramref name="cost"/>-Cost minions from the native pool.</summary>
		private static ISimpleTask SummonRandom(int cost, int amount, bool deathrattle = false) =>
			new CustomTask((g, c, s, t, st) =>
			{
				for (int i = 0; i < amount; i++)
					M63.Summon(g, c, s, M63.RandomCard(g, p =>
						p.Type == CardType.MINION && p.Cost == cost && (!deathrattle || p.Deathrattle)));
			});

		/// <summary>A random dead friendly minion matching <paramref name="filter"/> comes back (null when none).</summary>
		internal static Minion Resurrect(Game g, Controller c, IEntity source, System.Func<IPlayable, bool> filter)
		{
			IPlayable pick = M74.RandomOf(g, c.GraveyardZone.Where(p =>
				p is Minion && !(p is Location) && SelfCondition.IsDead.Eval(p) && filter(p)).ToList());
			return pick == null ? null : SummonMinion(g, c, source, pick.Card);
		}

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BAR_330] Tuskpiercer - Deathrattle: Draw a Deathrattle minion.
			cards["BAR_330"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.Deathrattle))
			});

			// [CATA_471] Talanji's Last Stand - Give your minions "Deathrattle: Summon a random 4-Cost minion."
			cards["CATA_471"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c))
						M74.Enchant(g, s, m, "CATA_471e");
				})
			});
			cards["CATA_471e"] = new CardDef(new Power { DeathrattleTask = SummonRandom(4, 1) });

			// [CORE_TSC_650] Flipper Friends - Choose One - Summon a 6/6 Orca with Taunt; or six 1/1 Otters with Rush.
			cards["CORE_TSC_650"] = new CardDef(new[] { "TSC_650a", "TSC_650d" }, new Power());
			cards["TSC_650a"] = new CardDef(new Power { PowerTask = new SummonTask("TSC_650t", SummonSide.SPELL) });
			cards["TSC_650d"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(6, new SummonTask("TSC_650t4", SummonSide.SPELL))
			});
			cards["TSC_650t"] = new CardDef();
			cards["TSC_650t4"] = new CardDef();

			// [CORE_YOD_026] Fiendish Servant - Deathrattle: Give this minion's Attack to a random friendly minion.
			// The attack is read at death time; the gift is the scripted +N Attack enchantment of EDR_850p.
			cards["CORE_YOD_026"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int attack = ((Minion)s).AttackDamage;
					M74.Enchant(g, s, M74.RandomOf(g, M74.Row(c).Where(m => m != s && !m.IsDead && !m.ToBeDestroyed).ToList()),
						"EDR_850pe1", attack);
				})
			});

			// [DMF_100] Confection Cyclone - Battlecry: Add two 1/2 Sugar Elementals to your hand.
			cards["DMF_100"] = new CardDef(new Power { PowerTask = new AddCardTo("DMF_100t", EntityType.HAND, 2) });
			cards["DMF_100t"] = new CardDef();

			// [EDR_263] Grace of the Greatwolf - Choose One - Deal $4 damage to the enemy hero; or Summon two 3/2 Wolves with Rush.
			// The Wolf is EDR_850pe (Playful Pup, 3/2 Rush) of the Imbue snapshot.
			cards["EDR_263"] = new CardDef(new Power());
			cards["EDR_263a"] = new CardDef(new Power { PowerTask = new DamageTask(4, EntityType.OP_HERO, true) });
			cards["EDR_263b"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(2, new SummonTask("EDR_850pe", SummonSide.SPELL))
			});

			// [EDR_463] Twilight Influence - Choose One - Destroy a minion with 3 or less Attack; or Summon a random 2-Cost minion.
			cards["EDR_463"] = new CardDef(new Power());
			cards["EDR_463a"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_MAX_ATTACK, 3 }
			}, new Power { PowerTask = new DestroyTask(EntityType.TARGET) });
			cards["EDR_463b"] = new CardDef(new Power { PowerTask = SummonRandom(2, 1) });

			// [JAIL_876] Dig for Freedom - Give a friendly minion "Deathrattle: Summon two random 4-Cost minions."
			cards["JAIL_876"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("JAIL_876e", EntityType.TARGET)
			});
			cards["JAIL_876e"] = new CardDef(new Power { DeathrattleTask = SummonRandom(4, 2) });

			// [JAIL_878] Guard Dog - Deathrattle: Summon a random 1-Cost Deathrattle minion.
			cards["JAIL_878"] = new CardDef(new Power { DeathrattleTask = SummonRandom(1, 1, true) });

			// [MEND_042] Lifebloom - Restore #8 Health to all friendly characters. Summon two random 8-Cost minions.
			cards["MEND_042"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new HealTask(8, EntityType.FRIENDS), SummonRandom(8, 2))
			});

			// [MEND_802] Convalescence - Summon two Silver Hand Recruits with Divine Shield.
			cards["MEND_802"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						Minion recruit = SummonMinion(g, c, s, Cards.FromId("CS2_101t"));
						if (recruit != null)
							recruit.HasDivineShield = true;
					}
				})
			});

			// [ONY_004] Raid Boss Onyxia - Rush. Immune while you control a Whelp. Battlecry: Summon six 2/1 Whelps with Rush.
			cards["ONY_004"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(6, new SummonTask("ONY_001t", SummonSide.RIGHT)),
				Aura = new AdaptiveEffect(new SelfCondition(me => me.Controller.BoardZone.Any(m =>
					!m.IsDead && !m.ToBeDestroyed && m.Card.Name.Contains("Whelp"))), GameTag.IMMUNE)
			});

			// [REV_251] Sinrunner - Deathrattle: Destroy a random enemy minion.
			cards["REV_251"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new RandomTask(1, EntityType.OP_MINIONS),
					new DestroyTask(EntityType.STACK))
			});

			// [REV_318] Widowbloom Seedsman - Battlecry: Draw a Nature spell. Gain an empty Mana Crystal.
			cards["REV_318"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new CustomTask((g, c, s, t, st) =>
						M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == Nature)),
					new ManaCrystalEmptyTask(1))
			});

			// [RLK_211] Deal with a Devil - Summon two 3/3 Felfiends with Lifesteal. If your deck has no minions, summon two more.
			cards["RLK_211"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int amount = c.DeckZone.Any(p => p.Card.Type == CardType.MINION) ? 2 : 4;
					for (int i = 0; i < amount; i++)
						SummonMinion(g, c, s, Cards.FromId("RLK_211t"));
				})
			});
			cards["RLK_211t"] = new CardDef();

			// [RLK_531] Infantry Reanimator - Battlecry: Resurrect a friendly Undead. Give it Reborn.
			cards["RLK_531"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion back = Resurrect(g, c, s, p => p.Card.IsRace(Race.UNDEAD));
					if (back != null)
						back[GameTag.REBORN] = 1;
				})
			});

			// [RLK_812] Animate Dead - Resurrect a friendly minion that costs (3) or less.
			cards["RLK_812"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Resurrect(g, c, s, p => p.Card.Cost <= 3))
			});

			// [SCH_600] Demon Companion - Summon a random Demon Companion.
			cards["SCH_600"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					string[] companions = { "SCH_600t1", "SCH_600t2", "SCH_600t3" };
					string pick = M74.RandomOf(g, companions);
					SummonMinion(g, c, s, Cards.FromId(pick));
				})
			});
			cards["SCH_600t1"] = new CardDef();
			cards["SCH_600t2"] = new CardDef();
			// Kolek - Your other minions have +1 Attack.
			cards["SCH_600t3"] = new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "SCH_600t3e") });
			cards["SCH_600t3e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [TLC_622] City Defenses - Summon two 0/6 Security with Taunt. They gain +1 Attack when damaged.
			cards["TLC_622"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(2, new SummonTask("TLC_622t", SummonSide.SPELL))
			});
			cards["TLC_622t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new AddEnchantmentTask("TLC_622e", EntityType.SOURCE)
				}
			});
			cards["TLC_622e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [TLC_826] Story of Carnassa - Shuffle ten 1-Cost 3/2 Raptors into your deck with "Battlecry: Draw a card."
			// The Raptor is UNG_920t2 (Carnassa's Brood).
			cards["TLC_826"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 10; i++)
						Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, Cards.FromId("UNG_920t2")));
				})
			});

			// [VAC_943] Sacrificial Imp - Deathrattle: If it's your turn, summon a 6/6 Imp with Taunt.
			cards["VAC_943"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (g.CurrentPlayer == c)
						SummonMinion(g, c, s, Cards.FromId("VAC_943t"));
				})
			});
			cards["VAC_943t"] = new CardDef();

			// [WC_032] Seedcloud Buckler - Deathrattle: Give your minions Divine Shield.
			cards["WC_032"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c))
						m.HasDivineShield = true;
				})
			});

			// [WON_138] Shark Puncher - Deathrattle: Give a random friendly Pirate +2/+2.
			cards["WON_138"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M74.Enchant(g, s, M74.RandomOf(g, M74.Row(c).Where(m =>
						m != s && !m.IsDead && !m.ToBeDestroyed && m.Card.IsRace(Race.PIRATE)).ToList()), "WON_138e"))
			});
			cards["WON_138e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [WW_822] Dragon Golem - Taunt. Battlecry: Summon a copy of this for each Dragon in your hand.
			cards["WW_822"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int dragons = c.HandZone.Count(p => M74.IsMinionOf(p, Race.DRAGON));
					for (int i = 0; i < dragons; i++)
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				})
			});

			// [YOD_030] Licensed Adventurer - Battlecry: If you control a Quest, add a Coin to your hand.
			cards["YOD_030"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.SecretZone.Quest != null)
						M66.AddToHand(c, s, Cards.FromId("GAME_005"));
				})
			});
		}
	}
}
