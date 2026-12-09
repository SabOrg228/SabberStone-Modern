// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// quests: Battle at the End Time, Reach Equilibrium, Defend the Dwarven District, Lost in the Park,
	/// The Forbidden Sequence, Enter the Lost City. Public path only.
	/// </summary>
	public class TheCoinQuestTest
	{
		private const string Coin = "GAME_005";
		private const string Moonfire = "CS2_008";          // 0 mana, 1 damage
		private const string ArcaneExplosion = "CS2_025";   // 2 mana, 1 damage to all enemy minions
		private const string HolySpell = "AV_330";          // 1 mana, Holy
		private const string ShadowSpell = "SW_041";        // 1 mana, Shadow (Sigil)

		private static Game NewGame(CardClass cls, CardClass opponent = CardClass.PRIEST) => BoardAndWeaponFixture.NewGame(cls, opponent);

		private static void Refill(Game game) => game.CurrentPlayer.UsedMana = 0;

		private static Spell QuestOf(Game game) => game.Player1.SecretZone.Quest;

		private static bool Offered(Game game, IPlayable card) => CardPlayTestHelper.PlayOption(game, card) != null;

		// ------------------------------------------------------------------ END_017

		[Fact]
		public void END_017_FillTheHandThenEmptyItGivesTickAndTock()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(Coin, 12).ToArray());
			CardPlayTestHelper.PlayFromHand(game, "END_017");
			Assert.Equal(0, QuestOf(game).QuestProgress);
			for (int i = 0; i < 8; i++)
				CardPlayTestHelper.Hand(game, Coin);
			IPlayable draw = CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.Play(game, draw);   // 8 cards left, draws 2: the hand is full
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(1, QuestOf(game).QuestProgress);

			while (QuestOf(game) != null)   // the reward arrives with the last card out of the hand
				CardPlayTestHelper.Play(game, game.Player1.HandZone[0]);

			Assert.Null(QuestOf(game));
			IPlayable reward = Assert.Single(game.Player1.HandZone);
			Assert.Equal("END_017t", reward.Card.Id);
		}

		[Fact]
		public void END_017_EmptyingBeforeFillingGivesNothing()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Hand(game, Coin);
			CardPlayTestHelper.PlayFromHand(game, "END_017");
			CardPlayTestHelper.Play(game, game.Player1.HandZone[0]);

			Assert.Empty(game.Player1.HandZone);
			Assert.NotNull(QuestOf(game));
			Assert.Equal(0, QuestOf(game).QuestProgress);
		}

		[Fact]
		public void END_017_TickAndTockDrawsUntilFullAndItsDeathEmptiesTheOpponentsHand()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(Coin, 14).ToArray());
			Minion tick = (Minion)CardPlayTestHelper.PlayFromHand(game, "END_017t");
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal((8, 8), (tick.AttackDamage, tick.Health));

			CardPlayTestHelper.Play(game, game.Player1.HandZone[0]);   // a Coin makes room for Naturalize
			List<IPlayable> theirs = new List<IPlayable>
			{
				CardPlayTestHelper.Hand(game, Coin, game.Player2), CardPlayTestHelper.Hand(game, Coin, game.Player2), CardPlayTestHelper.Hand(game, Coin, game.Player2)
			};

			FixtureGameBuilder.Kill(game, tick);   // Naturalize also draws the opponent two

			Assert.Empty(game.Player2.HandZone);
			Assert.All(theirs, p => Assert.IsType<GraveyardZone>(p.Zone));
		}

		// ------------------------------------------------------------------ TLC_817

		[Fact]
		public void TLC_817_FourHolySpellsRewardSoletosAndShadowCountsApart()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "TLC_817");
			Assert.Equal("TLC_817", QuestOf(game).Card.Id);

			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, HolySpell);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);   // another school: no progress
			CardPlayTestHelper.PlayFromHand(game, ShadowSpell);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "TLC_817t3");

			CardPlayTestHelper.PlayFromHand(game, HolySpell);

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "TLC_817t3");
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "TLC_817t4");
			Assert.NotNull(QuestOf(game));   // the Shadow line is still open
		}

		[Fact]
		public void TLC_817_BothHalvesMergeAndThePairBlocksOtherQuestsUntilBothLinesAreDone()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.MAGE);
			IPlayable other = CardPlayTestHelper.Hand(game, "END_017");
			CardPlayTestHelper.PlayFromHand(game, "TLC_817");
			Assert.False(Offered(game, other));

			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.PlayFromHand(game, HolySpell);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "TLC_817t3");
			Assert.False(Offered(game, other));   // finishing one line does not free the slot

			Refill(game);
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.PlayFromHand(game, ShadowSpell);

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "TLC_817t5");
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "TLC_817t3" || p.Card.Id == "TLC_817t4");
			Assert.Null(QuestOf(game));
			Assert.True(Offered(game, other));
		}

		[Fact]
		public void TLC_817_OtherQuestsCannotBePlayedFirstWhileThePairIsOpen()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.MAGE);
			IPlayable other = CardPlayTestHelper.Hand(game, "END_017");
			Assert.True(Offered(game, other));
			IPlayable equilibrium = CardPlayTestHelper.Hand(game, "TLC_817");
			CardPlayTestHelper.Play(game, equilibrium);

			Assert.False(Offered(game, other));
			IPlayable second = CardPlayTestHelper.Hand(game, "TLC_817");
			Assert.False(Offered(game, second));
		}

		[Fact]
		public void TLC_817_SoletosSummonsACopyAndDeathsTouchStrikesOnDeath()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "TLC_817t3");
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "TLC_817t3").Length);

			Refill(game);
			Minion touch = FixtureGameBuilder.PlayMinion(game, "TLC_817t4");
			Assert.Equal(30, game.Player2.Hero.Health);
			Refill(game);
			FixtureGameBuilder.Kill(game, touch);   // Reborn brings it back as 1/1 after the 5 damage
			Assert.Equal(25, game.Player2.Hero.Health);

			Game other = NewGame(CardClass.PRIEST, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(other, "TLC_817t5");
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(other.Player1, "TLC_817t5").Length);
		}

		// ------------------------------------------------------------------ SW_322

		[Fact]
		public void SW_322_ThreeDamagingSpellsLetTheHeroPowerHitMinions()
		{
			Game game = NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PlayFromHand(game, "SW_322");
			Assert.DoesNotContain(CardPlayTestHelper.HeroPowerOptions(game), o => ReferenceEquals(o.Target, enemy));

			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, Moonfire, game.Player2.Hero);

			Assert.Equal("SW_322t", QuestOf(game).Card.Id);
			CardPlayTestHelper.UseHeroPower(game, enemy);
			Assert.Equal(2, enemy.Damage);
		}

		[Fact]
		public void SW_322_OneSpellWithManyTargetsIsOneStep()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PlayFromHand(game, "SW_322");

			CardPlayTestHelper.PlayFromHand(game, ArcaneExplosion);

			Assert.Equal(1, QuestOf(game).QuestProgress);
		}

		[Fact]
		public void SW_322_StagesMakeTheHeroPowerFreeAndGiveTavish()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "SW_322");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, Moonfire, game.Player2.Hero);
			Assert.Equal("SW_322t", QuestOf(game).Card.Id);

			for (int i = 0; i < 2; i++)
				CardPlayTestHelper.PlayFromHand(game, Moonfire, game.Player2.Hero);
			Assert.Equal("SW_322t2", QuestOf(game).Card.Id);
			Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);

			for (int i = 0; i < 2; i++)
				CardPlayTestHelper.PlayFromHand(game, Moonfire, game.Player2.Hero);
			Assert.Null(QuestOf(game));
			IPlayable tavish = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "SW_322t4");

			CardPlayTestHelper.Play(game, tavish);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
			CardPlayTestHelper.PlayFromHand(game, Moonfire, game.Player2.Hero);   // spells refresh the Hero Power
			Assert.NotEmpty(CardPlayTestHelper.HeroPowerOptions(game));
		}

		// ------------------------------------------------------------------ SW_428

		[Fact]
		public void SW_428_CountsAttackGainedWithTheHeroAndIgnoresLoss()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "SW_428");

			CardPlayTestHelper.UseHeroPower(game);   // Shapeshift: +1 Attack this turn
			Assert.Equal(1, QuestOf(game).QuestProgress);
			CardPlayTestHelper.PlayFromHand(game, "CS2_005");   // Claws: +2 Attack
			Assert.Equal(3, QuestOf(game).QuestProgress);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, QuestOf(game).QuestProgress);   // the temporary Attack falling off is not a step
		}

		[Fact]
		public void SW_428_BiteCompletesTheFirstStageAtOnceAndTheOverflowIsLost()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "SW_428");
			int armor = game.Player1.Hero.Armor;

			CardPlayTestHelper.PlayFromHand(game, "EX1_570");   // Bite: +4 Attack, +4 Armor

			Assert.Equal("SW_428t", QuestOf(game).Card.Id);
			Assert.Equal(0, QuestOf(game).QuestProgress);
			Assert.Equal(armor + 4 + 5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void SW_428_FullChainEndsInGuffTheTough()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "SW_428");
			CardPlayTestHelper.PlayFromHand(game, "EX1_570");
			Assert.Equal("SW_428t", QuestOf(game).Card.Id);

			Refill(game);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "EX1_570");
			CardPlayTestHelper.PlayFromHand(game, "CS2_005");   // 4 + 2 >= 5
			Assert.Equal("SW_428t2", QuestOf(game).Card.Id);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);   // the second stage draws a card

			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_570");
			CardPlayTestHelper.PlayFromHand(game, "CS2_005");   // 4 + 2 >= 6
			Assert.Null(QuestOf(game));
			IPlayable guff = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "SW_428t4");

			Refill(game);
			int armor = game.Player1.Hero.Armor;
			CardPlayTestHelper.Play(game, guff);
			Assert.Equal(armor + 8, game.Player1.Hero.Armor);
			Assert.True(game.Player1.Hero.AttackDamage >= 8);
		}

		// ------------------------------------------------------------------ TLC_460

		[Fact]
		public void TLC_460_CountsDiscoversAndRewardsTheOriginStoneAfterEight()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "TLC_460");

			for (int i = 1; i <= 7; i++)
			{
				CardPlayTestHelper.PlayFromHand(game, "BT_252", game.Player1.Hero);
				CardPlayTestHelper.Pick(game);
				Assert.Equal(i, QuestOf(game).QuestProgress);
			}

			CardPlayTestHelper.PlayFromHand(game, "BT_252", game.Player1.Hero);
			CardPlayTestHelper.Pick(game);

			Assert.Null(QuestOf(game));
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "TLC_460t");
		}

		[Fact]
		public void TLC_460_AChoiceWithoutDiscoverDoesNotCount()
		{
			Game game = NewGame(CardClass.MAGE, CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "TLC_460");
			Assert.Equal(0, QuestOf(game).QuestProgress);

			CardPlayTestHelper.Deck(game.Player2, Enumerable.Repeat(BoardAndWeaponFixture.Croc, 8).ToArray());
			CardPlayTestHelper.PlayFromHand(game, "SW_052t5");   // Spy-o-matic: look at three cards, pick one to put on top
			CardPlayTestHelper.Pick(game);

			Assert.Equal(0, QuestOf(game).QuestProgress);
		}

		[Fact]
		public void TLC_460_AstrobiologistsDelayedDiscoverCounts()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "TLC_460");
			FixtureGameBuilder.PlayMinion(game, "GDB_874");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Pick(game);

			Assert.Equal(1, QuestOf(game).QuestProgress);
		}

		[Fact]
		public void TLC_460_OriginStonePlaysTheOtherOptionsAndLosesDurability()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 259113);
			Weapon stone = (Weapon)BoardAndWeaponFixture.PlayWeapon(game, "TLC_460t");
			Assert.Equal(8, stone.Durability);

			CardPlayTestHelper.PlayFromHand(game, "BT_252", game.Player1.Hero);
			int[] ids = game.Player1.Choice.Choices.ToArray();
			IPlayable picked = CardPlayTestHelper.Pick(game);

			Assert.Equal(7, stone.Durability);
			Assert.IsType<HandZone>(picked.Zone);
			foreach (int id in ids.Where(id => id != picked.Id))
				Assert.NotEqual(Zone.SETASIDE, game.IdEntityDic[id].Zone?.Type);
		}

		// ------------------------------------------------------------------ TLC_602

		[Fact]
		public void TLC_602_TenOwnTurnStartsGiveLatorvius()
		{
			Game game = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "TLC_602");
			Assert.Equal(0, QuestOf(game).QuestProgress);

			for (int turn = 1; turn <= 9; turn++)
			{
				CardPlayTestHelper.PassRound(game);
				Assert.Equal(turn, QuestOf(game).QuestProgress);
			}

			CardPlayTestHelper.PassRound(game);

			Assert.Null(QuestOf(game));
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "TLC_602t");
		}

		[Fact]
		public void TLC_602_LatoriviusTakesTwoRewardsAndShufflesSevenIntoTheDeck()
		{
			string[] pool =
			{
				"UNG_028t", "UNG_067t1", "UNG_116t", "UNG_829t1", "UNG_920t1", "UNG_934t1", "UNG_940t8", "UNG_942t", "UNG_954t1"
			};
			Game game = NewGame(CardClass.WARRIOR);
			int deck = game.Player1.DeckZone.Count;

			CardPlayTestHelper.PlayFromHand(game, "TLC_602t");

			List<string> inHand = game.Player1.HandZone.Select(p => p.Card.Id).ToList();
			List<string> shuffled = game.Player1.DeckZone.Select(p => p.Card.Id).Where(pool.Contains).ToList();
			Assert.Equal(2, inHand.Count);
			Assert.Equal(7, shuffled.Count);
			Assert.Equal(deck + 7, game.Player1.DeckZone.Count);
			Assert.Equal(pool.OrderBy(x => x), inHand.Concat(shuffled).OrderBy(x => x));
		}
	}
}
