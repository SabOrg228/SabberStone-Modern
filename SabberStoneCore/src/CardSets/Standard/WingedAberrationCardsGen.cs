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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Weapons, hero buffs, spells with simple damage rules and turn-end effects.</summary>
	internal static class WingedAberrationCardsGen
	{
		/// <summary>Engine-only tag on an Ignite: how many extra damage it deals (0 for the printed card).</summary>
		internal const GameTag IgniteLevel = (GameTag)90881;
		private const int Fire = 2;   // SPELL_SCHOOL

		private static bool HoldsDarkGiftMinion(Controller c) =>
			c.HandZone.Any(p => p.Card.Type == CardType.MINION && p[GameTag.HAS_DARK_GIFT] == 1);

		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [END_032] Winged Aberration - Rush. Combo: Overload (2) to gain Immune this turn and Windfury.
			cards["END_032"] = new CardDef(new Power
			{
				ComboTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion m))
						return;
					c.OverloadOwed += 2;
					m.HasWindfury = true;
					Generic.AddEnchantmentBlock(g, Cards.FromId("END_032e"), m, m);
				})
			});
			cards["END_032e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } });

			// [FIR_922] Cindersword - Battlecry: If you're holding a minion with a Dark Gift, gain +3 Attack.
			cards["FIR_922"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (HoldsDarkGiftMinion(c) && s is Weapon weapon)
						Generic.AddEnchantmentBlock(g, Cards.FromId("FIR_922e"), weapon, weapon);
				})
			});
			cards["FIR_922e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });

			// [FIR_956] Dragon Turtle - Battlecry: If you're holding a minion with a Dark Gift, give your hero +3 Attack this turn and 6 Armor.
			cards["FIR_956"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!HoldsDarkGiftMinion(c))
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("FIR_956e"), (IPlayable)s, c.Hero);
					new ArmorTask(6).Process(g, c, s, t);
				})
			});
			cards["FIR_956e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } });

			// [ETC_413] Going Down Swinging - Give your hero +2 Attack and Immune this turn, then attack each enemy minion.
			cards["ETC_413"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.AddEnchantmentBlock(g, Cards.FromId("ETC_413e"), (IPlayable)s, c.Hero);
					Generic.AddEnchantmentBlock(g, Cards.FromId("ETC_413e2"), (IPlayable)s, c.Hero);
					EventMetaData outer = g.CurrentEventData;
					try
					{
						foreach (Minion enemy in M74.Row(c.Opponent).ToList())
						{
							if (!M85.Alive(enemy) || enemy.Zone != c.Opponent.BoardZone)
								continue;
							Generic.AttackBlock.Invoke(c, c.Hero, enemy, true, false);
						}
					}
					finally
					{
						g.CurrentEventData = outer;
					}
				})
			});
			cards["ETC_413e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });
			cards["ETC_413e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } });

			// [SCH_348] Combustion - Deal $4 damage to a minion. Any excess damages both neighbors.
			cards["SCH_348"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					List<Minion> row = M74.Row(target.Controller).ToList();
					int index = row.IndexOf(target);
					Minion[] neighbors = new[] { index - 1, index + 1 }
						.Where(i => i >= 0 && i < row.Count).Select(i => row[i]).ToArray();
					int health = target.Health;
					bool shielded = target.HasDivineShield;
					M85.Hit(s, target, 4, false);
					int excess = shielded ? 0 : System.Math.Max(0, 4 - health);
					if (excess == 0)
						return;
					foreach (Minion neighbor in neighbors)
						M85.Hit(s, neighbor, excess, false);
				})
			});

			// [SW_110] Ignite - Deal $2 damage. Shuffle an Ignite into your deck that deals one more damage.
			cards["SW_110"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var ignite = (IPlayable)s;
					int level = ignite[IgniteLevel];
					if (t is ICharacter target)
						M85.Hit(s, target, 2 + level);
					if (c.DeckZone.IsFull)
						return;
					IPlayable next = Entity.FromCard(c, Cards.FromId("SW_110"),
						new EntityData { { IgniteLevel, level + 1 }, { GameTag.DISPLAYED_CREATOR, s.Id } });
					c.DeckZone.Add(next);
					c.DeckZone.Shuffle();
				})
			});

			// [AV_338] Hold the Bridge - Give a minion +2/+1 and Divine Shield. It gains Lifesteal until end of turn.
			cards["AV_338"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("AV_338e"), (IPlayable)s, target);
					Generic.AddEnchantmentBlock(g, Cards.FromId("AV_338e2"), (IPlayable)s, target);
					target.HasDivineShield = true;
				})
			});
			cards["AV_338e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
			cards["AV_338e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Lifesteal) { IsOneTurnEffect = true } });

			// [WW_412] Bloodrock Co. Shovel - Deathrattle: Excavate a treasure.
			cards["WW_412"] = new CardDef(new Power { DeathrattleTask = new ExcavateTask() });

			// [CATA_EVENT_002] Baleful Blazer - Battlecry: If you've played a Fire spell this turn, destroy a minion.
			// Replays: the target is chosen on play. The target stays optional whatever was played earlier.
			cards["CATA_EVENT_002"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool fire = c.PlayHistory.Any(e => e.Turn == g.Turn && e.SourceController == c.PlayerId &&
						e.SourceCard.Type == CardType.SPELL && e.SourceCard[GameTag.SPELL_SCHOOL] == Fire);
					if (fire && t is Minion target)
						target.Destroy();
				})
			});

			// [DINO_428] Behemoth Mask - Set a minion's stats to 8/10 and give it Lifesteal. Force a random enemy minion to attack it.
			cards["DINO_428"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("DINO_428e"), (IPlayable)s, target);
					List<Minion> attackers = M85.EnemyMinions(c).Where(m => m != target).ToList();
					if (attackers.Count == 0)
						return;
					g.OnRandomHappened(attackers.Count > 1);
					Minion attacker = attackers[g.Random.Next(attackers.Count)];
					EventMetaData outer = g.CurrentEventData;
					Generic.AttackBlock.Invoke(attacker.Controller, attacker, target, true, false);
					g.CurrentEventData = outer;
				})
			});
			cards["DINO_428e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(8), Effects.SetMaxHealth(10), Effects.Lifesteal)
			});

			// [CATA_724] Stormbinder - Deathrattle: Unlock your Overloaded Mana Crystals. Overload: (3)
			cards["CATA_724"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					c.OverloadLocked = 0;
					c.OverloadOwed = 0;
				})
			});

			// [CORE_ETC_111] Merch Seller - At the end of your turn, put a random spell on the top of your opponent's deck.
			cards["CORE_ETC_111"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Card[] spells = M64.FormatPool(g).Where(Cards.CanGenerate).Where(p => p.Type == CardType.SPELL).ToArray();
						if (spells.Length == 0 || c.Opponent.DeckZone.IsFull)
							return;
						g.OnRandomHappened(true);
						Card spell = spells[g.Random.Next(spells.Length)];
						IPlayable entity = Entity.FromCard(c.Opponent, spell, new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
						c.Opponent.DeckZone.Add(entity);
					})
				}
			});
		}
	}
}
