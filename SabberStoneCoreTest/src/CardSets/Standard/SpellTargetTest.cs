// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class SpellTargetTest
    {
        [Theory]
        [InlineData("END_023", 5, 2, true)]
        [InlineData("CS2_029", 4, 6, false)]
        public void SpellburstRunsAfterTheChosenTargetedSpell(string spell, int cost, int targetDamage, bool frozen)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(game, "GDB_226");
            Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_171");
            Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            game.Player1.UsedMana = 0;

            CardPlayTestHelper.PlayFromHand(game, spell, target);

            Assert.Contains(target, game.Player2.GraveyardZone);
            Assert.Equal(targetDamage, target.Damage);
            Assert.Equal(2, left.Damage);
            Assert.Equal(2, right.Damage);
            Assert.Equal(frozen, left.IsFrozen);
            Assert.Equal(frozen, right.IsFrozen);
            Assert.Equal(2, game.Player2.BoardZone.Count);
            Assert.Equal(cost, game.Player1.UsedMana);
            Assert.Equal(1, game.Player1.NumSpellsPlayedThisGame);
        }

        [Fact]
        public void SpellburstDoesNotRunWhenItsOwnerDiesToTheSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion invader = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_226");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", invader);
            Assert.Contains(invader, game.Player1.GraveyardZone);
            Assert.Equal(2, enemy.Damage); // Only the Deathrattle resolves.
        }

        [Fact]
        public void SpellburstDoesNotRunForTheSpellThatSummonedItsOwner()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion invader = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_226");
            FixtureGameBuilder.Kill(game, invader);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(game, "BRM_017");
            Minion resurrected = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(0, enemy.Damage);
            Assert.Equal(1, resurrected[GameTag.SPELLBURST]);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(2, enemy.Damage);
            Assert.Equal(0, resurrected[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GlacierRacerDamagesTheEnemyFrozenByTheTriggeringSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion racer = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOP_020");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "CS2_024", enemy);
            Assert.Contains(enemy, game.Player2.GraveyardZone);
            Assert.Equal(6, enemy.Damage);
            Assert.Equal(0, racer[GameTag.SPELLBURST]);
        }
    }
}
