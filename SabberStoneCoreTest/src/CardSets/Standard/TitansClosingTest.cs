// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TitansClosingTest
	{
		[Fact]
		public void CarelessMechanist_DiesOnTheSecondDraw()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			Minion mechanist = FixtureGameBuilder.PlayMinion(game, "TTN_731");
			Assert.Equal(1, game.Player1.NumCardsDrawnThisTurn);
			Assert.Same(game.Player1.BoardZone, mechanist.Zone);
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Equal(2, game.Player1.NumCardsDrawnThisTurn);
			Assert.Same(game.Player1.GraveyardZone, mechanist.Zone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void CarelessMechanist_DiesWhenTheSecondDrawIsTheDrawnOriginal()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "ULD_250");
			Minion mechanist = FixtureGameBuilder.PlayMinion(game, "TTN_731");
			Assert.Equal(1, game.Player1.NumCardsDrawnThisTurn);
			CardPlayTestHelper.PlayFromHand(game, "DED_002");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			int index = System.Array.FindIndex(choices, c => c.Id == "ULD_250");
			Assert.True(index >= 0, "Moonlit Guidance did not offer the deck copy");
			IPlayable copy = CardPlayTestHelper.Pick(game, index);
			CardPlayTestHelper.Play(game, copy);
			Assert.Equal(2, game.Player1.NumCardsDrawnThisTurn);
			Assert.Same(game.Player1.GraveyardZone, mechanist.Zone);
		}

		[Fact]
		public void DisguisedKthir_ShiftsAgainEvenAfterChangingCardType()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable shifter = CardPlayTestHelper.Hand(game, "TTN_741");
			CardPlayTestHelper.Deck(game.Player2, "CS2_024", "CS2_024");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal("CS2_024", game.IdEntityDic[shifter.Id].Card.Id);
			Assert.IsType<Spell>(game.IdEntityDic[shifter.Id]);
			CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182");
			CardPlayTestHelper.PassRound(game);
			IPlayable shifted = game.IdEntityDic[shifter.Id];
			Assert.IsType<Minion>(shifted);
			Assert.Equal("CS2_182", shifted.Card.Id);
			Assert.Same(game.Player1.HandZone, shifted.Zone);
			CardPlayTestHelper.Play(game, shifted);
			Assert.Same(game.Player1.BoardZone, shifted.Zone);
		}

		[Fact]
		public void Hodir_SetsOnlyTheNextThreePlayedMinionsToEightEight()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "TTN_752");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, game.Player1.BoardZone.Single(m => m.Card.Id == "CS2_101t").AttackDamage);
			for (int i = 0; i < 3; i++)
			{
				Minion buffed = FixtureGameBuilder.PlayMinion(game, "CS2_231");
				Assert.Equal(8, buffed.AttackDamage);
				Assert.Equal(8, buffed.Health);
			}
			Minion fourth = FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.Equal(1, fourth.AttackDamage);
			Assert.Equal(1, fourth.Health);
		}

		[Fact]
		public void RavenousKraken_ConsumesAnotherMinionAndSummonsItAsDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion food = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable krakenInHand = CardPlayTestHelper.Hand(game, "TTN_754");
			Assert.Null(CardPlayTestHelper.PlayOption(game, krakenInHand, enemy));
			CardPlayTestHelper.Play(game, krakenInHand, food);
			Assert.Same(game.Player1.GraveyardZone, food.Zone);
			FixtureGameBuilder.Kill(game, (Minion)krakenInHand);
			Minion restored = Assert.Single(game.Player1.BoardZone);
			Assert.NotSame(food, restored);
			Assert.Equal("CS2_182", restored.Card.Id);
			Assert.Equal(4, restored.AttackDamage);
			Assert.Equal(5, restored.Health);
		}

		[Fact]
		public void TroggExile_DoesFourDamageToItsOwnerAndHasRush()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion trogg = FixtureGameBuilder.PlayMinion(game, "TTN_832");
			Assert.True(trogg.IsRush);
			Assert.Equal(4, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Jotun_CopiesOnlyTheFirstSpellDrawnPerTurnAndKeepsTheOriginal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_024", "CS2_024", "CS2_024");
			Minion jotun = FixtureGameBuilder.PlayMinion(game, "TTN_842");
			FixtureGameBuilder.Kill(game, jotun);
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Same(game.Player1.HandZone, deck[2].Zone);
			Assert.Equal(3, game.Player2.Hero.Damage);
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Same(game.Player1.HandZone, deck[1].Zone);
			Assert.Equal(3, game.Player2.Hero.Damage);
			CardPlayTestHelper.PassRound(game);
			Assert.Same(game.Player1.HandZone, deck[0].Zone);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Jotun_DoesNotCopyTheSecondSpellDrawnAfterItsBattlecry()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_024", "CS2_024");
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Same(game.Player1.HandZone, deck[1].Zone);
			FixtureGameBuilder.PlayMinion(game, "TTN_842");
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Same(game.Player1.HandZone, deck[0].Zone);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ArguniteGolem_AttackFollowsThisTurnsDrawCountAndResets()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion golem = FixtureGameBuilder.PlayMinion(game, "TTN_844");
			Assert.Equal(2, golem.AttackDamage);
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			FixtureGameBuilder.PlayMinion(game, "EX1_015");
			Assert.Equal(4, golem.AttackDamage);
			Assert.Equal(5, golem.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, golem.AttackDamage);
		}

		[Fact]
		public void JudgeUnworthy_SetsTargetHealthBeforeDealingOneToAllEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion other = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TTN_853", target);
			Assert.Same(game.Player2.GraveyardZone, target.Zone);
			Assert.Equal(1, other.Damage);
			Assert.Equal(1, game.Player2.Hero.Damage);
			Assert.Equal(0, friendly.Damage);
		}

		[Fact]
		public void DiscipleOfAmitus_UsesTheExistingEarthenSummonCount()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "TTN_900t");
			FixtureGameBuilder.PlayMinion(game, "TTN_856");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(new[] { 2, 4 }, game.Player1.BoardZone.Where(m => m.Card.Id == "TTN_900t")
				.Select(m => m.AttackDamage).OrderBy(attack => attack).ToArray());
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(new[] { 2, 4, 6 }, game.Player1.BoardZone.Where(m => m.Card.Id == "TTN_900t")
				.Select(m => m.Health).OrderBy(health => health).ToArray());
		}

		[Fact]
		public void Tyr_ResurrectsOneFromEachPrintedAttackBucketInItsClass()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			foreach (string id in new[] { "GVG_058", "EX1_362", "TTN_856", "CS2_182" })
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, id));
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "TTN_857");
			Assert.Equal(new[] { "EX1_362", "GVG_058", "TTN_856", "TTN_857" },
				game.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id).ToArray());
		}

		[Fact]
		public void FateSplitter_GetsTheOpponentsLastPlayedCard()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion splitter = FixtureGameBuilder.PlayMinion(game, "TTN_859");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", splitter);
			Assert.Same(game.Player1.GraveyardZone, splitter.Zone);
			Assert.Equal("CS2_024", Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void AncientOfGrowth_ResolvesTheSelectedEffect(int option)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion treant = CardPlayTestHelper.Board(game.Player1, "EX1_tk9");
			Minion outsider = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "TTN_926", option);
			Assert.Same(outsider, game.IdEntityDic[outsider.Id]);
			if (option == 1)
				Assert.Equal(4, game.Player1.BoardZone.Count(m => m.Card.Name == "Treant"));
			else
			{
				Minion ancient = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "TTN_903t4");
				Assert.Equal(5, ancient.AttackDamage);
				Assert.Equal(5, ancient.Health);
				Assert.True(ancient.HasTaunt);
				Assert.Equal(treant.Id, ancient.Id);
			}
		}

		[Fact]
		public void ConservatorNymph_CanOnlyChooseAFriendlyTreant()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion ours = CardPlayTestHelper.Board(game.Player1, "EX1_tk9");
			Minion nonTreant = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "EX1_tk9");
			IPlayable nymph = CardPlayTestHelper.Hand(game, "TTN_927");
			Assert.Null(CardPlayTestHelper.PlayOption(game, nymph, nonTreant));
			Assert.Null(CardPlayTestHelper.PlayOption(game, nymph, theirs));
			CardPlayTestHelper.Play(game, nymph, ours);
			Minion ancient = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "TTN_903t4");
			Assert.Equal(5, ancient.AttackDamage);
			Assert.Equal(5, ancient.Health);
			Assert.True(ancient.HasTaunt);
			Assert.Same(theirs, Assert.Single(game.Player2.BoardZone));
		}
	}
}
