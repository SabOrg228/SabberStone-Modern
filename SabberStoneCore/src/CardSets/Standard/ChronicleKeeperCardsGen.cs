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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M71 = SabberStoneCore.CardSets.Standard.CoreMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Battlecries and spells that move, buff, damage or hand out cards.</summary>
	internal static class ChronicleKeeperCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
		};

		private static bool IsMinion(IPlayable p) => p.Card.Type == CardType.MINION;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_062] Chronicle Keeper - Battlecry: If you're holding a Dragon, gain Taunt and Divine Shield.
			cards["TIME_062"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion keeper) || !c.HandZone.Any(p => IsMinion(p) && p.Card.IsRace(Race.DRAGON)))
						return;
					keeper.HasTaunt = true;
					keeper.HasDivineShield = true;
				})
			});

			// [EDR_472] Weaver of the Cycle - Battlecry: If you're holding a spell that costs (5) or more, deal 3 damage.
			cards["EDR_472"] = new CardDef(AnyIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter victim && c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Cost >= 5))
						M86.Hit(s, victim, 3);
				})
			});

			// [TLC_244] Curious Explorer - Deathrattle: Reduce the Cost of a minion in your opponent's hand by (2).
			cards["TLC_244"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.Opponent.HandZone.Where(IsMinion).ToList());
					M85.ReduceCost(g, s, pick, 2);
				})
			});

			// [TLC_441] Ready the Fleet - Give +1/+2 to a friendly minion and your other minions that share a type with it.
			cards["TLC_441"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion chosen))
						return;
					foreach (Minion m in M74.Row(c).Where(m => m == chosen || M64.Shares(m.Card, chosen.Card)).ToList())
						M74.Enchant(g, s, m, "TLC_441e2");
				})
			});
			cards["TLC_441e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });

			// [TLC_825] Ravasaur Matriarch - Kindred: Deal damage to an enemy minion equal to this minion's Attack.
			cards["TLC_825"] = new CardDef(EnemyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion matriarch && t is Minion victim)
					{
						int count = M64.KindredCount(c, matriarch.Card);
						for (int i = 0; i < count; i++)
							M86.Hit(s, victim, matriarch.AttackDamage);
					}
				})
			});

			// [DINO_413] Chillspine Stegodon - Battlecry: Deal 2 damage to two random enemy minions. Kindred: And Freeze them.
			cards["DINO_413"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int freezeCount = s is IPlayable self ? M64.KindredCount(c, self.Card) : 0;
					List<Minion> pool = M74.Row(c.Opponent).Where(m => m.Health > 0 && !m.ToBeDestroyed).ToList();
					g.OnRandomHappened(pool.Count > 2);
					var picked = new List<Minion>();
					for (int i = 0; i < 2 && pool.Count > 0; i++)
					{
						Minion m = pool[g.Random.Next(pool.Count)];
						pool.Remove(m);
						picked.Add(m);
					}
					foreach (Minion m in picked)
					{
						M86.Hit(s, m, 2);
						for (int repeat = 0; repeat < freezeCount; repeat++)
							m.IsFrozen = true;
					}
				})
			});

			// [TTN_081] Awakening Tremors - Get three 4/1 Worms. They cost (1).
			cards["TTN_081"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						M85.AddToHand(c, s, Cards.FromId("TTN_081t"));
				})
			});

			// [TOY_353] Patchwork Pals - Get all 3 Animal Companions. They cost (1) less.
			cards["TOY_353"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in new[] { "NEW1_032", "NEW1_033", "NEW1_034" })
					{
						int before = c.HandZone.Count;
						M85.AddToHand(c, s, Cards.FromId(id));
						if (c.HandZone.Count > before)
							M74.Enchant(g, s, c.HandZone.Last(), "TOY_353e");
					}
				})
			});
			cards["TOY_353e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [MEND_900] Teamwork - Summon and get four Silver Hand Recruits.
			cards["MEND_900"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card recruit = Cards.FromId("CS2_101t");
					for (int i = 0; i < 4; i++)
						M85.Summon(g, c, s, recruit);
					for (int i = 0; i < 4; i++)
						M85.AddToHand(c, s, recruit);
				})
			});

			// [CATA_201] Twilight Mistress - Battlecry: Return all enemy minions to their owner's hand.
			cards["CATA_201"] = new CardDef(new Power { PowerTask = new ReturnHandTask(EntityType.OP_MINIONS) });

			// [DEEP_021] Shadow Word: Steal - Return an enemy minion to YOUR hand.
			cards["DEEP_021"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion) || minion.Zone?.Type != Zone.PLAY)
						return;
					minion.Zone.Remove(minion);
					minion.Reset();
					minion.Controller = c;
					minion[GameTag.CONTROLLER] = c.PlayerId;
					Generic.AddHandPhase.Invoke(c, minion);
				})
			});

			// [DMF_071] Tenwu of the Red Smoke - Battlecry: Return a friendly minion to your hand. It costs (1) this turn.
			cards["DMF_071"] = new CardDef(FriendlyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion returned) || returned.Zone?.Type != Zone.PLAY)
						return;
					if (!Generic.ReturnToHandBlock.Invoke(c, returned))
						return;
					if (returned.Zone?.Type == Zone.HAND && returned.Cost > 1)
						M74.Enchant(g, s, returned, "DMF_071e", returned.Cost - 1);
				})
			});
			cards["DMF_071e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true, IsOneTurnEffect = true } });

			// [WORK_021] Reserved Spot - Give a random minion in your hand +4/+4. If it's the only one there, reduce its Cost by (2).
			cards["WORK_021"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> minions = c.HandZone.Where(IsMinion).ToList();
					IPlayable pick = M74.RandomOf(g, minions);
					if (pick == null)
						return;
					M74.Enchant(g, s, pick, "WORK_021e");
					if (minions.Count == 1)
						M85.ReduceCost(g, s, pick, 2);
				})
			});
			cards["WORK_021e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(4)) });

			// [BT_291] Apexis Blast - Deal 5 damage. If your deck has no minions, summon a random 5-Cost minion.
			cards["BT_291"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter victim)
						M86.Hit(s, victim, 5);
					if (c.DeckZone.Any(IsMinion))
						return;
					Card random = M85.RandomMinionOfCost(g, 5);
					if (random != null)
						M85.Summon(g, c, s, random);
				})
			});

			// [TIME_212] Lightning Rod - Deal 2 damage to a friendly minion to deal 4 damage to a random enemy minion.
			cards["TIME_212"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion own))
						return;
					M86.Hit(s, own, 2);
					Minion victim = M74.RandomOf(g, M74.Row(c.Opponent).Where(m => m.Health > 0 && !m.ToBeDestroyed).ToList());
					if (victim != null)
						M86.Hit(s, victim, 4);
				})
			});

			// [TSC_211] Whispers of the Deep - Silence a friendly minion, then deal damage equal to its Attack randomly split
			// among all enemy minions.
			cards["TSC_211"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion own))
						return;
					int attack = own.AttackDamage;
					own.Silence();
					for (int i = 0; i < attack; i++)
					{
						Minion victim = M74.RandomOf(g, M74.Row(c.Opponent).Where(m => m.Health > 0 && !m.ToBeDestroyed).ToList());
						if (victim == null)
							break;
						M85.Hit(s, victim, 1, false);
					}
				})
			});

			// [BAR_915] Kabal Outfitter - Battlecry and Deathrattle: Give another random friendly minion +1/+1.
			ISimpleTask outfit = new CustomTask((g, c, s, t, st) =>
			{
				Minion pick = M74.RandomOf(g, M74.Row(c).Where(m => m != s && m.Health > 0 && !m.ToBeDestroyed).ToList());
				M74.Enchant(g, s, pick, "BAR_915e");
			});
			cards["BAR_915"] = new CardDef(new Power { PowerTask = outfit, DeathrattleTask = outfit });
			cards["BAR_915e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [WW_326] Minecart Cruiser - Rush, Overload: (2). Battlecry: If you played an Elemental last turn, don't Overload.
			cards["WW_326"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn > 0)
						c.OverloadOwed = System.Math.Max(0, c.OverloadOwed - 2);
				})
			});

			// [WW_348] Misfire - Deal 3, 2 and 1 damage to random minions. Quickdraw: Choose the targets.
			cards["WW_348"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool choose = s is Playable misfire && misfire.WasQuickdraw;
					if (choose)
						ChooseMisfireTarget(g, c, s, 3);
					else
						for (int dmg = 3; dmg >= 1; dmg--)
						{
							List<Minion> all = M86.AllMinions(c).Where(m => m.Health > 0 && !m.ToBeDestroyed).ToList();
							Minion victim = M74.RandomOf(g, all);
							if (victim != null)
								M86.Hit(s, victim, dmg);
						}
				})
			});
		}

		private static void ChooseMisfireTarget(Game g, Controller c, IEntity source, int damage)
		{
			List<Minion> candidates = M86.AllMinions(c).Where(m => m.Health > 0 && !m.ToBeDestroyed).ToList();
			if (damage < 1 || candidates.Count == 0)
				return;
			M71.ChooseEntities(c, source, candidates, new CustomTask((g2, c2, s2, t2, st2) =>
			{
				if (t2 is ICharacter victim && victim.Health > 0)
					M86.Hit(s2, victim, damage);
				ChooseMisfireTarget(g2, c2, s2, damage - 1);
			}));
		}
	}
}
