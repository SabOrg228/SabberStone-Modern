// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TheBarrensTest
	{
		[Fact]
		public void VAC_942_FearlessFlamejuggler_GainsTheDamageTakenByItsHeroThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.UseHeroPower(game);
			int damageTaken = game.Player1.Hero.Damage;

			Minion juggler = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_942");

			Assert.Equal(1 + damageTaken, juggler.AttackDamage);
			Assert.Equal(1 + damageTaken, juggler.Health);
		}

		[Fact]
		public void VAC_946_TerribleChef_SummonsAnEggAndDestroysItWithItsDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion chef = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_946");
			Minion egg = Assert.Single(game.Player1.BoardZone, minion => minion != chef);

			Assert.Equal("FP1_007", egg.Card.Id);
			Assert.Equal(0, egg.AttackDamage);
			Assert.Equal(2, egg.Health);

			FixtureGameBuilder.Kill(game, chef);

			Assert.DoesNotContain(egg, game.Player1.BoardZone);
		}

		[Fact]
		public void VAC_947_WavePoolThrasher_DebuffsOtherMinionsThenRestoresThemOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int friendlyAttack = friendly.AttackDamage;
			int friendlyHealth = friendly.Health;
			int enemyAttack = enemy.AttackDamage;
			int enemyHealth = enemy.Health;

			Minion thrasher = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_947");

			Assert.Equal(friendlyAttack - 1, friendly.AttackDamage);
			Assert.Equal(friendlyHealth - 1, friendly.Health);
			Assert.Equal(enemyAttack - 1, enemy.AttackDamage);
			Assert.Equal(enemyHealth - 1, enemy.Health);
			Assert.Equal(4, thrasher.AttackDamage);
			Assert.Equal(5, thrasher.Health);

			FixtureGameBuilder.Kill(game, thrasher);

			Assert.Equal(friendlyAttack, friendly.AttackDamage);
			Assert.Equal(friendlyHealth, friendly.Health);
			Assert.Equal(enemyAttack, enemy.AttackDamage);
			Assert.Equal(enemyHealth, enemy.Health);
		}

		[Fact]
		public void WC_004_FangboundDruid_ReducesTheCostOfABeastInHandByTwoOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable beast = CardPlayTestHelper.Hand(game, "CS2_172");
			IPlayable otherCard = CardPlayTestHelper.Hand(game, "CS2_023");
			int beastCost = beast.Cost;
			int otherCost = otherCard.Cost;

			Minion druid = (Minion)CardPlayTestHelper.PlayFromHand(game, "WC_004");
			Assert.True(druid.HasTaunt);
			FixtureGameBuilder.Kill(game, druid);

			Assert.Equal(beastCost - 2, beast.Cost);
			Assert.Equal(otherCost, otherCard.Cost);
		}

		[Fact]
		public void WC_023_StealerOfSouls_MakesTheFirstDrawOfEachTurnCostHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			// FixtureGameBuilder starts after the opening draw. Play the card mid-game, then
			// verify the next turn's automatic draw is marked while the same-turn
			// Life Tap draw is not.
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_172", "CS2_182", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "WC_023");
			CardPlayTestHelper.PassRound(game);

			IPlayable firstDraw = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_172");
			Assert.True(firstDraw.CostsHealth);

			CardPlayTestHelper.UseHeroPower(game);
			IPlayable sameTurnDraw = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
			Assert.False(sameTurnDraw.CostsHealth);

			int healthBeforePlayingDrawnCard = game.Player1.Hero.Health;
			CardPlayTestHelper.Play(game, firstDraw);
			Assert.Equal(healthBeforePlayingDrawnCard - firstDraw.Card.Cost, game.Player1.Hero.Health);

			HashSet<IPlayable> handBeforeNextTurn = game.Player1.HandZone.ToHashSet();
			CardPlayTestHelper.PassRound(game);
			IPlayable nextTurnDraw = Assert.Single(game.Player1.HandZone, card => !handBeforeNextTurn.Contains(card));
			Assert.True(nextTurnDraw.CostsHealth);
		}

		[Fact]
		public void WC_023_PlayedMidTurn_DoesNotMarkAnAlreadyInProgressTurnDraw()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "WC_023");
			CardPlayTestHelper.UseHeroPower(game);

			IPlayable drawn = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_172");
			Assert.False(drawn.CostsHealth);
		}

		[Fact]
		public void WC_027_DevouringEctoplasm_SummonsAnAdventurerWithOneRandomBonus()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion ectoplasm = (Minion)CardPlayTestHelper.PlayFromHand(game, "WC_027");
			Assert.DoesNotContain(game.Player1.BoardZone, minion =>
				new[]
				{
					"WC_034t", "WC_034t2", "WC_034t3", "WC_034t4",
					"WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8"
				}.Contains(minion.Card.Id));

			FixtureGameBuilder.Kill(game, ectoplasm);

			Minion adventurer = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, adventurer.AttackDamage);
			Assert.Equal(2, adventurer.Health);
			Assert.Contains(adventurer.Card.Id, new[]
			{
				"WC_034t", "WC_034t2", "WC_034t3", "WC_034t4",
				"WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8"
			});
			Assert.True(adventurer.Poisonous || adventurer.HasTaunt || adventurer.HasDivineShield ||
				adventurer.HasWindfury || adventurer.SpellPower == 1 || adventurer.HasStealth ||
				adventurer.HasLifeSteal || adventurer.IsRush);
		}

		[Fact]
		public void WC_041_ShatteringBlast_DestroysFrozenMinionsAndLeavesOthersAlone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion frozen = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion unfrozen = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", frozen);
			Assert.True(frozen.IsFrozen);

			CardPlayTestHelper.PlayFromHand(game, "WC_041");

			Assert.Contains(frozen, game.Player2.GraveyardZone);
			Assert.Contains(unfrozen, game.Player2.BoardZone);
			Assert.False(unfrozen.IsFrozen);
		}

		[Fact]
		public void WON_028_TrialOfTheJormungars_SummonsTheTwoEligibleBeastsFromDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_172", "EX1_170", "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "WON_028");

			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_172");
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "EX1_170");
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_182");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_172"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "EX1_170"));
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.True(minion.Card.IsRace(Race.BEAST));
				Assert.True(minion.Card.Cost <= 3);
			});
		}

		[Fact]
		public void WON_066_Murozond_DiscoversADragonAndDamagesAllOtherMinionsByItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_172", "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			Minion murozond = (Minion)CardPlayTestHelper.PlayFromHand(game, "WON_066");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(choices);
			Assert.All(choices, card => Assert.True(card.IsRace(Race.DRAGON)));
			int chosenCost = choices[0].Cost;

			CardPlayTestHelper.Pick(game, 0);

			Assert.Equal(chosenCost, friendly.Damage);
			Assert.Equal(chosenCost, enemy.Damage);
			Assert.Equal(0, murozond.Damage);
		}

		[Fact]
		public void WON_104_WitchOfTheArchThief_RepeatsUntilItsBoardCatchesTheOpponent()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			Minion witch = (Minion)CardPlayTestHelper.PlayFromHand(game, "WON_104");

			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion != witch));
			Assert.All(game.Player1.BoardZone.Where(minion => minion != witch), minion =>
			{
				Assert.Equal(1, minion.AttackDamage);
				Assert.Equal(3, minion.Health);
				Assert.True(minion.HasTaunt);
			});
		}

		[Fact]
		public void WON_116_IvoryRook_DiscoversATauntAndGainsArmorEqualToItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion rook = (Minion)CardPlayTestHelper.PlayFromHand(game, "WON_116");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);

			Assert.NotEmpty(choices);
			Assert.All(choices, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(1, card[GameTag.TAUNT]);
			});
			int chosenCost = choices[0].Cost;

			CardPlayTestHelper.Pick(game, 0);

			Assert.Equal(chosenCost, game.Player1.Hero.Armor);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == choices[0].Id);
			Assert.Equal(4, rook.AttackDamage);
			Assert.Equal(3, rook.Health);
		}
	}
}
