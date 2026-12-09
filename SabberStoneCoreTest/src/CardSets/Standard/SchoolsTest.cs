// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SchoolsTest
	{
		[Fact]
		public void SchoolHistory_CountsSpellCastFromDeck()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_024");
			var wisdom = CardPlayTestHelper.Hand(game, "TTN_085");
			CardPlayTestHelper.PlayFromHand(game, "TLC_438");
			Assert.Equal(4, wisdom.Cost);
		}

		[Fact]
		public void SchoolHistory_IsCopiedAndIndependentInClone()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "TTN_085");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(4, clone.Player1.HandZone.Single(p => p.Card.Id == "TTN_085").Cost);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_024", clone.Player2.Hero);
			Assert.Equal(3, clone.Player1.HandZone.Single(p => p.Card.Id == "TTN_085").Cost);
			Assert.Equal(4, game.Player1.HandZone.Single(p => p.Card.Id == "TTN_085").Cost);
		}

		[Fact]
		public void Schools_CountDistinctSchoolsForCostAndBattlecry()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_182");
			var wisdom = CardPlayTestHelper.Hand(game, "TTN_085");
			Assert.Equal(5, wisdom.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(4, wisdom.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(4, wisdom.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(3, wisdom.Cost);
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TTN_478");
			Assert.Equal(3, enemy.Damage);
			CardPlayTestHelper.Play(game, wisdom);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Schools_DoNotCountOpponentsSpells()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TTN_478");
			Assert.Equal(2, enemy.Damage);
		}
	}
}
