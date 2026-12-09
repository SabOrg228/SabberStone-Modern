// SPDX-License-Identifier: AGPL-3.0-or-later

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
using SabberStoneCore.Tasks.SimpleTasks;
using CardPlayTestHelper = SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.Basic
{
    public sealed class SpellburstGroupATest
    {
        static SpellburstGroupATest()
        {
            EnsureGroupARegistered();
        }

        private static void EnsureGroupARegistered()
        {
            try
            {
                if (Cards.FromId("GDB_454") != null)
                    return;
            }
            catch (KeyNotFoundException)
            {
            }

            try
            {
                var defsDic = new Dictionary<string, CardDef>();
                SpellburstGroupACardsGen.AddAll(defsDic);

                FieldInfo dataField = typeof(Cards).GetField("Data", BindingFlags.NonPublic | BindingFlags.Static);
                object container = dataField?.GetValue(null);
                PropertyInfo cardsProp = container?.GetType().GetProperty("Cards", BindingFlags.NonPublic | BindingFlags.Instance);
                if (cardsProp?.GetValue(container) is Dictionary<string, Card> cardsDic)
                {
                    Card[] metaCards = SpellburstGroupACardsGen.GetMetadata();
                    if (metaCards != null)
                    {
                        foreach (Card card in metaCards)
                        {
                            if (defsDic.TryGetValue(card.Id, out CardDef cardDef))
                            {
                                card.Power = cardDef.Power;
                                card.Implemented = true;
                                cardsDic[card.Id] = card;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
        }

        [Fact]
        public void AddAll_RegistersAllSixGroupACards()
        {
            var cards = new Dictionary<string, CardDef>();
            SpellburstGroupACardsGen.AddAll(cards);

            string[] expectedIds = { "GDB_454", "YOP_020", "GDB_870", "SCH_182", "GDB_310", "GDB_330" };
            Assert.Equal(6, cards.Count);
            foreach (string id in expectedIds)
            {
                Assert.True(cards.ContainsKey(id), $"Missing card {id}");
                CardDef def = cards[id];
                Assert.NotNull(def.Power);
                Assert.NotNull(def.Power.Trigger);
                Assert.Equal(TriggerType.AFTER_CAST, def.Power.Trigger.Type);
                Assert.Equal(TriggerSource.FRIENDLY, def.Power.Trigger.TriggerSource);
                Assert.True(def.Power.Trigger.RemoveAfterTriggered);
            }

            // GDB_454 has DeathrattleTask (HealTask)
            Assert.NotNull(cards["GDB_454"].Power.DeathrattleTask);
            HealTask healTask = Assert.IsType<HealTask>(cards["GDB_454"].Power.DeathrattleTask);
            Assert.Equal(6, healTask.Amount);
            Assert.Equal(EntityType.OP_HERO, healTask.Type);

            // GDB_870 has ComboTask
            Assert.NotNull(cards["GDB_870"].Power.ComboTask);
        }

        [Fact]
        public void OverzealousHealer_SpellburstSilencesSelf_AndDeathrattleHealsWithoutSpellburst()
        {
            // Case 1: Without spellburst -> Deathrattle heals enemy hero
            Game game1 = CreateGame();
            Controller p1 = game1.CurrentPlayer;
            p1.Opponent.Hero.Damage = 10;

            Minion healer1 = PlayRoot(game1, "GDB_454", p1);
            Assert.Equal(3, healer1.AttackDamage);
            Assert.Equal(3, healer1.Health);
            Assert.Equal(1, healer1[GameTag.SPELLBURST]);
            Assert.False(healer1.IsSilenced);

            healer1.Kill();
            Assert.Equal(26, p1.Opponent.Hero.Health); // 20 + 6 = 26

            // Case 2: With spellburst -> Silences self, deathrattle disabled
            Game game2 = CreateGame();
            Controller p2 = game2.CurrentPlayer;
            p2.Opponent.Hero.Health = 20;

            Minion healer2 = PlayRoot(game2, "GDB_454", p2);
            CastArcaneIntellect(game2, p2);
            Assert.Equal(0, healer2[GameTag.SPELLBURST]);
            Assert.True(healer2.IsSilenced);

            healer2.Kill();
            Assert.Equal(20, p2.Opponent.Hero.Health); // Silence prevented deathrattle
        }

        [Fact]
        public void GlacierRacer_DamagesOnlyFrozenEnemies()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion racer = PlayRoot(game, "YOP_020", controller);

            Minion frozenMinion = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5
            Minion normalMinion = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5
            frozenMinion.IsFrozen = true;

            controller.Opponent.Hero.IsFrozen = true;
            int opponentHeroHp = controller.Opponent.Hero.Health;

            CastArcaneIntellect(game, controller);

            Assert.Equal(2, frozenMinion.Health); // 5 - 3 = 2
            Assert.Equal(5, normalMinion.Health); // Unharmed
            Assert.Equal(opponentHeroHp - 3, controller.Opponent.Hero.Health); // Frozen hero took 3 damage
            Assert.Equal(0, racer[GameTag.SPELLBURST]);
        }

        [Fact]
        public void EredarSkulker_ComboAndSpellburstBuff()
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

            // Second spell does not re-trigger spellburst
            CastArcaneIntellect(game, controller);
            Assert.Equal(5, skulker.AttackDamage);
        }

        [Fact]
        public void SpeakerGidra_BuffsStatsEqualToSpellCost()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion gidra = PlayRoot(game, "SCH_182", controller);
            Assert.Equal(1, gidra.AttackDamage);
            Assert.Equal(4, gidra.Health);
            Assert.True(gidra.HasWindfury);

            // Cast Arcane Intellect (cost 3)
            CastSpellWithCost(game, controller, "CS2_023", 3);
            Assert.Equal(4, gidra.AttackDamage); // 1 + 3 = 4
            Assert.Equal(7, gidra.Health);       // 4 + 3 = 7
            Assert.Equal(0, gidra[GameTag.SPELLBURST]);
        }

        [Fact]
        public void EtherealOracle_DrawsTwoSpellsFromDeck()
        {
            Game game = CardPlayTestHelper.NewGame();
            Controller controller = game.CurrentPlayer;
            List<IPlayable> deck = CardPlayTestHelper.Deck(controller, "CS2_029", "CS2_024", "CS2_182");
            var oracle = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "GDB_310"));
            Assert.Equal(1, oracle[GameTag.SPELLPOWER]);

            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Equal(deck.Take(2).Select(card => card.Id).OrderBy(id => id),
                controller.HandZone.Select(card => card.Id).OrderBy(id => id));
            Assert.Same(deck[2], Assert.Single(controller.DeckZone));
            Assert.Equal(0, oracle[GameTag.SPELLBURST]);
        }

        [Fact]
        public void UrzulRager_AttacksRandomEnemyMinion_AndHealsWithLifesteal()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            controller.Hero.Damage = 10;

            Minion rager = PlayRoot(game, "GDB_330", controller);
            Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182"); // 4/5 Yeti

            CastArcaneIntellect(game, controller);

            Assert.True(enemy.Health < 5 || enemy.Zone.Type == Zone.GRAVEYARD);
            Assert.Equal(25, controller.Hero.Health); // 20 + 5 from lifesteal
            Assert.Equal(0, rager[GameTag.SPELLBURST]);
        }

        [Fact]
        public void Spellburst_ClonePreservesIndependentState()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion original = PlayRoot(game, "GDB_870", controller);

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
        public void Spellburst_DoesNotTriggerOnOpponentSpell()
        {
            Game game = CreateGame();
            Controller controller = game.CurrentPlayer;
            Minion skulker = PlayRoot(game, "GDB_870", controller);

            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            CastArcaneIntellect(game, game.CurrentPlayer);
            Assert.Equal(1, skulker.AttackDamage);
            Assert.Equal(1, skulker[GameTag.SPELLBURST]);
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
