// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class SuffocatingShadowsTest
    {
        [Fact]
        public void SuffocatingShadows_DestroysEnemyMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "REV_239");
            Assert.Contains(target, g.Player2.GraveyardZone);
        }

        [Fact]
        public void Sesselie_DrawsAndDiscountsMinionOnDeath()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            Minion m = CardPlayTestHelper.Board(g.Player1, "REV_319");
            FixtureGameBuilder.Kill(g, m);
            IPlayable card = Assert.Single(g.Player1.HandZone);
            Assert.Equal("CS2_182", card.Card.Id);
            Assert.Equal(0, card.Cost);
        }

        [Fact]
        public void Darkhan_DamagesEnemyAndHealsHero()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "CS2_062");
            CardPlayTestHelper.Board(g.Player1, "RLK_539");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(30, g.Player1.Hero.Health);
            Assert.Equal(21, g.Player2.Hero.Health);
        }

        [Fact]
        public void Plaguespreader_TransformsOpponentHandMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
            Minion m = CardPlayTestHelper.Board(g.Player1, "RLK_831");
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", m);
            Assert.Equal("RLK_831", Assert.Single(g.Player2.HandZone).Card.Id);
        }

        [Fact]
        public void BlessingOfAuthority_BuffsButCannotAttackHero()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion m = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "SCH_138", m);
            Assert.Equal(12, m.AttackDamage);
            Assert.Equal(13, m.Health);
            Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == m && o.Target == g.Player2.Hero);
        }

        [Fact]
        public void Commencement_SummonsAndProtectsDeckMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "SCH_533");
            Minion m = Assert.Single(g.Player1.BoardZone);
            Assert.Equal("CS2_182", m.Card.Id);
            Assert.True(m.HasTaunt);
            Assert.True(m.HasDivineShield);
        }

        [Fact]
        public void TwilightRunner_DrawsTwoWhenAttacking()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182");
            Minion m = CardPlayTestHelper.Board(g.Player1, "SCH_616");
            CardPlayTestHelper.Attack(g, m, g.Player2.Hero);
            Assert.Equal(2, g.Player1.HandZone.Count);
        }

        [Fact]
        public void TinyToys_SummonsFourFiveCostMinionsAsTwoTwo()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN, seed: 251953);
            CardPlayTestHelper.PlayFromHand(g, "SW_034");
            Assert.Equal(4, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal(5, m.Card.Cost); Assert.Equal(2, m.AttackDamage); Assert.Equal(2, m.Health); });
        }

        [Fact]
        public void Felgorger_DrawsAndDiscountsFelSpell()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(g.Player1, "BT_235", "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "SW_043");
            IPlayable spell = Assert.Single(g.Player1.HandZone);
            Assert.Equal("BT_235", spell.Card.Id);
            Assert.Equal(3, spell.Cost);
        }

        [Fact]
        public void Liferender_DealsSixWhenHealthChanged()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "CS2_062");
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "TIME_614", target);
            Assert.Equal(1, target.Health);
        }

        [Fact]
        public void Liferender_DoesNotTriggerWhenArmorAbsorbsDamage()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            g.Player1.Hero.Armor = 5;
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player1.Hero);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "TIME_614");
            Assert.Equal(7, target.Health);
        }

        [Fact]
        public void Liferender_DoesNotCarryHealthChangeIntoNextTurn()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player1.Hero);
            CardPlayTestHelper.PassRound(g);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "TIME_614");
            Assert.Equal(7, target.Health);
        }

        [Fact]
        public void Liferender_RecognizesHealing()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            g.Player1.Hero.Damage = 3;
            CardPlayTestHelper.UseHeroPower(g, g.Player1.Hero);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "TIME_614", target);
            Assert.Equal(1, target.Health);
        }
    }
}
