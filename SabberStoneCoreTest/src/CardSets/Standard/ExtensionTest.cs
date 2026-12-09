// SPDX-License-Identifier: AGPL-3.0-or-later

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
    public sealed class ExtensionTest
    {
        private static Game Start()
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.PRIEST,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static Minion Fixture(Game game, bool friendly, int damage = 0)
        {
            var player = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            var minion = (Minion)Entity.FromCard(player, Cards.FromId("CS2_181"), zone: player.BoardZone);
            minion.Damage = damage;
            return minion;
        }

        private static Minion Play(Game game, string id, int cost, int attack, int health)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            IPlayable source = Generic.DrawCard(game.CurrentPlayer, card);
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) && o.Target == null);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion played = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(attack, played.AttackDamage);
            Assert.Equal(health, played.Health + played.Damage);
            return played;
        }

        [Fact]
        public void CORE_LOOT_013()
        {
            Game game = Start();
            Minion played = Play(game, "CORE_LOOT_013", 2, 2, 4);
            Assert.True(played.HasTaunt);
            Assert.Equal(28, game.CurrentPlayer.Hero.Health);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void VAN_CS2_181()
        {
            Game game = Start();
            Minion other = Fixture(game, false);
            Minion played = Play(game, "VAN_CS2_181", 3, 4, 7);
            Assert.Equal(4, played.Damage);
            Assert.Equal(3, played.Health);
            Assert.Equal(0, other.Damage);
            Assert.Equal(30, game.CurrentPlayer.Hero.Health);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void VAN_EX1_050()
        {
            Game game = Start();
            int ownHand = game.CurrentPlayer.HandZone.Count;
            int ownDeck = game.CurrentPlayer.DeckZone.Count;
            int enemyHand = game.CurrentOpponent.HandZone.Count;
            int enemyDeck = game.CurrentOpponent.DeckZone.Count;
            Play(game, "VAN_EX1_050", 3, 2, 2);
            Assert.Equal(ownHand + 2, game.CurrentPlayer.HandZone.Count);
            Assert.Equal(ownDeck - 2, game.CurrentPlayer.DeckZone.Count);
            Assert.Equal(enemyHand + 2, game.CurrentOpponent.HandZone.Count);
            Assert.Equal(enemyDeck - 2, game.CurrentOpponent.DeckZone.Count);
        }

        [Fact]
        public void VAN_EX1_593()
        {
            Game game = Start();
            Play(game, "VAN_EX1_593", 5, 4, 4);
            Assert.Equal(30, game.CurrentPlayer.Hero.Health);
            Assert.Equal(27, game.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void WON_062()
        {
            Game game = Start();
            Minion own = Fixture(game, true);
            Minion enemy = Fixture(game, false);
            Play(game, "WON_062", 1, 3, 1);
            Assert.Equal(27, game.CurrentPlayer.Hero.Health);
            Assert.Equal(27, game.CurrentOpponent.Hero.Health);
            Assert.Equal(0, own.Damage);
            Assert.Equal(0, enemy.Damage);
        }

        [Fact]
        public void WON_073()
        {
            Game game = Start();
            Minion own = Fixture(game, true);
            Minion undamaged = Fixture(game, false);
            Minion damaged = Fixture(game, false, damage: 1);
            Play(game, "WON_073", 4, 4, 3);
            Assert.Equal(0, own.Damage);
            Assert.Equal(2, undamaged.Damage);
            Assert.Equal(1, damaged.Damage);
            Assert.Equal(30, game.CurrentPlayer.Hero.Health);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void DMF_066()
        {
            Game game = Start();
            Minion own = Fixture(game, true);
            Minion enemy = Fixture(game, false);
            Play(game, "DMF_066", 4, 3, 4);
            Assert.Equal(26, game.CurrentPlayer.Hero.Health);
            Assert.Equal(26, game.CurrentOpponent.Hero.Health);
            Assert.Equal(0, own.Damage);
            Assert.Equal(0, enemy.Damage);
        }

        [Fact]
        public void RLK_104()
        {
            Game game = Start();
            Minion own = Fixture(game, true);
            Minion enemy = Fixture(game, false);
            Minion played = Play(game, "RLK_104", 4, 2, 2);
            Assert.Equal(0, played.Damage);
            Assert.Equal(2, own.Damage);
            Assert.Equal(2, enemy.Damage);
            Assert.Equal(30, game.CurrentPlayer.Hero.Health);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
        }
    }
}
