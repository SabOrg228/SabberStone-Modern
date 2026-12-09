// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Public-path coverage for the Kindred repeat marker.</summary>
	public class KindredTest
	{
		private static void PlayedLastTurn(Game game, string id, ICharacter target = null)
		{
			CardPlayTestHelper.PlayFromHand(game, id, target);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
		}

		private static int KindredMarkers(Game game) =>
			game.Player1.AppliedEnchantments?.Count(e => e.Card.Id == "TLC_251e") ?? 0;

		[Fact]
		public void PrimalfinChallenger_KindredSummonsTheEffectTwiceAndConsumesOneMarker()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			PlayedLastTurn(game, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);

			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			Assert.Equal(1, KindredMarkers(game));
			FixtureGameBuilder.PlayMinion(game, "TLC_429");

			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "TLC_429t"));
			Assert.Equal(0, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_NonKindredEffectDoesNotConsumeTheMarker()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			PlayedLastTurn(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);

			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			FixtureGameBuilder.PlayMinion(game, "TLC_429");

			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "TLC_429t"));
			Assert.Equal(1, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_TwoMarkersApplyToTwoIndependentKindredEffects()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			PlayedLastTurn(game, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);

			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			Assert.Equal(2, KindredMarkers(game));

			FixtureGameBuilder.PlayMinion(game, "TLC_429");
			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "TLC_429t"));
			Assert.Equal(1, KindredMarkers(game));

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			FixtureGameBuilder.PlayMinion(game, "TLC_429");
			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "TLC_429t"));
			Assert.Equal(0, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_CausticFumesRepeatsOnlyTheKindredDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion previousTarget = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			PlayedLastTurn(game, "TLC_447", previousTarget);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Senjin);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);

			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			CardPlayTestHelper.PlayFromHand(game, "TLC_447", enemy);

			Assert.DoesNotContain(enemy, game.Player2.BoardZone);
			Assert.Equal(4, friendly.Damage);
			Assert.Equal(0, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_HandDiscountDoesNotConsumeTheMarker()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			PlayedLastTurn(game, BoardAndWeaponFixture.Croc);
			IPlayable challenger = CardPlayTestHelper.Hand(game, "TLC_251");
			CardPlayTestHelper.Play(game, challenger);

			IPlayable ravager = CardPlayTestHelper.Hand(game, "TLC_366");
			Assert.Equal(4, ravager.Cost);
			Assert.Equal(1, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_CryosleepRepeatsOnlyTheAdditionalDraw()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			PlayedLastTurn(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_231", "CS2_231", "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			int damage = game.Player2.Hero.Damage;
			CardPlayTestHelper.PlayFromHand(game, "TLC_440", game.Player2.Hero);
			Assert.Equal(damage + 4, game.Player2.Hero.Damage);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Single(game.Player1.DeckZone);
			Assert.Equal(0, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_VolcanicThrasherBuffsOneDrawnSpellTwice()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			PlayedLastTurn(game, MinionPlayFixture.Elemental);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_029", BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			FixtureGameBuilder.PlayMinion(game, "TLC_223");
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(2, deck[0].AppliedEnchantments.Count(e => e.Card.Id == "TLC_223e"));
			game.Player1.UsedMana = 0;
			int damage = game.Player2.Hero.Damage;
			CardPlayTestHelper.Play(game, deck[0], game.Player2.Hero);
			Assert.Equal(damage + 10, game.Player2.Hero.Damage);
			Assert.Equal(0, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_HybridizationDiscountsEachDrawnMinionTwice()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			PlayedLastTurn(game, "CS2_009", CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti));
			var deck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Croc, "CS2_122", BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_251");
			CardPlayTestHelper.PlayFromHand(game, "TLC_236");
			Assert.Equal(new[] { 0, 0, 1, 2 }, deck.Select(card => card.Cost).ToArray());
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Empty(game.Player1.DeckZone);
			Assert.Equal(0, KindredMarkers(game));
		}

		[Fact]
		public void PrimalfinChallenger_CloneKeepsMarkerStateIndependent()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			PlayedLastTurn(game, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			CardPlayTestHelper.PlayFromHand(game, "TLC_251");

			Game clone = game.Clone(resetRandomSeed: false);
			FixtureGameBuilder.PlayMinion(clone, "TLC_429");

			Assert.Equal(4, CardPlayTestHelper.Count(clone.Player1.BoardZone, "TLC_429t"));
			Assert.Equal(0, KindredMarkers(clone));
			Assert.Equal(1, KindredMarkers(game));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "TLC_429t"));
		}
	}
}
