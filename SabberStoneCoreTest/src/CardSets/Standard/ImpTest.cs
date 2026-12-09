// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Imp-formants and Follow the X.</summary>
	public class ImpTest
	{
		[Fact]
		public void KabalConspirator_PutsTwoImpFormantsIntoTheEnemyDeckThatSummonForTheOwner()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player2);
			Minion conspirator = CardPlayTestHelper.Board(game.Player1, "CAP_400");
			FixtureGameBuilder.Kill(game, conspirator);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.DeckZone, "CAP_400t2t"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CAP_400t2t");
		}

		[Fact]
		public void HarshSentence_PutsTwoImpFormantsAndRaisesEnemyMinionCosts()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player2);
			Minion enemy = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CAP_404");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.DeckZone, "CAP_400t2t"));
			game.AuraUpdate();
			Assert.Equal(enemy.Card.Cost + 2, enemy.Cost);
		}

		[Fact]
		public void CorruptConstable_MovesAnImpFormantToTheTopAndBuffsIt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player2);
			var imp = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CAP_400t2t"));
			game.Player2.DeckZone.Add(imp);
			FixtureGameBuilder.PlayMinion(game, "CAP_401");
			Assert.Same(imp, game.Player2.DeckZone.TopCard);
			Assert.Equal(5, imp.AttackDamage);
			Assert.Equal(5, imp.Health);
		}

		[Fact]
		public void FollowTheEvidence_RepeatsWhenTheChosenCardIsPlayed()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player2);
			IPlayable evidence = CardPlayTestHelper.Hand(game, "CS2_008");
			CardPlayTestHelper.PlayFromHand(game, "CAP_402");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.DeckZone, "CAP_400t2t"));
			CardPlayTestHelper.Play(game, evidence, game.Player2.Hero);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.DeckZone, "CAP_400t2t"));
		}

		[Fact]
		public void FrameJob_DestroysTwoAndPutsADiscoveredMinionOnTop()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			game.Player2.DeckZone.Add(Entity.FromCard(game.Player2, Cards.FromId(BoardAndWeaponFixture.Yeti)));
			CardPlayTestHelper.PlayFromHand(game, "CAP_403");
			Assert.False(game.Player2.BoardZone.Any(m => m.Card.Id == BoardAndWeaponFixture.Yeti || m.Card.Id == BoardAndWeaponFixture.Croc));
			Assert.NotNull(game.Player1.Choice);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(CardType.MINION, game.Player2.DeckZone.TopCard.Card.Type);
		}

		[Fact]
		public void FollowTheFootsteps_GivesTheEffectToAStolenStealthMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CAP_002");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(offers, c => Assert.True(c[GameTag.STEALTH] > 0));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(game.Player1.AppliedEnchantments,
				e => e.Card.Id == "CAP_002e" && e.ScriptTag1 == picked.Id);
		}

		[Fact]
		public void FollowTheGhosts_SummonsAGhostAndRepeatsForTheChosenCard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			IPlayable ghostCard = CardPlayTestHelper.Hand(game, "CS2_008");
			CardPlayTestHelper.PlayFromHand(game, "CAP_802");
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CAP_802t");
			CardPlayTestHelper.Play(game, ghostCard, game.Player2.Hero);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CAP_802t"));
		}
	}
}
