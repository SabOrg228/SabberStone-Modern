// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class RajNazjanRegressionTest
    {
        [Fact]
        public void RajNazjan_UsesTheSpellCostCapturedBeforeItLeavesTheHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Board(game.Player1, "EX1_608");
            CardPlayTestHelper.PlayFromHand(game, "TSC_073");
            IPlayable intellect = CardPlayTestHelper.Hand(game, "CS2_023");
            game.AuraUpdate();
            Assert.Equal(2, intellect.Cost);
            CardPlayTestHelper.Play(game, intellect);
            Assert.Equal(28, game.Player2.Hero.Health);
            Assert.Equal(4, game.Player1.UsedMana);
        }

        [Fact]
        public void EyesInTheSky_PendingChoiceInCloneMovesOnlyTheClonedDeckCard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(g.Player2, "CS2_029", "CS2_023", "CS2_120");
            CardPlayTestHelper.PlayFromHand(g, "TLC_521");
            Game clone = g.Clone(resetRandomSeed: false);
            string originalTop = g.Player2.DeckZone.TopCard.Card.Id;
            Card[] options = CardPlayTestHelper.ChoiceCards(clone);
            int pick = System.Array.FindIndex(options, card => card.Id != originalTop);
            string chosen = CardPlayTestHelper.Pick(clone, pick).Card.Id;
            Assert.Equal(chosen, clone.Player2.DeckZone.TopCard.Card.Id);
            Assert.Equal(originalTop, g.Player2.DeckZone.TopCard.Card.Id);
            Assert.NotNull(g.Player1.Choice);
        }

        [Fact]
        public void Toru_ClonedJarReleasesTheCapturedStatsWithoutChangingTheOriginal()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion original = (Minion)CardPlayTestHelper.Hand(g, "CS2_120");
            original.AttackDamage = 8;
            original.Health = 9;
            CardPlayTestHelper.PlayFromHand(g, "TLC_841");
            Minion jar = (Minion)Assert.Single(g.Player1.HandZone);
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Play(clone, clone.IdEntityDic[jar.Id]);
            clone.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(clone, "EX1_161", (Minion)clone.IdEntityDic[jar.Id]);
            Minion freed = Assert.Single(clone.Player1.BoardZone, m => m.Card.Id == "CS2_120");
            Assert.Equal(8, freed.AttackDamage);
            Assert.Equal(9, freed.Health);
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TLC_841t");
            Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "CS2_120");
        }

        [Fact]
        public void Toru_SilencedJarReleasesNothing()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Hand(g, "CS2_120");
            CardPlayTestHelper.PlayFromHand(g, "TLC_841");
            Minion jar = (Minion)Assert.Single(g.Player1.HandZone);
            CardPlayTestHelper.Play(g, jar);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "EX1_332", jar);
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", jar);
            Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "CS2_120");
        }

        [Fact]
        public void OddMap_SecondPickExpiresAtTurnEnd()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "TLC_824");
            IPlayable beast = CardPlayTestHelper.Pick(g);
            CardPlayTestHelper.PassRound(g);
            PlayerTask action = g.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == beast);
            Assert.True(g.Process(action));
            Assert.Null(g.Player1.Choice);
        }

        [Fact]
        public void SparklingPhial_SpellDamageDiscountIsConsumedAndCloneKeepsItIndependent()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Board(g.Player1, "EX1_284");
            IPlayable card = CardPlayTestHelper.Hand(g, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "TOY_800", g.Player2.Hero);
            Assert.Equal(27, g.Player2.Hero.Health);
            Assert.Equal(3, card.Cost);
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Play(clone, clone.IdEntityDic[card.Id]);
            Assert.Equal(7, clone.Player1.UsedMana);
            Assert.Equal(3, card.Cost);
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(6, card.Cost);
        }

        [Fact]
        public void SparklingPhial_ShieldedDamageDoesNotDiscountTheNextCard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion target = CardPlayTestHelper.Board(g.Player2, "EX1_020");
            IPlayable card = CardPlayTestHelper.Hand(g, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "TOY_800", target);
            Assert.False(target.HasDivineShield);
            Assert.Equal(0, target.Damage);
            Assert.Equal(6, card.Cost);
        }

        [Fact]
        public void Nemsy_BoardCopyKeepsTheOriginalDrawnDemonLink()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(g.Player1, "EX1_306");
            Minion nemsy = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_524");
            Minion copy = (Minion)CardPlayTestHelper.PlayFromHand(g, "EX1_564", nemsy);
            Assert.Equal("TOY_524", copy.Card.Id);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", copy);
            Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "EX1_306");
            Assert.Contains(nemsy, g.Player1.BoardZone);
        }

        [Fact]
        public void CoilskarCommander_HandCopyKeepsItsCompletedCounter()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
            CardPlayTestHelper.Hand(g, "TSC_609");
            for (int i = 0; i < 3; i++) CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_003");
            IPlayable copy = Assert.Single(g.Player2.HandZone, p => p.Card.Id == "TSC_609");
            CardPlayTestHelper.Play(g, copy);
            Assert.Equal(3, g.Player2.BoardZone.Count(m => m.Card.Id == "TSC_609"));
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TSC_609");
        }

        [Fact]
        public void RingOfTides_CopiesTheNextSpellWithItsCostSetToOne()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable ring = CardPlayTestHelper.Hand(g, "TSC_641ta");
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player2.Hero);
            Assert.Equal("CS2_029", ring.Card.Id);
            Assert.Equal(1, ring.Cost);
            CardPlayTestHelper.Play(g, ring, g.Player2.Hero);
            Assert.Equal(18, g.Player2.Hero.Health);
            Assert.Equal(5, g.Player1.UsedMana);
        }

        [Fact]
        public void Xalatath_DealsTwoAfterEachSpellAndLosesOneDurability()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "TSC_641tc");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            Assert.Equal(27, g.Player2.Hero.Health);
            Assert.Equal(4, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void Tidestone_ShufflesFiveOneCostNativeSpellsAndDrawsTwo()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1);
            CardPlayTestHelper.PlayFromHand(g, "TSC_641td");
            Assert.Equal(2, g.Player1.HandZone.Count);
            Assert.Equal(3, g.Player1.DeckZone.Count);
            Assert.All(g.Player1.HandZone.Concat(g.Player1.DeckZone), card =>
            {
                Assert.Equal(CardType.SPELL, card.Card.Type);
                // The Sunwell still reduces its set cost for each other held card.
                int expectedCost = card.Card.Id == "RLK_590" && card.Zone == g.Player1.HandZone
                    ? System.Math.Max(0, 1 - (g.Player1.HandZone.Count - 1)) : 1;
                Assert.Equal(expectedCost, card.Cost);
                Assert.Contains(card.AppliedEnchantments, enchantment => enchantment.Card.Id == "TSC_641tde");
                Assert.True(card.Card.Collectible);
            });
        }

        [Fact]
        public void QueenAzshara_DoesNotOfferRelicsBeforeThreeHeldCasts()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(g, "TSC_641");
            Assert.Null(g.Player1.Choice);
        }
    }
}
