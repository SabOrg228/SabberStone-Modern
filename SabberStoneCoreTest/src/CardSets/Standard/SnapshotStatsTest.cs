// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // The loader applies stats from the current snapshot over the older embedded definitions.
    public sealed class SnapshotStatsTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR)
        {
            var game = new Game(new GameConfig
            {
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = CardClass.PRIEST,
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = TestUtils.VanillaDeck(),
                FillDecks = false,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static IPlayable Play(Game game, string id, int cost)
        {
            IPlayable source = Generic.DrawCard(game.CurrentPlayer, Cards.FromId(id));
            Assert.Equal(cost, source.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return source;
        }

        [Fact]
        public void EveryTableValueIsLoaded()
        {
            Dictionary<string, Dictionary<GameTag, int>> table = SnapshotStats.Get();
            Assert.Equal(361, table.Count);
            foreach (KeyValuePair<string, Dictionary<GameTag, int>> entry in table)
            {
                Card card = Cards.FromId(entry.Key);
                Assert.True(card != null, entry.Key);
                foreach (KeyValuePair<GameTag, int> tag in entry.Value)
                    Assert.True(tag.Value == card[tag.Key], $"{entry.Key} {tag.Key} {card[tag.Key]} != {tag.Value}");
                if (entry.Value.TryGetValue(GameTag.COST, out int cost))
                    Assert.Equal(cost, card.Cost);
                if (entry.Value.TryGetValue(GameTag.ATK, out int atk))
                    Assert.Equal(atk, card.ATK);
                if (entry.Value.TryGetValue(GameTag.HEALTH, out int health))
                    Assert.Equal(health, card.Health);
            }
        }

        [Fact]
        public void Minion_PlaysWithSnapshotCostAndStats()
        {
            // Stormwind Champion: 7-mana 7/7 in 251952 (build 38377: 6/6).
            Game game = CreateGame();
            var champion = (Minion)Play(game, "CS2_222", 7);
            Assert.Equal(7, champion.AttackDamage);
            Assert.Equal(7, champion.Health);
        }

        [Fact]
        public void Weapon_PlaysWithSnapshotCost()
        {
            // Fiery War Axe: 2-mana 3/2 in 251952 (build 38377: 3 mana).
            Game game = CreateGame();
            Play(game, "CS2_106", 2);
            Assert.Equal(3, game.CurrentPlayer.Hero.Weapon.AttackDamage);
            Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.Durability);
        }

        [Fact]
        public void Token_UsesSnapshotStats()
        {
            // Baine Bloodhoof (EX1_110t) is 5/5 in 251952 (build 38377: 4/5); Cairne itself is reworked.
            Game game = CreateGame();
            var cairne = (Minion)Play(game, "EX1_110", 6);
            cairne.TakeDamage(game.CurrentOpponent.Hero, 999);
            game.DeathProcessingAndAuraUpdate();
            Minion baine = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == "EX1_110t");
            Assert.Equal(5, baine.AttackDamage);
            Assert.Equal(5, baine.Health);
        }

        [Fact]
        public void ReworkedCards_KeepBuild38377()
        {
            Assert.Equal(3, Cards.FromId("VAN_EX1_085").Cost);
            Assert.Equal(5, Cards.FromId("VAN_EX1_165").Cost);
            Assert.Equal(4, Cards.FromId("VAN_EX1_165t1").ATK);
            Assert.Equal(CardType.MINION, Cards.FromId("VAN_EX1_323").Type);
            Assert.Equal(9, Cards.FromId("VAN_EX1_323").Cost);
        }
    }
}
