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
    // Tests for cases where the effect should stay inactive. Every card reacts ONLY to its
    // own movement/event and NOT to the neighbouring one:
    //   - DRAW triggers do not fire when the card is put straight into hand
    //     (Generic.DrawCard adds to hand without a DrawBlock event), do not fire
    //     on the OPPONENT's draws, and fire on the exact condition (minion / Beast).
    //   - SHUFFLE triggers do not fire on OUR play if we shuffle into an opponent
    //     deck, and non-shuffle zone moves do not count.
    //   - DISCARD triggers do not fire when cards are destroyed/played, and the
    //     discard counter only counts DISCARDED (burned/played cards excluded).
    // These Facts are NOT cards covered by the behavior tests: they live outside the acceptance class
    // and are
    public sealed class DollmasterDorianTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARLOCK,
            CardClass opponentClass = CardClass.PRIEST,
            System.Collections.Generic.List<Card> playerDeck = null,
            System.Collections.Generic.List<Card> opponentDeck = null,
            bool fillDecks = true)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                Player1Deck = playerDeck,
                Player2Deck = opponentDeck,
                FillDecks = fillDecks,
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

        private static void ClearHand(Game game)
        {
            foreach (var p in game.Player1.HandZone.GetAll().ToList())
                game.Player1.HandZone.Remove(p);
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

        private static Minion PlayMinionOnBoard(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));
            return game.CurrentPlayer.BoardZone.GetAll().Last(x => x.Card.Id == id);
        }

        // GIL_620: a non-minion draw (spell) must NOT summon a copy.
        [Fact]
        public void GIL_620_Does_Not_Trigger_On_Spell_Draw()
        {
            Game game = CreateGame();
            PlayMinionOnBoard(game, "GIL_620", 5);
            ClearHand(game);
            int boardBefore = game.Player1.BoardZone.Count;
            var deckCard = Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_029"), zone: game.CurrentPlayer.DeckZone); // Fireball spell
            Generic.Draw(game.CurrentPlayer, deckCard);
            Assert.Equal(boardBefore, game.Player1.BoardZone.Count); // no copy
        }

        // GIL_620: an opponent drawing a minion (via the ordinary turn-start draw on
        // the PUBLIC path) must NOT summon a copy on our board. The opponent's
        // deck is fixed so the top card is a known minion (CS2_182).
        [Fact]
        public void GIL_620_Does_Not_Trigger_On_Opponent_Draw()
        {
            var oppDeck = new System.Collections.Generic.List<Card>
            {
                Cards.FromId("CS2_182"), // Chillwind Yeti — the only card, drawn first
            };
            Game game = CreateGame(opponentDeck: oppDeck, fillDecks: false);
            PlayMinionOnBoard(game, "GIL_620", 5); // Dorian on Player1's board
            ClearHand(game); // clear Player1 hand
            // switch to opponent's turn: P2 draws the Yeti on the public path
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
            Assert.Contains(game.Player2.HandZone, x => x.Card.Id == "CS2_182"); // opponent drew the Yeti
            // our (Player1's) board unchanged: only Dorian, no 1/1 copy
            Assert.Single(game.Player1.BoardZone.GetAll());
            Assert.Equal("GIL_620", game.Player1.BoardZone.GetAll().Single().Card.Id);
        }

        // GIL_691: a non-minion draw must NOT add a copy.
        [Fact]
        public void GIL_691_Does_Not_Trigger_On_Spell_Draw()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "GIL_691", 2);
            ClearHand(game);
            int handBefore = game.Player1.HandZone.Count;
            var deckCard = Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_029"), zone: game.CurrentPlayer.DeckZone);
            Generic.Draw(game.CurrentPlayer, deckCard);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // only the spell itself
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(x => x.Card.Id == "CS2_029"));
        }

        // TRL_405: a non-Beast draw must NOT get +2/+2.
        [Fact]
        public void TRL_405_Does_Not_Trigger_On_NonBeast_Draw()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            PlayMinionOnBoard(game, "TRL_405", 3);
            ClearHand(game);
            var deckCard = Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.DeckZone); // Yeti (not Beast)
            Generic.Draw(game.CurrentPlayer, deckCard);
            var yeti = game.CurrentPlayer.HandZone.GetAll().Single(x => x.Card.Id == "CS2_182");
            Assert.Equal(4, yeti[GameTag.ATK]); // unchanged
            Assert.Equal(5, yeti[GameTag.HEALTH]);
        }

        // DAL_185: drawing via DrawCard (AddHandPhase without DrawBlock) must NOT heal.
        [Fact]
        public void DAL_185_Does_Not_Heal_When_Added_To_Hand()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 5;
            ClearHand(game);
            int dmgBefore = game.Player1.Hero.Damage;
            InHand(game, "DAL_185"); // DrawCard adds to hand, no TOPDECK event
            Assert.Equal(dmgBefore, game.Player1.Hero.Damage); // no heal
        }

        // DAL_185: opponent drawing their own copy must NOT heal our hero.
        [Fact]
        public void DAL_185_Does_Not_Heal_On_Opponent_Draw()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 5;
            // opponent draws DAL_185 from their own deck
            var deckCard = Entity.FromCard(game.Player2, Cards.FromId("DAL_185"), zone: game.Player2.DeckZone);
            Generic.Draw(game.Player2, deckCard);
            Assert.Equal(5, game.Player1.Hero.Damage); // our hero unchanged
        }

        // GVG_031: the minion is destroyed from board (setaside), not left in play.
        [Fact]
        public void GVG_031_Removes_Minion_From_Board()
        {
            Game game = CreateGame();
            Minion enemyMinion = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_182"), zone: game.Player2.BoardZone);
            int oppDeckBefore = game.Player2.DeckZone.Count;
            IPlayable recycle = InHand(game, "GVG_031");
            Assert.True(game.Process(PlayOption(game, recycle, enemyMinion)));
            Assert.Equal(oppDeckBefore + 1, game.Player2.DeckZone.Count);
            Assert.DoesNotContain(game.Player2.BoardZone, x => x.Id == enemyMinion.Id);
            Assert.DoesNotContain(game.Player2.GraveyardZone, x => x.Id == enemyMinion.Id);
        }

        // ICC_841: ONLY discards count. Playing a card does not raise the aura.
        [Fact]
        public void ICC_841_Playing_Card_Does_Not_Increase_Attack()
        {
            Game game = CreateGame();
            Minion lana = PlayMinionOnBoard(game, "ICC_841", 5);
            Assert.Equal(1, lana.AttackDamage);
            ClearHand(game);
            InHand(game, "CS2_172"); // play a minion, no discard
            IPlayable raptor = game.Player1.HandZone.GetAll().First(x => x.Card.Id == "CS2_172");
            Assert.True(game.Process(PlayOption(game, raptor)));
            Assert.Equal(1, lana.AttackDamage);
        }

        // TRL_252: PLAYING Jeklik (not discarding) adds no copies.
        [Fact]
        public void TRL_252_Play_Does_Not_Add_Copies()
        {
            Game game = CreateGame();
            ClearHand(game);
            IPlayable jeklik = InHand(game, "TRL_252");
            int handBefore = game.Player1.HandZone.Count; // 1 (Jeklik only)
            Assert.True(game.Process(PlayOption(game, jeklik))); // play, not discard
            Assert.Equal(handBefore - 1, game.Player1.HandZone.Count); // only the played card leaves
            Assert.DoesNotContain(game.Player1.HandZone, x => x.Card.Id == "TRL_252");
            Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "TRL_252");
        }

        // UNG_836: PLAYING Zavas (not discarding) does not return it to hand.
        [Fact]
        public void UNG_836_Play_Does_Not_Return_To_Hand()
        {
            Game game = CreateGame();
            ClearHand(game);
            IPlayable zavas = InHand(game, "UNG_836");
            Assert.True(game.Process(PlayOption(game, zavas))); // play, not discard
            Assert.DoesNotContain(game.Player1.HandZone, x => x.Card.Id == "UNG_836");
            Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "UNG_836");
        }
    }
}