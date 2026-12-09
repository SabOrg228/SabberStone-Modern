// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class AirSupportCardsGen
    {
        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["CATA_564"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }
            }, new Power { PowerTask = new AddEnchantmentTask("CATA_564e", EntityType.TARGET) });
            cards["CATA_564e"] = new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.MEGA_WINDFURY, EffectOperator.SET, 1),
                    new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.SET, 1))
            });
        }
    }
}
