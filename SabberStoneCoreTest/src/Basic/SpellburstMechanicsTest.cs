// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using CardPlayTestHelper = SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.Basic
{
    public sealed class SpellburstMechanicsTest
    {
        [Fact]
        public void SpellburstPrimitive_OneShot_ConsumesTrigger()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion initiate = PlayRoot(game, "SCH_231", controller);

            Assert.Equal(1, initiate.AttackDamage);
            Assert.Equal(1, initiate[GameTag.SPELLBURST]);

            // First spell: triggers spellburst (+2 attack) and consumes it
            CastArcaneIntellect(game, controller);
            Assert.Equal(3, initiate.AttackDamage);
            Assert.Equal(0, initiate[GameTag.SPELLBURST]);

            // Second spell: does not trigger again
            CastArcaneIntellect(game, controller);
            Assert.Equal(3, initiate.AttackDamage);
            Assert.Equal(0, initiate[GameTag.SPELLBURST]);
        }

        [Fact]
        public void Spellburst_DoesNotTriggerOnOpponentSpell()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion initiate = PlayRoot(game, "SCH_231", controller);

            // Opponent casts a spell
            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            CastArcaneIntellect(game, game.CurrentPlayer);
            Assert.Equal(1, initiate.AttackDamage);
            Assert.Equal(1, initiate[GameTag.SPELLBURST]);
        }

        [Fact]
        public void Spellburst_SilenceRemovesTrigger()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion initiate = PlayRoot(game, "SCH_231", controller);

            initiate.Silence();
            Assert.True(initiate.IsSilenced);

            CastArcaneIntellect(game, controller);
            Assert.Equal(1, initiate.AttackDamage);
        }

        [Fact]
        public void Spellburst_ClonePreservesIndependentState()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion original = PlayRoot(game, "SCH_231", controller);

            Game clone = game.Clone(resetRandomSeed: false);
            Minion cloned = Assert.IsType<Minion>(clone.IdEntityDic[original.Id]);

            Assert.NotSame(original, cloned);
            CastArcaneIntellect(game, game.CurrentPlayer);
            Assert.Equal(3, original.AttackDamage);
            Assert.Equal(1, cloned.AttackDamage);

            CastArcaneIntellect(clone, clone.CurrentPlayer);
            Assert.Equal(3, cloned.AttackDamage);
        }

        [Fact]
        public void GroupA_OverzealousHealer_SilencesSelfAndDeathrattleHealsEnemyHero()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            controller.Opponent.Hero.Health = 20;

            Minion healer = PlayRoot(game, "GDB_454", controller);
            Assert.Equal(3, healer.AttackDamage);
            Assert.Equal(3, healer.Health);
            Assert.Equal(1, healer[GameTag.SPELLBURST]);

            // Spellburst triggers silence on self
            CastArcaneIntellect(game, controller);
            Assert.Equal(0, healer[GameTag.SPELLBURST]);
            Assert.True(healer.IsSilenced);

            // Killed after silence -> Deathrattle does NOT trigger!
            healer.Kill();
            Assert.Equal(20, controller.Opponent.Hero.Health);
        }

        [Fact]
        public void GroupA_GlacierRacer_DamagesOnlyFrozenEnemies()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion racer = PlayRoot(game, "YOP_020", controller);

            Minion frozenMinion = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5
            Minion normalMinion = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5
            frozenMinion.IsFrozen = true;

            CastArcaneIntellect(game, controller);

            Assert.Equal(2, frozenMinion.Health); // 5 - 3 = 2
            Assert.Equal(5, normalMinion.Health); // unharmed
            Assert.Equal(0, racer[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GroupA_EredarSkulker_ComboAndSpellburstBuff()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;

            // First card to activate combo
            CastArcaneIntellect(game, controller);

            // Play Eredar Skulker with combo active -> +2 Attack & Stealth
            Minion skulker = PlayRoot(game, "GDB_870", controller);
            Assert.Equal(3, skulker.AttackDamage); // 1 + 2 = 3
            Assert.True(skulker.HasStealth);

            // Spellburst triggers -> +2 Attack & Stealth
            CastArcaneIntellect(game, controller);
            Assert.Equal(5, skulker.AttackDamage); // 3 + 2 = 5
            Assert.True(skulker.HasStealth);
            Assert.Equal(0, skulker[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GroupA_SpeakerGidra_BuffsStatsEqualToSpellCost()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion gidra = PlayRoot(game, "SCH_182", controller);
            Assert.Equal(1, gidra.AttackDamage);
            Assert.Equal(4, gidra.Health);

            // Cast Arcane Intellect (cost 3)
            CastSpellWithCost(game, controller, "CS2_023", 3);
            Assert.Equal(4, gidra.AttackDamage); // 1 + 3 = 4
            Assert.Equal(7, gidra.Health);       // 4 + 3 = 7
            Assert.Equal(0, gidra[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GroupA_EtherealOracle_DrawsSpells()
        {
            Game game = CardPlayTestHelper.NewGame();
            Controller controller = game.CurrentPlayer;
            List<IPlayable> deck = CardPlayTestHelper.Deck(controller, "CS2_029", "CS2_182", "CS2_024");
            var oracle = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "GDB_310"));
            Assert.Equal(1, oracle[GameTag.SPELLPOWER]);

            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Equal(new[] { deck[0].Id, deck[2].Id },
                controller.HandZone.Select(card => card.Id).OrderBy(id => id));
            Assert.Same(deck[1], Assert.Single(controller.DeckZone));
            Assert.Equal(0, oracle[GameTag.SPELLBURST]);

            IPlayable nextSpell = CardPlayTestHelper.Deck(controller, "CS2_023").Single();
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Same(nextSpell, Assert.Single(controller.DeckZone));
            Assert.Equal(2, controller.HandZone.Count);
        }

        [Fact]
        public void GroupA_UrzulRager_AttacksRandomEnemyMinion()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            controller.Hero.Damage = 10;

            Minion rager = PlayRoot(game, "GDB_330", controller);
            Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5 Boulderfist is 6/7, 4/5 is Yeti

            CastArcaneIntellect(game, controller);
            // Rager (5 atk, Lifesteal) attacked enemy minion (5 dmg to enemy, 4 dmg to rager)
            Assert.True(enemy.Health < 5 || enemy.Zone.Type == Zone.GRAVEYARD);
            Assert.Equal(25, controller.Hero.Health); // Healed 5 from lifesteal: 20 + 5 = 25
            Assert.Equal(0, rager[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GroupB_HostileInvader_TripleTriggerDealsDamageToAllOtherMinions()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion ally = AddBoardMinion(controller, "CS2_182"); // 4/5
            Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5

            // Battlecry deals 2 to all other minions
            Minion invader = PlayRoot(game, "GDB_226", controller);
            Assert.Equal(3, ally.Health);
            Assert.Equal(3, enemy.Health);

            // Spellburst deals 2 to all other minions
            CastArcaneIntellect(game, controller);
            Assert.Equal(1, ally.Health);
            Assert.Equal(1, enemy.Health);
            Assert.Equal(0, invader[GameTag.SPELLBURST]);

            // Deathrattle deals 2 to all other minions
            invader.Kill();
            Assert.Equal(Zone.GRAVEYARD, ally.Zone.Type);
            Assert.Equal(Zone.GRAVEYARD, enemy.Zone.Type);
        }

        [Fact]
        public void GroupB_StarscaleConstellar_DoublesAttack()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion constellar = PlayRoot(game, "GDB_860", controller);
            Assert.Equal(4, constellar.AttackDamage);

            CastArcaneIntellect(game, controller);
            Assert.Equal(8, constellar.AttackDamage); // 4 * 2 = 8
            Assert.Equal(0, constellar[GameTag.SPELLBURST]);

            // Second spell does not double again
            CastArcaneIntellect(game, controller);
            Assert.Equal(8, constellar.AttackDamage);
        }

        [Fact]
        public void GroupB_ArkwingPilot_SummonsArkwingPilotAndEndOfTurnDamage()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            controller.Opponent.Hero.Health = 30;

            Minion pilot = PlayRoot(game, "GDB_134", controller);

            // Spellburst summons another Arkwing Pilot
            CastArcaneIntellect(game, controller);
            Assert.Equal(2, controller.BoardZone.Count(m => m.Card.Id == "GDB_134"));
            Assert.Equal(0, pilot[GameTag.SPELLBURST]);

            // End of turn -> deals 3 damage to random enemy (2 pilots = 6 damage)
            game.Process(EndTurnTask.Any(controller));
            Assert.Equal(24, controller.Opponent.Hero.Health);
        }

        [Fact]
        public void GroupB_LightfusedManasaber_GainsDivineShield()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion saber = PlayRoot(game, "GDB_322", controller);
            Assert.False(saber.HasDivineShield);

            CastArcaneIntellect(game, controller);
            Assert.True(saber.HasDivineShield);
            Assert.Equal(0, saber[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GroupB_StarGrazer_GainsHeroAttackAndArmor()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion grazer = PlayRoot(game, "GDB_855", controller);
            Assert.Equal(0, controller.Hero.Armor);
            Assert.Equal(0, controller.Hero.AttackDamage);

            CastArcaneIntellect(game, controller);
            Assert.Equal(8, controller.Hero.Armor);
            Assert.Equal(8, controller.Hero.AttackDamage);
            Assert.Equal(0, grazer[GameTag.SPELLBURST]);
        }

        [Theory]
        [InlineData("GDB_104")]
        [InlineData("GDB_106")]
        [InlineData("GDB_116")]
        [InlineData("GDB_127")]
        [InlineData("GDB_143")]
        [InlineData("GDB_311")]
        [InlineData("GDB_434")]
        [InlineData("GDB_442")]
        [InlineData("GDB_463")]
        [InlineData("GDB_728")]
        [InlineData("GDB_843")]
        [InlineData("SCH_141")]
        [InlineData("SCH_157")]
        [InlineData("SCH_224")]
        [InlineData("SCH_230")]
        [InlineData("SCH_234")]
        [InlineData("SCH_238")]
        [InlineData("SCH_523")]
        [InlineData("YOP_018")]
        public void QuarantinedRoots_FailClosed(string cardId)
        {
            Card card = Cards.All.FirstOrDefault(c => c.Id == cardId);
            // supplies independent public-path effect witnesses for these roots;
            // adds GDB_106 (SubsystemsTest).
            // adds SCH_230 (DiscoverPoolsTest).
            // 2026-11-12: SCH_224, SCH_234 and YOP_018 are released with public-path witnesses
            // (RandomTest, StitchensewDiscoverTest).
            if (new[] { "GDB_104", "GDB_106", "GDB_116", "GDB_127", "GDB_143", "GDB_311", "GDB_434", "GDB_442",
                "GDB_463", "GDB_728", "GDB_843", "SCH_141", "SCH_157", "SCH_224", "SCH_230", "SCH_234", "SCH_238",
                "SCH_523", "YOP_018" }.Contains(cardId))
            {
                Assert.NotNull(card);
                Assert.True(card.Implemented);
                return;
            }
            if (card != null)
            {
                Assert.False(card.Implemented);
            }
            else
            {
                Assert.Throws<KeyNotFoundException>(() => Cards.FromId(cardId));
            }
        }

        private static Minion PlayRoot(Game game, string cardId, Controller controller)
        {
            IPlayable entity = Generic.DrawCard(controller, Cards.FromId(cardId));
            entity.Cost = 0;
            Assert.True(game.Process(PlayCardTask.Any(controller, entity)));
            return Assert.IsType<Minion>(entity);
        }

        private static void CastArcaneIntellect(Game game, Controller controller)
        {
            IPlayable spell = Generic.DrawCard(controller, Cards.FromId("CS2_023"));
            spell.Cost = 0;
            Assert.True(game.Process(PlayCardTask.Any(controller, spell)));
        }

        private static void CastSpellWithCost(Game game, Controller controller, string spellId, int cost)
        {
            IPlayable spell = Generic.DrawCard(controller, Cards.FromId(spellId));
            spell.Cost = cost;
            Assert.True(game.Process(PlayCardTask.Any(controller, spell)));
        }

        private static Minion AddBoardMinion(Controller controller, string cardId)
        {
            Minion minion = (Minion)Entity.FromCard(controller, Cards.FromId(cardId));
            controller.BoardZone.Add(minion);
            return minion;
        }

        private static Game CreateGame()
        {
            Game game = new Game(new GameConfig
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
            game.CurrentPlayer.BaseMana = 10;
            return game;
        }
    }
}
