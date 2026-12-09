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
    public sealed class BattlecryTest
    {
        private static Game CreateGame()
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

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static Minion OnBoard(Game game, bool friendly)
        {
            var player = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            return (Minion)Entity.FromCard(player, Cards.FromId("CS2_200"), zone: player.BoardZone);
        }

        private static Minion Play(Game game, IPlayable source, string id, int cost, int attack, int health, ICharacter target = null)
        {
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) && ReferenceEquals(o.Target, target));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion result = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(attack, result.AttackDamage);
            Assert.Equal(health, result.Health + result.Damage);
            return result;
        }

        private static void Draw(string id, int cost, int attack, int health, bool spellPower = false)
        {
            Game game = CreateGame();
            IPlayable source = InHand(game, id, cost);
            int hand = game.CurrentPlayer.HandZone.Count;
            int deck = game.CurrentPlayer.DeckZone.Count;
            int opponentHand = game.CurrentOpponent.HandZone.Count;
            int opponentDeck = game.CurrentOpponent.DeckZone.Count;
            Play(game, source, id, cost, attack, health);
            Assert.Equal(hand, game.CurrentPlayer.HandZone.Count);
            Assert.Equal(deck - 1, game.CurrentPlayer.DeckZone.Count);
            Assert.Equal(opponentHand, game.CurrentOpponent.HandZone.Count);
            Assert.Equal(opponentDeck, game.CurrentOpponent.DeckZone.Count);
            Assert.Equal(spellPower ? 1 : 0, game.CurrentPlayer.CurrentSpellPower);
        }

        private static void Target(string id, int cost, int attack, int health, int damage)
        {
            Game game = CreateGame();
            IPlayable source = InHand(game, id, cost);
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) && o.Target == null);
            Play(game, source, id, cost, attack, health, game.CurrentOpponent.Hero);
            Assert.Equal(30 - damage, game.CurrentOpponent.Hero.Health);
            Assert.Equal(30, game.CurrentPlayer.Hero.Health);
        }

        private static void SelfHero(string id, int cost, int attack, int health, int damage, int armor = 0)
        {
            Game game = CreateGame();
            IPlayable source = InHand(game, id, cost);
            Play(game, source, id, cost, attack, health);
            Assert.Equal(30 - damage, game.CurrentPlayer.Hero.Health);
            Assert.Equal(armor, game.CurrentPlayer.Hero.Armor);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
        }

        private static void SelfMinion(string id, int cost, int attack, int health, int damage)
        {
            Game game = CreateGame();
            Minion enemy = OnBoard(game, false);
            IPlayable source = InHand(game, id, cost);
            Minion played = Play(game, source, id, cost, attack, health);
            Assert.Equal(damage, played.Damage);
            Assert.Equal(health - damage, played.Health);
            Assert.Equal(0, enemy.Damage);
            Assert.Equal(30, game.CurrentPlayer.Hero.Health);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
        }

        private static void Area(string id, int cost, int attack, int health,
            int friendlyDamage, int enemyDamage, int friendlyHeroDamage, int enemyHeroDamage)
        {
            Game game = CreateGame();
            Minion friendly = OnBoard(game, true);
            Minion enemy = OnBoard(game, false);
            IPlayable source = InHand(game, id, cost);
            Minion played = Play(game, source, id, cost, attack, health);
            Assert.Equal(0, played.Damage);
            Assert.Equal(friendlyDamage, friendly.Damage);
            Assert.Equal(enemyDamage, enemy.Damage);
            Assert.Equal(30 - friendlyHeroDamage, game.CurrentPlayer.Hero.Health);
            Assert.Equal(30 - enemyHeroDamage, game.CurrentOpponent.Hero.Health);
        }

        [Fact] public void DRG_054() => Draw("DRG_054", 5, 5, 5);
        [Fact] public void VAN_CS2_147() => Draw("VAN_CS2_147", 4, 2, 4);
        [Fact] public void VAN_EX1_015() => Draw("VAN_EX1_015", 2, 1, 1);
        [Fact] public void VAN_EX1_284() => Draw("VAN_EX1_284", 5, 4, 4, spellPower: true);

        [Fact] public void BOT_308() => Target("BOT_308", 3, 2, 1, 2);
        [Fact] public void CFM_647() => Target("CFM_647", 2, 2, 1, 1);
        [Fact] public void UNG_084()
        {
            Target("UNG_084", 4, 3, 4, 3);
            Assert.True(Cards.FromId("UNG_084").IsRace(Race.ELEMENTAL));
            Assert.True(Cards.FromId("UNG_084").IsRace(Race.BEAST));
            Assert.False(Cards.FromId("UNG_084").IsRace(Race.MURLOC));
        }
        [Fact] public void VAN_CS2_141() => Target("VAN_CS2_141", 3, 2, 2, 1);
        [Fact] public void VAN_CS2_189() => Target("VAN_CS2_189", 1, 1, 1, 1);
        [Fact] public void CORE_CS2_189() => Target("CORE_CS2_189", 1, 1, 1, 1);
        [Fact] public void VAN_CS2_150() => Target("VAN_CS2_150", 5, 4, 2, 2);
        [Fact] public void CORE_CS2_042() => Target("CORE_CS2_042", 6, 6, 5, 4);
        [Fact] public void CORE_UNG_084()
        {
            Target("CORE_UNG_084", 4, 3, 4, 3);
            Assert.True(Cards.FromId("CORE_UNG_084").IsRace(Race.ELEMENTAL));
            Assert.True(Cards.FromId("CORE_UNG_084").IsRace(Race.BEAST));
            Assert.False(Cards.FromId("CORE_UNG_084").IsRace(Race.MURLOC));
        }
        [Fact] public void TSC_963() => Target("TSC_963", 1, 3, 1, 1);
        [Fact] public void VAN_CS2_042() => Target("VAN_CS2_042", 6, 6, 5, 3);

        [Fact] public void BOT_447() => SelfHero("BOT_447", 1, 1, 3, 5, armor: 5);
        [Fact] public void TRL_546() => SelfHero("TRL_546", 3, 3, 5, 5);
        [Fact] public void VAN_EX1_313() => SelfHero("VAN_EX1_313", 4, 5, 6, 5);
        [Fact] public void VAN_EX1_319() => SelfHero("VAN_EX1_319", 1, 3, 2, 3);
        [Fact] public void CORE_EX1_319() => SelfHero("CORE_EX1_319", 1, 3, 2, 3);
        [Fact] public void BAR_745() => SelfHero("BAR_745", 2, 2, 4, 3);
        [Fact] public void BAR_069() => SelfMinion("BAR_069", 4, 5, 10, 6);
        [Fact] public void BOT_448() => SelfMinion("BOT_448", 6, 5, 12, 6);
        [Fact] public void CORE_ULD_271() => SelfMinion("CORE_ULD_271", 2, 2, 6, 3);

        [Fact] public void TRL_526() => Area("TRL_526", 5, 3, 6, 1, 1, 0, 0);
        [Fact] public void UNG_803() => Area("UNG_803", 1, 2, 1, 0, 0, 1, 1);
        [Fact] public void VAN_CS2_064() => Area("VAN_CS2_064", 6, 6, 6, 1, 1, 1, 1);
        [Fact] public void CORE_OG_149() => Area("CORE_OG_149", 3, 3, 3, 1, 1, 0, 0);
        [Fact] public void CORE_UNG_848() => Area("CORE_UNG_848", 8, 4, 8, 2, 2, 0, 0);
        [Fact] public void BAR_750() => Area("BAR_750", 4, 2, 6, 0, 1, 0, 0);
    }
}
