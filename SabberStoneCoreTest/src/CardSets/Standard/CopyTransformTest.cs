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
    /// acceptance tests for the copy/transform family: a card
    /// that produces a second entity out of an existing one.
    ///
    /// Every test drives the public path only: Controller.Options() -> a legal
    /// action -> Game.Process() -> observable zone state and stats. Task.Process
    /// and the CardsGen AddAll tables are never called directly, so no assertion
    /// can be satisfied by an isolated effect helper.
    ///
    /// Two engine facts were measured before this file was frozen (they are the
    /// contract the assertions rest on, not guesses):
    ///
    ///   1. Character.Health is BaseHealth - Damage, and Damage is a separate
    ///      counter. Assigning minion.Health = N rewrites BaseHealth and leaves
    ///      Damage at 0; to make a minion "damaged" the test must set
    ///      Damage, because REQ_DAMAGED_TARGET reads Damage > 0.
    ///
    ///   2. SummonCopyTask(EntityType.SOURCE) builds the copy from the source's
    ///      native tags, so the copy carries the printed keywords of the card it
    ///      was copied from (Rush, Stealth, Taunt) rather than a bare body.
    ///      Measured on the already-registered TIME_605 Epoch Stalker: both the
    ///      played minion and its copy reported rush=1 and identical stats.
    ///
    /// Each root carries the branch that proves the gate actually gates: for the
    /// two conditional/combo roots the negative half asserts that the copy is
    /// NOT produced, so a power that fired unconditionally would fail.
    /// </summary>
    public sealed class CopyTransformTest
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
        /// Places a minion directly on a board with distinct printed-looking stats
        /// so a copied or transformed entity is recognizable by its numbers.
        /// </summary>
        private static Minion OnBoard(Controller controller, int attack, int health,
            string cardId = "CS2_200")
        {
            Card card = Cards.FromId(cardId);
            Assert.NotNull(card);
            var minion = (Minion)Entity.FromCard(controller, card, zone: controller.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            return minion;
        }

        private static PlayerTask Option(Game game, IPlayable source)
            => game.Player1.Options().First(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));

        private static void Play(Game game, IPlayable source)
        {
            PlayerTask task = Option(game, source);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        /// <summary>Remaining Health; Health is already BaseHealth - Damage.</summary>
        private static int EffectiveHealth(ICharacter character) => character.Health;

        /// <summary>
        /// Every friendly minion that is the given card, in board order. Identity is
        /// by Card.Id plus the entity's own Id, never by object reference, because a
        /// transform REPLACES the entity data of the source object in place.
        /// </summary>
        private static Minion[] Copies(Game game, string cardId)
            => game.Player1.BoardZone.GetAll().Where(m => m.Card.Id == cardId).ToArray();

        /// <summary>
        /// Plays one card so COMBO_ACTIVE flips for the rest of the turn, which is
        /// the engine's own definition of "you already played something".
        /// </summary>
        private static void PlaySomethingElse(Game game)
        {
            Assert.False(game.Player1.IsComboActive);
            // CS2_196 Razorfen Hunter: a plain 3-mana battlecry minion with no
            // target and no copy of its own, so the board state it leaves behind
            // cannot be mistaken for a Troubled Double copy.
            IPlayable fodder = InHand(game, "CS2_196", 3);
            Play(game, fodder);
            Assert.True(game.Player1.IsComboActive);
        }

        // ---------------------------------------------------------------
        // group 1: unconditional self-copy battlecry
        // ---------------------------------------------------------------

        /// <summary>
        /// SCH_133 Wolpertinger (Hunter 1, 1/1): "Battlecry: Summon a copy of this."
        /// </summary>
        [Fact]
        public void SCH_133()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.MAGE);
            Assert.Empty(game.Player1.BoardZone);

            IPlayable source = InHand(game, "SCH_133", 1);
            Play(game, source);

            Minion[] pair = Copies(game, "SCH_133");
            Assert.Equal(2, pair.Length);
            foreach (Minion minion in pair)
            {
                Assert.Equal(1, minion.AttackDamage);
                Assert.Equal(1, minion.BaseHealth);
                Assert.Equal(1, EffectiveHealth(minion));
            }
            // Two distinct entities, not one object listed twice.
            Assert.NotEqual(pair[0].Id, pair[1].Id);
            // The played minion is exhausted; its copy is a fresh summon and is
            // also exhausted on the turn it lands (it has no Rush or Charge).
            Assert.True(pair.All(m => m.IsExhausted));
        }

        /// <summary>
        /// TSC_960 Twin-fin Fin Twin (3, 2/1, Rush): the printed Rush must reach the
        /// copy as well, because the copy is built from the source's native tags.
        /// </summary>
        [Fact]
        public void TSC_960()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
            Assert.Empty(game.Player1.BoardZone);

            IPlayable source = InHand(game, "TSC_960", 3);
            Play(game, source);

            Minion[] pair = Copies(game, "TSC_960");
            Assert.Equal(2, pair.Length);
            foreach (Minion minion in pair)
            {
                Assert.Equal(2, minion.AttackDamage);
                Assert.Equal(1, minion.BaseHealth);
                Assert.Equal(1, EffectiveHealth(minion));
                Assert.Equal(1, minion[GameTag.RUSH]);
                // Rush clears exhaustion, so neither entity is frozen this turn.
                Assert.False(minion.IsExhausted);
            }
            Assert.NotEqual(pair[0].Id, pair[1].Id);
        }

        // ---------------------------------------------------------------
        // group 2: gated self-copy — condition and combo
        // ---------------------------------------------------------------

        /// <summary>
        /// BAR_846 Mor'shan Elite (Warrior 5, 4/4, Taunt): "Battlecry: If your hero
        /// attacked this turn, summon a copy of this." The gate reads per-turn state
        /// the engine tracks on its own, so the hero must really attack first.
        /// </summary>
        [Fact]
        public void BAR_846()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
            HeroAttackThisTurn(game);

            IPlayable source = InHand(game, "BAR_846", 5);
            Play(game, source);

            Minion[] pair = Copies(game, "BAR_846");
            Assert.Equal(2, pair.Length);
            foreach (Minion minion in pair)
            {
                Assert.Equal(4, minion.AttackDamage);
                Assert.Equal(4, minion.BaseHealth);
                Assert.True(minion.HasTaunt);
            }
            Assert.NotEqual(pair[0].Id, pair[1].Id);
        }

        /// <summary>
        /// BAR_846 negative branch: no hero attack this turn means no copy. Without
        /// this half an always-fires power would pass.
        /// </summary>
        [Fact]
        public void BAR_846_HeroDidNotAttackNoCopy()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
            Assert.Equal(0, game.Player1.Hero.NumAttacksThisTurn);

            IPlayable source = InHand(game, "BAR_846", 5);
            Play(game, source);

            Minion played = Assert.Single(Copies(game, "BAR_846"));
            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(4, played.BaseHealth);
            Assert.True(played.HasTaunt);
        }

        /// <summary>
        /// Drive the hero through a real attack so NumAttacksThisTurn is set by the
        /// engine rather than assigned by the test. Goes through Options() and
        /// Game.Process so the assertion covers the same public path as the play.
        ///
        /// Two preconditions are the engine's own, measured before this file was
        /// frozen: a hero is only offered HERO_ATTACK when it has attack damage
        /// (a weaponless Warrior hero has 0, so Options() offers nothing), and only
        /// when the opponent has something to hit.
        /// </summary>
        private static void HeroAttackThisTurn(Game game)
        {
            Hero attacker = game.Player1.Hero;
            Assert.Equal(0, attacker.NumAttacksThisTurn);

            OnBoard(game.Player2, 1, 10);
            // A hero with no weapon has no attack damage, so the engine offers no
            // HERO_ATTACK even though the target is there. Pin that precondition so
            // the next line is not silently passing for the wrong reason.
            Assert.Equal(0, attacker.AttackDamage);
            Assert.DoesNotContain(game.Player1.Options(),
                o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK);

            attacker.AttackDamage = 2;
            // The engine offers one HERO_ATTACK per valid target, so the option
            // must be picked by its target rather than by type alone.
            PlayerTask attack = game.Player1.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
                ReferenceEquals(option.Target, game.Player2.Hero));
            Assert.True(game.Process(attack));
            Assert.Equal(1, attacker.NumAttacksThisTurn);
        }

        /// <summary>
        /// TIME_710 Troubled Double (Rogue 4, 3/3, Stealth, Combo): "Combo: Summon a
        /// copy of this." Playing it as the FIRST card of the turn leaves
        /// COMBO_ACTIVE false, so no copy may be produced.
        /// </summary>
        [Fact]
        public void TIME_710_WithoutComboNoCopy()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.MAGE);
            Assert.False(game.Player1.IsComboActive);
            Assert.Empty(game.Player1.BoardZone);

            IPlayable source = InHand(game, "TIME_710", 4);
            Play(game, source);

            Minion played = Assert.Single(Copies(game, "TIME_710"));
            Assert.Equal(3, played.AttackDamage);
            Assert.Equal(3, played.BaseHealth);
            Assert.True(played.HasStealth);
        }

        /// <summary>
        /// TIME_710 positive branch: another card first, then the Combo fires and
        /// the copy inherits the printed Stealth.
        /// </summary>
        [Fact]
        public void TIME_710()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.MAGE);
            Assert.Empty(game.Player1.BoardZone);

            PlaySomethingElse(game);

            IPlayable source = InHand(game, "TIME_710", 4);
            Play(game, source);

            Minion[] pair = Copies(game, "TIME_710");
            Assert.Equal(2, pair.Length);
            foreach (Minion minion in pair)
            {
                Assert.Equal(3, minion.AttackDamage);
                Assert.Equal(3, minion.BaseHealth);
                Assert.True(minion.HasStealth);
            }
            Assert.NotEqual(pair[0].Id, pair[1].Id);
        }

        // ---------------------------------------------------------------
        // group 3: transform into a copy of a chosen damaged minion
        // ---------------------------------------------------------------

        /// <summary>
        /// YOG_501 Battleworn Faceless (Warrior 2, 2/2): "Battlecry: Transform into a
        /// copy of a damaged minion." The source entity keeps its board slot and
        /// takes the target's stats; the target itself is untouched.
        /// </summary>
        [Fact]
        public void YOG_501()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
            Minion victim = OnBoard(game.Player2, 6, 7);
            // REQ_DAMAGED_TARGET reads Damage > 0, and Health = BaseHealth - Damage,
            // so 3 damage leaves 4 remaining Health on a 6/7 body.
            victim.Damage = 3;
            Assert.Equal(3, victim.Damage);
            Assert.Equal(4, EffectiveHealth(victim));

            IPlayable source = InHand(game, "YOG_501", 2);
            PlayerTask task = game.Player1.Options().First(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source) &&
                ReferenceEquals(option.Target, victim));
            Assert.True(game.Process(task));

            Minion transformed = Assert.Single(game.Player1.BoardZone.GetAll());
            Assert.Equal("CS2_200", transformed.Card.Id);
            Assert.Equal(6, transformed.AttackDamage);
            Assert.Equal(7, transformed.BaseHealth);
            Assert.Equal(4, EffectiveHealth(transformed));

            // The enemy target is unchanged: the transform replaced the PLAYER's
            // entity data, it did not consume the opponent's minion.
            Assert.Equal(6, victim.AttackDamage);
            Assert.Equal(7, victim.BaseHealth);
            Assert.Equal(4, EffectiveHealth(victim));
            Assert.Contains(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, victim));
            Assert.Single(game.Player2.BoardZone.GetAll());
        }

        /// <summary>
        /// YOG_501 negative branch: with no damaged minion anywhere the battlecry
        /// has no legal target, so Options() must not offer the card at all.
        /// </summary>
        [Fact]
        public void YOG_501_NoDamagedMinionIsNotPlayable()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
            OnBoard(game.Player2, 6, 7);   // healthy enemy minion
            Assert.Empty(game.Player1.BoardZone);

            IPlayable source = InHand(game, "YOG_501", 2);
            Assert.DoesNotContain(game.Player1.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));
        }
    }
}