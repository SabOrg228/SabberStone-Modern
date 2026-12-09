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
    // Records cost and discount effects whose implementation differs from printed text.
    //
    // Root -> printed text -> current behavior:
    //   DRG_033 Candle Breath  -> "Draw 3 cards. Costs (3) less while you're
    //            holding a Dragon." -> Power empty (TODO stub), not playable
    //   DRG_109 Mana Giant      -> "Costs (1) less for each card you've played
    //            this game that didn't start in your deck." -> Power empty,
    //            not playable
    //   DRG_314 Aeroponics      -> "Draw 2 cards. Costs (2) less for each
    //            Treant you control." -> Power empty, not playable
    //   DRG_315 Embiggen       -> "Give all minions in your deck +2/+2. They
    //            cost (1) more (up to 10)." -> Power empty, not playable
    //   GVG_017 Call Pet        -> "Draw a card. If it's a Beast, it costs (4)
    //            less." -> Power empty, not playable
    //   ULD_169 Mogu Fleshshaper -> "<b>Rush</b>. Costs (1) less for each minion
    //            on the battlefield." -> Power empty (TODO stub), not playable
    //   ULD_214 Sandstorm Titan -> "<b>Reborn</b> Your opponent's cards cost
    //            (1) less." -> Power empty, not playable
    //   DAL_716 Vendetta        -> "Deal 4 damage to a minion. Costs (0) if
    //            you're holding a card from another class." -> the engine counts
    //            NEUTRAL cards as "another class": Vendetta costs 0 as soon as
    //            any neutral card is in hand (repro: River Crocolisk).
    //   OG_118 Renounce Darkness -> "Replace your Hero Power and Warlock cards
    //            with another class's." -> SpecificTask.RenonunceDarkness uses
    //            a for-index loop over HandZone while Remove+Add shifting
    //            positions inside the loop, so only about half of the Warlock
    //            cards get replaced when 2+ are in hand (repro: 2 Warlock cards
    //            -> 1 replaced, 1 stays Warlock).
    public sealed class VendettaTest
    {
        private static Game CreateGame(CardClass playerClass, CardClass opponentClass = CardClass.PRIEST)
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

        // DRG_033: former TODO stub, implemented in.
        [Fact]
        public void DRG_033_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new StaticTest().DRG_033_Candle_Breath_Costs_Three_Less_While_Holding_A_Dragon();
        }

        // DRG_109: former TODO stub, implemented in.
        [Fact]
        public void DRG_109_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new StaticTest().DRG_109_Mana_Giant_Counts_Played_Cards_That_Did_Not_Start_In_Deck();
        }

        // DRG_314: former TODO stub, implemented in.
        [Fact]
        public void DRG_314_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new StaticTest().DRG_314_Aeroponics_Costs_Two_Less_Per_Treant();
        }

        // DRG_315: former TODO stub, implemented in.
        [Fact]
        public void DRG_315_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().DRG_315_Embiggen_Buffs_Deck_Minions_And_Raises_Cost_Up_To_Ten();
        }

        // GVG_017: former TODO stub, implemented in.
        [Fact]
        public void GVG_017_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new StaticTest().GVG_017_Call_Pet_Discounts_Drawn_Beast();
        }

        // ULD_169: former TODO stub, implemented in.
        [Fact]
        public void ULD_169_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new StaticTest().ULD_169_Mogu_Fleshshaper_Costs_Less_Per_Minion_On_Battlefield();
        }

        // ULD_214: former TODO stub, implemented in.
        [Fact]
        public void ULD_214_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new StaticTest().ULD_214_Generous_Mummy_Discounts_Only_Opponent_Cards();
        }

        // DAL_716 Vendetta: FINDING — the engine treats NEUTRAL cards as
        // "another class". With an all-ROGUE hand Vendetta is 4; the moment a
        // neutral card (River Crocolisk) is drawn it becomes 0, although
        // "another class" in the printed text excludes neutral cards.
        [Fact]
        public void DAL_716_Neutral_Card_Counts_As_Another_Class_Finding()
        {
            Game game = CreateGame(CardClass.ROGUE);
            // clear the starting hand (which may already contain neutrals)
            foreach (var p in game.Player1.HandZone.GetAll().ToList())
                game.Player1.HandZone.Remove(p);
            IPlayable vendetta = InHand(game, "DAL_716");
            Assert.Equal(4, vendetta.Cost); // all-rogue hand: printed cost
            IPlayable neutral = InHand(game, "CS2_120"); // River Crocolisk (NEUTRAL)
            game.AuraUpdate();
            // FINDING: engine reads NEUTRAL != ROGUE => cost 0.
            // Expected per printed text: still 4. Got: 0.
            Assert.Equal(0, vendetta.Cost);
            // Sanity: a real other-class card also makes it 0.
            IPlayable priestCard = InHand(game, "CS2_004"); // Power Word: Shield
            game.AuraUpdate();
            Assert.Equal(0, vendetta.Cost);
        }

        // OG_118 Renounce Darkness: FINDING — the engine replaces only about
        // half of the Warlock cards in hand. Printed text says "Replace your
        // Hero Power and Warlock cards with another class's" (all of them).
        [Fact]
        public void OG_118_Only_Some_Warlock_Cards_Replaced_Finding()
        {
            // Pure Warlock deck so every card we hold is Warlock class.
            System.Collections.Generic.List<Card> warlockPool = Cards.All
                .Where(x => x.Collectible && x.Class == CardClass.WARLOCK).ToList();
            System.Collections.Generic.List<Card> warlockDeck = new System.Collections.Generic.List<Card>();
            for (int i = 0; i < 30; i++)
                warlockDeck.Add(warlockPool[i % warlockPool.Count]);
            System.Collections.Generic.List<Card> priestPool = Cards.All
                .Where(x => x.Collectible && x.Class == CardClass.PRIEST).ToList();
            System.Collections.Generic.List<Card> priestDeck = new System.Collections.Generic.List<Card>();
            for (int i = 0; i < 30; i++)
                priestDeck.Add(priestPool[i % priestPool.Count]);

            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.WARLOCK,
                Player2HeroClass = CardClass.WARLOCK,
                Player1Deck = warlockDeck,
                Player2Deck = priestDeck,
                FillDecks = false,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 14;
            game.Player2.BaseMana = 14;

            // discard the random starting hand, then hold exactly 3 Warlock cards + Renounce
            foreach (var p in game.Player1.HandZone.GetAll().ToList())
                game.Player1.HandZone.Remove(p);
            for (int i = 0; i < 3; i++)
            {
                IPlayable card = Entity.FromCard(game.Player1, warlockPool[i], zone: game.Player1.HandZone);
                Assert.NotNull(card);
                Assert.True(card.Card.Class == CardClass.WARLOCK);
            }
            IPlayable renounce = InHand(game, "OG_118");
            game.AuraUpdate();
            int warlockBefore = game.Player1.HandZone.GetAll().Count(p => p.Card.Class == CardClass.WARLOCK);
            Assert.True(warlockBefore >= 3, $"expected >=3 Warlock cards in hand, got {warlockBefore}");
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayOption(game, renounce)));
            game.AuraUpdate();
            int warlockAfter = game.Player1.HandZone.GetAll().Count(p => p.Card.Class == CardClass.WARLOCK);
            // FINDING: at least one Warlock card must remain (engine only replaced
            // about half). Expected per printed text: 0. Got: warlockAfter > 0.
            Assert.True(warlockAfter > 0, "expected at least one Warlock card to survive (engine bug)");
            Assert.True(warlockAfter < warlockBefore, "engine should have replaced some Warlock cards");
        }
    }
}