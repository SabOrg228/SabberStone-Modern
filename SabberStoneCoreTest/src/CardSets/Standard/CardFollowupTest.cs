// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class CardFollowupTest
	{
		[Fact]
		public void MadamGoya_DoubledBattlecryDoesNotSwapAnAlreadyShuffledTargetAgain()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "LOE_077"); // Brann: the original replay used Rude Awakening.
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "CFM_672", target);

			Assert.Same(game.Player1.DeckZone, target.Zone);
			Assert.DoesNotContain(target, game.Player1.BoardZone);
			Assert.Single(game.Player1.DeckZone);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_182");
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(game.Hash(), clone.Hash());
		}

		[Fact]
		public void MadamGoya_DoesNotLeaveTheSelectedMinionInTwoZones()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion selected = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "CFM_672", selected);

			Assert.Same(game.Player1.DeckZone, selected.Zone);
			Assert.DoesNotContain(selected, game.Player1.BoardZone);
			Assert.Equal(2, game.Player1.BoardZone.Count); // Goya plus the swapped-in deck minion.
		}

		[Fact]
		public void MadamGoya_ReplayDeckOrderDoesNotLeaveStonesplinterTroggOnBoard()
		{
			Game game = FixtureGameBuilder.NewGame();
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1,
				"EX1_396", "DAL_078", "LOE_047", "VAN_EX1_577", "EDR_469", "WW_376",
				"WON_125", "DINO_402", "VAN_CS2_186", "EX1_564", "GVG_112", "VAN_EX1_080");
			CardPlayTestHelper.Board(game.Player1, "EDR_102");
			CardPlayTestHelper.Board(game.Player1, "DAL_741");
			Minion target = (Minion)CardPlayTestHelper.Hand(game, "GVG_067");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			CardPlayTestHelper.Play(game, target);
			target.Damage = 1;
			Assert.True(target.HasPlayedHigherCostWhileHeld);

			CardPlayTestHelper.PlayFromHand(game, "CFM_672", target);

			Assert.Same(game.Player1.DeckZone, target.Zone);
			Assert.DoesNotContain(target, game.Player1.BoardZone);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "VAN_EX1_080");
			Assert.Equal(1, game.Player1.DeckZone.Count(card => card.Card.Id == "GVG_067"));
		}

		[Fact]
		public void Shudderwock_ReplayingDoppelgangsterDoesNotUseAnUnsupportedEntity()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			game.Player1.BaseMana = 20;

			CardPlayTestHelper.PlayFromHand(game, "CFM_668");
			CardPlayTestHelper.PlayFromHand(game, "GIL_820");

			Assert.Equal(3, game.Player1.BoardZone.Count(minion => minion.Card.Id == "GIL_820"));
			Assert.Equal(3, game.Player1.BoardZone.Count(minion => minion.Card.Id.StartsWith("CFM_668")));
			Assert.Equal(6, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion => Assert.Same(game.Player1, minion.Controller));
		}

		[Fact]
		public void Soularium_FleetingCardRemovedFromHandByDeathrattleDoesNotCrashAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168", "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "BOT_568");
			Minion reaper = CardPlayTestHelper.Board(game.Player1, "BOT_267");

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", reaper);
			CardPlayTestHelper.EndTurn(game);

			Assert.Empty(game.Player1.HandZone);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "BOT_267");
		}

		[Fact]
		public void DiamondSpellstone_WithNoDeadMinionsDoesNotIndexAnEmptyGraveyard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);

			CardPlayTestHelper.PlayFromHand(game, "LOOT_507");

			Assert.Empty(game.Player1.BoardZone);
			Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "LOOT_507");
		}

		[Fact]
		public void Devolve_TransformedOpponentMinionKeepsItsController()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion opponent = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "CFM_696");

			Assert.Single(game.Player2.BoardZone);
			Assert.Same(game.Player2, game.Player2.BoardZone[0].Controller);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion == opponent);
		}

		[Fact]
		public void Devolve_WhenSelectedEntityCardTypeDiffersKeepsOpponentController()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion opponent = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			// Preserve the public Devolve action while exercising the constructor path:
			// the live entity is a minion but its selected card metadata is a spell.
			opponent.Card = Cards.FromId("CS2_029");

			CardPlayTestHelper.PlayFromHand(game, "CFM_696");

			Assert.Single(game.Player2.BoardZone);
			Assert.Same(game.Player2, game.Player2.BoardZone[0].Controller);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Type == CardType.MINION);
		}

		[Fact]
		public void UnearthedRaptor_CopiesADeathrattleGrantedByAPublicEnchantment()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player1, "OG_145");
			Minion source = CardPlayTestHelper.Board(game.Player1, "TLC_465");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", source);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(target.AppliedEnchantments,
				enchantment => enchantment.Card.Id == "TLC_465e");
			Assert.True(target.HasDeathrattle);
			Minion raptor = (Minion)CardPlayTestHelper.PlayFromHand(game, "LOE_019", target);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", raptor);
			CardPlayTestHelper.EndTurn(game);

			Assert.Contains(game.Player1.GraveyardZone, card => card == raptor);
			Assert.True(target.AppliedEnchantments.Count(enchantment => enchantment.Card.Id == "TLC_465e") >= 2,
				"The copied Twining Tendrils deathrattle must run when the Raptor dies.");
		}

		[Fact]
		public void SplittingImage_WhenEventTargetIsHeroDoesNotCastItAsMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player2, "TRL_532");
			CardPlayTestHelper.PlayFromHand(game, "CFM_648");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "TRL_400");
			CardPlayTestHelper.EndTurn(game);

			Minion littleFriend = game.Player1.BoardZone.Single(minion => minion.Card.Id == "CFM_648t");
			// Mosh'Ogg's first random branch redirects the attack to the hero.  This
			// is the replay seed that exposed SummonCopyTask's Hero-to-Minion cast.
			game.SetRandomSeed(0);
			int expectedDamage = game.Player2.Hero.Damage + littleFriend.AttackDamage;
			CardPlayTestHelper.Attack(game, littleFriend, game.Player2.BoardZone.Single());

			Assert.All(game.Player2.BoardZone, minion => Assert.Same(game.Player2, minion.Controller));
			Assert.DoesNotContain(game.Player2.BoardZone, minion => minion.Card.Type != CardType.MINION);
			Assert.Contains(game.Player2.SecretZone, secret => secret.Card.Id == "TRL_400");
			Assert.Single(game.Player2.BoardZone);
			Assert.Equal(expectedDamage, game.Player2.Hero.Damage);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(game.Hash(), clone.Hash());
		}
	}
}
