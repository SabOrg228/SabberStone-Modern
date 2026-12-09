// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class BreadCardsGen
    {
        private const GameTag Count = (GameTag)112081;
        private const int PayloadStart = 112100;

        internal static void CopyPayload(IPlayable source, IPlayable copy)
        {
            if (source.Card.Id != "VAC_525t2") return;
            copy[Count] = source[Count];
            for (int i = 0; i < source[Count]; i++)
                copy[(GameTag)(PayloadStart + i)] = source[(GameTag)(PayloadStart + i)];
        }

        internal static void OnEnterHand(IPlayable added)
        {
            if (added.Card.Id != "VAC_525t1") return;
            Controller controller = added.Controller;
            IPlayable[] hand = controller.HandZone.ToArray();
            int first = Array.FindIndex(hand, p => p.Card.Id == "VAC_525t1");
            int second = Array.FindIndex(hand, first + 1, p => p.Card.Id == "VAC_525t1");
            if (second < 0) return;
            IPlayable[] fillings = hand.Skip(first + 1).Take(second - first - 1).OfType<Minion>().Cast<IPlayable>().ToArray();
            foreach (IPlayable filling in fillings)
                controller.SetasideZone.Add(controller.HandZone.Remove(filling));
            controller.SetasideZone.Add(controller.HandZone.Remove(hand[first]));
            controller.SetasideZone.Add(controller.HandZone.Remove(hand[second]));
            IPlayable sandwich = Entity.FromCard(controller, Cards.FromId("VAC_525t2"));
            sandwich[Count] = fillings.Length;
            for (int i = 0; i < fillings.Length; i++)
                sandwich[(GameTag)(PayloadStart + i)] = fillings[i].Id;
            Generic.AddHandPhase(controller, sandwich);
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["VAC_525t1"] = new CardDef();
            cards["VAC_525t2"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < s[Count] && !c.BoardZone.IsFull; i++)
                    {
                        if (g.IdEntityDic.TryGetValue(s[(GameTag)(PayloadStart + i)], out IPlayable filling) && filling is Minion)
                            Generic.Copy(c, s, filling, Zone.PLAY, copyNativeTags: true);
                    }
                })
            });
        }
    }
}
