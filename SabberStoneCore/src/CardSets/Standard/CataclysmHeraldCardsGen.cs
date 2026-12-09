// SPDX-License-Identifier: AGPL-3.0-or-later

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
using SabberStoneCore.Triggers;
using M = SabberStoneCore.CardSets.Standard.HeraldMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// the Herald cards of Cataclysm and their six Soldiers. The Colossals (CATA_151/154/726) and
	/// Ultraxion (CATA_497, needs Deathwing, Worldbreaker) are not implemented.
	/// </summary>
	internal static class CataclysmHeraldCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			Soldiers(cards);
			HeraldCards(cards);
		}

		private static void Soldiers(IDictionary<string, CardDef> cards)
		{
			// [CATA_158t] Soldier of Sinestra, [CATA_525t] Soldier of Azshara, [CATA_780t] Soldier of Onyxia -
			// When summoned: the effect is run by Herald (HeraldMechanics.WhenSummoned).
			cards["CATA_158t"] = new CardDef();
			cards["CATA_525t"] = new CardDef();
			cards["CATA_780t"] = new CardDef();

			// [CATA_151te] Hero Blood of the Fel - +@ Attack on your turn.
			cards["CATA_151te"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true }
			});

			// [CATA_565t] Soldier of Al'Akir - Adjacent minions have +@ Attack (@ = the soldier's level).
			cards["CATA_565t"] = new CardDef(new Power
			{
				Aura = new AdjacentAura("CATA_153e", owner => owner[GameTag.TAG_SCRIPT_DATA_NUM_1])
			});
			cards["CATA_153e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [CATA_580t] Soldier of Ragnaros - Deathrattle: Deal @ damage to a random enemy.
			cards["CATA_580t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					ICharacter[] enemies = c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed && m.Health > 0)
						.Cast<ICharacter>().Append(c.Opponent.Hero).ToArray();
					g.OnRandomHappened(true);
					Generic.DamageCharFunc.Invoke((IPlayable)s, enemies[g.Random.Next(enemies.Length)],
						s[GameTag.TAG_SCRIPT_DATA_NUM_1], false);
				})
			});

			// [CATA_725t] Soldier of Cho'gall - At the end of your turn, destroy the minion to the right to gain +@/+@.
			cards["CATA_725t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var soldier = (Minion)s;
						int right = soldier.ZonePosition + 1;
						if (soldier.Zone != c.BoardZone || right >= c.BoardZone.Count)
							return;
						Minion victim = c.BoardZone[right];
						if (victim.Untouchable || victim.ToBeDestroyed)
							return;
						victim.Destroy();
						int n = soldier[GameTag.TAG_SCRIPT_DATA_NUM_1];
						Effects.Attack_N(n).ApplyTo(soldier);
						Effects.Health_N(n).ApplyTo(soldier);
					})
				}
			});
		}

		private static void HeraldCards(IDictionary<string, CardDef> cards)
		{
			// [CATA_158] Maniacal Follower - Stealth. Deathrattle: Herald.
			cards["CATA_158"] = new CardDef(new Power { DeathrattleTask = M.Herald() });

			// [CATA_722] Envoy of the End - Taunt. Battlecry: Herald.
			// [CATA_565] Skywall Sentinel - Taunt. Battlecry: Herald.
			// [CATA_525] Armored Bloodletter - Rush. Battlecry: Herald.
			// [CATA_780] Obsessive Technician - Lifesteal. Battlecry: Herald.
			// [CATA_580] Cataclysmic War Axe - Battlecry: Herald.
			foreach (string id in new[] { "CATA_722", "CATA_565", "CATA_525", "CATA_780", "CATA_580" })
				cards[id] = new CardDef(new Power { PowerTask = M.Herald() });

			// [CATA_725] Shadowsworn Disciple - Battlecry: Herald. Deathrattle: Restore 3 Health to your hero.
			cards["CATA_725"] = new CardDef(new Power
			{
				PowerTask = M.Herald(),
				DeathrattleTask = new HealTask(3, EntityType.HERO)
			});

			// [CATA_160] Scorching Ravager - Battlecry: Herald. Give the Soldier Rush.
			cards["CATA_160"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion soldier = M.Summon(g, c, s);
					M.Count(c);
					if (soldier != null)
						Effects.Rush.ApplyTo(soldier);
				})
			});

			// [CATA_785] Rite of Twilight - Herald. Combo: Deal 3 damage.
			cards["CATA_785"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_FOR_COMBO, 0 } }, new Power
			{
				PowerTask = M.Herald(),
				ComboTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), M.Herald())
			});

			// [CATA_156] Experimental Animation - Herald. Deal 4 damage to all enemy minions.
			cards["CATA_156"] = new CardDef(new Power
			{
				PowerTask = M.Herald(new DamageTask(4, EntityType.OP_MINIONS, true))
			});

			// [CATA_561] Ritual of Power - Herald. Get two 1/1 Elementals with Rush.
			cards["CATA_561"] = new CardDef(new Power
			{
				PowerTask = M.Herald(new AddCardTo("CATA_561t", EntityType.HAND), new AddCardTo("CATA_561t", EntityType.HAND))
			});
			cards["CATA_561t"] = new CardDef();

			// [CATA_530] Fel Infusion - Herald. Your hero has Lifesteal this turn.
			cards["CATA_530"] = new CardDef(new Power
			{
				PowerTask = M.Herald(new AddEnchantmentTask("CATA_530e", EntityType.HERO))
			});
			cards["CATA_530e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Lifesteal) { IsOneTurnEffect = true }
			});

			// [CATA_492] Shrine of Twilight - (Location) Herald. Draw a card.
			// Activated without a target (Location.NeedsTarget reads this set).
			EmeraldDreamMechanics.UntargetedLocations.Add("CATA_492");
			cards["CATA_492"] = new CardDef(new Power
			{
				PowerTask = M.Herald(new DrawTask(1))
			});
		}
	}
}
