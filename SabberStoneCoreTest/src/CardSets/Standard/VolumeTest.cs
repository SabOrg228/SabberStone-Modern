// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// The most played cards (spells, ranked spells, big minions).
	/// Every effect goes through the public path: Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class VolumeTest
	{
		// ---------------- WW_818 Cactus Construct ----------------

		[Fact]
		public void CactusConstruct_DiscoversATwoCostMinion_AndSummonsAOneTwoCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "WW_818");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(2, c.Cost);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(picked.Card.Id, copy.Card.Id);
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(2, copy.Health);
		}

		// ---------------- BAR_314 Condemn (Rank 1) ----------------

		[Fact]
		public void Condemn_RankOne_DealsOneToEnemyMinionsOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			game.Player1.BaseMana = 3;
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_314");
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void Condemn_UpgradesToRankTwoAtFiveMana_AndDealsTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			game.Player1.BaseMana = 4;
			CardPlayTestHelper.Hand(game, "BAR_314");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(5, game.Player1.BaseMana);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "BAR_314");
			IPlayable upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_314t");
			CardPlayTestHelper.Play(game, upgraded);
			Assert.Equal(2, theirs.Damage);
		}

		[Fact]
		public void Condemn_RankTwoUpgradesToRankThreeAtTenMana_AndDealsThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			game.Player1.BaseMana = 9;
			CardPlayTestHelper.Hand(game, "BAR_314t");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(10, game.Player1.BaseMana);
			IPlayable upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_314t2");
			CardPlayTestHelper.Play(game, upgraded);
			Assert.Equal(3, theirs.Damage);
		}

		// ---------------- BAR_319 Wicked Stab (Rank 1) ----------------

		[Fact]
		public void WickedStab_RankOne_DealsTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			game.Player1.BaseMana = 3;
			CardPlayTestHelper.PlayFromHand(game, "BAR_319", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void WickedStab_UpgradesToRankTwoAtFiveMana_AndDealsFour()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			game.Player1.BaseMana = 4;
			CardPlayTestHelper.Hand(game, "BAR_319");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(5, game.Player1.BaseMana);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "BAR_319");
			IPlayable upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_319t");
			CardPlayTestHelper.Play(game, upgraded, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void WickedStab_RankTwoUpgradesToRankThreeAtTenMana_AndDealsSix()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			game.Player1.BaseMana = 9;
			CardPlayTestHelper.Hand(game, "BAR_319t");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(10, game.Player1.BaseMana);
			IPlayable upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_319t2");
			CardPlayTestHelper.Play(game, upgraded, game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		// ---------------- CATA_303 Purifying Breath ----------------

		[Fact]
		public void PurifyingBreath_Kill_RestoresFiveToTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player2.Hero.Damage = 10;
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CATA_303", croc);
			Assert.True(DrawAndTargetFixture.Dead(croc));
			Assert.Equal(25, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void PurifyingBreath_Survivor_DoesNotHealTheEnemyHero()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player2.Hero.Damage = 10;
			Minion tough = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			tough.Health = 10;
			CardPlayTestHelper.PlayFromHand(game, "CATA_303", tough);
			Assert.False(DrawAndTargetFixture.Dead(tough));
			Assert.Equal(5, tough.Damage);
			Assert.Equal(20, game.Player2.Hero.Health);
		}

		// ---------------- CATA_723 Drakeadon Mongrel ----------------

		[Fact]
		public void DrakeadonMongrel_IsAnEightSixDragon_AndLeavesTwoFourCostMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion mongrel = FixtureGameBuilder.PlayMinion(game, "CATA_723");
			Assert.Equal(8, mongrel.AttackDamage);
			Assert.Equal(6, mongrel.Health);
			Assert.True(mongrel.Card.IsRace(Race.DRAGON));
			FixtureGameBuilder.Kill(game, mongrel);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(4, m.Card.Cost));
		}

		// ---------------- DED_513 Defias Leper ----------------

		[Fact]
		public void DefiasLeper_HoldingAShadowSpell_DealsTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, DiscountFixture.ShadowSpell);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable leper = CardPlayTestHelper.Hand(game, "DED_513");
			CardPlayTestHelper.Play(game, leper, yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(3, ((Minion)leper).AttackDamage);
			Assert.Equal(2, ((Minion)leper).Health);
		}

		[Fact]
		public void DefiasLeper_WithoutAShadowSpell_HasNoTarget()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable leper = CardPlayTestHelper.Hand(game, "DED_513");
			Assert.Null(CardPlayTestHelper.PlayOption(game, leper, yeti));
			Assert.Null(CardPlayTestHelper.PlayOption(game, leper, game.Player2.Hero));
			CardPlayTestHelper.Play(game, leper);
			Assert.True(leper.Zone is SabberStoneCore.Model.Zones.BoardZone);
			Assert.Equal(0, yeti.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- EDR_060 Ward of Earth ----------------

		[Fact]
		public void WardOfEarth_GainsFiveArmor_AndSummonsATauntFiveCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "EDR_060");
			Assert.Equal(5, game.Player1.Hero.Armor);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(5, summoned.Card.Cost);
			Assert.True(summoned.HasTaunt);
		}

		// ---------------- EDR_233 Spirits of the Forest ----------------

		[Fact]
		public void SpiritsOfTheForest_ChoiceOne_SummonsThreeTwoThreeTauntWolves()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "EDR_233", null, 1);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Minion[] wolves = BoardAndWeaponFixture.BoardOf(game.Player1, "EX1_tk11");
			Assert.Equal(3, wolves.Length);
			Assert.All(wolves, m =>
			{
				Assert.Equal(2, m.AttackDamage);
				Assert.Equal(3, m.Health);
				Assert.True(m.HasTaunt);
			});
		}

		[Fact]
		public void SpiritsOfTheForest_ChoiceTwo_SummonsTwoFourThreeWindfuryTokens()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "EDR_233", null, 2);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Minion[] tokens = BoardAndWeaponFixture.BoardOf(game.Player1, "EDR_233t2");
			Assert.Equal(2, tokens.Length);
			Assert.All(tokens, m =>
			{
				Assert.Equal(4, m.AttackDamage);
				Assert.Equal(3, m.Health);
				Assert.True(m.HasWindfury);
			});
		}

		// ---------------- JAIL_312 Contraband Wands ----------------

		[Fact]
		public void ContrabandWands_GetsThreeArcaneMissiles()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_312");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal("Arcane Missiles", p.Card.Name);
			});
		}

		// ---------------- NX2_020 Cannibalize ----------------

		[Fact]
		public void Cannibalize_RestoresTheDestroyedMinionsHealthToFriendlyCharacters()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			game.Player2.Hero.Damage = 10;
			Minion hurt = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			hurt.Damage = 4;
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "NX2_020", theirs);
			Assert.True(DrawAndTargetFixture.Dead(theirs));
			Assert.Equal(25, game.Player1.Hero.Health);
			Assert.Equal(0, hurt.Damage);
			Assert.Equal(20, game.Player2.Hero.Health);
		}

		// ---------------- SW_108 First Flame ----------------

		[Fact]
		public void FirstFlame_DealsTwo_AndAddsASecondFlameThatDealsTwoMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SW_108", yeti);
			Assert.Equal(2, yeti.Damage);
			IPlayable second = Assert.Single(game.Player1.HandZone);
			Assert.Equal("SW_108t", second.Card.Id);
			CardPlayTestHelper.Play(game, second, yeti);
			Assert.Equal(4, yeti.Damage);
		}

		// ---------------- SW_442 Void Shard ----------------

		[Fact]
		public void VoidShard_DealsFourWithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			IPlayable shard = CardPlayTestHelper.Hand(game, "SW_442");
			Assert.True(shard.HasLifeSteal);
			CardPlayTestHelper.Play(game, shard, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(24, game.Player1.Hero.Health);
		}

		// ---------------- TIME_611 Timestop ----------------

		[Fact]
		public void Timestop_DealsThree_AndFreezesBothEnemyMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TIME_611", game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.True(a.IsFrozen);
			Assert.True(b.IsFrozen);
			Assert.False(mine.IsFrozen);
		}

		[Fact]
		public void Timestop_FreezesExactlyTwoOfThreeEnemyMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion[] theirs =
			{
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti),
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti),
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti)
			};
			CardPlayTestHelper.PlayFromHand(game, "TIME_611", game.Player2.Hero);
			Assert.Equal(2, theirs.Count(m => m.IsFrozen));
		}

		// ---------------- TIME_712 Dethrone ----------------

		[Fact]
		public void Dethrone_WithoutCombo_OnlyDestroysTheMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TIME_712", yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void Dethrone_Combo_AlsoSummonsAnEightCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Coin);
			CardPlayTestHelper.PlayFromHand(game, "TIME_712", yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
            RandomCostSummonAssertions.AssertRandomCostMinions(
                game.Player1.BoardZone.ToArray(), expectedCount: 1, cost: 8, "Dethrone Combo");
		}

		// ---------------- SW_439 Vibrant Squirrel ----------------

		[Fact]
		public void VibrantSquirrel_IsATwoOneBeast()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion squirrel = FixtureGameBuilder.PlayMinion(game, "SW_439");
			Assert.Equal(2, squirrel.AttackDamage);
			Assert.Equal(1, squirrel.Health);
			Assert.True(squirrel.Card.IsRace(Race.BEAST));
		}

		[Fact]
		public void VibrantSquirrel_Deathrattle_ShufflesFourAcorns_ThatSummonASquirrelWhenDrawn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1);
			Minion squirrel = CardPlayTestHelper.Board(game.Player1, "SW_439");
			FixtureGameBuilder.Kill(game, squirrel);
			Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_439t"));
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_439t"));
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "SW_439t2"));
		}
	}
}
