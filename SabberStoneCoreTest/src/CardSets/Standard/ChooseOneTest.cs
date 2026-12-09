// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ChooseOneTest
	{
		[Theory]
		[InlineData(1, 3, 2)]
		[InlineData(2, 2, 3)]
		public void GVG_030_ChooseOneAddsAttackOrHealth(int choice, int attack, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			Minion roboCub = (Minion)CardPlayTestHelper.PlayFromHand(game, "GVG_030", chooseOne: choice);

			Assert.Equal(attack, roboCub.AttackDamage);
			Assert.Equal(health, roboCub.Health);
			Assert.True(roboCub.HasTaunt);
		}

		[Fact]
		public void GVG_032_ChooseOneGivesBothPlayersAnEmptyCrystal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			game.Player1.BaseMana = 4;
			game.Player2.BaseMana = 4;

			CardPlayTestHelper.PlayFromHand(game, "GVG_032", chooseOne: 1);

			Assert.Equal(5, game.Player1.BaseMana);
			Assert.Equal(5, game.Player2.BaseMana);
			Assert.Equal(1, game.Player1.RemainingMana);
			Assert.Equal(4, game.Player2.RemainingMana);
		}

		[Fact]
		public void GVG_032_ChooseOneMakesBothPlayersDraw()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "GVG_032", chooseOne: 2);

			Assert.Equal("CS2_182", Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Equal("CS2_182", Assert.Single(game.Player2.HandZone).Card.Id);
		}

		[Fact]
		public void GVG_041_ChooseOneSummonsFiveWisps()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "GVG_041", chooseOne: 2);

			Assert.Equal(5, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_231"));
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(1, minion.AttackDamage);
				Assert.Equal(1, minion.Health);
			});
		}

		[Fact]
		public void GVG_041_ChooseOneGivesTargetFiveFiveAndTaunt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "GVG_041", target, chooseOne: 1);

			Assert.Equal(9, target.AttackDamage);
			Assert.Equal(10, target.Health);
			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void OG_202_ChooseOneSummonsATwoTwoSlime()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "OG_202", chooseOne: 1);

			Minion slime = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "OG_202c");
			Assert.Equal(2, slime.AttackDamage);
			Assert.Equal(2, slime.Health);
		}

		[Fact]
		public void OG_202_ChooseOneGainsAnEmptyCrystal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			game.Player1.BaseMana = 4;

			CardPlayTestHelper.PlayFromHand(game, "OG_202", chooseOne: 2);

			Assert.Equal(5, game.Player1.BaseMana);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void CFM_308_ChooseOneGrantsArmorOrRefreshesMana(int choice)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "CFM_308", chooseOne: choice);

			if (choice == 1)
			{
				Assert.Equal(10, game.Player1.Hero.Armor);
				Assert.Equal(10, game.Player1.UsedMana);
				Assert.Equal(0, game.Player1.RemainingMana);
			}
			else
			{
				Assert.Equal(0, game.Player1.Hero.Armor);
				Assert.Equal(0, game.Player1.UsedMana);
				Assert.Equal(10, game.Player1.RemainingMana);
			}
		}

		[Fact]
		public void CFM_602_ChooseOneSummonsTheFirstJadeGolem()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "CFM_602", chooseOne: 1);

			Minion golem = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "CFM_712_t01");
			Assert.Equal(1, golem.AttackDamage);
			Assert.Equal(1, golem.Health);
		}

		[Fact]
		public void CFM_602_ChooseOneShufflesThreeCopiesIntoItsDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "CFM_602", chooseOne: 2);

			Assert.Equal(4, game.Player1.DeckZone.Count);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "CFM_602"));
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void OG_047_ChooseOneGivesHeroAttackOrArmor(int choice)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "OG_047", chooseOne: choice);

			Assert.Equal(choice == 1 ? 4 : 0, game.Player1.Hero.AttackDamage);
			Assert.Equal(choice == 1 ? 0 : 8, game.Player1.Hero.Armor);
		}

		[Fact]
		public void OG_195_ChooseOneSummonsSevenWisps()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "OG_195", chooseOne: 1);

			Assert.Equal(7, CardPlayTestHelper.Count(game.Player1.BoardZone, "OG_195c"));
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(1, minion.AttackDamage);
				Assert.Equal(1, minion.Health);
			});
		}

		[Fact]
		public void OG_195_ChooseOneGivesFriendlyMinionsTwoTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			Minion first = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "OG_195", chooseOne: 2);

			Assert.Equal(6, first.AttackDamage);
			Assert.Equal(7, first.Health);
			Assert.Equal(6, second.AttackDamage);
			Assert.Equal(7, second.Health);
		}

		[Theory]
		[InlineData(1, CardType.MINION)]
		[InlineData(2, CardType.SPELL)]
		public void LOE_115_ChooseOneDiscoversAMinionOrSpell(int choice, CardType type)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "LOE_115", chooseOne: choice);

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Equal(type, card.Type));
			ChooseTask pick = game.CurrentPlayer.Options().OfType<ChooseTask>().FirstOrDefault();
			Assert.NotNull(pick);
			IPlayable picked = game.IdEntityDic[Assert.Single(pick.Choices)];
			Assert.True(game.Process(pick));
			Assert.Equal(type, picked.Card.Type);
			Assert.Same(picked, Assert.Single(game.Player1.HandZone));
		}

		[Fact]
		public void TRL_254_ChooseOneBuffsTargetWithTwoFourAndTaunt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TRL_254", target, chooseOne: 1);

			Assert.Equal(6, target.AttackDamage);
			Assert.Equal(9, target.Health);
			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void TRL_254_ChooseOneSummonsTwoThreeTwoRaptors()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "TRL_254", chooseOne: 2);

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "TRL_254t"));
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(3, minion.AttackDamage);
				Assert.Equal(2, minion.Health);
			});
		}

		[Theory]
		[InlineData(1, "TRL_343at2", 1, 6, true, false, false, false, 0)]
		[InlineData(2, "TRL_343ct2", 1, 4, false, false, false, false, 1)]
		[InlineData(3, "TRL_343dt2", 1, 2, false, true, true, false, 0)]
		[InlineData(4, "TRL_343bt2", 4, 2, false, false, false, true, 0)]
		public void TRL_343_ChooseOneTransformsIntoTheSelectedForm(int choice, string form, int attack, int health,
			bool taunt, bool stealth, bool poisonous, bool rush, int spellPower)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "TRL_343", chooseOne: choice);
			Minion loti = Assert.Single(game.Player1.BoardZone);

			Assert.Equal(form, loti.Card.Id);
			Assert.Equal(attack, loti.AttackDamage);
			Assert.Equal(health, loti.Health);
			Assert.Equal(taunt, loti.HasTaunt);
			Assert.Equal(stealth, loti.HasStealth);
			Assert.Equal(poisonous, loti.Poisonous);
			Assert.Equal(rush, loti.IsRush);
			Assert.Equal(spellPower, loti.SpellPower);
		}

		[Fact]
		public void TRL_343_WithFandralTransformsIntoTheCombinedFourSixForm()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "OG_044");
			Assert.True(game.Player1.ChooseBoth);

			CardPlayTestHelper.PlayFromHand(game, "TRL_343");
			Minion loti = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TRL_343et1");

			Assert.Equal("TRL_343et1", loti.Card.Id);
			Assert.Equal(4, loti.AttackDamage);
			Assert.Equal(6, loti.Health);
			Assert.True(loti.HasTaunt);
			Assert.True(loti.IsRush);
			Assert.True(loti.Poisonous);
			Assert.True(loti.HasStealth);
			Assert.Equal(1, loti.SpellPower);
		}

		[Fact]
		public void DAL_350_ChooseOneDealsTwoDamageToTargetMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "DAL_350", target, chooseOne: 1);

			Assert.Equal(2, target.Damage);
			Assert.Equal(3, target.Health);
		}

		[Fact]
		public void DAL_350_ChooseOneRestoresFiveHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			game.Player1.Hero.Damage = 5;

			CardPlayTestHelper.PlayFromHand(game, "DAL_350", game.Player1.Hero, chooseOne: 2);

			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void GVG_065_ForgetfulAttackReroutesToAnotherLegalEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			Minion brute = (Minion)CardPlayTestHelper.PlayFromHand(game, "GVG_065");
			Minion declared = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion other = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayerTask endTurn = Assert.Single(game.CurrentPlayer.Options(), task => task.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(endTurn));
			endTurn = Assert.Single(game.CurrentPlayer.Options(), task => task.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(endTurn));
			Assert.Same(game.Player1, game.CurrentPlayer);
			Assert.False(brute.IsExhausted);
			game.SetRandomSeed(0);

			CardPlayTestHelper.Attack(game, brute, declared);

			Assert.Equal(0, declared.Damage);
			Assert.Equal(4, other.Damage + game.Player2.Hero.Damage);
		}
	}
}
