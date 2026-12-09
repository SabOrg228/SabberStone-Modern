// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class ShuffleTest
    {
        [Fact]
        public void GangUp_ThreeCopiesCountAsOneActionAndPayDiscountedCost()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable tracker = CardPlayTestHelper.Hand(g, "TLC_520");
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            int before = g.Player1.DeckZone.Count;
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Assert.Equal(before + 3, g.Player1.DeckZone.Count);
            Assert.Equal(5, tracker.Cost);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(g, tracker);
            Assert.Equal(5, g.Player1.UsedMana);
        }

        [Fact]
        public void AgencyEspionage_TenCardsCountOnceIncludingHistoryBeforeDrawingTracker()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            int before = g.Player1.DeckZone.Count;
            CardPlayTestHelper.PlayFromHand(g, "WORK_004");
            Assert.Equal(before + 9, g.Player1.DeckZone.Count);
            Assert.Equal(5, CardPlayTestHelper.Hand(g, "TLC_520").Cost);
        }

        [Fact]
        public void LieInWait_RequiresFiveActionsRatherThanFiveCards()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "TLC_513");
            IPlayable quest = Assert.Single(g.Player1.SecretZone);
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            for (int i = 1; i <= 4; i++)
            {
                g.Player1.UsedMana = 0;
                CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
                Assert.Equal(i, quest[GameTag.QUEST_PROGRESS]);
                Assert.DoesNotContain(g.Player1.HandZone, p => p.Card.Id == "TLC_513t");
            }
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TLC_513t");
            Assert.Empty(g.Player1.SecretZone);
        }

        [Theory]
        [InlineData("BOT_559", 6, 0, 2)]
        [InlineData("DAL_719", 3, 3, 5)]
        public void PerCardShuffleTriggersRemainIndependent(string minion, int deckGain, int handGain, int cost)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable tracker = CardPlayTestHelper.Hand(g, "TLC_520");
            CardPlayTestHelper.Board(g.Player1, minion);
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            int before = g.Player1.DeckZone.Count;
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Assert.Equal(before + deckGain, g.Player1.DeckZone.Count);
            Assert.Equal(handGain, g.Player1.HandZone.Count(p => p.Card.Id == "CS2_168"));
            Assert.Equal(cost, tracker.Cost);
        }

        [Fact]
        public void ShuffleHistoryIsIsolatedInClone()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable tracker = CardPlayTestHelper.Hand(g, "TLC_520");
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "BRM_007", (ICharacter)clone.IdEntityDic[target.Id]);
            Assert.Equal(5, tracker.Cost);
            Assert.Equal(4, clone.IdEntityDic[tracker.Id].Cost);
        }

        [Fact]
        public void GearShift_AndAgencyEspionageEachAdvanceTheQuestOnce()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "TLC_513");
            IPlayable quest = Assert.Single(g.Player1.SecretZone);
            CardPlayTestHelper.Hand(g, "CS2_231");
            CardPlayTestHelper.Hand(g, "CS2_231");
            IPlayable tracker = CardPlayTestHelper.Hand(g, "TLC_520");
            CardPlayTestHelper.PlayFromHand(g, "TTN_922");
            Assert.Equal(1, quest[GameTag.QUEST_PROGRESS]);
            Assert.Equal(5, tracker.Cost);
            CardPlayTestHelper.PlayFromHand(g, "WORK_004");
            Assert.Equal(2, quest[GameTag.QUEST_PROGRESS]);
            Assert.Equal(4, tracker.Cost);
        }

        [Fact]
        public void Elekk_ExtraCopyIsAnotherActionButDoesNotTriggerItself()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "TLC_513");
            IPlayable quest = Assert.Single(g.Player1.SecretZone);
            CardPlayTestHelper.Board(g.Player1, "BOT_559");
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_231");
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Assert.Equal(4, quest[GameTag.QUEST_PROGRESS]);
            Assert.Equal(2, CardPlayTestHelper.Hand(g, "TLC_520").Cost);
        }

        [Fact]
        public void EnemyShuffleIntoYourDeckDoesNotCountAsYourAction()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable tracker = CardPlayTestHelper.Hand(g, "TLC_520");
            CardPlayTestHelper.PlayFromHand(g, "TLC_513");
            IPlayable quest = Assert.Single(g.Player1.SecretZone);
            CardPlayTestHelper.Board(g.Player1, "CS2_231");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "LOOT_008");
            Assert.Empty(g.Player1.BoardZone);
            Assert.Equal(6, tracker.Cost);
            Assert.Equal(0, quest[GameTag.QUEST_PROGRESS]);
        }

        [Fact]
        public void TwoPortalTasksInOneHeroPowerAreOneShuffleAction()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable tracker = CardPlayTestHelper.Hand(g, "TLC_520");
            g.Player1.Hero.HeroPower = (HeroPower)Entity.FromCard(g.Player1, Cards.FromId("EDR_445p"));
            int before = g.Player1.DeckZone.Count;
            CardPlayTestHelper.UseHeroPower(g);
            Assert.Equal(before + 2, g.Player1.DeckZone.Count);
            Assert.Equal(5, tracker.Cost);
        }
    }
}
