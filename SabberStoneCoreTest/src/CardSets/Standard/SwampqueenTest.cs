// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class SwampqueenTest
    {
        [Fact]
        public void Swampqueen_TeachesTwoSpellsAndTheHorrorRetainsThemInAClone()
        {
            string[] targeted = { "CS2_037", "EX1_238", "CS2_045", "CS2_041", "CS2_039", "EX1_246" };
            string[] untargeted = { "CS2_046", "CS2_053", "EX1_259", "EX1_248", "LOOT_373" };
            for (int seed = 1; seed <= 500; seed++)
            {
                Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, seed: seed);
                CardPlayTestHelper.PlayFromHand(game, "DAL_431");
                Card[] firstOffers = CardPlayTestHelper.ChoiceCards(game);
                Assert.All(firstOffers, card => Assert.True(Cards.IsClassCard(card, CardClass.SHAMAN)));
                int firstIndex = System.Array.FindIndex(firstOffers, card => targeted.Contains(card.Id));
                if (firstIndex < 0) continue;
                string first = CardPlayTestHelper.Pick(game, firstIndex).Card.Id;
                Card[] secondOffers = CardPlayTestHelper.ChoiceCards(game);
                Assert.All(secondOffers, card => Assert.Equal(TargetingType.None, card.TargetingType));
                int secondIndex = System.Array.FindIndex(secondOffers, card => untargeted.Contains(card.Id));
                if (secondIndex < 0) continue;
                string second = CardPlayTestHelper.Pick(game, secondIndex).Card.Id;
                Assert.Null(game.Player1.Choice);
                IPlayable horror = Assert.Single(game.Player1.HandZone);
                Assert.StartsWith("DAL_431t/", horror.Card.Id);
                Assert.Equal((5, 5, 5), (horror.Cost, ((Minion)horror).AttackDamage, ((Minion)horror).Health));
                CardPlayTestHelper.Board(game.Player1, "CS2_182");
                CardPlayTestHelper.Board(game.Player2, "CS2_182");
                Game clone = game.Clone(resetRandomSeed: false);
                var casts = new List<string>();
                clone.TriggerManager.SpellCastResolvedTrigger += spell => casts.Add(spell.Card.Id);
                clone.Player1.UsedMana = 0;
                PlayerTask play = clone.Player1.Options().First(action => action.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                    action.Source?.Id == horror.Id && action.Target != null);
                Assert.True(clone.Process(play));
                Assert.Equal(new[] { first, second }, casts);
                Assert.Contains(game.Player1.HandZone, card => card.Id == horror.Id);
                Assert.DoesNotContain(clone.Player1.HandZone, card => card.Id == horror.Id);
                return;
            }
            Assert.Fail("No native offers exercised the targeted and untargeted spell pair.");
        }

        [Fact]
        public void Swampqueen_DoubledBattlecryCreatesTwoIndependentHorrors()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "LOE_077");
            CardPlayTestHelper.PlayFromHand(game, "DAL_431");
            for (int i = 0; i < 4; i++)
            {
                Assert.NotNull(game.Player1.Choice);
                CardPlayTestHelper.Pick(game, 0);
            }
            Assert.Null(game.Player1.Choice);
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, card => Assert.StartsWith("DAL_431t/", card.Card.Id));
        }
    }
}
