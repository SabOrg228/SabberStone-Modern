// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class NextTest
    {
        [Fact]
        public void Umbraclaw_ImbuesOnDeath()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion m = CardPlayTestHelper.Board(g.Player1, "EDR_227");
            FixtureGameBuilder.Kill(g, m);
            Assert.Equal(1, g.Player1[GameTag.IMBUE_COUNT]);
        }

        [Fact]
        public void EndtimeSurvivor_BuffsAfterHeroDamage()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "CS2_062");
            Minion m = (Minion)CardPlayTestHelper.PlayFromHand(g, "END_019");
            Assert.Equal(m.Card[GameTag.ATK] + 3, m.AttackDamage);
            Assert.Equal(m.Card[GameTag.HEALTH] + 3, m.Health);
        }

        [Fact]
        public void CrazedConductor_TakesFatigueAndSummonsImp()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "ETC_070");
            Assert.Equal(29, g.Player1.Hero.Health);
            Assert.Equal(1, g.Player1.Hero.Fatigue);
            Minion imp = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "ETC_070t");
            Assert.Equal(3, imp.AttackDamage);
            Assert.Equal(3, imp.Health);
        }

        [Fact]
        public void DrumCircle_SummonsFiveTreants()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(g, "ETC_373", null, 1);
            Assert.Equal(5, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal("ETC_373t", m.Card.Id); Assert.Equal(2, m.AttackDamage); Assert.Equal(2, m.Health); });
        }

        [Fact]
        public void MoonstoneMauler_ShufflesThreeAsteroids()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "GDB_435");
            Assert.Equal(3, g.Player1.DeckZone.Count(p => p.Card.Id == "GDB_430"));
        }

        [Fact]
        public void IncriminatingPsychic_CopiesOpponentHandOnDeath()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
            CardPlayTestHelper.Hand(g, "CS2_023", g.Player2);
            Minion m = CardPlayTestHelper.Board(g.Player1, "MAW_022");
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", m);
            Assert.Equal(new[] { "CS2_023", "CS2_182" }, g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id));
        }

        [Fact]
        public void NurturingNature_BuffsBothBeasts()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_125");
            Minion hand = (Minion)CardPlayTestHelper.Hand(g, "CS2_125");
            CardPlayTestHelper.PlayFromHand(g, "MEND_305", target);
            Assert.Equal(5, target.AttackDamage);
            Assert.Equal(5, target.Health);
            Assert.Equal(5, hand.AttackDamage);
            Assert.Equal(5, hand.Health);
        }

        [Fact]
        public void SafetyExpert_ShufflesThreeBombsOnDeath()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.ClearDeck(g.Player2);
            Minion m = CardPlayTestHelper.Board(g.Player1, "MIS_711");
            FixtureGameBuilder.Kill(g, m);
            Assert.Equal(3, g.Player2.DeckZone.Count(p => p.Card.Id == "BOT_511t"));
        }

        [Fact]
        public void LightmawNetherdrake_DamagesOthersWhenHoldingBothSchools()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Hand(g, "CS1_130");
            CardPlayTestHelper.Hand(g, "CS2_234");
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "ONY_026");
            Assert.Equal(2, target.Health);
        }

        [Fact]
        public void Deathborne_SummonsSkeletonForKilledMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(g.Player2, "CS2_125");
            CardPlayTestHelper.Board(g.Player2, "CS2_059");
            CardPlayTestHelper.PlayFromHand(g, "REV_840");
            Minion skeleton = Assert.Single(g.Player1.BoardZone);
            Assert.Equal("REV_845", skeleton.Card.Id);
            Assert.Equal(2, skeleton.AttackDamage);
            Assert.Equal(2, skeleton.Health);
        }
    }
}
