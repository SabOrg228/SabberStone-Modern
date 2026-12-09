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
	/// family C: combat and deck effects (Hysteria, Boomboss Tho'grun, Down with the Ship, Helya,
	/// Framester, Devouring Swarm, Gunslinger Kurtrus, Galloping Savior, Briarspawn Drake, Observer of Mysteries,
	/// Slagclaw, Morbid Swarm). Public path: Options() -> Game.Process(); explicit decks, empty hands, 10 mana.
	/// </summary>
	public class CombatDeckTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string Wisp = "CS2_231";            // 1/1
		private const string Coin = "GAME_005";
		private const string Dummy = "GVG_093";           // Target Dummy 0/2
		private const string Ogre = "CS2_200";            // Boulderfist Ogre 6/7
		private const string Giant = "EX1_105";           // Mountain Giant 8/8
		private const string FaerieDragon = "NEW1_023";   // 3/2 Dragon
		private const string Kobold = "CS2_142";          // Spell Damage +1
		private const string Counterspell = "EX1_287";

		private static readonly string[] Plagues = { "TTN_450t", "TTN_450t2", "TTN_450t3" };

		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST)
		{
			Game g = FixtureGameBuilder.NewGame(p1, p2);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		private static Minion Board(Game g, string id, Controller c = null) => CardPlayTestHelper.Board(c ?? g.CurrentPlayer, id);

		private static int Count(IEnumerable<IPlayable> zone, string id) => zone.Count(p => p.Card.Id == id);

		// ---------------- YOP_006 Hysteria ----------------

		[Fact]
		public void Hysteria_TargetAttacksTheOnlyOtherMinionUntilItDies()
		{
			Game g = NewGame();
			Minion target = Board(g, Yeti, g.Player2);
			Minion other = Board(g, Yeti, g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "YOP_006", target);
			Assert.Equal(2, target.NumAttacksThisTurn);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.IsType<GraveyardZone>(other.Zone);
			Assert.Equal(0, g.Player1.Hero.Damage);
		}

		[Fact]
		public void Hysteria_StopsWhenNoMinionIsLeftToAttack()
		{
			Game g = NewGame();
			Minion target = Board(g, Yeti, g.Player2);
			Minion[] wisps = { Board(g, Wisp, g.Player1), Board(g, Wisp, g.Player1), Board(g, Wisp, g.Player1) };
			CardPlayTestHelper.PlayFromHand(g, "YOP_006", target);
			Assert.All(wisps, w => Assert.IsType<GraveyardZone>(w.Zone));
			Assert.IsType<BoardZone>(target.Zone);
			Assert.Equal(3, target.Damage);
			Assert.Equal(3, target.NumAttacksThisTurn);
		}

		[Fact]
		public void Hysteria_AlsoAttacksMinionsOfItsOwnSideAndNeverHeroes()
		{
			Game g = NewGame();
			Minion target = Board(g, Yeti, g.Player2);
			Minion friend = Board(g, Wisp, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "YOP_006", target);
			Assert.IsType<GraveyardZone>(friend.Zone);
			Assert.Equal(1, target.Damage);
			Assert.Equal(1, target.NumAttacksThisTurn);
			Assert.Equal(0, g.Player1.Hero.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Hysteria_AtMostThirtyAttacksPerCast()
		{
			Game g = NewGame();
			Minion target = Board(g, Dummy, g.Player2);
			Board(g, Dummy, g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "YOP_006", target);
			Assert.IsType<BoardZone>(target.Zone);
			Assert.Equal(30, target.NumAttacksThisTurn);
		}

		[Fact]
		public void Hysteria_OnlyEnemyMinionsAreValidTargets()
		{
			Game g = NewGame();
			Minion own = Board(g, Yeti, g.Player1);
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable hysteria = CardPlayTestHelper.Hand(g, "YOP_006");
			Assert.Null(CardPlayTestHelper.PlayOption(g, hysteria, own));
			Assert.Null(CardPlayTestHelper.PlayOption(g, hysteria, g.Player2.Hero));
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, hysteria, enemy));
		}

		// ---------------- WW_372 Boomboss Tho'grun / T.N.T. ----------------

		[Fact]
		public void Boomboss_ShufflesThreeTntIntoTheOpponentsDeck()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "WW_372");
			Assert.Equal(23, g.Player2.DeckZone.Count);
			Assert.Equal(3, Count(g.Player2.DeckZone, "WW_372t"));
			Assert.Equal(20, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void Tnt_WhenDrawn_DestroysOneCardInBoardHandAndDeck()
		{
			Game g = NewGame();
			Minion boardCard = Board(g, Yeti, g.Player2);
			IPlayable handCard = CardPlayTestHelper.Hand(g, Wisp, g.Player2);
			IPlayable deckCard = CardPlayTestHelper.Deck(g.Player2, Yeti, "WW_372t")[0];
			CardPlayTestHelper.EndTurn(g);
			Assert.IsType<GraveyardZone>(boardCard.Zone);
			Assert.IsType<GraveyardZone>(handCard.Zone);
			Assert.IsType<GraveyardZone>(deckCard.Zone);
			Assert.Empty(g.Player2.HandZone);
			Assert.Empty(g.Player2.DeckZone);
			Assert.Empty(g.Player2.BoardZone);
		}

		[Fact]
		public void Tnt_NeverDestroysAnotherTnt()
		{
			Game g = NewGame();
			IPlayable otherTnt = CardPlayTestHelper.Hand(g, "WW_372t", g.Player2);
			IPlayable wisp = CardPlayTestHelper.Hand(g, Wisp, g.Player2);
			CardPlayTestHelper.Deck(g.Player2, "WW_372t", "WW_372t");
			CardPlayTestHelper.EndTurn(g);
			Assert.Same(g.Player2.HandZone, otherTnt.Zone);
			Assert.IsType<GraveyardZone>(wisp.Zone);
			Assert.Equal(1, g.Player2.DeckZone.Count);
			Assert.Equal("WW_372t", g.Player2.DeckZone.First().Card.Id);
		}

		[Fact]
		public void Tnt_EmptyZonesAreSkipped()
		{
			Game g = NewGame();
			Minion boardCard = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.Deck(g.Player2, "WW_372t");
			CardPlayTestHelper.EndTurn(g);
			Assert.IsType<GraveyardZone>(boardCard.Zone);
			Assert.Empty(g.Player2.HandZone);
			Assert.Empty(g.Player2.DeckZone);
		}

		// ---------------- TTN_454 Down with the Ship ----------------

		[Fact]
		public void DownWithTheShip_DealsThreeDamageAndShufflesTwoPlagues()
		{
			Game g = NewGame();
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "TTN_454", enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(22, g.Player2.DeckZone.Count);
			Assert.Equal(20, g.Player1.DeckZone.Count);
			Assert.Equal(2, g.Player2.DeckZone.Count(p => Plagues.Contains(p.Card.Id)));
		}

		[Fact]
		public void DownWithTheShip_AppliesSpellDamage()
		{
			Game g = NewGame();
			Board(g, Kobold, g.Player1);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "TTN_454", enemy);
			Assert.Equal(4, enemy.Damage);
		}

		[Fact]
		public void DownWithTheShip_CanTargetAHero()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_454", g.Player2.Hero);
			Assert.Equal(3, g.Player2.Hero.Damage);
		}

		// ---------------- TTN_850 Helya ----------------

		[Fact]
		public void Helya_ShufflesAllThreePlaguesAndMarksItsOwner()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_850");
			Assert.Equal(23, g.Player2.DeckZone.Count);
			foreach (string plague in Plagues)
				Assert.Equal(1, Count(g.Player2.DeckZone, plague));
			Assert.Equal(1, g.IdEntityDic.Values.OfType<Enchantment>()
				.Count(e => e.Card.Id == "TTN_850e1" && e.Controller == g.Player1));
		}

		[Theory]
		[InlineData("TTN_450t")]
		[InlineData("TTN_450t2")]
		[InlineData("TTN_450t3")]
		public void Helya_APlagueDrawnByTheOpponentComesBackAsACopy(string plague)
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_850");
			CardPlayTestHelper.Deck(g.Player2, Yeti, plague);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, g.Player2.DeckZone.Count(p => p.Card.Id == plague));
			Assert.Equal(2, g.Player2.DeckZone.Count);
			Assert.Equal(Yeti, g.Player2.DeckZone.First(p => p.Card.Id != plague).Card.Id);
		}

		[Fact]
		public void Helya_AnotherCardDrawnByTheOpponent_AddsNothing()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TTN_850");
			CardPlayTestHelper.Deck(g.Player2, Yeti, Yeti);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, g.Player2.DeckZone.Count);
			Assert.Equal(1, g.Player2.HandZone.Count);
		}

		[Fact]
		public void Plague_WithoutHelya_IsNotReplaced()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player2, Yeti, "TTN_450t");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, g.Player2.DeckZone.Count);
			Assert.Equal(Yeti, g.Player2.DeckZone.First().Card.Id);
		}

		// ---------------- MAW_005 Framester ----------------

		[Fact]
		public void Framester_ShufflesThreeFramedIntoTheOpponentsDeck()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "MAW_005");
			Assert.Equal(23, g.Player2.DeckZone.Count);
			Assert.Equal(3, Count(g.Player2.DeckZone, "MAW_005t"));
		}

		[Fact]
		public void Framed_WhenDrawn_IsCastAndOverloadsTheDrawer()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player2, Yeti, "MAW_005t");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, g.Player2.OverloadOwed);
			Assert.Equal(0, g.Player1.OverloadOwed);
			Assert.Empty(g.Player2.HandZone);
			Assert.Equal(1, g.Player2.DeckZone.Count);
		}

		[Fact]
		public void Framed_TwoDrawn_OverloadAddsUp()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player2, Yeti, "MAW_005t");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, g.Player2.OverloadOwed);
			CardPlayTestHelper.Deck(g.Player2, Yeti, "MAW_005t");
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(2, g.Player2.OverloadOwed);
		}

		// ---------------- SW_460 Devouring Swarm ----------------

		[Fact]
		public void DevouringSwarm_MinionsAttackInBoardOrderAndTheDeadReturnToTheHand()
		{
			Game g = NewGame();
			Minion target = Board(g, Yeti, g.Player2);
			Minion wisp = Board(g, Wisp, g.Player1);
			Minion yeti = Board(g, Yeti, g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "SW_460", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.IsType<GraveyardZone>(wisp.Zone);
			Assert.IsType<BoardZone>(yeti.Zone);
			Assert.Equal(4, yeti.Damage);
			Assert.Equal(new[] { Wisp }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			Assert.NotSame(wisp, g.Player1.HandZone.First());
		}

		[Fact]
		public void DevouringSwarm_NoMoreAttacksOnceTheTargetIsDead()
		{
			Game g = NewGame();
			Minion target = Board(g, Yeti, g.Player2);
			Minion a = Board(g, Yeti, g.Player1);
			Minion b = Board(g, Yeti, g.Player1);
			Minion c = Board(g, Yeti, g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "SW_460", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(4, a.Damage);
			Assert.Equal(4, b.Damage);
			Assert.Equal(0, c.Damage);
			Assert.Equal(0, c.NumAttacksThisTurn);
			Assert.Equal(1, a.NumAttacksThisTurn);
			Assert.Equal(1, b.NumAttacksThisTurn);
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void DevouringSwarm_EveryDeadMinionComesBack_TargetSurvives()
		{
			Game g = NewGame();
			Minion target = Board(g, Ogre, g.Player2);
			for (int i = 0; i < 3; i++)
				Board(g, Wisp, g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "SW_460", target);
			Assert.IsType<BoardZone>(target.Zone);
			Assert.Equal(3, target.Damage);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Equal(new[] { Wisp, Wisp, Wisp }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void DevouringSwarm_WithoutMinions_OnlyTheSpellIsSpent()
		{
			Game g = NewGame();
			Minion target = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "SW_460", target);
			Assert.Equal(0, target.Damage);
			Assert.Empty(g.Player1.HandZone);
		}

		// ---------------- WW_401 Gunslinger Kurtrus ----------------

		private static Game GameWithDeck(List<Card> deck)
		{
			var g = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PALADIN,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck,
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			g.StartGame();
			g.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			CardPlayTestHelper.Clear(g.Player2.HandZone);
			return g;
		}

		private static List<Card> UniqueDeck() => Cards.AllWild
			.Where(c => c.Type == CardType.MINION && c.Collectible && c.Cost <= 3 && c.Class == CardClass.NEUTRAL)
			.OrderBy(c => c.Id).Take(30).ToList();

		[Fact]
		public void Kurtrus_DeckWithoutDuplicates_KillsAFiveHealthMinionInTheEnemyHand()
		{
			Game g = GameWithDeck(UniqueDeck());
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			IPlayable spell = CardPlayTestHelper.Hand(g, Coin, g.Player2);
			Minion boardMinion = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "WW_401");
			Assert.IsType<GraveyardZone>(yeti.Zone);
			Assert.Same(g.Player2.HandZone, spell.Zone);
			Assert.Equal(0, boardMinion.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Kurtrus_SixShotsOfTwo_TwoYetisInTheHandBothDie()
		{
			Game g = GameWithDeck(UniqueDeck());
			IPlayable a = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			IPlayable b = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "WW_401");
			Assert.IsType<GraveyardZone>(a.Zone);
			Assert.IsType<GraveyardZone>(b.Zone);
		}

		[Fact]
		public void Kurtrus_ThreeYetis_ExactlySixShotsOfTwoLand()
		{
			Game g = GameWithDeck(UniqueDeck());
			var yetis = new[] { CardPlayTestHelper.Hand(g, Yeti, g.Player2), CardPlayTestHelper.Hand(g, Yeti, g.Player2), CardPlayTestHelper.Hand(g, Yeti, g.Player2) };
			CardPlayTestHelper.PlayFromHand(g, "WW_401");
			// a dead Yeti took exactly three shots (6 damage); the survivors keep their damage
			int dealt = yetis.Sum(y => y.Zone is GraveyardZone ? 6 : ((Minion)y).Damage);
			Assert.Equal(12, dealt);
			Assert.Contains(yetis, y => y.Zone is HandZone);
		}

		[Fact]
		public void Kurtrus_DeckWithADuplicate_DoesNothing()
		{
			List<Card> deck = UniqueDeck();
			deck[29] = deck[0];
			Game g = GameWithDeck(deck);
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "WW_401");
			Assert.Same(g.Player2.HandZone, yeti.Zone);
			Assert.Equal(0, ((Minion)yeti).Damage);
		}

		// ---------------- BAR_550 Galloping Savior ----------------

		private static Game SecretGame()
		{
			Game g = NewGame(CardClass.PALADIN, CardClass.PALADIN);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "BAR_550");
			Assert.Equal(1, g.Player2.SecretZone.Count);
			CardPlayTestHelper.EndTurn(g);
			return g;
		}

		[Fact]
		public void GallopingSavior_AfterTheThirdCardOfTheOpponentsTurn_SummonsAHolySteed()
		{
			Game g = SecretGame();
			CardPlayTestHelper.PlayFromHand(g, Coin);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Empty(g.Player2.BoardZone);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Equal(1, g.Player2.BoardZone.Count);
			Minion steed = g.Player2.BoardZone.First();
			Assert.Equal("BAR_550t", steed.Card.Id);
			Assert.Equal(3, steed.AttackDamage);
			Assert.Equal(4, steed.Health);
			Assert.True(steed.HasTaunt);
			Assert.Empty(g.Player2.SecretZone);
		}

		[Fact]
		public void GallopingSavior_TwoCardsAreNotEnough()
		{
			Game g = SecretGame();
			CardPlayTestHelper.PlayFromHand(g, Coin);
			CardPlayTestHelper.PlayFromHand(g, Coin);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Equal(1, g.Player2.SecretZone.Count);
		}

		// ---------------- EDR_453 Briarspawn Drake ----------------

		[Fact]
		public void BriarspawnDrake_EndOfTurn_AttacksAndExcessDamageHitsTheEnemyHero()
		{
			Game g = NewGame();
			Minion drake = Board(g, "EDR_453", g.Player1);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.EndTurn(g);
			Assert.IsType<GraveyardZone>(enemy.Zone);
			Assert.Equal(4, drake.Damage);
			Assert.Equal(7, g.Player2.Hero.Damage);
		}

		[Fact]
		public void BriarspawnDrake_ExcessIsAttackMinusHealth()
		{
			Game g = NewGame();
			Board(g, "EDR_453", g.Player1);
			Minion enemy = Board(g, Giant, g.Player2);
			CardPlayTestHelper.EndTurn(g);
			Assert.IsType<GraveyardZone>(enemy.Zone);
			Assert.Equal(4, g.Player2.Hero.Damage);
		}

		[Fact]
		public void BriarspawnDrake_NoEnemyMinion_DoesNotAttack()
		{
			Game g = NewGame();
			Minion drake = Board(g, "EDR_453", g.Player1);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, drake.NumAttacksThisTurn);
			Assert.Equal(0, drake.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void BriarspawnDrake_OnlyAtTheEndOfItsOwnersTurn()
		{
			Game g = NewGame();
			Minion enemyDrake = Board(g, "EDR_453", g.Player2);
			Minion mine = Board(g, Yeti, g.Player1);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, enemyDrake.NumAttacksThisTurn);
			Assert.Equal(0, mine.Damage);
			CardPlayTestHelper.EndTurn(g);
			Assert.IsType<GraveyardZone>(mine.Zone);
			Assert.Equal(7, g.Player1.Hero.Damage);
		}

		// ---------------- TOY_520 Observer of Mysteries ----------------

		[Fact]
		public void Observer_CastsTwoRandomSecretsAndTheyAreDestroyedAtTheStartOfTheNextTurn()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TOY_520");
			Assert.Equal(2, g.Player1.SecretZone.Count);
			List<IPlayable> secrets = g.Player1.SecretZone.Cast<IPlayable>().ToList();
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, g.Player1.SecretZone.Count);
			CardPlayTestHelper.EndTurn(g);
			Assert.Empty(g.Player1.SecretZone);
			Assert.All(secrets, s => Assert.IsType<GraveyardZone>(s.Zone));
		}

		[Fact]
		public void Observer_OtherSecretsStay()
		{
			Game g = NewGame(CardClass.MAGE);
			IPlayable old = CardPlayTestHelper.PlayFromHand(g, Counterspell);
			CardPlayTestHelper.PlayFromHand(g, "TOY_520");
			Assert.Equal(3, g.Player1.SecretZone.Count);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, g.Player1.SecretZone.Count);
			Assert.Same(old, g.Player1.SecretZone.First());
		}

		[Fact]
		public void Observer_ClonedExpiryDestroysItsStolenSecretInItsCurrentOwnersGraveyard()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TOY_520");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "GVG_074");
			IPlayable stolen = Assert.Single(g.Player2.SecretZone);
			Game clone = g.Clone(resetRandomSeed: false);

			CardPlayTestHelper.EndTurn(clone);

			Assert.Empty(clone.Player1.SecretZone);
			Assert.Empty(clone.Player2.SecretZone);
			Assert.Same(clone.Player2.GraveyardZone, clone.IdEntityDic[stolen.Id].Zone);
			Assert.Same(g.Player2.SecretZone, stolen.Zone);
		}

		// ---------------- TLC_482 Slagclaw ----------------

		[Fact]
		public void Slagclaw_SummonsTwoSizzlingCinders_WithoutKindredNothingTriggers()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "TLC_482");
			Assert.Equal(new[] { "TLC_482", "TLC_249", "TLC_249" }, g.Player1.BoardZone.Select(m => m.Card.Id).ToArray());
			Assert.All(g.Player1.BoardZone.Skip(1), m => Assert.Equal(2, m.AttackDamage));
			Assert.All(g.Player1.BoardZone.Skip(1), m => Assert.Equal(1, m.Health));
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Slagclaw_Kindred_TriggersEveryCindersDeathrattleIncludingTheNewOnes()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, FaerieDragon);
			CardPlayTestHelper.PassRound(g);
			Board(g, "TLC_249", g.Player1);
			FixtureGameBuilder.PlayMinion(g, "TLC_482");
			Assert.Equal(5, g.Player1.BoardZone.Count);   // Faerie Dragon, the old Cinder, Slagclaw and two new Cinders
			Assert.Equal(6, g.Player2.Hero.Damage);   // three Cinders, 2 damage each, no enemy minions
		}

		// ---------------- EDR_813 Morbid Swarm ----------------

		[Fact]
		public void MorbidSwarm_FirstOption_SummonsTwoAnts()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "EDR_813", null, 1);
			Assert.Equal(new[] { "EDR_813at", "EDR_813at" }, g.Player1.BoardZone.Select(m => m.Card.Id).ToArray());
			Assert.All(g.Player1.BoardZone, m => Assert.Equal(1, m.AttackDamage));
			Assert.All(g.Player1.BoardZone, m => Assert.Equal(1, m.Health));
		}

		[Fact]
		public void MorbidSwarm_SecondOption_SpendsTwoCorpsesForFourDamage()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(5);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "EDR_813", enemy, 2);
			Assert.Equal(4, enemy.Damage);
			Assert.Equal(3, g.Player1.Corpses);
			Assert.Empty(g.Player1.BoardZone);
		}

		[Fact]
		public void MorbidSwarm_SecondOptionWithoutCorpses_DoesNothing()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(1);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "EDR_813", enemy, 2);
			Assert.Equal(0, enemy.Damage);
			Assert.Equal(1, g.Player1.Corpses);
		}
	}
}
