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
    // Tests for cases where the effect should stay inactive for the 9 selected cards.
    // Each Fact proves the trigger does NOT fire on the neighboring event.
    public sealed class CardCS2120Test
    {
        private static Game CreateGame(CardClass playerClass = CardClass.SHAMAN,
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

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static Minion PlayMinion(Game game, string id, int cost, int atk, int health)
        {
            IPlayable source = InHand(game, id);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
        }

        private static Minion DamageMinionSelf(Game game, Minion m, int amount)
        {
            Minion source = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"));
            source.AttackDamage = amount;
            game.Player2.BoardZone.Add(source);
            m.TakeDamage(source, amount);
            return m;
        }

        private static void DamageHero(Game game, int amount)
        {
            game.Player1.Hero.TakeDamage(game.Player2.Hero, amount);
        }

        // BOT_218: no damage -> no Guard Bot summon.
        [Fact]
        public void BOT_218_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            PlayMinion(game, "BOT_218", 6, 2, 6);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(1, game.Player1.BoardZone.Count); // no token
        }

        // GIL_152: no damage -> no random-enemy damage.
        [Fact]
        public void GIL_152_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            PlayMinion(game, "GIL_152", 7, 3, 8);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"));
            game.Player2.BoardZone.Add(enemy);
            int enemyHealthBefore = enemy.Health;
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(enemyHealthBefore, enemy.Health); // no damage
            Assert.Equal(0, game.Player2.Hero.Damage);
        }

        // GVG_034: no damage -> no Spare Part.
        [Fact]
        public void GVG_034_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            PlayMinion(game, "GVG_034", 6, 7, 6);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);
            EndTurn(game);
            // turn-start draw adds exactly one card; no Spare Part is added (would be handBefore+2)
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
        }

        // ICC_218: no damage -> no discard.
        [Fact]
        public void ICC_218_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            PlayMinion(game, "ICC_218", 3, 3, 6);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);
            EndTurn(game);
            // turn-start draw adds exactly one card; no discard happened (would be handBefore)
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
        }

        // GVG_100: hero damage on the OPPONENT's turn must not buff.
        [Fact]
        public void GVG_100_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion m = PlayMinion(game, "GVG_100", 5, 4, 4);
            EndTurn(game); // opponent turn
            DamageHero(game, 1); // our hero takes damage on the opponent's turn
            Assert.Equal(4, m.AttackDamage); // no buff
            Assert.Equal(4, m.Health);
        }

        // DAL_548: opponent turn start does not grant spell damage.
        [Fact]
        public void DAL_548_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "DAL_548", 5, 2, 7);
            EndTurn(game); // opponent turn start
            Assert.Equal(0, game.Player1.CurrentSpellPower);
        }

        // OG_271: opponent turn start does not double attack.
        [Fact]
        public void OG_271_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "OG_271", 6, 2, 8);
            EndTurn(game); // opponent turn start
            Assert.Equal(2, m.AttackDamage); // not doubled
        }

        // LOOT_420: opponent turn start does not summon a demon from hand.
        [Fact]
        public void LOOT_420_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            IPlayable wpn = InHand(game, "LOOT_420");
            Assert.True(game.Process(PlayOption(game, wpn)));
            Generic.DrawCard(game.Player1, Cards.FromId("CS2_064"));
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game); // now it is the opponent's turn start; WE do not draw
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // no demon summoned, no draw for us
            Assert.Equal(0, game.Player1.BoardZone.Count(m => m.Card.IsRace(Race.DEMON)));
        }

        // TRL_516: opponent turn start does not destroy / grant armor.
        [Fact]
        public void TRL_516_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion m = PlayMinion(game, "TRL_516", 1, 0, 2);
            EndTurn(game); // opponent turn start
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "TRL_516"));
            Assert.Equal(0, game.Player1.Hero.Armor);
        }
    }
}