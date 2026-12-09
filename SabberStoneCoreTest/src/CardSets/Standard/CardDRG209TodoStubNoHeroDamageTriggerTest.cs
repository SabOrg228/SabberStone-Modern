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
    // Records registered cards that lack the trigger described in their printed text.
    //
    // Root -> expected (printed) -> current behavior:
    //   DRG_209 Zzeraku the Warped   -> hero takes damage, summon 6/6 Nether Drake -> no Trigger in CardDef
    //   GVG_049 Gahz'rilla           -> takes damage, double its Attack          -> no Trigger in CardDef
    //   ULD_167 Diseased Vulture     -> hero takes damage on your turn, summon random 3-Cost -> no Trigger in CardDef
    //   DRG_057 Hot Air Balloon      -> start of turn, gain +1 Health            -> no Trigger in CardDef
    //   DRG_078 Depth Charge         -> start of turn, deal 5 to ALL minions     -> no Trigger in CardDef
    //   GVG_111 Mimiron's Head       -> start of turn with 3 Mechs, form V-07-TR-0N -> no Trigger in CardDef
    //   ULD_180 Sunstruck Henchman   -> start of turn, 50% chance to fall asleep -> no Trigger in CardDef
    //   ULD_198 Conjured Mirage      -> start of turn, shuffle into deck         -> no Trigger in CardDef
    public sealed class CardDRG209TodoStubNoHeroDamageTriggerTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.NEUTRAL,
            CardClass opponentClass = CardClass.NEUTRAL)
        {
            // NEUTRAL is accepted by the engine as a default for hero classes;
            // some classes below force a specific hero class when needed.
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

        private static PlayerTask PlayOption(Game game, IPlayable source)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            return task;
        }

        // DRG_209: former TODO stub, implemented in.
        [Fact]
        public void DRG_209_Todo_Stub_No_Hero_Damage_Trigger()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_209_Zzeraku_Summons_Drake_Only_When_Hero_Loses_Health();
        }

        // GVG_049: former TODO stub, implemented in.
        [Fact]
        public void GVG_049_Todo_Stub_No_Damage_Double()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().GVG_049_Gahzrilla_Doubles_Attack_Each_Time_It_Takes_Damage();
        }

        // ULD_167: former TODO stub, implemented in.
        [Fact]
        public void ULD_167_Todo_Stub_No_Hero_Damage_Summon()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_167_Diseased_Vulture_Summons_Three_Cost_Minion_On_Own_Turn_Only();
        }

        // DRG_057: former TODO stub, implemented in.
        [Fact]
        public void DRG_057_Todo_Stub_No_Turn_Start_Health()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_057_Hot_Air_Balloon_Gains_Health_On_Own_Turn_Start();
        }

        // DRG_078: former TODO stub, implemented in.
        [Fact]
        public void DRG_078_Todo_Stub_No_Aoe_Damage()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_078_Depth_Charge_Hits_All_Minions_On_Own_Turn_Start();
        }

        // GVG_111: former TODO stub, implemented in.
        [Fact]
        public void GVG_111_Todo_Stub_No_Mech_Transform()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().GVG_111_Mimirons_Head_Forms_Voltron_From_Three_Mechs();
            new FacelessLackeyTriggerTest().GVG_111_Mimirons_Head_Needs_Three_Mechs();
        }

        // ULD_180: former TODO stub, implemented in.
        [Fact]
        public void ULD_180_Todo_Stub_No_Sleep_Chance()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_180_Sunstruck_Henchman_Sometimes_Falls_Asleep();
        }

        // ULD_198: former TODO stub, implemented in.
        [Fact]
        public void ULD_198_Todo_Stub_No_Shuffle_Into_Deck()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_198_Conjured_Mirage_Shuffles_Itself_Into_Deck();
        }
    }
}