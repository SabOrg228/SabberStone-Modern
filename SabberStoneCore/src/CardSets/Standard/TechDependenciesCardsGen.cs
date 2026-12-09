// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class TechDependenciesCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            cards["AV_126"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (c.Opponent.BoardZone.GetAll().Count(m => m.Card.Type == CardType.MINION) >= 2)
                        new DamageTask(1, EntityType.OP_MINIONS).Process(g, c, s, t, st);
                })
            });
            cards["DED_523"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
                { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion beast)) return;
                    beast.Destroy();
                    foreach (IEffect effect in Effects.AttackHealth_N(1))
                        effect.ApplyTo((Minion)s);
                })
            });
            cards["REV_023"] = cards["CORE_REV_023"];
            cards["BT_729"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target)) return;
                    Race[] tribes = Enum.GetValues(typeof(Race)).Cast<Race>()
                        .Where(r => r != Race.INVALID && r != Race.ALL && target.Card.IsRace(r)).ToArray();
                    var victims = c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll())
                        .Where(m => m.Card.Type == CardType.MINION &&
                            (m == target || tribes.Any(r => m.Card.IsRace(r))))
                        .Cast<IPlayable>().ToList();
                    new DamageTask(3, EntityType.STACK).Process(g, c, s, t,
                        new TaskStack { Playables = victims });
                })
            });
        }
    }
}
