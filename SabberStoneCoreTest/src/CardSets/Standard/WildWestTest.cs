// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildWestTest
	{
		[Fact]
		public void WON_345_ValstannStaghelm_DeathrattleSummonsATauntFromTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_121");
			Minion staghelm = (Minion)CardPlayTestHelper.PlayFromHand(game, "WON_345");
			FixtureGameBuilder.Kill(game, staghelm);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CS2_121", summoned.Card.Id);
			Assert.True(summoned.HasTaunt);
			Assert.DoesNotContain(game.Player1.DeckZone, card => card.Card.Id == "CS2_121");
		}

		[Fact]
		public void WORK_017_SilvermoonBrochure_GivesPermanentPlusTwoPlusTwoAndTurnImmune()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable brochure = CardPlayTestHelper.Hand(game, "WORK_017");
			CardPlayTestHelper.Play(game, brochure, target);

			Assert.Equal(6, target.AttackDamage);
			Assert.Equal(7, target.Health);
			Assert.True(target.IsImmune);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, target.AttackDamage);
			Assert.Equal(7, target.Health);
			Assert.False(target.IsImmune);
		}

		[Fact]
		public void WORK_017_SilvermoonBrochure_FlipsAtEachTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			IPlayable brochure = CardPlayTestHelper.Hand(game, "WORK_017");

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("WORK_017t", brochure.Card.Id);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("WORK_017", brochure.Card.Id);
		}

		[Fact]
		public void WORK_019_CashCow_GetsACoinWhenItTakesDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion cow = (Minion)CardPlayTestHelper.PlayFromHand(game, "WORK_019");
			int coinsBefore = CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", cow);

			Assert.Equal(coinsBefore + 1, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
			Assert.Equal(3, cow.Damage);
		}

		[Fact]
		public void WORK_041_BusyPeon_DeathrattleDiscountsTheNextLocation()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion peon = (Minion)CardPlayTestHelper.PlayFromHand(game, "WORK_041");
			IPlayable location = CardPlayTestHelper.Hand(game, "WON_103");
			int originalCost = location.Card.Cost;
			FixtureGameBuilder.Kill(game, peon);

			Assert.Equal(originalCost - 2, location.Cost);
			CardPlayTestHelper.Play(game, location);
			IPlayable laterLocation = CardPlayTestHelper.Hand(game, "WON_103");
			Assert.Equal(originalCost, laterLocation.Cost);
		}

		[Fact]
		public void WW_322_SkeletonCrew_BattlecryExcavatesATreasureAtZeroCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable skeleton = CardPlayTestHelper.PlayFromHand(game, "WW_322");

			Assert.Equal(1, ExcavateMechanics.Total(game.Player1));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(0, game.Player1.HandZone[0].Cost);
			Assert.Equal(skeleton.Id, game.Player1.HandZone[0][GameTag.CREATOR]);
		}

		[Fact]
		public void WW_333_Howdyfin_WhenHandDropsBelowThree_GetsAMurloc()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_172");
			Minion howdyfin = (Minion)CardPlayTestHelper.PlayFromHand(game, "WW_333");

			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.HandZone, card => card.Card.IsRace(Race.MURLOC));
			Assert.Contains(howdyfin, game.Player1.BoardZone);
		}

		[Fact]
		public void WW_346_BlastTortoise_DealsItsAttackToEveryEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion tortoise = (Minion)CardPlayTestHelper.PlayFromHand(game, "WW_346");

			Assert.Equal(2, tortoise.AttackDamage);
			Assert.Equal(2, first.Damage);
			Assert.Equal(2, second.Damage);
			Assert.True(tortoise.HasTaunt);
		}

		[Fact]
		public void WW_359_SheriffBarrelbrim_OpensJailAtTwentyHealthOrLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.Hero.Damage = 11;
			CardPlayTestHelper.PlayFromHand(game, "WW_359");

			IPlayable jail = Assert.Single(game.Player1.HandZone);
			Assert.Equal("WW_359t", jail.Card.Id);
			Assert.Equal(CardType.LOCATION, jail.Card.Type);
		}

		[Fact]
		public void WW_359_SheriffBarrelbrim_DoesNotOpenJailAboveTwentyHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "WW_359");

			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "WW_359t");
		}

		[Fact]
		public void WW_359_BadlandsJail_ActivationMakesMinionDormantForThreeTurns()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.Hero.Damage = 11;
			CardPlayTestHelper.PlayFromHand(game, "WW_359");
			Location jail = Assert.IsType<Location>(CardPlayTestHelper.PlayFromHand(game, "WW_359t"));
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			PlayerTask activate = game.Player1.Options().First(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				ReferenceEquals(option.Source, jail) && ReferenceEquals(option.Target, target));
			Assert.True(game.Process(activate));
			Assert.True(target.Untouchable);
			Assert.Equal(1, target[GameTag.DORMANT]);

			CardPlayTestHelper.PassRound(game);
			Assert.True(target.Untouchable);
			CardPlayTestHelper.PassRound(game);
			Assert.True(target.Untouchable);
			CardPlayTestHelper.PassRound(game);
			Assert.False(target.Untouchable);
		}

		[Fact]
		public void WW_366_LivingHorizon_CostsOneLessForEachOtherCardInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable horizon = CardPlayTestHelper.Hand(game, "WW_366");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.Hand(game, "CS2_023");

			Assert.Equal(7, horizon.Cost);
			CardPlayTestHelper.Play(game, horizon);
			Assert.True(((Minion)horizon).HasTaunt);
			Assert.True(((Minion)horizon).HasDivineShield);
		}

		[Fact]
		public void WW_402_BlindeyeSharpshooter_SwitchesBetweenNagaAndSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "ETC_410", "CS2_024");
			Minion sharpshooter = (Minion)CardPlayTestHelper.PlayFromHand(game, "WW_402");
			IPlayable naga = CardPlayTestHelper.Hand(game, "ETC_410");

			CardPlayTestHelper.Play(game, naga);

			Assert.Equal(2, game.Player2.Hero.Damage);
			IPlayable frostbolt = Assert.Single(game.Player1.HandZone,
				card => card.Card.Id == "CS2_024");
			Assert.Contains(sharpshooter, game.Player1.BoardZone);

			CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);

			Assert.Equal(7, game.Player2.Hero.Damage);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "ETC_410");
		}
	}
}
