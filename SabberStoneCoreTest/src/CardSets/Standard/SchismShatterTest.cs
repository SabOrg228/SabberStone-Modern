// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class SchismShatterTest
    {
        private static Game DrawSchism(int fillers)
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            for (int i = 0; i < fillers; i++) CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Wisp);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Wisp, "CATA_306");
            CardPlayTestHelper.PassRound(game);
            return game;
        }

        [Fact]
        public void Schism_DrawUsesNativeHalfIdsAndEachHalfHasItsOwnEffect()
        {
            Game game = DrawSchism(1);
            Assert.Equal(new[] { "CATA_306t1", BoardAndWeaponFixture.Wisp, "CATA_306t2" },
                game.Player1.HandZone.Select(p => p.Card.Id).ToArray());
            Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            IPlayable left = game.Player1.HandZone.First(p => p.Card.Id == "CATA_306t1");
            IPlayable right = game.Player1.HandZone.First(p => p.Card.Id == "CATA_306t2");
            Assert.Equal(4, left.Cost);
            Assert.Equal(4, right.Cost);
            CardPlayTestHelper.Play(game, left, target);
            Assert.Equal(6, target.AttackDamage);
            Assert.Equal(8, target.Health);
            Assert.True(target.CantBeTargetedBySpells);
            Assert.Single(game.Player1.BoardZone);
            Assert.False(right.IsValidPlayTarget(target));
            Minion other = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            CardPlayTestHelper.Play(game, right, other);
            Assert.Equal(3, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == BoardAndWeaponFixture.Croc), m =>
            {
                Assert.Equal(2, m.AttackDamage);
                Assert.Equal(3, m.Health);
            });
            Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == BoardAndWeaponFixture.Croc));
            Assert.Equal(8, game.Player1.UsedMana);
        }

        [Fact]
        public void Schism_NativeHalvesMergeWhenTheMiddleCardIsPlayed()
        {
            Game game = DrawSchism(1);
            Assert.Equal(3, game.Player1.HandZone.Count);
            CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Wisp));
            IPlayable combined = Assert.Single(game.Player1.HandZone);
            Assert.Equal("CATA_306", combined.Card.Id);
            Assert.Equal(0, combined[GameTag.SHATTER]);
            Assert.Equal(4, combined.Cost);
            Minion target = game.Player1.BoardZone[0];
            CardPlayTestHelper.Play(game, combined, target);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, m =>
            {
                Assert.Equal(3, m.AttackDamage);
                Assert.Equal(4, m.Health);
            });
        }
    }
}
