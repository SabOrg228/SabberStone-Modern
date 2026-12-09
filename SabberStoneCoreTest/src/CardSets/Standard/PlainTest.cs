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
    // Deathrattle summons must stay inactive when their conditions fail.
    // MechanicalWhelpTest exercises the corresponding positive cases.
    public sealed class PlainTest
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
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static Minion PlayMinion(Game game, string id, int cost, int atk, int health)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));
            return game.CurrentPlayer.BoardZone.GetAll().Last(x => x.Card.Id == id);
        }

        private static void Kill(Game game, Minion m, bool checkDead = true)
        {
            IPlayable source = Entity.FromCard(game.Player2, Cards.FromId("CS2_120"));
            m.TakeDamage(source, 999);
            game.DeathProcessingAndAuraUpdate();
            if (checkDead)
                Assert.DoesNotContain(m, game.CurrentPlayer.BoardZone.GetAll());
        }

        // ICC_034 Arrogant Crusader: Deathrattle "If it's your opponent's turn"
        // — dying on YOUR OWN turn must summon nothing.
        [Fact]
        public void ICC_034_No_Ghoul_On_Own_Turn()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Minion crusader = PlayMinion(game, "ICC_034", 4, 5, 2);
            Kill(game, crusader);
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "ICC_900t");
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), x => x.Card.Id == "ICC_900t");
        }

        // ICC_067 Vryghoul: same conditional — death on own turn summons nothing.
        [Fact]
        public void ICC_067_No_Ghoul_On_Own_Turn()
        {
            Game game = CreateGame();
            Minion vryghoul = PlayMinion(game, "ICC_067", 3, 3, 1);
            Kill(game, vryghoul);
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "ICC_900t");
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), x => x.Card.Id == "ICC_900t");
        }

        // DAL_749 Recurring Villain: base 3 Attack < 4 -> no resummon.
        [Fact]
        public void DAL_749_No_Resummon_Below_4_Attack()
        {
            Game game = CreateGame();
            Minion villain = PlayMinion(game, "DAL_749", 5, 3, 6);
            Assert.Equal(3, villain.AttackDamage);
            Kill(game, villain);
            Assert.DoesNotContain(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "DAL_749");
        }

        // BOT_258 Zerek: no spell cast on this minion -> no resummon.
        [Fact]
        public void BOT_258_No_Resummon_Without_Spell()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion zerek = PlayMinion(game, "BOT_258", 6, 5, 5);
            Kill(game, zerek);
            Assert.DoesNotContain(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_258");
        }

        // CS2_038 Ancestral Spirit: a minion WITHOUT the enchant must not
        // resummon — proves the Deathrattle rides on the bearer, not on the
        // whole board.
        [Fact]
        public void CS2_038_Untargeted_Minion_No_Resummon()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion target = PlayMinion(game, "CS2_200", 6, 6, 7);
            Minion other = PlayMinion(game, "CS2_182", 4, 4, 5); // Chillwind Yeti
            IPlayable spell = InHand(game, "CS2_038");
            Assert.True(game.Process(PlayOption(game, spell, target)));
            Kill(game, other); // kill the UNenchanted one
            Assert.DoesNotContain(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "CS2_182");
            // the enchanted target is still alive
            Assert.Contains(target, game.CurrentPlayer.BoardZone.GetAll());
            // and it still resummons when IT dies
            int boardBefore = game.CurrentPlayer.BoardZone.Count;
            Kill(game, target);
            Assert.Equal(boardBefore, game.CurrentPlayer.BoardZone.Count);
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "CS2_200");
        }

        // Sanity: a plain minion without Deathrattle dies and summons nothing.
        [Fact]
        public void Plain_Minion_Death_Summons_Nothing()
        {
            Game game = CreateGame();
            Minion plain = PlayMinion(game, "CS2_200", 6, 6, 7);
            Kill(game, plain);
            Assert.Empty(game.CurrentPlayer.BoardZone);
        }
    }
}