// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using System.Linq;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DeathsTest
	{
		[Fact]
		public void TreantDeathHistory_IsCopiedAndIsolatedBetweenGames()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			var treant = CardPlayTestHelper.Board(game.Player1, "SW_422t");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", treant);
			Game clone = game.Clone(resetRandomSeed: false);
			var second = CardPlayTestHelper.Board(clone.Player1, "SW_422t");
			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", second);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", second);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(clone);
			CardPlayTestHelper.PlayFromHand(game, "END_009");
			CardPlayTestHelper.PlayFromHand(clone, "END_009");
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == "END_009t"), m => Assert.Equal(3, m.AttackDamage));
			Assert.All(clone.Player1.BoardZone.Where(m => m.Card.Id == "END_009t"), m => Assert.Equal(4, m.AttackDamage));
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "END_009t"));
			Assert.Equal(2, clone.Player1.BoardZone.Count(m => m.Card.Id == "END_009t"));
		}

		[Theory]
		[InlineData(0)] [InlineData(2)]
		public void SplinteredReality_CountsOnlyFriendlyTreantDeaths(int deaths)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			for (int i = 0; i < deaths; i++) CardPlayTestHelper.Board(game.Player1, "SW_422t");
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.Board(game.Player2, "SW_422t");
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "END_009");
			var treants = game.Player1.BoardZone.Where(m => m.Card.Id == "END_009t").ToArray();
			Assert.Equal(2, treants.Length);
			Assert.All(treants, m => { Assert.Equal(2 + deaths, m.AttackDamage); Assert.Equal(2 + deaths, m.Health); });
		}

		[Theory]
		[InlineData(19, 21)]
		[InlineData(20, 1)]
		public void Aessina_TriggersOnlyAtTwentyFriendlyDeaths(int deaths, int enemyHealth)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
			CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029", "CS2_029");
			int remaining = deaths;
			while (remaining > 0)
			{
				int count = System.Math.Min(7, remaining);
				for (int i = 0; i < count; i++) CardPlayTestHelper.Board(game.Player1, "CS2_231");
				CardPlayTestHelper.PlayFromHand(game, "CS2_062");
				remaining -= count;
				CardPlayTestHelper.PassRound(game);
			}
			CardPlayTestHelper.PlayFromHand(game, "EDR_430");
			Assert.Equal(enemyHealth, game.Player2.Hero.Health);
		}

		[Fact]
		public void Reska_CountsBothPlayersDeathsAndStealsOnDeath()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT, CardClass.MAGE);
			var reska = CardPlayTestHelper.Hand(game, "WW_373");
			Assert.Equal(20, reska.Cost);
			for (int i = 0; i < 5; i++)
			{
				CardPlayTestHelper.Board(game.Player1, "CS2_231");
				CardPlayTestHelper.Board(game.Player2, "CS2_231");
			}
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			Assert.Equal(10, reska.Cost);
			CardPlayTestHelper.PassRound(game);
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, reska);
			var played = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "WW_373");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", played);
			Assert.Contains(enemy, game.Player1.BoardZone);
			Assert.DoesNotContain(enemy, game.Player2.BoardZone);
		}

		[Theory]
		[InlineData(0)]
		[InlineData(2)]
		public void Starsurge_CountsFriendlyDeathsOnly(int deaths)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			for (int i = 0; i < deaths; i++)
			{
				var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_231");
				CardPlayTestHelper.PlayFromHand(game, "CS2_008", friendly);
			}
			var enemyWisp = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", enemyWisp);
			var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "EDR_941", target);
			Assert.Equal(1 + deaths, target.Damage);
		}
	}
}
