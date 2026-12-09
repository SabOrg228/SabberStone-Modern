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
    // Tests for cases where the effect should stay inactive for the 10 selected cards.
    // Each Fact proves the trigger does NOT fire on the neighboring event.
    public sealed class BogshaperTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.SHAMAN,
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

        private static void EndTurn(Game game)
        {
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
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

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
        }

        // GIL_807: no friendly spell -> no minion drawn.
        [Fact]
        public void GIL_807_Does_Not_Draw_Without_Spell()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            PlayMinion(game, "GIL_807", 7);
            int handBefore = game.Player1.HandZone.Count;
            int deckBefore = game.Player1.DeckZone.Count;
            EndTurn(game);
            EndTurn(game);
            // turn-start draw adds exactly one card; effect draw would add another
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count);
        }

        // GVG_028: own spell cast -> no copy / no Coin.
        [Fact]
        public void GVG_028_Does_Not_Copy_Own_Spell()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.MAGE);
            PlayMinion(game, "GVG_028", 6);
            IPlayable spell = InHand(game, "CS2_024");
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));
            Assert.Equal(handBefore - 1, game.Player1.HandZone.Count); // only the spell left hand
            Assert.Equal(0, game.Player1.HandZone.GetAll().Count(c => c.Card.Id == "CS2_024"));
            Assert.DoesNotContain(game.Player2.HandZone.GetAll(), c => c.Card.Id == "GVG_028t");
        }

        // GVG_068: own spell -> no Attack buff.
        [Fact]
        public void GVG_068_Does_Not_Buff_On_Own_Spell()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion m = PlayMinion(game, "GVG_068", 4);
            IPlayable spell = InHand(game, "CS2_004"); // Power Word: Shield
            Assert.True(game.Process(PlayOption(game, spell, m)));
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(3, m.AttackDamage); // no +2
        }

        // GVG_118: own spell -> no Trogg summoned.
        [Fact]
        public void GVG_118_Does_Not_Summon_On_Own_Spell()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            PlayMinion(game, "GVG_118", 7);
            int boardBefore = game.Player1.BoardZone.Count;
            IPlayable spell = InHand(game, "CS2_004"); // Power Word: Shield (own)
            Assert.True(game.Process(PlayOption(game, spell, game.CurrentPlayer.BoardZone.GetAll().First())));
            Assert.Equal(boardBefore, game.Player1.BoardZone.Count); // no GVG_068
        }

        // UNG_963: no spell -> no Priest spell added.
        [Fact]
        public void UNG_963_Does_Not_Add_Without_Spell()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            PlayMinion(game, "UNG_963", 4); // 251952 cost 4 (build 38377: 5)
            int priestSpellsBefore = game.Player1.HandZone.GetAll().Count(c => c.Card.Type == CardType.SPELL
                && c.Card.Class == CardClass.PRIEST);
            EndTurn(game);
            EndTurn(game);
            int priestSpellsAfter = game.Player1.HandZone.GetAll().Count(c => c.Card.Type == CardType.SPELL
                && c.Card.Class == CardClass.PRIEST);
            Assert.Equal(priestSpellsBefore, priestSpellsAfter);
        }

        // OG_085: no spell -> no random enemy frozen.
        [Fact]
        public void OG_085_Does_Not_Freeze_Without_Spell()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "OG_085", 4);
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(0, game.Player2.BoardZone.GetAll().Count(x => x.IsFrozen));
            Assert.False(game.Player2.Hero.IsFrozen);
        }

        // UNG_843: spell on ANOTHER minion -> no Plant.
        [Fact]
        public void UNG_843_Does_Not_Summon_On_Other_Minion()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion vx = PlayMinion(game, "UNG_843", 3); // 251952 cost 3 (build 38377: 4)
            Minion other = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"));
            game.Player1.BoardZone.Add(other);
            IPlayable spell = InHand(game, "CS2_087"); // Blessing of Might
            Assert.True(game.Process(PlayOption(game, spell, other)));
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "UNG_999t2t1");
        }

        // CFM_900: no summon -> no self damage.
        [Fact]
        public void CFM_900_Does_Not_Damage_Without_Summon()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            PlayMinion(game, "CFM_900", 3);
            int dmgBefore = game.Player1.Hero.Damage;
            EndTurn(game);
            EndTurn(game);
            Assert.Equal(dmgBefore, game.Player1.Hero.Damage);
        }

        // GVG_075: summon a non-Pirate -> no damage.
        [Fact]
        public void GVG_075_Does_Not_Damage_On_Non_Pirate()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            PlayMinion(game, "GVG_075", 2);
            int enemyHealthBefore = game.Player2.Hero.Health;
            IPlayable nonPirate = InHand(game, "CS2_120"); // River Crocolisk (Beast)
            Assert.True(game.Process(PlayOption(game, nonPirate)));
            Assert.Equal(enemyHealthBefore, game.Player2.Hero.Health);
            Assert.Equal(0, game.Player2.BoardZone.GetAll().Sum(x => x.Damage));
        }

        // TRL_901: summon a non-Beast -> no buff.
        [Fact]
        public void TRL_901_Does_Not_Buff_Non_Beast()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            PlayMinion(game, "TRL_901", 3);
            IPlayable eng = InHand(game, "CS2_131"); // Novice Engineer (no Beast, 2/5)
            Assert.True(game.Process(PlayOption(game, eng)));
            Minion e = game.Player1.BoardZone.GetAll().First(x => x.Card.Id == "CS2_131");
            Assert.Equal(2, e.AttackDamage); // unchanged (no +1/+1)
            Assert.Equal(5, e.Health);
        }
    }
}