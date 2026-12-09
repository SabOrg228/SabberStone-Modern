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
    // Battlecries must stay inactive when their required target or condition is absent.
    // DragonsTest exercises the corresponding positive cases.
    public sealed class BoulderfistOgreTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR,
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
            game.Player1.BaseMana = 14;
            game.Player2.BaseMana = 14;
            return game;
        }

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            return Generic.DrawCard(game.Player1, card);
        }

        private static IPlayable InOpHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            return Generic.DrawCard(game.Player2, card);
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static PlayerTask PlayOpOption(Game game, IPlayable source)
        {
            PlayerTask task = game.Player2.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            return task;
        }

        private static Minion PlayMinion(Game game, string id, int cost, int atk, int health)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));
            Minion m = game.Player1.BoardZone.GetAll().Last(x => x.Card.Id == id);
            Assert.Equal(atk, m.AttackDamage);
            Assert.Equal(health, m.Health + m.Damage);
            return m;
        }

        private static Minion PlayOpMinion(Game game, string id, int cost, int atk, int health)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Generic.DrawCard(game.Player2, card);
            var minion = Assert.IsType<Minion>(entity);
            game.Player2.HandZone.Remove(entity);
            Generic.SummonBlock.Invoke(game, minion, -1, null);
            return minion;
        }

        // ---- damage-and-removal: DRG_223 Cumulo-Maximus -------------------
        // Without Overloaded Mana Crystals the 5-damage battlecry must not fire.
        [Fact]
        public void damage_and_removal_Boundary()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion target = PlayOpMinion(game, "CS2_200", 6, 6, 7);
            game.Player1.OverloadLocked = 0;
            IPlayable source = InHand(game, "DRG_223");
            Assert.True(game.Process(PlayOption(game, source, target)));
            Assert.Equal(0, target.Damage);
            Assert.Equal(7, target.Health + target.Damage);
        }

        // ---- buffs-and-stats: DRG_063 Dragonmaw Poacher --------------------
        // Without an enemy Dragon the +4/+4 and Rush must not be granted.
        [Fact]
        public void buffs_and_stats_Boundary()
        {
            Game game = CreateGame();
            PlayOpMinion(game, "CS2_182", 4, 4, 5); // not a Dragon
            Minion poacher = PlayMinion(game, "DRG_063", 4, 4, 4);
            Assert.Equal(4, poacher.AttackDamage);
            Assert.Equal(4, poacher.Health + poacher.Damage);
            Assert.Equal(0, poacher[GameTag.RUSH]);
        }

        // ---- draw-and-hand: ULD_157 Questing Explorer ----------------------
        // Without a friendly Quest in play the draw must not happen.
        [Fact]
        public void draw_and_hand_Boundary()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "ULD_157", 2, 2, 3);
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
        }

        // ---- summon-armor-and-keywords: UNG_926 Cornered Sentry ------------
        // Raptors summon for the OPPONENT only; the player's own board stays empty.
        [Fact]
        public void summon_armor_and_keywords_Boundary()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            PlayMinion(game, "UNG_926", 2, 2, 6);
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "UNG_076t1");
            Assert.Equal(3, game.Player2.BoardZone.GetAll().Count(m => m.Card.Id == "UNG_076t1"));
        }
    }
}