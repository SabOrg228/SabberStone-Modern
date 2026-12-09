// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class HandCardsGen
    {
        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["BE_728"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    foreach (IPlayable card in c.HandZone.Concat(c.DeckZone).ToArray())
                    {
                        if (card.Card.Type == CardType.MINION)
                            M74.Enchant(g, s, card, M74.ReduceCostOne);
                        else if (card.Card.Type == CardType.SPELL)
                            M74.Enchant(g, s, card, "BAR_074e");
                    }
                })
            });            cards["BE_154"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        IPlayable drawn = Generic.Draw(c);
                        if (drawn is Minion && drawn.Zone is HandZone)
                            M74.Enchant(g, s, drawn, "BE_154e");
                    }
                })
            });
            cards["BE_154e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) });
            cards["BE_725"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    foreach (Minion minion in c.HandZone.OfType<Minion>().Where(m => m.Card[GameTag.COMBO] != 0).ToArray())
                        M74.Enchant(g, s, minion, "BE_725e2");
                })
            });
            cards["BE_725e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(6)) });
        }
    }
}
