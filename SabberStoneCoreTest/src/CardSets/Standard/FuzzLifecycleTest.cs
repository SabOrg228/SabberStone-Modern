// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class FuzzLifecycleTest
    {
        [Theory]
        [InlineData(0, 3)]
        [InlineData(3, 0)]
        public void Rin_DeckDestructionStopsWhenNoTopCardRemains(int deckSize, int fatigueDamage)
        {
            Game game = BoardAndWeaponFixture.NewGame();
            Minion rin = FixtureGameBuilder.PlayMinion(game, "ETC_071");
            CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Wisp, deckSize).ToArray());
            CardPlayTestHelper.Deck(game.Player2, Enumerable.Repeat(BoardAndWeaponFixture.Raider, deckSize).ToArray());
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, rin);
            Assert.Empty(game.Player1.DeckZone);
            Assert.Empty(game.Player2.DeckZone);
            Assert.Empty(game.Player1.HandZone);
            Assert.Empty(game.Player2.HandZone);
            Assert.Equal(fatigueDamage, game.Player1.Hero.Damage);
            Assert.Equal(fatigueDamage, game.Player2.Hero.Damage);
        }

        [Fact]
        public void AlarmOMatic_QueuedSwapCannotRunAfterMimironDestroysItsSource()
        {
            Game game = BoardAndWeaponFixture.NewGame();
            CardPlayTestHelper.Board(game.Player1, "GVG_111");
            Minion alarm = CardPlayTestHelper.Board(game.Player1, "JAIL_502");
            CardPlayTestHelper.Board(game.Player1, "GVG_058");
            CardPlayTestHelper.Deck(game.Player2, "GAME_005", "GAME_005");
            IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
            CardPlayTestHelper.PassRound(game);
            Assert.Contains(alarm, game.Player1.GraveyardZone);
            Assert.Equal("GVG_111t", Assert.Single(game.Player1.BoardZone).Card.Id);
            Assert.Contains(yeti, game.Player2.HandZone);
            Assert.DoesNotContain(game.Player2.HandZone, p => p.Card.Id == "JAIL_502");
        }
    }
}
