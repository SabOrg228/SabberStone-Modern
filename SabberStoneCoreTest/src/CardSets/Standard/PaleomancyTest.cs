// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Every check goes through Options() -> Game.Process().</summary>
	public class PaleomancyTest
	{
		private static void PlayedLastTurn(Game game, string id)
		{
			CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
		}

		// ---------------- TLC_434 Paleomancy ----------------

		[Fact]
		public void Paleomancy_WithoutCorpses_DiscoversOneUndead()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(4);
			CardPlayTestHelper.PlayFromHand(g, "TLC_434");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, o => Assert.True(o.Type == CardType.MINION && o.IsRace(Race.UNDEAD)));
			CardPlayTestHelper.Pick(g);
			Assert.Single(g.Player1.HandZone);
			Assert.Equal(4, g.Player1.Corpses);
		}

		[Fact]
		public void Paleomancy_FiveCorpses_KeepsAllThree()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(7);
			CardPlayTestHelper.PlayFromHand(g, "TLC_434");
			Assert.Null(g.Player1.Choice);
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.True(p.Card.IsRace(Race.UNDEAD)));
			Assert.Equal(2, g.Player1.Corpses);
		}

		// ---------------- DINO_416 Hollow Direhorn ----------------

		[Theory]
		[InlineData(4, 1, 2)]   // the dying ally adds a Corpse first: 5 - 3
		[InlineData(0, 0, 1)]
		public void HollowDirehorn_SpendsThreeCorpsesWhenAFriendlyMinionDies(int corpses, int reborn, int left)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion ally = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion horn = FixtureGameBuilder.PlayMinion(g, "DINO_416");
			g.Player1.GainCorpses(corpses);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, ally);
			Assert.Equal(reborn, horn[GameTag.REBORN]);
			Assert.Equal(left, g.Player1.Corpses);
		}

		// ---------------- FIR_961 Ashleaf Pixie ----------------

		[Theory]
		[InlineData("CS2_032", true)]   // Flamestrike, 7 mana
		[InlineData(BoardAndWeaponFixture.Fireball, false)]
		public void AshleafPixie_NeedsASpellCostingFiveOrMoreInHand(string held, bool bonus)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(g, held);
			Minion pixie = FixtureGameBuilder.PlayMinion(g, "FIR_961");
			Assert.Equal(bonus, pixie.HasDivineShield);
			Assert.Equal(bonus, pixie.HasLifeSteal);
		}

		// ---------------- TLC_230 TREEEES!!! ----------------

		[Fact]
		public void Treees_SummonsFourTreantsAttackingUntilTheTargetDies()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Senjin);   // 3/5
			CardPlayTestHelper.PlayFromHand(g, "TLC_230", target);
			Assert.DoesNotContain(target, g.Player2.BoardZone);
			Minion left = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("TLC_230t", left.Card.Id);
			Assert.Equal(2, left.AttackDamage);
			Assert.Equal(2, left.Health);
		}

		// ---------------- TLC_366 Pterrorwing Ravager ----------------

		[Theory]
		[InlineData(true, 4)]
		[InlineData(false, 6)]
		public void PterrorwingRavager_KindredCostsTwoLess(bool beastLastTurn, int cost)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			if (beastLastTurn) PlayedLastTurn(g, BoardAndWeaponFixture.Croc);
			Assert.Equal(cost, CardPlayTestHelper.Hand(g, "TLC_366").Cost);
		}

		// ---------------- TLC_429 Steamfin Thief ----------------

		[Theory]
		[InlineData(true, 3)]
		[InlineData(false, 1)]
		public void SteamfinThief_KindredSummonsTwoRushMurlocs(bool murlocLastTurn, int boardCount)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			if (murlocLastTurn) PlayedLastTurn(g, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Clear(g.Player1.BoardZone);
			FixtureGameBuilder.PlayMinion(g, "TLC_429");
			Assert.Equal(boardCount, g.Player1.BoardZone.Count);
			Minion[] tokens = g.Player1.BoardZone.Where(m => m.Card.Id == "TLC_429t").ToArray();
			Assert.Equal(boardCount - 1, tokens.Length);
			Assert.All(tokens, m => { Assert.Equal(1, m.AttackDamage); Assert.Equal(1, m.Health); Assert.Equal(1, m[GameTag.RUSH]); });
		}

		// ---------------- TLC_822 Dinositter ----------------

		[Fact]
		public void Dinositter_EndOfTurnReducesARandomBeastInHand()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			IPlayable beast = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			IPlayable other = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "TLC_822");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, beast.Cost);
			Assert.Equal(4, other.Cost);
		}

		// ---------------- TLC_828 Supreme Dinomancy ----------------

		[Fact]
		public void SupremeDinomancy_BuffsOwnBeastsEverywhere()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion board = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			IPlayable hand = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Raptor);
			IPlayable nonBeast = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			IPlayable deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Croc).Single();
			CardPlayTestHelper.PlayFromHand(g, "TLC_828");
			Assert.Equal(4, board.AttackDamage);
			Assert.Equal(5, board.Health);
			Assert.Equal(2, enemy.AttackDamage);
			Assert.Equal(5, hand[GameTag.ATK]);
			Assert.Equal(4, hand[GameTag.HEALTH]);
			Assert.Equal(4, nonBeast[GameTag.ATK]);
			Assert.Equal(4, deck[GameTag.ATK]);
			Assert.Equal(5, deck[GameTag.HEALTH]);
		}

		// ---------------- CATA_208 Selfless Protector ----------------

		[Fact]
		public void SelflessProtector_TakesOneExtraDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion protector = CardPlayTestHelper.Board(g.Player1, "CATA_208");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, protector);
			Assert.Equal(2, protector.Damage);
			Assert.True(protector.HasTaunt);
		}

		// ---------------- CATA_215 Daze ----------------

		[Fact]
		public void Daze_ReturnsEnemyMinionAndItCannotBePlayedNextTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "CATA_215", enemy);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(g.Player2.HandZone).Card.Id);
			CardPlayTestHelper.EndTurn(g);
			Assert.DoesNotContain(g.Player2.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source.Card.Id == BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Contains(g.Player2.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		// ---------------- CATA_483 Unstable Spellcaster ----------------

		[Theory]
		[InlineData(true, 2)]
		[InlineData(false, 1)]
		public void UnstableSpellcaster_CopiesAfterASpellDealtDamage(bool spellFirst, int count)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			if (spellFirst) CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
			FixtureGameBuilder.PlayMinion(g, "CATA_483");
			Assert.Equal(count, CardPlayTestHelper.Count(g.Player1.BoardZone, "CATA_483"));
		}

		// ---------------- CATA_494 Maloriak ----------------

		[Theory]
		[InlineData(BoardAndWeaponFixture.Yeti, 1)]
		[InlineData(BoardAndWeaponFixture.Frostbolt, 0)]
		public void Maloriak_SummonsACopyOfADiscardedMinion(string discarded, int copies)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(g, "CATA_494");
			CardPlayTestHelper.Hand(g, discarded);
			CardPlayTestHelper.PlayFromHand(g, "EX1_308", g.Player2.Hero);   // Soulfire: discard a random card
			Assert.Equal(copies, CardPlayTestHelper.Count(g.Player1.BoardZone, BoardAndWeaponFixture.Yeti));
			Assert.Empty(g.Player1.HandZone);
		}

		// ---------------- CORE_WW_329 Detonation Juggernaut ----------------

		[Fact]
		public void DetonationJuggernaut_BuffsTauntMinionsInHand()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable taunt = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Senjin);
			IPlayable plain = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "CORE_WW_329");
			Assert.Equal(5, taunt[GameTag.ATK]);
			Assert.Equal(7, taunt[GameTag.HEALTH]);
			Assert.Equal(4, plain[GameTag.ATK]);
			Assert.Equal(5, plain[GameTag.HEALTH]);
		}
	}
}
