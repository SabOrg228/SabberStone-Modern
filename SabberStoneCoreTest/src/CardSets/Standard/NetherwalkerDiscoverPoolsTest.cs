// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
    /// <summary>
    /// acceptance tests for the Discover family whose printed pool
    /// is a single predicate the engine already owns (race, keyword tag, card
    /// type, card type + spell school).
    ///
    /// Public path only: Controller.Options() -> Game.Process() -> ChooseTask.Pick
    /// -> observable state. Task.Process / AddAll are never called directly, so an
    /// assertion cannot be satisfied by an isolated effect helper.
    ///
    /// Assertions are on the EFFECT, never on which random offers appeared:
    ///   * the card is playable and its Discover choice becomes pending,
    ///   * all three offers satisfy the printed pool predicate (both halves of a
    ///     compound predicate, so a Fireball cannot satisfy "Holy spell" and a
    ///     Holy minion cannot satisfy it either),
    ///   * picking an offer really places that card in hand.
    /// The offer set is drawn through Game.Random from the seeded RNG, so no test
    /// asserts a specific offer ID.
    /// </summary>
    public sealed class NetherwalkerDiscoverPoolsTest
    {
        /// <summary>Engine SPELL_SCHOOL tag value for HOLY (SpellSchoolMetadata).</summary>
        private const int HolySpellSchool = 5;

        private static Game CreateGame(CardClass playerClass = CardClass.MAGE,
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

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.Player1, card);
        }

        private static void Play(Game game, IPlayable source)
        {
            PlayerTask task = game.Player1.Options().First(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        private static Card OfferCard(Game game, int offerId) => game.IdEntityDic[offerId].Card;

        private static void AssertEveryOffer(Game game, Func<Card, bool> predicate)
        {
            Choice choice = game.Player1.Choice;
            Assert.NotNull(choice);
            Assert.Equal(3, choice.Choices.Count);
            Assert.Equal(ChoiceAction.HAND, choice.ChoiceAction);
            foreach (int offer in choice.Choices)
            {
                Card card = OfferCard(game, offer);
                Assert.True(predicate(card),
                    "offer " + card.Id + " does not match the printed pool");
            }
        }

        private static void PickOneAndAssertHandGrowth(Game game)
        {
            Choice choice = game.Player1.Choice;
            int picked = choice.Choices[0];
            string pickedId = OfferCard(game, picked).Id;
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(ChooseTask.Pick(game.Player1, picked)));
            Assert.Null(game.Player1.Choice);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == pickedId);
        }

        // ---------------------------------------------------------------
        // race pool: Discover a Demon
        // ---------------------------------------------------------------

        [Fact]
        public void BT_321() => AssertDemonPool("BT_321");

        [Fact]
        public void CORE_BT_321() => AssertDemonPool("CORE_BT_321");

        private static void AssertDemonPool(string id)
        {
            Game game = CreateGame(CardClass.DEMONHUNTER, CardClass.MAGE);
            IPlayable source = InHand(game, id, 2);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == id);
            Assert.Equal(2, played.AttackDamage);
            Assert.Equal(2, played.Health + played.Damage);

            AssertEveryOffer(game, card => card.IsRace(Race.DEMON));
            PickOneAndAssertHandGrowth(game);
        }

        // ---------------------------------------------------------------
        // keyword-tag pool: Discover a Secret
        // ---------------------------------------------------------------

        [Fact]
        public void DMF_122()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.MAGE);
            IPlayable source = InHand(game, "DMF_122", 1);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "DMF_122");
            Assert.Equal(1, played.AttackDamage);
            Assert.Equal(1, played.Health + played.Damage);

            AssertEveryOffer(game, card => card[GameTag.SECRET] == 1);
            PickOneAndAssertHandGrowth(game);
        }

        // ---------------------------------------------------------------
        // card-type pool: Discover a spell
        // ---------------------------------------------------------------

        [Fact]
        public void BAR_065()
        {
            Game game = CreateGame();
            IPlayable source = InHand(game, "BAR_065", 3);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "BAR_065");
            Assert.Equal(1, played.AttackDamage);
            Assert.Equal(3, played.Health + played.Damage);
            // Printed Poisonous is a static keyword on the card, so it must ride along.
            Assert.Equal(1, played[GameTag.POISONOUS]);
            Assert.True(played.Poisonous);

            AssertEveryOffer(game, card => card.Type == CardType.SPELL);
            PickOneAndAssertHandGrowth(game);
        }

        // ---------------------------------------------------------------
        // card-type + spell-school pool: Discover a Holy spell
        // ---------------------------------------------------------------

        [Fact]
        public void ONY_022() => AssertHolySpellPool("ONY_022");

        [Fact]
        public void CORE_ONY_022() => AssertHolySpellPool("CORE_ONY_022");

        private static void AssertHolySpellPool(string id)
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.MAGE);
            IPlayable source = InHand(game, id, 2);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == id);
            Assert.Equal(1, played.AttackDamage);
            Assert.Equal(3, played.Health + played.Damage);

            AssertEveryOffer(game, card =>
                card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == HolySpellSchool);

            PickOneAndAssertHandGrowth(game);
        }
    }
}