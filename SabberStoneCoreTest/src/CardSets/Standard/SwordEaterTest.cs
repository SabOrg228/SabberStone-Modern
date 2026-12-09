// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class SwordEaterTest
    {
        [Fact]
        public void SwordEater_EquipsSword()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion eater = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_521");
            Assert.True(eater.HasTaunt);
            Assert.Equal("DMF_521t", game.Player1.Hero.Weapon.Card.Id);
            Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void CenarionWard_GainsArmorAndSummonsEightCostMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(game, "DMF_732");
            Assert.Equal(8, game.Player1.Hero.Armor);
            RandomCostSummonAssertions.AssertRandomCostMinions(
                game.Player1.BoardZone.ToArray(), expectedCount: 1, cost: 8, "Cenarion Ward");
        }

        [Fact]
        public void OmenOfTheEnd_DestroysFiveTopCardsWhenDeckEmpty()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.ClearDeck(game.Player1);
            var cards = CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "END_035");
            Assert.Single(game.Player2.DeckZone);
            Assert.Same(cards[0], game.Player2.DeckZone.Single());
        }

        [Fact]
        public void OutfitTailor_GivesOwnStatsToTarget()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion tailor = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_420", target);
            Assert.Equal(4 + tailor.AttackDamage, target.AttackDamage);
            Assert.Equal(5 + tailor.Health, target.Health);
        }

        [Fact]
        public void ScavengingFlytrap_GainsAttackOfDeadMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion flytrap = (Minion)CardPlayTestHelper.PlayFromHand(game, "EDR_484");
            Minion victim = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            int before = flytrap.AttackDamage;
            FixtureGameBuilder.Kill(game, victim);
            Assert.Equal(before + 4, flytrap.AttackDamage);
        }

        [Fact]
        public void ShadowChord_DestroysMinionReducedToZeroAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_181");
            Assert.Equal(4, target.AttackDamage);
            Assert.Equal(7, target.Health);
            CardPlayTestHelper.PlayFromHand(game, "ETC_305", target);
            Assert.Contains(target, game.Player2.GraveyardZone);
        }

        [Fact]
        public void Lightshow_DamagesEnemyHeroWithBothBeams()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "ETC_528");
            Assert.Equal(26, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "ETC_528");
            Assert.Equal(20, game.Player2.Hero.Health);
        }

        [Fact]
        public void OmenOfTheEnd_DoesNothingWhenDeckIsNotEmpty()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "END_035");
            Assert.Equal(2, game.Player2.DeckZone.Count);
        }

        [Fact]
        public void ImpendingCatastrophe_DrawsForEachImp()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Board(game.Player1, "CS2_059");
            CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "REV_245");
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Single(game.Player1.DeckZone);
        }

        [Fact]
        public void FirstContact_SummonsTwoOneCostMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "GDB_864");
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion => Assert.Equal(1, minion.Card.Cost));
        }

        [Fact]
        public void Onyxia_FillsBoardAtEndOfTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_032");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(7, game.Player1.BoardZone.Count);
            Assert.Equal(6, game.Player1.BoardZone.Count(m => m.AttackDamage == 1 && m.Health == 1));
        }

        [Fact]
        public void ImpendingCatastrophe_DrawsOneWithoutImps()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "REV_245");
            Assert.Single(game.Player1.HandZone);
            Assert.Single(game.Player1.DeckZone);
        }
    }

    internal static class RandomCostSummonAssertions
    {
        internal static void AssertRandomCostMinions(Minion[] summoned, int expectedCount, int cost, string scenario)
        {
            // A random Colossal summon also creates its metadata-defined appendages.
            Minion[] mainMinions = summoned.Where(minion => !minion.Card.ColossalLimb).ToArray();
            Minion[] appendages = summoned.Where(minion => minion.Card.ColossalLimb).ToArray();
            string details = string.Join("; ", summoned.Select(minion =>
                $"{minion.Card.Id}(cost={minion.Card.Cost}, colossal={minion.Card.Colossal}, limb={minion.Card.ColossalLimb}, appendages=[{string.Join(",", minion.Card.ColossalAppendages)}], creator={minion[GameTag.DISPLAYED_CREATOR]})"));

            Assert.True(mainMinions.Length == expectedCount,
                $"{scenario}: expected {expectedCount} main {cost}-Cost minions; got {mainMinions.Length}. Board additions: {details}");
            Assert.All(mainMinions, minion => Assert.Equal(cost, minion.Card.Cost));
            Assert.Equal(mainMinions.Sum(minion => minion.Card.ColossalAppendages.Count), appendages.Length);

            foreach (Minion main in mainMinions)
            {
                string[] expected = main.Card.ColossalAppendages.OrderBy(id => id).ToArray();
                string[] actual = appendages
                    .Where(appendage => appendage[GameTag.DISPLAYED_CREATOR] == main.Id)
                    .Select(appendage => appendage.Card.Id)
                    .OrderBy(id => id)
                    .ToArray();
                Assert.Equal(expected, actual);
            }
        }
    }
}
