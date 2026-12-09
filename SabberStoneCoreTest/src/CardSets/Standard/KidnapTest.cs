// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class ImplicitKidnapLifecycleTest
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Kidnap_RemovesBattlecryEnchantment_WhenCapturedMinionReturnsToHand(bool cloneBeforeReturn)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(game, "REV_828");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Clear(game.Player2.HandZone);

            CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
            CardPlayTestHelper.Hand(game, "CS2_168", game.Player2);
            Minion drake = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_043");

            Assert.Equal(3, drake.Health);
            Assert.Contains(drake.AppliedEnchantments, e => e.Card.Id == "EX1_043e");

            Minion sack = Assert.Single(game.Player2.BoardZone);
            Assert.Equal("REV_828t", sack.Card.Id);

            if (cloneBeforeReturn)
            {
                Game clone = game.Clone(resetRandomSeed: false);
                Minion cloneSack = Assert.Single(clone.Player2.BoardZone);
                Minion cloneDrake = Assert.IsType<Minion>(Assert.Single(clone.Player2.SetasideZone,
                    p => p.Id == drake.Id));

                CardPlayTestHelper.EndTurn(clone);
                CardPlayTestHelper.PlayFromHand(clone, "CS2_029", cloneSack);

                Assert.Equal(1, cloneDrake.Health);
                Assert.DoesNotContain(cloneDrake.AppliedEnchantments ?? new System.Collections.Generic.List<Enchantment>(),
                    e => e.Card.Id == "EX1_043e");
                Assert.Same(game.Player2.BoardZone, sack.Zone);
                Assert.Same(game.Player2.SetasideZone, drake.Zone);
                Assert.Contains(drake.AppliedEnchantments, e => e.Card.Id == "EX1_043e");
            }

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", sack);

            Assert.Same(drake, Assert.Single(game.Player2.HandZone, p => p.Id == drake.Id));
            Assert.Equal(1, drake.Health);
            Assert.DoesNotContain(drake.AppliedEnchantments ?? new System.Collections.Generic.List<Enchantment>(),
                e => e.Card.Id == "EX1_043e");

            CardPlayTestHelper.ClearDeck(game.Player2);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Play(game, drake);
            Assert.Equal(3, drake.Health);
            Assert.Single(drake.AppliedEnchantments, e => e.Card.Id == "EX1_043e");
        }
    }
}
