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
    /// acceptance tests for the counter/threshold/for-each family.
    ///
    /// Every test drives the public path only: Controller.Options() -> a legal
    /// action -> Game.Process() -> observable zone state and stats. Task.Process
    /// and the CardsGen AddAll tables are never called directly, so no assertion
    /// can be satisfied by an isolated effect helper.
    ///
    /// The family reads a value from accumulated state instead of a constant:
    /// cost-for-each (AdaptiveCostEffect SUB), for-each buffs (script-tag
    /// enchantments / AdaptiveEffect aura), and thresholds (SET cost on
    /// Manathirst(7), ConditionTask->FlagTask battlecries).
    ///
    /// Fixture cards used below, verified against the frozen 251952 snapshot:
    /// CS2_171 Stonetusk Boar (1/1/1, NEUTRAL), CS2_059 Blood Imp (DEMON 1/1),
    /// CS2_008 Moonfire (0-cost Druid spell).
    ///
    /// Tests that mutate state through direct entity calls (GainArmor, DrawCard,
    /// manual zone moves) call Game.AuraUpdate() afterwards the way a normal action
    /// would, so aura-driven costs re-evaluate exactly as after a real play.
    /// </summary>
    public sealed class CountersThresholdsTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.DRUID,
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
            game.Player1.BaseMana = 6;
            game.Player2.BaseMana = 6;
            return game;
        }

        private static IPlayable InHand(Game game, string id, int baseCost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(baseCost, card.Cost);
            IPlayable p = Generic.DrawCard(game.Player1, card);
            Assert.NotNull(p);
            game.AuraUpdate();
            return p;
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

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable p = InHand(game, id, cost);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.Minion(game.Player1, p)),
                $"minion {id} should be playable");
            return (Minion)p;
        }

        private static PlayerTask Option(Game game, IPlayable source, ICharacter target)
        {
            return game.Player1.Options().FirstOrDefault(option =>
            option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
            ReferenceEquals(option.Source, source) &&
            ReferenceEquals(option.Target, target));
        }

        private static void Play(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = Option(game, source, target);
            Assert.NotNull(task);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(task));
        }

        private static void EndTurn(Game game)
        {
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
        }

        private static void KillFriendlyMinion(Game game, Minion minion)
        {
            // Same pattern as the OPPONENT's hero power (Mage
            // Fireblast, 1 damage to any character) pings the friendly 1/1 fodder
            // to death on their own turn. Friendly hero powers cannot hit friendly
            // minions, so the killer must be the opponent.
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            game.Player2.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player2, minion)),
                "opponent hero power should hit the friendly minion");
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));
        }

        // ------------------------------------------------------------------
        // cost-for-each
        // ------------------------------------------------------------------

        [Fact]
        public void AV_134_FrostwolfWarmaster_CostPerCardsPlayedThisTurn()
        {
            Game game = CreateGame();
            IPlayable warmaster = InHand(game, "AV_134", 4);

            Assert.Equal(4, warmaster.Cost);

            PlayMinion(game, "CS2_171", 1);
            Assert.Equal(3, warmaster.Cost);

            PlayMinion(game, "CS2_171", 1);
            Assert.Equal(2, warmaster.Cost);

            EndTurn(game);
            Assert.Equal(4, warmaster.Cost);
        }

        [Fact]
        public void AV_265_UrzulGiant_CostPerFriendlyMinionDiedThisGame()
        {
            Game game = CreateGame(CardClass.MAGE);
            IPlayable giant = InHand(game, "AV_265", 13);
            Assert.Equal(13, giant.Cost);

            Minion fodder = PlayMinion(game, "CS2_171", 1);
            var enemyBoar = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_171"),
                zone: game.Player2.BoardZone);
            enemyBoar.AttackDamage = 1;
            enemyBoar.BaseHealth = 1;
            enemyBoar.Health = 1;
            game.AuraUpdate();
            Assert.True(game.Process(MinionAttackTask.Any(game.Player1, fodder, enemyBoar)),
                "Charge boar should trade into the enemy 1/1");
            Assert.True(game.Player1.NumFriendlyMinionsThatDiedThisGame >= 1,
                $"died counter {game.Player1.NumFriendlyMinionsThatDiedThisGame}");
            Assert.True(giant.Cost < 13, $"giant should cost less, got {giant.Cost}");
            Assert.Equal(12, giant.Cost);
        }

        [Fact]
        public void DMF_060_UmbralOwl_CostPerSpellCastThisGame()
        {
            Game game = CreateGame();
            IPlayable owl = InHand(game, "DMF_060", 7);
            Assert.Equal(7, owl.Cost);

            IPlayable moonfire = InHand(game, "CS2_008", 0);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.SpellTarget(game.Player1, moonfire, game.Player2.Hero)));
            Assert.True(game.Player1.NumSpellsPlayedThisGame >= 1);
            Assert.Equal(6, owl.Cost);

            IPlayable moonfire2 = InHand(game, "CS2_008", 0);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.SpellTarget(game.Player1, moonfire2, game.Player2.Hero)));
            Assert.Equal(5, owl.Cost);
        }

        [Fact]
        public void RLK_651_CryptKeeper_CostPerArmor()
        {
            Game game = CreateGame();
            IPlayable keeper = InHand(game, "RLK_651", 8);
            Assert.Equal(8, keeper.Cost);

            game.Player1.Hero.GainArmor((IPlayable)game.Player1.Hero, 5);
            game.AuraUpdate();
            Assert.Equal(5, game.Player1.Hero.Armor);
            Assert.Equal(3, keeper.Cost);

            game.Player1.Hero.GainArmor((IPlayable)game.Player1.Hero, 3);
            game.AuraUpdate();
            Assert.Equal(8, game.Player1.Hero.Armor);
            Assert.Equal(0, keeper.Cost);
        }

        [Fact]
        public void SW_062_GoldshireGnoll_CostPerOtherCardInHand()
        {
            Game game = CreateGame();
            IPlayable gnoll = InHand(game, "SW_062", 10);

            int others = Math.Max(0, game.Player1.HandZone.Count - 1);
            Assert.Equal(Math.Max(0, 10 - others), gnoll.Cost);

            Generic.DrawCard(game.Player1, Cards.FromId("CS2_171"));
            Generic.DrawCard(game.Player1, Cards.FromId("CS2_171"));
            game.AuraUpdate();
            int others2 = Math.Max(0, game.Player1.HandZone.Count - 1);
            Assert.Equal(Math.Max(0, 10 - others2), gnoll.Cost);
        }

        // ------------------------------------------------------------------
        // for-each buffs
        // ------------------------------------------------------------------

        [Fact]
        public void CATA_138_ForestsGift_BuffPerFriendlyMinion()
        {
            Game game = CreateGame();
            Minion target = OnBoard(game, "CS2_171", 2, 2);
            Minion another = OnBoard(game, "CS2_171", 1, 1);
            IPlayable gift = InHand(game, "CATA_138", 3);

            Play(game, gift, target);

            Assert.Equal(4, target.AttackDamage);
            Assert.Equal(4, target.Health);
            Assert.Equal(1, another.AttackDamage);
        }

        [Fact]
        public void CATA_138_ForestsGift_OnlyFriendlyTargetIsLegal()
        {
            Game game = CreateGame();
            var enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_171"),
                zone: game.Player2.BoardZone);
            enemy.AttackDamage = 3;
            enemy.BaseHealth = 3;
            enemy.Health = 3;
            game.AuraUpdate();
            IPlayable gift = InHand(game, "CATA_138", 3);
            Assert.Null(Option(game, gift, enemy));
        }

        [Fact]
        public void REV_242_FlusteredLibrarian_AttackPerImp()
        {
            Game game = CreateGame();
            OnBoard(game, "CS2_059", 1, 1);
            OnBoard(game, "CS2_059", 1, 1);
            int imps = game.Player1.BoardZone.GetAll(q => q.IsRace(Race.DEMON)).Length;
            Assert.Equal(2, imps);

            Minion librarian = PlayMinion(game, "REV_242", 1);
            Assert.Equal(3, librarian.AttackDamage);
            Assert.Equal(3, librarian.Health);
        }

        [Fact]
        public void ETC_410_Snakebite_BuffPerMinionDiedThisTurn()
        {
            Game game = CreateGame(CardClass.MAGE);
            Minion fodder = PlayMinion(game, "CS2_171", 1);
            var enemyBoar = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_171"),
                zone: game.Player2.BoardZone);
            enemyBoar.AttackDamage = 1;
            enemyBoar.BaseHealth = 1;
            enemyBoar.Health = 1;
            game.AuraUpdate();
            Assert.True(game.Process(MinionAttackTask.Any(game.Player1, fodder, enemyBoar)),
                "Charge boar should trade into the enemy 1/1");
            int died = game.Player1.NumFriendlyMinionsThatDiedThisTurn;
            Assert.True(died >= 1, $"expected >=1 died this turn, got {died}");

            Minion snake = PlayMinion(game, "ETC_410", 2);
            Assert.Equal(1 + died, snake.AttackDamage);
            Assert.Equal(1 + died, snake.Health);
        }

        // ------------------------------------------------------------------
        // threshold costs
        // ------------------------------------------------------------------

        [Fact]
        public void BT_132_Ironbark_CostsZeroAtSevenMana()
        {
            Game game = CreateGame();
            IPlayable ironbark = InHand(game, "BT_132", 2);
            Assert.Equal(2, ironbark.Cost);

            game.Player1.BaseMana = 7;
            game.AuraUpdate();
            Assert.Equal(0, ironbark.Cost);

            Minion target = OnBoard(game, "CS2_171", 2, 2);
            Play(game, ironbark, target);
            Assert.Equal(3, target.AttackDamage);
            Assert.Equal(5, target.Health);
            Assert.Equal(1, target[GameTag.TAUNT]);
        }

        [Fact]
        public void BT_132_Ironbark_NoTargetIsNotPlayable()
        {
            Game game = CreateGame();
            IPlayable ironbark = InHand(game, "BT_132", 2);
            game.Player1.UsedMana = 0;
            Assert.DoesNotContain(game.Player1.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, ironbark));
        }

        [Fact]
        public void BT_134_Bogbeam_CostsZeroAtSevenMana()
        {
            Game game = CreateGame();
            IPlayable bogbeam = InHand(game, "BT_134", 3);
            Assert.Equal(3, bogbeam.Cost);

            var target = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_171"),
                zone: game.Player2.BoardZone);
            target.AttackDamage = 5;
            target.BaseHealth = 5;
            target.Health = 5;
            game.AuraUpdate();
            IPlayable bogbeam2 = InHand(game, "BT_134", 3);
            game.Player1.BaseMana = 7;
            game.AuraUpdate();
            Assert.Equal(0, bogbeam2.Cost);
            Play(game, bogbeam2, target);
            Assert.Equal(2, target.Health);
        }

        // ------------------------------------------------------------------
        // threshold battlecries
        // ------------------------------------------------------------------

        [Fact]
        public void CORE_BAR_313_CorePrinting_BuffAfterHealingThisTurn()
        {
            Game game = CreateGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 4;
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(HeroPowerTask.Any(game.Player1, game.Player1.Hero)));
            Minion priest = PlayMinion(game, "CORE_BAR_313", 5);
            Assert.Equal(8, priest.AttackDamage);
            Assert.Equal(8, priest.Health);
        }

        [Fact]
        public void CORE_BAR_313_CorePrinting_NoBuffWithoutHealing()
        {
            Game game = CreateGame(CardClass.PRIEST);
            EndTurn(game);
            Minion priest = PlayMinion(game, "CORE_BAR_313", 5);
            Assert.Equal(5, priest.AttackDamage);
            Assert.Equal(5, priest.Health);
        }

        [Fact]
        public void BAR_547_MordreshFireEye_NoBattlecryWithoutHeroPowerDamage()
        {
            Game game = CreateGame(CardClass.MAGE);
            game.Player1.BaseMana = 10;
            IPlayable mordresh = InHand(game, "BAR_547", 8);
            int enemyHealthBefore = game.Player2.Hero.Health;
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.Minion(game.Player1, mordresh)));
            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "BAR_547");
            Assert.Equal(8, played.AttackDamage);
            Assert.Equal(enemyHealthBefore, game.Player2.Hero.Health);
        }
    }
}