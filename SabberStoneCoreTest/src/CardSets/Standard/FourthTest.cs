// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class FourthTest
    {
        [Fact]
        public void BloodthistleIllusionist_OneCopyDiesAfterDamage()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "EDR_780");
            Assert.Equal(2, g.Player1.BoardZone.Count);
            CardPlayTestHelper.PlayFromHand(g, "EX1_400");
            Assert.Single(g.Player1.BoardZone);
            Assert.Equal(3, g.Player1.BoardZone[0].Health);
        }

        [Fact]
        public void Heartthrob_SummonsForOverhealAmount()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion m = CardPlayTestHelper.Board(g.Player1, "ETC_339");
            CardPlayTestHelper.UseHeroPower(g, m);
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.Equal(2, Assert.Single(g.Player1.BoardZone, x => x != m).Card.Cost);
        }

        [Fact]
        public void AbductionRay_AddsDiscountedDemonAndRepeat()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "GDB_123");
            IPlayable demon = Assert.Single(g.Player1.HandZone, p => p.Card.Type == CardType.MINION);
            Assert.True(demon.Card.IsRace(Race.DEMON));
            Assert.Equal(System.Math.Max(0, demon.Card.Cost - 2), demon.Cost);
            Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "GDB_123");
        }

        [Fact]
        public void DefiasWannabe_BuffsForEarlierCard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            Minion m = (Minion)CardPlayTestHelper.PlayFromHand(g, "JAIL_909");
            Assert.Equal(3, m.AttackDamage);
            Assert.Equal(3, m.Health);
        }

        [Fact]
        public void DesperateBribe_SummonsThenTransformsFriendlyMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(g, "JAIL_EVENT_102");
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.Equal(2, g.Player2.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => Assert.Equal(3, m.Card.Cost));
            Assert.All(g.Player2.BoardZone, m => Assert.Equal(2, m.Card.Cost));
        }

        [Fact]
        public void TranquilClearing_BuffsAndPutsMinionToSleep()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion m = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            Location location = (Location)CardPlayTestHelper.PlayFromHand(g, "MEND_044");
            LocationAndEnchantFixture.Activate(g, location, m);
            Assert.Equal(7, m.Health);
            Assert.True(m.HasTaunt);
            Assert.Equal(1, m[GameTag.DORMANT]);
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(1, m[GameTag.DORMANT]);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(0, m[GameTag.DORMANT]);
            Assert.Equal(7, m.Health);
            Assert.True(m.HasTaunt);
        }

        [Fact]
        public void SockPuppet_TracksHeroAttack()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion m = CardPlayTestHelper.Board(g.Player1, "MIS_710");
            CardPlayTestHelper.UseHeroPower(g);
            Assert.Equal(2, m.AttackDamage);
        }

        [Fact]
        public void DeepBreath_UsesOtherSpellsForAllThreeTargets()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Hand(g, "CS2_023");
            CardPlayTestHelper.Hand(g, "CS2_008");
            Minion left = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            Minion middle = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            Minion right = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "ONY_006", middle);
            Assert.Equal(4, left.Health);
            Assert.Equal(4, middle.Health);
            Assert.Equal(4, right.Health);
        }

        [Fact]
        public void Overdraft_UnlocksManaAndDealsItsAmount()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            g.Player1.OverloadLocked = 2;
            CardPlayTestHelper.PlayFromHand(g, "SW_114", g.Player2.Hero);
            Assert.Equal(0, g.Player1.OverloadLocked);
            Assert.Equal(28, g.Player2.Hero.Health);
        }

        [Fact]
        public void HoundsOfFury_SummonsTwoDemons()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.PlayFromHand(g, "TIME_443");
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal(3, m.AttackDamage); Assert.Equal(2, m.Health); Assert.True(m.IsRace(Race.DEMON)); });
        }

        [Fact]
        public void HoundsOfFury_AttackLowestHealthEnemyWhenDeckHasNoMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(g.Player1, "CS2_023");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "TIME_443");
            Assert.Equal(1, enemy.Health);
            Assert.Empty(g.Player1.BoardZone);
        }
    }
}
