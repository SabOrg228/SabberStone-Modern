// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
	public class BarrensTest
	{
		private static Game NewGame(CardClass p1 = CardClass.MAGE, int seed = 251952)
		{
			Game game = FixtureGameBuilder.NewGame(p1, CardClass.MAGE, seed);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat("CS2_231", 20).ToArray());
			CardPlayTestHelper.Deck(game.Player2, Enumerable.Repeat("CS2_231", 20).ToArray());
			return game;
		}

		private static bool IsRoguePoison(IPlayable playable) =>
			playable.Card.Type == CardType.SPELL &&
			Cards.IsClassCard(playable.Card, CardClass.ROGUE) &&
			playable.Card.Name.EndsWith("Poison", StringComparison.OrdinalIgnoreCase);

		[Fact]
		public void KolkarPackRunner_SummonsOneRushingHyenaAfterEachFriendlySpell()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "BAR_035");

			CardPlayTestHelper.PlayFromHand(game, "DS1_185", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "DS1_185", game.Player2.Hero);

			Minion[] hyenas = game.Player1.BoardZone.Where(m => m.Card.Id == "BAR_035t").ToArray();
			Assert.Equal(2, hyenas.Length);
			Assert.All(hyenas, hyena =>
			{
				Assert.Equal(1, hyena.AttackDamage);
				Assert.Equal(1, hyena.Health);
				Assert.True(hyena.IsRush);
			});
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void TavishStormpike_SummonsOnlyABeastFromTheDeckAfterAFriendlyBeastAttacks()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "BAR_030");
			CardPlayTestHelper.PlayFromHand(game, "BAR_038");
			Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_119");
			Minion nonBeast = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.Attack(game, nonBeast, game.Player2.Hero);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "BAR_030"));
			CardPlayTestHelper.Attack(game, beast, game.Player2.Hero);

			Minion summoned = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_030");
			Assert.Equal(3, summoned.Card.Cost);
			Assert.True(summoned.IsRace(Race.BEAST));
		}

		[Fact]
		public void PrimordialProtector_DrawsTheHighestCostSpellAndSummonsAMinionAtThatCost()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_008", "CS2_032");

			CardPlayTestHelper.PlayFromHand(game, "BAR_042");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_032"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_008"));
			Assert.Contains(game.Player1.BoardZone, minion =>
				minion.Card.Type == CardType.MINION && minion.Card.Cost == 7 && minion.Card.Id != "BAR_042");
		}

		[Fact]
		public void TinyfinsCaravan_DrawsAMurlocInsteadOfTheNextCardInTheDeck()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182", "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "BAR_043");

			CardPlayTestHelper.PassRound(game);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_231"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_168"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_182"));
		}

		[Fact]
		public void TalentedArcanist_BuffsOnlyTheNextSpellThisTurnByExactlyTwo()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "BAR_064");

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);

			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void MorshanWatchPost_CannotAttackAndSummonsOneGruntAfterTheOpponentPlaysAMinion()
		{
			Game game = NewGame();
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion post = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_076");

			Assert.DoesNotContain(game.Player1.Options(), option =>
				ReferenceEquals(option.Source, post) && option.PlayerTaskType == PlayerTaskType.MINION_ATTACK);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");

			Minion grunt = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_076t");
			Assert.Equal(2, grunt.AttackDamage);
			Assert.Equal(2, grunt.Health);
		}

		[Fact]
		public void KargalBattlescar_SummonsOneLookoutForEachWatchPostYouSummoned()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "BAR_074");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "BAR_075");
			CardPlayTestHelper.PlayFromHand(game, "BAR_076");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "BAR_077");

			Minion[] lookouts = game.Player1.BoardZone.Where(m => m.Card.Id == "BAR_077t").ToArray();
			Assert.Equal(3, lookouts.Length);
			Assert.All(lookouts, lookout =>
			{
				Assert.Equal(5, lookout.AttackDamage);
				Assert.Equal(5, lookout.Health);
			});
		}

		[Fact]
		public void KargalBattlescar_CountsAWatchPostSummonedFromTheDeckButNotAnEnemyWatchPost()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "BAR_074");

			CardPlayTestHelper.PlayFromHand(game, "KAR_114");
			Minion copiedPost = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_074");
			Assert.Equal(1, copiedPost.AttackDamage);
			Assert.Equal(1, copiedPost.Health);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "BAR_076");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "BAR_077");

			Minion lookout = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_077t");
			Assert.Equal(5, lookout.AttackDamage);
			Assert.Equal(5, lookout.Health);
		}

		[Fact]
		public void SoothsayersCaravan_CopiesASpellFromTheOpponentsDeckWithoutRemovingIt()
		{
			Game game = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player2, "CS2_008", "CS2_008");
			CardPlayTestHelper.PlayFromHand(game, "BAR_312");

			CardPlayTestHelper.PassRound(game);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_008"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.DeckZone, "CS2_008"));
		}

		[Fact]
		public void OilRigAmbusher_DealsFourWhenItWasDrawnIntoHandThisTurn()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "BAR_316");
			Minion shivTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion ambusherTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "EX1_278", shivTarget);
			IPlayable ambusher = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "BAR_316");
			CardPlayTestHelper.Play(game, ambusher, ambusherTarget);

			Assert.Equal(4, shivTarget.Health);
			Assert.Equal(1, ambusherTarget.Health);
			Assert.Equal(6, game.Player1.UsedMana);
		}

		[Fact]
		public void OilRigAmbusher_DealsTwoWhenItWasAlreadyInTheStartingHand()
		{
			List<Card> deck = Enumerable.Repeat(Cards.FromId("BAR_316"), 30).ToList();
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE, p1Deck: deck, clearHand: false);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable ambusher = game.Player1.HandZone.First(card => card.Card.Id == "BAR_316");

			CardPlayTestHelper.Play(game, ambusher, target);

			Assert.Equal(3, target.Health);
			Assert.Equal(4, game.Player1.UsedMana);
		}

		[Fact]
		public void SwinetuskShank_GainsOneDurabilityAfterAPoisonIsPlayed()
		{
			Game game = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "BAR_322");
			Weapon weapon = game.Player1.Hero.Weapon;
			Assert.Equal(2, weapon.Durability);

			CardPlayTestHelper.PlayFromHand(game, "BAR_321");

			Assert.Equal(3, weapon.Durability);
			Assert.Equal(3, weapon.AttackDamage);
		}

		[Fact]
		public void ApothecaryHelbrim_AddsRandomPoisonsWithItsBattlecryAndDeathrattle()
		{
			Game game = NewGame(CardClass.ROGUE);
			Minion helbrim = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_324");
			Assert.Single(game.Player1.HandZone, IsRoguePoison);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, game.Player2.BoardZone.Single(), helbrim);

			Assert.Equal(2, game.Player1.HandZone.Count(IsRoguePoison));
		}

		[Fact]
		public void RazorfenBeastmaster_SummonsADeathrattleMinionAtOrBelowFourCostFromHand()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Minion beastmaster = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_326");
			IPlayable lootHoarder = CardPlayTestHelper.Hand(game, "EX1_096");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, game.Player2.BoardZone.Single(), beastmaster);

			Minion summoned = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "EX1_096");
			Assert.Equal(2, summoned.AttackDamage);
			Assert.Equal(1, summoned.Health);
			Assert.DoesNotContain(lootHoarder, game.Player1.HandZone);
		}

		[Theory]
		[InlineData("CS2_182")]
		[InlineData("BAR_072")]
		public void RazorfenBeastmaster_DoesNotSummonAHandMinionWithoutAnEligibleDeathrattle(string handMinion)
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Minion beastmaster = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_326");
			IPlayable invalidMinion = CardPlayTestHelper.Hand(game, handMinion);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, game.Player2.BoardZone.Single(), beastmaster);

			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == handMinion);
			Assert.Contains(invalidMinion, game.Player1.HandZone);
		}

		[Fact]
		public void HordeOperative_CopiesTheOpponentsSecretIntoPlayAndLeavesTheOriginalThere()
		{
			Game game = NewGame(CardClass.ROGUE);
			IPlayable operative = CardPlayTestHelper.Hand(game, "BAR_430");

			CardPlayTestHelper.EndTurn(game);
			IPlayable secret = CardPlayTestHelper.Hand(game, "EX1_289", game.Player2);
			CardPlayTestHelper.Play(game, secret);
			Assert.Equal(1, game.Player2.SecretZone.Count);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Play(game, operative);

			Assert.Equal(1, game.Player1.SecretZone.Count);
			Assert.Equal("EX1_289", Assert.Single(game.Player1.SecretZone).Card.Id);
			Assert.Equal(1, game.Player2.SecretZone.Count);
			Assert.Equal("EX1_289", Assert.Single(game.Player2.SecretZone).Card.Id);
		}

		[Fact]
		public void PlaguemawTheRotting_SummonsAFriendlyTauntMinionsCopyWithoutTauntWhenItDies()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "BAR_540");
			Minion taunt = CardPlayTestHelper.Board(game.Player1, "CS2_127");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, game.Player2.BoardZone.Single(), taunt);

			Assert.IsType<GraveyardZone>(taunt.Zone);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_127");
			Assert.Equal(1, copy.AttackDamage);
			Assert.Equal(4, copy.Health);
			Assert.False(copy.HasTaunt);
		}
	}
}
