// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class RegressionsTest
    {
        [Fact]
        public void PterrordaxEgg_DoesNotStealHealthFromDormantCopies()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion damaged = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            damaged.Damage = 4;
            IPlayable location = CardPlayTestHelper.PlayFromHand(g, "DEEP_019");
            PlayerTask activation = g.Player1.Options().Single(o =>
                o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                ReferenceEquals(o.Source, location) && ReferenceEquals(o.Target, damaged));
            Assert.True(g.Process(activation));
            Minion dormant = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "CS2_182" && m != damaged);
            Assert.Equal(1, dormant[GameTag.DORMANT]);
            Assert.Equal(1, dormant.Health);
            FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "TLC_831"));
            Assert.Contains(dormant, g.Player1.BoardZone);
            Assert.Equal(1, dormant.Health);
            Assert.Equal(4, dormant.Damage);
            Assert.False(dormant.ToBeDestroyed);
            Minion pterrordax = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "TLC_831t");
            Assert.Equal(4, pterrordax.Health);
        }

        [Fact]
        public void Kologarn_RemovesStolenAuraFromOriginalControllerBeforeChangingOwner()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion statue = CardPlayTestHelper.Board(g.Player2, "DMF_082t");
            statue.Health = 12;
            Minion affected = CardPlayTestHelper.Board(g.Player2, "CS2_168");
            g.AuraUpdate();
            Assert.Equal(affected.Card.ATK + 1, affected.AttackDamage);
            Minion kologarn = (Minion)CardPlayTestHelper.PlayFromHand(g, "TTN_330");
            CardPlayTestHelper.Attack(g, kologarn, statue);
            Assert.Contains(statue, g.Player1.HandZone);
            Assert.Equal(affected.Card.ATK, affected.AttackDamage);
            Assert.Empty(g.Player2.BoardZone.Auras);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(g.Hash(), clone.Hash());
        }
    }
}
