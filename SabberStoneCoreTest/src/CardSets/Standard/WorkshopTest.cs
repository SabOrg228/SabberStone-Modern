// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WorkshopTest
	{
		[Fact]
		public void TrustFallAddsTwoDiscoveriesWithEachOthersStats()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "WORK_001");
			Card first = PickMinion(game);
			Card second = PickMinion(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone.OfType<Minion>(), card =>
			{
				Assert.Equal(first.ATK + second.ATK, card.AttackDamage);
				Assert.Equal(first.Health + second.Health, card.Health);
			});

			static Card PickMinion(Game game)
			{
				Card[] offered = CardPlayTestHelper.ChoiceCards(game);
				Assert.Equal(3, offered.Length);
				Assert.All(offered, c =>
				{
					Assert.Equal(CardType.MINION, c.Type);
					Assert.InRange(c.Cost, 0, 5);
				});
				Assert.True(game.Process(game.CurrentPlayer.Options()[0]));
				return offered[0];
			}
		}

		[Fact]
		public void VacationPlanningHealsSummonsAndDraws()
		{
			Game game = FixtureGameBuilder.NewGame();
			game.Player1.Hero.Damage = 7;
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_024", "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "WORK_003");
			Assert.Equal(3, game.Player1.Hero.Damage);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, recruit => Assert.Equal("CS2_101t", recruit.Card.Id));
			Assert.Equal(deck.Skip(1).Reverse(), game.Player1.HandZone.ToArray());
			Assert.Same(deck[0], Assert.Single(game.Player1.DeckZone));
		}

		[Fact]
		public void FinePrintHitsBothBoardsAndSpillsOnlyExcessOntoYourHero()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_171");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			Minion survivor = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WORK_008");
			Assert.Same(game.Player1.GraveyardZone, friendly.Zone);
			Assert.Same(game.Player2.GraveyardZone, enemy.Zone);
			Assert.Equal(4, survivor.Damage);
			Assert.Equal(8 - friendly.Card.Health - enemy.Card.Health, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void HuddleUpFillsOnlyTheOpenFriendlyBoardSlotsWithNaga()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion existing = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WORK_012");
			Assert.Same(existing, game.Player1.BoardZone[0]);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone.Skip(1), minion => Assert.True(minion.Card.IsRace(Race.NAGA)));
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void MonkeyBusinessGivesOneBananaAndFeedsTheOtherSeven()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			for (int i = 0; i < 9; i++) CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WORK_020");
			IPlayable banana = Assert.Single(game.Player1.HandZone, p => p.Card.Name == "Bananas");
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(11, friendly.AttackDamage);
			Assert.Equal(12, friendly.Health);
			CardPlayTestHelper.Play(game, banana, friendly);
			Assert.Equal(12, friendly.AttackDamage);
			Assert.Equal(13, friendly.Health);
		}

		[Fact]
		public void HandleWithBearAddsTwoBearsThatGrowInHandOnYourTurn()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "WORK_024");
			var bears = game.Player1.HandZone.Cast<Minion>().ToArray();
			Assert.Equal(2, bears.Length);
			Assert.All(bears, bear =>
			{
				Assert.Equal("WORK_024t", bear.Card.Id);
				Assert.Equal(3, bear.AttackDamage);
				Assert.Equal(3, bear.Health);
				Assert.True(bear.HasTaunt);
			});
			CardPlayTestHelper.EndTurn(game);
			Assert.All(bears, bear => Assert.Equal(3, bear.AttackDamage));
			CardPlayTestHelper.EndTurn(game);
			Assert.All(bears, bear =>
			{
				Assert.Equal(4, bear.AttackDamage);
				Assert.Equal(4, bear.Health);
			});
			CardPlayTestHelper.Play(game, bears[0]);
			Assert.Same(game.Player1.BoardZone, bears[0].Zone);
		}

		[Fact]
		public void EternalLayoverDestroysAndRebornsMinionsOnBothSides()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WORK_028");
			Assert.Same(game.Player1.GraveyardZone, friendly.Zone);
			Assert.Same(game.Player2.GraveyardZone, enemy.Zone);
			foreach (Controller player in new[] { game.Player1, game.Player2 })
			{
				Minion reborn = Assert.Single(player.BoardZone);
				Assert.Equal("CS2_182", reborn.Card.Id);
				Assert.Equal(1, reborn.Health);
				Assert.Equal(0, reborn[GameTag.REBORN]);
			}
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void IcecrownBrochureFreezesNeighborsAndFlipsToSplashDamage(bool flip)
		{
			Game game = FixtureGameBuilder.NewGame();
			Controller caster = flip ? game.Player2 : game.Player1;
			IPlayable brochure = CardPlayTestHelper.Hand(game, "WORK_030", caster);
			Minion left = CardPlayTestHelper.Board(caster.Opponent, "CS2_182");
			Minion center = CardPlayTestHelper.Board(caster.Opponent, "CS2_182");
			Minion right = CardPlayTestHelper.Board(caster.Opponent, "CS2_182");
			if (flip) CardPlayTestHelper.EndTurn(game);
			brochure = game.IdEntityDic[brochure.Id];
			Assert.Equal(flip ? "WORK_030t" : "WORK_030", brochure.Card.Id);
			Assert.Null(CardPlayTestHelper.PlayOption(game, brochure, caster.Opponent.Hero));
			CardPlayTestHelper.Play(game, brochure, center);
			Assert.Equal(3, center.Damage);
			Assert.False(center.IsFrozen);
			Assert.All(new[] { left, right }, minion =>
			{
				Assert.Equal(flip ? 1 : 0, minion.Damage);
				Assert.Equal(!flip, minion.IsFrozen);
			});
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(2)]
		public void JobShadowerCopiesItselfAfterHeroDamageOnTheCurrentTurn(int damageTurn)
		{
			Game game = FixtureGameBuilder.NewGame();
			if (damageTurn == 1)
			{
				CardPlayTestHelper.EndTurn(game);
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
				CardPlayTestHelper.EndTurn(game);
			}
			else if (damageTurn == 2)
				CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Minion original = FixtureGameBuilder.PlayMinion(game, "WORK_032");
			Assert.Equal(damageTurn == 2 ? 2 : 1, game.Player1.BoardZone.Count);
			Assert.Contains(original, game.Player1.BoardZone);
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal("WORK_032", minion.Card.Id));
		}

		[Fact]
		public void AzeriteGiantCountsConsecutiveOwnElementalTurnsAndResets()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable giant = CardPlayTestHelper.Hand(game, "WW_025");
			Assert.Equal(8, giant.Cost);
			FixtureGameBuilder.PlayMinion(game, "CS2_033");
			Assert.Equal(7, giant.Cost);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "CS2_033");
			Assert.Equal(6, giant.Cost);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(8, giant.Cost);
			CardPlayTestHelper.Play(game, giant);
			Assert.Equal(2, game.Player1.RemainingMana);
		}

		[Fact]
		public void TramHeistCopiesEveryEnemyPlayFromTheirLastTurnOnly()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "WW_053");
			Assert.Equal(new[] { "CS2_171", "CS2_171", "GAME_005" },
				game.Player1.HandZone.Select(card => card.Card.Id).OrderBy(id => id));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.BoardZone, "CS2_171"));
		}
	}
}
