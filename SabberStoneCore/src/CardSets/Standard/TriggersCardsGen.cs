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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// minions and a weapon with triggers and deathrattles (Brain Masseuse, Needlerock Totem,
	/// Jolly Roger, Toy Boat, Anima Extractor, Peasant, Arrow Smith, Sinstone Totem, Flame Revenant, SI:7 Slayer,
	/// Living Flame, Travel Security, Obsidian Revenant, Shadowcloth Needle).
	/// </summary>
	internal static class TriggersCardsGen
	{
		private const int FireSpellSchool = 2;

		/// <summary>The enemy character with the lowest Health; ties are broken at random.</summary>
		internal static ICharacter LowestHealthEnemy(Game g, Controller c)
		{
			var enemies = new List<ICharacter> { c.Opponent.Hero };
			enemies.AddRange(c.Opponent.BoardZone.Where(m => !(m is Location) && !m.ToBeDestroyed && !m.Untouchable));
			int min = enemies.Min(e => e.Health);
			List<ICharacter> lowest = enemies.Where(e => e.Health == min).ToList();
			if (lowest.Count == 1)
				return lowest[0];
			g.OnRandomHappened(true);
			return lowest[g.Random.Next(lowest.Count)];
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_512] Brain Masseuse - Whenever this minion takes damage, also deal that amount to your hero.
			cards["VAC_512"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.Create(
						new GetEventNumberTask(),
						new DamageNumberTask(EntityType.HERO))
				}
			});

			// [DEEP_008] Needlerock Totem - At the end of your turn, gain 2 Armor and draw a card.
			cards["DEEP_008"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(new ArmorTask(2), new DrawTask())
				}
			});

			// [NX2_006] Jolly Roger - After your hero attacks, summon a 1/1 Undead Pirate.
			cards["NX2_006"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new SummonTask("NX2_006t", SummonSide.RIGHT)
				}
			});

			// [TOY_505] Toy Boat - After you summon a Pirate, draw a card.
			cards["TOY_505"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.PIRATE),
					SingleTask = new DrawTask()
				}
			});

			// [REV_332] Anima Extractor - Whenever a friendly minion takes damage, give a random minion in your hand +1/+1.
			cards["REV_332"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.MINIONS,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						List<IPlayable> minions = c.HandZone.Where(p => p is Minion).ToList();
						if (minions.Count == 0)
							return;
						IPlayable pick = minions[g.Random.Next(minions.Count)];
						if (minions.Count > 1)
							g.OnRandomHappened(true);
						Generic.AddEnchantmentBlock(g, Cards.FromId("REV_332e"), (IPlayable)s, pick);
					})
				}
			});
			cards["REV_332e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [SW_319] Peasant - At the start of your turn, draw a card.
			cards["SW_319"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = new DrawTask() }
			});

			// [ETC_833] Arrow Smith - After you cast a spell, deal 1 damage to the lowest Health enemy.
			cards["ETC_833"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						Generic.DamageCharFunc.Invoke((IPlayable)s, LowestHealthEnemy(g, c), 1, false))
				}
			});

			// [REV_839] Sinstone Totem - At the end of your turn, gain +1 Health.
			cards["REV_839"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new AddEnchantmentTask("REV_839e", EntityType.SOURCE)
				}
			});
			cards["REV_839e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });

			// [TTN_479] Flame Revenant - After you summon an Elemental, give it +1/+1.
			cards["TTN_479"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.ELEMENTAL),
					SingleTask = new AddEnchantmentTask("TTN_479e", EntityType.TARGET)
				}
			});
			cards["TTN_479e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CAP_000] SI:7 Slayer - Stealth. Whenever a friendly Stealthed minion attacks, give it +2/+2.
			// The attacker still has Stealth when the attack trigger runs (Attack.cs drops it after the damage).
			cards["CAP_000"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.MINIONS,
					Condition = new SelfCondition(me => me is Minion m && m.HasStealth),
					SingleTask = new AddEnchantmentTask("CAP_000e", EntityType.TARGET)
				}
			});
			cards["CAP_000e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [FIR_929] Living Flame - Deathrattle: Draw a Fire spell.
			cards["FIR_929"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.DrawFromDeck(1, TheUnseenAtlasDrawCardsGen.IsSpellSchool(FireSpellSchool))
			});

			// [WORK_010] Travel Security - Taunt. Deathrattle: Summon a random 8-Cost minion.
			cards["WORK_010"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 8)
			});

			// [DEEP_005] Obsidian Revenant - Taunt. Deathrattle: Summon two random Deathrattle minions that cost (3) or less.
			cards["DEEP_005"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						GoldwingMinionsCardsGen.Summon(g, c, s, GoldwingMinionsCardsGen.RandomCard(g,
							p => p.Type == CardType.MINION && p.Cost <= 3 && p[GameTag.DEATHRATTLE] == 1));
				})
			});

			// [SW_012] Shadowcloth Needle - After you cast a Shadow spell, deal 1 damage to all enemies. Lose 1 Durability.
			cards["SW_012"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = TheUnseenAtlasDrawCardsGen.IsSpellSchool(TheUnseenAtlasDrawCardsGen.ShadowSpellSchool),
					SingleTask = ComplexTask.Create(
						new DamageTask(1, EntityType.ENEMIES),
						new DamageWeaponTask(false))
				}
			});
		}
	}
}
