// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Tripwires and Blight.</summary>
	public class TripwireTest
	{
		[Fact]
		public void ArcaneTripwire_DealsFourSplitAndShufflesTwoSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_881");
			Assert.Equal(4, game.Player2.Hero.Damage + first.Damage + second.Damage);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "JAIL_881t"));
		}

		[Fact]
		public void BeastTripwire_SummonsAFiveCostBeastAndShufflesTwoSpells()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_879");
			Minion beast = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(5, beast.Card.Cost);
			Assert.True(beast.Card.IsRace(Race.BEAST));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "JAIL_879t"));
		}

		[Fact]
		public void LivingPlague_AttacksOnHeroesShuffleBlightsInsteadOfDamaging()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion plague = FixtureGameBuilder.PlayMinion(game, "JAIL_443");
			CardPlayTestHelper.ClearDeck(game.Player2);
			int attack = plague.AttackDamage;
			CardPlayTestHelper.Attack(game, plague, game.Player2.Hero);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(attack, CardPlayTestHelper.Count(game.Player2.DeckZone, "JAIL_443t"));
		}
	}
}
