// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class VileApothecaryTest
	{
		private const GameTag OwnSpellDamage = (GameTag)90065;

		[Fact]
		public void RLK_571_VileApothecary_AddsOneRandomConcoctionAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "RLK_571");
			CardPlayTestHelper.EndTurn(game);

			IPlayable concoction = Assert.Single(game.Player1.HandZone, p => p.Card.Id.StartsWith("RLK_570t"));
			Assert.Equal(CardType.SPELL, concoction.Card.Type);
			Assert.Equal(3, concoction.Cost);
		}

		[Fact]
		public void RLK_590_Sunwell_FillsTheHandAndDiscountsByOtherCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			for (int i = 0; i < 4; i++) CardPlayTestHelper.Hand(game, "CS2_168");
			IPlayable sunwell = CardPlayTestHelper.Hand(game, "RLK_590");
			Assert.Equal(5, sunwell.Cost);
			CardPlayTestHelper.Play(game, sunwell);

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(4, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_168"));
			Assert.Equal(6, game.Player1.HandZone.Count(p => p.Card.Type == CardType.SPELL));
		}

		[Fact]
		public void RLK_600_SunfireSmithing_EquipsFlambergeAndBuffsTheOnlyHandMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "RLK_600");

			Assert.Equal("RLK_600t", game.Player1.Hero.Weapon.Card.Id);
			Assert.Equal(4, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
			Assert.Equal(8, ((Minion)minion).AttackDamage);
			Assert.Equal(7, ((Minion)minion).Health);
		}

		[Fact]
		public void RLK_650_LingeringZombie_LeavesBothDeathrattleStages()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion zombie = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_650");
			FixtureGameBuilder.Kill(game, zombie);
			Minion disarmed = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "RLK_650t");
			Assert.Equal(1, disarmed.AttackDamage);
			Assert.Equal(1, disarmed.Health);

			FixtureGameBuilder.Kill(game, disarmed);
			Minion unarmed = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "RLK_650t2");
			Assert.Equal(1, unarmed.AttackDamage);
			Assert.Equal(1, unarmed.Health);
		}

		[Fact]
		public void RLK_654_Beetlemancy_FirstChoice_GainsTwelveArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "RLK_654", null, 1);

			Assert.Equal(12, game.Player1.Hero.Armor);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void RLK_654_Beetlemancy_SecondChoice_SummonsTwoTauntBeetles()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "RLK_654", null, 2);

			Minion[] beetles = game.Player1.BoardZone.Where(m => m.Card.Id == "RLK_654t").ToArray();
			Assert.Equal(2, beetles.Length);
			Assert.All(beetles, beetle =>
			{
				Assert.Equal(3, beetle.AttackDamage);
				Assert.Equal(3, beetle.Health);
				Assert.True(beetle.HasTaunt);
			});
		}

		[Fact]
		public void RLK_655_Wither_StealsFromTheTargetForEveryFriendlyUndead()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion undeadOne = CardPlayTestHelper.Board(game.Player1, "RLK_123");
			Minion undeadTwo = CardPlayTestHelper.Board(game.Player1, "RLK_650");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "RLK_655", target);

			Assert.Equal(3, undeadOne.AttackDamage);
			Assert.Equal(4, undeadOne.Health);
			Assert.Equal(2, undeadTwo.AttackDamage);
			Assert.Equal(2, undeadTwo.Health);
			Assert.Equal(2, target.AttackDamage);
			Assert.Equal(3, target.Health);
		}

		[Fact]
		public void RLK_815_ShadowWordUndeath_DealsTwoToEveryEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "RLK_815");

			Assert.Equal(2, enemy.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void RLK_815_ShadowWordUndeath_AddsTwoMoreAfterAFriendlyUndeadDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion dead = CardPlayTestHelper.Board(game.Player1, "RLK_123");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.Kill(game, dead);
			CardPlayTestHelper.PlayFromHand(game, "RLK_815");

			Assert.Equal(4, enemy.Damage);
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void RLK_817_ArcaneQuiver_GivesSpellDamageToTheDiscoveredArcaneSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "DS1_185");
			CardPlayTestHelper.PlayFromHand(game, "RLK_817");
			int index = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(card => card.Id == "DS1_185");
			Assert.True(index >= 0);
			IPlayable picked = CardPlayTestHelper.Pick(game, index);

			Assert.Equal("DS1_185", picked.Card.Id);
			IPlayable arcaneShot = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "DS1_185");
			CardPlayTestHelper.Play(game, arcaneShot, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
		}

		[Fact]
		public void RLK_820_HalduronBrightwing_BuffsArcaneSpellsInHandAndDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable arcaneHand = CardPlayTestHelper.Hand(game, "DS1_185");
			IPlayable fireHand = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, "DS1_185", "CS2_029").ToArray();
			CardPlayTestHelper.Hand(game, "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "RLK_820");

			Assert.Equal(1, arcaneHand[OwnSpellDamage]);
			Assert.Equal(0, fireHand[OwnSpellDamage]);
			Assert.Equal(1, deck[0][OwnSpellDamage]);
			Assert.Equal(0, deck[1][OwnSpellDamage]);
			CardPlayTestHelper.Play(game, arcaneHand, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			IPlayable drawnArcane = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "DS1_185");
			CardPlayTestHelper.Play(game, drawnArcane, game.Player2.Hero);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void RLK_829_GraveDigging_CostsOneAfterAFriendlyUndeadDiesAndDrawsTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182");
			Minion undead = CardPlayTestHelper.Board(game.Player1, "RLK_123");
			FixtureGameBuilder.Kill(game, undead);
			IPlayable digging = CardPlayTestHelper.Hand(game, "RLK_829");
			Assert.Equal(1, digging.Cost);
			CardPlayTestHelper.Play(game, digging);

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
		}

		[Fact]
		public void SCH_136_PowerWordFeast_BuffsAndRestoresTheTargetAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			target.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "SCH_136", target);

			Assert.Equal(6, target.AttackDamage);
			Assert.Equal(4, target.Health);
			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(7, target.Health);
			Assert.Equal(0, target.Damage);
		}
	}
}
