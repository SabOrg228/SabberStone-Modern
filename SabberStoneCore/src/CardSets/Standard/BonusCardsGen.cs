// SPDX-License-Identifier: AGPL-3.0-or-later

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
using M = SabberStoneCore.CardSets.Standard.BonusMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// the Bonus Effect cards (GDB_321, EDR_849, TOY_350, TLC_444, TLC_465, WW_810, ETC_409, CATA_206).
	/// JAIL_101 (a play requirement the engine doesn't evaluate) is not here; TIME_610 (Rewind) is in
	/// <see cref="RewindCardsGen"/> and gives its Bonus Effects through <see cref="BonusMechanics.GiveRandom"/>.
	/// </summary>
	internal static class BonusCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		/// <summary>Stranglevine: a random other friendly minion gets a Bonus Effect and the same Deathrattle.</summary>
		private static ISimpleTask StranglevineDeathrattle => new CustomTask((g, c, s, t, st) =>
		{
			Minion[] friends = c.BoardZone.Where(m => m != s && m.Card.Type == CardType.MINION &&
				!m.ToBeDestroyed && !m.Untouchable).ToArray();
			if (friends.Length == 0) return;
			Minion friend = friends[g.Random.Next(friends.Length)];
			g.OnRandomHappened(friends.Length > 1);
			M.GiveRandom(g, friend);
			Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_465e"), (IPlayable)s, friend);
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [GDB_321] Mutating Lifeform - After this survives damage, gain a random Bonus Effect.
			cards["GDB_321"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = SelfCondition.IsNotDead,
					SingleTask = new CustomTask((g, c, s, t, st) => M.GiveRandom(g, s))
				}
			});

			// [EDR_849] Dreambound Raptor - After you play a minion, give it a random Bonus Effect.
			// AFTER_PLAY_MINION never sees the Raptor's own play (its trigger isn't active yet), so the self
			// case is the PowerTask, as for Risky Skipper (YOD_022), which has the same wording.
			cards["EDR_849"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M.GiveRandom(g, s)),
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => M.GiveRandom(g, t))
				}
			});

			// [TOY_350] Painted Canvasaur - Battlecry: Give each other friendly Beast a random Bonus Effect.
			cards["TOY_350"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion beast in c.BoardZone.Where(m => m != s && m.IsRace(Race.BEAST)).ToList())
						M.GiveRandom(g, beast);
				})
			});

			// [TLC_444] Story of Galvadon - Give a minion three random Bonus Effects.
			cards["TLC_444"] = new CardDef(AnyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M.GiveRandom(g, t, 3))
			});

			// [TLC_465] Stranglevine - Deathrattle: Give a random friendly minion a random Bonus Effect and this Deathrattle.
			cards["TLC_465"] = new CardDef(new Power { DeathrattleTask = StranglevineDeathrattle });
			cards["TLC_465e"] = new CardDef(new Power { DeathrattleTask = StranglevineDeathrattle });

			// [WW_810] Camouflage Mount - Give a minion +3/+3 and a random Bonus Effect. When it dies, summon a Chameleon.
			// The enchantment of the picked keyword WW_810t{n}e1 carries the buff, the keyword and the Deathrattle,
			// the Chameleon WW_810t{n} has the same keyword.
			cards["WW_810"] = new CardDef(AnyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int index = M.Pick(g, 1)[0];
					Generic.AddEnchantmentBlock(g, Cards.FromId($"WW_810t{index + 1}e1"), (IPlayable)s, t);
				})
			});
			for (int i = 0; i < M.Count; i++)
			{
				string chameleon = $"WW_810t{i + 1}";
				cards[chameleon] = new CardDef();
				cards[chameleon + "e1"] = new CardDef(new Power
				{
					Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3), M.Effect(i)),
					DeathrattleTask = new SummonTask(chameleon)
				});
			}

			// [ETC_409] The One-Amalgam Band - Battlecry: Gain a random Bonus Effect for each minion of a different
			// type you've played this game. (Replays: TAG_SCRIPT_DATA_NUM_1 = 5 and five different effects.)
			// Counted: different races among the minions played, an Amalgam counting for none (unconfirmed).
			cards["ETC_409"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.GiveRandom(g, s, M.DifferentRacesPlayed(c, s)))
			});
			cards["ETC_409e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CATA_206] Twisted Monstrosity - Elusive, Taunt. Each turn this is in your hand, swap between two
			// random Bonus Effects. The native pair is Taunt and Elusive.
			cards["CATA_206"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion m && m.Zone == c.HandZone)
							M.Swap(g, m);
					})
				}
			});
		}
	}
}
