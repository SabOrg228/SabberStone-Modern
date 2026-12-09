// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class PetCollectorRegressionTest
    {
        [Fact]
        public void PetCollector_UsesTheBeastsCurrentDeckCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            IPlayable beast = CardPlayTestHelper.Deck(game.Player1, "EX1_534").Single();
            CardPlayTestHelper.PlayFromHand(game, "TOY_805");
            Assert.Equal(5, beast.Cost);
            CardPlayTestHelper.PlayFromHand(game, "ONY_009");
            Assert.Contains(game.Player1.BoardZone, minion => minion.Id == beast.Id);
            Assert.Empty(game.Player1.DeckZone);
        }

        [Fact]
        public void MarkOfScorn_BreaksEqualLowestHealthTiesRandomly()
        {
            var damaged = new System.Collections.Generic.HashSet<int>();
            for (int seed = 0; seed < 8; seed++)
            {
                Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, seed: seed);
                CardPlayTestHelper.Deck(game.Player1, "CS2_008");
                Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
                Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
                CardPlayTestHelper.PlayFromHand(game, "RLK_206");
                Assert.Equal(4, first.Damage + second.Damage);
                damaged.Add(first.Damage == 4 ? 0 : 1);
            }
            Assert.Equal(2, damaged.Count);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(3, 4)]
        [InlineData(9, 10)]
        [InlineData(10, 10)]
        [InlineData(12, 10)]
        public void Draka_DaggerAttackStopsAtThePrintedCap(int otherCards, int attack)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            for (int i = 0; i < otherCards; i++) CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            CardPlayTestHelper.PlayFromHand(game, "REV_940");
            Assert.Equal(attack, game.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void LegendaryInvitation_DiscoversOtherClassLegendariesAndSetsTheChosenCostToZero()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.PlayFromHand(game, "REV_951t");
            Assert.NotNull(game.Player1.Choice);
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
            Assert.All(CardPlayTestHelper.ChoiceCards(game), card =>
            {
                Assert.Equal(CardType.MINION, card.Type);
                Assert.Equal(Rarity.LEGENDARY, card.Rarity);
                Assert.False(Cards.IsClassOrNeutral(card, CardClass.PALADIN));
            });
            IPlayable selected = CardPlayTestHelper.Pick(game);
            Assert.Contains(selected, game.Player1.HandZone);
            Assert.Equal(0, selected.Cost);
        }

        [Fact]
        public void Stonewright_BattlecryPersistsAfterSilenceAndDeathAndClonesIndependently()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion stonewright = (Minion)CardPlayTestHelper.PlayFromHand(game, "REV_921");
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", stonewright);
            CardPlayTestHelper.PlayFromHand(game, "EX1_161", stonewright);
            Game clone = game.Clone(resetRandomSeed: false);
            Minion totem = (Minion)CardPlayTestHelper.PlayFromHand(clone, "EX1_565");
            Assert.Equal(totem.Card.ATK + 2, totem.AttackDamage);
            Assert.Empty(game.Player1.BoardZone);
        }

        [Fact]
        public void Wither_CannotTransferStatsThatTheChosenMinionDoesNotHave()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion first = CardPlayTestHelper.Board(game.Player1, "RLK_650");
            Minion second = CardPlayTestHelper.Board(game.Player1, "RLK_650");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
            target.AttackDamage = 0;
            target.Health = 1;
            CardPlayTestHelper.PlayFromHand(game, "RLK_655", target);
            Assert.Equal(1, first.AttackDamage);
            Assert.Equal(2, first.Health);
            Assert.Equal(1, second.AttackDamage);
            Assert.Equal(1, second.Health);
            Assert.True(target.IsDead);
        }

        [Fact]
        public void BoneFlinger_ActiveBattlecryCanTargetAFriendlyMinion()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion undead = CardPlayTestHelper.Board(game.Player1, "RLK_650");
            FixtureGameBuilder.Kill(game, undead);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "RLK_123", target);
            Assert.Equal(2, target.Damage);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void BoneFlinger_InactiveBattlecryHasNoTargetAndDealsNoDamage()
        {
            Game game = FixtureGameBuilder.NewGame();
            IPlayable card = CardPlayTestHelper.Hand(game, "RLK_123");
            PlayerTask option = Assert.Single(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == card);
            Assert.Null(option.Target);
            Assert.True(game.Process(option));
            Assert.Equal(30, game.Player1.Hero.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void Sanlayn_DealsItsAttackTriggerDamageEvenWhenCombatKillsIt()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion sanlayn = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_220");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_200");
            defender.AttackDamage = 20;
            defender.Health = 20;
            CardPlayTestHelper.PassRound(game);
            game.Player1.Hero.Damage = 10;
            int historyStart = game.PowerHistory.Full.Count;
            CardPlayTestHelper.Attack(game, sanlayn, defender);
            Assert.True(sanlayn.IsDead);
            Assert.Equal(2, game.Player2.Hero.Damage);
            Assert.Equal(System.Math.Max(0, 10 - 2 - sanlayn.Card.ATK), game.Player1.Hero.Damage);
            PowerHistoryTagChange[] changes = game.PowerHistory.Full.Skip(historyStart).OfType<PowerHistoryTagChange>().ToArray();
            int faceDamage = System.Array.FindIndex(changes, e => e.EntityId == game.Player2.Hero.Id && e.Tag == GameTag.DAMAGE && e.Value == 2);
            int combatDamage = System.Array.FindIndex(changes, e => e.EntityId == sanlayn.Id && e.Tag == GameTag.DAMAGE && e.Value == 20);
            Assert.InRange(faceDamage, 0, changes.Length - 1);
            Assert.InRange(combatDamage, 0, changes.Length - 1);
            Assert.True(faceDamage < combatDamage);
        }

        [Fact]
        public void Banner_LosingRevealsPreserveTheOrderAndEntitiesInBothDecks()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            IPlayable[] own = CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168", "CS2_168", "CS2_168").ToArray();
            IPlayable[] opponent = CardPlayTestHelper.Deck(game.Player2, "CS2_200", "CS2_182").ToArray();
            CardPlayTestHelper.PlayFromHand(game, "REV_931");
            Assert.Empty(game.Player1.HandZone);
            Assert.Equal(own.Select(p => p.Id), game.Player1.DeckZone.Select(p => p.Id));
            Assert.Equal(opponent.Select(p => p.Id), game.Player2.DeckZone.Select(p => p.Id));
        }
    }
}
