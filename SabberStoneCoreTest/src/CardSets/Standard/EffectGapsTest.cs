// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class EffectGapsTest
	{
		[Fact]
		public void SootSpewer_WithAnotherMechAddsARandomFireSpellAndHasSpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "GVG_096");
			CardPlayTestHelper.PlayFromHand(game, "GVG_123");

			IPlayable generated = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, generated.Card.Type);
			Assert.Equal(BoardAndWeaponFixture.Fire, generated.Card[GameTag.SPELL_SCHOOL]);

			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SootSpewer_WithoutAnotherMechDoesNotAddASpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "GVG_123");

			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void AlienEncounters_CountsEachDiscoverFromArchivistElysiana()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			IPlayable encounters = CardPlayTestHelper.Hand(game, "GDB_237");
			Assert.Equal(5, Cost(game, encounters));

			CardPlayTestHelper.PlayFromHand(game, "DAL_736");
			for (int i = 0; i < 5; i++)
			{
				HeroesTest.Pick(game, 0);
				Assert.Equal(4 - i, Cost(game, encounters));
			}
		}

		private static int Cost(Game game, IPlayable card)
		{
			game.AuraUpdate();
			return card.Cost;
		}
	}
}
