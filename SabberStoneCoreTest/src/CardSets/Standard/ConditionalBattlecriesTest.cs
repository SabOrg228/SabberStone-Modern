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
    /// acceptance tests for the conditional battlecry/deathrattle
    /// family: effects whose result depends on observable state (hero Health,
    /// hero Armor, board composition and count, a damaged minion, whose turn it is).
    ///
    /// Every test drives the public path only: Controller.Options() -> Game.Process()
    /// -> observable state. Task.Process / AddAll are never called directly.
    ///
    /// Each root carries both branches of its condition. A test that only ever
    /// asserted the buff branch would pass for an effect that always fires; the
    /// negative branch is what proves the condition actually gates the effect.
    /// </summary>
    public sealed class ConditionalBattlecriesTest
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

        /// <summary>
        /// Fixture minion printed with distinct stats so any buff is visible as a
        /// change over its own printed values.
        /// </summary>
        private static Minion Summon(Controller controller, int attack, int health)
        {
            Card card = Cards.FromId("CS2_200");
            var minion = (Minion)Entity.FromCard(controller, card, zone: controller.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            return minion;
        }

        private static Minion OnBoard(Game game, bool friendly, int attack, int health)
            => Summon(friendly ? game.Player1 : game.Player2, attack, health);

        private static PlayerTask Option(Game game, IPlayable source)
        {
            return game.Player1.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));
        }

        private static void Play(Game game, IPlayable source)
        {
            PlayerTask task = Option(game, source);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        private static Minion PlayMinion(Game game, string id, int cost, int attack, int health)
        {
            IPlayable source = InHand(game, id, cost);
            Play(game, source);
            return Assert.Single(game.Player1.BoardZone.GetAll(), m => m.Card.Id == id);
        }

        /// <summary>
        /// Resolves a real minion attack so a "damaged minion" or a deathrattle
        /// reads live engine state instead of a hand-assigned field.
        /// </summary>
        /// <remarks>
        /// Minions are summoned onto the board rather than played from hand, then
        /// the attacker's turn is advanced to and its IsExhausted cleared, because
        /// the engine only offers MINION_ATTACK tasks for a minion that is not
        /// exhausted on its controller's own turn. Damage is mutual and happens at
        /// once, which is why the attacker also takes the defender's Attack.
        /// </remarks>
        private static void AttackInto(Game game, Minion attacker, Minion defender)
        {
            attacker.IsExhausted = false;
            PlayerTask task = game.CurrentPlayer.Options().First(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, attacker) &&
                ReferenceEquals(option.Target, defender));
            Assert.True(game.Process(task));
        }

        /// <summary>
        /// A minion that can actually attack: summoned onto the board and advanced
        /// to its controller's turn, with exhaustion cleared.
        /// </summary>
        private static Minion ReadyAttacker(Game game, Controller controller, int attack, int health)
        {
            Minion minion = Summon(controller, attack, health);
            AdvanceToTurnOf(game, controller);
            minion.IsExhausted = false;
            return minion;
        }

        /// <summary>
        /// Kills a friendly minion during the CURRENT player's own turn, so a
        /// deathrattle sees a real death event instead of a hand-assigned field.
        /// </summary>
        /// <remarks>
        /// Uses the 3-damage spell (CS2_024) that the repo already reaches for in
        /// MultiKeywordMechanicsTest.Damage, because the Mage hero power only deals
        /// 1 and would leave a 3-Health minion alive. Casting it keeps the damage on
        /// the current player, so "is it my opponent's turn" is preserved.
        /// </remarks>
        private static void KillOnOwnTurn(Game game, ICharacter victim)
        {
            game.Player1.UsedMana = 0;
            IPlayable spell = Generic.DrawCard(game.Player1, Cards.FromId("CS2_024"));
            PlayerTask task = game.Player1.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, spell) &&
                ReferenceEquals(option.Target, victim));
            Assert.True(game.Process(task));
        }

        /// <summary>
        /// Advances from the current player to <paramref name="owner"/>'s turn by
        /// processing real END_TURN tasks, so exhaustion and turn counters are
        /// updated by the engine instead of being cleared by hand.
        /// </summary>
        private static void AdvanceToTurnOf(Game game, Controller owner)
        {
            int guard = 0;
            while (game.CurrentPlayer != owner)
            {
                PlayerTask endTurn = game.CurrentPlayer.Options().Single(task =>
                    task.PlayerTaskType == PlayerTaskType.END_TURN);
                Assert.True(game.Process(endTurn));
                Assert.True(++guard <= 4, "turn loop did not converge");
            }
        }

        /// <summary>
        /// Effective remaining Health of a character.
        /// </summary>
        /// <remarks>
        /// Character.Health is <c>BaseHealth - Damage</c>, i.e. it is ALREADY the
        /// remaining Health. Adding Damage again would silently return the printed
        /// value and make every damage assertion vacuous, so this stays a plain
        /// read of Health with a name that says what it means.
        /// </remarks>
        private static int EffectiveHealth(ICharacter character) => character.Health;

        // ---------------------------------------------------------------
        // conditional-battlecry-hero-state
        // ---------------------------------------------------------------

        [Fact]
        public void SW_071()
        {
            Game game = CreateGame();
            // Lion's Guard: "If you have 15 or less Health, gain +2/+4 and Taunt."
            // Hero.Health is BaseHealth - Damage, so assigning Health=15 leaves the
            // hero exactly at the threshold with Damage == 15.
            game.Player1.Hero.Health = 15;
            Assert.Equal(15, EffectiveHealth(game.Player1.Hero));

            Minion played = PlayMinion(game, "SW_071", 5, 4, 6);

            // 4/6 + 2/+4 => 6/10
            Assert.Equal(6, played.AttackDamage);
            Assert.Equal(10, EffectiveHealth(played));
            Assert.True(played.HasTaunt);
            // The battlecry does not touch the hero.
            Assert.Equal(15, EffectiveHealth(game.Player1.Hero));
        }

        [Fact]
        public void SW_071_AboveThresholdNoBuff()
        {
            Game game = CreateGame();
            // Hero at full Health is above the threshold, so the battlecry does nothing.
            Assert.Equal(30, EffectiveHealth(game.Player1.Hero));

            Minion played = PlayMinion(game, "SW_071", 5, 4, 6);

            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(6, EffectiveHealth(played));
            Assert.False(played.HasTaunt);
        }

        [Fact]
        public void MAW_028()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            // Mawsworn Bailiff: "If you have 4 or more Armor, gain +4/+4."
            game.Player1.Hero.Armor = 4;
            Assert.Equal(4, game.Player1.Hero.Armor);

            Minion played = PlayMinion(game, "MAW_028", 5, 4, 4);

            Assert.Equal(8, played.AttackDamage);
            Assert.Equal(8, EffectiveHealth(played));
            // Taunt is printed on the card, independent of the condition.
            Assert.True(played.HasTaunt);
        }

        [Fact]
        public void MAW_028_BelowArmorNoBuff()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            Assert.Equal(0, game.Player1.Hero.Armor);

            Minion played = PlayMinion(game, "MAW_028", 5, 4, 4);

            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(4, EffectiveHealth(played));
            Assert.True(played.HasTaunt);
        }

        // ---------------------------------------------------------------
        // conditional-battlecry-board-state
        // ---------------------------------------------------------------

        [Fact]
        public void ETC_035()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            // Drum Soloist: "If you control no other minions, gain +2/+2 and Rush."
            // The friendly board holds nothing but the starting state, so the source
            // minion itself must not be counted as an "other" minion.
            Assert.Empty(game.Player1.BoardZone);

            Minion played = PlayMinion(game, "ETC_035", 5, 5, 5);

            Assert.Equal(7, played.AttackDamage);
            Assert.Equal(7, EffectiveHealth(played));
            Assert.Equal(1, played[GameTag.RUSH]);
        }

        [Fact]
        public void ETC_035_WithOtherMinionsNoBuff()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            Minion other = OnBoard(game, true, 1, 3);
            Assert.Single(game.Player1.BoardZone);

            Minion played = PlayMinion(game, "ETC_035", 5, 5, 5);

            Assert.Equal(5, played.AttackDamage);
            Assert.Equal(5, EffectiveHealth(played));
            Assert.Equal(0, played[GameTag.RUSH]);
            // The bystander is untouched by this battlecry.
            Assert.Equal(1, other.AttackDamage);
            Assert.Equal(3, EffectiveHealth(other));
        }

        [Fact]
        public void ETC_034()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            // Opera Soloist: "If you control no other minions, deal 3 damage to all
            // enemy minions."
            Minion first = OnBoard(game, false, 1, 4);
            Minion second = OnBoard(game, false, 2, 5);
            Minion third = OnBoard(game, false, 3, 3);
            Assert.Empty(game.Player1.BoardZone);

            PlayMinion(game, "ETC_034", 5, 4, 6);

            // Remaining Health after 3 damage: the 1/4 keeps 1, the 2/5 keeps 2, and
            // the 3/3 takes exactly its remaining Health and dies.
            Assert.Equal(1, first.Health);
            Assert.Equal(3, first.Damage);
            Assert.Equal(2, second.Health);
            Assert.Equal(3, second.Damage);
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, third));
            Assert.Contains(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, first));
            Assert.Contains(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, second));
            // The 3/3 died, so its board entity is gone; assert on the reference only.
            Assert.Equal(3, third.Damage);
        }

        [Fact]
        public void ETC_034_WithOtherMinionsNoDamage()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            Minion friendly = OnBoard(game, true, 1, 3);
            Minion enemy = OnBoard(game, false, 2, 5);

            PlayMinion(game, "ETC_034", 5, 4, 6);

            // Nothing is damaged on either board: the condition gated the effect.
            Assert.Equal(5, EffectiveHealth(enemy));
            Assert.Equal(3, EffectiveHealth(friendly));
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void AV_125()
        {
            Game game = CreateGame();
            // Tower Sergeant: "If you control at least 2 other minions, gain +2/+2."
            OnBoard(game, true, 1, 1);
            OnBoard(game, true, 1, 1);
            Assert.Equal(2, game.Player1.BoardZone.Count);

            Minion played = PlayMinion(game, "AV_125", 4, 4, 4);

            Assert.Equal(6, played.AttackDamage);
            Assert.Equal(6, EffectiveHealth(played));
        }

        [Fact]
        public void AV_125_WithOneOtherMinionNoBuff()
        {
            Game game = CreateGame();
            OnBoard(game, true, 1, 1);
            Assert.Single(game.Player1.BoardZone);

            Minion played = PlayMinion(game, "AV_125", 4, 4, 4);

            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(4, EffectiveHealth(played));
        }

        [Fact]
        public void TTN_080()
        {
            Game game = CreateGame(CardClass.HUNTER);
            // Fable Stablehand: "If you control a minion with 4 or more Attack,
            // gain +2/+2."
            OnBoard(game, true, 4, 4);
            Assert.Single(game.Player1.BoardZone);

            Minion played = PlayMinion(game, "TTN_080", 3, 3, 3);

            Assert.Equal(5, played.AttackDamage);
            Assert.Equal(5, EffectiveHealth(played));
            // Rush is printed on the card, independent of the condition.
            Assert.Equal(1, played[GameTag.RUSH]);
        }

        [Fact]
        public void TTN_080_WithWeakBoardNoBuff()
        {
            Game game = CreateGame(CardClass.HUNTER);
            // A 3/3 is below the threshold, so the condition is false.
            OnBoard(game, true, 3, 3);
            Assert.Single(game.Player1.BoardZone);

            Minion played = PlayMinion(game, "TTN_080", 3, 3, 3);

            Assert.Equal(3, played.AttackDamage);
            Assert.Equal(3, EffectiveHealth(played));
        }

        [Fact]
        public void BT_140()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            // Bonechewer Raider: "If there is a damaged minion, gain +1/+1 and Rush."
            // Player 2 attacks Player 1's 4/3 with a 1/1 on Player 2's own turn. The
            // 4/3 survives with 3 Health and 1 Damage; the 1/1 dies, which proves the
            // damage really resolved through combat rather than being assigned.
            Minion victim = OnBoard(game, true, 4, 3);
            Minion attacker = ReadyAttacker(game, game.Player2, 1, 1);
            AttackInto(game, attacker, victim);

            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, attacker));
            // The victim is a 4/3: 3 base Health minus 1 damage = 2 remaining Health,
            // with the damage tracked separately as Damage 1.
            Assert.Equal(2, victim.Health);
            Assert.Equal(1, victim.Damage);

            // Back to Player 1's turn to play the Raider.
            AdvanceToTurnOf(game, game.Player1);
            Minion played = PlayMinion(game, "BT_140", 3, 3, 3);

            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(4, EffectiveHealth(played));
            Assert.Equal(1, played[GameTag.RUSH]);
        }

        [Fact]
        public void BT_140_WithUndamagedBoardNoBuff()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            OnBoard(game, true, 2, 2);
            OnBoard(game, false, 3, 3);
            // Nothing on either board is damaged.
            Assert.All(game.Player1.BoardZone.GetAll().Concat(game.Player2.BoardZone.GetAll()),
                minion => Assert.Equal(0, minion.Damage));

            Minion played = PlayMinion(game, "BT_140", 3, 3, 3);

            Assert.Equal(3, played.AttackDamage);
            Assert.Equal(3, EffectiveHealth(played));
            Assert.Equal(0, played[GameTag.RUSH]);
        }

        // ---------------------------------------------------------------
        // conditional-deathrattle-turn-state
        // ---------------------------------------------------------------

        [Fact]
        public void RLK_113()
        {
            Game game = CreateGame();
            // Brittleskin Zombie: "Deathrattle: If it's your opponent's turn,
            // deal 3 damage to them."
            Minion played = PlayMinion(game, "RLK_113", 3, 4, 3);
            int zombie = game.Player2.Hero.Health;

            AdvanceToTurnOf(game, game.Player2);

            // Player 2 owns the turn now and kills the zombie through the public path.
            Minion killer = ReadyAttacker(game, game.Player2, 5, 5);
            AttackInto(game, killer, played);

            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => ReferenceEquals(m, played));
            // "them" is the non-owning controller, which is now Player 2.
            Assert.Equal(zombie - 3, game.Player2.Hero.Health);
            Assert.Equal(30, game.Player1.Hero.Health);
        }

        [Fact]
        public void RLK_113_OnOwnTurnNoDamage()
        {
            Game game = CreateGame();
            Minion played = PlayMinion(game, "RLK_113", 3, 4, 3);

            // Kill it while Player 1 still holds the turn. The condition is
            // evaluated at death time and reads the current player, so the
            // "opponent's turn" branch must not fire.
            KillOnOwnTurn(game, played);

            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => ReferenceEquals(m, played));
            Assert.Equal(30, game.Player1.Hero.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
        }
    }
}