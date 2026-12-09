// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class AspectsEmbraceTest
	{
		[Fact]
		public void AspectsEmbrace_HealsDrawsAndImbues()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			IPlayable draw = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_120"));
			game.Player1.Hero.Damage = 7;

			CardPlayTestHelper.PlayFromHand(game, "EDR_231", game.Player1.Hero);

			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Same(draw, Assert.Single(game.Player1.HandZone));
			Assert.Equal("EDR_448p", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(1, game.Player1[GameTag.IMBUE_COUNT]);
		}

		[Fact]
		public void GroveShaper_OnlyNatureSummonsTreantThatGeneratesNatureSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion shaper = FixtureGameBuilder.PlayMinion(game, "EDR_271");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Same(shaper, Assert.Single(game.Player1.BoardZone));

			CardPlayTestHelper.PlayFromHand(game, "EX1_161", CardPlayTestHelper.Board(game.Player2, "CS2_120"));
			Minion treant = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "EDR_271t");
			Assert.Equal((2, 2), (treant.AttackDamage, treant.Health));
			FixtureGameBuilder.Kill(game, treant);

			IPlayable generated = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, generated.Card.Type);
			Assert.Equal(4, generated.Card[GameTag.SPELL_SCHOOL]);
		}

		[Fact]
		public void LivingGarden_ImbuesAndDiscountsOnlyOneMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_120");
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_120");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");

			FixtureGameBuilder.PlayMinion(game, "EDR_518");

			Assert.Equal(1, game.Player1[GameTag.IMBUE_COUNT]);
			Assert.Equal(new[] { 1, 2 }, new[] { first.Cost, second.Cost }.OrderBy(n => n).ToArray());
			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void ShadowcloakedAssailant_ShufflesOneMatchingOpponentEntity()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player2, "CS2_200");
			IPlayable mine = CardPlayTestHelper.Hand(game, "CS2_120");
			IPlayable copy1 = CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);
			IPlayable copy2 = CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);
			IPlayable unrelated = CardPlayTestHelper.Hand(game, "CS2_023", game.Player2);

			FixtureGameBuilder.PlayMinion(game, "EDR_524");

			Assert.Same(mine, Assert.Single(game.Player1.HandZone));
			Assert.Contains(unrelated, game.Player2.HandZone);
			Assert.Single(new[] { copy1, copy2 }, p => p.Zone == game.Player2.HandZone);
			Assert.Single(new[] { copy1, copy2 }, p => p.Zone == game.Player2.DeckZone);
		}

		[Fact]
		public void Envoy_TransformsNeutralDeckSlotsIntoDruidCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_023", "CS2_200");
			FixtureGameBuilder.PlayMinion(game, "EDR_873");

			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Same(deck[1], Assert.Single(game.Player1.DeckZone, p => p.Card.Id == "CS2_023"));
			Assert.Equal(2, game.Player1.DeckZone.Count(p => Cards.IsClassCard(p.Card, CardClass.DRUID)));
		}

		[Fact]
		public void Finality_DrawsUndeadAndImbuesTwice()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			var deck = CardPlayTestHelper.Deck(game.Player1, "RLK_113", "CS2_120");
			Assert.True(deck[0].Card.IsRace(Race.UNDEAD));

			CardPlayTestHelper.PlayFromHand(game, "END_003");

			Assert.Same(deck[0], Assert.Single(game.Player1.HandZone));
			Assert.Equal("END_003p", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(2, game.Player1[GameTag.IMBUE_COUNT]);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void GuitarSoloist_DrawsOneOfEachOnlyIfAlone(bool hasOtherMinion)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			if (hasOtherMinion)
				CardPlayTestHelper.Board(game.Player1, "CS2_120");
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_023", "CS2_120", "CS2_106");
			FixtureGameBuilder.PlayMinion(game, "ETC_026");

			Assert.Equal(hasOtherMinion ? 0 : 3, game.Player1.HandZone.Count);
			if (!hasOtherMinion)
				Assert.Equal(deck.ToArray(), game.Player1.HandZone.ToArray());
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void HarmonicaSoloist_DiscoversAndCastsOnlyIfAlone(bool hasOtherMinion)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			if (hasOtherMinion)
				CardPlayTestHelper.Board(game.Player1, "CS2_120");
			FixtureGameBuilder.PlayMinion(game, "ETC_028");

			if (hasOtherMinion)
			{
				Assert.Null(game.Player1.Choice);
				Assert.Empty(game.Player1.SecretZone);
				return;
			}

			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			Assert.All(game.Player1.Choice.Choices, id =>
			{
				Card secret = ((IPlayable)game.IdEntityDic[id]).Card;
				Assert.True(secret.IsSecret);
				Assert.True(Cards.IsClassCard(secret, CardClass.HUNTER));
			});
			Assert.Same(CardPlayTestHelper.Pick(game), Assert.Single(game.Player1.SecretZone));
			Assert.Empty(game.Player1.HandZone);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void KeyboardSoloist_SummonsTwoSpellDamageAmpsOnlyIfAlone(bool hasOtherMinion)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			if (hasOtherMinion)
				CardPlayTestHelper.Board(game.Player1, "CS2_120");
			FixtureGameBuilder.PlayMinion(game, "ETC_029");

			Minion[] amps = game.Player1.BoardZone.Where(m => m.Card.Id == "ETC_029t").ToArray();
			Assert.Equal(hasOtherMinion ? 0 : 2, amps.Length);
			Assert.All(amps, m => Assert.Equal((1, 2), (m.AttackDamage, m.Health)));
			Assert.Equal(hasOtherMinion ? 0 : 2, game.Player1.CurrentSpellPower);
		}

		[Fact]
		public void RhymeSpinner_CountsEarlierComboCardsOnly()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_073", ally);
			CardPlayTestHelper.PlayFromHand(game, "CS2_073", ally);
			Minion spinner = FixtureGameBuilder.PlayMinion(game, "ETC_073");

			Assert.Equal((3, 5), (spinner.AttackDamage, spinner.Health));
			Assert.Equal(1, spinner[GameTag.RUSH]);
			CardPlayTestHelper.PlayFromHand(game, "EX1_144", spinner);
			CardPlayTestHelper.Play(game, spinner);
			Assert.Equal((4, 6), (spinner.AttackDamage, spinner.Health));
		}

		[Fact]
		public void Mixtape_OffersDistinctOpponentPlaysAndAddsTheCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);

			CardPlayTestHelper.PlayFromHand(game, "ETC_074");

			Assert.Equal(new[] { "CS2_024", "CS2_120", "GAME_005" }, game.Player1.Choice.Choices
				.Select(id => ((IPlayable)game.IdEntityDic[id]).Card.Id).OrderBy(id => id).ToArray());
			Assert.Same(CardPlayTestHelper.Pick(game), Assert.Single(game.Player1.HandZone));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void DiscJockey_AddsAComboCardOnlyWithCombo(bool combo)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			if (combo)
				CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "ETC_077");

			if (combo)
				Assert.Equal(1, Assert.Single(game.Player1.HandZone).Card[GameTag.COMBO]);
			else
				Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void Blingtron_OnlyBrokenMicrophoneIncreasesDamageAndStopsOnReplacement()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "ETC_078");
			Assert.Equal("ETC_078t2", game.Player1.Hero.Weapon.Card.Id);
			Assert.Equal("ETC_078t", game.Player2.Hero.Weapon.Card.Id);
			Assert.Equal(2, game.Player2.Hero.Weapon.Durability);

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player1.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(29, game.Player1.Hero.Health);
			FixtureGameBuilder.PlayMinion(game, "EX1_066");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void Blingtron_IncreasesFatigueDamageWithoutAdvancingFatigue()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, "ETC_078");
			CardPlayTestHelper.ClearDeck(game.Player2);

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(1, game.Player2.Hero.Fatigue);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("CS2_120", true)]
		[InlineData("CS2_200", false)]
		public void Dirge_SummonsTheDeckDemonOnlyOnDeath(string targetId, bool killed)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player2, targetId);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_065", "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "ETC_082", target);

			Assert.Equal(killed, target.Zone is GraveyardZone);
			Assert.Same(killed ? game.Player1.BoardZone : (IZone)game.Player1.DeckZone, deck[0].Zone);
			Assert.Contains(deck[1], game.Player1.DeckZone);
		}

		[Fact]
		public void AudioAmplifier_AllowsEleventhCardAndCrystalIncludingAfterClone()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "ETC_087");
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, "CS2_120");
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_120", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(11, game.Player1.HandZone.Count);

			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PassRound(clone);
			Assert.Equal(11, clone.Player1.BaseMana);
			Assert.Equal(11, clone.Player1.HandZone.Count);
			Assert.Equal(10, clone.Player2.BaseMana);
		}
	}
}
