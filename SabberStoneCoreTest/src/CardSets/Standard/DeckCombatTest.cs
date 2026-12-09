// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// <summary>
	/// family G: deck, combat and triggers (Disguised Doctor/Detective/Watchman, Distressed Kvaldir,
	/// Curse of Agony, Illidari Inquisitor, Twisted Webweaver, Mass Polymorph, Travelmaster Dungar, Felwalker,
	/// Orion, Devourer of Souls, Volcanomancy, Funhouse Mirror, Steamcleaner). Public path:
	/// Options() -> Game.Process(); explicit decks, empty hands, 10 mana, Wild format.
	/// </summary>
	public class DeckCombatTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string Wisp = "CS2_231";            // 1/1
		private const string Ogre = "CS2_200";            // Boulderfist Ogre 6/7
		private const string Leper = "EX1_029";           // Leper Gnome 2/1, Deathrattle: 2 damage to the enemy hero
		private const string Inventor = "CS2_147";        // Gnomish Inventor, Battlecry: draw a card
		private const string Fireball = "CS2_029";        // 6 damage
		private const string Counterspell = "EX1_287";
		private const string Blight = "JAIL_443t";
		private const string Agony = "ONY_034t";

		private static readonly string[] Plagues = { "TTN_450t", "TTN_450t2", "TTN_450t3" };

		private static Game NewGame(CardClass p1 = CardClass.MAGE, int seed = 251952)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		private static int Count(IEnumerable<IPlayable> zone, string id) => zone.Count(p => p.Card.Id == id);

		private static Minion[] Board(Controller c) => Enumerable.Range(0, c.BoardZone.Count).Select(i => c.BoardZone[i]).ToArray();

		private static List<PlayCardTask> PlayOptions(Game g, IPlayable source) =>
			g.CurrentPlayer.Options().OfType<PlayCardTask>().Where(o => ReferenceEquals(o.Source, source)).ToList();

		private static void PlayFriendlySide(Game g, IPlayable source)
		{
			PlayCardTask task = PlayOptions(g, source).First(o => !o.Disguised);
			Assert.True(g.Process(task));
		}

		private static void PlayEnemySide(Game g, IPlayable source, int position = 0)
		{
			PlayCardTask task = PlayOptions(g, source).First(o => o.Disguised && o.ZonePosition == position);
			Assert.True(g.Process(task));
		}

		private static void Kill(Game g, Minion minion) => CardPlayTestHelper.PlayFromHand(g, Fireball, minion);

		/// <summary>Naturalize: one Mana, but the opponent draws two cards.</summary>
		private static void KillCheap(Game g, Minion minion) => CardPlayTestHelper.PlayFromHand(g, "EX1_161", minion);

		// ---------------- JAIL_442 Disguised Doctor ----------------

		[Fact]
		public void DisguisedDoctor_FriendlySideDeathrattleShufflesFourBlightsIntoItsOwnersDeck()
		{
			Game g = NewGame();
			IPlayable doctor = CardPlayTestHelper.Hand(g, "JAIL_442");
			PlayFriendlySide(g, doctor);
			var minion = (Minion)doctor;
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(1, minion.Health);
			Assert.Equal(1, Count(g.Player1.SetasideZone, "JAIL_442a"));
			Kill(g, minion);
			Assert.Equal(24, g.Player1.DeckZone.Count);
			Assert.Equal(4, Count(g.Player1.DeckZone, Blight));
			Assert.Equal(20, g.Player2.DeckZone.Count);
		}

		[Fact]
		public void DisguisedDoctor_EnemySideDeathrattleShufflesTheBlightsIntoThePlayersOpponentsDeck()
		{
			Game g = NewGame();
			IPlayable doctor = CardPlayTestHelper.Hand(g, "JAIL_442");
			PlayEnemySide(g, doctor);
			var minion = (Minion)doctor;
			Assert.Equal(g.Player2, minion.Controller);
			Assert.Equal(1, Count(g.Player2.SetasideZone, "JAIL_442b"));
			Kill(g, minion);
			Assert.Equal(24, g.Player2.DeckZone.Count);
			Assert.Equal(4, Count(g.Player2.DeckZone, Blight));
			Assert.Equal(20, g.Player1.DeckZone.Count);
		}

		// ---------------- JAIL_452 Disguised Detective ----------------

		[Fact]
		public void DisguisedDetective_FriendlySideOverloadsThePlayer()
		{
			Game g = NewGame();
			IPlayable detective = CardPlayTestHelper.Hand(g, "JAIL_452");
			PlayFriendlySide(g, detective);
			var minion = (Minion)detective;
			Assert.Equal(4, minion.AttackDamage);
			Assert.Equal(3, minion.Health);
			Assert.Equal(1, Count(g.Player1.SetasideZone, "JAIL_452a"));
			Assert.Equal(2, g.Player1.OverloadOwed);
			Assert.Equal(2, g.Player1.OverloadThisGame);
			Assert.Equal(0, g.Player2.OverloadOwed);
			Assert.Equal(0, g.Player2.OverloadThisGame);
		}

		[Fact]
		public void DisguisedDetective_EnemySideOverloadsTheOpponentAndLocksItsMana()
		{
			Game g = NewGame();
			IPlayable detective = CardPlayTestHelper.Hand(g, "JAIL_452");
			PlayEnemySide(g, detective);
			Assert.Equal(1, Count(g.Player2.SetasideZone, "JAIL_452b"));
			Assert.Equal(0, g.Player1.OverloadOwed);
			Assert.Equal(0, g.Player1.OverloadThisGame);
			Assert.Equal(2, g.Player2.OverloadOwed);
			Assert.Equal(2, g.Player2.OverloadThisGame);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, g.Player2.OverloadLocked);
			Assert.Equal(8, g.Player2.RemainingMana);
		}

		// ---------------- JAIL_455 Disguised Watchman ----------------

		[Fact]
		public void DisguisedWatchman_FriendlySideDamagesTheOwnOtherMinionsTwice()
		{
			Game g = NewGame();
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable watchman = CardPlayTestHelper.Hand(g, "JAIL_455");
			PlayFriendlySide(g, watchman);
			Assert.Equal(2, own.Damage);
			Assert.Equal(0, enemy.Damage);
			Assert.Equal(0, ((Minion)watchman).Damage);
			Assert.Equal(0, g.Player1.Hero.Damage);
			Assert.Equal(1, Count(g.Player1.SetasideZone, "JAIL_455a"));
		}

		[Fact]
		public void DisguisedWatchman_EnemySideDamagesTheOpponentsMinionsInstead()
		{
			Game g = NewGame();
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable watchman = CardPlayTestHelper.Hand(g, "JAIL_455");
			PlayEnemySide(g, watchman);
			Assert.Equal(0, own.Damage);
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(0, ((Minion)watchman).Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
			Assert.Equal(1, Count(g.Player2.SetasideZone, "JAIL_455b"));
		}

		// ---------------- TTN_450 Distressed Kvaldir ----------------

		[Fact]
		public void DistressedKvaldir_DeathrattleShufflesTwoPlaguesIntoTheOpponentsDeck()
		{
			Game g = NewGame();
			Minion kvaldir = CardPlayTestHelper.Board(g.Player1, "TTN_450");
			Assert.Equal(3, kvaldir.AttackDamage);
			Assert.Equal(2, kvaldir.Health);
			Kill(g, kvaldir);
			Assert.Equal(22, g.Player2.DeckZone.Count);
			Assert.Equal(20, g.Player1.DeckZone.Count);
			Assert.Equal(2, g.Player2.DeckZone.Count(p => Plagues.Contains(p.Card.Id)));
		}

		[Fact]
		public void DistressedKvaldir_EachPlagueIsPickedIndependently()
		{
			var seen = new HashSet<string>();
			bool pair = false, twoKinds = false;
			for (int seed = 1; seed <= 14; seed++)
			{
				Game g = NewGame(seed: seed);
				Minion kvaldir = CardPlayTestHelper.Board(g.Player1, "TTN_450");
				Kill(g, kvaldir);
				string[] ids = g.Player2.DeckZone.Where(p => Plagues.Contains(p.Card.Id)).Select(p => p.Card.Id).ToArray();
				Assert.Equal(2, ids.Length);
				foreach (string id in ids)
					seen.Add(id);
				pair |= ids[0] == ids[1];
				twoKinds |= ids[0] != ids[1];
			}
			Assert.Equal(3, seen.Count);
			Assert.True(pair);
			Assert.True(twoKinds);
		}

		// ---------------- ONY_034 Curse of Agony ----------------

		[Fact]
		public void CurseOfAgony_ShufflesThreeAgoniesIntoTheOpponentsDeck()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "ONY_034");
			Assert.Equal(9, g.Player1.RemainingMana);
			Assert.Equal(23, g.Player2.DeckZone.Count);
			Assert.Equal(3, Count(g.Player2.DeckZone, Agony));
			Assert.Equal(20, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void Agony_DealsEscalatingFatigueDamageToTheDrawer()
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player2, Yeti, Agony, Agony, Agony);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, g.Player2.Hero.Damage);
			Assert.Equal(0, g.Player1.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(g, Inventor);
			Assert.Equal(3, g.Player2.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(g, Inventor);
			Assert.Equal(6, g.Player2.Hero.Damage);
			Assert.Equal(3, g.Player2.Hero.Fatigue);
			Assert.Equal(0, Count(g.Player2.HandZone, Agony));
		}

		// ---------------- CS3_020 Illidari Inquisitor ----------------

		[Fact]
		public void IllidariInquisitor_AttacksTheSameMinionAfterTheHeroAttackedIt()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "CS2_106");
			Minion inquisitor = CardPlayTestHelper.Board(g.Player1, "CS3_020");
			Minion target = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(1, inquisitor.NumAttacksThisTurn);
			Assert.Equal(4, inquisitor.Damage);
			Assert.Equal(4, g.Player1.Hero.Damage);
		}

		[Fact]
		public void IllidariInquisitor_AttacksTheEnemyHeroToo()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "CS2_106");
			Minion inquisitor = CardPlayTestHelper.Board(g.Player1, "CS3_020");
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(11, g.Player2.Hero.Damage);
			Assert.Equal(1, inquisitor.NumAttacksThisTurn);
			Assert.Equal(0, inquisitor.Damage);
		}

		[Fact]
		public void IllidariInquisitor_StaysIfTheHeroKilledTheTargetOrAMinionAttacked()
		{
			Game g = NewGame();
			CardPlayTestHelper.PlayFromHand(g, "CS2_106");
			Minion inquisitor = CardPlayTestHelper.Board(g.Player1, "CS3_020");
			Minion wisp = CardPlayTestHelper.Board(g.Player2, Wisp);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, wisp);
			Assert.IsType<GraveyardZone>(wisp.Zone);
			Assert.Equal(0, inquisitor.NumAttacksThisTurn);

			Game g2 = NewGame();
			Minion inquisitor2 = CardPlayTestHelper.Board(g2.Player1, "CS3_020");
			Minion yeti = CardPlayTestHelper.Board(g2.Player1, Yeti);
			Minion target = CardPlayTestHelper.Board(g2.Player2, Yeti);
			CardPlayTestHelper.Attack(g2, yeti, target);
			Assert.Equal(0, inquisitor2.NumAttacksThisTurn);
			Assert.Equal(4, target.Damage);
		}

		// ---------------- EDR_540 Twisted Webweaver ----------------

		[Fact]
		public void TwistedWebweaver_DrawsOnlyForAMinionAlreadyPlayed()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, "EDR_540");
			int deck = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Equal(deck, g.Player1.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Equal(deck - 1, g.Player1.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(g, Yeti);
			Assert.Equal(deck - 1, g.Player1.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(g, Yeti);
			Assert.Equal(deck - 2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void TwistedWebweaver_DoesNotDrawForTheOpponentsPlay()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, "EDR_540");
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Equal(20, g.Player1.DeckZone.Count);
		}

		// ---------------- AV_218 Mass Polymorph ----------------

		[Fact]
		public void MassPolymorph_TurnsEveryMinionIntoAOneOneSheep()
		{
			Game g = NewGame();
			Minion damaged = CardPlayTestHelper.Board(g.Player1, Yeti);
			damaged.Damage = 2;
			CardPlayTestHelper.Board(g.Player1, Wisp);
			CardPlayTestHelper.Board(g.Player2, Ogre);
			CardPlayTestHelper.Board(g.Player2, "GVG_093");
			CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "AV_218");
			Assert.Equal(3, g.Player1.RemainingMana);
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.Equal(3, g.Player2.BoardZone.Count);
			Assert.All(Board(g.Player1).Concat(Board(g.Player2)), m =>
			{
				Assert.Equal("AV_218t", m.Card.Id);
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.Equal(0, m.Damage);
			});
		}

		// ---------------- WORK_043 Travelmaster Dungar ----------------

		private static readonly string[] Expansions = { Yeti, "EX1_563", "AT_045", "TTN_903" };

		[Fact]
		public void TravelmasterDungar_SummonsThreeMinionsFromDifferentExpansionsOutOfTheDeck()
		{
			Assert.Equal(Expansions.Length, Expansions.Select(id => Cards.FromId(id).Set).Distinct().Count());
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti, Yeti, Yeti, Yeti, "EX1_563", "AT_045", "TTN_903");
			CardPlayTestHelper.PlayFromHand(g, "WORK_043");
			Minion[] board = Board(g.Player1).Where(m => m.Card.Id != "WORK_043").ToArray();
			Assert.Equal(3, board.Length);
			Assert.Equal(3, board.Select(m => m.Card.Set).Distinct().Count());
			Assert.Equal(5, g.Player1.DeckZone.Count);
			Assert.Equal(0, g.Player1.RemainingMana);
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void TravelmasterDungar_NeverTakesTwoMinionsOfOneExpansion()
		{
			for (int seed = 1; seed <= 10; seed++)
			{
				Game g = NewGame(seed: seed);
				CardPlayTestHelper.Deck(g.Player1, Yeti, Yeti, Yeti, "EX1_563", "EX1_563", "AT_045", "AT_045");
				CardPlayTestHelper.PlayFromHand(g, "WORK_043");
				Minion[] board = Board(g.Player1).Where(m => m.Card.Id != "WORK_043").ToArray();
				Assert.Equal(3, board.Select(m => m.Card.Set).Distinct().Count());
				Assert.Equal(4, g.Player1.DeckZone.Count);
			}
		}

		// ---------------- AV_286 Felwalker ----------------

		[Fact]
		public void Felwalker_CastsTheHighestCostFelSpellFromTheHand()
		{
			Game g = NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable cheap = CardPlayTestHelper.Hand(g, "DRG_206");       // Rain of Fire (Fel, 1)
			IPlayable top = CardPlayTestHelper.Hand(g, "BT_514");          // Immolation Aura (Fel, 2)
			IPlayable other = CardPlayTestHelper.Hand(g, Fireball);        // not a Fel spell
			CardPlayTestHelper.PlayFromHand(g, "AV_286");
			Assert.Equal(2, enemy.Damage);
			Assert.IsType<HandZone>(cheap.Zone);
			Assert.IsType<HandZone>(other.Zone);
			Assert.False(top.Zone is HandZone);
			Assert.Equal(0, g.Player2.Hero.Damage);
			Assert.Equal(4, g.Player1.RemainingMana);
			Assert.Equal(2, g.Player1.HandZone.Count);
		}

		[Fact]
		public void Felwalker_WithoutAFelSpellCastsNothing()
		{
			Game g = NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable other = CardPlayTestHelper.Hand(g, Fireball);
			CardPlayTestHelper.PlayFromHand(g, "AV_286");
			Assert.Equal(0, enemy.Damage);
			Assert.IsType<HandZone>(other.Zone);
			var felwalker = Board(g.Player1).Single();
			Assert.Equal(3, felwalker.AttackDamage);
			Assert.Equal(7, felwalker.Health);
			Assert.True(felwalker.HasTaunt);
		}

		// ---------------- REV_515 Orion, Mansion Manager ----------------

		[Fact]
		public void Orion_AfterAFriendlySecretIsRevealedCastsADifferentMageSecretAndGrows()
		{
			for (int seed = 1; seed <= 20; seed++)
			{
				Game g = NewGame(seed: seed);
				Minion orion = CardPlayTestHelper.Board(g.Player1, "REV_515");
				CardPlayTestHelper.PlayFromHand(g, Counterspell);
				CardPlayTestHelper.EndTurn(g);
				CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
				Assert.Equal(1, Count(g.Player1.GraveyardZone, Counterspell));
				Assert.Equal(1, g.Player1.SecretZone.Count);
				Assert.NotEqual(Counterspell, g.Player1.SecretZone.First().Card.Id);
				Assert.True(g.Player1.SecretZone.First().Card.IsSecret);
				Assert.Equal(CardClass.MAGE, g.Player1.SecretZone.First().Card.Class);
				Assert.Equal(5, orion.AttackDamage);
				Assert.Equal(7, orion.Health);
			}
		}

		[Fact]
		public void Orion_IgnoresTheOpponentsSecret()
		{
			Game g = NewGame();
			Minion orion = CardPlayTestHelper.Board(g.Player1, "REV_515");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Counterspell);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player2.Hero);
			Assert.Equal(1, Count(g.Player2.GraveyardZone, Counterspell));
			Assert.Equal(0, g.Player1.SecretZone.Count);
			Assert.Equal(3, orion.AttackDamage);
			Assert.Equal(5, orion.Health);
		}

		// ---------------- RLK_538 Devourer of Souls ----------------

		[Fact]
		public void DevourerOfSouls_GainsTheDeathrattleOfAFriendlyMinionThatDied()
		{
			Game g = NewGame();
			Minion devourer = CardPlayTestHelper.Board(g.Player1, "RLK_538");
			Minion leper = CardPlayTestHelper.Board(g.Player1, Leper);
			Assert.False(devourer.HasDeathrattle);
			Kill(g, leper);
			Assert.Equal(2, g.Player2.Hero.Damage);
			Assert.True(devourer.HasDeathrattle);
			Kill(g, devourer);
			Assert.Equal(4, g.Player2.Hero.Damage);
		}

		[Fact]
		public void DevourerOfSouls_GainsEveryDeathrattleItSees()
		{
			Game g = NewGame();
			Minion devourer = CardPlayTestHelper.Board(g.Player1, "RLK_538");
			Minion first = CardPlayTestHelper.Board(g.Player1, Leper);
			Minion second = CardPlayTestHelper.Board(g.Player1, Leper);
			KillCheap(g, first);
			KillCheap(g, second);
			Assert.Equal(4, g.Player2.Hero.Damage);
			KillCheap(g, devourer);
			Assert.Equal(8, g.Player2.Hero.Damage);
		}

		[Fact]
		public void DevourerOfSouls_IgnoresEnemyMinionsAndMinionsWithoutDeathrattle()
		{
			Game g = NewGame();
			Minion devourer = CardPlayTestHelper.Board(g.Player1, "RLK_538");
			Minion enemyLeper = CardPlayTestHelper.Board(g.Player2, Leper);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, Yeti);
			KillCheap(g, enemyLeper);
			Assert.False(devourer.HasDeathrattle);
			KillCheap(g, yeti);
			Assert.False(devourer.HasDeathrattle);
			KillCheap(g, devourer);
			Assert.Equal(2, g.Player1.Hero.Damage);   // the enemy Leper Gnome's own Deathrattle
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		// ---------------- TSC_056 Volcanomancy ----------------

		[Fact]
		public void Volcanomancy_WhenTheChosenMinionDiesDealsThreeToAllOtherMinions()
		{
			Game g = NewGame();
			Minion chosen = CardPlayTestHelper.Board(g.Player2, Yeti);
			Minion friend = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion other = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TSC_056", chosen);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(0, other.Damage);
			Kill(g, chosen);
			Assert.IsType<GraveyardZone>(chosen.Zone);
			Assert.Equal(3, friend.Damage);
			Assert.Equal(3, other.Damage);
			Assert.Equal(0, g.Player1.Hero.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Volcanomancy_AcceptsAnyMinionButNoHero()
		{
			Game g = NewGame();
			Minion own = CardPlayTestHelper.Board(g.Player1, Wisp);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(g, "TSC_056");
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, spell, own));
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, spell, enemy));
			Assert.Null(CardPlayTestHelper.PlayOption(g, spell, g.Player1.Hero));
			Assert.Null(CardPlayTestHelper.PlayOption(g, spell, g.Player2.Hero));
		}

		[Fact]
		public void Volcanomancy_ChosenFriendlyMinionAlsoHitsTheEnemyBoard()
		{
			Game g = NewGame();
			Minion chosen = CardPlayTestHelper.Board(g.Player1, Wisp);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TSC_056", chosen);
			Kill(g, chosen);
			Assert.Equal(3, enemy.Damage);
		}

		// ---------------- MIS_714 Funhouse Mirror ----------------

		[Fact]
		public void FunhouseMirror_SummonsACopyOfAnEnemyMinionThatAttacksTheOriginal()
		{
			Game g = NewGame();
			Minion original = CardPlayTestHelper.Board(g.Player2, Ogre);
			CardPlayTestHelper.PlayFromHand(g, "MIS_714", original);
			Minion[] mine = Board(g.Player1);
			Assert.Single(mine);
			Assert.Equal(Ogre, mine[0].Card.Id);
			Assert.Equal(6, mine[0].Damage);
			Assert.Equal(6, original.Damage);
			Assert.Equal(7, g.Player1.RemainingMana);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void FunhouseMirror_CopyAndOriginalTradeBlows()
		{
			Game g = NewGame();
			Minion original = CardPlayTestHelper.Board(g.Player2, Wisp);
			CardPlayTestHelper.PlayFromHand(g, "MIS_714", original);
			Assert.IsType<GraveyardZone>(original.Zone);
			Assert.Empty(Board(g.Player1));
			Game g2 = NewGame();
			Minion yeti = CardPlayTestHelper.Board(g2.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g2, "MIS_714", yeti);
			Assert.Equal(4, yeti.Damage);
			Assert.Equal(4, Board(g2.Player1).Single().Damage);
		}

		[Fact]
		public void FunhouseMirror_OnlyEnemyMinionsAreValidTargets()
		{
			Game g = NewGame();
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(g, "MIS_714");
			Assert.Null(CardPlayTestHelper.PlayOption(g, spell, own));
			Assert.Null(CardPlayTestHelper.PlayOption(g, spell, g.Player2.Hero));
			Assert.NotNull(CardPlayTestHelper.PlayOption(g, spell, enemy));
		}

		// ---------------- REV_946 Steamcleaner (the same card as CORE_REV_946) ----------------

		[Fact]
		public void Steamcleaner_DestroysDeckCardsThatDidNotStartThereInBothDecks()
		{
			Game g = FixtureGameBuilder.NewGame();
			int mine = g.Player1.DeckZone.Count, theirs = g.Player2.DeckZone.Count;
			IPlayable added = Entity.FromCard(g.Player1, Cards.FromId(Yeti));
			g.Player1.DeckZone.Add(added);
			IPlayable given = Entity.FromCard(g.Player2, Cards.FromId(Ogre));
			g.Player2.DeckZone.Add(given);
			IPlayable cleaner = CardPlayTestHelper.PlayFromHand(g, "REV_946");
			var minion = (Minion)cleaner;
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(5, minion.Health);
			Assert.Equal(mine, g.Player1.DeckZone.Count);
			Assert.Equal(theirs, g.Player2.DeckZone.Count);
			Assert.Contains(added, g.Player1.GraveyardZone);
			Assert.Contains(given, g.Player2.GraveyardZone);
		}
	}
}
