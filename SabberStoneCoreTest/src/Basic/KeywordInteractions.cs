// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    /// <summary>
    /// Additional tests for keyword interactions
    /// runner.  The methods intentionally have no xUnit attributes: the
    /// test runner owns their FQNs and invokes them directly.
    /// </summary>
    internal static class KeywordInteractions
    {
        public static void Sparkbots()
        {
            string[] sparkbots =
            {
                "TTN_719t", "TTN_719t1", "TTN_719t2", "TTN_719t3",
                "TTN_719t4", "TTN_719t5", "TTN_719t6", "TTN_719t7"
            };

            foreach (string id in sparkbots)
            {
                Game game = CreateGame();
                Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
                Assert.True(host.Card.IsRace(Race.MECHANICAL));

                int attackBefore = host.AttackDamage;
                int healthBefore = host.Health;
                IPlayable token = AddHand(game.CurrentPlayer, id);
                Assert.True(token.Card.Modular);
                Assert.Equal(1, token.Card.ATK);
                Assert.Equal(1, token.Card.Health);

                PlayAtPosition(game, token, 0);

                Assert.Single(game.CurrentPlayer.BoardZone);
                Assert.Equal(attackBefore + 1, host.AttackDamage);
                Assert.Equal(healthBefore + 1, host.Health);
                AssertSparkbotBonus(host, id);

                // Silence the clone through the public card-play path first;
                // the source game must retain its magnetic upgrade.
                Game clone = game.Clone(resetRandomSeed: false);
                Minion cloneHost = Assert.IsType<Minion>(clone.IdEntityDic[host.Id]);
                IPlayable cloneSilence = AddHand(clone.CurrentPlayer, "EX1_048");
                PlayTargeted(clone, cloneSilence, cloneHost);
                Assert.False(HasSparkbotBonus(cloneHost, id));
                Assert.Equal(cloneHost.Card.ATK, cloneHost.AttackDamage);
                Assert.Equal(cloneHost.Card.Health, cloneHost.Health);

                Assert.Equal(attackBefore + 1, host.AttackDamage);
                Assert.Equal(healthBefore + 1, host.Health);
                AssertSparkbotBonus(host, id);

                IPlayable silence = AddHand(game.CurrentPlayer, "EX1_048");
                PlayTargeted(game, silence, host);
                Assert.False(HasSparkbotBonus(host, id));
                Assert.Equal(host.Card.ATK, host.AttackDamage);
                Assert.Equal(host.Card.Health, host.Health);
            }
        }

        public static void Shudderblock()
        {
            // A full Shudderblock remains armed through two owner turns.  The
            // clone keeps an independent pending effect and can consume it on
            // its own later Battlecry.
            Game persisted = CreateGame();
            AddDeck(persisted.CurrentPlayer,
                "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182",
                "CS2_182", "CS2_182");
            AddDeck(persisted.CurrentOpponent,
                "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182",
                "CS2_182", "CS2_182");
            PlayAtPosition(persisted, AddHand(persisted.CurrentPlayer, "TOY_501"), 0);
            Assert.Single(persisted.CurrentPlayer.HandZone, card => card.Card.Id == "TOY_501t");

            Minion persistedEnemy = AddMinion(persisted.CurrentOpponent, "CS2_182");
            int persistedEnemyHealth = persistedEnemy.Health;
            int persistedHeroHealth = persisted.CurrentOpponent.Hero.Health;
            Game clone = persisted.Clone(resetRandomSeed: false);
            Minion cloneEnemy = Assert.IsType<Minion>(clone.IdEntityDic[persistedEnemy.Id]);
            int cloneEnemyHealth = cloneEnemy.Health;

            // Four end-turn actions return control to the owner after two of
            // that owner's turn boundaries.
            for (int i = 0; i < 4; i++)
                EndTurn(persisted);
            Assert.Same(persisted.Player1, persisted.CurrentPlayer);

            PlayNoTarget(persisted, AddHand(persisted.CurrentPlayer, "CS2_023"));
            PlayTargeted(persisted, AddHand(persisted.CurrentPlayer, "CS2_189"), persistedEnemy);
            Assert.Equal(persistedEnemyHealth - 3, persistedEnemy.Health);
            Assert.Equal(persistedHeroHealth, persisted.CurrentOpponent.Hero.Health);

            // The pending effect was consumed by the first Archer.  A later
            // Archer is ordinary and deals one damage only.
            PlayTargeted(persisted, AddHand(persisted.CurrentPlayer, "CS2_189"), persistedEnemy);
            Assert.Equal(persistedEnemyHealth - 4, persistedEnemy.Health);

            // A non-Battlecry spell does not consume the clone's pending
            // effect; the following Archer still fires three times.
            PlayNoTarget(clone, AddHand(clone.CurrentPlayer, "CS2_023"));
            PlayTargeted(clone, AddHand(clone.CurrentPlayer, "CS2_189"), cloneEnemy);
            Assert.Equal(cloneEnemyHealth - 3, cloneEnemy.Health);

            // The mini form has the same public Battlecry arming path.
            Game miniGame = CreateGame();
            AddDeck(miniGame.CurrentPlayer, "CS2_182", "CS2_182", "CS2_182");
            Minion miniEnemy = AddMinion(miniGame.CurrentOpponent, "CS2_182");
            int miniEnemyHealth = miniEnemy.Health;
            int miniHeroHealth = miniGame.CurrentOpponent.Hero.Health;
            PlayAtPosition(miniGame, AddHand(miniGame.CurrentPlayer, "TOY_501t"), 0);

            PlayNoTarget(miniGame, AddHand(miniGame.CurrentPlayer, "CS2_023"));
            PlayTargeted(miniGame, AddHand(miniGame.CurrentPlayer, "CS2_189"), miniEnemy);
            Assert.Equal(miniEnemyHealth - 3, miniEnemy.Health);
            Assert.Equal(miniHeroHealth, miniGame.CurrentOpponent.Hero.Health);

            PlayTargeted(miniGame, AddHand(miniGame.CurrentPlayer, "CS2_189"), miniEnemy);
            Assert.Equal(miniEnemyHealth - 4, miniEnemy.Health);
        }

        private static void AssertSparkbotBonus(Minion host, string id)
        {
            Assert.True(HasSparkbotBonus(host, id));
        }

        private static bool HasSparkbotBonus(Minion host, string id)
        {
            return id switch
            {
                "TTN_719t" => host.HasDivineShield,
                "TTN_719t1" => host.HasTaunt,
                "TTN_719t2" => host.IsRush,
                "TTN_719t3" => host.HasWindfury,
                "TTN_719t4" => host.Poisonous,
                "TTN_719t5" => host.CantBeTargetedBySpells,
                "TTN_719t6" => host[GameTag.REBORN] > 0,
                "TTN_719t7" => host.HasLifeSteal,
                _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
            };
        }

        private static Game CreateGame()
        {
            Game game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.MAGE,
                FillDecks = false,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player1.UsedMana = 0;
            game.Player2.BaseMana = 10;
            game.Player2.UsedMana = 0;
            ClearHand(game.Player1);
            ClearHand(game.Player2);
            ClearDeck(game.Player1);
            ClearDeck(game.Player2);
            return game;
        }

        private static IPlayable AddHand(Controller controller, string id)
            => Generic.DrawCard(controller, Cards.FromId(id));

        private static void AddDeck(Controller controller, params string[] ids)
        {
            foreach (string id in ids)
                Entity.FromCard(controller, Cards.FromId(id), zone: controller.DeckZone);
        }

        private static Minion AddMinion(Controller controller, string id)
            => Assert.IsType<Minion>(Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone));

        private static void PlayAtPosition(Game game, IPlayable card, int zonePosition)
        {
            PlayCardTask option = game.CurrentPlayer.Options().OfType<PlayCardTask>().Single(task =>
                ReferenceEquals(task.Source, card) && task.Target == null && task.ZonePosition == zonePosition);
            Assert.True(game.Process(option));
        }

        private static void PlayTargeted(Game game, IPlayable card, ICharacter target)
        {
            PlayerTask option = game.CurrentPlayer.Options().First(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(task.Source, card) && ReferenceEquals(task.Target, target));
            Assert.True(game.Process(option));
        }

        private static void PlayNoTarget(Game game, IPlayable card)
        {
            PlayerTask option = game.CurrentPlayer.Options().Single(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(task.Source, card) && task.Target == null);
            Assert.True(game.Process(option));
        }

        private static void EndTurn(Game game)
        {
            PlayerTask option = game.CurrentPlayer.Options().Single(task =>
                task.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(option));
        }

        private static void ClearHand(Controller controller)
        {
            foreach (IPlayable card in controller.HandZone.GetAll().ToList())
                controller.HandZone.Remove(card);
        }

        private static void ClearDeck(Controller controller)
        {
            while (controller.DeckZone.Count > 0)
                controller.DeckZone.Remove(controller.DeckZone[0]);
        }
    }
}
