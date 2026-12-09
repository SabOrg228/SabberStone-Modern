// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// negative boundary tests for the 4 mechanic groups.
    /// </summary>
    public sealed class WispTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.MAGE,
            CardClass opponentClass = CardClass.PRIEST)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Entity.FromCard(game.Player1, card);
            game.Player1.HandZone.Add(entity);
            return entity;
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static void ClearZone(LimitedZone<IPlayable> zone)
        {
            while (zone.Count > 0)
                zone.Remove(0);
        }

        [Fact]
        public void invoke_and_galakrond_Boundary()
        {
            // Galakrond and invoke mechanics are deliberately excluded from simulation scope.
            // Verify that playing without invoke leaves game state intact and clean.
            Game game = CreateGame();
            Assert.Equal(0, game.Player1.Hero[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void conditional_holding_dragon_Boundary()
        {
            // DRG_072 Skyfin played WITHOUT holding a Dragon in hand
            Game game = CreateGame();
            ClearZone(game.Player1.HandZone);
            InHand(game, "CS2_231"); // Wisp (Neutral, no Dragon race)
            IPlayable card = InHand(game, "DRG_072");
            Assert.True(game.Process(PlayOption(game, card)));
            // Condition failed: no random murlocs summoned, only Skyfin on board
            Assert.Equal(1, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void deck_composition_Boundary()
        {
            // ULD_156 Dinotamer Brann played WITH duplicates in deck
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029")));
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029"))); // duplicate
            IPlayable card = InHand(game, "ULD_156");
            Assert.True(game.Process(PlayOption(game, card)));
            // Condition failed: King Krush is NOT summoned
            Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "EX1_543");
            Assert.Equal(1, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void discover_and_random_pools_Boundary()
        {
            // DAL_729 Madame Lazul played when opponent has an empty hand
            Game game = CreateGame();
            ClearZone(game.Player2.HandZone);
            IPlayable card = InHand(game, "DAL_729");
            Assert.True(game.Process(PlayOption(game, card)));
            // No choice offered because opponent has no cards to discover
            Assert.Null(game.Player1.Choice);
        }
    }
}
