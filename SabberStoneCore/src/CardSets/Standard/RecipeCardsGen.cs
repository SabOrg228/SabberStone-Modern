// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class RecipeCardsGen
    {
        internal const string Wonderful = "BOT_914";
        internal const string Evil = "DAL_800";
        private static readonly string[] RaptorOptions = { "UNG_999t3", "UNG_999t8", "UNG_999t2" };

        internal static Dictionary<string, List<Card>> Apply(Game game, Controller controller, IPlayable marker)
        {
            var recipes = marker.Card.Id == Wonderful
                ? RecipeLists.Wonderful : RecipeLists.Evil;
            var selected = recipes[game.Random.Next(recipes.Length)];
            game.OnRandomHappened(true);
            DeckRules.ReplaceStartingDeck(controller, marker, selected.Class,
                selected.Id, selected.Cards.Select(Cards.FromAssetId));

            // The recipe's SideboardCard records identify the preselected cards.
            switch (selected.Id)
            {
                case 6046:
                    return new Dictionary<string, List<Card>>
                    {
                        [DeckRules.Beatrix] = new List<Card> { Cards.FromId("JAIL_328") }
                    };
                case 6050:
                    return new Dictionary<string, List<Card>>
                    {
                        [DeckRules.King] = new[] { "EDR_471", "EDR_527", "CORE_TTN_866" }.Select(Cards.FromId).ToList()
                    };
                default:
                    return null;
            }
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards[Wonderful] = new CardDef();
            cards[Evil] = new CardDef();
            cards["TLC_245"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                    Generic.CreateChoiceCards(controller, source, new[] { (IPlayable)source }, ChoiceType.GENERAL,
                        ChoiceAction.ADAPT, RaptorOptions.Select(Cards.FromId).ToArray(), null))
            });
        }
    }
}
