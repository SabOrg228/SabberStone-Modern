// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class SunkenMiddleTest
	{
		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 4)]
		public void SeaweedStrike_BuffsHeroOnlyAfterPlayingANagaWhileHeld(bool playedNaga, int expectedHeroAttack)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable strike = CardPlayTestHelper.Hand(game, "TSC_651");
			if (playedNaga)
				CardPlayTestHelper.PlayFromHand(game, "TSC_213");

			CardPlayTestHelper.Play(game, strike, target);

			Assert.Equal(4, target.Damage);
			Assert.Equal(expectedHeroAttack, game.Player1.Hero.AttackDamage);
		}

		[Theory]
		[InlineData(false, 2)]
		[InlineData(true, 6)]
		public void GreenThumbGardener_RefreshesUpToTheHighestSpellCostInHand(bool hasSpell, int expectedMana)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			if (hasSpell)
				CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "TSC_213");

			FixtureGameBuilder.PlayMinion(game, "TSC_652");

			Assert.Equal(expectedMana, game.Player1.RemainingMana);
		}

		[Fact]
		public void MiracleGrowth_DrawsThreeThenSummonsATauntPlantMatchingHandSize()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			IPlayable growth = CardPlayTestHelper.Hand(game, "TSC_656");

			CardPlayTestHelper.Play(game, growth);

			Minion plant = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TSC_656t");
			Assert.Equal((3, 3), (plant.AttackDamage, plant.Health));
			Assert.True(plant.HasTaunt);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 1)]
		public void HedraSummonsOneRandomMinionForEachSpellCastWhileHeld(bool castSpell, int expectedSummons)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable hedraCard = CardPlayTestHelper.Hand(game, "TSC_658");
			if (castSpell)
				CardPlayTestHelper.PlayFromHand(game, "EX1_277");

			CardPlayTestHelper.Play(game, hedraCard);

			Minion hedra = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TSC_658");
			Minion[] summoned = game.Player1.BoardZone.Where(minion => minion != hedra).ToArray();
			Assert.Equal(expectedSummons, summoned.Length);
			if (castSpell)
				Assert.Equal(1, summoned[0].Card.Cost);
		}

		[Fact]
		public void Hedra_UsesTheDiscountedCostOfASpellCastWhileHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable hedraCard = CardPlayTestHelper.Hand(game, "TSC_658");
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			FixtureGameBuilder.PlayMinion(game, "TSC_823");

			Assert.Equal(1, frostbolt.Cost);
			CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);
			int boardCount = game.Player1.BoardZone.Count;
			CardPlayTestHelper.Play(game, hedraCard);

			Assert.Equal(boardCount + 2, game.Player1.BoardZone.Count);
			Minion summoned = Assert.Single(game.Player1.BoardZone,
				minion => !ReferenceEquals(minion, hedraCard) && minion.Card.Id != "TSC_823");
			Assert.Equal(1, summoned.Card.Cost);
		}

		[Fact]
		public void Hedra_RecordsAutomaticCastsWhileHeldAndClonesThatHistory()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable hedra = CardPlayTestHelper.Hand(game, "TSC_658");
			FixtureGameBuilder.PlayMinion(game, "TTN_842");
			CardPlayTestHelper.Deck(game.Player1, "CS2_024");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, game.Player2.Hero.Damage);

			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Play(game, hedra);
			CardPlayTestHelper.Play(clone, clone.IdEntityDic[hedra.Id]);

			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Cost == 2);
			Assert.Equal(summoned.Card.Id,
				Assert.Single(clone.Player1.BoardZone, minion => minion.Card.Cost == 2).Card.Id);
			Assert.Equal(3, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void Switcheroo_DrawsTwoMinionsAndSwapsTheirHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182", "EX1_563");
			IPlayable switcheroo = CardPlayTestHelper.Hand(game, "TSC_702");

			CardPlayTestHelper.Play(game, switcheroo);

			Minion yeti = Assert.Single(game.Player1.HandZone.OfType<Minion>(), minion => minion.Card.Id == "CS2_182");
			Minion malygos = Assert.Single(game.Player1.HandZone.OfType<Minion>(), minion => minion.Card.Id == "EX1_563");
			Assert.Equal(12, yeti.Health);
			Assert.Equal(5, malygos.Health);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_029"));
		}

		[Fact]
		public void AzsharanScroll_DiscoversOnlyFireFrostOrNatureAndAddsItsTokenToDeckBottom()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
			IPlayable scroll = CardPlayTestHelper.Hand(game, "TSC_772");

			CardPlayTestHelper.Play(game, scroll);

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card =>
			{
				Assert.Equal(CardType.SPELL, card.Type);
				Assert.Contains(card[GameTag.SPELL_SCHOOL], new[] { 2, 3, 4 });
			});
			CardPlayTestHelper.Pick(game, 0);

			Assert.Equal("TSC_772t", game.Player1.DeckZone[0].Card.Id);
		}

		[Fact]
		public void AzsharanRitual_SilencesTargetCopiesItsSilencedStateAndAddsItsTokenToDeckBottom()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_563");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TSC_775", target);

			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.True(target.IsSilenced);
			Assert.Equal(0, target[GameTag.SPELLPOWER]);
			Assert.Equal("EX1_563", copy.Card.Id);
			Assert.Equal(0, copy[GameTag.SPELLPOWER]);
			Assert.Equal(12, copy.Health);
			Assert.Equal("TSC_775t", game.Player1.DeckZone[0].Card.Id);
		}

		[Fact]
		public void SunkenSweeper_AddsThreeDiscountedMechsAndItsTokenToDeckBottom()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);

			FixtureGameBuilder.PlayMinion(game, "TSC_776");
			Assert.Equal("TSC_776t", game.Player1.DeckZone[0].Card.Id);
			IPlayable token = game.Player1.DeckZone.Single(card => card.Card.Id == "TSC_776t");
			IPlayable drawnToken = Generic.Draw(game.Player1, token);
			CardPlayTestHelper.Play(game, drawnToken);

			IPlayable[] mechs = game.Player1.HandZone.ToArray();
			Assert.Equal(3, mechs.Length);
			Assert.All(mechs, mech =>
			{
				Assert.True(mech.Card.IsRace(Race.MECHANICAL));
				Assert.Equal(mech.Card.Cost - 1, mech.Cost);
			});
		}

		[Fact]
		public void MurkwaterScribe_DiscountsOnlyTheNextSpellPlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "TSC_823");

			Assert.Equal(3, first.Cost);
			Assert.Equal(3, second.Cost);
			CardPlayTestHelper.Play(game, first, game.Player2.Hero);

			Assert.Equal(4, second.Cost);
			CardPlayTestHelper.Play(game, second, game.Player2.Hero);
			Assert.Equal(12, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 1)]
		public void CrushclawEnforcer_DrawsANagaOnlyAfterACastSpellWhileHeld(bool castSpell, int expectedNagas)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "TSC_213");
			IPlayable crushclaw = CardPlayTestHelper.Hand(game, "TSC_826");
			if (castSpell)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");

			CardPlayTestHelper.Play(game, crushclaw);

			Assert.Equal(expectedNagas, CardPlayTestHelper.Count(game.Player1.HandZone, "TSC_213"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "TSC_213") + CardPlayTestHelper.Count(game.Player1.HandZone, "TSC_213"));
		}

		[Fact]
		public void AzsharanVessel_SummonsTwoStealthedPiratesAndPutsItsTokenAtDeckBottom()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "TSC_912");

			Minion[] pirates = game.Player1.BoardZone.Where(minion => minion.Card.Id == "TSC_912t3").ToArray();
			Assert.Equal(2, pirates.Length);
			Assert.All(pirates, pirate =>
			{
				Assert.Equal((3, 3), (pirate.AttackDamage, pirate.Health));
				Assert.True(pirate.HasStealth);
				Assert.True(pirate.Card.IsRace(Race.PIRATE));
			});
			Assert.Equal("TSC_912t", game.Player1.DeckZone[0].Card.Id);
		}

		[Fact]
		public void SunkenVessel_CastsWhenDrawnAndSummonsTwoStealthedPirates()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "TSC_912t");

			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			Minion[] pirates = game.Player1.BoardZone.Where(minion => minion.Card.Id == "TSC_912t2").ToArray();
			Assert.Equal(2, pirates.Length);
			Assert.All(pirates, pirate =>
			{
				Assert.Equal((3, 3), (pirate.AttackDamage, pirate.Health));
				Assert.True(pirate.HasStealth);
				Assert.True(pirate.Card.IsRace(Race.PIRATE));
			});
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Assert.Same(game.Player1.GraveyardZone, deck[2].Zone);
			Assert.DoesNotContain(deck[2], game.Player1.SetasideZone);
		}
	}
}
