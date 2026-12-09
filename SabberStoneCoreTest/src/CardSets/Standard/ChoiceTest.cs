// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Choose One cards, Discover with a cost change, random class cards and a resurrect.
	/// </summary>
	public class ChoiceTest
	{
		// ---------------- END_010 Twilight Timereaver ----------------

		[Fact]
		public void TwilightTimereaver_FirstChoice_SetsAttackOfOtherMinionsToOne()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion reaver = FixtureGameBuilder.PlayMinion(game, "END_010", 1);
			Assert.Equal(1, enemy.AttackDamage);
			Assert.Equal(1, friendly.AttackDamage);
			Assert.Equal(5, enemy.Health);
			Assert.Equal(5, reaver.AttackDamage);
		}

		[Fact]
		public void TwilightTimereaver_SecondChoice_SetsHealthOfOtherMinionsToOne()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion reaver = FixtureGameBuilder.PlayMinion(game, "END_010", 2);
			Assert.Equal(1, enemy.Health);
			Assert.Equal(4, enemy.AttackDamage);
			Assert.Equal(5, reaver.Health);
		}

		// ---------------- JAIL_201 Secret Ingredient ----------------

		[Fact]
		public void SecretIngredient_FirstChoice_GivesHeroTwoAttackThisTurn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_201"), null, 1);
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void SecretIngredient_SecondChoice_GetsARandomDruidCard()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_201"), null, 2);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardClass.DRUID, got.Card.Class);
		}

		// ---------------- EDR_872 Spark of Life ----------------

		[Theory]
		[InlineData(1, CardClass.MAGE)]
		[InlineData(2, CardClass.DRUID)]
		public void SparkOfLife_DiscoversAMageOrDruidSpell(int choice, CardClass cls)
		{
			Game game = MinionPlayFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EDR_872"), null, choice);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.True(Cards.IsClassCard(c, cls), c.Id);
			});
		}

		// ---------------- SW_422 Sow the Soil ----------------

		[Fact]
		public void SowTheSoil_FirstChoice_GivesYourMinionsPlusOneAttack()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SW_422"), null, 1);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(4, enemy.AttackDamage);
		}

		[Fact]
		public void SowTheSoil_SecondChoice_SummonsATreant()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SW_422"), null, 2);
			Minion treant = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SW_422t", treant.Card.Id);
		}

		// ---------------- EDR_848 Photosynthesis ----------------

		[Fact]
		public void Photosynthesis_RestoresSix_AndGetsThreeDruidSpells()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EDR_848"), game.Player1.Hero);
			Assert.Equal(4, game.Player1.Hero.Damage);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(CardClass.DRUID, p.Card.Class);
			});
		}

		// ---------------- TOY_886 Endgame ----------------

		[Fact]
		public void Endgame_ResurrectsYourLastDemonThatDied()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_065"));  // Voidwalker, Demon
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "AT_020"));   // Fearsome Doomguard, Demon
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti));
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_886"));
			Minion back = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("AT_020", back.Card.Id);
		}

		// ---------------- TOY_037 Hidden Objects ----------------

		[Fact]
		public void HiddenObjects_DiscoversASecret_ThatCostsOne()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_037"));
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.True(c[GameTag.SECRET] == 1));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, picked.Cost);
		}

		// ---------------- RLK_547 Prismatic Elemental ----------------

		[Fact]
		public void PrismaticElemental_DiscoversASpell_ThatCostsOneLess()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "RLK_547");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Equal(CardType.SPELL, c.Type));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			// A plain copy sits under the same auras (Solar Flare, for one, is cheaper per Elemental on the board).
			IPlayable copy = CardPlayTestHelper.Hand(game, picked.Card.Id);
			game.AuraUpdate();
			Assert.Equal(System.Math.Max(0, copy.Cost - 1), picked.Cost);
		}
	}
}
