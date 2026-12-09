// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class DarkmoonATest
	{
		[Fact]
		public void HerbivoreAssistant_BuffsAFriendlyBeastAndGrantsRush()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable assistant = CardPlayTestHelper.Hand(game, "DINO_419");

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, assistant, beast));
			Assert.Null(CardPlayTestHelper.PlayOption(game, assistant, other));
			CardPlayTestHelper.Play(game, assistant, beast);

			Assert.Equal((5, 4, true), (beast.AttackDamage, beast.Health, beast.IsRush));
			Assert.Equal((4, 5), (other.AttackDamage, other.Health));
		}

		[Fact]
		public void HerbivoreAssistant_CanBePlayedWithoutAFriendlyBeast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable assistant = CardPlayTestHelper.Hand(game, "DINO_419");

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, assistant));
			Assert.Null(CardPlayTestHelper.PlayOption(game, assistant, other));
			CardPlayTestHelper.Play(game, assistant);

			Assert.Equal((4, 5), (other.AttackDamage, other.Health));
		}

		[Fact]
		public void Ghuun_DrawsTwoCardsThatCanBePaidWithHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "DMF_056");
			IPlayable fireball = game.Player1.HandZone.Single(card => card.Card.Id == "CS2_029");
			IPlayable moonfire = game.Player1.HandZone.Single(card => card.Card.Id == "CS2_023");

			Assert.True(fireball.CostsHealth);
			Assert.True(moonfire.CostsHealth);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(2, game.Player1.RemainingMana);
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);

			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(2, game.Player1.RemainingMana);
			Assert.True(moonfire.CostsHealth);
		}

		[Fact]
		public void LunarEclipse_DamagesAMinionAndDiscountsTheNextSpellThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");

			CardPlayTestHelper.PlayFromHand(game, "DMF_057", target);

			Assert.Equal(3, target.Damage);
			Assert.Equal(2, fireball.Cost);
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(6, game.Player1.RemainingMana);
		}

		[Fact]
		public void Gyreworm_DealsThreeDamageOnlyAfterAnElementalWasPlayedLastTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "EX1_283");
			CardPlayTestHelper.PassRound(game);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable gyreworm = CardPlayTestHelper.Hand(game, "DMF_062");

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, gyreworm, target));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, gyreworm, game.Player2.Hero));
			CardPlayTestHelper.PlayFromHand(game, "DMF_062", target);

			Assert.Equal(3, target.Damage);
		}

		[Fact]
		public void Gyreworm_DoesNotDealDamageWithoutAnElementalLastTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Assert.Null(CardPlayTestHelper.PlayOption(game, CardPlayTestHelper.Hand(game, "DMF_062"), target));
			CardPlayTestHelper.PlayFromHand(game, "DMF_062");

			Assert.Equal(0, target.Damage);
		}

		[Fact]
		public void BananaVendor_AddsTwoBananasToEachPlayersHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Clear(game.Player2.HandZone);

			CardPlayTestHelper.PlayFromHand(game, "DMF_065");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "DMF_065t"));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.HandZone, "DMF_065t"));
			Assert.All(game.Player1.HandZone.Where(card => card.Card.Id == "DMF_065t"), card => Assert.Equal(1, card.Cost));
		}

		[Fact]
		public void SilasDarkmoon_OffersBothDirectionsAndRotatesTheBoardAccordingToTheChoice()
		{
			bool thisWayKeepsLeftMinion = PlaySilasAndCheckLeftMinion("DMF_074a");
			bool thatWayKeepsLeftMinion = PlaySilasAndCheckLeftMinion("DMF_074b");

			Assert.True(thisWayKeepsLeftMinion);
			Assert.False(thatWayKeepsLeftMinion);
		}

		[Theory]
		[InlineData("DMF_074a", true)]
		[InlineData("DMF_074b", false)]
		public void SilasDarkmoon_ExchangesEdgeMinionsInOrderWithBothBoardsFull(string directionId, bool rotateLeft)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "DMF_074");
			Minion[] friendlyBefore = game.Player1.BoardZone.ToArray();
			Minion[] enemyBefore = game.Player2.BoardZone.ToArray();
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Contains(choices, card => card.Id == directionId);
			CardPlayTestHelper.Pick(game, choices.ToList().FindIndex(card => card.Id == directionId));

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(7, game.Player2.BoardZone.Count);
			Minion[] expectedFriendly = rotateLeft
				? friendlyBefore.Skip(1).Concat(new[] { enemyBefore[enemyBefore.Length - 1] }).ToArray()
				: new[] { enemyBefore[0] }.Concat(friendlyBefore.Take(friendlyBefore.Length - 1)).ToArray();
			Minion[] expectedEnemy = rotateLeft
				? new[] { friendlyBefore[0] }.Concat(enemyBefore.Take(enemyBefore.Length - 1)).ToArray()
				: enemyBefore.Skip(1).Concat(new[] { friendlyBefore[friendlyBefore.Length - 1] }).ToArray();
			Assert.Equal(expectedFriendly, game.Player1.BoardZone.ToArray());
			Assert.Equal(expectedEnemy, game.Player2.BoardZone.ToArray());
		}

		[Fact]
		public void SilasDarkmoon_WithBrannOffersOneChoiceAndRepeatsInTheClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "LOE_077");
			FixtureGameBuilder.PlayMinion(game, "DMF_074");
			int firstEdge = game.Player1.BoardZone[0].Id;
			int secondEdge = game.Player1.BoardZone[1].Id;
			Game clone = game.Clone(resetRandomSeed: false);
			int choice = System.Array.FindIndex(CardPlayTestHelper.ChoiceCards(clone), card => card.Id == "DMF_074a");

			CardPlayTestHelper.Pick(clone, choice);

			Assert.Null(clone.Player1.Choice);
			Assert.Equal(firstEdge, Assert.Single(clone.Player1.BoardZone).Id);
			Assert.Equal(secondEdge, Assert.Single(clone.Player2.BoardZone).Id);
			Assert.NotNull(game.Player1.Choice);
			Assert.Empty(game.Player2.BoardZone);
		}

		private static bool PlaySilasAndCheckLeftMinion(string directionId)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion left = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "DMF_074");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Contains(choices, card => card.Id == "DMF_074a");
			Assert.Contains(choices, card => card.Id == "DMF_074b");
			int index = choices.ToList().FindIndex(card => card.Id == directionId);
			CardPlayTestHelper.Pick(game, index);

			Assert.Equal(3, game.Player1.BoardZone.Count + game.Player2.BoardZone.Count);
			return game.Player1.BoardZone.Contains(left);
		}

		[Fact]
		public void JewelOfNZoth_SummonsUpToThreeFriendlyDeathrattleMinionsThatDied()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			for (int i = 0; i < 4; i++)
			{
				Minion minion = CardPlayTestHelper.Board(game.Player1, "EX1_096");
				FixtureGameBuilder.Kill(game, minion);
			}
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.PlayFromHand(game, "DMF_084");

			Assert.Equal(3, game.Player1.BoardZone.Count(minion => minion.Card.Id == "EX1_096"));
			Assert.Equal(3, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void JewelOfNZoth_ResurrectsAnInnateDeathrattleMinionThatDiedSilenced()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion hoarder = CardPlayTestHelper.Board(game.Player1, "EX1_096");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", hoarder);
			FixtureGameBuilder.Kill(game, hoarder);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_168"));

			CardPlayTestHelper.PlayFromHand(game, "DMF_084");

			Minion revived = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("EX1_096", revived.Card.Id);
			Assert.True(revived.HasDeathrattle);
		}

		[Fact]
		public void PettingZoo_SummonsAStriderForEachFriendlySecret()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			CardPlayTestHelper.PlayFromHand(game, "EX1_611");

			CardPlayTestHelper.PlayFromHand(game, "DMF_086");

			Minion[] striders = game.Player1.BoardZone.Where(minion => minion.Card.Id == "DMF_086e").ToArray();
			Assert.Equal(3, striders.Length);
			Assert.All(striders, minion => Assert.Equal((3, 3), (minion.AttackDamage, minion.Health)));
		}

		[Fact]
		public void PettingZoo_SummonsOneStriderWithoutASecret()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);

			CardPlayTestHelper.PlayFromHand(game, "DMF_086");

			Minion strider = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("DMF_086e", strider.Card.Id);
			Assert.Equal((3, 3), (strider.AttackDamage, strider.Health));
		}

		[Fact]
		public void TramplingRhino_DealsExcessDamageToTheEnemyHeroAfterKillingAMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion rhino = FixtureGameBuilder.PlayMinion(game, "DMF_087");
			Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			rhino.IsExhausted = false;

			CardPlayTestHelper.Attack(game, rhino, defender);

			Assert.True(defender.IsDead);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(3, rhino.Health);
		}

		[Fact]
		public void TramplingRhino_DoesNotDealFaceDamageWhenDivineShieldPreventsTheKill()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion rhino = FixtureGameBuilder.PlayMinion(game, "DMF_087");
			Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			defender.HasDivineShield = true;
			rhino.IsExhausted = false;

			CardPlayTestHelper.Attack(game, rhino, defender);

			Assert.False(defender.IsDead);
			Assert.False(defender.HasDivineShield);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void TramplingRhino_DealsExcessDamageEvenWhenRetaliationKillsIt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion rhino = FixtureGameBuilder.PlayMinion(game, "DMF_087");
			Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			defender.AttackDamage = 5;
			rhino.IsExhausted = false;

			CardPlayTestHelper.Attack(game, rhino, defender);

			Assert.True(defender.IsDead);
			Assert.True(rhino.IsDead);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void MaximaBlastenheimer_SummonsADeckMinionToAttackTheEnemyHeroAndDie()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "DMF_089");

			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_182");
			Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "CS2_182");
		}

		[Fact]
		public void MaximaBlastenheimer_LeavesALocationInTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable location = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "REV_990"));

			Minion maxima = FixtureGameBuilder.PlayMinion(game, "DMF_089");

			Assert.Same(location, Assert.Single(game.Player1.DeckZone));
			Assert.Same(maxima, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void RevenantRascal_DestroysOneManaCrystalForEachPlayer()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);

			CardPlayTestHelper.PlayFromHand(game, "DMF_115");

			Assert.Equal(9, game.Player1.BaseMana);
			Assert.Equal(9, game.Player2.BaseMana);
		}

		[Fact]
		public void FortuneTeller_GainsOneAttackAndHealthForEachSpellInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "CS2_023");
			CardPlayTestHelper.Hand(game, "CS2_024");
			CardPlayTestHelper.Hand(game, "CS2_182");

			Minion teller = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "DMF_121"));

			Assert.Equal((5, 5), (teller.AttackDamage, teller.Health));
			Assert.True(teller.HasTaunt);
		}

		[Fact]
		public void SafetyInspector_ShufflesTheLowestCostCardAndDraws()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, seed: 251960);
			IPlayable lowest = CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Deck(game.Player1, "EX1_283", "CS2_023");

			CardPlayTestHelper.PlayFromHand(game, "DMF_125");

			Assert.Contains(lowest, game.Player1.HandZone);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void CostumedEntertainer_BuffsOneRandomMinionInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion first = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_168"));
			Minion second = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_182"));
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.PlayFromHand(game, "DMF_189");

			int buffed = new[] { first, second }.Count(card => card.AttackDamage == card.Card[GameTag.ATK] + 2);
			Assert.Equal(1, buffed);
			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void Showstopper_SilencesAllMinionsWhenItDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion showstopper = FixtureGameBuilder.PlayMinion(game, "DMF_191");
			FixtureGameBuilder.Kill(game, showstopper);

			Assert.True(friendly.IsSilenced);
			Assert.True(enemy.IsSilenced);
			Assert.DoesNotContain(showstopper, game.Player1.BoardZone);
		}

		[Fact]
		public void DerailedCoaster_SummonsARushRiderForEachOtherMinionInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.PlayFromHand(game, "DMF_202");

			Minion[] riders = game.Player1.BoardZone.Where(minion => minion.Card.Id == "DMF_523t").ToArray();
			Assert.Equal(2, riders.Length);
			Assert.All(riders, rider => Assert.Equal((1, 1, true), (rider.AttackDamage, rider.Health, rider.IsRush)));
		}

		[Fact]
		public void RelentlessPursuit_GivesHeroAttackAndImmuneUntilTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			game.Player1.Hero.Damage = 5;

			CardPlayTestHelper.PlayFromHand(game, "DMF_219");

			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.True(game.Player1.Hero.IsImmune);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			Assert.False(game.Player1.Hero.IsImmune);
		}

		[Fact]
		public void FelscreamBlast_DamagesTargetAndNeighborsAndLifestealsAllDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			game.Player1.Hero.Damage = 5;
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "DMF_221", target);

			Assert.Equal((1, 1, 1), (left.Damage, target.Damage, right.Damage));
			Assert.Equal(28, game.Player1.Hero.Health);
		}

		[Fact]
		public void BladedLady_CostsOneWhenHeroHasSixAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.PlayFromHand(game, "DMF_219");
			IPlayable lady = CardPlayTestHelper.Hand(game, "DMF_226");

			Assert.Equal(7, game.Player1.Hero.AttackDamage);
			Assert.Equal(1, lady.Cost);
			CardPlayTestHelper.Play(game, lady);
			Assert.Equal((6, 6, true), (((Minion)lady).AttackDamage, ((Minion)lady).Health, ((Minion)lady).IsRush));
		}

		[Fact]
		public void Stiltstepper_GivesHeroAttackWhenTheDrawnCardIsPlayedThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_008");
			game.Player1.Hero.Damage = 5;

			CardPlayTestHelper.PlayFromHand(game, "DMF_229");
			IPlayable drawn = game.Player1.HandZone.Single(card => card.Card.Id == "CS2_008");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, drawn, game.Player2.Hero));
			CardPlayTestHelper.Play(game, drawn, game.Player2.Hero);

			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.Equal(29, game.Player2.Hero.Health);
		}
	}
}
