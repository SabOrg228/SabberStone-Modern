// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TidesTest
	{
		[Fact]
		public void AncientKrakenbane_DealsFiveOnlyAfterThreeSpellsHeld()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_074");
			for (int i = 0; i < 3; i++) CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Contains(game.Player1.Options(), option => option.Source == held && option.Target == game.Player2.Hero);
			CardPlayTestHelper.Play(game, held, game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Shellshot_DealsThreeThenTwoThenOneAcrossEnemyMinions()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TID_075"));
			Assert.Equal(6, first.Damage + second.Damage);
			Assert.Equal(7, first[GameTag.HEALTH]);
			Assert.Equal(7, second[GameTag.HEALTH]);
		}

		[Fact]
		public void HeraldOfLight_HealsAllFriendlyCharactersAfterHolySpellHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion damaged = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			damaged.Damage = 2;
			game.Player1.Hero.Damage = 5;
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_085");
			CardPlayTestHelper.PlayFromHand(game, "CS1_130", enemy);
			CardPlayTestHelper.Play(game, held);
			Assert.Equal(0, damaged.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(3, enemy.Damage);
		}

		[Fact]
		public void HeraldOfChaos_GainsRushAfterFelSpellHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_706");
			CardPlayTestHelper.PlayFromHand(game, "AV_277");
			CardPlayTestHelper.Play(game, held);
			Assert.True(((Minion)held).IsRush);
		}

		[Fact]
		public void LadyNazjar_FireFormDamagesTargetAndAdjacentMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_709");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal("TID_709t2", held.Card.Id);
			CardPlayTestHelper.Play(game, held, target);
			Assert.Equal(2, left.Damage);
			Assert.Equal(5, target.Damage);
			Assert.Equal(2, right.Damage);
		}

		[Fact]
		public void LadyNazjar_FrostFormGivesEightArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_709");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal("TID_709t3", held.Card.Id);
			CardPlayTestHelper.Play(game, held);
			Assert.Equal(8, game.Player1.Hero.Armor);
		}

		[Fact]
		public void LadyNazjar_ArcaneFormReducesEverySpellInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_709");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_029");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_563");
			CardPlayTestHelper.PlayFromHand(game, "CS2_022", enemy);
			Assert.Equal("TID_709t", held.Card.Id);
			Assert.Equal(4, spell.Cost);
			CardPlayTestHelper.Play(game, held);
			Assert.Same(game.Player1.BoardZone, held.Zone);
			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void Snapdragon_BuffsOnlyBattlecryMinionsInDeck()
		{
			Game game = FixtureGameBuilder.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "TID_074", "CS2_182");
			Minion battlecry = (Minion)deck[0];
			Minion vanilla = (Minion)deck[1];
			int attack = battlecry.AttackDamage;
			int health = battlecry.Health;
			int vanillaAttack = vanilla.AttackDamage;
			int vanillaHealth = vanilla.Health;
			FixtureGameBuilder.PlayMinion(game, "TID_710");
			Assert.Equal(attack + 1, battlecry.AttackDamage);
			Assert.Equal(health + 1, battlecry.Health);
			Assert.Equal(vanillaAttack, vanilla.AttackDamage);
			Assert.Equal(vanillaHealth, vanilla.Health);
		}

		[Fact]
		public void HeraldOfShadows_StealsTwoHealthAfterShadowSpellHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable held = CardPlayTestHelper.Hand(game, "TID_717");
			int sourceHealth = Cards.FromId("TID_717").Health;
			int targetHealth = target[GameTag.HEALTH];
			CardPlayTestHelper.PlayFromHand(game, "BE_071");
			Assert.Equal(1, target.Damage);
			CardPlayTestHelper.Play(game, held, target);
			Assert.Equal(sourceHealth + 2, ((Minion)held).Health);
			Assert.Equal(targetHealth - 2, target[GameTag.HEALTH]);
		}

		[Fact]
		public void Immolate_DestroysOpponentCardsStillHeldAfterThreeOwnerTurns()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable doomed = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TID_718");
			for (int i = 0; i < 2; i++)
			{
				CardPlayTestHelper.PassRound(game);
				Assert.Same(game.Player2.HandZone, doomed.Zone);
			}
			CardPlayTestHelper.PassRound(game);
			Assert.Same(game.Player2.GraveyardZone, doomed.Zone);
		}

		[Fact]
		public void CommanderUlthok_UsesOpponentCardsHealthForOnlyTheNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable opponentCard = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TID_719");
			Assert.Equal(1, opponentCard[GameTag.CARD_COSTS_HEALTH]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, opponentCard[GameTag.CARD_COSTS_HEALTH]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, opponentCard[GameTag.CARD_COSTS_HEALTH]);
		}

		[Fact]
		public void CommanderUlthok_LocationInOpponentHand_UsesHealthToo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable location = CardPlayTestHelper.Hand(game, "NX2_036", game.Player2);
			Assert.Equal(CardType.LOCATION, location.Card.Type);
			CardPlayTestHelper.PlayFromHand(game, "TID_719");
			Assert.Equal(1, location[GameTag.CARD_COSTS_HEALTH]);
			CardPlayTestHelper.EndTurn(game);
			// A LOCATION is a Minion, so HasTaunt reads the Minion slots of the hand aura,
			// and building the opponent's options must not index past the aura array.
			Assert.False(((Character)location).HasTaunt);
			Assert.NotEmpty(game.CurrentPlayer.Options());
		}
	}
}
