// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class ProvokeTest
    {
        [Fact]
        public void Provoke_ForcesFrozenAndCannotAttackMinionsToFightFriendlyTarget()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            var target = CardPlayTestHelper.Board(game.Player1, "EX1_572");
            var frozen = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            frozen.IsFrozen = true;
            var cantAttack = CardPlayTestHelper.Board(game.Player2, "EX1_045");
            Assert.True(cantAttack.CantAttack);
            var spell = CardPlayTestHelper.Hand(game, "SW_023");
            Assert.Null(CardPlayTestHelper.PlayOption(game, spell, frozen));
            Assert.Null(CardPlayTestHelper.PlayOption(game, spell, game.Player1.Hero));
            CardPlayTestHelper.Play(game, spell, target);
            Assert.Equal(8, target.Damage);
            Assert.Equal(4, frozen.Damage);
            Assert.Equal(4, cantAttack.Damage);
        }

        [Fact]
        public void Provoke_StopsWhenTargetDies()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            var target = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            var first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            var second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "SW_023", target);
            Assert.DoesNotContain(target, game.Player1.BoardZone);
            Assert.Equal(1, first.NumAttacksThisTurn);
            Assert.Equal(0, second.NumAttacksThisTurn);
        }

        [Fact]
        public void Provoke_AttacksByArrivalOrderRatherThanBoardPosition()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            var target = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            var older = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            var newer = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_182"));
            game.Player2.BoardZone.Add(newer, 0);
            Assert.Same(newer, game.Player2.BoardZone[0]);
            Assert.True(older.OrderOfPlay < newer.OrderOfPlay);
            CardPlayTestHelper.PlayFromHand(game, "SW_023", target);
            Assert.Equal(1, older.NumAttacksThisTurn);
            Assert.Equal(0, newer.NumAttacksThisTurn);
        }

        [Fact]
        public void Provoke_ZeroAttackMinionStillFights()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            var target = CardPlayTestHelper.Board(game.Player1, "EX1_572");
            var doomsayer = CardPlayTestHelper.Board(game.Player2, "NEW1_021");
            CardPlayTestHelper.PlayFromHand(game, "SW_023", target);
            Assert.Equal(0, target.Damage);
            Assert.Equal(1, doomsayer.NumAttacksThisTurn);
            Assert.Equal(4, doomsayer.Damage);
        }

        [Fact]
        public void Provoke_StillTradesWithoutFriendlyMinions()
        {
            var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029");
            var spell = CardPlayTestHelper.Hand(game, "SW_023");
            var trade = game.Player1.Options().Single(p => p.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(p.Source, spell));
            Assert.True(game.Process(trade));
            Assert.Contains(spell, game.Player1.DeckZone);
            Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
        }
    }
}
