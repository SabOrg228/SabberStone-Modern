// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class AlteracValleyTest
	{
		[Fact]
		public void AV_321_DrawsAfterAPlayedFriendlyTaunt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "AV_321");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Empty(game.Player1.HandZone);
			Assert.Single(game.Player1.DeckZone);

			CardPlayTestHelper.PlayFromHand(game, "CS2_121");

			Assert.Equal("CS2_182", Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void AV_323_AddsTwoTauntGrunts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);

			Minion scrapsmith = FixtureGameBuilder.PlayMinion(game, "AV_323");

			Assert.Equal(2, scrapsmith.AttackDamage);
			Assert.Equal(4, scrapsmith.BaseHealth);
			Assert.True(scrapsmith.HasTaunt);
			IPlayable[] grunts = game.Player1.HandZone.Where(p => p.Card.Id == "AV_323t").ToArray();
			Assert.Equal(2, grunts.Length);
			Assert.All(grunts, grunt =>
			{
				var minion = Assert.IsType<Minion>(grunt);
				Assert.Equal(2, minion.AttackDamage);
				Assert.Equal(4, minion.BaseHealth);
				Assert.True(minion.HasTaunt);
			});
		}

		[Fact]
		public void AV_326_GivesAttackAfterAFriendlyMinionIsHealed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "AV_326");
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			friend.Damage = 2;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.Damage = 2;

			CardPlayTestHelper.UseHeroPower(game, friend);
			Assert.Equal(6, friend.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.UseHeroPower(game, enemy);

			Assert.Equal(4, enemy.AttackDamage);
		}

		[Fact]
		public void AV_334_ReducesTheNextBeastCostAndNotANonBeast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable beast = CardPlayTestHelper.Hand(game, "CS2_119");
			IPlayable nonBeast = CardPlayTestHelper.Hand(game, "CS2_168");
			Minion ram = FixtureGameBuilder.PlayMinion(game, "AV_334");
			Assert.True(ram.IsRush);

			FixtureGameBuilder.Kill(game, ram);

			Assert.Equal(2, beast.Cost);
			Assert.Equal(1, nonBeast.Cost);
			int beforeNonBeast = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, nonBeast);
			Assert.Equal(beforeNonBeast - 1, game.Player1.RemainingMana);
			Assert.Equal(2, beast.Cost);

			int beforeBeast = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, beast);

			Assert.Equal(beforeBeast - 2, game.Player1.RemainingMana);
		}

		[Fact]
		public void AV_336_RepeatsAfterEachRushBeastKillsAMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_119", "CS2_119", "CS2_119", "CS2_186");
			Minion firstTarget = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion secondTarget = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion thirdTarget = CardPlayTestHelper.Board(game.Player2, "CS2_231");

			CardPlayTestHelper.PlayFromHand(game, "AV_336");
			Minion first = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_119");
			Assert.True(first.IsRush);
			CardPlayTestHelper.Attack(game, first, firstTarget);
			Assert.IsType<GraveyardZone>(firstTarget.Zone);

			Minion second = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_119" && m != first);
			Assert.True(second.IsRush);
			CardPlayTestHelper.Attack(game, second, secondTarget);
			Assert.IsType<GraveyardZone>(secondTarget.Zone);

			Minion third = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_119" && m != first && m != second);
			Assert.True(third.IsRush);
			CardPlayTestHelper.Attack(game, third, thirdTarget);

			Assert.IsType<GraveyardZone>(thirdTarget.Zone);
			Assert.Equal(3, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_119"));
			Assert.Equal("CS2_186", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void AV_336_CleaveKillsRepeatOnceEvenWhenTheAttackedMinionSurvives()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CORE_SCH_605");
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion center = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "AV_336");
			Minion thresher = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CORE_SCH_605");
			CardPlayTestHelper.Deck(game.Player1, "CS2_119", "CS2_119");
			CardPlayTestHelper.Attack(game, thresher, center);

			Assert.Equal(1, center.Health);
			Assert.Contains(left, game.Player2.GraveyardZone);
			Assert.Contains(right, game.Player2.GraveyardZone);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_119");
			Assert.Equal("CS2_119", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void AV_344_BuffsFriendlySummonsForThreeTurns()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "AV_344");

			for (int turn = 0; turn < 3; turn++)
			{
				Minion friend = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
				Assert.Equal(3, friend.AttackDamage);
				Assert.Equal(3, friend.BaseHealth);

				CardPlayTestHelper.EndTurn(game);
				Minion enemy = (Minion)CardPlayTestHelper.Hand(game, "CS2_231", game.Player2);
				CardPlayTestHelper.Play(game, enemy);
				Assert.Equal(1, enemy.AttackDamage);
				Assert.Equal(1, enemy.BaseHealth);
				CardPlayTestHelper.EndTurn(game);
			}

			Minion afterDuration = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(1, afterDuration.AttackDamage);
			Assert.Equal(1, afterDuration.BaseHealth);
		}

		[Fact]
		public void AV_360_SummonsThreeStealthBeastsThenExpires()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "AV_360");

			for (int turn = 1; turn <= 3; turn++)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(turn, game.Player1.BoardZone.Count);
				Assert.All(game.Player1.BoardZone, wolf =>
				{
					Assert.Equal("AV_211t", wolf.Card.Id);
					Assert.Equal(2, wolf.AttackDamage);
					Assert.Equal(2, wolf.BaseHealth);
					Assert.True(wolf.IsRace(Race.BEAST));
					Assert.True(wolf.HasStealth);
				});
				CardPlayTestHelper.EndTurn(game);
			}

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(3, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void AV_403_ReplacesOnlyMinionsWithDiscountedMinionsFromOtherClasses()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable handRogueMinion = CardPlayTestHelper.Hand(game, "EX1_134");
			IPlayable handNeutralMinion = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable handSpell = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, "EX1_134", "CS2_023", "CS2_182").ToArray();
			IPlayable deckSpell = deck.Single(p => p.Card.Type == CardType.SPELL);
			CardPlayTestHelper.PlayFromHand(game, "AV_403");

			IPlayable[] handMinions = game.Player1.HandZone.Where(p => p.Card.Type == CardType.MINION).ToArray();
			IPlayable[] deckMinions = game.Player1.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToArray();
			Assert.Equal(2, handMinions.Length);
			Assert.Equal(2, deckMinions.Length);
			Assert.Same(handSpell, Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_023"));
			Assert.Same(deckSpell, Assert.Single(game.Player1.DeckZone, p => p.Card.Id == "CS2_023"));

			HashSet<string> otherClassMinions = new HashSet<string>(Cards.FormatTypeCards(game.FormatType)
				.Where(card => card.Type == CardType.MINION && card.Collectible && !Cards.IsClassOrNeutral(card, CardClass.ROGUE))
				.Select(card => card.Id));
			Assert.NotEmpty(otherClassMinions);
			foreach (IPlayable minion in handMinions.Concat(deckMinions))
			{
				Assert.Contains(minion.Card.Id, otherClassMinions);
				Assert.Equal(Math.Max(0, minion.Card.Cost - 2), minion.Cost);
			}
		}

		[Fact]
		public void AV_657_DestroysTheLowestAttackMinionAndSummonsAShade()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion lowest = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion higher = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AV_657");

			CardPlayTestHelper.EndTurn(game);

			Assert.IsType<GraveyardZone>(lowest.Zone);
			Assert.Contains(higher, game.Player1.BoardZone);
			Minion shade = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "AV_657t");
			Assert.Equal(4, shade.AttackDamage);
			Assert.Equal(4, shade.BaseHealth);
			Assert.True(shade.IsRace(Race.UNDEAD));
		}

		[Fact]
		public void AV_657_ReplacesTheShadeForThreeTurnsThenExpires()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AV_657");
			Minion shade = null;

			for (int turn = 1; turn <= 3; turn++)
			{
				CardPlayTestHelper.EndTurn(game);
				Minion current = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "AV_657t");
				if (shade != null)
					Assert.NotSame(shade, current);
				shade = current;
				CardPlayTestHelper.EndTurn(game);
			}

			CardPlayTestHelper.EndTurn(game);

			Assert.Same(shade, Assert.Single(game.Player1.BoardZone));
		}

		[Fact]
		public void AV_664_BuffsFriendlyMinionsAtTheEndOfThreeTurns()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AV_664");

			for (int turn = 1; turn <= 3; turn++)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(5 + 2 * turn, friend.BaseHealth);
				Assert.Equal(5, enemy.BaseHealth);
				CardPlayTestHelper.EndTurn(game);
			}

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(11, friend.BaseHealth);
		}

		[Fact]
		public void BAR_022_AddsAClassSpellAfterSurvivingDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion peon = FixtureGameBuilder.PlayMinion(game, "BAR_022");
			Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_231");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, peon);

			Assert.Equal(1, peon.Damage);
			Assert.Contains(peon, game.Player1.BoardZone);
			IPlayable spell = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.True(Cards.IsClassCard(spell.Card, CardClass.WARRIOR));
			Assert.Contains(spell.Card.Id, Cards.FormatTypeCards(game.FormatType)
				.Where(card => card.Type == CardType.SPELL && card.Collectible && Cards.IsClassCard(card, CardClass.WARRIOR))
				.Select(card => card.Id));
		}

		[Fact]
		public void BAR_032_DealsExcessDamageToTheEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "BAR_032", target);

			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Fact]
		public void BAR_032_SendsExcessToHeroWhenTargetHasDivineShieldAndSpellDamageApplies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_197");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.HasDivineShield = true;
			Assert.Equal(1, game.Player1.CurrentSpellPower);

			CardPlayTestHelper.PlayFromHand(game, "BAR_032", target);

			Assert.Contains(target, game.Player2.BoardZone);
			Assert.False(target.HasDivineShield);
			Assert.Equal(0, target.Damage);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void BAR_033_BuffsMinionsInHandAtTheStartOfTheNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_023");
			CardPlayTestHelper.Board(game.Player1, "BAR_033");
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.PassRound(game);

			Assert.Equal(5, ((Minion)minion).AttackDamage);
			Assert.Equal(6, ((Minion)minion).BaseHealth);
			Assert.Equal(3, spell.Cost);
		}

		[Theory]
		[InlineData(4, "BAR_034t3", 2, 2)]
		[InlineData(5, "BAR_034t4", 4, 4)]
		[InlineData(10, "BAR_034t5", 6, 6)]
		public void BAR_034_UsesTheHighestRankForAvailableMana(int mana, string tokenId, int attack, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			game.Player1.BaseMana = mana;
			IPlayable spell = CardPlayTestHelper.Hand(game, "BAR_034");
			Assert.Equal(2, spell.Cost);
			CardPlayTestHelper.Play(game, spell);

			Minion beast = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(tokenId, beast.Card.Id);
			Assert.Equal(attack, beast.AttackDamage);
			Assert.Equal(health, beast.BaseHealth);
			Assert.True(beast.IsRush);
		}

		[Fact]
		public void BAR_034_UpgradesInHandAtFiveAndTenMana()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			game.Player1.BaseMana = 4;
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Hand(game, "BAR_034");

			CardPlayTestHelper.EndTurn(game);
			game.Player1.BaseMana = 5;
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_034t");

			CardPlayTestHelper.EndTurn(game);
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_034t2");

			IPlayable ranked = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BAR_034t2");
			Assert.Equal(2, ranked.Cost);
			CardPlayTestHelper.Play(game, ranked);
			Minion beast = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BAR_034t5", beast.Card.Id);
			Assert.Equal(6, beast.AttackDamage);
			Assert.Equal(6, beast.BaseHealth);
			Assert.True(beast.IsRush);
		}
	}
}
