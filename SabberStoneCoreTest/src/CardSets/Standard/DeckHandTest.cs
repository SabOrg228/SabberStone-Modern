// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// pick a concrete card of the deck or the hand and remember it. Public path: Options() -> Process;
	/// the pick of a hand card goes through a Choice (decided in , the server uses a play target).
	/// The deck is explicit (CardPlayTestHelper.Deck: the last id is on top).
	/// </summary>
	public class DeckHandTest
	{
		private const string Missiles = "EX1_277";      // Arcane, 3 random damage, immune to Spell Damage
		private const string Explosion = "CS2_025";     // Arcane, 2 mana
		private const string Wrath = "EX1_154";         // Nature
		private const string ShadowPain = "CS2_234";    // Shadow
		private const string Hoarder = "EX1_096";       // Loot Hoarder, Deathrattle: draw
		private const string Golem = "EX1_556";         // Harvest Golem, Deathrattle: summon a 2/1
		private const string Squire = "EX1_008";        // Divine Shield
		private const string Champion = "CS2_222";      // minion with an aura effect (tag AURA)
		private const string AuraSpell = "TTN_851";     // Resistance Aura, spell with tag 3429
		private const string Infernal = "CS2_064";      // Demon


		private static Game Game79(CardClass p1 = CardClass.WARLOCK) => BoardAndWeaponFixture.NewGame(p1);

		private static bool InHand(Controller c, string id) => c.HandZone.Any(p => p.Card.Id == id);

		private static int DeckCount(Controller c, string id) => c.DeckZone.Count(p => p.Card.Id == id);

		/// <summary>Plays a card already in hand (CardPlayTestHelper.PlayFromHand creates a new entity, without the mark).</summary>
		private static void PlayHeld(Game game, string id, ICharacter target = null) =>
			CardPlayTestHelper.Play(game, game.CurrentPlayer.HandZone.First(p => p.Card.Id == id), target);

		private static void PickCard(Game game, string id)
		{
			Controller c = game.CurrentPlayer;
			Assert.NotNull(c.Choice);
			int index = c.Choice.Choices.FindIndex(i => game.IdEntityDic[i].Card.Id == id);
			Assert.True(index >= 0, id + " is not offered");
			CardPlayTestHelper.Pick(game, index);
		}

		// ---------------- quarantine: RLK_534, CATA_493 ----------------

		[Fact]
		public void SoulBarrage_Played_DealsFiveToTheEnemyHero()
		{
			Game game = Game79();
			CardPlayTestHelper.PlayFromHand(game, "RLK_534");
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		[Fact]
		public void SoulBarrage_SpellDamageDoesNotApply()
		{
			Game game = Game79();
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			CardPlayTestHelper.PlayFromHand(game, "RLK_534");
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		[Fact]
		public void SoulBarrage_DiscardedByHoarder_DealsFive()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, "RLK_534");
			CardPlayTestHelper.PlayFromHand(game, "CATA_897");
			PickCard(game, "RLK_534");
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		private static Minion PrepareDuke(Game game, int count, string mode)
		{
			var c = game.Player1;
			if (mode == "held")
				CardPlayTestHelper.Hand(game, "CATA_493");
			for (int i = 0; i < count; i++)
			{
				if (i == 3)
					CardPlayTestHelper.PassRound(game);
				DiscardForDuke(game);
			}
			if (mode == "drawn")
			{
				CardPlayTestHelper.Deck(c, "CATA_493", "CS2_182");
				CardPlayTestHelper.PlayFromHand(game, "DMF_113");
			}
			if (mode == "added")
				CardPlayTestHelper.Hand(game, "CATA_493");
			Assert.Equal(count, c.NumDiscardedThisGame);
			return (Minion)c.HandZone.Single(p => p.Card.Id == "CATA_493");
		}

		private static void DiscardForDuke(Game game)
		{
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CATA_490");
			PickCard(game, "CS2_182");
		}

		private static void PlayDuke(Game game, Minion duke, int expected)
		{
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, duke);
			Assert.Equal(mana - 4, game.Player1.RemainingMana);
			Assert.Contains(duke, game.Player1.BoardZone);
			Assert.True(duke.IsRush);
			Assert.Equal((expected, expected), (duke.AttackDamage, duke.Health));
		}

		[Theory]
		[InlineData(0, "held", 2)]
		[InlineData(1, "held", 4)]
		[InlineData(1, "added", 4)]
		[InlineData(1, "drawn", 4)]
		[InlineData(4, "held", 10)]
		[InlineData(4, "added", 10)]
		[InlineData(4, "drawn", 10)]
		public void DukeOfBelow_HandAndPlay(int count, string mode, int expected)
		{
			Game game = Game79();
			Minion duke = PrepareDuke(game, count, mode);
			Assert.Equal((expected, expected), (duke.AttackDamage, duke.Health));
			PlayDuke(game, duke, expected);
		}

		[Theory]
		[InlineData(1, 4, 6)]
		[InlineData(4, 10, 13)]
		public void DukeOfBelow_OnBoard(int count, int before, int after)
		{
			Game game = Game79();
			Minion duke = PrepareDuke(game, count, "held");
			PlayDuke(game, duke, before);
			if (count == 1)
				DiscardForDuke(game);
			else
			{
				CardPlayTestHelper.Hand(game, "SCH_147");
				CardPlayTestHelper.PlayFromHand(game, "DMF_119");
			}
			Assert.Equal(count + 1, game.Player1.NumDiscardedThisGame);
			Assert.Equal((after, after), (duke.AttackDamage, duke.Health));
			Assert.Equal(Enumerable.Repeat("CATA_493e", count + 1)
				.Concat(count == 4 ? new[] { "DMF_119e" } : new string[0]),
				duke.AppliedEnchantments.Select(e => e.Card.Id));
		}


		[Fact]
		public void DukeOfBelow_FifthDiscardInClone_OnlyBuffsClone()
		{
			Game game = Game79();
			Minion duke = PrepareDuke(game, 4, "held");
			PlayDuke(game, duke, 10);
			Game clone = game.Clone(resetRandomSeed: false);
			DiscardForDuke(clone);
			var copy = (Minion)clone.IdEntityDic[duke.Id];
			Assert.Equal((12, 12), (copy.AttackDamage, copy.Health));
			Assert.Equal((10, 10), (duke.AttackDamage, duke.Health));
			Assert.Equal(4, game.Player1.NumDiscardedThisGame);
		}

		[Fact]
		public void DukeOfBelow_SummonAndReturn_RestoresBonusOnce()
		{
			Game game = Game79();
			PrepareDuke(game, 1, "held");
			CardPlayTestHelper.PlayFromHand(game, "GVG_029");
			var duke = game.Player1.BoardZone.Single(m => m.Card.Id == "CATA_493");
			Assert.Equal((4, 4), (duke.AttackDamage, duke.Health));
			CardPlayTestHelper.PlayFromHand(game, "EX1_049", duke);
			var returned = (Minion)game.Player1.HandZone.Single(m => m.Card.Id == "CATA_493");
			Assert.Equal((4, 4), (returned.AttackDamage, returned.Health));
			CardPlayTestHelper.PassRound(game);
			PlayDuke(game, returned, 4);
		}

		[Fact]
		public void DukeOfBelow_CopyGrowsWhileSilencedOriginalDoesNot()
		{
			Game game = Game79();
			Minion duke = PrepareDuke(game, 1, "held");
			PlayDuke(game, duke, 4);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_564", duke);
			var copy = game.Player1.BoardZone.Single(m => m.Card.Id == "CATA_493" && m != duke);
			Assert.Equal((4, 4), (copy.AttackDamage, copy.Health));
			Assert.Single(copy.AppliedEnchantments, e => e.Card.Id == "CATA_493e");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", duke);
			DiscardForDuke(game);
			Assert.Equal((2, 2), (duke.AttackDamage, duke.Health));
			Assert.Equal((6, 6), (copy.AttackDamage, copy.Health));
		}

		[Fact]
		public void DukeOfBelow_DiscardedSelf_OnlyBuffsRemainingDuke()
		{
			Game game = Game79();
			var first = (Minion)CardPlayTestHelper.Hand(game, "CATA_493");
			var second = (Minion)CardPlayTestHelper.Hand(game, "CATA_493");
			CardPlayTestHelper.PlayFromHand(game, "CATA_490");
			CardPlayTestHelper.Pick(game, game.Player1.Choice.Choices.IndexOf(first.Id));
			Assert.Contains(first, game.Player1.GraveyardZone);
			Assert.Equal((2, 2), (first.AttackDamage, first.Health));
			Assert.Equal((4, 4), (second.AttackDamage, second.Health));
		}

		[Fact]
		public void DukeOfBelow_CountsCardsDiscardedThisGame()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_490");   // Ocular Occultist: choose a card to discard
			PickCard(game, BoardAndWeaponFixture.Yeti);
			Minion duke = FixtureGameBuilder.PlayMinion(game, "CATA_493");
			Assert.Equal(4, duke.AttackDamage);
			Assert.Equal(4, duke.Health);
			Assert.True(duke.IsRush);
		}

		[Fact]
		public void DukeOfBelow_NoDiscards_IsTwoTwo()
		{
			Game game = Game79();
			Minion duke = FixtureGameBuilder.PlayMinion(game, "CATA_493");
			Assert.Equal(2, duke.AttackDamage);
			Assert.Equal(2, duke.Health);
		}

		// ---------------- choose a card in hand ----------------

		[Fact]
		public void GraveDefiler_OffersOnlyFelSpells_CopiesThePick()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.FelSpell);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "AV_308");
			Assert.Equal(new[] { BoardAndWeaponFixture.FelSpell }, CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id).ToArray());
			PickCard(game, BoardAndWeaponFixture.FelSpell);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.FelSpell));
		}

		[Fact]
		public void GraveDefiler_NoFelSpell_PlayableWithoutAChoice()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion m = FixtureGameBuilder.PlayMinion(game, "AV_308");
			Assert.Null(game.Player1.Choice);
			Assert.Equal(Zone.PLAY, m.Zone.Type);
		}

		[Fact]
		public void MalevolentMutant_CopiesAFelSpell()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.FelSpell);
			CardPlayTestHelper.PlayFromHand(game, "CATA_697");
			PickCard(game, BoardAndWeaponFixture.FelSpell);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.FelSpell));
		}

		[Fact]
		public void Wriggler_ShufflesThePickWithReducedCost()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_566");
			PickCard(game, BoardAndWeaponFixture.Yeti);
			Assert.False(InHand(game.Player1, BoardAndWeaponFixture.Yeti));
			IPlayable shuffled = Assert.Single(game.Player1.DeckZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, shuffled.Card.Id);
			Assert.Equal(3, shuffled.Cost);
		}

		[Fact]
		public void AgentOfTheOldOnes_TransformsThePickIntoACoin()
		{
			Game game = Game79(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_200");
			PickCard(game, BoardAndWeaponFixture.Yeti);
			IPlayable coin = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Coin, coin.Card.Id);
		}

		[Fact]
		public void BattlefieldBlaster_GivesThePickedSpellSpellDamage()
		{
			Game game = Game79();
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_209");
			Assert.Equal(new[] { BoardAndWeaponFixture.Frostbolt }, CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id).ToArray());
			PickCard(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Play(game, bolt, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void ShelteredSurvivor_ShufflesThePickThenDraws()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_721");
			PickCard(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void GemstoneHoarder_DiscardsThePick_DeathrattleReturnsItCheaper()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion m = (Minion)CardPlayTestHelper.Hand(game, "CATA_897");
			CardPlayTestHelper.Play(game, m);
			PickCard(game, BoardAndWeaponFixture.Yeti);
			Assert.False(InHand(game.Player1, BoardAndWeaponFixture.Yeti));
			FixtureGameBuilder.Kill(game, m);
			IPlayable back = game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Yeti);
			Assert.Equal(3, back.Cost);
		}

		[Fact]
		public void DarkBribe_DrawsThree_GivesThePickToTheOpponent()
		{
			Game game = Game79();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_206");
			PickCard(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(2, game.Player1.HandZone.Count);
			IPlayable given = Assert.Single(game.Player2.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Croc, given.Card.Id);
			Assert.Same(game.Player2, given.Controller);
		}

		[Fact]
		public void ScourgeSupplies_DrawsThree_DiscardsThePick()
		{
			Game game = Game79();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_533");
			Assert.DoesNotContain(BoardAndWeaponFixture.Senjin, CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id));
			PickCard(game, BoardAndWeaponFixture.Croc);
			Assert.False(InHand(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.GraveyardZone, p => p.Card.Id == BoardAndWeaponFixture.Croc);
		}

		[Fact]
		public void DisposeOfEvidence_HeroAttack_AndShufflesThePick()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "REV_507");
			Assert.Equal(3, game.Player1.Hero.AttackDamage);
			PickCard(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(1, DeckCount(game.Player1, BoardAndWeaponFixture.Yeti));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- Discover and effects from the deck ----------------

		[Fact]
		public void Quasar_ShufflesHand_ReducesDeckByThree()
		{
			Game game = Game79(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "GDB_467");
			Assert.Equal(0, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(1, game.Player1.DeckZone.First(p => p.Card.Id == BoardAndWeaponFixture.Yeti).Cost);
			Assert.Equal(2, game.Player1.DeckZone.First(p => p.Card.Id == BoardAndWeaponFixture.Dragon).Cost);
		}

		[Fact]
		public void SwordOfTheFallen_AfterHeroAttack_CastsASecretFromDeck()
		{
			Game game = Game79(CardClass.PALADIN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.IceBarrier);
			CardPlayTestHelper.PlayFromHand(game, "BAR_875");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, game.Player1.SecretZone.Count);
			Assert.Equal(0, DeckCount(game.Player1, BoardAndWeaponFixture.IceBarrier));
			Assert.Equal(1, DeckCount(game.Player1, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void ThriveInTheShadows_DiscoversASpellFromDeck()
		{
			Game game = Game79(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_028");
			PickCard(game, BoardAndWeaponFixture.Frostbolt);
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Frostbolt));
			Assert.Equal(0, DeckCount(game.Player1, BoardAndWeaponFixture.Frostbolt));
		}

		[Fact]
		public void PendantOfEarth_HealsByTheCostOfThePick()
		{
			Game game = Game79(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "DEEP_026");
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti }, CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id).ToArray());
			PickCard(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(24, game.Player1.Hero.Health);
		}

		[Fact]
		public void Triangulate_DifferentSpell_ShufflesThreeCopies()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "GDB_451", BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "GDB_451");
			Assert.Equal(new[] { BoardAndWeaponFixture.Frostbolt }, CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id).ToArray());
			PickCard(game, BoardAndWeaponFixture.Frostbolt);
			Assert.Equal(3, DeckCount(game.Player1, BoardAndWeaponFixture.Frostbolt));
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Frostbolt));
		}

		[Fact]
		public void Birdwatching_BuffsAllCopiesWhereverTheyAre()
		{
			Game game = Game79(CardClass.HUNTER);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc);
			IPlayable inHand = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			Minion onBoard = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "VAC_408");
			PickCard(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(4, onBoard.AttackDamage);
			Assert.Equal(4, onBoard.Health);
			Assert.Equal(4, ((Minion)inHand).AttackDamage);
			Assert.All(game.Player1.DeckZone, p => Assert.Equal(4, ((Minion)p).AttackDamage));
		}

		[Fact]
		public void VioletTreasuregill_CastsACheapSpell_TargetingItself()
		{
			Game game = Game79(CardClass.PALADIN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, "CS2_087");   // Blessing of Might: 1 mana, +3 Attack
			Minion m = FixtureGameBuilder.PlayMinion(game, "TLC_438");
			Assert.Equal(4, m.AttackDamage);
			Assert.Equal(1, DeckCount(game.Player1, BoardAndWeaponFixture.Fireball));
			Assert.Equal(0, DeckCount(game.Player1, "CS2_087"));
		}

		[Fact]
		public void CraneGame_SummonsCopiesOfTwoDemons_DeckKeepsThem()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, Infernal, "CS2_065", BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_884");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Ohnahra_AtTurnEnd_PlaysTheTopThreeCards()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "EDR_031");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.DeckZone);
			Assert.Equal(BoardAndWeaponFixture.Dragon, game.Player1.DeckZone.First().Card.Id);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void Ohnahra_SummonsWithoutOpeningDiscover()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.Yeti, "TRL_096");
			FixtureGameBuilder.PlayMinion(game, "EDR_031");
			int hand1 = game.Player1.HandZone.Count, hand2 = game.Player2.HandZone.Count;
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(game.Player2, game.CurrentPlayer);
			Assert.Null(game.Player1.Choice);
			Assert.Null(game.Player2.Choice);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "TRL_096");
			Assert.Equal(hand1, game.Player1.HandZone.Count);
			Assert.Equal(hand2 + 1, game.Player2.HandZone.Count);
		}

		// ---------------- draw with a filter ----------------

		[Fact]
		public void Ohnahra_LeavesTheOnlySwapTargetInTheDeck()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "WW_382", "DAL_052", "CS2_182", "TOY_507");
			CardPlayTestHelper.PlayFromHand(game, "EDR_031");
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player1.BoardZone, p => p.Card.Id == "DAL_052");
			Assert.Equal("WW_382", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Theory]
		[InlineData("VAC_933t")]
		[InlineData("TIME_025t")]
		[InlineData("MAW_005t")]
		[InlineData("TTN_450t")]
		[InlineData("TTN_450t2")]
		[InlineData("TTN_450t3")]
		public void ReplacementDraw_ContinuesOnceOnTurnAndFromEffect(string token)
		{
			foreach (bool turn in new[] { true, false })
			{
				Game game = Game79();
				CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", token);
				if (turn)
					CardPlayTestHelper.PassRound(game);
				else
					CardPlayTestHelper.PlayFromHand(game, "EX1_284");
				Assert.Equal("CS2_120", Assert.Single(game.Player1.HandZone).Card.Id);
				Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
			}
		}

		[Fact]
		public void DarkBribe_SkipsReplacementInOffersButKeepsItInHand()
		{
			Game game = Game79();
			CardPlayTestHelper.Deck(game.Player1, "BT_427", "VAC_928", "VAC_933t", "BT_427");
			CardPlayTestHelper.PlayFromHand(game, "JAIL_206");
			Assert.Equal(new[] { "BT_427", "BT_427" }, CardPlayTestHelper.ChoiceCards(game).Select(p => p.Id));
			CardPlayTestHelper.Pick(game, 0);
			Assert.Equal("BT_427", Assert.Single(game.Player2.HandZone).Card.Id);
			Assert.Equal(new[] { "VAC_928", "BT_427" }, game.Player1.HandZone.Select(p => p.Card.Id));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void MountainMap_AllDoesNotExhaustThePool(bool previousTurn)
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_506");
			CardPlayTestHelper.PlayFromHand(game, "DINO_435");
			if (previousTurn)
				CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "TLC_464");
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
		}

		[Fact]
		public void AllYouCanEat_DrawsThreeDifferentMinionTypes()
		{
			Game game = Game79(CardClass.WARRIOR);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Deckhand, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "VAC_528");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.HandZone.Count(p => p.Card.IsRace(Race.BEAST)));
			Assert.False(InHand(game.Player1, BoardAndWeaponFixture.Yeti));   // no minion type
		}

		[Fact]
		// "Aura" is a spell with the Aura marker (tag 3429, here Resistance Aura), a minion with an aura
		// effect (tag AURA, here Stormwind Champion) does not count. The old test drew the Champion.
		public void TrinketArtist_DrawsADivineShieldMinionAndAnAuraSpell()
		{
			Game game = Game79(CardClass.PALADIN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Champion, AuraSpell, Squire);
			CardPlayTestHelper.PlayFromHand(game, "TOY_882");
			Assert.True(InHand(game.Player1, Squire));
			Assert.True(InHand(game.Player1, AuraSpell));
			Assert.False(InHand(game.Player1, Champion));
			Assert.False(InHand(game.Player1, BoardAndWeaponFixture.Yeti));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void TwilightDeceptor_NoHeroDamaged_DrawsNothing()
		{
			Game game = Game79(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, ShadowPain);
			CardPlayTestHelper.PlayFromHand(game, "SW_444");
			Assert.False(InHand(game.Player1, ShadowPain));
		}

		[Fact]
		public void TwilightDeceptor_EnemyHeroDamaged_DrawsAShadowSpell()
		{
			Game game = Game79(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, ShadowPain);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "SW_444");
			Assert.True(InHand(game.Player1, ShadowPain));
		}

		[Fact]
		public void HeroDamagedOnTheOpponentsTurn_IsNotThisTurn()
		{
			Game game = Game79(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, ShadowPain, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player1.Hero);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "SW_444");
			Assert.False(InHand(game.Player1, ShadowPain));
		}

		[Fact]
		public void WatercolorArtist_DrawnFrostSpellGetsCheaperEachTurn()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "TOY_376");
			IPlayable bolt = game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Frostbolt);
			Assert.Equal(2, bolt.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, bolt.Cost);
		}

		[Fact]
		public void DeathBlossomWhomper_DrawsADeathrattleMinion_GainsItsDeathrattle()
		{
			Game game = Game79(CardClass.DRUID);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Golem);
			Minion m = FixtureGameBuilder.PlayMinion(game, "REV_310");
			Assert.True(InHand(game.Player1, Golem));
			FixtureGameBuilder.Kill(game, m);
			Assert.Contains(game.Player1.BoardZone, x => x.Card.Id == "skele21");
		}

		// ---------------- "if you play it this turn" ----------------

		[Fact]
		public void CultistMap_PlayedThisTurn_OffersTheOthers()
		{
			Game game = Game79(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_515");
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			PickCard(game, BoardAndWeaponFixture.Raider);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			PlayHeld(game, BoardAndWeaponFixture.Raider);
			Assert.Equal(2, CardPlayTestHelper.ChoiceCards(game).Length);
			Assert.DoesNotContain(BoardAndWeaponFixture.Raider, CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id));
			PickCard(game, BoardAndWeaponFixture.Croc);
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(1, game.Player1.DeckZone.Count);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void CultistMap_NotPlayedThisTurn_NoSecondPick()
		{
			Game game = Game79(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_515");
			PickCard(game, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PassRound(game);
			PlayHeld(game, BoardAndWeaponFixture.Raider);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void HiveMap_FelPool_PlayedPick_OffersTheOtherTwo()
		{
			Game game = Game79(CardClass.DEMONHUNTER);
			// The full native pool can offer targeted Eye Beam; provide a legal enemy target.
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_900");
			Card[] offered = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, x => Assert.Equal(BoardAndWeaponFixture.Fel, x[GameTag.SPELL_SCHOOL]));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			IPlayable inHand = game.Player1.HandZone.Single(p => p.Card == picked.Card);
			Assert.True(game.Player1.Options().Any(o => o.Source == inHand), $"No legal action for discovered {inHand.Card.Id}");
			Assert.True(game.Process(game.Player1.Options().First(o => o.Source == inHand)));
			Assert.Equal(2, CardPlayTestHelper.ChoiceCards(game).Length);
		}

		[Fact]
		public void CryptMap_OffersFrostRuneCards()
		{
			Game game = Game79(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "TLC_435");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), x => Assert.True(x[GameTag.COST_FROST] > 0));
		}

		[Theory]
		[InlineData(false, 763, "BE_734")]
		[InlineData(true, 247, "CORE_ULD_723")]
		public void MountainMap_OffersANewTypeAfterMurloc(bool playAll, int seed, string expected)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, format: FormatType.FT_WILD);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_506");
			if (playAll)
				CardPlayTestHelper.PlayFromHand(game, "DINO_435");
			CardPlayTestHelper.PassRound(game);
			game.SetRandomSeed(seed);
			CardPlayTestHelper.PlayFromHand(game, "TLC_464");
			PickCard(game, expected);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == expected);
		}

		[Fact]
		public void MountainMap_ExcludesPlayedTypes()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "TLC_464");
			Card[] offered = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(offered);
			Assert.All(offered, x =>
			{
				Assert.Equal(CardType.MINION, x.Type);
				Assert.False(x.IsRace(Race.BEAST) && !x.HasMultipleRaces);
				Assert.True(x[GameTag.CARDRACE] != 0);
			});
		}

		[Fact]
		public void LightningReflexes_PlayedPick_DiscoversAnotherOnce()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);   // a target for a targeted Nature spell such as Mutate
			CardPlayTestHelper.PlayFromHand(game, "TTN_317");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), x => Assert.Equal(4, x[GameTag.SPELL_SCHOOL]));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			IPlayable inHand = game.Player1.HandZone.Single(p => p.Card == picked.Card);
			inHand.Cost = 0;
			Assert.True(game.Process(game.Player1.Options().First(o => o.Source == inHand)));
			if (game.Player1.Choice != null && game.Player1.Choice.SourceId != inHand.Id)
				CardPlayTestHelper.Pick(game);
		}

		[Fact]
		public void MoonlitGuidance_CopyPlayedThisTurn_DrawsTheOriginal()
		{
			Game game = Game79(CardClass.DRUID);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "DED_002");
			PickCard(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(1, DeckCount(game.Player1, BoardAndWeaponFixture.Croc));   // a copy: the original stays
			PlayHeld(game, BoardAndWeaponFixture.Croc);
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(0, DeckCount(game.Player1, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void MoonlitGuidance_CopyNotPlayed_OriginalStays()
		{
			Game game = Game79(CardClass.DRUID);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "DED_002");
			PickCard(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PassRound(game);
			Minion copy = (Minion)game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Play(game, copy);
			Assert.Equal(1, DeckCount(game.Player1, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void Edwin_PlayingTheDrawnCard_BuffsAndRepeats()
		{
			Game game = Game79(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raider);
			Minion edwin = FixtureGameBuilder.PlayMinion(game, "DED_510");
			PlayHeld(game, BoardAndWeaponFixture.Raider);
			Assert.Equal(6, edwin.AttackDamage);
			Assert.Equal(6, edwin.Health);
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Croc));
			PlayHeld(game, BoardAndWeaponFixture.Croc);
			Assert.Equal(8, edwin.AttackDamage);
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Dragon));
		}

		[Fact]
		public void CactusCutter_CastingTheDrawnSpell_GainsStatsAndTaunt()
		{
			Game game = Game79(CardClass.SHAMAN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Moonfire);
			Minion m = FixtureGameBuilder.PlayMinion(game, "WW_327");
			PlayHeld(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(3, m.AttackDamage);
			Assert.Equal(4, m.Health);
			Assert.True(m.HasTaunt);
		}

		[Fact]
		public void Stargazing_SpellPlayedThisTurn_CastsTwice_LaterOnce()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, Explosion, Missiles);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.PlayFromHand(game, "WW_425");
			Assert.True(InHand(game.Player1, Missiles) || InHand(game.Player1, Explosion));
			IPlayable drawn = game.Player1.HandZone.Single();
			CardPlayTestHelper.Play(game, drawn);
			if (drawn.Card.Id == Explosion)
				Assert.Equal(1, game.Player2.BoardZone[0].Health);
			else
				Assert.Equal(6, game.Player2.Hero.Damage + game.Player2.BoardZone.Sum(x => x.Damage));
		}

		[Fact]
		public void ShroudOfConcealment_MinionPlayedThisTurn_GainsStealthForOneTurn()
		{
			Game game = Game79(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "WC_016");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Minion m = (Minion)game.Player1.HandZone[0];
			CardPlayTestHelper.Play(game, m);
			Assert.True(m.HasStealth);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(m.HasStealth);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(m.HasStealth);
		}

		[Fact]
		public void Doommaiden_NotPlayed_ReturnsToTheOpponentsDeck()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "GDB_129");
			IPlayable stolen = game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Same(game.Player1, stolen.Controller);
			Assert.Equal(0, game.Player2.DeckZone.Count);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(InHand(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.True(game.Player2.HandZone.Any(p => p.Card.Id == BoardAndWeaponFixture.Croc) || DeckCount(game.Player2, BoardAndWeaponFixture.Croc) == 1);
			Assert.Same(game.Player2, stolen.Controller);
		}

		[Fact]
		public void Doommaiden_EmptyEnemyDeck_DrawsNothing()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "GDB_129");
			Assert.Equal(0, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Doommaiden_Played_StaysOnMyBoard()
		{
			Game game = Game79();
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "GDB_129");
			Minion m = (Minion)CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(Zone.PLAY, m.Zone.Type);
			Assert.Same(game.Player1, m.Controller);
		}

		// ---------------- the marks survive a clone ----------------

		[Fact]
		public void Clone_KeepsThePlayedThisTurnMark()
		{
			Game game = Game79(CardClass.DRUID);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "DED_002");
			PickCard(game, BoardAndWeaponFixture.Croc);
			Game clone = game.Clone(resetRandomSeed: false);
			PlayHeld(clone, BoardAndWeaponFixture.Croc);
			Assert.Equal(0, DeckCount(clone.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(1, DeckCount(game.Player1, BoardAndWeaponFixture.Croc));
		}
	}
}
