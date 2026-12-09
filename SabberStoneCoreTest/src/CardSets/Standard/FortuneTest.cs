// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// VAC_420.  The tests use CardPlayTestHelper's public Options -> Process
	/// path for both Narain and a transformed Fortune; deck setup is isolated to
	/// the fixture and never replaces the action under test.
	/// </summary>
	public class FortuneTest
	{
		[Theory]
		[InlineData(BoardAndWeaponFixture.Yeti, CardType.MINION)]
		[InlineData(BoardAndWeaponFixture.Fireball, CardType.SPELL)]
		[InlineData(BoardAndWeaponFixture.WarAxe, CardType.WEAPON)]
		[InlineData("ICC_833", CardType.HERO)]
		[InlineData("VAC_334", CardType.LOCATION)]
		public void Narain_GivesTwoFortunesWithTheFullTopCardIdentity(string topCardId, CardType topCardType)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, topCardId);

			FixtureGameBuilder.PlayMinion(game, "VAC_420");

			IPlayable[] fortunes = game.Player1.HandZone.ToArray();
			Assert.Equal(2, fortunes.Length);
			Assert.All(fortunes, fortune =>
			{
				Assert.Equal(topCardId, fortune.Card.Id);
				Assert.Equal(topCardType, fortune.Card.Type);
			});
		}

		[Fact]
		public void Fortune_TracksAChangedTopCardWithoutStaticCopies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "VAC_420");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Yeti));
			int[] fortuneIds = game.Player1.HandZone.Select(p => p.Id).ToArray();

			// Arcane Intellect draws Yeti and Crocolisk through the public
			// Options -> Game.Process path.  The real top card then becomes
			// Frostbolt, so both held Fortunes must update twice.
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Frostbolt));
			Assert.All(fortuneIds, id => Assert.Equal(BoardAndWeaponFixture.Frostbolt, game.IdEntityDic[id].Card.Id));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void EmptyDeck_LeavesFortunesAsUnplayableTokens()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			FixtureGameBuilder.PlayMinion(game, "VAC_420");

			IPlayable[] fortunes = game.Player1.HandZone.ToArray();
			Assert.Equal(2, fortunes.Length);
			Assert.All(fortunes, fortune => Assert.Equal("VAC_420t", fortune.Card.Id));
			Assert.DoesNotContain(game.Player1.Options(), option => fortunes.Contains(option.Source));
		}

		[Fact]
		public void PlayedFortune_DoesNotContinueTransformingAfterADeckChange()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(game, "VAC_420");
			IPlayable fortune = game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Yeti);

			CardPlayTestHelper.Play(game, fortune);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == BoardAndWeaponFixture.Yeti);

			// Mortal Coil costs one and draws Yeti after killing the Wisp.  The
			// real top card consequently becomes Frostbolt after the Fortune is
			// already in PLAY.
			CardPlayTestHelper.PlayFromHand(game, "EX1_302", enemy);

			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void PlayedFortune_BounceClearsTheDynamicMarker()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(game, "VAC_420");
			IPlayable fortune = game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Yeti);

			CardPlayTestHelper.Play(game, fortune);
			CardPlayTestHelper.PlayFromHand(game, "EX1_144", (Minion)fortune);
			IPlayable bounced = game.Player1.HandZone.Single(p => p.Id == fortune.Id);

			// This draw changes the deck top from Yeti to Frostbolt.  A bounced
			// Fortune is now an ordinary Yeti and must not follow that change.
			CardPlayTestHelper.PlayFromHand(game, "EX1_302", enemy);

			Assert.Contains(game.Player1.HandZone,
				p => p.Id == bounced.Id && p.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void FortuneMarker_ClonesWithResetRandomSeedFalse()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "VAC_420");

			Game clone = game.Clone(resetRandomSeed: false);

			Assert.Equal(game.Hash(), clone.Hash());
			Assert.Equal(2, CardPlayTestHelper.Count(clone.Player1.HandZone, BoardAndWeaponFixture.Yeti));
			string before = game.Hash();
			CardPlayTestHelper.PlayFromHand(clone, "CS2_023");
			Assert.Equal(before, game.Hash());
			Assert.Equal(2, CardPlayTestHelper.Count(clone.Player1.HandZone, "VAC_420t"));
		}
	}
}
