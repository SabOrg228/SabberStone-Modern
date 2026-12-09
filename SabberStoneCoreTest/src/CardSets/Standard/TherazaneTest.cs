// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Therazane → Solar Eclipse → spell is not pinned: no server replay, uses the simulator's existing result.
    public class TherazaneTest
    {
        [Fact]
        public void Therazane_RepeatsFirstSpellOfEachSchoolOnly()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(28, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            Assert.Equal(15, game.Player2.Hero.Health);
        }

        [Fact]
        public void Therazane_StacksMultiplicativelyWithSolarEclipse()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(game, "DMF_058");
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(26, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(25, game.Player2.Hero.Health);
        }

        [Fact]
        public void Therazane_TwoCopiesDoNotMultiplyEachOther()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_029", "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(28, game.Player2.Hero.Health);
        }

        [Fact]
        public void Therazane_NoSchoolSpellDoesNotConsumeAnySchool()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
            var yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            CardPlayTestHelper.PlayFromHand(game, "CS2_072", yeti);
            Assert.Equal(2, yeti.Damage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(28, game.Player2.Hero.Health);
        }

        [Fact]
        public void Therazane_AutomaticallyCastSpellConsumesSchool()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_008");
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            var caster = CardPlayTestHelper.PlayFromHand(game, "TLC_438");
            Assert.DoesNotContain(caster, game.Player1.BoardZone);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(29, game.Player2.Hero.Health);
        }

        [Fact]
        public void Therazane_CloneConsumesSchoolIndependently()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "CS2_008", clone.Player2.Hero);
            Assert.Equal(28, clone.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(28, game.Player2.Hero.Health);
        }

        // a repeat from Solar Eclipse or Therazane gives FIR_918 one tick.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Therazane_RepeatedSpellCountsOnceForLight(bool solar)
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
            if (solar) CardPlayTestHelper.PlayFromHand(game, "DMF_058");
            CardPlayTestHelper.PlayFromHand(game, "BE_337");
            var light = CardPlayTestHelper.Hand(game, "FIR_918");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(2, light[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        }
    }
}
