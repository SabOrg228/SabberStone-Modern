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
    // Tests spell and summon triggers. SandDrudgeTest covers cases where behavior differs from printed text.
    //
    // Cards covered by the behavior tests (10):
    //   CAST_SPELL (friendly):  GIL_807   (draw a minion from deck),
    //                           UNG_963   (add a random Priest spell to hand)
    //   CAST_SPELL (enemy):     GVG_028   (copy spell + Coin to opponent),
    //                           GVG_068   (gain +2 Attack),
    //                           GVG_118   (summon a Burly Rockjaw Trogg)
    //   AFTER_CAST (friendly):  OG_085    (Freeze a random enemy),
    //                           UNG_843   (summon 1/1 Plant + cast copy on it)
    //   AFTER_SUMMON (friendly): CFM_900  (deal 5 damage to your hero),
    //                           GVG_075   (after summoning a Pirate deal 2 to
    //                                      a random enemy)
    //   SUMMON (friendly):      TRL_901   (summoned Beast gets +1/+1)
    //
    // Every acceptance proves observed post-event state on the public path
    // (Controller.Options -> Game.Process), both sides of the boundary
    // (positive in this class, negative boundary in BogshaperTest).
    public sealed class BogshaperTriggerTest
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

        private static Minion PlayMinion(Game game, string id, int cost, int atk, int health)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion m = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
            Assert.Equal(atk, m.AttackDamage);
            Assert.Equal(health, m.Health);
            return m;
        }

        // ---------------- CAST_SPELL (friendly) ----------------

        // GIL_807 Bogshaper: Whenever you cast a spell, draw a minion from
        // your deck.
        [Fact]
        public void GIL_807()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            Minion m = PlayMinion(game, "GIL_807", 7, 4, 8);
            IPlayable spell = InHand(game, "CS2_037"); // Frost Shock (1 cost, targets hero)
            int handBefore = game.Player1.HandZone.Count; // net: -cast +draw => unchanged
            int deckBefore = game.Player1.DeckZone.Count;
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)),
                "friendly spell must be playable");
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // -1 spell +1 draw
            Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count); // one minion drawn
            IPlayable drawn = game.Player1.HandZone.GetAll().Last();
            Assert.Equal(CardType.MINION, drawn.Card.Type);
        }

        // UNG_963 Lyra the Sunshard: Whenever you cast a spell, add a random
        // Priest spell to your hand.
        [Fact]
        public void UNG_963()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion m = PlayMinion(game, "UNG_963", 4, 3, 5); // 251952 cost 4 (build 38377: 5)
            IPlayable spell = InHand(game, "CS2_004"); // Power Word: Shield (friendly target)
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, spell, m)));
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // -cast +draw +added
            IPlayable added = game.Player1.HandZone.GetAll()
                .FirstOrDefault(c => c.Card.Type == CardType.SPELL && c.Card.Class == CardClass.PRIEST
                    && c.Card.Id != "CS2_004");
            Assert.NotNull(added);
        }

        // ---------------- CAST_SPELL (enemy) ----------------

        // GVG_028 Trade Prince Gallywix: Whenever your opponent casts a spell,
        // gain a copy of it and give them a Coin.
        [Fact]
        public void GVG_028()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.MAGE);
            Minion gw = PlayMinion(game, "GVG_028", 6, 5, 8);
            EndTurn(game); // opponent turn
            int handBefore = game.Player1.HandZone.Count;
            IPlayable spell = InHand(game, "CS2_024"); // Frostbolt (2 cost, targets hero)
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Opponent.Hero)),
                "opponent's Frostbolt must be playable");
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // copy gained
            Assert.Contains(game.Player1.HandZone.GetAll(), c => c.Card.Id == "CS2_024");
            Assert.Contains(game.Player2.HandZone.GetAll(), c => c.Card.Id == "GVG_028t"); // Coin to opponent
        }

        // GVG_068 Burly Rockjaw Trogg: Whenever your opponent casts a spell,
        // gain +2 Attack.
        [Fact]
        public void GVG_068()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion m = PlayMinion(game, "GVG_068", 4, 3, 5);
            EndTurn(game);
            IPlayable spell = InHand(game, "CS2_024"); // Frostbolt enemy cast
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Opponent.Hero)));
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(5, m.AttackDamage); // 3 + 2
            Assert.Equal(5, m.Health);
        }

        // GVG_118 Troggzor the Earthinator: Whenever your opponent casts a
        // spell, summon a Burly Rockjaw Trogg.
        [Fact]
        public void GVG_118()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            PlayMinion(game, "GVG_118", 7, 6, 6);
            EndTurn(game);
            IPlayable spell = InHand(game, "CS2_024");
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Opponent.Hero)));
            Assert.Contains(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "GVG_068");
        }

        // ---------------- AFTER_CAST (friendly) ----------------

        // OG_085 Demented Frostcaller: After you cast a spell, Freeze a
        // random enemy.
        [Fact]
        public void OG_085()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            Minion m = PlayMinion(game, "OG_085", 4, 2, 4);
            IPlayable spell = InHand(game, "CS2_025"); // Arcane Explosion (no target)
            Assert.True(game.Process(PlayOption(game, spell)));
            bool heroFrozen = game.Player2.Hero.IsFrozen;
            bool minionFrozen = game.Player2.BoardZone.GetAll().Any(x => x.IsFrozen);
            Assert.True(heroFrozen || minionFrozen,
                "exactly one random enemy must be frozen after a friendly spell");
            Assert.Equal(1, new[] { heroFrozen, minionFrozen }.Count(b => b));
        }

        // UNG_843 The Voraxx: After you cast a spell on this minion, summon
        // a 1/1 Plant and cast another copy on it.
        [Fact]
        public void UNG_843()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion vx = PlayMinion(game, "UNG_843", 3, 3, 4); // 251952 3-cost 3/4 (build 38377: 4-cost 3/3)
            IPlayable spell = InHand(game, "CS2_087"); // Blessing of Might (+3 Attack)
            Assert.True(game.Process(PlayOption(game, spell, vx)));
            Minion plant = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "UNG_999t2t1");
            Assert.Equal(4, plant.AttackDamage); // 1/1 Plant + copy of +3 Attack
            Assert.Equal(1, plant.Health);
            Assert.Equal(6, vx.AttackDamage); // Voraxx got the original buff (3 + 3)
        }

        // ---------------- AFTER_SUMMON (friendly) ----------------

        // CFM_900 Unlicensed Apothecary: After you summon a minion, deal 5
        // damage to your hero.
        [Fact]
        public void CFM_900()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion ua = PlayMinion(game, "CFM_900", 3, 5, 5);
            int dmgBefore = game.Player1.Hero.Damage;
            IPlayable m = InHand(game, "CS2_120"); // River Crocolisk
            Assert.True(game.Process(PlayOption(game, m)));
            Assert.Equal(dmgBefore + 5, game.Player1.Hero.Damage);
        }

        // GVG_075 Ship's Cannon: After you summon a Pirate, deal 2 damage to
        // a random enemy.
        [Fact]
        public void GVG_075()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion sc = PlayMinion(game, "GVG_075", 2, 2, 3);
            int enemyTotalBefore = game.Player2.Hero.Health + game.Player2.BoardZone.GetAll().Sum(x => x.Health);
            IPlayable pirate = InHand(game, "CS2_146"); // Southsea Deckhand (Pirate)
            Assert.True(game.Process(PlayOption(game, pirate)));
            int enemyTotalAfter = game.Player2.Hero.Health + game.Player2.BoardZone.GetAll().Sum(x => x.Health);
            Assert.Equal(2, enemyTotalBefore - enemyTotalAfter); // 2 damage to one random enemy
        }

        // ---------------- SUMMON (friendly) ----------------

        // TRL_901 Spirit of the Lynx: Whenever you summon a Beast, give it +1/+1.
        [Fact]
        public void TRL_901()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            Minion sp = PlayMinion(game, "TRL_901", 3, 0, 3);
            IPlayable boar = InHand(game, "CS2_171"); // Stonetusk Boar (1/1 Beast)
            Assert.True(game.Process(PlayOption(game, boar)));
            Minion b = game.Player1.BoardZone.GetAll().First(x => x.Card.Id == "CS2_171");
            Assert.Equal(2, b.AttackDamage); // 1 + 1
            Assert.Equal(2, b.Health);
        }
    }
}