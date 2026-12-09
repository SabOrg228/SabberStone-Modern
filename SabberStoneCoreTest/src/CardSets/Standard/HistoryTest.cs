// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class HistoryTest
    {
        [Fact]
        public void HealingHistory_RecordsActualMinionHealingAndExpiresNextTurn()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            target.Damage = 2;
            CardPlayTestHelper.PlayFromHand(game, "CS2_117", target);
            Assert.Equal(0, target.Damage);
            Assert.Equal(2, game.Player1.AmountHealedThisTurn);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, game.Player1.AmountHealedThisTurn);
        }

        [Fact]
        public void DrawHistory_RecordsBothDrawsWithoutMarkingCreatedCards()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182");
            IPlayable created = CardPlayTestHelper.Hand(game, "CS2_119");
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            Assert.Equal(0, created[(GameTag)90972]);
            foreach (IPlayable card in game.Player1.HandZone)
                if (card != created)
                    Assert.Equal(game.Turn, card[(GameTag)90972]);
            Assert.Equal(3, game.Player1.HandZone.Count);
        }

        [Fact]
        public void Saidan_TemporaryAttackBonusExpiresInFull()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
            Minion saidan = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_345");
            int initial = saidan.AttackDamage;
            CardPlayTestHelper.PlayFromHand(game, "EX1_046", saidan);
            Assert.Equal(initial + 4, saidan.AttackDamage);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(initial, saidan.AttackDamage);
        }

        [Fact]
        public void Saidan_SilenceRemovesBothHalvesOfTheBuff()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
            Minion saidan = CardPlayTestHelper.Board(game.Player1, "AV_345");
            int initialAttack = saidan.AttackDamage;
            int initialHealth = saidan.Health;

            CardPlayTestHelper.PlayFromHand(game, "EX1_046", saidan);
            Assert.Equal(initialAttack + 4, saidan.AttackDamage);

            CardPlayTestHelper.PlayFromHand(game, "EX1_332", saidan);

            Assert.Equal(saidan.Card.ATK, saidan.AttackDamage);
            Assert.Equal(saidan.Card.Health, saidan.Health);
            Assert.Equal(initialAttack, saidan.AttackDamage);
            Assert.Equal(initialHealth, saidan.Health);
        }
    }
}
