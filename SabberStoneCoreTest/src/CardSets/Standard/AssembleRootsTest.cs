// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class AssembleRootsTest
    {
        private static void Pick(Game g) => Assert.True(g.Process(g.CurrentPlayer.Options()
            .First(o => o.PlayerTaskType == PlayerTaskType.CHOOSE)));

        [Theory]
        [InlineData("BE_044", CardClass.MAGE)]
        [InlineData("BE_045", CardClass.PRIEST)]
        [InlineData("BE_087", CardClass.WARLOCK)]
        [InlineData("BE_114", CardClass.SHAMAN)]
        [InlineData("BE_229", CardClass.PALADIN)]
        [InlineData("BE_257", CardClass.MAGE)]
        [InlineData("BE_262", CardClass.DEMONHUNTER)]
        [InlineData("BE_553", CardClass.HUNTER)]
        [InlineData("BE_571", CardClass.DEATHKNIGHT)]
        [InlineData("BE_702", CardClass.ROGUE)]
        [InlineData("BE_740", CardClass.WARRIOR)]
        [InlineData("BE_851", CardClass.DRUID)]
        public void Root_LegalPlayCreatesMinionWithPrimaryConstraintAndPrintedFollowup(string id, CardClass heroClass)
        {
            Game g = FixtureGameBuilder.NewGame(heroClass);
            if (id == "BE_702") CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            IPlayable source = CardPlayTestHelper.PlayFromHand(g, id);
            Minion primary = Assert.IsType<Minion>(g.IdEntityDic[source[(GameTag)4694]]);
            Assert.InRange(g.Player1.Choice.Choices.Count, 1, 4);
            if (id == "BE_044") Assert.Equal(4, primary.Card.Cost);
            if (id == "BE_045") Assert.InRange(primary.Card.Cost, 0, 3);
            if (id == "BE_262") Assert.Equal(1, primary.Card.Cost);
            if (id == "BE_553") Assert.True(primary.IsRace(Race.MECHANICAL));
            if (id == "BE_571") Assert.True(primary.Card.Deathrattle);
            if (id == "BE_740") Assert.True(primary.Card.Taunt);
            if (id == "BE_851") Assert.True(primary.IsRace(Race.BEAST));
            if (id == "BE_229") Assert.Contains("end of your turn", primary.Card.Text);
            Pick(g);
            Minion assembled = Assert.Single(g.Player1.HandZone.OfType<Minion>());
            Assert.Equal(primary.Card.ATK + (id == "BE_571" || id == "BE_740" ? 2 : 0), assembled.AttackDamage);
            Assert.Equal(primary.Card.Health + (id == "BE_571" ? 2 : id == "BE_740" ? 3 : 0), assembled.Health);
            Assert.Equal(System.Math.Max(0, primary.Cost - (id == "BE_114" ? 2 : 0)), assembled.Cost);
            Assert.Equal(1, assembled[(GameTag)4957]);
            Assert.NotEqual(primary.Card.Id, assembled.Card.Id);
            if (id == "BE_087")
            {
                Assert.Equal(2, g.Player1.BoardZone.Count);
                Assert.All(g.Player1.BoardZone, m => { Assert.True(m.HasTaunt); Assert.Equal(3, m.Health); });
            }
            if (id == "BE_553") Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "BE_553t");
        }

        [Fact]
        public void Shadowcrafter_WithoutComboDoesNotAssemble()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "BE_702");
            Assert.Null(g.Player1.Choice);
            Assert.Empty(g.Player1.HandZone);
            Assert.Equal(2, g.Player1.UsedMana);
        }
    }
}
