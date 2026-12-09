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
    // static keyword behavior for registered_metadata_only cards.
    // 4 ECHO minions, 7 OVERLOAD cards (minions + weapons), 3 vanilla minions.
    // All 14 are already registered by base loaders with tags in CardDefs.xml and
    // an empty CardDef (no custom Power), so the engine supplies the behavior
    // natively. Every Fact plays the card through the legal Options path and
    // asserts the OBSERVED post-play state (ghost copy, overload owed/locked,
    // exact stats), not the mere presence of a tag.
    // Devnote: EX1_250 health is 9 since (snapshot 251952; build 38377 XML said 8).
    // Overload stays 3 from the XML; 251952 prints Overload (2) — open in the text-number drift list.
    public sealed class GilneasStaticKeywordsTest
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
                // Explicit decks: a random deck put a second GIL_207 into the starting hand after 
                // registered new cards (DeckZone.Fill shift).
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = TestUtils.VanillaDeck(),
                FillDecks = false,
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

        private static PlayerTask PlayOption(Game game, IPlayable source)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            return task;
        }

        // ---- ECHO ----

        private static void ProveEcho(string id, int cost, int atk, int health,
            CardClass playerClass, bool taunt = false, bool rush = false)
        {
            Game game = CreateGame(playerClass);
            int handBefore = game.CurrentPlayer.HandZone.Count;
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);

            Minion played = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, played.AttackDamage);
            Assert.Equal(health, played.Health);
            Assert.Equal(1, played[GameTag.ECHO]);
            Assert.Equal(taunt, played.HasTaunt);
            Assert.Equal(rush, played.IsRush);

            // Echo: a GHOSTLY copy is added to hand
            IPlayable ghost = Assert.Single(game.CurrentPlayer.HandZone, c => c.Card.Id == id);
            Assert.Equal(1, ghost[GameTag.GHOSTLY]);
            Assert.Equal(handBefore + 1, game.CurrentPlayer.HandZone.Count);

            // The ghost copy can be played again.
            Assert.True(game.Process(PlayOption(game, ghost)));
            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == id));
        }

        [Fact]
        public void GIL_678()
        {
            ProveEcho("GIL_678", 2, 2, 2, CardClass.SHAMAN);
        }

        [Fact]
        public void GIL_680()
        {
            ProveEcho("GIL_680", 3, 3, 3, CardClass.SHAMAN);
        }

        [Fact]
        public void GIL_207()
        {
            ProveEcho("GIL_207", 3, 2, 4, CardClass.SHAMAN, taunt: true);
        }

        [Fact]
        public void GIL_607t()
        {
            ProveEcho("GIL_607t", 2, 2, 1, CardClass.HUNTER, rush: true);
        }

        // ---- OVERLOAD ----

        private static void ProveOverload(string id, int overload, CardClass playerClass,
            int cost, int atk, int health, bool taunt = false)
        {
            Game game = CreateGame(playerClass);
            Assert.Equal(0, game.CurrentPlayer.OverloadOwed);
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);

            Minion played = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, played.AttackDamage);
            Assert.Equal(health, played.Health);
            Assert.Equal(overload, played.Card.Overload);
            Assert.Equal(taunt, played.HasTaunt);

            Assert.Equal(overload, game.CurrentPlayer.OverloadOwed);
            Assert.Equal(overload, game.CurrentPlayer.OverloadThisGame);

            EndTurn(game); // opponent turn
            EndTurn(game); // back to us: overload locks mana
            Assert.Equal(overload, game.CurrentPlayer.OverloadLocked);

            EndTurn(game);
            EndTurn(game);
            Assert.Equal(0, game.CurrentPlayer.OverloadLocked);
        }

        [Fact]
        public void AT_052()
        {
            ProveOverload("AT_052", 1, CardClass.SHAMAN, 2, 3, 4);
        }

        [Fact]
        public void OG_024()
        {
            ProveOverload("OG_024", 2, CardClass.SHAMAN, 4, 7, 7);
        }

        [Fact]
        public void ICC_081()
        {
            ProveOverload("ICC_081", 3, CardClass.SHAMAN, 3, 2, 8, taunt: true);
        }

        [Fact]
        public void EX1_243()
        {
            Game game = CreateGame();
            Assert.Equal(0, game.CurrentPlayer.OverloadOwed);
            IPlayable source = InHand(game, "EX1_243");
            Assert.Equal(1, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));

            Minion played = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == "EX1_243");
            Assert.Equal(3, played.AttackDamage);
            Assert.Equal(1, played.Health);
            Assert.True(played.HasWindfury);
            Assert.Equal(2, game.CurrentPlayer.OverloadOwed);

            EndTurn(game);
            EndTurn(game);
            Assert.Equal(2, game.CurrentPlayer.OverloadLocked);
        }

        [Fact]
        public void EX1_250()
        {
            // 251952: 5/7/9 (build 38377: 8 health); Overload 2 from 251952 (build 38377: 3)
            ProveOverload("EX1_250", 2, CardClass.SHAMAN, 5, 7, 9, taunt: true);
        }

        private static void ProveOverloadWeapon(string id, int overload, int cost, int atk, int durability)
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Assert.Equal(0, game.CurrentPlayer.OverloadOwed);
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));

            Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
            Assert.Equal(id, game.CurrentPlayer.Hero.Weapon.Card.Id);
            Assert.Equal(atk, game.CurrentPlayer.Hero.Weapon.AttackDamage);
            Assert.Equal(durability, game.CurrentPlayer.Hero.Weapon.Durability);
            Assert.Equal(overload, game.CurrentPlayer.OverloadOwed);

            EndTurn(game);
            EndTurn(game);
            Assert.Equal(overload, game.CurrentPlayer.OverloadLocked);
        }

        [Fact]
        public void EX1_567()
        {
            Game game = CreateGame();
            Assert.Equal(0, game.CurrentPlayer.OverloadOwed);
            IPlayable source = InHand(game, "EX1_567");
            Assert.Equal(5, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));

            Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
            Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.AttackDamage);
            Assert.Equal(8, game.CurrentPlayer.Hero.Weapon.Durability);
            Assert.True(game.CurrentPlayer.Hero.Weapon.IsWindfury);
            Assert.Equal(2, game.CurrentPlayer.OverloadOwed);

            EndTurn(game);
            EndTurn(game);
            Assert.Equal(2, game.CurrentPlayer.OverloadLocked);
        }

        [Fact]
        public void EX1_247()
        {
            ProveOverloadWeapon("EX1_247", 1, 2, 2, 3);
        }

        // ---- VANILLA ----

        private static void ProveVanilla(string id, int cost, int atk, int health,
            CardClass playerClass = CardClass.MAGE)
        {
            Game game = CreateGame(playerClass);
            int handBefore = game.CurrentPlayer.HandZone.Count;
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);

            Minion played = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, played.AttackDamage);
            Assert.Equal(health, played.Health);
            Assert.Equal(0, played[GameTag.TAUNT]);
            Assert.Equal(0, played[GameTag.CHARGE]);
            Assert.Equal(0, played[GameTag.DIVINE_SHIELD]);
            Assert.Equal(0, played[GameTag.STEALTH]);
            Assert.Equal(0, played[GameTag.WINDFURY]);
            Assert.Equal(0, played[GameTag.POISONOUS]);
            Assert.Equal(0, played[GameTag.ECHO]);
            Assert.Equal(0, played[GameTag.OVERLOAD]);
            Assert.Equal(handBefore, game.CurrentPlayer.HandZone.Count); // no ghost copies
        }

        [Fact]
        public void CS2_182()
        {
            ProveVanilla("CS2_182", 4, 4, 5);
        }

        [Fact]
        public void CS2_200()
        {
            ProveVanilla("CS2_200", 6, 6, 7);
        }

        [Fact]
        public void CS2_231()
        {
            ProveVanilla("CS2_231", 0, 1, 1);
        }
    }
}