// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>simple compositions of Escape from Violet Hold.</summary>
	public class SimpleTest
	{
		[Fact]
		public void ScrambleForGear_GainsArmorAndShufflesFiveGears()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_386");
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(5, CardPlayTestHelper.Count(game.Player1.DeckZone, "JAIL_386t"));
		}

		[Fact]
		public void ScarletBruiser_NoNeutralDeck_GetsADiscountedPaladinCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, seed: 251953);
			CardPlayTestHelper.Deck(game.Player1, "CS2_093", "CS2_092");
			Minion bruiser = CardPlayTestHelper.Board(game.Player1, "JAIL_328");
			FixtureGameBuilder.Kill(game, bruiser);
			Assert.Contains(game.Player1.HandZone, p =>
				p.Card.Class == CardClass.PALADIN && p.Cost == System.Math.Max(0, p.Card.Cost - 2));
		}

		[Fact]
		public void UnshackleSoul_DestroysTheTarget()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_433", target);
			Assert.True(target.ToBeDestroyed || target.Zone is GraveyardZone);
		}

		[Fact]
		public void Annihilation_DestroysAllAndSummonsBottomDemons()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, "EX1_306", "EX1_306", BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_510");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal("EX1_306", m.Card.Id));
		}

		[Fact]
		public void VigilantSentry_NoNeutralDeck_SummonsTwoCopies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_093");
			FixtureGameBuilder.PlayMinion(game, "JAIL_035");
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "JAIL_035"));
		}

		[Fact]
		public void GetawayHogdriver_TwoMinions_GainsCharge()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			Minion hog = FixtureGameBuilder.PlayMinion(game, "JAIL_462");
			Assert.Equal(1, hog[GameTag.CHARGE]);
			Assert.False(hog.IsExhausted);
		}

		[Fact]
		public void Vama_DestroysNonPaladinMinionsOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion paladin = CardPlayTestHelper.Board(game.Player1, "BAR_873");
			Minion neutral = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "JAIL_118");
			Assert.Contains(paladin, game.Player1.BoardZone);
			Assert.True(neutral.ToBeDestroyed || neutral.Zone is GraveyardZone);
		}

		[Fact]
		public void InfestTheScullery_HeroAttackRaisesTheCost()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, game.Player1.NumHeroAttacksThisGame);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_200");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(3, m.Card.Cost));
		}

		[Fact]
		public void GullibleGuard_IsPlayable()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion guard = FixtureGameBuilder.PlayMinion(game, "JAIL_703");
			Assert.Contains(guard, game.Player1.BoardZone);
		}

		[Fact]
		public void BreakoutArchitect_DiscoversAnExpensiveSpellThatCastsTwice()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_123");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(offers, c => Assert.True(c.Type == CardType.SPELL && c.Cost >= 5));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked.AppliedEnchantments, e => e.Card.Id == "JAIL_123e");
		}

		[Fact]
		public void SpitefulChef_TenMana_SummonsSixCostTaunt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_507");
			Minion summoned = game.Player1.BoardZone.FirstOrDefault(m => m.Card.Id != "JAIL_507");
			Assert.NotNull(summoned);
			Assert.Equal(6, summoned.Card.Cost);
			Assert.True(summoned.HasTaunt);
		}

		[Fact]
		public void SpireSecurity_FiveCostSpell_DealsFiveSplitDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_032");
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_379");
			Assert.Equal(5, first.Damage + second.Damage);
		}

		[Fact]
		public void ScrappyDefender_DeckHasAtLeastTwentyFiveCards_HasFiveExtraAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 25).ToArray());
			Minion defender = FixtureGameBuilder.PlayMinion(game, "JAIL_311");
			Assert.Equal(7, defender.AttackDamage);
		}

		[Fact]
		public void Hexmarshal_DeckStartedWithoutSpells_GetsADiscountedSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "JAIL_806");
			IPlayable spell = Assert.Single(game.Player1.HandZone);
			Assert.True(spell.Card.Type == CardType.SPELL && spell.Card.Cost >= 5);
			Assert.Equal(spell.Card.Cost - 5, spell.Cost);
		}

		[Fact]
		public void Hexmarshal_StillCountsAStartingSpellAfterHagathaTransformsIt()
		{
			var deck = TestUtils.VanillaDeck();
			deck[deck.Count / 2] = Cards.FromId("MIS_701");
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, p1Deck: deck);
			FixtureGameBuilder.PlayMinion(game, "TOY_504");
			Assert.Single(game.Player1.HandZone, card => card.Card.Id.StartsWith("TOY_504t/MIS_701/"));
			CardPlayTestHelper.PassRound(game);

			FixtureGameBuilder.PlayMinion(game, "JAIL_806");

			IPlayable spell = Assert.Single(game.Player1.HandZone, card => card is Spell);
			Assert.Equal(spell.Card.Cost, spell.Cost);
		}

		[Fact]
		public void ReleaseTheBeasts_BuffsHandMinionsAndLegendariesExtra()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			var normal = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			var legendary = (Minion)CardPlayTestHelper.Hand(game, "EX1_014");
			int legendaryAttack = legendary.AttackDamage;
			int legendaryHealth = legendary.Health;
			CardPlayTestHelper.PlayFromHand(game, "JAIL_387");
			Assert.Equal(5, normal.AttackDamage);
			Assert.Equal(6, normal.Health);
			Assert.Equal(legendaryAttack + 3, legendary.AttackDamage);
			Assert.Equal(legendaryHealth + 2, legendary.Health);
		}

		[Fact]
		public void SolitaryPrisoner_EmptyBoardCostsTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			IPlayable prisoner = CardPlayTestHelper.Hand(game, "JAIL_204");
			Assert.Equal(2, prisoner.Cost);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			game.AuraUpdate();
			Assert.Equal(5, prisoner.Cost);
		}

		[Fact]
		public void RecklessDetective_DeathrattleGivesDetectivesClothes()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion detective = CardPlayTestHelper.Board(game.Player1, "JAIL_447");
			FixtureGameBuilder.Kill(game, detective);
			IPlayable clothes = game.Player1.HandZone.FirstOrDefault(p => p.Card.Id == "JAIL_447t");
			Assert.NotNull(clothes);
			Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, clothes, target);
			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(9, target.Health);
			Assert.True(target[GameTag.RUSH] > 0);
		}
	}
}
