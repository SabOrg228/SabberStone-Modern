// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class RecipeTest
    {
        [Theory]
        [InlineData("BOT_914", 22)]
        [InlineData("DAL_800", 5)]
        public void RecipeCardsStartWithEveryEligibleDeckAndTheCorrespondingHero(string id, int count)
        {
            var seen = new Dictionary<int, CardClass>();
            for (int seed = 100; seed < 900 && seen.Count < count; seed++)
            {
                var game = new Game(new GameConfig
                {
                    RandomSeed = seed,
                    StartPlayer = 1,
                    FormatType = FormatType.FT_WILD,
                    Player1HeroClass = CardClass.MAGE,
                    Player2HeroClass = CardClass.MAGE,
                    Player1Deck = new List<Card> { Cards.FromId(id) },
                    Player2Deck = TestUtils.VanillaDeck(),
                    Shuffle = false,
                    SkipMulligan = true,
                    Logging = false
                });
                Controller player = game.Player1;
                int recipe = player[GameTag.WHIZBANG_DECK_ID];
                Assert.InRange(recipe, id == "BOT_914" ? 6018 : 2233, id == "BOT_914" ? 6050 : 2237);
                Assert.DoesNotContain(player.DeckZone.Concat(player.HandZone), card => card.Card.Id == id);
                Assert.Equal(player.HeroClass, player.Hero.HeroPower.Card.Class);
                Assert.All(player.DeckCards, card => Assert.True(card.Implemented, card.Id));

                if (recipe == 6046)
                {
                    Assert.Equal(10, player.DeckZone.Concat(player.HandZone)
                        .Count(card => card.Card.Id == "JAIL_328" && card[GameTag.DISPLAYED_CREATOR] != 0));
                }
                if (recipe == 6050)
                {
                    Assert.Equal(new[] { "CORE_TTN_866", "EDR_471", "EDR_527" }, player.SetasideZone
                        .Where(card => card.Card.Id is "CORE_TTN_866" or "EDR_471" or "EDR_527")
                        .Select(card => card.Card.Id).OrderBy(cardId => cardId));
                }
                int expected = recipe is 6046 or 6048 ? 40 : 30;
                Assert.Equal((recipe, expected), (recipe, player.DeckZone.Count));
                game.StartGame();
                Assert.NotEmpty(player.HandZone);
                Assert.DoesNotContain(player.HandZone, card => card.Card.Id == id);
                seen[recipe] = player.HeroClass;
            }

            IEnumerable<int> expectedRecipes = id == "BOT_914"
                ? Enumerable.Range(6018, 11).Concat(Enumerable.Range(6040, 11))
                : Enumerable.Range(2233, 5);
            Assert.Equal(expectedRecipes, seen.Keys.OrderBy(recipe => recipe));
            Assert.Equal(id == "BOT_914" ? 11 : 5, seen.Values.Distinct().Count());
        }

        [Theory]
        [InlineData("UNG_999t3")]
        [InlineData("UNG_999t8")]
        [InlineData("UNG_999t2")]
        public void TLC_245_AncientRaptor_OffersThreeFixedEffectsAndAppliesThePick(string option)
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion raptor = FixtureGameBuilder.PlayMinion(game, "TLC_245");
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(new[] { "UNG_999t2", "UNG_999t3", "UNG_999t8" }, choices.Select(card => card.Id).OrderBy(id => id));
            CardPlayTestHelper.Pick(game, System.Array.FindIndex(choices, card => card.Id == option));

            Assert.Equal(option == "UNG_999t3" ? 5 : 2, raptor.AttackDamage);
            Assert.Equal(option == "UNG_999t8", raptor.HasDivineShield);
            if (option == "UNG_999t2")
            {
                FixtureGameBuilder.Kill(game, raptor);
                Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "UNG_999t2t1"));
            }
        }
    }
}
