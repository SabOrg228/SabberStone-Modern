// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// cards unblocked by the 2026-11-02 pool decision: random and Discover effects use the engine's format pool.
	/// </summary>
	public class NatureStudiesPoolsTest
	{
		private static int MaxId(Game game) => game.IdEntityDic.Values.Max(e => e.Id);

		private static Minion[] NewMinions(Controller c, int before) =>
			c.BoardZone.Where(m => m.Id > before).ToArray();

		private static int CastSpellsOfCost(Game game, int before, int cost) =>
			game.IdEntityDic.Values.Count(e => e.Id > before && e is Spell s && s.Card.Cost == cost &&
				s.Card.Id != "MEND_100t" && (s.Zone?.Type == Zone.GRAVEYARD || s.Zone?.Type == Zone.SECRET));

		private static void AssertStudies(CardClass cls, string studies, Func<Card, bool> kind, string matching, string other)
		{
			Game game = CardPlayTestHelper.NewGame(cls);
			IPlayable next = CardPlayTestHelper.Hand(game, matching);
			IPlayable unrelated = CardPlayTestHelper.Hand(game, other);
			CardPlayTestHelper.PlayFromHand(game, studies);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.Equal(3, choices.Select(card => card.Id).Distinct().Count());
			Assert.All(choices, card => Assert.True(kind(card) && Cards.IsClassOrNeutral(card, cls), card.Id));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(Math.Max(0, picked.Card.Cost - 1), picked.Cost);
			Assert.Equal(next.Card.Cost - 1, next.Cost);
			Assert.Equal(unrelated.Card.Cost, unrelated.Cost);

			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Play(game, next, next.Card.Type == CardType.SPELL ? game.Player2.Hero : null);
			Assert.Equal(picked.Card.Cost, picked.Cost);
			IPlayable clonePicked = clone.Player1.HandZone.Single(p => p.Id == picked.Id);
			Assert.Equal(Math.Max(0, picked.Card.Cost - 1), clonePicked.Cost);
		}

		[Fact]
		public void NatureStudies_DiscoversSpell_NextSpellCostsOneLess()
			=> AssertStudies(CardClass.DRUID, "SCH_333", card => card.Type == CardType.SPELL, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);

		[Fact]
		public void DraconicStudies_DiscoversDragon_NextDragonCostsOneLess()
			=> AssertStudies(CardClass.PRIEST, "SCH_233", card => card.Type == CardType.MINION && card.IsRace(Race.DRAGON),
				BoardAndWeaponFixture.SmallDragon, BoardAndWeaponFixture.Yeti);

		[Fact]
		public void DemonicStudies_DiscoversDemon_NextDemonCostsOneLess()
			=> AssertStudies(CardClass.WARLOCK, "SCH_158", card => card.Type == CardType.MINION && card.IsRace(Race.DEMON),
				"CS2_065", BoardAndWeaponFixture.Yeti);

		[Fact]
		public void PrimordialStudies_DiscoversSpellDamageMinion_NextOneCostsOneLess()
			=> AssertStudies(CardClass.SHAMAN, "SCH_270", card => card.Type == CardType.MINION && card.SpellPower > 0,
				BoardAndWeaponFixture.Kobold, BoardAndWeaponFixture.Yeti);

		[Fact]
		public void Studies_DiscountIsNotSpentByOtherCardTypes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			IPlayable dragon = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.SmallDragon);
			CardPlayTestHelper.PlayFromHand(game, "SCH_233");
			CardPlayTestHelper.Pick(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(1, dragon.Cost);
		}

		[Fact]
		public void DiscoveryOfMagic_OffersSpellsOfUncastSchoolsFromAnyClass()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "TTN_476");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card =>
			{
				int school = card[GameTag.SPELL_SCHOOL];
				Assert.True(card.Type == CardType.SPELL && school >= 1 && school <= 7, card.Id);
				Assert.NotEqual(BoardAndWeaponFixture.Fire, school);
				Assert.NotEqual(3, school);
			});
			int before = game.Player1.HandZone.Count;
			CardPlayTestHelper.Pick(game);
			Assert.Equal(before + 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void DiscoveryOfMagic_PoolIsNotLimitedToOwnClass()
		{
			bool otherClass = false;
			for (int i = 0; i < 10 && !otherClass; i++)
			{
				Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
				for (int j = 0; j < i; j++)
					CardPlayTestHelper.PassRound(game);
				CardPlayTestHelper.PlayFromHand(game, "TTN_476");
				otherClass = CardPlayTestHelper.ChoiceCards(game).Any(card => !Cards.IsClassOrNeutral(card, CardClass.MAGE));
			}
			Assert.True(otherClass);
		}

		[Fact]
		public void ShadowedInformant_DiscoversOwnClassSpellBeforeFirstSwap()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "CATA_614");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.True(card.Type == CardType.SPELL && Cards.IsClassCard(card, CardClass.MAGE), card.Id));
		}

		[Fact]
		public void ShadowedInformant_SwapsClassAtOwnersTurnEndOnly()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			IPlayable informant = CardPlayTestHelper.Hand(game, "CATA_614");
			CardPlayTestHelper.EndTurn(game);
			var cls = (CardClass)informant[GameTag.TAG_SCRIPT_DATA_NUM_1];
			Assert.NotEqual(CardClass.INVALID, cls);
			Assert.NotEqual(CardClass.MAGE, cls);
			Assert.Contains(cls, Cards.HeroClasses);
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(cls, (CardClass)informant[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			CardPlayTestHelper.Play(game, informant);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.Type == CardType.SPELL && Cards.IsClassCard(card, cls), card.Id));

			IPlayable cloned = clone.Player1.HandZone.Single(p => p.Card.Id == "CATA_614");
			Assert.Equal(cls, (CardClass)cloned[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void JailhouseManastorm_SummonsMinionOfSpellCostForTheRestOfTheGame()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion manastorm = (Minion)CardPlayTestHelper.PlayFromHand(game, "JAIL_122");
			int before = MaxId(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Minion[] two = NewMinions(game.Player1, before);
			Assert.Single(two);
			Assert.Equal(2, two[0].Card.Cost);
			before = MaxId(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Minion[] zero = NewMinions(game.Player1, before);
			Assert.Single(zero);
			Assert.Equal(0, zero[0].Card.Cost);

			CardPlayTestHelper.PassRound(game);
			before = MaxId(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, manastorm);
			Assert.True(manastorm.IsDead || manastorm.Zone?.Type != Zone.PLAY);
			Minion[] four = NewMinions(game.Player1, before);
			Assert.Single(four);
			Assert.Equal(4, four[0].Card.Cost);
		}

		[Fact]
		public void JailhouseManastorm_IgnoresOpponentSpells()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_122");
			CardPlayTestHelper.EndTurn(game);
			int p1 = game.Player1.BoardZone.Count, p2 = game.Player2.BoardZone.Count;
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player1.Hero);
			Assert.Equal(p1, game.Player1.BoardZone.Count);
			Assert.Equal(p2, game.Player2.BoardZone.Count);
		}

		[Fact]
		public void Gorgonzormu_CheeseSummonsThreeMinionsOfItsLevel()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "VAC_955");
			IPlayable cheese = game.Player1.HandZone.Single(p => p.Card.Id == "VAC_955t");
			Assert.Equal(2, cheese.Cost);
			Assert.Equal(1, cheese[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			int before = MaxId(game);
			CardPlayTestHelper.Play(game, cheese);
			Minion[] summoned = NewMinions(game.Player1, before);
			Assert.Equal(3, summoned.Length);
			Assert.All(summoned, m => Assert.Equal(1, m.Card.Cost));
		}

		[Fact]
		public void Gorgonzormu_CheeseUpgradesAtOwnersTurnEnd()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			IPlayable cheese = CardPlayTestHelper.Hand(game, "VAC_955t");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, cheese[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, cheese[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, cheese[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Assert.Equal(2, cheese.Cost);
			Assert.Equal(2, clone.Player1.HandZone.Single(p => p.Card.Id == "VAC_955t")[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			int before = MaxId(game);
			CardPlayTestHelper.Play(game, cheese);
			Minion[] summoned = NewMinions(game.Player1, before);
			Assert.Equal(3, summoned.Length);
			Assert.All(summoned, m => Assert.Equal(3, m.Card.Cost));
		}

		[Fact]
		public void CultivatingSprite_BulbCastsThreeSpellsOfItsLevel()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "MEND_100");
			IPlayable bulb = game.Player1.HandZone.Single(p => p.Card.Id == "MEND_100t");
			Assert.Equal(3, bulb.Cost);
			Assert.Equal(1, bulb[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			int before = MaxId(game);
			CardPlayTestHelper.Play(game, bulb);
			Assert.True(CastSpellsOfCost(game, before, 1) >= 3);
		}

		[Fact]
		public void CultivatingSprite_BulbUpgradesAtOwnersTurnEnd()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			IPlayable bulb = CardPlayTestHelper.Hand(game, "MEND_100t");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, bulb[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Assert.Equal(3, bulb.Cost);
			int before = MaxId(game);
			CardPlayTestHelper.Play(game, bulb);
			Assert.True(CastSpellsOfCost(game, before, 2) >= 3);
		}

		[Fact]
		public void RitualOfTheNewMoon_SummonsTwoThreeCostMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			int before = MaxId(game);
			CardPlayTestHelper.PlayFromHand(game, "EDR_461");
			Minion[] summoned = NewMinions(game.Player1, before);
			Assert.Equal(2, summoned.Length);
			Assert.All(summoned, m => Assert.Equal(3, m.Card.Cost));
		}

		[Fact]
		public void RitualOfTheNewMoon_UpgradesAfterThreeSpellsInHand()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			IPlayable ritual = CardPlayTestHelper.Hand(game, "EDR_461");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(2, ritual[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			IPlayable full = game.Player1.HandZone.Single(p => p.Id == ritual.Id);
			Assert.Equal("EDR_461t", full.Card.Id);
			int before = MaxId(game);
			CardPlayTestHelper.Play(game, full);
			Minion[] summoned = NewMinions(game.Player1, before);
			Assert.Equal(2, summoned.Length);
			Assert.All(summoned, m => Assert.Equal(6, m.Card.Cost));
		}
	}
}
