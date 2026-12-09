// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class QuestTest
    {
        private static readonly string[] Quests = { "SW_031", "ULD_291", "UNG_942" };

        private static Game BeginQuests()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "EX1_238");
            CardPlayTestHelper.PlayFromHand(game, "TOY_700t14");
            Assert.Equal(Quests, game.Player1.SecretZone.Select(q => q.Card.Id).OrderBy(id => id).ToArray());
            Assert.Equal(new[] { "CS2_168", "EX1_238" }, game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id).ToArray());
            return game;
        }

        private static Spell Quest(Game game, string id) =>
            Assert.Single(game.Player1.SecretZone, card => card.Card.Id == id);

        [Fact]
        public void QuestAccepted_StartsThreeQuestsWithIndependentProgress()
        {
            Game game = BeginQuests();
            CardPlayTestHelper.Play(game, game.Player1.HandZone.Single(card => card.Card.Id == "CS2_168"));
            Assert.Equal(1, Quest(game, "UNG_942").QuestProgress);
            Assert.Equal(0, Quest(game, "ULD_291").QuestProgress);
            Assert.Equal(0, Quest(game, "SW_031").QuestProgress);
            CardPlayTestHelper.Play(game, game.Player1.HandZone.Single(card => card.Card.Id == "EX1_238"), game.Player2.Hero);
            Assert.Equal(1, Quest(game, "SW_031").QuestProgress);
            Assert.Equal(1, Quest(game, "UNG_942").QuestProgress);
            Assert.Equal(0, Quest(game, "ULD_291").QuestProgress);
            Assert.Null(CardPlayTestHelper.PlayOption(game, CardPlayTestHelper.Hand(game, "TLC_229")));
        }

        [Fact]
        public void QuestAccepted_CompletingOneQuestPreservesTheOtherTwoAndClone()
        {
            Game game = BeginQuests();
            CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat("CS2_182", 10).ToArray());
            Game clone = game.Clone(resetRandomSeed: false);
            for (int i = 0; i < 6; i++)
            {
                clone.Player1.UsedMana = 0;
                CardPlayTestHelper.PlayFromHand(clone, "EX1_015");
            }
            Assert.Equal("ULD_291p", clone.Player1.Hero.HeroPower.Card.Id);
            Assert.Equal(new[] { "SW_031", "UNG_942" }, clone.Player1.SecretZone.Select(q => q.Card.Id).OrderBy(id => id).ToArray());
            Assert.Single(clone.Player1.GraveyardZone, card => card.Card.Id == "ULD_291");
            Assert.Equal(Quests, game.Player1.SecretZone.Select(q => q.Card.Id).OrderBy(id => id).ToArray());
            Assert.Equal(0, Quest(game, "ULD_291").QuestProgress);
        }

        [Fact]
        public void QuestAccepted_QuestlineAdvancesWithoutRemovingTheOtherQuests()
        {
            Game game = BeginQuests();
            for (int i = 0; i < 3; i++)
            {
                game.Player1.UsedMana = 0;
                CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);
            }
            Assert.DoesNotContain(game.Player1.SecretZone, quest => quest.Card.Id == "SW_031");
            Assert.Equal(0, Quest(game, "SW_031t").QuestProgress);
            Assert.Equal(0, Quest(game, "ULD_291").QuestProgress);
            Assert.Equal(0, Quest(game, "UNG_942").QuestProgress);
        }
    }
}
