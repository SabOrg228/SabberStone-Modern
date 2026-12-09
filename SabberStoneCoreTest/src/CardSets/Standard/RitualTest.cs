// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Rituals "In 2 turns" (BE_085, BE_005, BE_090 and its three rituals) and Setesh (BE_557).
	/// A ritual is cast on turn T, counts the owner's turn starts (T+2 is the first, T+4 the second) and fires on the
	/// second, as observed in replays. Every effect goes through the public path.
	/// </summary>
	public class RitualTest
	{
		private static readonly string[] RitualIds = { "BE_090t1", "BE_090t2", "BE_090t3" };

		private static Game New(CardClass p1 = CardClass.WARLOCK) => BoardAndWeaponFixture.NewGame(p1, CardClass.MAGE);

		private static void Rounds(Game game, int n)
		{
			for (int i = 0; i < n; i++)
				CardPlayTestHelper.PassRound(game);
		}

		private static void Fill(Controller c, string id, int n) => CardPlayTestHelper.Deck(c, Enumerable.Repeat(id, n).ToArray());

		/// <summary>Casts Ritual of Summoning and lets it complete (two own turn starts).</summary>
		private static void CompleteARitual(Game game)
		{
			CardPlayTestHelper.PlayFromHand(game, "BE_085");
			Rounds(game, 2);
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "BE_085t").Length);
		}

		// ---------------- BE_085 Ritual of Summoning ----------------

		[Fact]
		public void RitualOfSummoning_SummonsTwoBrutesOnTheSecondOwnTurnStart()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_085");
			Assert.Empty(game.Player1.BoardZone);

			Rounds(game, 1);
			Assert.Empty(game.Player1.BoardZone);

			Rounds(game, 1);
			Minion[] brutes = BoardAndWeaponFixture.BoardOf(game.Player1, "BE_085t");
			Assert.Equal(2, brutes.Length);
			Assert.All(brutes, m => Assert.Equal((3, 5, true), (m.AttackDamage, m.Health, m.HasTaunt)));

			Rounds(game, 2);
			Assert.Equal(2, game.Player1.BoardZone.Count);   // once
		}

		[Fact]
		public void RitualOfSummoning_TheOpponentsTurnsDoNotCount()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_085");
			CardPlayTestHelper.EndTurn(game);   // opponent's turn start
			CardPlayTestHelper.EndTurn(game);   // my first start
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);   // my second start
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void RitualOfSummoning_CloneInTheMiddleOfTheCountFiresOnlyInTheCopy()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_085");
			Rounds(game, 1);
			Game clone = game.Clone(resetRandomSeed: false);

			Rounds(clone, 1);

			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(clone.Player1, "BE_085t").Length);
			Assert.Empty(game.Player1.BoardZone);
			Rounds(game, 1);
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "BE_085t").Length);
		}

		// ---------------- BE_005 Ritual of Excess ----------------

		[Fact]
		public void RitualOfExcess_DrawsTwoCardsThatCostTwoLess()
		{
			Game game = New();
			Fill(game.Player1, BoardAndWeaponFixture.Yeti, 12);
			CardPlayTestHelper.PlayFromHand(game, "BE_005");
			Rounds(game, 1);
			Assert.Single(game.Player1.HandZone);   // the turn draw
			Assert.Equal(4, game.Player1.HandZone[0].Cost);

			Rounds(game, 1);

			Assert.Equal(4, game.Player1.HandZone.Count);   // two turn draws and the ritual's two
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Cost == 2));
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Cost == 4));
		}

		// ---------------- BE_557 Setesh ----------------

		[Fact]
		public void Setesh_GainsTwentyArmorAndTwoTurnsLaterConvertsTheArmorIntoAGolem()
		{
			Game game = New(CardClass.WARRIOR);
			Minion setesh = FixtureGameBuilder.PlayMinion(game, "BE_557");
			Assert.Equal(20, game.Player1.Hero.Armor);
			Assert.Equal((7, 7), (setesh.AttackDamage, setesh.Health));

			Rounds(game, 1);
			Assert.Equal(20, game.Player1.Hero.Armor);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "BE_561t"));

			Rounds(game, 1);
			Assert.Equal(0, game.Player1.Hero.Armor);
			Minion golem = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "BE_561t"));
			Assert.Equal((20, 20, true), (golem.AttackDamage, golem.Health, golem.HasTaunt));
		}

		[Fact]
		public void Setesh_TheCountContinuesAfterItDiesAndUsesTheArmorAtTheMoment()
		{
			Game game = New(CardClass.WARRIOR);
			Minion setesh = FixtureGameBuilder.PlayMinion(game, "BE_557");
			FixtureGameBuilder.Kill(game, setesh);
			Rounds(game, 1);
			FixtureGameBuilder.PlayMinion(game, "BE_572");   // Battlecry: gain 3 Armor
			Assert.Equal(23, game.Player1.Hero.Armor);

			Rounds(game, 1);

			Minion golem = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "BE_561t"));
			Assert.Equal((23, 23), (golem.AttackDamage, golem.Health));
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		// ---------------- BE_090 Kith'ix ----------------

		[Fact]
		public void Kithix_WithoutACompletedRitualIsJustABody()
		{
			Game game = New();
			Minion kithix = FixtureGameBuilder.PlayMinion(game, "BE_090");
			Assert.Null(game.Player1.Choice);
			Assert.Equal((6, 6), (kithix.AttackDamage, kithix.Health));
		}

		[Fact]
		public void Kithix_AfterACompletedRitualChoosesASinisterRitual()
		{
			Game game = New();
			CompleteARitual(game);

			FixtureGameBuilder.PlayMinion(game, "BE_090");

			Assert.Equal(RitualIds, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());
		}

		[Fact]
		public void Kithix_AnUnfinishedRitualDoesNotCount()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_085");
			Rounds(game, 1);

			FixtureGameBuilder.PlayMinion(game, "BE_090");

			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void Kithix_RitualOfCthunCountsAsACompletedRitual()
		{
			Game game = New();
			CardPlayTestHelper.PlayFromHand(game, "BE_726");
			Rounds(game, 2);
			CardPlayTestHelper.Pick(game, 0);   // the C'Thun ability of the finished ritual

			FixtureGameBuilder.PlayMinion(game, "BE_090");

			Assert.Equal(RitualIds, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());
		}

		[Fact]
		public void Kithix_PendingChoiceCloneStartsTheRitualInTheClone()
		{
			Game game = New();
			CompleteARitual(game);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "BE_090");

			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Pick(clone, 2);   // Ritual of Conquest
			Rounds(clone, 2);

			Minion cloned = clone.Player1.BoardZone.OfType<Minion>().Single(m => m.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Equal((8, 9), (cloned.AttackDamage, cloned.Health));
			Assert.Equal((2, 3), (croc.AttackDamage, croc.Health));
		}

		[Fact]
		public void RitualOfConquest_GivesYourMinionsSixSixWhereverTheyAre()
		{
			Game game = New();
			CompleteARitual(game);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			var raptor = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raptor);
			IPlayable spell = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			Fill(game.Player1, BoardAndWeaponFixture.Wisp, 8);
			FixtureGameBuilder.PlayMinion(game, "BE_090");
			CardPlayTestHelper.Pick(game, 2);   // Ritual of Conquest
			Assert.Equal(2, croc.AttackDamage);

			Rounds(game, 1);
			Assert.Equal(2, croc.AttackDamage);
			Rounds(game, 1);

			Assert.Equal((8, 9), (croc.AttackDamage, croc.Health));
			Assert.Equal((9, 8), (raptor.AttackDamage, raptor.Health));
			Assert.Equal(spell.Card.Cost, spell.Cost);
			Assert.NotEmpty(game.Player1.DeckZone);
			Assert.All(game.Player1.DeckZone.OfType<Minion>(), m => Assert.Equal((7, 7), (m.AttackDamage, m.Health)));
			Assert.All(game.Player1.HandZone.OfType<Minion>().Where(m => m.Card.Id == BoardAndWeaponFixture.Wisp),
				m => Assert.Equal((7, 7), (m.AttackDamage, m.Health)));
		}

		[Fact]
		public void RitualOfConquest_DoesNotBuffLocationsAnywhere()
		{
			Game game = New();
			CompleteARitual(game);
			Location boardLocation = LocationAndEnchantFixture.PlayLocation(game, "REV_983");
			Location handLocation = Assert.IsType<Location>(CardPlayTestHelper.Hand(game, "REV_290"));
			CardPlayTestHelper.Deck(game.Player1, "REV_602");
			Location deckLocation = Assert.IsType<Location>(game.Player1.DeckZone.Single());
			(int boardAttack, int boardHealth) = (boardLocation.AttackDamage, boardLocation.Health);
			(int handAttack, int handHealth) = (handLocation.AttackDamage, handLocation.Health);
			(int deckAttack, int deckHealth) = (deckLocation.AttackDamage, deckLocation.Health);

			FixtureGameBuilder.PlayMinion(game, "BE_090");
			CardPlayTestHelper.Pick(game, 2);   // Ritual of Conquest
			Rounds(game, 2);

			Assert.Equal((boardAttack, boardHealth), (boardLocation.AttackDamage, boardLocation.Health));
			Assert.Equal((handAttack, handHealth), (handLocation.AttackDamage, handLocation.Health));
			Assert.Equal((deckAttack, deckHealth), (deckLocation.AttackDamage, deckLocation.Health));
			Assert.DoesNotContain(boardLocation.AppliedEnchantments ?? new List<Enchantment>(), e => e.Card.Id == "BE_090e1");
			Assert.DoesNotContain(handLocation.AppliedEnchantments ?? new List<Enchantment>(), e => e.Card.Id == "BE_090e1");
			Assert.DoesNotContain(deckLocation.AppliedEnchantments ?? new List<Enchantment>(), e => e.Card.Id == "BE_090e1");
		}

		[Fact]
		public void RitualOfFamine_DrawsFiveCardsFromTheOpponentsDeck()
		{
			Game game = New();
			CompleteARitual(game);
			Fill(game.Player2, BoardAndWeaponFixture.Yeti, 20);
			int[] opponentDeck = game.Player2.DeckZone.Select(p => p.Id).ToArray();
			FixtureGameBuilder.PlayMinion(game, "BE_090");
			CardPlayTestHelper.Pick(game, 0);   // Ritual of Famine
			int before = game.Player1.HandZone.Count(p => opponentDeck.Contains(p.Id));
			Assert.Equal(0, before);

			Rounds(game, 2);

			Assert.Equal(5, game.Player1.HandZone.Count(p => opponentDeck.Contains(p.Id)));
			Assert.All(game.Player1.HandZone.Where(p => opponentDeck.Contains(p.Id)),
				p => Assert.Equal(game.Player1, p.Controller));
		}

		[Fact]
		public void RitualOfSubjugation_SummonsThreeLegendariesAndGivesOneCostCopies()
		{
			Game game = New();
			CompleteARitual(game);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Wisp, 10).ToArray());
			FixtureGameBuilder.PlayMinion(game, "BE_090");
			CardPlayTestHelper.Pick(game, 1);   // Ritual of Subjugation
			int lastId = game.IdEntityDic.Values.OfType<IPlayable>().Max(p => p.Id);
			// Pin the effect's RNG so this legacy contract exercises a non-Colossal
			// branch of the full native Legendary-minion pool. The pool itself stays
			// unchanged; the Colossal-full-board case is covered by separately.
			// The roll must give three plain Legendaries (The Darkness turns into LOOT_526d on the board, so its
			// copy in hand has another id); the seed is the first one found after each pool change.
			game.SetRandomSeed(101);

			Rounds(game, 2);

			List<Minion> summoned = game.Player1.BoardZone.Where(m => m.Id > lastId && m.Card.Rarity == Rarity.LEGENDARY).ToList();
			Assert.Equal(3, summoned.Count);
			Assert.All(summoned, m => Assert.Equal(CardType.MINION, m.Card.Type));
			foreach (Minion m in summoned)
				Assert.Contains(game.Player1.HandZone, p => p.Card.Id == m.Card.Id && p.Cost == 1);
		}

		[Fact]
		public void RitualOfConquest_BegunByKithixCloneKeepsTheCount()
		{
			Game game = New();
			CompleteARitual(game);
			FixtureGameBuilder.PlayMinion(game, "BE_090");
			CardPlayTestHelper.Pick(game, 2);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Rounds(game, 1);
			Game clone = game.Clone(resetRandomSeed: false);

			Rounds(clone, 1);

			Minion cloned = clone.Player1.BoardZone.OfType<Minion>().Single(m => m.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Equal((8, 9), (cloned.AttackDamage, cloned.Health));
			Assert.Equal((2, 3), (croc.AttackDamage, croc.Health));
		}
	}
}
