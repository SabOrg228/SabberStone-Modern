// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;

namespace SabberStoneCore.Actions
{
    internal static class AssembleMechanics
    {
        internal static readonly GameTag AssembledMinion = (GameTag)4957;
        internal static readonly GameTag AssembleTarget = (GameTag)4694;

        private static bool InClass(Card card, CardClass heroClass) =>
            AssembleTemplates.HasClass(card, heroClass) ||
            AssembleTemplates.HasClass(card, CardClass.NEUTRAL);

        private static readonly Dictionary<string, bool> ComposableCache = new Dictionary<string, bool>();

        /// <summary>
        /// A card can be offered only when its own top and bottom compile (a donor whose effect the engine cannot run, such
        /// as a second Hero Power, stays out of the samples instead of producing a vanilla half).
        /// </summary>
        internal static bool Composable(Card card)
        {
            lock (ComposableCache)
            {
                if (!ComposableCache.TryGetValue(card.Id, out bool ok))
                    ComposableCache[card.Id] = ok = AssembleHalfCompiler.TryCompose(card, card, card).Supported;
                return ok;
            }
        }

        // Rajh's fixed pool (replays): any class, the base is a minion of the pool, donors have no cost limit.
        internal static Card[] RajhPool() => RajhCardsGen.RajhPool.Select(id =>
            AssembleTemplates.FromId(id)?.Card ?? RajhCardsGen.InsectClawSource()).ToArray();

        internal static Card[] PrimaryPool(Controller c, string root) => root == "BE_004"
            ? RajhPool().Where(card => card.Type == CardType.MINION && Composable(card)).ToArray() :
            AssembleTemplates.GetCards().Where(card => Composable(card) &&
                (root == "BE_257" ? AssembleTemplates.HasClass(card, CardClass.MAGE) :
                 root == "BE_702" ? !InClass(card, c.BaseClass) : InClass(card, c.BaseClass)) &&
                (root != "BE_044" || card.Cost == 4) &&
                (root != "BE_045" || card.Cost <= 3) &&
                (root != "BE_262" || card.Cost == 1) &&
                (root != "BE_229" || AssembleHalfCompiler.First(card).IndexOf("end of your turn", StringComparison.OrdinalIgnoreCase) >= 0) &&
                (root != "BE_553" || card.IsRace(Race.MECHANICAL)) &&
                (root != "BE_571" || card.Deathrattle) &&
                (root != "BE_740" || card.Taunt) &&
                (root != "BE_851" || card.IsRace(Race.BEAST))).ToArray();

        internal static Card[] DonorPool(Controller c, Card primary, string root) => root == "BE_004"
            ? RajhPool().Where(card => card.Id != primary.Id && Composable(card)).ToArray() :
            AssembleTemplates.GetCards().Where(card => Composable(card) && InClass(card, c.BaseClass) &&
                (root == "BE_045" ? card.Cost >= 5 : primary.Cost >= 9
                    ? card.Cost >= 8 && card.Cost <= 10
                    : card.Cost >= primary.Cost && card.Cost <= primary.Cost + 2)).ToArray();

        internal static void Begin(Game game, Controller c, IPlayable source, string root, ISimpleTask after,
            ChoiceAction action = ChoiceAction.HAND)
        {
            Card[] pool = PrimaryPool(c, root);
            if (pool.Length == 0) throw new InvalidOperationException($"Empty native Assemble primary pool: {root}/{c.BaseClass}");
            game.OnRandomHappened(pool.Length > 1);
            Card primary = pool[game.Random.Next(pool.Length)];
            Card[] donors = DonorPool(c, primary, root);
            // Shuffle once with the game's cloneable RNG, then select two donors.
            for (int i = donors.Length - 1; i > 0; i--)
            {
                int next = game.Random.Next(i + 1);
                Card swap = donors[i]; donors[i] = donors[next]; donors[next] = swap;
            }
            game.OnRandomHappened(donors.Length > 1);
            Card[] pair = null;
            int best = -1;
            for (int i = 0; i < donors.Length; i++)
            {
                for (int j = i + 1; j < donors.Length; j++)
                {
                    int count = Recipes(primary, new[] { donors[i], donors[j] }).Count;
                    if (count <= best) continue;
                    best = count;
                    pair = new[] { donors[i], donors[j] };
                    if (count == 4) break;
                }
                if (best == 4) break;
            }
            if (pair == null || best == 0)
                throw new InvalidOperationException($"No distinct native Assemble choices: {root}/{primary.Id}");
            IPlayable target = Entity.FromCard(c, primary, null, c.SetasideZone);
            source[AssembleTarget] = target.Id;
            Card[] choices = Recipes(primary, pair).Select(recipe =>
            {
                Card result = AssembleHalfCompiler.Compose(primary, recipe.first, recipe.second);
                result.Tags[AssembledMinion] = 1;
                result.Tags[GameTag.MODULAR_ENTITY_PART_1] = recipe.first.AssetId;
                result.Tags[GameTag.MODULAR_ENTITY_PART_2] = recipe.second.AssetId;
                result.Tags[(GameTag)4572] = recipe.first.AssetId;
                result.Tags[(GameTag)4573] = recipe.second.AssetId;
                return game.RegisterGeneratedCard(result);
            }).ToArray();
            Generic.CreateChoiceCards.Invoke(c, source, new[] { target }, ChoiceType.GENERAL,
                action, choices, after);
        }

        private static List<(Card first, Card second)> Recipes(Card primary, Card[] donors)
        {
            var results = new List<(Card first, Card second)>();
            var seen = new HashSet<string>();
            string first = Normalize(AssembleHalfCompiler.First(primary)), second = Normalize(AssembleHalfCompiler.Second(primary));
            foreach (Card donor in donors)
            {
                string top = Normalize(AssembleHalfCompiler.First(donor)), bottom = Normalize(AssembleHalfCompiler.Second(donor));
                if (top != first && AssembleHalfCompiler.TryCompose(primary, donor, primary).Supported && seen.Add("FIRST/" + top))
                    results.Add((donor, primary));
                if (bottom != second && AssembleHalfCompiler.TryCompose(primary, primary, donor).Supported && seen.Add("SECOND/" + bottom))
                    results.Add((primary, donor));
            }
            return results;
        }

        private static string Normalize(string text) => Regex.Replace(
            Regex.Replace(text, "<[^>]+>", "").Replace("[x]", "").Replace("@spelldmg", ""), @"\s+", " ").Trim();
    }
}
