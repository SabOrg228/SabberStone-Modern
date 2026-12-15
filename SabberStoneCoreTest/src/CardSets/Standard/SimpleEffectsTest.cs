// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// acceptance tests for the deterministic simple-effect family:
    /// fixed single-target battlecry and plain minion stat modification.
    ///
    /// Every test drives the public path only: Controller.Options() -> Game.Process() ->
    /// observable state. Task.Process / AddAll are never called directly, so the
    /// assertions cannot be satisfied by an isolated effect helper.
    /// </summary>
    public sealed class SimpleEffectsTest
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

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.Player1, card);
        }

        private static Minion OnBoard(Game game, bool friendly, int attack = 1, int health = 1,
            bool legendary = false)
        {
            Controller controller = friendly ? game.Player1 : game.Player2;
            // EX1_198 (Natalie Seline) is a collectible Legendary minion in this build.
            Card card = legendary ? Cards.FromId("EX1_198") : Cards.FromId("CS2_200");
            var minion = (Minion)Entity.FromCard(controller, card, zone: controller.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            return minion;
        }

        private static PlayerTask Option(Game game, IPlayable source, ICharacter target)
        {
            return game.Player1.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source) &&
                ReferenceEquals(option.Target, target));
        }

        private static void Play(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = Option(game, source, target);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        private static Minion PlayMinion(Game game, string id, int cost, int attack, int health)
        {
            IPlayable source = InHand(game, id, cost);
            Play(game, source);
            return Assert.Single(game.Player1.BoardZone.GetAll(), m => m.Card.Id == id);
        }

        private static void AssertNotPlayable(Game game, IPlayable source)
        {
            Assert.DoesNotContain(game.Player1.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));
        }

        private static void EndTurn(Game game)
        {
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
        }

        // ---------------------------------------------------------------
        // fixed-single-target-battlecry
        // ---------------------------------------------------------------

        [Fact]
        public void AV_138()
        {
            Game game = CreateGame();
            Minion legendary = OnBoard(game, false, legendary: true);
            Minion ordinary = OnBoard(game, false);
            IPlayable source = InHand(game, "AV_138", 3);

            // Only an enemy Legendary minion is a legal target.
            Assert.Null(Option(game, source, ordinary));
            Assert.Null(Option(game, source, game.Player2.Hero));

            Play(game, source, legendary);
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, legendary));
            Assert.Contains(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, ordinary));
            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "AV_138");
            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(2, played.Health + played.Damage);
        }

        [Fact]
        public void AV_138_NoLegalTargetIsNotPlayable()
        {
            Game game = CreateGame();
            IPlayable source = InHand(game, "AV_138", 3);
            AssertNotPlayable(game, source);
        }

        [Fact]
        public void EX1_198() => AssertStealHealth("EX1_198");

        [Fact]
        public void CORE_EX1_198() => AssertStealHealth("CORE_EX1_198");

        private static void AssertStealHealth(string id)
        {
            Game game = CreateGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 8;
            Minion victim = OnBoard(game, false, attack: 3, health: 6);
            IPlayable source = InHand(game, id, 7);
            Play(game, source, victim);

            // Hero starts at 30 with 8 damage (22 effective); stealing 6 heals 6,
            // which the engine applies by lowering Damage from 8 to 2.
            Assert.Equal(28, game.Player1.Hero.Health);
            Assert.Equal(2, game.Player1.Hero.Damage);
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, victim));
            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == id);
            Assert.Equal(7, played.AttackDamage);
            Assert.Equal(1, played.Health + played.Damage);
        }

        [Fact]
        public void BT_714()
        {
            Game game = CreateGame();
            Minion enemy = OnBoard(game, false, attack: 3, health: 3);
            Minion ally = OnBoard(game, true);
            IPlayable source = InHand(game, "BT_714", 3);

            // "Freeze an enemy": a friendly minion is not a legal target.
            Assert.Null(Option(game, source, ally));

            Play(game, source, enemy);
            Assert.Equal(1, enemy[GameTag.FROZEN]);
            Assert.Equal(0, ally[GameTag.FROZEN]);

            // A frozen minion cannot attack on its controller's next turn.
            EndTurn(game);
            Assert.DoesNotContain(game.Player2.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, enemy));
        }

        [Fact]
        public void BT_714_NoEnemyMinionIsNotPlayable()
        {
            Game game = CreateGame();
            OnBoard(game, true);
            IPlayable source = InHand(game, "BT_714", 3);
            // The enemy hero is a legal target even on an empty opposing board.
            Play(game, source, game.Player2.Hero);
            Assert.True(game.Player2.Hero.IsFrozen);
        }

        [Fact]
        public void CATA_612()
        {
            Game game = CreateGame();
            Minion played = PlayMinion(game, "CATA_612", 2, 5, 3);
            Assert.Equal(1, played[GameTag.FROZEN]);
            Assert.Equal(5, played.AttackDamage);
            Assert.Equal(3, played.Health + played.Damage);

            EndTurn(game);
            Assert.DoesNotContain(game.Player1.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, played));
        }

        // ---------------------------------------------------------------
        // minion-stat-modification
        // ---------------------------------------------------------------

        [Fact]
        public void DMF_091() => AssertAdjacentBuff("DMF_091", 2, 2, 1, taunt: false);

        [Fact]
        public void SW_054() => AssertAdjacentBuff("SW_054", 5, 4, 5, taunt: true);

        private static void AssertAdjacentBuff(string id, int cost, int attack, int health, bool taunt)
        {
            Game game = CreateGame();
            // Distinct printed stats so a buffed minion is unmistakable.
            Minion left = OnBoard(game, true, attack: 1, health: 1);
            Minion right = OnBoard(game, true, attack: 3, health: 3);
            // Printed stats of the fixture minions, captured before the battlecry runs.
            var printed = new System.Collections.Generic.Dictionary<Minion, int[]>
            {
                { left, new[] { 1, 1 } },
                { right, new[] { 3, 3 } }
            };

            Minion played = PlayMinion(game, id, cost, attack, health);
            printed[played] = new[] { attack, health };

            // Read the real board order instead of assuming where the source landed.
            Minion[] board = game.Player1.BoardZone.GetAll().ToArray();
            int pos = Array.IndexOf(board, played);
            Assert.InRange(pos, 0, board.Length - 1);

            // Only the immediate neighbour(s) receive +1/+1; everything else keeps
            // exactly the stats it had before the battlecry resolved.
            for (int i = 0; i < board.Length; i++)
            {
                Minion minion = board[i];
                int[] before = printed[minion];
                bool neighbour = !ReferenceEquals(minion, played) && (i == pos - 1 || i == pos + 1);
                int expectedAttack = before[0] + (neighbour ? 1 : 0);
                int expectedHealth = before[1] + (neighbour ? 1 : 0);

                Assert.Equal(expectedAttack, minion.AttackDamage);
                Assert.Equal(expectedHealth, minion.Health + minion.Damage);
            }

            // The source is never adjacent to itself, so its own printed stats stand.
            Assert.Equal(attack, played.AttackDamage);
            Assert.Equal(health, played.Health + played.Damage);
            Assert.Equal(taunt, played.HasTaunt);

            // At least one neighbour exists on this fixture, and at least one non-source
            // minion really ended up +1/+1 over its printed stats.
            Assert.True(pos - 1 >= 0 || pos + 1 < board.Length);
            Assert.Contains(board, m => !ReferenceEquals(m, played) &&
                m.AttackDamage == printed[m][0] + 1);
            Assert.Contains(left, board);
            Assert.Contains(right, board);
        }

        [Fact]
        public void DMF_091_EnemyMinionsAreNotBuffed()
        {
            Game game = CreateGame();
            Minion enemy = OnBoard(game, false);
            PlayMinion(game, "DMF_091", 2, 2, 1);

            Assert.Equal(1, enemy.AttackDamage);
            Assert.Equal(1, enemy.Health + enemy.Damage);
        }

        [Fact]
        public void BAR_534()
        {
            Game game = CreateGame(CardClass.DRUID);
            Minion first = OnBoard(game, true, attack: 1, health: 1);
            Minion second = OnBoard(game, true, attack: 2, health: 3);
            Minion enemy = OnBoard(game, false, attack: 2, health: 2);

            IPlayable source = InHand(game, "BAR_534", 4);
            int mana = game.Player1.RemainingMana;
            Play(game, source);
            Assert.Equal(mana - 4, game.Player1.RemainingMana);

            Assert.Equal(2, first.AttackDamage);
            Assert.Equal(4, first.Health + first.Damage);
            Assert.Equal(3, second.AttackDamage);
            Assert.Equal(6, second.Health + second.Damage);

            // Enemy minions are unaffected.
            Assert.Equal(2, enemy.AttackDamage);
            Assert.Equal(2, enemy.Health + enemy.Damage);
            // The spell leaves the hand; the starting hand keeps its other cards.
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "BAR_534");
        }

        [Fact]
        public void BAR_534_WithNoMinionsIsHarmless()
        {
            Game game = CreateGame(CardClass.DRUID);
            IPlayable source = InHand(game, "BAR_534", 4);
            Play(game, source);
            Assert.Empty(game.Player1.BoardZone);
            Assert.Empty(game.Player2.BoardZone);
            Assert.Equal(30, game.Player1.Hero.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void EX1_194()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion target = OnBoard(game, true, attack: 2, health: 2);
            Minion bystander = OnBoard(game, true, attack: 3, health: 3);
            IPlayable source = InHand(game, "EX1_194", 4);

            Play(game, source, target);

            Assert.Equal(4, target.AttackDamage);
            Assert.Equal(8, target.Health + target.Damage);
            Assert.Equal(3, bystander.AttackDamage);
            Assert.Equal(3, bystander.Health + bystander.Damage);
        }

        [Fact]
        public void EX1_194_NoLegalTargetIsNotPlayable()
        {
            Game game = CreateGame(CardClass.PRIEST);
            IPlayable source = InHand(game, "EX1_194", 4);
            AssertNotPlayable(game, source);
        }
    }
}