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
    // Tests for cases where the effect should stay inactive for the 12 selected TRIGGER_VISUAL
    // roots. Each Fact proves the trigger does NOT fire on the neighboring event
    // (the other side of the boundary). These are NOT cards covered by the behavior tests: they are
    public sealed class RiverCrocoliskTest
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

        private static Minion DamageSelf(Game game, Minion m, int amount)
        {
            Minion source = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"));
            source.AttackDamage = amount;
            game.Player2.BoardZone.Add(source);
            m.TakeDamage(source, amount);
            return m;
        }

        // CFM_654: opponent's end turn must NOT heal our hero. Our own end-turn
        // trigger heals once (positive, proven in TriggerTest); the negative side
        // is that the opponent's turn and the opponent's end-turn add no extra heal.
        [Fact]
        public void CFM_654_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 3;
            PlayMinion(game, "CFM_654", 2, 2, 3);
            EndTurn(game); // our end-turn trigger fires: 3 -> 2 (positive, proven elsewhere)
            Assert.Equal(2, game.Player1.Hero.Damage);
            // Opponent's turn + their end-turn: no additional heal.
            EndTurn(game);
            Assert.Equal(2, game.Player1.Hero.Damage); // still 2, not 1
        }

        // TRL_057: opponent's end turn must NOT damage our enemy hero extra.
        [Fact]
        public void TRL_057_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame();
            PlayMinion(game, "TRL_057", 2, 0, 2);
            EndTurn(game); // our end-turn trigger fires: 0 -> 2 (positive, proven elsewhere)
            Assert.Equal(2, game.Player2.Hero.Damage);
            // Opponent's turn + their end-turn: no extra damage.
            EndTurn(game);
            Assert.Equal(2, game.Player2.Hero.Damage); // still 2, not 4
        }

        // UNG_201: opponent's end turn must NOT summon an extra Murloc.
        [Fact]
        public void UNG_201_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame();
            PlayMinion(game, "UNG_201", 2, 0, 3);
            EndTurn(game); // our end-turn trigger fires: 1 -> 2 (positive, proven elsewhere)
            Assert.Equal(2, game.Player1.BoardZone.Count);
            // Opponent's turn + their end-turn: no extra summon.
            EndTurn(game);
            Assert.Equal(2, game.Player1.BoardZone.Count); // still 2, not 3
        }

        // TRL_508: opponent turn start does not heal our minion.
        [Fact]
        public void TRL_508_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "TRL_508", 4, 3, 5);
            m.Damage = 3;
            EndTurn(game); // opponent turn starts: no heal on their turn start
            Assert.Equal(2, m.Health);
        }

        // LOOT_134: opponent turn start does not set our attack.
        [Fact]
        public void LOOT_134_Does_Not_Trigger_On_Opponent_Turn()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "LOOT_134", 3, 0, 4);
            EndTurn(game); // opponent turn start
            Assert.Equal(0, m.AttackDamage);
        }

        // BRM_006: no Imp is summoned when the minion does not take damage.
        [Fact]
        public void BRM_006_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame();
            PlayMinion(game, "BRM_006", 3, 2, 4);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            // play a friendly minion: AFTER_SUMMON on self? no. Just end turn - no damage.
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(1, game.Player1.BoardZone.Count);
        }

        // ICC_031: no +2 attack without damage.
        [Fact]
        public void ICC_031_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "ICC_031", 4, 3, 4);
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(3, m.AttackDamage);
        }

        // UNG_087: no hero damage without minion damage.
        [Fact]
        public void UNG_087_Does_Not_Trigger_Without_Damage()
        {
            Game game = CreateGame();
            PlayMinion(game, "UNG_087", 5, 8, 8);
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.Damage);
        }

        // GVG_067: OWN spell must not buff Stonesplinter Trogg.
        [Fact]
        public void GVG_067_Does_Not_Trigger_On_Own_Spell()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            Minion m = PlayMinion(game, "GVG_067", 2, 2, 3);
            IPlayable spell = InHand(game, "CS2_029");
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));
            Assert.Equal(2, m.AttackDamage); // no buff from own spell
        }

        // CFM_060: OPPONENT spell must not buff Red Mana Wyrm.
        [Fact]
        public void CFM_060_Does_Not_Trigger_On_Enemy_Spell()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            Minion m = PlayMinion(game, "CFM_060", 5, 2, 6);
            EndTurn(game);
            IPlayable spell = InHand(game, "CS2_029");
            Assert.True(game.Process(PlayOption(game, spell, game.Player1.Hero)));
            Assert.Equal(2, m.AttackDamage); // no buff from enemy spell
        }

        // OG_113: playing OG_113 itself (self-summon) must not buff it.
        [Fact]
        public void OG_113_Does_Not_Trigger_On_Self_Play()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "OG_113", 3, 1, 5);
            Assert.Equal(1, m.AttackDamage); // no +1 for its own summon
        }

        // TRL_507: MINION attack (not hero) must not summon a Pirate.
        [Fact]
        public void TRL_507_Does_Not_Trigger_On_Minion_Attack()
        {
            Game game = CreateGame();
            PlayMinion(game, "TRL_507", 2, 2, 2);
            Minion attacker = PlayMinion(game, "CS2_182", 4, 4, 5);
            Minion defender = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"));
            game.Player2.BoardZone.Add(defender);
            defender.IsExhausted = true;
            // newly summoned attacker cannot attack this turn; pass two turns
            EndTurn(game);
            EndTurn(game);
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, attacker) &&
                ReferenceEquals(o.Target, defender));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.Equal(0, game.Player1.BoardZone.Count(m => m.Card.Id == "TRL_507t"));
        }
    }
}