// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class StormwindTest
	{
		[Fact]
		public void SW_024_Lothar_AttacksAtEndOfTurnAndGainsThreeThreeWhenTheTargetDies()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player2, "CS2_172");
			Minion lothar = (Minion)CardPlayTestHelper.PlayFromHand(game, "SW_024");

			CardPlayTestHelper.EndTurn(game);

			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(10, lothar.AttackDamage);
			Assert.Equal(7, lothar.Health);
			Assert.Equal(10, lothar.BaseHealth);
		}

		[Fact]
		public void SW_035_ChargedCall_OffersOneCostMinionsAndSummonsThePick()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);

			CardPlayTestHelper.PlayFromHand(game, "SW_035");

			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(1, card.Cost);
			});
			Card chosen = CardPlayTestHelper.ChoiceCards(game)[0];
			CardPlayTestHelper.Pick(game, 0);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(chosen.Id, summoned.Card.Id);
		}

		[Fact]
		public void SW_045_AuctioneerJaxon_TradePresentsADeckDiscover()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "SW_045");
			IPlayable tradeable = CardPlayTestHelper.Hand(game, "EX1_002");
			CardPlayTestHelper.Deck(game.Player1, "CS2_172", "CS2_182");
			PlayerTask trade = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(option.Source, tradeable));

			Assert.True(game.Process(trade));
			Assert.NotNull(game.Player1.Choice);
			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == picked.Card.Id);
		}

		[Fact]
		public void SW_057_PackageRunner_RequiresEightCardsInHandToAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion runner = (Minion)CardPlayTestHelper.PlayFromHand(game, "SW_057");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Hand(game, "CS2_172");
			game.AuraUpdate();

			Assert.DoesNotContain(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, runner));
			CardPlayTestHelper.Hand(game, "CS2_172");
			game.AuraUpdate();
			Assert.Contains(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(option.Source, runner) && ReferenceEquals(option.Target, enemy));
		}

		[Fact]
		public void SW_109_ClumsyCourier_CastsTheHighestCostSpell()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			game.Player2.Hero.Damage = 5;
			CardPlayTestHelper.Hand(game, "CS2_062");

			CardPlayTestHelper.PlayFromHand(game, "SW_109");

			Assert.Equal(3, enemy.Damage);
			Assert.Equal(8, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SW_315_AllianceBannerman_BuffsMinionsInHandAndDrawsAMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Minion held = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_062");
			CardPlayTestHelper.Deck(game.Player1, "CS2_172");
			int heldAttack = held.AttackDamage;
			int heldHealth = held.Health;

			CardPlayTestHelper.PlayFromHand(game, "SW_315");

			Assert.Equal(heldAttack + 1, held.AttackDamage);
			Assert.Equal(heldHealth + 1, held.Health);
			Minion drawn = Assert.Single(game.Player1.HandZone.Where(card => card.Card.Id == "CS2_172").Cast<Minion>());
			Assert.Equal(4, drawn.AttackDamage);
			Assert.Equal(3, drawn.Health);
			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void SW_419_OracleOfElune_CopiesAPlayedTwoCostMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(game.Player1, "SW_419");

			CardPlayTestHelper.PlayFromHand(game, "CS2_172");

			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == "CS2_172"));
		}

		[Fact]
		public void SW_432_KodoMount_BuffsTheTargetAndSummonsAKodoOnDeath()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SW_432", target);
			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(7, target.Health);
			Assert.True(target.IsRush);

			FixtureGameBuilder.Kill(game, target);

			Minion kodo = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SW_432t", kodo.Card.Id);
			Assert.Equal(4, kodo.AttackDamage);
			Assert.Equal(2, kodo.Health);
			Assert.True(kodo.IsRush);
		}

		[Fact]
		public void SW_437_Composting_GivesADeathrattleThatDrawsOneCard()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Deck(game.Player1, "CS2_172");

			CardPlayTestHelper.PlayFromHand(game, "SW_437");
			FixtureGameBuilder.Kill(game, target);

			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_172");
		}

		[Fact]
		public void SW_445_Psyfiend_DamagesBothHeroesAfterAShadowSpell()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "SW_445");
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			game.Player1.Hero.Damage = 4;
			game.Player2.Hero.Damage = 5;

			CardPlayTestHelper.PlayFromHand(game, "CS2_003");

			Assert.Equal(6, game.Player1.Hero.Damage);
			Assert.Equal(7, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SW_457_LeatherworkingKit_ThreeDeadBeastsDrawABuffedBeastAndLoseDurability()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Weapon kit = (Weapon)CardPlayTestHelper.PlayFromHand(game, "SW_457");
			CardPlayTestHelper.Deck(game.Player1, "CS2_172", "CS2_182");
			Minion first = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Minion second = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Minion third = CardPlayTestHelper.Board(game.Player1, "CS2_172");

			FixtureGameBuilder.Kill(game, first);
			FixtureGameBuilder.Kill(game, second);
			FixtureGameBuilder.Kill(game, third);

			Assert.Equal(2, kit.Durability);
			Minion drawn = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_172"));
			Assert.Equal(4, drawn.AttackDamage);
			Assert.Equal(3, drawn.Health);
		}
	}
}
