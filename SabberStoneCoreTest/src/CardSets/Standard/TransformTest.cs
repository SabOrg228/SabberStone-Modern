// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>"Cast 3 spells to turn into a minion".</summary>
	public class TransformTest
	{
		private static void CastThree(Game game)
		{
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
		}

		[Fact]
		public void MoltenGold_TransformsAfterThreeSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Hand(game, "JAIL_801");
			CastThree(game);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "JAIL_801t");
		}

		[Fact]
		public void Frostshatter_TransformsAfterThreeSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Hand(game, "JAIL_803");
			CastThree(game);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "JAIL_803t");
		}

		[Fact]
		public void Stormfury_TransformsAfterThreeSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Hand(game, "JAIL_805");
			CastThree(game);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "JAIL_805t");
		}
	}
}
