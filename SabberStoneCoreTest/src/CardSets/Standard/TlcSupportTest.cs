// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TlcSupportTest
	{
		[Fact]
		public void RelicMiner_DestroysTopCardAndDiscoversItsRarity()
		{
			Game game = FixtureGameBuilder.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "EX1_563");
			FixtureGameBuilder.PlayMinion(game, "TLC_109");
			Assert.Same(game.Player1.GraveyardZone, deck[1].Zone);
			Assert.Same(deck[0], Assert.Single(game.Player1.DeckZone));
			Card[] offers = CardPlayTestHelper.ChoiceCards(game).ToArray();
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Equal(Rarity.LEGENDARY, card.Rarity));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Same(game.Player1.HandZone, picked.Zone);
		}

		[Fact]
		public void RelicMiner_OffersNoDiscoverWithAnEmptyDeck()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.ClearDeck(game.Player1);

			Minion miner = FixtureGameBuilder.PlayMinion(game, "TLC_109");

			Assert.Same(miner, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(7, game.Player1.RemainingMana);
			Assert.Empty(game.Player1.DeckZone);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void HatcheryHelper_BuffsOtherMinionsAtTwoAttackOrLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion small = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion large = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Minion source = FixtureGameBuilder.PlayMinion(game, "TLC_233");
			Assert.Equal(3, small.AttackDamage);
			Assert.Equal(4, small.Health);
			Assert.True(small.HasTaunt);
			Assert.Equal(3, large.AttackDamage);
			Assert.Equal(2, large.Health);
			Assert.False(large.HasTaunt);
			Assert.Equal(2, source.AttackDamage);
			Assert.Equal(3, source.Health);
		}

		[Fact]
		public void VaultBreaker_DiscountsOnlyTheDiscoveredCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "TLC_483");
			IPlayable bystander = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "GIFT_02");
			int frostbolt = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(card => card.Id == "CS2_024");
			IPlayable chosen = CardPlayTestHelper.Pick(game, frostbolt);
			Assert.Equal(1, chosen.Cost);
			Assert.Equal(4, bystander.Cost);
		}

		[Fact]
		public void Knockback_CountsOneActionForMultipleCardsShuffledTogether()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TLC_517", target);
			Assert.Equal(1, target.Damage);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "BRM_007", friendly);
			CardPlayTestHelper.PlayFromHand(game, "TLC_517", target);
			Assert.Equal(3, target.Damage);
		}

		[Fact]
		public void Bugsquasher_OnlyTargetsTypedEnemyMinions()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion typed = CardPlayTestHelper.Board(game.Player2, "EX1_563");
			Minion untyped = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "EX1_563");
			IPlayable bug = CardPlayTestHelper.Hand(game, "TLC_633");
			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.Source == bug && (option.Target == untyped || option.Target == friendly));
			CardPlayTestHelper.Play(game, bug, typed);
			Assert.Equal(6, typed.Damage);
			Assert.Equal(0, untyped.Damage);
			Assert.Equal(0, friendly.Damage);
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 5)]
		public void SilithidQueen_BuffsHeroForOneTurnWhenKindredIsActive(bool kindred, int heroAttack)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			if (kindred)
				FixtureGameBuilder.PlayMinion(game, "CS2_120");
			CardPlayTestHelper.PassRound(game);
			Minion queen = FixtureGameBuilder.PlayMinion(game, "TLC_903");
			Assert.True(queen.IsRush);
			Assert.Equal(heroAttack, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}
	}
}
