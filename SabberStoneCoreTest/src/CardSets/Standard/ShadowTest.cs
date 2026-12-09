// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Elder Word (BE_221/222/223), the C'Thun abilities of the BE set (BE_012, BE_014, BE_771,
	/// BE_778), Blade of The Black Empire (BE_227) and Zer'Ontu (BE_790). Every effect goes through the public path:
	/// Options() -> PLAY_CARD / attack / choice -> Game.Process, assertions on the resulting state.
	/// </summary>
	public class ShadowTest
	{
		private const string ShadowWordPain = "CS2_234";  // Shadow (6), destroys a minion with 3 or less Attack, 2 mana
		private const string Moonfire = BoardAndWeaponFixture.Moonfire;    // not Shadow, 0 mana, 1 damage
		private const string SolarEclipse = "DMF_058";   // the next spell this turn is cast twice
		private const string Lightwell = "EX1_341";      // 0/5
		private static readonly string[] Abilities = { "BE_013t1", "BE_013t2", "BE_013t3", "BE_013t4" };

		private static Game New(CardClass p1 = CardClass.PRIEST) => BoardAndWeaponFixture.NewGame(p1, CardClass.MAGE);

		/// <summary>Plays a Shadow spell (Shadow Word: Pain on a fresh enemy Wisp).</summary>
		private static void CastShadow(Game game)
		{
			Controller enemy = game.CurrentPlayer.Opponent;
			Minion wisp = CardPlayTestHelper.Board(enemy, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, ShadowWordPain, wisp);
			Assert.True(wisp.Zone is GraveyardZone);
		}

		/// <summary>A Wild game whose deck holds <paramref name="head"/> in place of the first cards of the vanilla deck.</summary>
		private static Game NewWithDeck(params string[] head)
		{
			List<Card> deck = TestUtils.VanillaDeck();
			deck.RemoveRange(0, head.Length);
			deck.AddRange(head.Select(Cards.FromId));
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck,
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		private static void AssertAbilities(Game game, params string[] expected) =>
			Assert.Equal(expected, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());

		// ---------------- Elder Word: Flay / Foresight / Manifest ----------------

		[Fact]
		public void Flay_DealsThreeToARandomEnemy()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void Foresight_DrawsACardAndReducesItsCostByTwo()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_221");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, drawn.Card.Id);
			Assert.Equal(2, drawn.Cost);
		}

		[Fact]
		public void Manifest_SummonsAFiveFiveLifestealVoidwing()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_222");
			Minion voidwing = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BE_222t", voidwing.Card.Id);
			Assert.Equal((5, 5), (voidwing.AttackDamage, voidwing.Health));
			Assert.True(voidwing.HasLifeSteal);
		}

		[Fact]
		public void ElderWord_TheNextShadowSpellRepeatsIt()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			Assert.Equal(27, game.Player2.Hero.Health);   // the Elder Word does not repeat itself

			CastShadow(game);

			Assert.Equal(24, game.Player2.Hero.Health);   // the copy of Flay: 3 more damage
		}

		[Fact]
		public void ElderWord_RepeatsOnlyOnceNoChain()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			CastShadow(game);
			Assert.Equal(24, game.Player2.Hero.Health);

			CastShadow(game);
			CastShadow(game);

			Assert.Equal(24, game.Player2.Hero.Health);   // the repeat made no new Essence, the old one is spent
		}

		[Fact]
		public void ElderWord_IsNotRepeatedByANonShadowSpellAndWaits()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, Moonfire, wisp);
			Assert.Equal(27, game.Player2.Hero.Health);

			CastShadow(game);

			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void ElderWord_SurvivesTheEndOfTheTurn()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(27, game.Player2.Hero.Health);

			CastShadow(game);

			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void ElderWord_AnotherElderWordIsAShadowSpellThatRepeatsTheFirstAndLeavesItsOwnEssence()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			Assert.Equal(21, game.Player2.Hero.Health);   // Flay 3 + Flay 3 + the repeat of the first Flay 3

			CastShadow(game);

			Assert.Equal(18, game.Player2.Hero.Health);   // the Essence of the second Flay
			CastShadow(game);
			Assert.Equal(18, game.Player2.Hero.Health);
		}

		[Fact]
		public void ElderWord_EveryEssenceRepeatsOnce()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, SolarEclipse);
			CardPlayTestHelper.PlayFromHand(game, "BE_223");   // cast twice: two Essences, neither is triggered by its own spell
			Assert.Equal(24, game.Player2.Hero.Health);

			CastShadow(game);

			Assert.Equal(18, game.Player2.Hero.Health);
		}

		[Fact]
		public void Foresight_TheRepeatDrawsAnotherDiscountedCard()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_221");

			CastShadow(game);

			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal((BoardAndWeaponFixture.Yeti, 2), (p.Card.Id, p.Cost)));
		}

		[Fact]
		public void Manifest_TheRepeatSummonsASecondVoidwing()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_222");

			CastShadow(game);

			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "BE_222t").Length);
		}

		[Fact]
		public void ElderWord_CloneKeepsThePendingRepeatAndIsolatesTheCopy()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_223");
			Game clone = game.Clone(resetRandomSeed: false);

			CastShadow(clone);

			Assert.Equal(24, clone.Player2.Hero.Health);
			Assert.Equal(27, game.Player2.Hero.Health);
			CastShadow(game);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		// ---------------- BE_012 Dark Deacon ----------------

		[Fact]
		public void DarkDeacon_TwoShadowSpellsWhileHoldingOffersAnAbility()
		{
			Game game = New();
			IPlayable deacon = CardPlayTestHelper.Hand(game, "BE_012");
			CastShadow(game);
			CastShadow(game);

			CardPlayTestHelper.Play(game, deacon);

			AssertAbilities(game, Abilities);
			CardPlayTestHelper.Pick(game, 0);   // Wrath: 7 damage split among the enemies
			Assert.Equal(23, game.Player2.Hero.Health);
		}

		[Fact]
		public void DarkDeacon_OneShadowSpellOrOneNonShadowDoesNotCount()
		{
			Game one = New();
			IPlayable deacon = CardPlayTestHelper.Hand(one, "BE_012");
			CastShadow(one);
			Minion wisp = CardPlayTestHelper.Board(one.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(one, Moonfire, wisp);
			CardPlayTestHelper.Play(one, deacon);
			Assert.Null(one.Player1.Choice);
			Assert.Equal(30, one.Player2.Hero.Health);
		}

		[Fact]
		public void DarkDeacon_SpellsCastBeforeItEnteredTheHandDoNotCount()
		{
			Game game = New();
			CastShadow(game);
			CastShadow(game);
			IPlayable deacon = CardPlayTestHelper.Hand(game, "BE_012");

			CardPlayTestHelper.Play(game, deacon);

			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void DarkDeacon_GlareAsksForAnEnemyMinion()
		{
			Game game = New();
			IPlayable deacon = CardPlayTestHelper.Hand(game, "BE_012");
			CastShadow(game);
			CastShadow(game);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, deacon);

			CardPlayTestHelper.Pick(game, 2);   // Glare of C'Thun
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(yeti.Id, game.Player1.Choice.Choices.Single());
			CardPlayTestHelper.Pick(game, 0);

			Assert.True(yeti.Zone is GraveyardZone);   // 5 damage
		}

		// ---------------- BE_014 Spawn of C'Thun ----------------

		[Fact]
		public void SpawnOfCthun_ChoosesAnAbilityOnlyIfCthunStartedInTheDeck()
		{
			Game with = NewWithDeck("BE_013");
			FixtureGameBuilder.PlayMinion(with, "BE_014");
			AssertAbilities(with, Abilities);
			CardPlayTestHelper.Pick(with, 0);   // Wrath: 7 damage split among the enemies
			Assert.Equal(23, with.Player2.Hero.Health);

			Game without = New();
			FixtureGameBuilder.PlayMinion(without, "BE_014");
			Assert.Null(without.Player1.Choice);
			Assert.Equal(30, without.Player2.Hero.Health);
		}

		// ---------------- BE_771 Tentacle Lash ----------------

		[Fact]
		public void TentacleLash_AfterTheHeroAttacksReducesCthunAndChoosesAnAbility()
		{
			Game game = New(CardClass.DEMONHUNTER);
			IPlayable cthun = CardPlayTestHelper.Hand(game, "BE_013");
			int cost = cthun.Cost;
			BoardAndWeaponFixture.PlayWeapon(game, "BE_771");

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(cost - 1, cthun.Cost);
			AssertAbilities(game, Abilities);
			CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(22, game.Player2.Hero.Health);   // 1 from the weapon, 7 from Wrath
		}

		[Fact]
		public void TentacleLash_ChoosesAnAbilityEvenWithoutCthun()
		{
			Game game = New(CardClass.DEMONHUNTER);
			BoardAndWeaponFixture.PlayWeapon(game, "BE_771");

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			AssertAbilities(game, Abilities);
		}

		// ---------------- BE_778 Watch Over ----------------

		[Fact]
		public void WatchOver_TwoDifferentAbilitiesTheSecondWithoutTheFirst()
		{
			Game game = New(CardClass.SHAMAN);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "BE_778");
			AssertAbilities(game, Abilities);

			CardPlayTestHelper.Pick(game, 0);   // Wrath

			Assert.Equal(23, game.Player2.Hero.Health);
			AssertAbilities(game, "BE_013t2", "BE_013t3", "BE_013t4");
			CardPlayTestHelper.Pick(game, 0);   // Domain

			Assert.Equal(croc.Card.ATK + 2, croc.AttackDamage);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void WatchOver_GlareAsksForATargetBeforeTheSecondChoice()
		{
			Game game = New(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_778");

			CardPlayTestHelper.Pick(game, 2);   // Glare of C'Thun

			Assert.Equal(yeti.Id, game.Player1.Choice.Choices.Single());
			CardPlayTestHelper.Pick(game, 0);
			Assert.True(yeti.Zone is GraveyardZone);
			AssertAbilities(game, "BE_013t1", "BE_013t2", "BE_013t4");
			CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(23, game.Player2.Hero.Health);
			Assert.Null(game.Player1.Choice);
		}

		// ---------------- BE_227 Blade of The Black Empire ----------------

		[Fact]
		public void BladeOfTheBlackEmpire_FatigueGoesToTheEnemyAfterAShadowSpellOtherwiseToYou()
		{
			Game game = New();
			BoardAndWeaponFixture.PlayWeapon(game, "BE_227");
			CastShadow(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);   // no Shadow spell this turn
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Equal(29, game.Player1.Hero.Health);

			CardPlayTestHelper.EndTurn(game);
			CastShadow(game);
			CardPlayTestHelper.EndTurn(game);   // the enemy's second Fatigue is 2
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(29, game.Player1.Hero.Health);
		}

		[Fact]
		public void BladeOfTheBlackEmpire_ANonShadowSpellDoesNotCountAndTheFlagResets()
		{
			Game game = New();
			BoardAndWeaponFixture.PlayWeapon(game, "BE_227");
			CastShadow(game);
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, Moonfire, wisp);
			CardPlayTestHelper.PassRound(game);   // the flag of the first turn is spent: this turn has no Shadow spell
			Assert.Equal(29, game.Player2.Hero.Health);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, Moonfire, other);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(29, game.Player1.Hero.Health);
		}

		// ---------------- BE_790 Zer'Ontu ----------------

		[Fact]
		public void ZerOntu_SummonsAZeroOneAndTwoAttackMinionFromTheDeckAndGainsTheirStats()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Wisp, Lightwell, BoardAndWeaponFixture.Yeti);
			Minion zeront = FixtureGameBuilder.PlayMinion(game, "BE_790");

			string[] board = game.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id).ToArray();
			Assert.Equal(new[] { "BE_790", BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Wisp, Lightwell }.OrderBy(id => id).ToArray(), board);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal((3 + 0 + 1 + 2, 3 + 5 + 1 + 3), (zeront.AttackDamage, zeront.Health));
			Assert.True(zeront.HasTaunt);
		}

		[Fact]
		public void ZerOntu_IgnoresLocationsInTheDeck()
		{
			Game game = New();
			Location location = Assert.IsType<Location>(
				CardPlayTestHelper.Deck(game.Player1, "REV_983", BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Croc).Single(p => p.Card.Id == "REV_983"));

			FixtureGameBuilder.PlayMinion(game, "BE_790");

			Assert.Contains(location, game.Player1.DeckZone);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Type == CardType.LOCATION);
		}

		[Fact]
		public void ZerOntu_OnlyOneOfEachAttackAndMissingOnesAreSkipped()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			Minion zeront = FixtureGameBuilder.PlayMinion(game, "BE_790");

			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Wisp));
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal((3 + 1 + 2, 3 + 1 + 3), (zeront.AttackDamage, zeront.Health));
		}
	}
}
