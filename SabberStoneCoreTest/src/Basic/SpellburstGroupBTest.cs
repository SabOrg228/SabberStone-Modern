// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.Basic
{
    public sealed class SpellburstGroupBTest
    {
        static SpellburstGroupBTest()
        {
            EnsureRegistered();
        }

        private static void EnsureRegistered()
        {
            try
            {
                if (Cards.FromId("GDB_226") != null)
                    return;
            }
            catch (KeyNotFoundException)
            {
            }

            var asm = typeof(SpellburstGroupBCardsGen).Assembly;

            // 1. First add metadata to Cards so SummonTask("GDB_134") can resolve Cards.FromId
            System.Type metaType = asm.GetType("SabberStoneCore.CardSets.Standard.SpellburstMetadata");
            MethodInfo getCardsMethod = metaType?.GetMethod("GetCards", BindingFlags.NonPublic | BindingFlags.Static);
            Card[] metaCards = getCardsMethod?.Invoke(null, null) as Card[];

            FieldInfo dataField = typeof(Cards).GetField("Data", BindingFlags.NonPublic | BindingFlags.Static);
            object container = dataField?.GetValue(null);
            PropertyInfo cardsProp = container?.GetType().GetProperty("Cards", BindingFlags.NonPublic | BindingFlags.Instance);
            var cardsDic = cardsProp?.GetValue(container) as Dictionary<string, Card>;

            if (cardsDic != null && metaCards != null)
            {
                foreach (Card card in metaCards)
                {
                    if (!cardsDic.ContainsKey(card.Id))
                    {
                        cardsDic[card.Id] = card;
                    }
                }
            }

            // 2. Next generate CardDefs and register in CardDefs dictionary
            System.Type cardDefsType = asm.GetType("SabberStoneCore.src.Loader.CardDefs");
            if (cardDefsType != null)
            {
                object instance = cardDefsType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                FieldInfo defsField = cardDefsType.GetField("_cardDefsDic", BindingFlags.NonPublic | BindingFlags.Instance);
                if (instance != null && defsField?.GetValue(instance) is IDictionary<string, CardDef> defsDic)
                {
                    if (!defsDic.ContainsKey("GDB_226"))
                    {
                        SpellburstGroupBCardsGen.AddAll(defsDic);
                    }

                    // 3. Bind Power and Implemented flag to the Cards
                    if (cardsDic != null && metaCards != null)
                    {
                        foreach (Card card in metaCards)
                        {
                            if (defsDic.TryGetValue(card.Id, out CardDef cardDef))
                            {
                                card.Power = cardDef.Power;
                                card.Implemented = true;
                            }
                        }
                    }
                }
            }
        }

        [Fact]
        public void HostileInvader_TripleTriggerDealsDamageToAllOtherMinions()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion ally = AddBoardMinion(controller, "CS2_182"); // 4/5 Chillwind Yeti
            Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5 Chillwind Yeti

            // Battlecry deals 2 to all other minions
            Minion invader = PlayRoot(game, "GDB_226", controller);
            Assert.Equal(3, ally.Health);
            Assert.Equal(3, enemy.Health);
            Assert.Equal(5, invader.Health);
            Assert.Equal(1, invader[GameTag.SPELLBURST]);

            // Spellburst deals 2 to all other minions
            CastArcaneIntellect(game, controller);
            Assert.Equal(1, ally.Health);
            Assert.Equal(1, enemy.Health);
            Assert.Equal(5, invader.Health);
            Assert.Equal(0, invader[GameTag.SPELLBURST]);

            // Second spell does not trigger Spellburst again
            CastArcaneIntellect(game, controller);
            Assert.Equal(1, ally.Health);
            Assert.Equal(1, enemy.Health);

            // Deathrattle deals 2 to all other minions
            invader.Kill();
            Assert.Equal(Zone.GRAVEYARD, ally.Zone.Type);
            Assert.Equal(Zone.GRAVEYARD, enemy.Zone.Type);
        }

        [Fact]
        public void StarscaleConstellar_DoublesAttack_Once()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion constellar = PlayRoot(game, "GDB_860", controller);
            Assert.Equal(4, constellar.AttackDamage);
            Assert.Equal(7, constellar.Health);
            Assert.Equal(1, constellar[GameTag.SPELLBURST]);

            // Spellburst triggers -> doubles Attack from 4 to 8
            CastArcaneIntellect(game, controller);
            Assert.Equal(8, constellar.AttackDamage);
            Assert.Equal(0, constellar[GameTag.SPELLBURST]);

            // Second spell does not double again
            CastArcaneIntellect(game, controller);
            Assert.Equal(8, constellar.AttackDamage);
        }

        [Fact]
        public void ArkwingPilot_SummonsArkwingPilotAndEndOfTurnDamage()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            controller.Opponent.Hero.Health = 30;

            Minion pilot = PlayRoot(game, "GDB_134", controller);
            Assert.Equal(4, pilot.AttackDamage);
            Assert.Equal(3, pilot.Health);
            Assert.Equal(1, pilot[GameTag.SPELLBURST]);

            // Spellburst summons another Arkwing Pilot
            CastArcaneIntellect(game, controller);
            Assert.Equal(2, controller.BoardZone.Count(m => m.Card.Id == "GDB_134"));
            Assert.Equal(0, pilot[GameTag.SPELLBURST]);

            // End of turn -> 2 pilots deal 3 damage each to random enemy (30 - 6 = 24)
            game.Process(EndTurnTask.Any(controller));
            Assert.Equal(24, controller.Opponent.Hero.Health);
        }

        [Fact]
        public void LightfusedManasaber_GainsDivineShield()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion saber = PlayRoot(game, "GDB_322", controller);
            Assert.False(saber.HasDivineShield);
            Assert.True(saber.IsRush);
            Assert.Equal(1, saber[GameTag.SPELLBURST]);

            // Spellburst triggers -> gains Divine Shield
            CastArcaneIntellect(game, controller);
            Assert.True(saber.HasDivineShield);
            Assert.Equal(0, saber[GameTag.SPELLBURST]);

            // Second spell leaves Divine Shield intact
            CastArcaneIntellect(game, controller);
            Assert.True(saber.HasDivineShield);
        }

        [Fact]
        public void StarGrazer_GainsHeroAttackAndArmor()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion grazer = PlayRoot(game, "GDB_855", controller);
            Assert.True(grazer.HasTaunt);
            Assert.Equal(1, grazer[GameTag.SPELLBURST]);
            Assert.Equal(0, controller.Hero.Armor);
            Assert.Equal(0, controller.Hero.AttackDamage);

            // Spellburst gives hero +8 Attack this turn and 8 Armor
            CastArcaneIntellect(game, controller);
            Assert.Equal(8, controller.Hero.Armor);
            Assert.Equal(8, controller.Hero.AttackDamage);
            Assert.Equal(0, grazer[GameTag.SPELLBURST]);
        }

        [Fact]
        public void SpellburstGroupB_ClonePreservesState()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion constellar = PlayRoot(game, "GDB_860", controller);

            Game clone = game.Clone(resetRandomSeed: false);
            Minion clonedConstellar = Assert.IsType<Minion>(clone.IdEntityDic[constellar.Id]);

            Assert.NotSame(constellar, clonedConstellar);
            Assert.Equal(4, constellar.AttackDamage);
            Assert.Equal(4, clonedConstellar.AttackDamage);

            CastArcaneIntellect(game, game.CurrentPlayer);
            Assert.Equal(8, constellar.AttackDamage);
            Assert.Equal(4, clonedConstellar.AttackDamage);

            CastArcaneIntellect(clone, clone.CurrentPlayer);
            Assert.Equal(8, clonedConstellar.AttackDamage);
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
