// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// "your next X costs less", next-turn cost taxes and costs that follow the game state.
	/// </summary>
	public class KindlingElementalCostTest
	{
		// ---------------- BAR_854 Kindling Elemental ----------------

		[Fact]
		public void KindlingElemental_NextElementalCostsOneLess_OnlyOnce()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable first = CardPlayTestHelper.Hand(game, MinionPlayFixture.Elemental);
			IPlayable second = CardPlayTestHelper.Hand(game, MinionPlayFixture.Elemental);
			IPlayable croc = CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "BAR_854");
			Assert.Equal(1, first.Cost);
			Assert.Equal(2, croc.Cost);
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(2, second.Cost);
		}

		// ---------------- TTN_095 Aqua Archivist ----------------

		[Fact]
		public void AquaArchivist_NextElementalCostsTwoLess()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable first = CardPlayTestHelper.Hand(game, MinionPlayFixture.Elemental);
			IPlayable second = CardPlayTestHelper.Hand(game, MinionPlayFixture.Elemental);
			FixtureGameBuilder.PlayMinion(game, "TTN_095");
			Assert.Equal(0, first.Cost);
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(2, second.Cost);
		}

		// ---------------- CS3_008 Bloodsail Deckhand ----------------

		[Fact]
		public void BloodsailDeckhand_NextWeaponCostsOneLess()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			IPlayable axe = CardPlayTestHelper.Hand(game, "CS2_106"); // Fiery War Axe (2)
			FixtureGameBuilder.PlayMinion(game, "CS3_008");
			Assert.Equal(1, axe.Cost);
		}

		// ---------------- REV_841 Anonymous Informant ----------------

		[Fact]
		public void AnonymousInformant_NextSecretCostsZero()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable first = CardPlayTestHelper.Hand(game, "EX1_287");  // Counterspell (3)
			IPlayable second = CardPlayTestHelper.Hand(game, "EX1_289"); // Ice Barrier (3)
			FixtureGameBuilder.PlayMinion(game, "REV_841");
			Assert.Equal(0, first.Cost);
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(3, second.Cost);
		}

		// ---------------- JAM_006 Cold Feet ----------------

		[Fact]
		public void ColdFeet_EnemyMinionsCostFiveMoreOnTheirNextTurn_ThenNormal()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			IPlayable enemyYeti = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti, game.Player2);
			IPlayable enemySpell = CardPlayTestHelper.Hand(game, MinionPlayFixture.Moonfire, game.Player2);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAM_006"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(9, enemyYeti.Cost);
			Assert.Equal(0, enemySpell.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, enemyYeti.Cost);
		}

		// ---------------- JAIL_307 Crowd Control ----------------

		[Fact]
		public void CrowdControl_DeckOfTwentyFive_CostsTwoLess()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			IPlayable card = CardPlayTestHelper.Hand(game, "JAIL_307");
			DiscardFixture.FillDeck(game.Player1, 25);
			game.AuraUpdate();
			Assert.Equal(3, card.Cost);
			DiscardFixture.FillDeck(game.Player1, 24);
			game.AuraUpdate();
			Assert.Equal(5, card.Cost);
		}

		[Fact]
		public void CrowdControl_DealsTwoToAllMinionsTwice()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_307"));
			Assert.Equal(4, friendly.Damage);
			Assert.Equal(4, enemy.Damage);
		}

		// ---------------- GDB_305 Solar Flare ----------------

		[Fact]
		public void SolarFlare_CostsOneLessPerElemental_AndHitsAllEnemies()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable flare = CardPlayTestHelper.Hand(game, "GDB_305");
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Elemental);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Elemental);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			game.AuraUpdate();
			Assert.Equal(3, flare.Cost);
			CardPlayTestHelper.Play(game, flare);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- SCH_623 Cutting Class ----------------

		[Fact]
		public void CuttingClass_CostsLessPerWeaponAttack_AndDrawsTwo()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable card = CardPlayTestHelper.Hand(game, "SCH_623");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106"); // Fiery War Axe 3/2
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}
	}
}
