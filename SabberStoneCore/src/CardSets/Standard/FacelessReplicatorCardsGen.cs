// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class FacelessReplicatorCardsGen
    {
        internal const GameTag KillingSource = (GameTag)90872;

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["CATA_185"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (g.IdEntityDic.TryGetValue(s[KillingSource], out IPlayable killer) &&
                        killer is Minion minion && minion.Zone == minion.Controller.BoardZone && !minion.ToBeDestroyed)
                        Generic.ChangeEntityBlock(minion.Controller, minion, Cards.FromId("CATA_185"), true);
                })
            });
        }

        // Internal bookkeeping enchantment; it is not a collectible or a generated card.
        internal static IEnumerable<Card> ObjectiveCards()
        {
            yield return new Card("FIR_927e", -90875, new[]
            {
                new Tag(GameTag.CARDNAME, "Emberscarred Whelp: next-turn mana"),
                new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT),
                new Tag(GameTag.CARD_SET, (int)CardSet.EMERALD_DREAM),
                new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL)
            }, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
        }
    }
}
