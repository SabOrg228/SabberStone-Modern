// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class TechDependenciesTest
    {
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(7)]
        public void BunkerSergeant_RequiresTwoEnemies_DealsExactlyOneToEach(int count)
        {
            Game g = FixtureGameBuilder.NewGame();
            for (int i = 0; i < count; i++) CardPlayTestHelper.Board(g.Player2, "CS2_120");
            Minion own = CardPlayTestHelper.Board(g.Player1, "CS2_120");
            CardPlayTestHelper.Board(g.Player1, "EX1_012");
            Minion sergeant = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_126");
            Assert.All(g.Player2.BoardZone, m => Assert.Equal(count >= 2 ? 1 : 0, m.Damage));
            Assert.Equal(0, own.Damage);
            Assert.Equal(2, sergeant.AttackDamage);
            Assert.Equal(4, sergeant.Health);
            Assert.Equal(30, g.Player2.Hero.Health);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void GolakkaGlutton_DestroysEitherPlayersBeastAndGainsOneOne(bool friendly)
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion beast = CardPlayTestHelper.Board(friendly ? g.Player1 : g.Player2, "CS2_120");
            beast.HasDivineShield = true;
            Minion glutton = (Minion)CardPlayTestHelper.PlayFromHand(g, "DED_523", beast);
            Assert.IsType<GraveyardZone>(beast.Zone);
            Assert.Equal(3, glutton.AttackDamage);
            Assert.Equal(4, glutton.Health);
        }

        [Fact]
        public void GolakkaGlutton_WithoutBeastHasNoTargetOrBonus()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player2, "CS2_182");
            IPlayable card = CardPlayTestHelper.Hand(g, "DED_523");
            var options = g.Player1.Options().Where(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == card).ToArray();
            Assert.NotEmpty(options);
            Assert.All(options, o => Assert.Null(o.Target));
            CardPlayTestHelper.Play(g, card);
            Assert.Equal(2, ((Minion)card).AttackDamage);
            Assert.Equal(3, ((Minion)card).Health);
        }

        [Fact]
        public void DemolitionRenovator_BasePrintingDestroysEnemyLocation()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.EndTurn(g);
            Location location = LocationAndEnchantFixture.PlayLocation(g, "WON_103");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "REV_023", location);
            Assert.IsType<GraveyardZone>(location.Zone);
            Assert.Single(g.Player1.BoardZone);
        }

        [Fact]
        public void DemolitionRenovator_WithoutEnemyLocationCanBePlayedAndTraded()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable card = CardPlayTestHelper.Hand(g, "REV_023");
            Assert.Contains(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.TRADE && o.Source == card);
            CardPlayTestHelper.Play(g, card);
            Assert.Equal(3, ((Minion)card).AttackDamage);
            Assert.Equal(3, ((Minion)card).Health);
        }

        [Fact]
        public void DemolitionRenovator_TradeUsesOneManaAndReturnsTheSameCardToTheDeck()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            IPlayable card = CardPlayTestHelper.Hand(g, "REV_023");
            PlayerTask trade = g.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.TRADE && o.Source == card);
            Assert.True(g.Process(trade));
            Assert.Same(card, Assert.Single(g.Player1.DeckZone));
            Assert.Equal("CS2_182", Assert.Single(g.Player1.HandZone).Card.Id);
            Assert.Equal(1, g.Player1.UsedMana);
        }

        [Fact]
        public void MimironCandidatePool_AllThirtyFourPrintedVersionsHaveWorkingDefinitions()
        {
            string[] ids = ("EX1_544 NEW1_017 DRG_401 EX1_066 FP1_017 LOOT_111 SCH_713 TRL_514 UNG_807 " +
                "AV_126 AV_138 CS2_203 DED_523 DRG_068 DRG_071 EX1_590 LOOT_132 REV_023 REV_378 " +
                "TSC_926 AV_135 EX1_002 EX1_005 OG_254 BOT_540 BT_729 CFM_652 DRG_069 EX1_085 " +
                "GIL_623 REV_946 GIL_124 ICC_701 GVG_121").Split(' ');
            Assert.Equal(34, ids.Distinct().Count());
            Assert.All(ids, id => Assert.True(Cards.FromId(id).Implemented, id));
        }

        [Fact]
        public void WasteWarden_HitsTargetAndSameTribeOnBothBoardsExactlyOnce()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_120");
            Minion own = CardPlayTestHelper.Board(g.Player1, "CS2_120");
            Minion unrelated = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "BT_729", target);
            Assert.IsType<GraveyardZone>(target.Zone);
            Assert.IsType<GraveyardZone>(own.Zone);
            Assert.Equal(0, unrelated.Damage);
            Assert.Equal(30, g.Player1.Hero.Health);
            Assert.Equal(30, g.Player2.Hero.Health);
        }

        [Fact]
        public void WasteWarden_TribalDamageDoesNotReceiveSpellDamage()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player1, "EX1_012");
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_201");
            Minion other = CardPlayTestHelper.Board(g.Player1, "CS2_201");
            CardPlayTestHelper.PlayFromHand(g, "BT_729", target);
            Assert.Equal(3, target.Damage);
            Assert.Equal(3, other.Damage);
        }

        [Fact]
        public void WasteWarden_TribeLessTargetDoesNotMatchOtherTribeLessMinions()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            Minion other = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "BT_729", target);
            Assert.Equal(3, target.Damage);
            Assert.Equal(0, other.Damage);
        }

        [Fact]
        public void WasteWarden_MatchesBothTribesWithoutDoubleHittingDualTribeMinions()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion dual = CardPlayTestHelper.Board(g.Player2, "AT_123");
            Minion dragon = CardPlayTestHelper.Board(g.Player1, "EX1_572");
            Minion undead = CardPlayTestHelper.Board(g.Player1, "FP1_012");
            CardPlayTestHelper.PlayFromHand(g, "BT_729", dual);
            Assert.Equal(3, dual.Damage);
            Assert.Equal(3, dragon.Damage);
            Assert.Equal(3, undead.Damage);
        }

        [Fact]
        public void WasteWarden_AllTribesTargetMatchesTypedMinionsButNotTribeLessOnes()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion all = CardPlayTestHelper.Board(g.Player2, "GIL_681");
            Minion beast = CardPlayTestHelper.Board(g.Player1, "CS2_201");
            Minion neutral = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "BT_729", all);
            Assert.Equal(3, all.Damage);
            Assert.Equal(3, beast.Damage);
            Assert.Equal(0, neutral.Damage);
        }

        [Fact]
        public void BunkerSergeant_DormantMinionAndLocationDoNotCountTowardsThreshold()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_120");
            CardPlayTestHelper.Board(g.Player2, "SW_077");
            CardPlayTestHelper.EndTurn(g);
            LocationAndEnchantFixture.PlayLocation(g, "WON_103");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "AV_126");
            Assert.Equal(0, enemy.Damage);
        }
    }
}
