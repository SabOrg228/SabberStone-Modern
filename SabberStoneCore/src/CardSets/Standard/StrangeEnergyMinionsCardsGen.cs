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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Battlecry minions.
	/// </summary>
	internal static class StrangeEnergyMinionsCardsGen
	{
		/// <summary>Registered Effects.ReduceCost(1) enchantment (the snapshot has no own enchantment for these cards).</summary>
		internal const string ReduceCostOne = "RLK_547e";

		internal static Minion[] Row(Controller c) => c.BoardZone.GetAll().Where(m => !(m is Location)).ToArray();

		internal static T RandomOf<T>(Game g, IList<T> items) where T : class
		{
			if (items.Count == 0)
				return null;
			if (items.Count == 1)
				return items[0];
			g.OnRandomHappened(true);
			return items[g.Random.Next(items.Count)];
		}

		/// <summary>Draws a random card of the deck matching <paramref name="filter"/>; null when none.</summary>
		internal static IPlayable DrawWhere(Game g, Controller c, Func<IPlayable, bool> filter)
		{
			IPlayable pick = RandomOf(g, c.DeckZone.Where(filter).ToList());
			return pick == null ? null : Generic.Draw(c, pick);
		}

		internal static void Enchant(Game g, IEntity source, IEntity target, string enchantment, int num1 = -1)
		{
			if (target != null)
				Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)source, target, num1);
		}

		internal static bool IsMinionOf(IPlayable p, Race race) => p.Card.Type == CardType.MINION && p.Card.IsRace(race);

		internal static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [AV_260] Sleetbreaker - Battlecry: Add a Windchill to your hand.
			cards["AV_260"] = new CardDef(new Power { PowerTask = new AddCardTo("AV_266", EntityType.HAND) });

			// [YOG_519] Tainted Remnant - Battlecry: If you played an Elemental last turn, deal 7 damage randomly split
			// between all enemies.
			cards["YOG_519"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn > 0)
						new EnqueueTask(7, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)).Process(g, c, s, t, st);
				})
			});

			// [SW_029] Harbor Scamp - Battlecry: Draw a Pirate.
			cards["SW_029"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DrawWhere(g, c, p => IsMinionOf(p, Race.PIRATE)))
			});

			// [TLC_888] Cloud Serpent - Battlecry: Get a copy of another Elemental or Dragon in your hand.
			cards["TLC_888"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = RandomOf(g, c.HandZone.Where(p => p != s &&
						(IsMinionOf(p, Race.ELEMENTAL) || IsMinionOf(p, Race.DRAGON))).ToList());
					if (pick != null)
						GoldwingMinionsCardsGen.AddToHand(c, s, pick.Card);
				})
			});

			// [TOY_642] Ball Hog - Lifesteal. Battlecry and Deathrattle: Deal 3 damage to the lowest Health enemy.
			ISimpleTask hitLowest = new CustomTask((g, c, s, t, st) =>
				Generic.DamageCharFunc.Invoke((IPlayable)s, TriggersCardsGen.LowestHealthEnemy(g, c), 3, false));
			cards["TOY_642"] = new CardDef(new Power { PowerTask = hitLowest, DeathrattleTask = hitLowest });

			// [VAC_937] Sailboat Captain - Battlecry: Give a friendly Pirate Windfury.
			cards["VAC_937"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 },
				{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.PIRATE }
			}, new Power { PowerTask = new SetGameTagTask(GameTag.WINDFURY, 1, EntityType.TARGET) });

			// [WORK_002] Busy-Bot - Battlecry: Give your 1-Attack minions +1/+1.
			cards["WORK_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in Row(c).Where(m => m != s && m.AttackDamage == 1))
						Enchant(g, s, m, "WORK_002e");
				})
			});
			cards["WORK_002e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [WW_423] Saloon Brewmaster - Battlecry: Return a friendly minion to your hand. Give it +2/+2.
			cards["WW_423"] = new CardDef(FriendlyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m) || m is Location)
						return;
					Generic.ReturnToHandBlock.Invoke(c, m);
					if (m.Zone == c.HandZone)
						Enchant(g, s, m, "WW_423e");
				})
			});
			cards["WW_423e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [YOD_033] Boompistol Bully - Battlecry: Enemy Battlecry cards cost (5) more next turn.
			cards["YOD_033"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("YOD_033e", EntityType.OP_CONTROLLER) });
			cards["YOD_033e"] = new CardDef(new Power
			{
				// Same shape as Loatheb's FP1_030e: the aura belongs to the creator's side and ends with the enemy turn.
				Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(5))
				{
					Condition = new SelfCondition(p => p.Card[GameTag.BATTLECRY] == 1),
					RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsOpTurn)
				}
			});

			// [YOP_032] Armor Vendor - Battlecry: Give 4 Armor to each hero.
			cards["YOP_032"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new ArmorTask(4), new ArmorTask(4, true))
			});

			// [AV_255] Snowfall Guardian - Battlecry: Freeze all other minions.
			cards["AV_255"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in Row(c).Concat(Row(c.Opponent)).Where(m => m != s))
						m.IsFrozen = true;
				})
			});

			// [AV_343] Stonehearth Vindicator - Battlecry: Draw a spell that costs (3) or less. It costs (0) this turn.
			cards["AV_343"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = DrawWhere(g, c, p => p.Card.Type == CardType.SPELL && p.Cost <= 3);
					if (drawn != null && drawn.Zone == c.HandZone)
						Enchant(g, s, drawn, "AV_343e", drawn.Cost);
				})
			});
			// A one-turn SET effect can't be removed (IntAttr.Remove), so the enchant subtracts the current cost.
			cards["AV_343e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true, IsOneTurnEffect = true } });

			// [CATA_720] Warmaster Blackhorn - Battlecry: Destroy all cards that cost (2) or less in both players' decks.
			cards["CATA_720"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller owner in new[] { c, c.Opponent })
						foreach (IPlayable p in owner.DeckZone.Where(p => p.Cost <= 2).ToList())
						{
							owner.DeckZone.Remove(p);
							owner.GraveyardZone.Add(p);
						}
				})
			});

			// [DINO_434] Raptor-Nest Nurse - Battlecry: Get a random 1-Cost minion. Deathrattle: Get a random 1-Cost spell.
			cards["DINO_434"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => GoldwingMinionsCardsGen.AddToHand(c, s,
					GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 1))),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => GoldwingMinionsCardsGen.AddToHand(c, s,
					GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.SPELL && p.Cost == 1)))
			});

			// [EDR_457] Brood Keeper - Battlecry: If you're holding a Dragon, equip a 2/2 Sword.
			cards["EDR_457"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (GoldwingMinionsCardsGen.Holding(c, Race.DRAGON))
						new WeaponTask("EDR_457t").Process(g, c, s, t, st);
				})
			});
			cards["EDR_457t"] = new CardDef(new Power());

			// [END_034] Crumblecrusher - Battlecry: Destroy a random enemy minion, location, and weapon.
			cards["END_034"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					RandomOf(g, Row(c.Opponent).Where(m => !m.ToBeDestroyed).ToList())?.Destroy();
					RandomOf(g, c.Opponent.BoardZone.OfType<Location>().Cast<Minion>().ToList())?.Destroy();
					c.Opponent.Hero.Weapon?.Destroy();
				})
			});

			// [JAIL_513] Caged Cranium - Taunt. Battlecry: Gain +1 Health for each card in your hand.
			cards["JAIL_513"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Count > 0)
						Enchant(g, s, s, "JAIL_513e", c.HandZone.Count);
				})
			});
			cards["JAIL_513e"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddHealthScriptTag });

			// [JAM_032] Fiddlefire Imp - Battlecry: Add a random Fire Mage and Fire Warlock spell to your hand.
			cards["JAM_032"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (CardClass cls in new[] { CardClass.MAGE, CardClass.WARLOCK })
						GoldwingMinionsCardsGen.AddToHand(c, s, GoldwingMinionsCardsGen.RandomCard(g, p =>
							p.Type == CardType.SPELL && p.Class == cls && p[GameTag.SPELL_SCHOOL] == 2));
				})
			});

			// [TLC_427] Rockskipper - Battlecry: Get a 1-Cost Rock that deals 3 damage.
			cards["TLC_427"] = new CardDef(new Power { PowerTask = new AddCardTo("WW_001t", EntityType.HAND) });

			// [TOY_386] Giftwrapped Whelp - Battlecry: If you're holding a Dragon, give it and this minion +1/+1.
			cards["TOY_386"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable dragon = RandomOf(g, c.HandZone.Where(p => IsMinionOf(p, Race.DRAGON)).ToList());
					if (dragon == null)
						return;
					Enchant(g, s, dragon, "TOY_386e");
					Enchant(g, s, s, "TOY_386e");
				})
			});
			cards["TOY_386e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [FIR_952] Scorchreaver - Battlecry: Discover a Fel spell. Reduce the Cost of Fel spells in your hand by (1).
			// Replays: the discount follows the pick and includes the discovered spell.
			ISimpleTask felDiscount = new CustomTask((g, c, s, t, st) =>
			{
				foreach (IPlayable p in c.HandZone.Where(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == 7).ToList())
					Enchant(g, s, p, ReduceCostOne);
			});
			cards["FIR_952"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var felSpell = new Func<Card, bool>(p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == 7);
					if (GoldwingMinionsCardsGen.FormatPool(g).Any(p => (p.Class == c.HeroClass || p.Class == CardClass.NEUTRAL) && felSpell(p)))
						GoldwingMinionsCardsGen.Discover(felSpell, afterPick: felDiscount).Process(g, c, s, t, st);
					else
						felDiscount.Process(g, c, s, t, st);
				})
			});

			// [CORE_EDR_001] Babbling Bookcase - Battlecry: Add 2 random Mage spells to your hand.
			cards["CORE_EDR_001"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						GoldwingMinionsCardsGen.AddToHand(c, s, GoldwingMinionsCardsGen.RandomCard(g, p =>
							p.Type == CardType.SPELL && p.Class == CardClass.MAGE));
				})
			});
		}
	}
}
