// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class InteractionTest
	{
		private static void Activate(Game game, IPlayable location, ICharacter target = null)
		{
			var action = Assert.Single(game.Player1.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				option.Source == location && option.Target == target);
			Assert.True(game.Process(action));
		}

		private static void Pick(Game game, string id)
		{
			int index = Array.FindIndex(CardPlayTestHelper.ChoiceCards(game), card => card.Id == id);
			Assert.NotEqual(-1, index);
			CardPlayTestHelper.Pick(game, index);
		}

		[Fact]
		public void PartyCrasherSummonsTheHeldMinionAndItAttacksTheChosenEnemy()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			IPlayable thrown = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_370", enemy);

			Assert.Same(game.Player1.BoardZone, thrown.Zone);
			Assert.Same(game.Player2.GraveyardZone, enemy.Zone);
			Assert.Equal(4, ((Minion)thrown).Health);
		}

		[Fact]
		public void VileLibraryBuffsEvenWhenThereAreNoImps()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "REV_371");
			Activate(game, location, target);

			Assert.Equal((5, 6), (target.AttackDamage, target.Health));
			Assert.Equal(1, ((Location)location).Durability);
		}

		[Fact]
		public void DarkveinShadesCastTheLastShadowSpellWhenDestroyed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "CS2_234", first);
			FixtureGameBuilder.PlayMinion(game, "REV_373");
			Minion[] shades = game.Player1.BoardZone.Where(minion => minion.Card.Id == "REV_373t").ToArray();
			Assert.Equal(2, shades.Length);
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_231");

			FixtureGameBuilder.Kill(game, shades[0]);

			Assert.Same(game.Player2.GraveyardZone, second.Zone);
		}

		[Fact]
		public void InvitationCourierOnBoardCopiesANewForeignCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player2, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "REV_377");
			CardPlayTestHelper.PlayFromHand(game, "EX1_339");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
		}

		[Fact]
		public void TwoInvitationCouriersAddOneCopyEach()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player2, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "REV_377");
			FixtureGameBuilder.PlayMinion(game, "REV_377");
			CardPlayTestHelper.PlayFromHand(game, "EX1_339");

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
		}

		[Fact]
		public void SinfulBrandDamagesTheBrandedMinionsHeroWhenItIsHit()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_506", target);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", target);

			Assert.Equal(2, target.Health);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Fact]
		public void KelThuzadResurrectsAVolatileSkeleton()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable kelThuzad = CardPlayTestHelper.Hand(game, "REV_514");
			Minion old = CardPlayTestHelper.Board(game.Player1, "REV_845");
			FixtureGameBuilder.Kill(game, old);
			CardPlayTestHelper.Play(game, kelThuzad);

			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "REV_845");
			Assert.NotSame(old, summoned);
			Assert.Same(game.Player1.GraveyardZone, old.Zone);
		}

		[Fact]
		public void SinstoneGraveyardCountsOtherCardsPlayedAfterItEnteredPlay()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "REV_750");
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Activate(game, location);

			Minion ghost = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "REV_750t2");
			Assert.Equal((2, 2), (ghost.AttackDamage, ghost.Health));
		}

		[Fact]
		public void PrivateEyeComboCastsTwoDifferentSecretsFromDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "EX1_287", "EX1_294");
			FixtureGameBuilder.PlayMinion(game, "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "REV_826");

			Assert.Equal(new[] { "EX1_287", "EX1_294" },
				game.Player1.SecretZone.Select(secret => secret.Card.Id).OrderBy(id => id));
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void DispossessedSoulObtainsACopyWithoutRemovingTheDeckCard()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_750");
			FixtureGameBuilder.PlayMinion(game, "REV_901");
			Pick(game, "CS2_182");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_182"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
		}

		[Fact]
		public void CreepyPaintingTransformsWhenAnotherMinionDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion dying = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_916");
			FixtureGameBuilder.Kill(game, dying);

			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(("CS2_182", 4, 5), (copy.Card.Id, copy.AttackDamage, copy.Health));
		}

		[Fact]
		public void ConvincingDisguiseTurnsAFriendlyMinionIntoOneCostingTwoMore()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "REV_920", target);

			Assert.Equal(2, Assert.Single(game.Player1.BoardZone).Card.Cost);
		}

		[Fact]
		public void BaronessVashjRemainsInPlayAndSummonsThePolymorphSheep()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion vashj = FixtureGameBuilder.PlayMinion(game, "REV_925");

			CardPlayTestHelper.PlayFromHand(game, "CS2_022", vashj);

			Assert.Same(game.Player1.BoardZone, vashj.Zone);
			Assert.Equal("REV_925", vashj.Card.Id);
			Minion sheep = Assert.Single(game.Player1.BoardZone, minion => minion != vashj);
			Assert.Equal(("CS2_tk1", 1, 1), (sheep.Card.Id, sheep.AttackDamage, sheep.Health));
		}

		[Fact]
		public void SilvermoonArcanistRemovesBothHeroesFromSpellOptionsForOneTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "RLK_218");
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.BaseHealth = 7;

			Assert.Null(CardPlayTestHelper.PlayOption(game, frostbolt, game.Player1.Hero));
			Assert.Null(CardPlayTestHelper.PlayOption(game, frostbolt, game.Player2.Hero));
			CardPlayTestHelper.Play(game, frostbolt, enemy);
			Assert.Equal(5, enemy.Damage);

			CardPlayTestHelper.PassRound(game);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fireball, game.Player1.Hero));
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(22, game.Player2.Hero.Health);
		}

		[Fact]
		public void ServiceBellDrawsAllCopiesOfTheChosenClassCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_087", "CS2_087", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_948");
			Pick(game, "CS2_087");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_087"));
			Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void GhastlyGravediggerShufflesTheSelectedCardInsteadOfTheFirstOffer()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "CS2_231", game.Player2);
			IPlayable chosen = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			FixtureGameBuilder.PlayMinion(game, "REV_959");
			Pick(game, "CS2_182");

			Assert.Same(game.Player2.DeckZone, chosen.Zone);
			Assert.Equal("CS2_231", Assert.Single(game.Player2.HandZone).Card.Id);
		}

		[Fact]
		public void ElitistSnobGainsOneOfFourKeywordsWithOnePaladinCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(game, "CS2_087");
			Minion snob = FixtureGameBuilder.PlayMinion(game, "REV_961");

			Assert.Single(new[] { snob.HasDivineShield, snob.HasLifeSteal, snob.IsRush, snob.HasTaunt },
				gained => gained);
		}

		[Fact]
		public void IncorporealCorporalDestroysItselfAfterItAttacks()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion corporal = FixtureGameBuilder.PlayMinion(game, "RLK_117");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, corporal, game.Player2.Hero);

			Assert.Same(game.Player1.GraveyardZone, corporal.Zone);
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		[Fact]
		public void DrakkariEmbalmerGrantsRebornToTheSelectedUndead()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062");
			CardPlayTestHelper.PlayFromHand(game, "RLK_119", target);
			Assert.Equal(1, target[GameTag.REBORN]);

			FixtureGameBuilder.Kill(game, target);

			Minion reborn = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == target.Card.Id);
			Assert.Equal(1, reborn.Health);
		}

		[Fact]
		public void AmorphousSlimeDiscardsAnUndeadAndSummonsThatCardWhenKilled()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable undead = CardPlayTestHelper.Hand(game, "CORE_RLK_062");
			Minion slime = FixtureGameBuilder.PlayMinion(game, "RLK_540");
			Assert.Same(game.Player1.GraveyardZone, undead.Zone);
			FixtureGameBuilder.Kill(game, slime);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CORE_RLK_062", summoned.Card.Id);
			Assert.NotSame(undead, summoned);
		}

		[Fact]
		public void RotgillGrantsToOtherMinionsADeathrattleThatBuffsTheFriendlyBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion sacrificed = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion survivor = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion rotgill = FixtureGameBuilder.PlayMinion(game, "RLK_550");
			FixtureGameBuilder.Kill(game, sacrificed);

			Assert.Equal((2, 2), (survivor.AttackDamage, survivor.Health));
			Assert.Equal((4, 7), (rotgill.AttackDamage, rotgill.Health));
		}

		[Fact]
		public void UnlivingChampionSummonsTwoThreeTwoZombiesAfterAnUndeadDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable champion = CardPlayTestHelper.Hand(game, "RLK_552");
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062"));
			CardPlayTestHelper.Play(game, champion);

			Minion[] zombies = game.Player1.BoardZone.Where(minion => minion.Card.Id == "RLK_909t").ToArray();
			Assert.Equal(2, zombies.Length);
			Assert.All(zombies, minion => Assert.Equal((3, 2), (minion.AttackDamage, minion.Health)));
		}

		[Fact]
		public void BonelordMakesTheFirstCardFreeAndKillsItsOwnerOnTheThirdTurn()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion bonelord = FixtureGameBuilder.PlayMinion(game, "RLK_591");
			FixtureGameBuilder.Kill(game, bonelord);
			CardPlayTestHelper.PassRound(game);
			IPlayable playable = CardPlayTestHelper.Hand(game, "CS2_182");
			Assert.Equal(0, playable.Cost);
			CardPlayTestHelper.Play(game, playable);
			Assert.Equal(10, game.Player1.RemainingMana);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(PlayState.PLAYING, game.Player1.PlayState);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(PlayState.LOST, game.Player1.PlayState);
		}
	}
}
