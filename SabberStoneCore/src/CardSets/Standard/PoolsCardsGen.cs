// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using Pool = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using TemporaryPower = SabberStoneCore.CardSets.Standard.HeroPowerRelicCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class PoolsCardsGen
	{
		private const GameTag HarthUsed = (GameTag)104001;
		private static readonly Race[] WatfinRaces = { Race.BEAST, Race.DEMON, Race.DRAGON, Race.ELEMENTAL, Race.MECHANICAL,
			Race.MURLOC, Race.PIRATE, Race.TOTEM, Race.QUILBOAR, Race.NAGA, Race.UNDEAD, Race.DRAENEI };
		// Fixed pools from the respective Travel Tour card panels. Reprint aliases share the same rule.
		private static readonly string[][] Tours =
		{
			"EX1_066 EX1_619 EX1_622 CORE_CS2_093 CS2_026 CORE_EX1_246 CORE_CS1_112 CORE_EX1_259 EX1_334 CS2_012 EX1_626 CS2_022 CORE_EX1_197 EX1_303 CORE_EX1_309 EX1_407 NEW1_007 CORE_CS2_028 NEW1_004 CORE_CS2_032 CORE_EX1_312".Split(' '),
			"EX1_144 EX1_295 CORE_EX1_250 EX1_164 CS2_077 CORE_EX1_110 EX1_354 EX1_016 NEW1_008 EX1_559 EX1_411 EX1_198 EX1_573 CORE_EX1_323 EX1_298 CORE_EX1_383 CS1_113 EX1_572 EX1_105".Split(' '),
			"CORE_EX1_238 EX1_308 EX1_124 CORE_CS2_024 VAN_DS1_233 CS2_045 CS2_039 EX1_241 CS2_011 CORE_CS2_029 EX1_408 CS2_046 EX1_567 EX1_116 EX1_384 NEW1_010 CORE_EX1_414 EX1_543 EX1_279".Split(' ')
		};

		// Current iconic hand order, including the original-release Demon Hunter versions.
		private static readonly string[][] Hands =
		{
			"RLK_730 RLK_741 RLK_720 RLK_706 RLK_051 LEG_RLK_125 RLK_087 LEG_RLK_071".Split(' '),
			"RLK_512 RLK_713 TSC_052 RLK_063 RLK_015 RLK_025 RLK_223 RLK_042".Split(' '),
			"TSC_069 RLK_707 RLK_062 RLK_970 RLK_958 RLK_225 RLK_018 RLK_061".Split(' '),
			"TOY_400t3 TOY_401t TOY_400t7 TOY_401t2 TOY_400t6 TOY_400t4 TOY_400t5 TOY_400t8".Split(' '),
			"LOOT_541 LOOT_392 ICC_832 EX1_161 GIL_198 LOOT_051 ICC_054 LOOT_054".Split(' '),
			"LOOT_080 LOOT_079 EX1_533 EX1_610 KAR_004 ICC_828 KAR_006 CORE_EX1_611".Split(' '),
			"EX1_561 EX1_295 CS2_026 NEW1_021 CS2_031 CS2_029 CS2_024 EX1_559".Split(' '),
			"BT_334 BT_026 BT_024 SCH_248 YOP_011 BT_011 BT_025 BT_020".Split(' '),
			"DRG_660 BT_198 DRG_099 DRG_050 DRG_242 DRG_303 DRG_300 DRG_246".Split(' '),
			"EX1_049 BRM_007 EX1_145 EX1_050 LOE_077 GVG_069 EX1_144 VAN_NEW1_004".Split(' '),
			"LOOT_373 CORE_ICC_466 LOOT_358 CORE_UNG_205 LOOT_516 CORE_GIL_622 GIL_820 UNG_025".Split(' '),
			"LOOT_420 LOOT_161 ICC_831 EX1_564 EX1_310 LOOT_368 ICC_041 LOOT_017".Split(' '),
			"EX1_400 BRM_019 EX1_607 CORE_CS2_108 CORE_EX1_604 FP1_021 BRM_028 EX1_084".Split(' ')
		};

		private static void Generate(Game g, Controller c, IEntity source, string[] pool, int count, int discount = 0)
		{
			g.OnRandomHappened(true);
			for (int i = 0; i < count; i++)
			{
				Card card = Cards.FromId(pool[g.Random.Next(pool.Length)]);
				if (c.HandZone.IsFull) continue;
				IPlayable added = Entity.FromCard(c, card);
				added[GameTag.DISPLAYED_CREATOR] = source.Id;
				if (discount > 0) Effects.ReduceCost(discount).ApplyTo(added);
				Generic.AddHandPhase.Invoke(c, added);
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Watfin changes one printed property on one of its three minion offers.
			cards["JAIL_EVENT_100"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = Pool.FormatPool(g).Where(p => p.Type == CardType.MINION && Cards.IsClassOrNeutral(p, c.HeroClass)).ToArray();
					Card[] offers = DiscoverTask.GetChoices(new[] { pool }, 3, g.Random);
					if (offers.Length == 0) return;
					g.OnRandomHappened(true);
					int index = g.Random.Next(offers.Length);
					Card original = offers[index];
					Race[] races = WatfinRaces.Where(race => !original.IsRace(race)).ToArray();
					int[] mutations = Enumerable.Range(0, 5).Where(kind =>
						(kind != 0 || original.Cost > 0) && (kind != 3 || races.Length > 0)).ToArray();
					int mutation = mutations[g.Random.Next(mutations.Length)];
					Card renamed = null;
					if (mutation == 4)
					{
						Card[] names = pool.Where(p => p.Name != original.Name).ToArray();
						if (names.Length > 0) renamed = names[g.Random.Next(names.Length)];
						else mutation = 1;
					}
					Race race = mutation == 3 ? races[g.Random.Next(races.Length)] : Race.INVALID;
					offers[index] = Card.CreateSuspiciousCard(g, original, mutation, renamed, race);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2.Card.Id.StartsWith("JAIL_EVENT_100t/") && s2 is Minion minion && minion.Zone == c2.BoardZone)
								Generic.AddEnchantmentBlock(g2, Cards.FromId("JAIL_EVENT_100e"), (IPlayable)s2, minion);
						}));
				})
			});
			cards["JAIL_EVENT_100e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["JAIL_EVENT_100t"] = new CardDef();

			cards["WORK_027"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						new[] { Cards.FromId("WORK_027t1"), Cards.FromId("WORK_027t2"), Cards.FromId("WORK_027t3") },
						new CustomTask((g2, c2, s2, t2, st2) => Generate(g2, c2, s2,
							Tours[Array.IndexOf(new[] { "WORK_027t1", "WORK_027t2", "WORK_027t3" }, t2.Card.Id)], 2))))
			});
			for (int i = 0; i < Tours.Length; i++)
			{
				int tour = i;
				cards["WORK_027t" + (i + 1)] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) => Generate(g, c, s, Tours[tour], 2))
				});
			}
			cards["GIFT_01"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[HarthUsed] > 0) return;
					c[HarthUsed] = 1;
					foreach (IPlayable old in c.HandZone.ToArray())
					{
						c.HandZone.Remove(old);
						c.SetasideZone.Add(old);
					}
					g.OnRandomHappened(true);
					int cls = g.Random.Next(11);
					int hand = cls == 0 ? g.Random.Next(3) : cls + 2;
					foreach (string id in Hands[hand]) Pool.AddToHand(c, s, Cards.FromId(id));
				})
			});

			cards["WON_113"] = new CardDef(new[] { "WON_113a", "WON_113b" }, null);
			cards["WON_113a"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				Generate(g, c, s, "LOE_077 EX1_559 EX1_350 EX1_383 AT_072".Split(' '), 2, 2)) });
			cards["WON_113b"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				Generate(g, c, s, "BAR_080 EX1_110 EX1_016 RLK_593 EX1_414".Split(' '), 2, 2)) });

			cards["BT_334"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (PlayHistoryEntry entry in c.PlayHistory.Where(e => e.SourceCard.Type == CardType.SPELL &&
						e.TargetController == c.PlayerId).ToArray()) Pool.AddToHand(c, s, entry.SourceCard);
				})
			});
			cards["LEG_RLK_125"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(new DestroyTask(EntityType.TARGET), new DamageTask(3, EntityType.HERO))
			});
			cards["CORE_EX1_323"] = new CardDef(new Power { PowerTask = new WeaponTask("EX1_323w") });
			cards["CORE_ICC_466"] = new CardDef(new Power { PowerTask = new CopyTask(EntityType.SOURCE, Zone.PLAY) });

			cards["TOY_400t3"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new AddEnchantmentTask("TOY_400t3e", EntityType.HERO),
					new AddCardTo("TOY_400t3t", EntityType.HAND))
			});
			cards["TOY_400t3e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } });
			cards["TOY_400t3t"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TOY_400t3e", EntityType.HERO) });
			cards["TOY_401t"] = cards["BT_601"];
			cards["TOY_400t7"] = cards["BT_430"];
			cards["TOY_400t4"] = cards["BT_934"];
			cards["TOY_400t5"] = cards["BT_493"];
			cards["TOY_401t2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Playable played && played.WasOutcast)
							new DamageTask(1, EntityType.ENEMIES).Process(g, c, s, t, st);
					})
				}
			});
			cards["TOY_400t8"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET, SelfCondition.IsOutcastPosition),
				PowerTask = new DamageTask(3, EntityType.TARGET, true)
			});
			cards["TOY_400t6"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => TemporaryPower.SwapTemporarily(g, c, Cards.FromId("TOY_400t6p"), 2))
			});
			cards["TOY_400t6p"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(5, EntityType.TARGET), new CustomTask((g, c, s, t, st) =>
				{
					new ReplaceHeroPower(Cards.FromId("TOY_400t6p2")).Process(g, c, s, t, st);
					c.Hero.HeroPower.IsExhausted = true;
				}))
			});
			cards["TOY_400t6p2"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power { PowerTask = new DamageTask(5, EntityType.TARGET) });

			foreach (var version in new[] { ("DRG_660", 1), ("DRG_660t2", 2), ("DRG_660t3", 4) })
			{
				int count = version.Item2;
				cards[version.Item1] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < count; i++)
						{
							Minion[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.ToBeDestroyed && !m.Untouchable).ToArray();
							if (enemies.Length == 0) break;
							g.OnRandomHappened(enemies.Length > 1);
							enemies[g.Random.Next(enemies.Length)].ToBeDestroyed = true;
						}
						if (count == 4) new WeaponTask("DRG_238ht").Process(g, c, s, t, st);
					})
				});
			}
			cards["DRG_238p5"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Pool.AddToHand(c, s,
					Pool.RandomCard(g, p => p.Type == CardType.MINION && Cards.IsClassCard(p, CardClass.PRIEST))))
			});
			cards["DRG_238ht"] = new CardDef();
		}
	}
}
