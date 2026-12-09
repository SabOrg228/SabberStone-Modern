// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SoulTest
	{
		private const string Fragment = "SCH_307t";

		[Fact]
		public void SpiritJailerShufflesTwoFragments()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			FixtureGameBuilder.PlayMinion(game, "SCH_700");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, Fragment));
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Theory]
		[InlineData(false, 2)]
		[InlineData(true, 1)]
		public void SoulShearDealsThreePlusSpellDamageAndShufflesTwoFragments(bool spellDamage, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			if (spellDamage)
				FixtureGameBuilder.PlayMinion(game, "CS2_142");
			IPlayable shear = CardPlayTestHelper.Hand(game, "SCH_701");

			Assert.Null(CardPlayTestHelper.PlayOption(game, shear, game.Player2.Hero));
			CardPlayTestHelper.Play(game, shear, target);

			Assert.Equal(health, target.Health);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, Fragment));
		}

		[Fact]
		public void MaliciaSummonsOneRushSoulPerFragmentWithoutConsumingThem()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, Fragment, "CS2_182", Fragment);

			FixtureGameBuilder.PlayMinion(game, "SCH_703");

			Minion[] souls = game.Player1.BoardZone.Where(m => m.Card.Id == "SCH_703t").ToArray();
			Assert.Equal(2, souls.Length);
			Assert.All(souls, soul =>
			{
				Assert.True(soul.IsRush);
				Assert.Equal(3, soul.AttackDamage);
				Assert.Equal(3, soul.Health);
			});
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, Fragment));
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 5)]
		public void LapidaryConsumesOneFragmentForFiveAttackThisTurn(bool withFragment, int attack)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, withFragment ? new[] { Fragment, "CS2_182", Fragment } : new[] { "CS2_182" });

			FixtureGameBuilder.PlayMinion(game, "SCH_704");

			Assert.Equal(attack, game.Player1.Hero.AttackDamage);
			Assert.Equal(withFragment ? 1 : 0, CardPlayTestHelper.Count(game.Player1.DeckZone, Fragment));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void OgremancerSummonsBeforeAnOpposingSpellResolves()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "SCH_710");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "SCH_710t"));
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_025");

			Minion skeleton = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "SCH_710t");
			Assert.Equal(2, skeleton.AttackDamage);
			Assert.Equal(1, skeleton.Health);
			Assert.True(skeleton.HasTaunt);
		}

		[Fact]
		public void ElekkRemembersBothPlayersSpellsAndKeepsCloneMemorySeparate()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion elekk = FixtureGameBuilder.PlayMinion(game, "SCH_714");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			// The lethal spell is played before the Deathrattle.
			CardPlayTestHelper.PlayFromHand(game, "CS2_076", elekk);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_076", (Minion)clone.IdEntityDic[elekk.Id]);

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_024"));
			Assert.Equal(2, CardPlayTestHelper.Count(clone.Player1.DeckZone, "CS2_024"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_076"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_029"));
			Assert.Equal(0, CardPlayTestHelper.Count(clone.Player1.DeckZone, "CS2_029"));
		}
	}
}
