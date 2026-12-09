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
    // Records Deathrattle summon cards that lack a playable effect.
    //
    // Card -> printed effect -> current behavior:
    //   DRG_036 Waxadred      -> "Deathrattle: Shuffle a Candle into your deck
    //            that resummons Waxadred when drawn." -> Power empty (TODO),
    //            not playable
    //   DRG_302 Grave Rune    -> "Give a minion 'Deathrattle: Summon 2 copies
    //            of this.'" -> Power empty (TODO), not playable because DRG_302e remains unregistered
    //   DRG_308 Mindflayer Kaahrj -> "Battlecry: Choose an enemy minion.
    //            Deathrattle: Summon a new copy of it." -> Power empty (TODO),
    //            not playable
    //   ULD_706 Blatant Decoy -> "Deathrattle: Each player summons the lowest
    //            Cost minion from their hand." -> Power empty (TODO), not
    //            playable
    public sealed class CardDRG036TodoStubNotPlayableTest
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

        // DRG_036: former TODO stub, implemented in.
        [Fact]
        public void DRG_036_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().DRG_036_Waxadred_Candle_Resummons_When_Drawn();
        }

        // DRG_302: former TODO stub, implemented in.
        [Fact]
        public void DRG_302_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().DRG_302_Grave_Rune_Gives_Deathrattle_Summon_Two_Copies();
        }

        // DRG_308: former TODO stub, implemented in.
        [Fact]
        public void DRG_308_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().DRG_308_Mindflayer_Kaahrj_Summons_New_Copy_Of_Chosen_Enemy();
            new LOEA16BattlecryTest().DRG_308_Mindflayer_Kaahrj_Only_Targets_Enemy_Minions();
        }

        // ULD_706: former TODO stub, implemented in.
        [Fact]
        public void ULD_706_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().ULD_706_Blatant_Decoy_Each_Player_Summons_Lowest_Cost_Minion();
        }
    }
}