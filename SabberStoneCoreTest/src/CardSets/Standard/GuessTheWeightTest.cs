// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class GuessTheWeightTest
    {
        [Fact]
        public void GuessTheWeight_DrawsTheNextCardWhenTheCostGuessIsCorrect()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_023");

            CardPlayTestHelper.PlayFromHand(game, "DMF_075");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Contains(choices, card => card.Id == "DMF_075a");
            Assert.Contains(choices, card => card.Id == "DMF_075a2");
            int more = choices.ToList().FindIndex(card => card.Id == "DMF_075a");
            Assert.InRange(more, 0, choices.Length - 1);
            CardPlayTestHelper.Pick(game, more);

            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_023");
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
        }

        [Fact]
        public void InconspicuousRider_CastsASecretFromTheDeck()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "EX1_287");

            Minion rider = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_079");

            Assert.Contains(rider, game.Player1.BoardZone);
            Assert.Empty(game.Player1.DeckZone);
            Assert.Single(game.Player1.SecretZone);
            Assert.Equal("EX1_287", game.Player1.SecretZone[0].Card.Id);
        }

        [Fact]
        public void KthirRitualist_AddsARandomFourCostMinionToTheOpponent()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Clear(game.Player2.HandZone);

            Minion ritualist = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_081");

            Assert.True(ritualist.HasTaunt);
            IPlayable added = Assert.Single(game.Player2.HandZone);
            Assert.Equal(CardType.MINION, added.Card.Type);
            Assert.Equal(4, added.Card.Cost);
        }

        [Fact]
        public void DarkmoonTonk_DeathrattleFiresFourMissilesAtTheOnlyEnemy()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion tonk = CardPlayTestHelper.Board(game.Player1, "DMF_085");
            int healthBefore = game.Player2.Hero.Health;

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", tonk);

            Assert.Contains(tonk, game.Player1.GraveyardZone);
            Assert.Equal(healthBefore - 8, game.Player2.Hero.Health);
        }

        [Fact]
        public void GrandFinale_RepeatsForEachElementalPlayedLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "CS2_033");
            CardPlayTestHelper.PlayFromHand(game, "CS2_033");
            CardPlayTestHelper.PassRound(game);

            CardPlayTestHelper.PlayFromHand(game, "DMF_104");

            Minion[] summoned = game.Player1.BoardZone
                .Where(minion => minion.Card.Id == "DMF_104t")
                .ToArray();
            Assert.Equal(3, summoned.Length);
            Assert.All(summoned, minion =>
            {
                Assert.Equal(8, minion.AttackDamage);
                Assert.Equal(8, minion.Health);
            });
        }

        [Fact]
        public void GrandFinale_SummonsOneElementalWithoutPreviousElementals()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);

            CardPlayTestHelper.PlayFromHand(game, "DMF_104");

            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DMF_104t"));
        }

        [Fact]
        public void OccultConjurer_SummonsACopyWhenASecretIsControlled()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Entity.FromCard(game.Player1, Cards.FromId("EX1_287"), zone: game.Player1.SecretZone);

            CardPlayTestHelper.PlayFromHand(game, "DMF_106");

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "DMF_106"));
        }

        [Fact]
        public void Sayge_DrawsAnAdditionalCardForAFriendlySecretThatTriggered()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_182", "CS2_168");
            CardPlayTestHelper.Hand(game, "DMF_109");

            CardPlayTestHelper.PlayFromHand(game, "EX1_287");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_003");
            CardPlayTestHelper.EndTurn(game);

            Assert.Empty(game.Player1.SecretZone);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_182", "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "DMF_109");

            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_168");
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
        }

        [Fact]
        public void FireBreather_DamagesEveryNonDemonMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion friendlyDemon = CardPlayTestHelper.Board(game.Player1, "CS2_059");
            Minion friendlyMinion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemyDemon = CardPlayTestHelper.Board(game.Player2, "CS2_059");
            Minion enemyMinion = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            Minion breather = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_110");

            Assert.Equal(0, friendlyDemon.Damage);
            Assert.Equal(0, enemyDemon.Damage);
            Assert.Equal(2, friendlyMinion.Damage);
            Assert.Equal(2, enemyMinion.Damage);
            Assert.Equal(0, breather.Damage);
        }

        [Fact]
        public void ManariMosher_BuffsAFriendlyDemonUntilTheEndOfTheTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion demon = CardPlayTestHelper.Board(game.Player1, "CS2_059");
            int baseAttack = demon.AttackDamage;

            CardPlayTestHelper.PlayFromHand(game, "DMF_111", demon);

            Assert.Equal(baseAttack + 3, demon.AttackDamage);
            Assert.True(demon.HasLifeSteal);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(baseAttack, demon.AttackDamage);
            Assert.False(demon.HasLifeSteal);
        }

        [Fact]
        public void SnackRun_RestoresHealthEqualToTheDiscoveredSpellCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            game.Player1.Hero.Damage = 10;

            CardPlayTestHelper.PlayFromHand(game, "DMF_195");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.NotEmpty(choices);
            Assert.All(choices, card => Assert.Equal(CardType.SPELL, card.Type));
            int expectedCost = choices[0].Cost;
            int damageBefore = game.Player1.Hero.Damage;
            IPlayable picked = CardPlayTestHelper.Pick(game);

            Assert.Equal(expectedCost, damageBefore - game.Player1.Hero.Damage);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == picked.Card.Id);
        }
    }
}
