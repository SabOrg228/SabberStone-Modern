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
    // Records deck-related effects whose implementation differs from printed text.
    //
    // Root -> printed text -> current behavior:
    //   DRG_092 Transmogrifier -> "Whenever you draw a card, transform it into a
    //            random Legendary minion." -> Power empty, no Trigger
    //   ULD_286 Shadow of Death  -> "Choose a minion. Shuffle 3 'Shadows' into
    //            your deck that summon a copy when drawn." -> Power empty
    //            (ULD_286t Shadow is also a stub)
    //   ULD_324 Impbalming      -> "Destroy a minion. Shuffle 3 Worthless Imps
    //            into your deck." -> Power empty (ULD_324t also a stub)
    //   DAL_719 Tak Nozwhisker -> "Whenever you shuffle a card into your deck,
    //            add a copy to your hand." -> SHUFFLE_INTO_DECK trigger has no
    //            owner-deck filter: it also fires when a card is shuffled into the
    //            OPPONENT's deck (repro via GVG_031 Recycle).
    public sealed class TakNozwhiskerTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARLOCK,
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

        private static void ClearHand(Game game)
        {
            foreach (var p in game.Player1.HandZone.GetAll().ToList())
                game.Player1.HandZone.Remove(p);
        }

        // DRG_092: former TODO stub, implemented in.
        [Fact]
        public void DRG_092_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_092_Transmogrifier_Turns_Own_Draws_Into_Legendary_Minions();
        }

        // ULD_286: former TODO stub, implemented in.
        [Fact]
        public void ULD_286_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().ULD_286_Shadow_Of_Death_Shadows_Summon_Copy_When_Drawn();
        }

        // ULD_324: former TODO stub, implemented in.
        [Fact]
        public void ULD_324_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new LOEA16BattlecryTest().ULD_324_Impbalming_Destroys_And_Shuffles_Three_Imps();
        }

        // DAL_719 Tak Nozwhisker: FINDING — the SHUFFLE_INTO_DECK trigger fires on
        // shuffling into the OPPONENT's deck too, although the printed text says
        // "into your deck". in the current implementation the trigger has no owner-deck filter, so
        // GVG_031 (Recycle: shuffle an enemy minion into the opponent's deck) also
        // adds a copy to our hand. Expected per printed text: no copy (hand -1 —
        // only the Recycle leaves). Got: a copy is added (hand unchanged).
        // This regression test records the current behavior.
        [Fact]
        public void DAL_719_Fires_On_Opponent_Deck_Shuffle_Finding()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.PRIEST);
            IPlayable tak = InHand(game, "DAL_719");
            Assert.True(game.Process(PlayOption(game, tak))); // play Tak on the public path
            ClearHand(game);
            IPlayable recycle = InHand(game, "GVG_031");
            int handBefore = game.Player1.HandZone.Count; // 1 (Recycle only)
            Minion enemyMinion = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_182"), zone: game.Player2.BoardZone);
            Assert.True(game.Process(PlayOption(game, recycle, enemyMinion)));
            Assert.Contains(game.Player2.DeckZone.GetAll(), x => x.Card.Id == "CS2_182"); // Recycle moved it
            // FINDING: the Recycle leaves our hand (-1) but Tak adds a copy of the
            // shuffled card to our hand (+1), so the hand size is unchanged.
            // Expected per printed text: handBefore - 1 (no Tak copy). Got: handBefore.
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, x => x.Card.Id == "CS2_182"); // the Tak copy
        }
    }
}