// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class StartOfGameFoundationTest
    {
        private static Game Create(string root, string filler, bool bad = false, bool mulligan = false)
        {
            var deck = Enumerable.Repeat(Cards.FromId(filler), 29).Append(Cards.FromId(root)).ToList();
            if (bad) deck[0] = Cards.FromId(filler == "CS2_029" ? "EX1_277" : "CS2_029");
            return new Game(new GameConfig { StartPlayer = 1, RandomSeed = 251952, Shuffle = false,
                SkipMulligan = !mulligan, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE,
                Player1Deck = deck, Player2Deck = deck.ToList() });
        }

        [Theory]
        [InlineData("GIL_692", "CS2_029", 1, "CS2_034")]
        [InlineData("GIL_826", "EX1_277", 2, "AT_132_MAGE")]
        public void BothPlayers_StartingDeckConditionBeforePlay(string root, string filler, int cost, string power)
        {
            Game g = Create(root, filler);
            g.StartGame();
            Assert.Equal(cost, g.Player1.Hero.HeroPower.Cost);
            Assert.Equal(cost, g.Player2.Hero.HeroPower.Cost);
            Assert.Equal(power, g.Player1.Hero.HeroPower.Card.Id);
            Assert.Equal(power, g.Player2.Hero.HeroPower.Card.Id);
            g.CurrentPlayer.BaseMana = 10;
            Assert.True(g.Process(g.CurrentPlayer.Options().First(a => a.PlayerTaskType == PlayerTaskType.HERO_POWER && a.Target == g.CurrentOpponent.Hero)));
            Assert.Equal(root == "GIL_826" ? 28 : 29, g.CurrentOpponent.Hero.Health);
            Assert.Equal(cost, g.CurrentPlayer.UsedMana);
        }

        [Theory]
        [InlineData("GIL_692", "CS2_029")]
        [InlineData("GIL_826", "EX1_277")]
        public void WrongParity_DoesNotActivate(string root, string filler)
        {
            Game g = Create(root, filler, bad: true);
            g.StartGame();
            Assert.Equal(2, g.Player1.Hero.HeroPower.Cost);
            Assert.Equal("CS2_034", g.Player1.Hero.HeroPower.Card.Id);
        }

        // Server order (observed play): both mulligans, shuffle, then Start of Game
        // for cards in the deck and in the hand.
        [Fact]
        public void StartEffects_ResolveAfterMulliganNotBefore()
        {
            Game g = Create("GIL_692", "CS2_029", mulligan: true);
            g.StartGame();
            Assert.NotEmpty(g.Player1.HandZone);
            Assert.Equal(2, g.Player1.Hero.HeroPower.Cost);
            Assert.Equal(2, g.Player2.Hero.HeroPower.Cost);
            Assert.True(g.Process(ChooseTask.Mulligan(g.Player1, new System.Collections.Generic.List<int>())));
            Assert.Equal(2, g.Player1.Hero.HeroPower.Cost);
            Assert.True(g.Process(ChooseTask.Mulligan(g.Player2, new System.Collections.Generic.List<int>())));
            g.NextStep = Step.MAIN_BEGIN; // the host ends the mulligan
            Assert.Equal(1, g.Player1.Hero.HeroPower.Cost);
            Assert.Equal(1, g.Player2.Hero.HeroPower.Cost);
        }

        [Fact]
        public void StartEffect_ResolvesFromStartingHand()
        {
            // Shuffle is off: the deck is drawn from the end of the list, the root card is drawn first.
            var deck = Enumerable.Repeat(Cards.FromId("CS2_029"), 29).Prepend(Cards.FromId("GIL_692")).ToList();
            var g = new Game(new GameConfig { StartPlayer = 1, RandomSeed = 251952, Shuffle = false, SkipMulligan = false,
                Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE,
                Player1Deck = deck, Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_029"), 30).ToList() });
            g.StartGame();
            Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "GIL_692");
            Assert.True(g.Process(ChooseTask.Mulligan(g.Player1, g.Player1.HandZone.Select(p => p.Id).ToList())));
            Assert.True(g.Process(ChooseTask.Mulligan(g.Player2, new System.Collections.Generic.List<int>())));
            g.NextStep = Step.MAIN_BEGIN; // the host ends the mulligan
            Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "GIL_692");
            Assert.Equal(1, g.Player1.Hero.HeroPower.Cost);
            Assert.Equal(2, g.Player2.Hero.HeroPower.Cost);
        }

        [Fact]
        public void PlayersHaveIndependentStartingConditions_CloneDoesNotRepeatEffect()
        {
            Game g = Create("GIL_692", "CS2_029", mulligan: true);
            // Initial deck setup is deliberately asymmetric.
            var wrong = g.Player2.DeckZone[0];
            g.Player2.DeckZone.Remove(wrong);
            g.Player2.DeckZone.Add(SabberStoneCore.Model.Entities.Entity.FromCard(g.Player2, Cards.FromId("EX1_277")));
            g.StartGame();
            Assert.True(g.Process(ChooseTask.Mulligan(g.Player1, new System.Collections.Generic.List<int>())));
            Assert.True(g.Process(ChooseTask.Mulligan(g.Player2, new System.Collections.Generic.List<int>())));
            g.NextStep = Step.MAIN_BEGIN; // the host ends the mulligan
            Assert.Equal(1, g.Player1.Hero.HeroPower.Cost);
            Assert.Equal(2, g.Player2.Hero.HeroPower.Cost);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(1, clone.Player1.Hero.HeroPower.Cost);
            Assert.Equal(2, clone.Player2.Hero.HeroPower.Cost);
            Assert.DoesNotContain(clone.Triggers, t => t.Type == TriggerType.START_OF_GAME);
        }
    }
}
