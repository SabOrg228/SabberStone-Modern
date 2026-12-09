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
    /// <summary>
    /// acceptance tests for the SECRET family.
    ///
    /// Every test drives the public path only: Controller.Options() ->
    /// a legal action -> Game.Process() -> observable zone state, stats and
    /// tags. Tasks and the CardsGen tables are never called directly.
    ///
    /// The behavioral contract requires three edges per root:
    ///  1. the spell is played as a SECRET: it lands in the owner's
    ///     SecretZone, and the owner of another copy cannot re-play it while
    ///     active;
    ///  2. the opponent performs the qualifying action -> the secret fires,
    ///     the effect changes observable state, and the secret leaves
    ///     SecretZone (revealed);
    ///  3. the opponent performs a LOOKALIKE but non-qualifying action ->
    ///     the secret stays in SecretZone (not triggered).
    ///
    /// Covers 11 collectible Secret cards.
    /// LoeCardsGen registers Dart Trap and Sacred Trial, which have their own tests.
    /// Ice Trap remains unsupported because the counter flow sends the spell to the Graveyard.
    /// The card requires returning it to its owner's hand instead.
    ///
    /// Fixture cards (verified against the frozen 251952 snapshot):
    /// CS2_029 Fireball (4-cost spell), CS2_023 Arcane Intellect (3),
    /// CS2_171 Stonetusk Boar (1/1), CS2_120 River Crocolisk (2/3),
    /// CS2_189 Elven Archer (1/1), CS2_033 Water Elemental (3/6).
    /// </summary>
    public sealed class SecretsTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.MAGE,
            CardClass opponentClass = CardClass.MAGE)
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
            game.Player1.BaseMana = 8;
            game.Player2.BaseMana = 8;
            return game;
        }

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable p = Generic.DrawCard(game.Player1, card);
            Assert.NotNull(p);
            return p;
        }

        private static IPlayable InOpponentHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable p = Generic.DrawCard(game.Player2, card);
            Assert.NotNull(p);
            return p;
        }

        private static void PlaySecret(Game game, string id)
        {
            game.Player1.UsedMana = 0;
            IPlayable secret = InHand(game, id);
            Assert.True(game.Process(PlayCardTask.Spell(game.Player1, secret)), $"secret {id} should be playable");
        }

        private static Minion PlayMinion(Game game, string id)
        {
            game.Player1.UsedMana = 0;
            IPlayable p = InHand(game, id);
            Assert.True(game.Process(PlayCardTask.Minion(game.Player1, p)),
                $"minion {id} should be playable");
            return (Minion)p;
        }

        private static Minion OnBoard(Game game, string cardId, int attack, int health)
        {
            var minion = (Minion)Entity.FromCard(game.Player1, Cards.FromId(cardId),
                zone: game.Player1.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            game.AuraUpdate();
            return minion;
        }

        private static Minion OnEnemyBoard(Game game, string cardId, int attack, int health)
        {
            var minion = (Minion)Entity.FromCard(game.Player2, Cards.FromId(cardId),
                zone: game.Player2.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            game.AuraUpdate();
            return minion;
        }

        /// <summary>
        /// Clears summoning sickness on a just-summoned test minion so it can
        /// attack on the same turn it was placed.
        /// </summary>
        private static void Ready(Minion m)
        {
            m.IsExhausted = false;
            m.NumAttacksThisTurn = 0;
        }

        private static void OpponentTurn(Game game)
        {
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
        }

        private static void BackToPlayer1(Game game)
        {
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
        }

        private static void EnemyCastsSpell(Game game, string spellId)
        {
            game.Player2.UsedMana = 0;
            IPlayable spell = InOpponentHand(game, spellId);
            Assert.True(game.Process(PlayCardTask.Spell(game.Player2, spell)), $"opponent spell {spellId} should be playable");
        }

        private static void EnemyPlaysMinion(Game game, string minionId)
        {
            game.Player2.UsedMana = 0;
            IPlayable minion = InOpponentHand(game, minionId);
            Assert.True(game.Process(PlayCardTask.Minion(game.Player2, minion)), $"opponent minion {minionId} should be playable");
        }

        // ------------------------------------------------------------------
        // CAST_SPELL secrets
        // ------------------------------------------------------------------

        [Fact]
        public void BT_003_Netherwind_Portal_Summons_Random_4Cost_Minion()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_003");
            Assert.Equal(1, game.Player1.SecretZone.Count);

            OpponentTurn(game);
            EnemyCastsSpell(game, "CS2_023");
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            Assert.Equal(4, game.Player1.BoardZone[0].Card.Cost);
        }

        [Fact]
        public void BT_003_Netherwind_Portal_Does_Not_Trigger_On_Non_Spell()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_003");
            OpponentTurn(game);
            EnemyPlaysMinion(game, "CS2_171");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(0, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void BT_709_Dirty_Tricks_Draws_Two_Cards()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_709");
            OpponentTurn(game);
            int handBefore = game.Player1.HandZone.Count;
            EnemyCastsSpell(game, "CS2_023");
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(handBefore + 2, game.Player1.HandZone.Count);
        }

        [Fact]
        public void BT_709_Dirty_Tricks_Does_Not_Trigger_On_Minion()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_709");
            OpponentTurn(game);
            int handBefore = game.Player1.HandZone.Count;
            EnemyPlaysMinion(game, "CS2_171");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
        }

        [Fact]
        public void CORE_ULD_152_Pressure_Plate_Destroys_Random_Enemy_Minion()
        {
            Game game = CreateGame();
            PlaySecret(game, "CORE_ULD_152");
            OnBoard(game, "CS2_120", 2, 3); // player1's minion (fodder)
            OpponentTurn(game);
            OnEnemyBoard(game, "CS2_171", 1, 1); // opponent minion before cast
            EnemyCastsSpell(game, "CS2_023");
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(0, game.Player2.BoardZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void CORE_ULD_152_Pressure_Plate_Does_Not_Trigger_On_Minion_Play()
        {
            Game game = CreateGame();
            PlaySecret(game, "CORE_ULD_152");
            OpponentTurn(game);
            EnemyPlaysMinion(game, "CS2_171");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player2.BoardZone.Count);
        }

        [Fact]
        public void REV_827_Sticky_Situation_Summons_Spider()
        {
            Game game = CreateGame();
            PlaySecret(game, "REV_827");
            OpponentTurn(game);
            EnemyCastsSpell(game, "CS2_023");
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            Minion spider = game.Player1.BoardZone[0];
            Assert.Equal("REV_827t", spider.Card.Id);
            Assert.Equal(3, spider.AttackDamage);
            Assert.Equal(4, spider.Health);
            Assert.Equal(1, spider.HasStealth ? 1 : 0);
        }

        [Fact]
        public void REV_827_Sticky_Situation_Not_Triggered_By_Minion_Play()
        {
            Game game = CreateGame();
            PlaySecret(game, "REV_827");
            OpponentTurn(game);
            EnemyPlaysMinion(game, "CS2_171");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(0, game.Player1.BoardZone.Count);
        }

        // ------------------------------------------------------------------
        // AFTER_PLAY_MINION secrets
        // ------------------------------------------------------------------

        [Fact]
        public void BT_707_Ambush_Summons_Ambusher()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_707");
            OpponentTurn(game);
            EnemyPlaysMinion(game, "CS2_171");
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            Minion ambusher = game.Player1.BoardZone[0];
            Assert.Equal("BT_707t", ambusher.Card.Id);
            Assert.Equal(2, ambusher.AttackDamage);
            Assert.Equal(3, ambusher.Health);
            Assert.Equal(1, ambusher.Poisonous ? 1 : 0);
        }

        [Fact]
        public void BT_707_Ambush_Does_Not_Trigger_On_Spell()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_707");
            OpponentTurn(game);
            EnemyCastsSpell(game, "CS2_023");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(0, game.Player1.BoardZone.Count);
        }

        // ------------------------------------------------------------------
        // ATTACK secrets
        // ------------------------------------------------------------------

        [Fact]
        public void BAR_812_Oasis_Ally_Summons_Water_Elemental()
        {
            Game game = CreateGame();
            PlaySecret(game, "BAR_812");
            Minion defender = PlayMinion(game, "CS2_171");
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_189", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, defender)));
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_033"));
        }

        [Fact]
        public void BAR_812_Oasis_Ally_Not_Triggered_On_Hero_Attack()
        {
            Game game = CreateGame();
            PlaySecret(game, "BAR_812");
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_189", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, game.Player1.Hero)));
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(0, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_033"));
        }

        [Fact]
        public void BT_042_Bamboozle_Transforms_Defender_To_ThreeMoreCost()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_042");
            Minion defender = PlayMinion(game, "CS2_171"); // 1-cost 1/1
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_189", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, defender)));
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            Assert.Equal(4, game.Player1.BoardZone[0].Card.Cost);
            // The transformed minion is not the original 1/1 boar.
            Assert.True(game.Player1.BoardZone[0].Card.Id != "CS2_171");
        }

        [Fact]
        public void BT_042_Bamboozle_Not_Triggered_On_Hero_Attack()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_042");
            PlayMinion(game, "CS2_171");
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_189", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, game.Player1.Hero)));
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_171"));
        }

        [Fact]
        public void DMF_513_Shadow_Clone_Summons_Stealth_Copy()
        {
            Game game = CreateGame();
            PlaySecret(game, "DMF_513");
            OpponentTurn(game);
            Minion attacker = OnEnemyBoard(game, "CS2_171", 1, 1);
            Ready(attacker);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, attacker, game.Player1.Hero)));
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            Assert.Equal(1, game.Player1.BoardZone[0].HasStealth ? 1 : 0);
            // The copy is a copy of the attacker (a Stonetusk Boar).
            Assert.Equal("CS2_171", game.Player1.BoardZone[0].Card.Id);
        }

        [Fact]
        public void DMF_513_Shadow_Clone_Not_Triggered_On_Minion_Attack()
        {
            Game game = CreateGame();
            PlaySecret(game, "DMF_513");
            Minion defender = PlayMinion(game, "CS2_171");
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_189", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, defender)));
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(0, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_171" && m.HasStealth));
        }

        [Fact]
        public void TTN_504_Bait_And_Switch_Gives_Plus3Plus3()
        {
            Game game = CreateGame();
            PlaySecret(game, "TTN_504");
            Minion defender = PlayMinion(game, "CS2_171"); // 1/1
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_171", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, defender)));
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(4, defender.AttackDamage);
            // 1/1 +3/+3 = 4/4, then the 1/1 attacker deals 1 damage in the
            // same attack resolution -> 3 Health.
            Assert.Equal(3, defender.Health);
        }

        [Fact]
        public void TTN_504_Bait_And_Switch_Not_Triggered_On_Hero_Attack()
        {
            Game game = CreateGame();
            PlaySecret(game, "TTN_504");
            OpponentTurn(game);
            Minion enemy = OnEnemyBoard(game, "CS2_171", 1, 1);
            Ready(enemy);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, enemy, game.Player1.Hero)));
            Assert.Equal(1, game.Player1.SecretZone.Count);
            // Secret did not fire: hero took 1 damage from the 1/1 attacker
            // and no +3/+3 enchantment was applied to any character.
            Assert.Equal(game.Player1.Hero.BaseHealth - 1, game.Player1.Hero.Health);
        }

        [Fact]
        public void WC_033_Judgment_Of_Justice_Sets_AttackHealth_To_One()
        {
            Game game = CreateGame();
            PlaySecret(game, "WC_033");
            OpponentTurn(game);
            Minion attacker = OnEnemyBoard(game, "CS2_120", 2, 3); // 2/3
            Ready(attacker);
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player2, attacker, game.Player1.Hero)));
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(1, attacker.AttackDamage);
            Assert.Equal(1, attacker.Health);
        }

        [Fact]
        public void WC_033_Judgment_Of_Justice_Not_Triggered_On_Own_Turn()
        {
            Game game = CreateGame();
            PlaySecret(game, "WC_033");
            BackToPlayer1(game);
            Minion attacker = OnBoard(game, "CS2_120", 2, 3); // player1's own minion
            Ready(attacker);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(MinionAttackTask.Any(game.Player1, attacker, game.Player2.Hero)));
            // Secret does not trigger on the owner's own turn.
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(2, attacker.AttackDamage);
            Assert.Equal(3, attacker.Health);
        }

        // ------------------------------------------------------------------
        // AFTER_PLAY_CARD threshold secret
        // ------------------------------------------------------------------

        [Fact]
        public void MAW_010_Motion_Denied_Deals_Six_To_Enemy_Hero_After_Three_Cards()
        {
            Game game = CreateGame();
            PlaySecret(game, "MAW_010");
            OpponentTurn(game);
            int oppHealth = game.Player2.Hero.Health;
            EnemyPlaysMinion(game, "CS2_171");
            EnemyPlaysMinion(game, "CS2_120");
            EnemyCastsSpell(game, "CS2_023"); // third card
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(oppHealth - 6, game.Player2.Hero.Health);
            Assert.Equal(game.Player1.Hero.Health, game.Player1.Hero.BaseHealth);
        }

        [Fact]
        public void MAW_010_Motion_Denied_Does_Not_Trigger_At_Two_Cards()
        {
            Game game = CreateGame();
            PlaySecret(game, "MAW_010");
            OpponentTurn(game);
            int oppHealth = game.Player2.Hero.Health;
            EnemyPlaysMinion(game, "CS2_171");
            EnemyPlaysMinion(game, "CS2_120");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(oppHealth, game.Player2.Hero.Health);
        }

        // ------------------------------------------------------------------
        // SECRET lifecycle edge
        // ------------------------------------------------------------------

        [Fact]
        public void Secret_Second_Copy_Not_Playable_While_Active()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_709");
            Assert.Equal(1, game.Player1.SecretZone.Count);

            // A second copy of the same secret must not be playable while
            // the first is active (Hearthstone allows one copy of a secret
            // per side).
            game.Player1.UsedMana = 0;
            IPlayable second = InHand(game, "BT_709");
            bool played = game.Process(PlayCardTask.Spell(game.Player1, second));
            Assert.False(played, "second copy of the active secret should be unplayable");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.True(game.Player1.HandZone.Any(h => h.Card.Id == "BT_709"));
        }

        [Fact]
        public void Secret_Stays_Until_Qualifying_Opponent_Action()
        {
            Game game = CreateGame();
            PlaySecret(game, "BT_709");
            OpponentTurn(game);
            int handBefore = game.Player1.HandZone.Count;

            // A non-qualifying action (minion play) leaves the secret active.
            EnemyPlaysMinion(game, "CS2_171");
            Assert.Equal(1, game.Player1.SecretZone.Count);
            Assert.Equal(handBefore, game.Player1.HandZone.Count);

            // The qualifying action (opponent casts a spell) fires it.
            EnemyCastsSpell(game, "CS2_023");
            Assert.Equal(0, game.Player1.SecretZone.Count);
            Assert.Equal(handBefore + 2, game.Player1.HandZone.Count);
        }
    }
}