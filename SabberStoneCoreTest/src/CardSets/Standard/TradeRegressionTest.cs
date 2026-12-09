// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class TradeRegressionTest
    {
        [Fact]
        public void Jaxon_PendingTradeInCloneDrawsBeforeTheCapturedCutlassDiscount()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Board(game.Player1, "SW_045");
            IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_029");
            IPlayable traded = CardPlayTestHelper.Hand(game, "DED_004");
            IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_200").ToArray();
            Assert.True(game.Process(game.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.TRADE && o.Source == traded)));
            Assert.NotNull(game.Player1.Choice);
            Assert.Equal(4, spell.Cost);
            Assert.Equal(2, game.Player1.DeckZone.Count);
            Assert.DoesNotContain(CardPlayTestHelper.ChoiceCards(game), card => card.Id == "DED_004");
            Game clone = game.Clone(resetRandomSeed: false);
            string chosen = CardPlayTestHelper.Pick(clone).Card.Id;
            Assert.Single(clone.Player1.HandZone, card => card.Card.Id == chosen);
            Assert.Equal(3, clone.IdEntityDic[spell.Id].Cost);
            Assert.Contains(clone.IdEntityDic[traded.Id], clone.Player1.DeckZone);
            Assert.Equal(2, clone.Player1.DeckZone.Count);
            Assert.Equal(1, clone.Player1.UsedMana);
            Assert.Equal(4, spell.Cost);
            Assert.All(deck, card => Assert.Contains(card, game.Player1.DeckZone));
            Assert.NotNull(game.Player1.Choice);
        }
    }
}
