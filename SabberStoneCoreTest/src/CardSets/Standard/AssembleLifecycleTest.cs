// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class AssembleLifecycleTest
    {
        private static void Pick(Game g) => Assert.True(g.Process(g.CurrentPlayer.Options()
            .First(o => o.PlayerTaskType == PlayerTaskType.CHOOSE)));
        private static void End(Game g) => Assert.True(g.Process(g.CurrentPlayer.Options()
            .Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));

        [Fact]
        public void AssembleChoice_CloneRetainsRecipeAndIndependentHand()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "BE_044");
            Game clone = g.Clone(resetRandomSeed: false, history: g.History);
            Assert.Equal(g.Hash(), clone.Hash());
            Pick(clone);
            Minion result = Assert.IsType<Minion>(Assert.Single(clone.Player1.HandZone));
            Assert.Equal(4, result.Cost);
            Assert.Equal(1, result[(GameTag)4957]);
            Assert.Empty(g.Player1.HandZone);
            Assert.NotNull(g.Player1.Choice);
            Pick(g);
            Assert.Equal(result.Card.Id, Assert.Single(g.Player1.HandZone).Card.Id);
            foreach (var entity in g.IdEntityDic)
                if (clone.IdEntityDic.TryGetValue(entity.Key, out IPlayable other))
                    Assert.True(entity.Value[GameTag.ZONE] == other[GameTag.ZONE],
                        $"entity {entity.Key} {entity.Value.Card.Id}: original zone tag {entity.Value[GameTag.ZONE]}, clone {other[GameTag.ZONE]}");
            Assert.Equal(g.Hash(), clone.Hash());
        }

        [Fact]
        public void Mindflayer_AssetCaptureResurrectsTheAssembledDefinition_AfterClone()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "BE_044");
            Pick(g);
            Minion assembled = Assert.IsType<Minion>(Assert.Single(g.Player1.HandZone));
            CardPlayTestHelper.Play(g, assembled);
            End(g);
            Minion kaahrj = (Minion)CardPlayTestHelper.PlayFromHand(g, "DRG_308", assembled);
            Assert.Equal(assembled.Card.AssetId, kaahrj[GameTag.TAG_SCRIPT_DATA_NUM_1]);
            End(g);
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "CS2_029", (Minion)clone.IdEntityDic[kaahrj.Id]);
            Minion copy = Assert.Single(clone.Player2.BoardZone.GetAll());
            Assert.Equal(assembled.Card.Id, copy.Card.Id);
            Assert.Equal(assembled.Card.Text, copy.Card.Text);
            Assert.Same(assembled.Card.Power, copy.Card.Power);
            Assert.Equal(1, copy[(GameTag)4957]);
            Assert.Contains(kaahrj, g.Player2.BoardZone);
        }
    }
}
