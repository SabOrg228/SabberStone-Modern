// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCoreTest.Basic
{
    /// <summary>
    /// Regression tests for the shared card mechanics.
    /// The first test exercises the authoritative REBORN transition after implementation.
    /// </summary>
    public sealed class MechanicSupportTest
    {
        [Fact]
        public void Reborn_Candletaker_RedReproduction_RestoresOneHealthAfterLethal()
        {
            Game game = CreateGame();
            Card card = Cards.FromId("ULD_205");
            Assert.NotNull(card);
            Assert.Equal("ULD_205", card.Id);

            // Build only the initial state. The lethal transition must use the authoritative game path.
            Minion original = (Minion)Entity.FromCard(game.CurrentPlayer, card);
            game.CurrentPlayer.BoardZone.Add(original);

            Assert.Equal(1, original[GameTag.REBORN]);
            original.Kill();

            // Expected green after 02: the authoritative death path returns the minion.
            Assert.Single(game.CurrentPlayer.BoardZone);
            Minion restored = game.CurrentPlayer.BoardZone.Single();
            Assert.Equal("ULD_205", restored.Card.Id);
            Assert.Equal(1, restored.Health);
        }

        // Razormane Raider left this unsupported shortlist in 
        // its positive public Frenzy path is covered by KeywordContinuationTest.
        // 2026-11-12: Shifty Sophomore (SCH_234), the last card on the shortlist, is implemented;
        // its public Spellburst path is covered by RandomTest.

        [Fact]
        public void Reborn_CurrentDeathPath_IsRepeatableAcrossSeededClone()
        {
            Game source = CreateGame();
            Minion sourceMinion = AddRebornRoot(source);
            Game clone = source.Clone(resetRandomSeed: false);
            Minion cloneMinion = clone.CurrentPlayer.BoardZone.Single();

            sourceMinion.Kill();
            cloneMinion.Kill();

            Assert.Single(source.CurrentPlayer.BoardZone);
            Assert.Single(clone.CurrentPlayer.BoardZone);
            Assert.Equal("ULD_205", source.CurrentPlayer.BoardZone.Single().Card.Id);
            Assert.Equal("ULD_205", clone.CurrentPlayer.BoardZone.Single().Card.Id);
            Assert.Equal(1, source.CurrentPlayer.BoardZone.Single().Health);
            Assert.Equal(1, clone.CurrentPlayer.BoardZone.Single().Health);
            Assert.Contains(sourceMinion, source.CurrentPlayer.GraveyardZone);
            Assert.Contains(cloneMinion, clone.CurrentPlayer.GraveyardZone);
        }

        private static Minion AddRebornRoot(Game game)
        {
            Card card = Cards.FromId("ULD_205");
            Minion minion = (Minion)Entity.FromCard(game.CurrentPlayer, card);
            game.CurrentPlayer.BoardZone.Add(minion);
            return minion;
        }

        private static Game CreateGame()
        {
            Game game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.MAGE,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.CurrentPlayer.BaseMana = 10;
            return game;
        }
    }
}
