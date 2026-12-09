// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ToyExtraTest
	{
		[Fact]
		public void LabPatron_SummonsAnotherPatronWhenItsOwnerGainsArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion patron = FixtureGameBuilder.PlayMinion(game, "TOY_651");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion != patron);
			Assert.Equal("TOY_651", summoned.Card.Id);
			Assert.Equal(3, summoned.AttackDamage);
			Assert.Equal(3, summoned.Health);
		}

		[Fact]
		public void WindUpSapling_RefreshesTwoCrystalsAfterOneTrade()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			IPlayable sapling = CardPlayTestHelper.Hand(game, "TOY_802");
			var trade = Assert.Single(game.Player1.Options().OfType<TradeTask>(), option => option.Source == sapling);
			Assert.True(game.Process(trade));
			CardPlayTestHelper.PassRound(game);
			Assert.Same(game.Player1.HandZone, sapling.Zone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			CardPlayTestHelper.Play(game, sapling);
			Assert.Equal(4, game.Player1.UsedMana);
			Assert.Equal(6, game.Player1.RemainingMana);
		}

		[Fact]
		public void Owlonius_DoublesOnlyTheSpellDamageBonus()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "TOY_807");
			Assert.Equal(1, game.Player1.CurrentSpellPower);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
		}

		[Fact]
		public void PipsiPainthoof_SummonsOneDeckMinionForEachKeyword()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var deck = CardPlayTestHelper.Deck(game.Player1, "EX1_008", "GIL_113", "CS2_179", "CS2_182");
			Minion pipsi = FixtureGameBuilder.PlayMinion(game, "TOY_812");
			FixtureGameBuilder.Kill(game, pipsi);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(deck.Take(3), minion => Assert.Same(game.Player1.BoardZone, minion.Zone));
			Assert.Same(deck[3], Assert.Single(game.Player1.DeckZone));
		}

		[Fact]
		public void BucketOfSoldiers_SummonsFivePrintedOneOneSoldiersWhenDestroyed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion bucket = FixtureGameBuilder.PlayMinion(game, "TOY_814");
			FixtureGameBuilder.Kill(game, bucket);
			Assert.Equal(5, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, soldier =>
			{
				Assert.StartsWith("TOY_814t", soldier.Card.Id);
				Assert.Equal(1, soldier.AttackDamage);
				Assert.Equal(1, soldier.Health);
			});
		}

		[Fact]
		public void RambunctiousStuffy_GainsRebornWhenItsOwnerCastsFrost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion stuffy = FixtureGameBuilder.PlayMinion(game, "TOY_821");
			Assert.True(stuffy.IsRush);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Equal(0, stuffy[GameTag.REBORN]);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(1, stuffy[GameTag.REBORN]);
		}

		[Fact]
		public void WishUponAStar_BuffsFriendlyMinionsInAllThreeZones()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion board = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion hand = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			Minion deck = (Minion)Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_182"));
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TOY_877");
			Assert.All(new[] { board, hand, deck }, minion =>
			{
				Assert.Equal(6, minion.AttackDamage);
				Assert.Equal(8, minion.Health);
			});
			Assert.Equal(4, enemy.AttackDamage);
			Assert.Equal(5, enemy.Health);
		}

		[Fact]
		public void CosplayContestant_TransformsIntoAThreeFourCopyAfterAnEnemyMinionIsPlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion contestant = FixtureGameBuilder.PlayMinion(game, "TOY_878");
			FixtureGameBuilder.PlayMinion(game, "CS2_172");
			Assert.Equal("TOY_878", contestant.Card.Id);
			CardPlayTestHelper.EndTurn(game);
			Minion original = FixtureGameBuilder.PlayMinion(game, "CS2_182");
			var costume = (Minion)game.IdEntityDic[contestant.Id];
			Assert.Equal(original.Card.Id, costume.Card.Id);
			Assert.Equal(3, costume.AttackDamage);
			Assert.Equal(4, costume.Health);
			Assert.Same(game.Player1.BoardZone, costume.Zone);
		}

		[Fact]
		public void WindUpEnforcer_SummonsTwoCopiesAfterOneTrade()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			IPlayable enforcer = CardPlayTestHelper.Hand(game, "TOY_880");
			var trade = Assert.Single(game.Player1.Options().OfType<TradeTask>(), option => option.Source == enforcer);
			Assert.True(game.Process(trade));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, enforcer);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal("TOY_880", minion.Card.Id));
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 2)]
		public void WorkshopJanitor_DrawsTwoOnlyWhenItsOwnerControlsALocation(bool hasLocation, int draws)
		{
			Game game = FixtureGameBuilder.NewGame();
			if (hasLocation)
				LocationAndEnchantFixture.PlayLocation(game, "TLC_449");
			FixtureGameBuilder.PlayMinion(game, "TOY_891");
			Assert.Equal(draws, game.Player1.HandZone.Count);
		}

		[Fact]
		public void NestingGolem_ResummonsWithOneLessAttackAndHealthUntilItCannotSurvive()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion golem = FixtureGameBuilder.PlayMinion(game, "TOY_893");
			FixtureGameBuilder.Kill(game, golem);
			Minion smaller = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("TOY_893", smaller.Card.Id);
			Assert.Equal(3, smaller.AttackDamage);
			Assert.Equal(2, smaller.Health);
			FixtureGameBuilder.Kill(game, smaller);
			Minion smallest = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, smallest.AttackDamage);
			Assert.Equal(1, smallest.Health);
			FixtureGameBuilder.Kill(game, smallest);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void OrigamiFrog_SwapsAttackWithTheChosenMinion()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion other = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var frog = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_894", other);
			Assert.True(frog.IsRush);
			Assert.Equal(4, frog.AttackDamage);
			Assert.Equal(4, frog.Health);
			Assert.Equal(1, other.AttackDamage);
			Assert.Equal(5, other.Health);
		}

		[Fact]
		public void OrigamiCrane_SwapsHealthWithTheChosenMinion()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion other = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var crane = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_895", other);
			Assert.True(crane.HasTaunt);
			Assert.Equal(5, crane.Health);
			Assert.Equal(4, crane.AttackDamage);
			Assert.Equal(1, other.Health);
			Assert.Equal(4, other.AttackDamage);
		}

		[Fact]
		public void FloppyHydra_ShufflesAFreshCopyWithDoubleAttackAndHealth()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion hydra = FixtureGameBuilder.PlayMinion(game, "TOY_897");
			FixtureGameBuilder.Kill(game, hydra);
			Minion copy = Assert.IsType<Minion>(Assert.Single(game.Player1.DeckZone));
			Assert.Equal("TOY_897", copy.Card.Id);
			Assert.Equal(4, copy.AttackDamage);
			Assert.Equal(8, copy.Health);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, copy);
			Assert.Equal(8, copy.Health);
		}

		[Fact]
		public void RumbleEnthusiast_CountsEdgesOfHandBeforeTheCardLeaves()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "TOY_943");
			IPlayable left = CardPlayTestHelper.Hand(game, "GAME_005");
			IPlayable middle = CardPlayTestHelper.Hand(game, "GAME_005");
			IPlayable right = CardPlayTestHelper.Hand(game, "GAME_005");
			CardPlayTestHelper.Play(game, middle);
			Assert.Equal(0, game.Player2.Hero.Damage);
			CardPlayTestHelper.Play(game, right);
			Assert.Equal(1, game.Player2.Hero.Damage);
			CardPlayTestHelper.Play(game, left);
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void JoymancerJepetto_ReturnsEachEligibleMinionPlayedIncludingDuplicates()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "CS2_168");
			FixtureGameBuilder.PlayMinion(game, "CS2_168");
			FixtureGameBuilder.PlayMinion(game, "CS2_172");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			FixtureGameBuilder.PlayMinion(game, "TOY_960");
			Assert.Equal(new[] { "CS2_168", "CS2_168" }, game.Player1.HandZone.Select(card => card.Card.Id));
		}
	}
}
