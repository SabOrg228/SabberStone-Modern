// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Choose One cards, Discover with a cost change, random class cards and a resurrect
	/// (Twilight Timereaver, Secret Ingredient, Spark of Life, Sow the Soil, Photosynthesis, Endgame, Hidden Objects,
	/// Prismatic Elemental). Option order follows the replays (SW_422: SW_422b first).
	/// </summary>
	internal static class ChoicesCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static ISimpleTask EnchantOtherMinions(string enchantment) => ComplexTask.Create(
			new IncludeTask(EntityType.ALLMINIONS_NOSOURCE),
			new FilterStackTask(new SelfCondition(me => !(me is Location))),
			new AddEnchantmentTask(enchantment, EntityType.STACK));

		private static ISimpleTask RandomDruidCards(int count, CardType type = CardType.INVALID) =>
			new CustomTask((g, c, s, t, st) =>
			{
				for (int i = 0; i < count; i++)
					GoldwingMinionsCardsGen.AddToHand(c, s, GoldwingMinionsCardsGen.RandomCard(g,
						p => p.Class == CardClass.DRUID && (type == CardType.INVALID || p.Type == type)));
			});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [END_010] Twilight Timereaver - Choose One - Set the Attack of all other minions to 1; or Health to 1.
			cards["END_010"] = new CardDef(new Power());
			cards["END_010a"] = new CardDef(new Power { PowerTask = EnchantOtherMinions("END_010ae") });
			cards["END_010ae"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(1)) });
			cards["END_010b"] = new CardDef(new Power { PowerTask = EnchantOtherMinions("END_010be") });
			cards["END_010be"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) });

			// [JAIL_201] Secret Ingredient - Choose One - Give your hero +2 Attack this turn; or get a random Druid card.
			cards["JAIL_201"] = new CardDef(new Power());
			cards["JAIL_201a"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("JAIL_201ae1", EntityType.HERO) });
			cards["JAIL_201ae1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });
			cards["JAIL_201b"] = new CardDef(new Power { PowerTask = RandomDruidCards(1) });

			// [EDR_872] Spark of Life - Choose One - Discover a Mage spell; or Discover a Druid spell.
			cards["EDR_872"] = new CardDef(new Power());
			cards["EDR_872A"] = new CardDef(new Power
			{
				PowerTask = GoldwingMinionsCardsGen.Discover(p => p.Type == CardType.SPELL, only: CardClass.MAGE)
			});
			cards["EDR_872B"] = new CardDef(new Power
			{
				PowerTask = GoldwingMinionsCardsGen.Discover(p => p.Type == CardType.SPELL, only: CardClass.DRUID)
			});

			// [SW_422] Sow the Soil - Choose One - Give your minions +1 Attack; or Summon a 2/2 Treant.
			// Replays: SW_422b (+1 Attack) is the first option, SW_422a (Treant) the second.
			cards["SW_422"] = new CardDef(new Power());
			cards["SW_422a"] = new CardDef(new Power { PowerTask = new SummonTask("SW_422t") });
			cards["SW_422b"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("SW_422e", EntityType.MINIONS) });
			cards["SW_422e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [EDR_848] Photosynthesis - Restore #6 Health. Get 3 random Druid spells. (Replays: a targeted heal.)
			cards["EDR_848"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new HealTask(6, EntityType.TARGET),
					RandomDruidCards(3, CardType.SPELL))
			});

			// [TOY_886] Endgame - Resurrect your last Demon that died.
			cards["TOY_886"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable last = c.GraveyardZone.LastOrDefault(p =>
						p is Minion && p.Card.IsRace(Race.DEMON) && SelfCondition.IsDead.Eval(p));
					if (last != null)
						GoldwingMinionsCardsGen.Summon(g, c, s, last.Card);
				})
			});

			// [TOY_037] Hidden Objects - Discover a Secret. Set its Cost to (1).
			cards["TOY_037"] = new CardDef(new Power
			{
				PowerTask = GoldwingMinionsCardsGen.Discover(p => p[GameTag.SECRET] == 1,
					afterPick: new AddEnchantmentTask("TOY_037e", EntityType.TARGET))
			});
			cards["TOY_037e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			// [RLK_547] Prismatic Elemental - Battlecry: Discover a spell from any class. It costs (1) less.
			cards["RLK_547"] = new CardDef(new Power
			{
				PowerTask = GoldwingMinionsCardsGen.Discover(p => p.Type == CardType.SPELL, anyClass: true,
					afterPick: new AddEnchantmentTask("RLK_547e", EntityType.TARGET))
			});
			cards["RLK_547e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
		}
	}
}
