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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Rogue Combo cards and the class Larvae.
	///
	/// The three generators use one fixed pool of eleven class Larvae (the
	/// owner's class is excluded; the neutral "No Spoilers!" token is not a
	/// pool member). Each token carries the text of the corresponding class hero
	/// power instead of invoking a hero power owned by the wrong controller.
	/// </summary>
	internal static class LarvaCardsGen
	{
		private static readonly string[] ForeignLarvaIds =
		{
			"BE_720t1", // Priest: Restore 2 Health.
			"BE_720t2", // Shaman: Summon a random basic Totem.
			"BE_720t3", // Rogue: Equip a 1/2 Dagger.
			"BE_720t4", // Paladin: Summon a 1/1 Silver Hand Recruit.
			"BE_720t5", // Hunter: Deal 2 damage to the enemy hero.
			"BE_720t6", // Druid: Give your hero +1 Attack this turn; gain 1 Armor.
			"BE_720t7", // Warlock: Draw a card and deal 2 damage to your hero.
			"BE_720t8", // Mage: Deal 1 damage to an enemy character.
			"BE_720t9", // Warrior: Gain 2 Armor.
			"BE_720t10", // Demon Hunter: Give your hero +1 Attack this turn.
			"BE_720t11" // Death Knight: Summon a 1/1 Charge Ghoul that dies at EOT.
		};

		private static readonly Dictionary<PlayReq, int> FriendlyCharacterTarget =
			new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
			};

		private static readonly Dictionary<PlayReq, int> EnemyCharacterTarget =
			new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			};

		private static bool Alive(ICharacter character) =>
			character != null && !character.ToBeDestroyed && character.Health > 0;

		private static List<ICharacter> EnemyCharacters(Controller c) =>
			M74.Row(c.Opponent).Where(m => !m.Untouchable && Alive(m)).Cast<ICharacter>()
				.Append(c.Opponent.Hero).Where(Alive).ToList();

		private static Card RandomForeignLarva(Game g, Controller c)
		{
			List<Card> pool = ForeignLarvaIds
				.Select(Cards.FromId)
				.Where(card => card.Class != c.HeroClass)
				.ToList();
			return M74.RandomOf(g, pool);
		}

		private static void AddLarvae(Game g, Controller c, IEntity source, int count)
		{
			for (int i = 0; i < count; i++)
				M63.AddToHand(c, source, RandomForeignLarva(g, c));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_720] Broodchamber Tunneler - Battlecry: Get a 1-Cost Larva with
			// a Combo that triggers a Hero Power from another class.
			cards["BE_720"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => AddLarvae(g, c, s, 1))
			});

			// [BE_722] Aqir Swarmer - Deathrattle: Get two 1-Cost Larvae with Combos
			// that trigger a Hero Power from another class.
			cards["BE_722"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => AddLarvae(g, c, s, 2))
			});

			// [BE_724] Incubate - Get three 1-Cost Larvae with Combos that trigger a
			// Hero Power from another class.
			cards["BE_724"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => AddLarvae(g, c, s, 3))
			});

			// [BE_721] Aqir Goliath - Costs (2) less for each Combo card played this
			// turn. Battlecry: Draw a card.
			cards["BE_721"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => 2 * p.Controller.CardsPlayedThisTurn.Count(card => card.Combo)),
				PowerTask = new DrawTask()
			});

			// [BE_723] Wandering Seeker - After you play a Combo card, deal 3 damage
			// to a random enemy. The enemy pool includes the opposing hero.
			cards["BE_723"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsComboCard,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						ICharacter target = M74.RandomOf(g, EnemyCharacters(c));
						if (target != null)
							Generic.DamageCharFunc.Invoke((IPlayable)s, target, 3, false);
					})
				}
			});

			// [BE_720t1] Pale Larva - Combo: Restore 2 Health.
			cards["BE_720t1"] = new CardDef(FriendlyCharacterTarget, new Power
			{
				ComboTask = new HealTask(2, EntityType.TARGET)
			});

			// [BE_720t2] Blue Larva - Combo: Summon a random basic Totem.
			cards["BE_720t2"] = new CardDef(new Power
			{
				ComboTask = ComplexTask.SummonRandomBasicTotem
			});

			// [BE_720t3] Black Larva - Combo: Equip a 1/2 Dagger. It is excluded
			// only when the owner is Rogue; other classes can receive this token.
			cards["BE_720t3"] = new CardDef(new Power
			{
				ComboTask = new WeaponTask("CS2_082")
			});

			// [BE_720t4] Yellow Larva - Combo: Summon a 1/1 Silver Hand Recruit.
			cards["BE_720t4"] = new CardDef(new Power
			{
				ComboTask = new SummonTask("CS2_101t")
			});

			// [BE_720t5] Green Larva - Combo: Deal 2 damage to the enemy hero.
			cards["BE_720t5"] = new CardDef(new Power
			{
				ComboTask = new DamageTask(2, EntityType.OP_HERO, false)
			});

			// [BE_720t6] Brown Larva - Combo: Give your hero +1 Attack this turn.
			// Gain 1 Armor.
			cards["BE_720t6"] = new CardDef(new Power
			{
				ComboTask = new CustomTask((g, c, s, t, st) =>
				{
					Effects.Attack_N(1).ApplyTo(c.Hero, true);
					c.Hero.GainArmor((IPlayable)s, 1);
				})
			});

			// [BE_720t7] Purple Larva - Combo: Draw a card and deal 2 damage to your
			// hero.
			cards["BE_720t7"] = new CardDef(new Power
			{
				ComboTask = ComplexTask.Create(new DrawTask(), new DamageTask(2, EntityType.HERO, false))
			});

			// [BE_720t8] Cyan Larva - Combo: Deal 1 damage to an enemy character.
			cards["BE_720t8"] = new CardDef(EnemyCharacterTarget, new Power
			{
				ComboTask = new DamageTask(1, EntityType.TARGET, false)
			});

			// [BE_720t9] Red Larva - Combo: Gain 2 Armor.
			cards["BE_720t9"] = new CardDef(new Power
			{
				ComboTask = new ArmorTask(2)
			});

			// [BE_720t10] Neon Larva - Combo: Give your hero +1 Attack this turn.
			cards["BE_720t10"] = new CardDef(new Power
			{
				ComboTask = new CustomTask((g, c, s, t, st) => Effects.Attack_N(1).ApplyTo(c.Hero, true))
			});

			// [BE_720t11] Dark Larva - Combo: Summon a 1/1 Ghoul with Charge. It
			// dies at end of turn. HERO_11bpt already owns the all-turn death trigger.
			cards["BE_720t11"] = new CardDef(new Power
			{
				ComboTask = new SummonTask("HERO_11bpt")
			});
		}
	}
}
