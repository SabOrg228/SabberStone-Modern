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
    /// negative boundary tests for the 3 mechanic groups.
    /// </summary>
    public sealed class ChronobreakerTest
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

        private static Minion InPlay(Controller controller, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Minion entity = (Minion)Entity.FromCard(controller, card);
            controller.BoardZone.Add(entity);
            return entity;
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null, int chooseOne = 0)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)) &&
                (chooseOne == 0 || o.ChooseOne == chooseOne));
            Assert.NotNull(task);
            return task;
        }

        private static void ClearZone<T>(LimitedZone<T> zone) where T : IPlayable
        {
            while (zone.Count > 0)
                zone.Remove(0);
        }

        [Fact]
        public void deathrattle_effects_Boundary()
        {
            // DRG_304 Chronobreaker: If player is NOT holding a dragon, Deathrattle does NOT damage enemy minions.
            Game game = CreateGame(CardClass.PRIEST, CardClass.WARLOCK);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion chrono = InPlay(game.Player1, "DRG_304");
            Minion enemy = InPlay(game.Player2, "CS2_120"); // River Crocolisk 2/3
            int enemyHpBefore = enemy.Health;

            // Hand has no dragons
            InHand(game, "CS2_029"); // Fireball (Spell)

            // Destroy Chronobreaker
            chrono.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(enemyHpBefore, enemy.Health);
            Assert.False(enemy.ToBeDestroyed);
        }

        [Fact]
        public void summon_and_copy_Boundary()
        {
            // DRG_217 Dragon's Pack: without 2 Invokes, wolves do NOT get +3/+3 buff (remain 2/3).
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            IPlayable pack = InHand(game, "DRG_217");
            Assert.True(game.Player1[GameTag.INVOKE_COUNTER] < 2);

            PlayerTask playTask = PlayOption(game, pack);
            Assert.True(game.Process(playTask));

            Assert.Equal(2, game.Player1.BoardZone.Count);
            foreach (Minion m in game.Player1.BoardZone.OfType<Minion>())
            {
                Assert.Equal(2, m.AttackDamage);
                Assert.Equal(3, m.Health);
            }

            // DRG_056 Parachute Brigand: playing a non-Pirate minion does not summon Brigand from hand
            ClearZone(game.Player1.HandZone);
            IPlayable brigand = InHand(game, "DRG_056");
            IPlayable murloc = InHand(game, "CS2_168"); // Murloc Raider (Murloc, not Pirate)

            PlayerTask playMurloc = PlayOption(game, murloc);
            Assert.True(game.Process(playMurloc));

            Assert.Contains(brigand, game.Player1.HandZone);
            Assert.DoesNotContain(brigand, game.Player1.BoardZone);
        }

        [Fact]
        public void destroy_transform_and_shuffle_Boundary()
        {
            // GVG_077 Anima Golem: when player has another minion, it is NOT destroyed at end of turn.
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            Minion golem = InPlay(game.Player1, "GVG_077");
            Minion other = InPlay(game.Player1, "CS2_120"); // River Crocolisk

            PlayerTask endTurn = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));

            Assert.Contains(golem, game.Player1.BoardZone);
            Assert.False(golem.ToBeDestroyed);
        }
    }
}
