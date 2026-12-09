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
    // Tests collectible minions whose base registrations rely on native keyword behavior.
    public sealed class MetadataOnlyTest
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

        private static void EndTurn(Game game)
        {
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
        }

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static Minion OnBoardMinion(Game game, bool friendly, string id)
        {
            var player = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            var entity = (Minion)Entity.FromCard(player, Cards.FromId(id), zone: player.BoardZone);
            entity.IsExhausted = true;
            return entity;
        }

        private static Minion PlayChecked(Game game, IPlayable source, string id,
            int cost, int atk, int health, CardClass playerClass = CardClass.NEUTRAL)
        {
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion result = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, result.AttackDamage);
            Assert.Equal(health, result.Health);
            return result;
        }

        private static void ProveVanilla(string id, int cost, int atk, int health,
            CardClass playerClass = CardClass.NEUTRAL)
        {
            Game game = CreateGame(playerClass == CardClass.NEUTRAL ? CardClass.MAGE : playerClass);
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health, playerClass);
            Assert.Equal(0, played[GameTag.TAUNT]);
            Assert.Equal(0, played[GameTag.CHARGE]);
            Assert.Equal(0, played[GameTag.DIVINE_SHIELD]);
            Assert.Equal(0, played[GameTag.STEALTH]);
            Assert.Equal(0, played[GameTag.WINDFURY]);
            Assert.Equal(0, played[GameTag.POISONOUS]);
        }

        private static void ProveFreeze(string id, int cost, int atk, int health,
            CardClass playerClass = CardClass.NEUTRAL)
        {
            Game game = CreateGame(playerClass == CardClass.NEUTRAL ? CardClass.MAGE : playerClass);
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health, playerClass);
            Assert.Equal(1, played[GameTag.FREEZE]);
            Minion frozenMinion = OnBoardMinion(game, false, "CS2_120");
            EndTurn(game); // enemy turn: their minion is exhausted and cannot attack yet
            EndTurn(game); // back to us: our freeze minion can attack
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, frozenMinion));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.True(frozenMinion.IsFrozen, $"{id} must freeze the damaged enemy minion");
        }

        private static void ProveTauntAndFreeze(string id, int cost, int atk, int health,
            CardClass playerClass = CardClass.NEUTRAL)
        {
            Game game = CreateGame(playerClass == CardClass.NEUTRAL ? CardClass.MAGE : playerClass);
            Minion taunt = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health, playerClass);
            Assert.Equal(1, taunt[GameTag.TAUNT]);
            Assert.Equal(1, taunt[GameTag.FREEZE]);
            OnBoardMinion(game, true, "CS2_120");
            Minion boar = OnBoardMinion(game, false, "CS2_171");
            EndTurn(game);
            var attacks = game.CurrentPlayer.Options().Where(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK).ToList();
            Assert.NotEmpty(attacks);
            Assert.All(attacks, o => Assert.True(ReferenceEquals(o.Target, taunt)));
            Assert.True(game.Process(attacks.First(o => ReferenceEquals(o.Source, boar))));
            Assert.Equal(1, taunt.Damage);
            Assert.True(boar.IsFrozen, $"{id} freezes a damaged attacker only when the attacker survives damage");
        }

        [Fact]
        public void AT_020()
        {
            ProveVanilla("AT_020", 7, 6, 8, CardClass.WARLOCK);
        }

        [Fact]
        public void AT_092()
        {
            ProveVanilla("AT_092", 3, 5, 2);
        }

        [Fact]
        public void AT_101()
        {
            ProveVanilla("AT_101", 5, 5, 6);
        }

        [Fact]
        public void AT_102()
        {
            ProveVanilla("AT_102", 7, 5, 9);
        }

        [Fact]
        public void BOT_309()
        {
            ProveVanilla("BOT_309", 2, 1, 5);
        }

        [Fact]
        public void CS2_118()
        {
            ProveVanilla("CS2_118", 3, 5, 1);
        }

        [Fact]
        public void CS2_119()
        {
            ProveVanilla("CS2_119", 4, 2, 7);
        }

        [Fact]
        public void CS2_120()
        {
            ProveVanilla("CS2_120", 2, 2, 3);
        }

        [Fact]
        public void CS2_168()
        {
            ProveVanilla("CS2_168", 1, 2, 1);
        }

        [Fact]
        public void CS2_172()
        {
            ProveVanilla("CS2_172", 2, 3, 2);
        }

        [Fact]
        public void CS2_186()
        {
            ProveVanilla("CS2_186", 7, 7, 7);
        }

        [Fact]
        public void CS2_201()
        {
            ProveVanilla("CS2_201", 7, 9, 5);
        }

        [Fact]
        public void DAL_092()
        {
            ProveVanilla("DAL_092", 2, 2, 3);
        }

        [Fact]
        public void GIL_681()
        {
            ProveVanilla("GIL_681", 3, 3, 4);
        }

        [Fact]
        public void GVG_044()
        {
            ProveVanilla("GVG_044", 3, 3, 4);
        }

        [Fact]
        public void GVG_064()
        {
            ProveVanilla("GVG_064", 2, 3, 2);
        }

        [Fact]
        public void GVG_070()
        {
            ProveVanilla("GVG_070", 5, 7, 4);
        }

        [Fact]
        public void GVG_071()
        {
            ProveVanilla("GVG_071", 4, 5, 4);
        }

        [Fact]
        public void ICC_023()
        {
            ProveVanilla("ICC_023", 0, 1, 1);
        }

        [Fact]
        public void KAR_300()
        {
            ProveVanilla("KAR_300", 1, 2, 2, CardClass.DRUID);
        }

        [Fact]
        public void LOOT_258()
        {
            ProveVanilla("LOOT_258", 1, 1, 3);
        }

        [Fact]
        public void OG_141()
        {
            ProveVanilla("OG_141", 10, 10, 10);
        }

        [Fact]
        public void OG_142()
        {
            ProveVanilla("OG_142", 8, 6, 10);
        }

        [Fact]
        public void OG_248()
        {
            ProveVanilla("OG_248", 3, 1, 5);
        }

        [Fact]
        public void OG_325()
        {
            ProveVanilla("OG_325", 3, 2, 5, CardClass.HUNTER);
        }

        [Fact]
        public void OG_326()
        {
            ProveVanilla("OG_326", 2, 4, 1);
        }

        [Fact]
        public void UNG_806()
        {
            ProveVanilla("UNG_806", 10, 7, 14);
        }

        [Fact]
        public void CS2_033()
        {
            ProveFreeze("CS2_033", 4, 3, 6, CardClass.MAGE);
        }

        [Fact]
        public void GVG_002()
        {
            ProveFreeze("GVG_002", 2, 2, 3, CardClass.MAGE);
        }

        [Fact]
        public void ICC_088()
        {
            ProveTauntAndFreeze("ICC_088", 5, 2, 7, CardClass.SHAMAN);
        }

    }
}
