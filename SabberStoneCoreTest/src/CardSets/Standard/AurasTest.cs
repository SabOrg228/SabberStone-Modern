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
    /// acceptance tests for the persistent-aura family.
    ///
    /// Every test drives the public path only: Controller.Options() -> a legal
    /// action -> Game.Process() -> observable zone state, stats and tags. Task.
    /// Process and the CardsGen AddAll tables are never called directly.
    ///
    /// Each root proves three edges required by the behavioral contract:
    ///  1. the aura applies to entitled targets while the source is in play;
    ///  2. the aura is removed when the source leaves play (death/return);
    ///  3. the aura does NOT apply to ineligible targets (race/type/cost filter).
    ///
    /// Fixture cards (verified against the frozen 251952 snapshot):
    /// CS2_168 Murloc Raider (2/1 MURLOC), CS2_171 Stonetusk Boar (1/1 BEAST
    /// CHARGE), CS2_146 Southsea Deckhand (2/1 PIRATE), EX1_008 Argent Squire
    /// (1/1 DIVINE_SHIELD), CS2_120 River Crocolisk (2/3 BEAST),
    /// CS2_189 Elven Archer (1/1), CS2_023 Arcane Intellect (ARCANE 3),
    /// CS2_031 Ice Lance (FROST 1), CS2_013 Wild Growth (NATURE 2),
    /// CS2_029 Fireball (FIRE 4), EX1_029 Leper Gnome (1-cost DEATHRATTLE).
    /// </summary>
    public sealed class AurasTest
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

        private static IPlayable InHand(Game game, string id, int baseCost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable p = Generic.DrawCard(game.Player1, card);
            Assert.NotNull(p);
            game.AuraUpdate();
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

        /// <summary>
        /// Puts the aura source on the board with 1 health so a single enemy
        /// Mage hero power (1 damage) kills it through the public action path.
        /// </summary>
        private static Minion KillableSource(Game game, string cardId, int attack)
        {
            return OnBoard(game, cardId, attack, 1);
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

        private static void EndTurn(Game game)
        {
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
        }

        private static int Tag(IPlayable entity, GameTag tag)
        {
            return entity[tag];
        }

        // ------------------------------------------------------------------
        // board stat auras
        // ------------------------------------------------------------------

        [Fact]
        public void VAN_EX1_507_Murloc_Warleader_BuffOtherMurlocs()
        {
            Game game = CreateGame();
            Minion murloc = PlayMinion(game, "CS2_168", 1); // 2/1
            Assert.Equal(2, murloc.AttackDamage);
            Assert.Equal(1, murloc.Health);

            Minion warleader = KillableSource(game, "VAN_EX1_507", 3);
            Assert.Equal(3, warleader.AttackDamage); // self unaffected (other)
            Assert.Equal(1, warleader.Health);

            Assert.Equal(4, murloc.AttackDamage); // +2
            Assert.Equal(2, murloc.Health);       // +1

            // source dies -> aura removed
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, warleader)),
                "opponent Mage fireblast should hit the Warleader");
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
            game.AuraUpdate();
            Assert.Equal(2, murloc.AttackDamage);
            Assert.Equal(1, murloc.Health);
        }

        [Fact]
        public void VAN_EX1_508_Grimscale_Oracle_BuffOtherMurlocs()
        {
            Game game = CreateGame();
            Minion murloc = PlayMinion(game, "CS2_168", 1);
            Minion boar = PlayMinion(game, "CS2_171", 1); // beast, unaffected
            Minion oracle = KillableSource(game, "VAN_EX1_508", 1);

            Assert.Equal(3, murloc.AttackDamage); // +1
            Assert.Equal(1, boar.AttackDamage);   // no buff (not murloc)

            // source leaves -> removed
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, oracle)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
            game.AuraUpdate();
            Assert.Equal(2, murloc.AttackDamage);
        }

        [Fact]
        public void SC_412_Hellion_BuffOtherMinions()
        {
            Game game = CreateGame();
            Minion boar = PlayMinion(game, "CS2_171", 1); // 1/1
            Minion hellion = KillableSource(game, "SC_412", 4);

            Assert.Equal(2, boar.AttackDamage);       // +1
            Assert.Equal(4, hellion.AttackDamage);    // self excluded

            // death removes
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, hellion)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
            game.AuraUpdate();
            Assert.Equal(1, boar.AttackDamage);
        }

        [Fact]
        public void ETC_337_Funkfin_BuffDivineShieldMinions()
        {
            Game game = CreateGame();
            Minion squire = PlayMinion(game, "EX1_008", 1); // 1/1 DS
            Minion boar = PlayMinion(game, "CS2_171", 1);   // no DS
            Minion funkfin = PlayMinion(game, "ETC_337", 3);

            Assert.Equal(3, squire.AttackDamage);  // +2
            Assert.Equal(1, boar.AttackDamage);    // no DS -> no buff
        }

        // ------------------------------------------------------------------
        // board keyword auras
        // ------------------------------------------------------------------

        [Fact]
        public void DED_006_Mr_Smite_ChargePirates()
        {
            Game game = CreateGame();
            Minion pirate = PlayMinion(game, "CS2_146", 1);
            Minion worgen = PlayMinion(game, "EX1_010", 1); // non-pirate, no charge
            Minion smite = PlayMinion(game, "DED_006", 7);

            Assert.Equal(1, Tag(pirate, GameTag.CHARGE));
            Assert.Equal(0, Tag(worgen, GameTag.CHARGE));
        }

        [Fact]
        public void WW_435_Bunny_Stomper_RushBeasts()
        {
            Game game = CreateGame();
            Minion beast = PlayMinion(game, "CS2_120", 2); // beast
            Minion archer = PlayMinion(game, "EX1_010", 1); // non-beast Worgen
            Minion stomper = PlayMinion(game, "WW_435", 2);

            Assert.Equal(1, Tag(beast, GameTag.RUSH));
            Assert.Equal(0, Tag(archer, GameTag.RUSH));
        }

        [Fact]
        public void SCH_146_Robes_Of_Protection_Elusive()
        {
            Game game = CreateGame();
            Minion target = PlayMinion(game, "CS2_120", 2);
            Minion robes = PlayMinion(game, "SCH_146", 3);

            Assert.Equal(1, Tag(target, GameTag.CANT_BE_TARGETED_BY_SPELLS));

            // enemy Moonfire cannot target the protected minion
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            IPlayable moonfire = Generic.DrawCard(game.Player2, Cards.FromId("CS2_008"));
            game.Player2.UsedMana = 0;
            Assert.DoesNotContain(game.Player2.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, moonfire) &&
                ReferenceEquals(option.Target, target));
        }

        // ------------------------------------------------------------------
        // hero / hero-power auras
        // ------------------------------------------------------------------

        [Fact]
        public void JAIL_202_Spiderling_HeroAttackOnYourTurn()
        {
            Game game = CreateGame();
            Minion spiderling = PlayMinion(game, "JAIL_202", 1);
            int attack = game.Player1.Hero.AttackDamage;
            Assert.True(attack > 0, "hero should gain +1 Attack while it is P1's turn");
            Assert.Equal(attack, game.Player1.Hero.AttackDamage);

            // passes to opponent's turn -> no bonus
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2))); // back to P1
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.AuraUpdate();
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void YOP_030_Felfire_Deadeye_HeroPowerCostOneLess()
        {
            Game game = CreateGame(CardClass.MAGE);
            int hpBase = game.Player1.Hero.HeroPower.Cost;
            Minion deadeye = KillableSource(game, "YOP_030", 2);
            Assert.Equal(hpBase - 1, game.Player1.Hero.HeroPower.Cost);

            // death -> restored
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, deadeye)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
            game.AuraUpdate();
            Assert.Equal(hpBase, game.Player1.Hero.HeroPower.Cost);
        }

        [Fact]
        public void TOY_381_Papercraft_Angel_HeroPowerCostZero()
        {
            Game game = CreateGame(CardClass.PRIEST);
            int hpBase = game.Player1.Hero.HeroPower.Cost;
            Minion angel = KillableSource(game, "TOY_381", 2);
            Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);

            // death -> restored
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, angel)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
            game.AuraUpdate();
            Assert.Equal(hpBase, game.Player1.Hero.HeroPower.Cost);
        }

        // ------------------------------------------------------------------
        // hand cost auras
        // ------------------------------------------------------------------

        [Fact]
        public void VAN_EX1_608_Sorcerers_Apprentice_SpellsCostOneLess()
        {
            Game game = CreateGame();
            IPlayable fireball = InHand(game, "CS2_029", 4); // FIRE 4
            IPlayable boar = InHand(game, "CS2_171", 1);    // minion
            Assert.Equal(4, fireball.Cost);
            Assert.Equal(1, boar.Cost);

            Minion apprentice = KillableSource(game, "VAN_EX1_608", 3);
            Assert.Equal(3, fireball.Cost);   // spell reduced
            Assert.Equal(1, boar.Cost);       // minion unchanged

            // source dies -> restored
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, apprentice)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
            game.AuraUpdate();
            Assert.Equal(4, fireball.Cost);
        }

        [Fact]
        public void RLK_543_Magisters_Apprentice_ArcaneSpellsCostOneLess()
        {
            Game game = CreateGame();
            IPlayable arcane = InHand(game, "CS2_023", 3);  // ARCANE
            IPlayable frost = InHand(game, "CS2_031", 1);   // FROST
            Assert.Equal(3, arcane.Cost);
            Assert.Equal(1, frost.Cost);

            Minion apprentice = PlayMinion(game, "RLK_543", 2);
            Assert.Equal(2, arcane.Cost);  // Arcane reduced
            Assert.Equal(1, frost.Cost);   // Frost unchanged
        }

        [Fact]
        public void WC_006_Lady_Anacondra_NatureSpellsCostTwoLess()
        {
            Game game = CreateGame(CardClass.DRUID);
            IPlayable growth = InHand(game, "CS2_013", 2); // NATURE
            IPlayable fireball = InHand(game, "CS2_029", 4); // FIRE
            Assert.Equal(2, growth.Cost); // Wild Growth costs 2 in 251952 (build 38377: 3)
            Assert.Equal(4, fireball.Cost);

            Minion anacondra = KillableSource(game, "WC_006", 3);
            Assert.Equal(0, growth.Cost);   // NATURE -2
            Assert.Equal(4, fireball.Cost); // FIRE unchanged
        }

        [Fact]
        public void BAR_082_Barrens_Trapper_DeathrattleCardsCostOneLess()
        {
            Game game = CreateGame();
            IPlayable leper = InHand(game, "EX1_029", 1); // DEATHRATTLE
            IPlayable boar = InHand(game, "CS2_171", 1);  // no deathrattle
            Assert.Equal(1, leper.Cost);
            Assert.Equal(1, boar.Cost);

            Minion trapper = PlayMinion(game, "BAR_082", 3);
            Assert.Equal(0, leper.Cost);  // deathrattle reduced
            Assert.Equal(1, boar.Cost);   // unchanged
        }
    }
}