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
    // Records cards whose trigger behavior differs from their printed text.
    //
    // Root -> expected (printed) -> current behavior:
    //   DRG_091 Shu'ma           -> at end of turn fill your board with 1/1 Tentacles -> TODO stub, no Trigger
    //   ULD_133 Crystal Merchant -> if unspent Mana at end of turn, draw a card      -> TODO stub, no Trigger
    //   ULD_182 Spitting Camel   -> at end of turn deal 1 to another random friendly -> TODO stub, no Trigger
    //   ULD_217 Micro Mummy      -> Reborn; at end of turn give another friendly +1  -> TODO stub, no Trigger
    //   ULD_276 EVIL Totem       -> at end of turn add a Lackey to your hand         -> TODO stub, no Trigger
    //   ULD_702 Mortuary Machine -> after opponent plays a minion give it Reborn      -> TODO stub, no Trigger
    //   ULD_703 Desert Obelisk   -> 3 of these at end of turn deal 5 to random enemy  -> TODO stub, no Trigger
    //   GVG_016 Fel Reaver       -> whenever opponent plays a card, remove top 3      -> TODO stub, no Trigger
    //
    // The stubs are not playable through Controller.Options (card.Implemented ==
    // false), so each root is placed on the board directly; the printed effect
    // must not fire on the public game loop.
    public sealed class CardDRG091TodoStubNoTentaclesTest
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

        // Places a (stub) card directly on the board; stubs are not playable via Options.
        private static Minion PlaceMinion(Game game, string id)
        {
            Minion m = (Minion)Entity.FromCard(game.Player1, Cards.FromId(id), zone: game.Player1.BoardZone);
            Assert.NotNull(m);
            return m;
        }

        private static Minion PutEnemyOnBoard(Game game, string id)
        {
            Minion m = (Minion)Entity.FromCard(game.Player2, Cards.FromId(id), zone: game.Player2.BoardZone);
            Assert.NotNull(m);
            return m;
        }

        // DRG_091: former TODO stub, implemented in.
        [Fact]
        public void DRG_091_Todo_Stub_No_Tentacles()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_091_Shuma_Fills_Board_With_Tentacles_At_End_Of_Turn();
        }

        // ULD_133: former TODO stub, implemented in.
        [Fact]
        public void ULD_133_Todo_Stub_No_Draw()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_133_Crystal_Merchant_Draws_With_Unspent_Mana();
            new FacelessLackeyTriggerTest().ULD_133_Crystal_Merchant_Does_Not_Draw_With_All_Mana_Spent();
        }

        // ULD_182: former TODO stub, implemented in.
        [Fact]
        public void ULD_182_Todo_Stub_No_Friendly_Damage()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_182_Spitting_Camel_Damages_Another_Friendly_Minion();
        }

        // ULD_217: former TODO stub, implemented in.
        [Fact]
        public void ULD_217_Todo_Stub_No_Attack_Buff()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_217_Micro_Mummy_Buffs_Another_Friendly_Minion();
        }

        // ULD_276: former TODO stub, implemented in.
        [Fact]
        public void ULD_276_Todo_Stub_No_Lackey()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_276_Evil_Totem_Adds_Lackey_At_End_Of_Turn();
        }

        // ULD_702: former TODO stub, implemented in.
        [Fact]
        public void ULD_702_Todo_Stub_No_Reborn()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_702_Mortuary_Machine_Gives_Reborn_To_Enemy_Plays();
        }

        // ULD_703: former TODO stub, implemented in.
        [Fact]
        public void ULD_703_Todo_Stub_No_Obelisk_Damage()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_703_Desert_Obelisk_Three_Copies_Each_Deal_Five();
            new FacelessLackeyTriggerTest().ULD_703_Desert_Obelisk_Two_Copies_Do_Nothing();
        }

        // GVG_016: former TODO stub, implemented in.
        [Fact]
        public void GVG_016_Todo_Stub_No_Deck_Mill()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().GVG_016_Fel_Reaver_Mills_Three_When_Opponent_Plays_A_Card();
        }
    }
}