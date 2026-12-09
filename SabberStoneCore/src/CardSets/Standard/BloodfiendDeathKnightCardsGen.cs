// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class BloodfiendDeathKnightCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            cards["BE_283"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 4 && c.TrySpendCorpses(1); i++)
                    {
                        foreach (Minion minion in M74.Row(c).Concat(M74.Row(c.Opponent)).Where(m => m != s).ToList())
                            Generic.DamageCharFunc.Invoke((IPlayable)s, minion, 1, false);
                    }
                })
            });
        }
    }
}
