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
    /// acceptance tests for the history/counters family: three
    /// collectible TGT roots that read or write the engine's per-turn counters
    /// and power-modifying state.
    ///
    /// Every test drives the public path only: Controller.Options() -> a legal
    /// action -> Game.Process() -> observable zone state and stats. Task.Process
    /// and the CardsGen AddAll tables are never called directly, so no assertion
    /// can be satisfied by an isolated effect helper.
    ///
    /// Engine facts measured before this file was frozen (the contract the
    /// assertions rest on, not guesses):
    ///
    ///   1. Hero powers can be used at most once per turn; the old registered
    ///      test FallenHero_AT_003 passes full turns between hero power uses.
    ///   2. ChangeEntityBlock re-seats the board slot onto a NEW entity object
    ///      when the card type changes (spell -> minion for Polymorph: Boar),
    ///      so the acceptance reads the slot from the BoardZone after the play,
    ///      never the pre-transform object reference.
    ///   3. Health is BaseHealth - Damage, so damage dealt is observed as a
    ///      Health drop, per 's measured contract.
    /// </summary>
    public sealed class HistoryCountersTest
    {
        private static Game CreateGame()
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.MAGE,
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
            IPlayable p = Generic.DrawCard(game.Player1, card);
            Assert.NotNull(p);
            return p;
        }

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable p = InHand(game, id, cost);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.Minion(game.Player1, p)),
                $"minion {id} should be playable");
            return (Minion)p;
        }

        /// <summary>Uses hero power on the enemy hero exactly once this turn.</summary>
        private static void HeroPowerEnemy(Game game)
        {
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player1, game.Player2.Hero)),
                "hero power should be usable");
        }

        // ------------------------------------------------------------------
        // AT_003 Fallen Hero — hero power damage counter
        // ------------------------------------------------------------------

        [Fact]
        public void AT_003_FallenHero_HeroPowerPlusOne()
        {
            Game game = CreateGame();

            // Baseline turn 1: hero power deals 1.
            int before = game.Player2.Hero.Health;
            HeroPowerEnemy(game);
            Assert.Equal(before - 1, game.Player2.Hero.Health);

            // Pass both turns so the hero power is usable again.
            game.Process(EndTurnTask.Any(game.Player1));
            game.Process(EndTurnTask.Any(game.Player2));

            // Fallen Hero 3/2 on the friendly board.
            Minion fallen = PlayMinion(game, "AT_003", 2);
            Assert.Equal("AT_003", fallen.Card.Id);

            // Next turn: hero power deals 2 while the aura is up.
            int withFallen = game.Player2.Hero.Health;
            HeroPowerEnemy(game);
            Assert.Equal(withFallen - 2, game.Player2.Hero.Health);
        }

        [Fact]
        public void AT_003_FallenHero_AuraEndsOnDeath()
        {
            Game game = CreateGame();
            Minion fallen = PlayMinion(game, "AT_003", 2);

            // Opponent pings the 3/2 twice across two of their turns: 1 + 1 = 2
            // damage kills it.
            for (int i = 0; i < 2; i++)
            {
                game.Process(EndTurnTask.Any(game.Player1));
                game.Player2.UsedMana = 0;
                Assert.True(game.Process(HeroPowerTask.Any(game.Player2, fallen)),
                    "opponent hero power should hit the Fallen Hero");
                game.Process(EndTurnTask.Any(game.Player2));
            }
            Assert.True(fallen.Health <= 0 || fallen.ToBeDestroyed,
                "Fallen Hero should be dead after two pings");

            // The aura is gone: now the friendly hero power deals 1 again.
            int hp = game.Player2.Hero.Health;
            HeroPowerEnemy(game);
            Assert.Equal(hp - 1, game.Player2.Hero.Health);
        }

        // ------------------------------------------------------------------
        // AT_004 Arcane Blast — double spell damage bonus
        // ------------------------------------------------------------------

        [Fact]
        public void AT_004_ArcaneBlast_WorksWithoutSpellDamage()
        {
            Game game = CreateGame();
            // Ironbark Protector 8/8 on the friendly board.
            Minion target = PlayMinion(game, "CS2_232", 8);
            Assert.Equal(8, target.Health);

            game.Player1.UsedMana = 0;
            IPlayable blast = InHand(game, "AT_004", 1);
            Assert.True(game.Process(PlayCardTask.SpellTarget(game.Player1, blast, target)));
            Assert.Equal(6, target.Health);
        }

        [Fact]
        public void AT_004_ArcaneBlast_DoubleSpellDamage()
        {
            Game game = CreateGame();
            Minion target = PlayMinion(game, "CS2_232", 8);
            // Dalaran Mage 1/4 with +1 Spell Damage, on a fresh mana pool.
            Minion mage = PlayMinion(game, "EX1_582", 3);
            Assert.Equal(1, game.Player1.CurrentSpellPower);

            game.Player1.UsedMana = 0;
            IPlayable blast = InHand(game, "AT_004", 1);
            Assert.True(game.Process(PlayCardTask.SpellTarget(game.Player1, blast, target)));
            // 2 base + 2 * 1 spell power = 4.
            Assert.Equal(4, target.Health);
            Assert.True(mage.Health > 0);
        }

        // ------------------------------------------------------------------
        // AT_005 Polymorph: Boar — transform to token
        // ------------------------------------------------------------------

        [Fact]
        public void AT_005_PolymorphBoar_TransformsToBoar()
        {
            Game game = CreateGame();
            Minion target = PlayMinion(game, "CS2_232", 8);
            int slot = target.ZonePosition;

            game.Player1.UsedMana = 0;
            IPlayable poly = InHand(game, "AT_005", 3);
            Assert.True(game.Process(PlayCardTask.SpellTarget(game.Player1, poly, target)));

            Minion boar = game.Player1.BoardZone[slot] as Minion;
            Assert.NotNull(boar);
            Assert.Equal("AT_005t", boar.Card.Id);
            Assert.Equal(4, boar.AttackDamage);
            Assert.Equal(2, boar.Health);
            Assert.Equal(1, boar[GameTag.CHARGE]);
        }

        [Fact]
        public void AT_005_PolymorphBoar_OriginalMinionIsGone()
        {
            Game game = CreateGame();
            Minion target = PlayMinion(game, "CS2_232", 8);

            game.Player1.UsedMana = 0;
            IPlayable poly = InHand(game, "AT_005", 3);
            Assert.True(game.Process(PlayCardTask.SpellTarget(game.Player1, poly, target)));

            // The transform re-seats the slot onto AT_005t and removes the old
            // identity; no entity on the friendly board may still be an
            // Ironbark Protector.
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "CS2_232");
            Assert.Single(game.Player1.BoardZone.GetAll());
        }
    }
}