// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class VitalitySurgeDrawCardsGen
	{
		private const int Frost = 3, Nature = 4, Holy = 5, Shadow = 6;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static bool IsMinion(IPlayable p) => p.Card.Type == CardType.MINION;

		private static bool IsSpell(IPlayable p) => p.Card.Type == CardType.SPELL;

		private static bool IsSchool(IPlayable p, int school) => IsSpell(p) && p.Card[GameTag.SPELL_SCHOOL] == school;

		private static bool InHand(Controller c, IPlayable p) => p != null && p.Zone == c.HandZone;

		private static IPlayable DrawMinion(Game g, Controller c, Func<IPlayable, bool> filter = null) =>
			M74.DrawWhere(g, c, p => IsMinion(p) && (filter == null || filter(p)));

		private static IPlayable DrawSpell(Game g, Controller c, int school = 0) =>
			M74.DrawWhere(g, c, p => school == 0 ? IsSpell(p) : IsSchool(p, school));

		private static void Summon(Game g, Controller c, IEntity s, IPlayable t, TaskStack st, string id, int amount) =>
			new SummonTask(id, amount).Process(g, c, s, t, st);

		private static void Draw(Controller c, int count)
		{
			for (int i = 0; i < count; i++)
				Generic.Draw(c);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [AV_213] Vitality Surge - Draw a minion. Restore Health to your hero equal to its Cost.
			cards["AV_213"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawMinion(g, c);
					if (drawn != null)
						new HealTask(drawn.Cost, EntityType.HERO).Process(g, c, s, t, st);
				})
			});

			// [AV_328] Spirit Guide - Taunt. Deathrattle: Draw a Holy spell and a Shadow spell.
			cards["AV_328"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					DrawSpell(g, c, Holy);
					DrawSpell(g, c, Shadow);
				})
			});

			// [CATA_570] Morchok - Battlecry: Draw a card and reduce its Cost by (10). Repeat this with excess Cost reduction.
			cards["CATA_570"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int remaining = 10;
					while (remaining > 0)
					{
						IPlayable drawn = Generic.Draw(c);
						if (drawn == null)
							break;
						int cost = drawn.Cost;
						if (InHand(c, drawn))
							M74.Enchant(g, s, drawn, "CATA_570e", remaining);
						remaining -= cost;
					}
				})
			});
			cards["CATA_570e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true }
			});

			// [DMF_113] Free Admission - Draw 2 minions. If they're both Demons, reduce their Costs by (2).
			cards["DMF_113"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable first = DrawMinion(g, c);
					IPlayable second = DrawMinion(g, c);
					if (first == null || second == null || !first.Card.IsRace(Race.DEMON) || !second.Card.IsRace(Race.DEMON))
						return;
					foreach (IPlayable p in new[] { first, second })
						if (InHand(c, p))
							M74.Enchant(g, s, p, "DMF_113e");
				})
			});
			cards["DMF_113e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [EDR_817] Sanguine Infestation - Draw 2 cards. Summon two 0/2 Leeches.
			cards["EDR_817"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Draw(c, 2);
					Summon(g, c, s, t, st, "EDR_810t", 2);
				})
			});

			// [EDR_950] Sharp-Eyed Lookout - Battlecry: Draw a card. It costs (1) less this turn.
			cards["EDR_950"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (InHand(c, drawn))
						M74.Enchant(g, s, drawn, "EDR_950e");
				})
			});
			cards["EDR_950e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1)) { IsOneTurnEffect = true }
			});

			// [ETC_384] Spread the Word - Draw 2 cards. Costs (1) less for each Attack your hero has.
			cards["ETC_384"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.Hero.AttackDamage),
				PowerTask = new DrawTask(2)
			});

			// [JAIL_377] Holy Bola! - Draw a card. If it costs (2) or less, draw another.
			cards["JAIL_377"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn != null && drawn.Cost <= 2)
						Generic.Draw(c);
				})
			});

			// [JAIL_882] R4T-C4TCH3R - Battlecry: Copy all spells in your deck. Deathrattle: Draw one.
			cards["JAIL_882"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable spell in c.DeckZone.Where(IsSpell).ToList())
						Generic.Copy(c, s, spell, Zone.DECK);
				}),
				DeathrattleTask = new DrawTask(1)
			});

			// [JAM_036] Magatha, Bane of Music - Battlecry: Draw 5 cards. Give any spells drawn to your opponent.
			cards["JAM_036"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (!InHand(c, drawn) || !IsSpell(drawn))
							continue;
						Card card = drawn.Card;
						// To SETASIDE, not zoneless: a hand aura keeps the id, and the clone drops zoneless entities.
						c.SetasideZone.Add(c.HandZone.Remove(drawn));
						M66.AddToHand(c.Opponent, s, card);
					}
				})
			});

			// [RLK_553] Prescience - Draw 2 minions. For each that costs (5) or more, summon a 2/3 Spirit with Taunt.
			cards["RLK_553"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int big = 0;
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = DrawMinion(g, c);
						if (drawn != null && drawn.Cost >= 5)
							big++;
					}
					if (big > 0)
						Summon(g, c, s, t, st, "RLK_553t", big);
				})
			});
			cards["RLK_553t"] = new CardDef();

			// [TIME_031] RAFAAM LADDER!! - Draw 3 cards of different Costs.
			cards["TIME_031"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var costs = new HashSet<int>();
					for (int i = 0; i < 3; i++)
					{
						IPlayable drawn = M74.DrawWhere(g, c, p => !costs.Contains(p.Card.Cost));
						if (drawn == null)
							break;
						costs.Add(drawn.Card.Cost);
					}
				})
			});

			// [TIME_037] Disciple of the Dove - Battlecry: Draw a minion. Give minions in your hand +2 Health.
			cards["TIME_037"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					DrawMinion(g, c);
					foreach (IPlayable p in c.HandZone.Where(IsMinion).ToList())
						M74.Enchant(g, s, p, "TIME_037e");
				})
			});
			cards["TIME_037e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });

			// [TLC_231] Story of Barnabus - Draw a minion. If it has 5 or more Attack, give it +5 Health and gain 5 Armor.
			cards["TLC_231"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawMinion(g, c);
					if (!InHand(c, drawn) || !(drawn is Minion m) || m.AttackDamage < 5)
						return;
					M74.Enchant(g, s, m, "TLC_231e");
					new ArmorTask(5).Process(g, c, s, t, st);
				})
			});
			cards["TLC_231e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(5)) });

			// [TSC_608] Abyssal Depths - Draw your two lowest Cost minions.
			cards["TSC_608"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						int[] costs = c.DeckZone.Where(IsMinion).Select(p => p.Card.Cost).ToArray();
						if (costs.Length == 0)
							break;
						int lowest = costs.Min();
						DrawMinion(g, c, p => p.Card.Cost == lowest);
					}
				})
			});

			// [TSC_055] Seafloor Gateway - Draw a Mech. Reduce the Cost of Mechs in your hand by (1).
			cards["TSC_055"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					DrawMinion(g, c, p => p.Card.IsRace(Race.MECHANICAL));
					foreach (IPlayable mech in c.HandZone.Where(h => M74.IsMinionOf(h, Race.MECHANICAL)).ToList())
						M74.Enchant(g, s, mech, "TSC_055e");
				})
			});
			cards["TSC_055e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [VAC_513] Slippery Slope - Freeze a character. Draw a card for each Frozen character.
			cards["VAC_513"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					((ICharacter)t).IsFrozen = true;
					int frozen = new[] { g.Player1, g.Player2 }
						.SelectMany(pl => new ICharacter[] { pl.Hero }.Concat(M74.Row(pl)))
						.Count(ch => ch.IsFrozen);
					Draw(c, frozen);
				})
			});

			// [WC_805] Frostweave Dungeoneer - Battlecry: Draw a spell. If it's a Frost spell, summon two 1/1 Elementals that Freeze.
			cards["WC_805"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawSpell(g, c);
					if (drawn != null && IsSchool(drawn, Frost))
						Summon(g, c, s, t, st, "BAR_888t", 2);
				})
			});
			// Frosted Elemental: the FREEZE tag on the card does the work, as on Water Elemental.
			cards["BAR_888t"] = new CardDef();

			// [WC_005] Primal Dungeoneer - Battlecry: Draw a spell. If it's a Nature spell, also draw an Elemental.
			cards["WC_005"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawSpell(g, c);
					if (drawn != null && IsSchool(drawn, Nature))
						DrawMinion(g, c, p => p.Card.IsRace(Race.ELEMENTAL));
				})
			});

			// [WW_344] Hi Ho Silverwing - Divine Shield. Deathrattle: Draw a Holy spell.
			cards["WW_344"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => DrawSpell(g, c, Holy))
			});

			// [WW_027] Trusty Companion - Give a minion +2/+3. If it has a minion type, draw one of that type.
			cards["WW_027"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var minion = (Minion)t;
					M74.Enchant(g, s, minion, "WW_027e");
					Race[] races = Enum.GetValues(typeof(Race)).Cast<Race>()
						.Where(r => r != Race.INVALID && minion.Card.IsRace(r)).ToArray();
					if (races.Length > 0)
						DrawMinion(g, c, p => races.Any(r => p.Card.IsRace(r)));
				})
			});
			cards["WW_027e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });
		}
	}
}
