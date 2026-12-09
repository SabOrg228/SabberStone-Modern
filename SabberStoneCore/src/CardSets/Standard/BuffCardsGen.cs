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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BuffCardsGen
	{
		private const int Frost = 3, Shadow = 6;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		private static Dictionary<PlayReq, int> MinionTarget() => new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static Dictionary<PlayReq, int> FriendlyMinionTarget() => new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static bool IsSpell(IPlayable p) => p.Card.Type == CardType.SPELL;

		private static bool IsSchool(IPlayable p, int school) => IsSpell(p) && p.Card[GameTag.SPELL_SCHOOL] == school;

		private static bool IsMinion(IPlayable p) => p.Card.Type == CardType.MINION;

		private static bool HoldsSchool(Controller c, int school) => c.HandZone.Any(p => IsSchool(p, school));

		/// <summary>Minions of the hand and the deck matching <paramref name="filter"/>.</summary>
		private static List<IPlayable> HandAndDeck(Controller c, Func<IPlayable, bool> filter) =>
			c.HandZone.Concat(c.DeckZone).Where(filter).ToList();

		/// <summary>
		/// Adjacent minions of <paramref name="m"/>; for a minion that has already left the board (Deathrattle)
		/// they are the ones standing at its last board position.
		/// </summary>
		private static List<Minion> Neighbours(Controller c, Minion m)
		{
			int left, right;
			if (m.Zone is BoardZone)
			{
				left = m.ZonePosition - 1;
				right = m.ZonePosition + 1;
			}
			else
			{
				left = m.LastBoardPosition - 1;
				right = m.LastBoardPosition;
			}
			var result = new List<Minion>(2);
			foreach (int i in new[] { left, right })
				if (i >= 0 && i < c.BoardZone.Count && c.BoardZone[i] != m && !c.BoardZone[i].Untouchable && !(c.BoardZone[i] is Location))
					result.Add(c.BoardZone[i]);
			return result;
		}

		private static void BuffNeighbours(Game g, Controller c, Minion m, string enchantment)
		{
			foreach (Minion n in Neighbours(c, m))
				M74.Enchant(g, m, n, enchantment);
		}

		private static bool DeckHasNoNeutral(Controller c) => !c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [AV_112] Snowblind Harpy - Battlecry: If you're holding a Frost spell, gain 5 Armor.
			cards["AV_112"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (HoldsSchool(c, Frost))
						new ArmorTask(5).Process(g, c, s, t, st);
				})
			});

			// [BAR_308] Power Word: Fortitude - Give a minion +3/+5. Costs (1) less for each spell in your hand.
			cards["BAR_308"] = new CardDef(MinionTarget(), new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Count(IsSpell)),
				PowerTask = new AddEnchantmentTask("BAR_308e", EntityType.TARGET)
			});
			cards["BAR_308e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(5)) });

			// [BE_151] Vaultkeeper - Battlecry and Deathrattle: Give adjacent minions +2/+2.
			cards["BE_151"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => BuffNeighbours(g, c, (Minion)s, "BE_151e")),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => BuffNeighbours(g, c, (Minion)s, "BE_151e"))
			});
			cards["BE_151e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [BE_169] Mantid Precursor - Battlecry: If you have a weapon equipped, gain +1/+1 and Rush.
			cards["BE_169"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Weapon != null)
						M74.Enchant(g, s, s, "BE_169e");
				})
			});
			cards["BE_169e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.Rush)
			});

			// [BT_113] Totemic Reflection - Give a minion +2/+2. If it's a Totem, summon a copy of it.
			cards["BT_113"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					M74.Enchant(g, s, m, "BT_113e");
					if (m.Card.IsRace(Race.TOTEM))
						new SummonCopyTask(EntityType.TARGET).Process(g, c, s, m, st);
				})
			});
			cards["BT_113e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [BT_253] Psyche Split - Give a minion +1/+2. Summon a copy of it.
			cards["BT_253"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					M74.Enchant(g, s, m, "BT_253e");
					new SummonCopyTask(EntityType.TARGET).Process(g, c, s, m, st);
				})
			});
			cards["BT_253e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });

			// [CAP_801] Haunt - Give a minion +2/+3, Reborn, and Taunt.
			cards["CAP_801"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = new AddEnchantmentTask("CAP_801e2", EntityType.TARGET)
			});
			cards["CAP_801e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3), Effects.TauntEff,
					new Effect(GameTag.REBORN, EffectOperator.SET, 1))
			});

			// [CORE_BT_292] Hand of A'dal - Give a minion +2/+1. Draw a card.
			cards["CORE_BT_292"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("BT_292e", EntityType.TARGET),
					new DrawTask())
			});
			// The original BT_292 is not in the engine; its enchantment is shared by the Core reprint.
			cards["BT_292e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [CS3_027] Focused Will - Silence a minion, then give it +3 Health.
			cards["CS3_027"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = ComplexTask.Create(
					new SilenceTask(EntityType.TARGET),
					new AddEnchantmentTask("CS3_027e", EntityType.TARGET))
			});
			cards["CS3_027e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3)) });

			// [DINO_421] Seismopod - Taunt, Elusive. Deathrattle: Give all minions in your hand and deck +3/+3.
			cards["DINO_421"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in HandAndDeck(c, IsMinion))
						M74.Enchant(g, s, p, "DINO_421e");
				})
			});
			cards["DINO_421e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// [EDR_252] Mark of Ursol - Choose a minion. If it's an enemy, set its stats to 1/1. If it's friendly, set its stats to 3/3 instead.
			cards["EDR_252"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t != null)
						M74.Enchant(g, s, t, t.Controller == c ? "EDR_252e1" : "EDR_252e");
				})
			});
			cards["EDR_252e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) });
			cards["EDR_252e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) });

			// [EDR_257] Lightmender - Taunt. Choose One - +3 Attack and Divine Shield; or +3 Health and Lifesteal.
			cards["EDR_257"] = new CardDef(new Power { });
			cards["EDR_257a"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("EDR_257ae", EntityType.SOURCE)
			});
			cards["EDR_257ae"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1))
			});
			cards["EDR_257b"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("EDR_257be", EntityType.SOURCE)
			});
			cards["EDR_257be"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(3), Effects.Lifesteal)
			});

			// [END_021] Dimensional Weaponsmith - Battlecry: Give all minions and weapons in your hand +2 Attack.
			cards["END_021"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(x => IsMinion(x) || x.Card.Type == CardType.WEAPON).ToList())
						M74.Enchant(g, s, p, "END_021e");
				})
			});
			cards["END_021e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });

			// [ETC_102] Air Guitarist - Battlecry: Give your weapon +1 Durability.
			cards["ETC_102"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M74.Enchant(g, s, c.Hero.Weapon, "ETC_102e"))
			});
			cards["ETC_102e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});

			// [GDB_464] Gravity Lapse - Set EVERY minion's Attack and Health to the lower of the two.
			cards["GDB_464"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Concat(M74.Row(c.Opponent)).ToList())
					{
						int attack = m.AttackDamage, health = m.BaseHealth, lower = Math.Min(attack, health);
						if (attack > lower)
							M74.Enchant(g, s, m, "GDB_464e", lower);
						if (health > lower)
							M74.Enchant(g, s, m, "GDB_464e2", lower);
					}
				})
			});
			cards["GDB_464e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0)) { UseScriptTag = true } });
			cards["GDB_464e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(0)) { UseScriptTag = true } });

			// [MAW_017] Class Action Lawyer - Battlecry: If your deck has no Neutral cards, set a minion's stats to 1/1.
			cards["MAW_017"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t != null && DeckHasNoNeutral(c))
						M74.Enchant(g, s, t, "MAW_017e");
				})
			})
			{
				TargetingAvailability = (c, card) => DeckHasNoNeutral(c)
			};
			cards["MAW_017e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) });

			// [RLK_814] Crystalsmith Cultist - Battlecry: If you're holding a Shadow spell, gain +1/+1.
			cards["RLK_814"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (HoldsSchool(c, Shadow))
						M74.Enchant(g, s, s, "RLK_814e");
				})
			});
			cards["RLK_814e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [RLK_918] For Quel'Thalas! - Give a friendly minion +3 Attack. Give your hero +2 Attack this turn.
			cards["RLK_918"] = new CardDef(FriendlyMinionTarget(), new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.Enchant(g, s, t, "RLK_918e");
					M74.Enchant(g, s, c.Hero, "RLK_918e2");
				})
			});
			cards["RLK_918e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });
			cards["RLK_918e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });

			// [SCH_617] Adorable Infestation - Give a minion +1/+1. Summon a 1/1 Cub. Add a Cub to your hand.
			cards["SCH_617"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("SCH_617e", EntityType.TARGET),
					new SummonTask("SCH_617t", 1),
					new AddCardTo("SCH_617t", EntityType.HAND))
			});
			cards["SCH_617e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [SW_316] Noble Mount - Give a minion +1/+1 and Divine Shield. When it dies, summon a Warhorse.
			cards["SW_316"] = new CardDef(MinionTarget(), new Power
			{
				PowerTask = new AddEnchantmentTask("SW_316e", EntityType.TARGET)
			});
			cards["SW_316e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)),
				DeathrattleTask = new SummonTask("SW_316t", 1, SummonSide.DEATHRATTLE)
			});

			// [TIME_449] Lasting Legacy - Give your hero +4 Attack this turn. If your deck has no minions, give any in hand +4 Attack.
			// "any in hand" is read as every minion in hand (test assumption).
			cards["TIME_449"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.Enchant(g, s, c.Hero, "TIME_449e1");
					if (c.DeckZone.Any(IsMinion))
						return;
					foreach (IPlayable p in c.HandZone.Where(IsMinion).ToList())
						M74.Enchant(g, s, p, "TIME_449e2");
				})
			});
			cards["TIME_449e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true } });
			cards["TIME_449e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) });

			// [TLC_835] Story of Amara - Set your hero's Health to 40.
			cards["TLC_835"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.Enchant(g, s, c.Hero, "TLC_835e");
					c.Hero.Damage = 0;
				})
			});
			cards["TLC_835e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(40)) });

			// [WORK_005] Sharp Shipment - Give your weapon +2/+2.
			cards["WORK_005"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M74.Enchant(g, s, c.Hero.Weapon, "WORK_005e"))
			});
			cards["WORK_005e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 2))
			});

			// [WW_342] Lawful Longarm - Rush, Lifesteal. Battlecry: Gain +1 Attack for each card in your hand.
			cards["WW_342"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Count > 0)
						M74.Enchant(g, s, s, "WW_342e", c.HandZone.Count);
				})
			});
			cards["WW_342e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } });

			// [WW_367] Unlucky Powderman - Taunt. Deathrattle: Give Taunt minions in your hand and deck +1/+1.
			cards["WW_367"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in HandAndDeck(c, x => x is Minion m && m.HasTaunt))
						M74.Enchant(g, s, p, "WW_367e");
				})
			});
			cards["WW_367e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
		}
	}
}
