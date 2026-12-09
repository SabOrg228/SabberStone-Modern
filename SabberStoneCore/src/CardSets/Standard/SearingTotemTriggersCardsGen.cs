// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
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
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Triggers, Deathrattles, weapons and cost.
	/// </summary>
	internal static class SearingTotemTriggersCardsGen
	{
		private static readonly string[] BasicTotems = { "CS2_050", "CS2_051", "CS2_052", "NEW1_009" };

		private static ISimpleTask DrawMinion(System.Func<IPlayable, bool> filter, string enchantment = null) =>
			new CustomTask((g, c, s, t, st) =>
			{
				IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && filter(p));
				if (enchantment != null && drawn != null && drawn.Zone == c.HandZone)
					M74.Enchant(g, s, drawn, enchantment);
			});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_613] Cryofrozen Champion - Deathrattle: Get a random Legendary minion. Reduce its Cost by (1).
			cards["TIME_613"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable got = RewindCardsGen.AddToHand(c, s, GoldwingMinionsCardsGen.RandomCard(g, p =>
						p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY));
					if (got != null)
						M74.Enchant(g, s, got, M74.ReduceCostOne);
				})
			});

			// [EDR_485] Rotheart Dryad - Deathrattle: Draw a minion that costs (7) or more.
			cards["EDR_485"] = new CardDef(new Power { DeathrattleTask = DrawMinion(p => p.Cost >= 7) });

			// [CORE_WC_042] Wailing Vapor - After you play an Elemental, gain +1 Attack.
			cards["CORE_WC_042"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.ELEMENTAL),
					SingleTask = new AddEnchantmentTask("WC_042e", EntityType.SOURCE)
				}
			});
			cards["WC_042e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [ETC_534] Holotechnician - After ANY minion takes exactly 1 damage, destroy it.
			cards["ETC_534"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.ALL_MINIONS,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventNumber == 1 && t is Minion m && !(m is Location) && !m.ToBeDestroyed)
							m.Destroy();
					})
				}
			});

			// [JAIL_460] Concealing Confection - Deathrattle: Get a random weapon.
			cards["JAIL_460"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => GoldwingMinionsCardsGen.AddToHand(c, s,
					GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.WEAPON)))
			});

			// [JAIL_872] Spider Rider - After your hero attacks, draw a card.
			cards["JAIL_872"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new DrawTask(1) }
			});

			// [REV_513] Chatty Bartender - At the end of your turn, if you control a Secret, deal 2 damage to all enemies.
			cards["REV_513"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.SecretZone.SecretCount > 0)
							new DamageTask(2, EntityType.ENEMIES).Process(g, c, s, t, st);
					})
				}
			});

			// [SC_023] Spine Crawler - Taunt. Can't attack. Has +3 Attack if you control a location.
			cards["SC_023"] = new CardDef(new Power
			{
				Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
					p => p.Controller.BoardZone.Any(m => m is Location) ? 3 : 0)
			});

			// [TOY_382] Careless Crafter - Deathrattle: Get two 0-Cost Bandages that restore 3 Health.
			cards["TOY_382"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("TOY_382t", EntityType.HAND, 2) });
			cards["TOY_382t"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power { PowerTask = new HealTask(3, EntityType.TARGET) });

			// [TTN_861] Disciple of Argus - Deathrattle: Summon two 2/2 Elementals with Taunt.
			cards["TTN_861"] = new CardDef(new Power { DeathrattleTask = new SummonTask("TTN_862t4", 2) });
			cards["TTN_862t4"] = new CardDef(new Power());

			// [EDR_572] Tormented Dreadwing - Deathrattle: Draw 2 Dragons. Reduce their Costs by (1).
			ISimpleTask drawDragon = DrawMinion(p => p.Card.IsRace(Race.DRAGON), M74.ReduceCostOne);
			cards["EDR_572"] = new CardDef(new Power { DeathrattleTask = ComplexTask.Create(drawDragon, drawDragon) });

			// [EDR_889] Petal Peddler - At the end of your turn, give another random friendly Dragon +1/+1.
			cards["EDR_889"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) => M74.Enchant(g, s,
						M74.RandomOf(g, M74.Row(c).Where(m => m != s && m.Card.IsRace(Race.DRAGON) && !m.ToBeDestroyed).ToList()),
						"EDR_889e"))
				}
			});
			cards["EDR_889e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TIME_100] Hourglass Attendant - Divine Shield. At the end of your turn, give all minions in your hand +1/+1.
			cards["TIME_100"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable p in c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList())
							M74.Enchant(g, s, p, "TIME_100e");
					})
				}
			});
			cards["TIME_100e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [VAC_330] Metal Detector - Deathrattle: Get a Coin.
			cards["VAC_330"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("GAME_005", EntityType.HAND) });

			// [REV_917] Carving Chisel - After your hero attacks, summon a random basic Totem.
			cards["REV_917"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						GoldwingMinionsCardsGen.Summon(g, c, s, Cards.FromId(M74.RandomOf(g, BasicTotems))))
				}
			});

			// [TLC_833] Insect Claw - After your hero attacks, summon a 2/1 Grub with Rush.
			cards["TLC_833"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new SummonTask("TLC_903t") }
			});
			cards["TLC_903t"] = new CardDef(new Power());

			// [VAC_518] Tortollan Traveler - Taunt. Deathrattle: Draw another Taunt minion. Reduce its Cost by (2).
			cards["VAC_518"] = new CardDef(new Power { DeathrattleTask = DrawMinion(p => p.Card[GameTag.TAUNT] == 1, "VAC_518e") });
			cards["VAC_518e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [WW_807] Messenger Buzzard - Deathrattle: Draw a Beast. Give minions in your hand +1/+1.
			cards["WW_807"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					DrawMinion(p => p.Card.IsRace(Race.BEAST)),
					new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable p in c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList())
							M74.Enchant(g, s, p, "WW_807e");
					}))
			});
			cards["WW_807e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [WW_827] Whelp Wrangler - At the end of your turn, get a 1/2 Whelp with Taunt.
			// The created card is hidden in the replays; WW_816t Happy Whelp is the only 1/2 Taunt Whelp of the snapshot.
			cards["WW_827"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddCardTo("WW_816t", EntityType.HAND) }
			});
			cards["WW_816t"] = new CardDef(new Power());

			// [DMF_194] Redscale Dragontamer - Deathrattle: Draw a Dragon.
			cards["DMF_194"] = new CardDef(new Power { DeathrattleTask = DrawMinion(p => p.Card.IsRace(Race.DRAGON)) });

			// [CS3_024] Taelan Fordring - Taunt, Divine Shield. Deathrattle: Draw your highest Cost minion.
			cards["CS3_024"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> minions = c.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList();
					if (minions.Count == 0)
						return;
					int max = minions.Max(p => p.Cost);
					M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Cost == max);
				})
			});

			// [CORE_BT_493] Priestess of Fury - At the end of your turn, deal 6 damage randomly split among all enemies.
			cards["CORE_BT_493"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new EnqueueTask(6, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
				}
			});

			// [CORE_SW_439] Vibrant Squirrel - Deathrattle: Shuffle 4 Acorns into your deck. When drawn, summon a 2/1 Squirrel.
			cards["CORE_SW_439"] = new CardDef(new Power
			{
				DeathrattleTask = new AddCardTo("SW_439t", EntityType.DECK, 4)
			});
			cards["SW_439t"] = new CardDef(new Power { TopdeckTask = new SummonTask("SW_439t2") });
			cards["SW_439t2"] = new CardDef(new Power());

			// [MAW_101] Contract Conjurer - Costs (3) less for each Secret you control.
			cards["MAW_101"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => 3 * p.Controller.SecretZone.SecretCount)
			});
		}
	}
}
