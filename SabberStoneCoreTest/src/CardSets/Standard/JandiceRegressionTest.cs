// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class JandiceRegressionTest
    {
        [Fact]
        public void Jandice_SelectedIllusionDiesAfterOneDamageEvenWithHealthRemaining()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, seed: 0);
            CardPlayTestHelper.PlayFromHand(g, "SCH_351");
            Minion illusion = (Minion)CardPlayTestHelper.Pick(g);
            illusion.Health = 20;
            illusion.HasDivineShield = false;
            illusion.IsImmune = false;
            illusion.CantBeTargetedBySpells = false;
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", illusion);
            Assert.Contains(illusion, g.Player1.GraveyardZone);
            Assert.Equal(1, illusion.Damage);
        }

        [Fact]
        public void CarrionStudies_DiscountsTheNextDeathrattleIncludingAnAlreadyHeldCard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            IPlayable highmane = CardPlayTestHelper.Hand(g, "EX1_534");
            CardPlayTestHelper.PlayFromHand(g, "SCH_300");
            IPlayable discovered = CardPlayTestHelper.Pick(g);
            Assert.Equal(5, highmane.Cost);
            CardPlayTestHelper.Play(g, highmane);
            Assert.Equal(discovered.Card.Cost, discovered.Cost);
            Assert.Equal(6, g.Player1.UsedMana);
        }

        [Fact]
        public void AncientVoidHound_CannotStealAttackFromAZeroAttackMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_120");
            enemy.AttackDamage = 0; enemy.Health = 1;
            Minion hound = (Minion)CardPlayTestHelper.PlayFromHand(g, "SCH_354");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(10, hound.AttackDamage);
            Assert.Equal(11, hound.Health);
            Assert.Contains(enemy, g.Player2.GraveyardZone);
        }

        [Fact]
        public void Fireheart_RepeatsOnlyWhenTheSelectedSpellIsPlayedThisTurn()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Board(g.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "SCH_507");
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            int index = System.Array.FindIndex(choices, card => card.Cost == choices.Min(c => c.Cost));
            IPlayable selected = CardPlayTestHelper.Pick(g, index);
            g.Player1.UsedMana = 0;
            PlayerTask option = g.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == selected);
            Assert.True(g.Process(option));
            Assert.NotNull(g.Player1.Choice);
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(g).Length);
            CardPlayTestHelper.Pick(g);
            CardPlayTestHelper.PassRound(g);
            Assert.DoesNotContain(g.Player1.AppliedEnchantments, e => e.Card.Id == "SCH_507e");
        }

        [Fact]
        public void Coerce_ExcludesUndamagedTargetsUntilCombo()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            IPlayable coerce = CardPlayTestHelper.Hand(g, "SCH_521");
            Assert.DoesNotContain(g.Player1.Options(), o => o.Source == coerce && o.Target == target);
            CardPlayTestHelper.PlayFromHand(g, "GAME_005");
            CardPlayTestHelper.Play(g, coerce, target);
            Assert.Contains(target, g.Player2.GraveyardZone);
        }

        [Fact]
        public void Rattlegore_ResummonsWithCumulativeReductions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion first = (Minion)CardPlayTestHelper.PlayFromHand(g, "SCH_621");
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", first);
            Minion second = Assert.Single(g.Player1.BoardZone);
            Assert.Equal(8, second.AttackDamage); Assert.Equal(8, second.Health);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", second);
            Minion third = Assert.Single(g.Player1.BoardZone);
            Assert.Equal(7, third.AttackDamage); Assert.Equal(7, third.Health);
        }

        [Fact]
        public void ChargedCall_CountsAnOverloadCardOnceRegardlessOfItsOverloadAmount()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(g, "EX1_567");
            CardPlayTestHelper.PlayFromHand(g, "SW_035");
            Assert.All(CardPlayTestHelper.ChoiceCards(g), card => Assert.Equal(2, card.Cost));
            Card picked = CardPlayTestHelper.Pick(g).Card;
            Assert.Single(g.Player1.BoardZone, minion => minion.Card == picked);
        }

        [Fact]
        public void Oracle_UsesTheCostPaidForTheMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(g, "SW_419");
            IPlayable raptor = CardPlayTestHelper.Hand(g, "CS2_120");
            raptor.Cost = 3;
            CardPlayTestHelper.Play(g, raptor);
            Assert.Single(g.Player1.BoardZone, minion => minion.Card.Id == "CS2_120");
            Assert.Equal(6, g.Player1.UsedMana);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void RoyalInformant_ResolvesBothChoicesAgainstTheOriginalRightmostCard(int choice)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable enemy = CardPlayTestHelper.Hand(g, "CS2_029", g.Player2);
            CardPlayTestHelper.PlayFromHand(g, "TIME_036");
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Pick(clone, choice);
            Assert.Equal(choice == 1 ? 6 : 4, clone.IdEntityDic[enemy.Id].Cost);
            Assert.Equal(choice == 0 ? 1 : 0, clone.Player1.HandZone.Count(p => p.Card.Id == "CS2_029"));
            Assert.Equal(4, enemy.Cost);
            Assert.NotNull(g.Player1.Choice);
        }

        [Fact]
        public void InfiniteBanana_CanBePlayedRepeatedlyAtItsRealCost()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_120");
            CardPlayTestHelper.PlayFromHand(g, "TIME_042t", target);
            IPlayable next = Assert.Single(g.Player1.HandZone);
            Assert.Equal("TIME_042t", next.Card.Id);
            Assert.Equal(1, next.Cost);
            CardPlayTestHelper.Play(g, next, target);
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TIME_042t");
            Assert.Equal(4, target.AttackDamage); Assert.Equal(5, target.Health);
            Assert.Equal(2, g.Player1.UsedMana);
        }

        [Fact]
        public void Pterrordax_StealthExpiresAtTheStartOfTheNextFriendlyTurn()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion minion = (Minion)CardPlayTestHelper.PlayFromHand(g, "TLC_246");
            CardPlayTestHelper.Pick(g, 0);
            CardPlayTestHelper.EndTurn(g);
            Assert.True(minion.HasStealth);
            CardPlayTestHelper.EndTurn(g);
            Assert.False(minion.HasStealth);
        }
    }
}
