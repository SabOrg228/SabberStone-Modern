// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    public static class ExcavateMechanics
    {
        // Total excavations and current vein progress are distinct. These are
        // simulator-local state tags; native EXCAVATE is the card keyword.
        private const GameTag TotalTag = (GameTag)90030;
        private const GameTag ProgressTag = (GameTag)90031;
        private static readonly string[][] Tiers = {
            new[] { "WW_001t", "WW_001t2", "WW_001t3", "WW_001t4", "WW_001t18", "DEEP_999t1" },
            new[] { "WW_001t5", "WW_001t7", "WW_001t8", "WW_001t9", "WW_001t16", "DEEP_999t2" },
            new[] { "WW_001t11", "WW_001t12", "WW_001t13", "WW_001t14", "WW_001t17", "DEEP_999t3" },
        };

        public static int Total(Controller controller) => controller[TotalTag];
        public static int Progress(Controller controller) => controller[ProgressTag];
        public static string Legendary(CardClass heroClass)
        {
            switch (heroClass)
            {
                case CardClass.ROGUE: return "WW_001t23";
                case CardClass.MAGE: return "WW_001t24";
                case CardClass.WARLOCK: return "WW_001t25";
                case CardClass.DEATHKNIGHT: return "WW_001t26";
                case CardClass.WARRIOR: return "WW_001t27";
                case CardClass.PALADIN: return "DEEP_999t4";
                case CardClass.SHAMAN: return "DEEP_999t5";
                default: return null;
            }
        }

        public static IReadOnlyList<Card> TreasurePool(int tier) => tier >= 1 && tier <= 3
            ? Array.AsReadOnly(Tiers[tier - 1].Select(Cards.FromId).ToArray())
            : throw new ArgumentOutOfRangeException(nameof(tier));

        public static IPlayable Excavate(Controller controller, IPlayable source)
        {
            if (controller == null || source == null || source.Game != controller.Game)
                throw new ArgumentException("Excavate requires a source in this game.");
            string legendary = Legendary(controller.Hero.Card.Class);
            int tier = Progress(controller) + 1;
            Card treasure;
            if (tier == 4 && legendary != null) treasure = Cards.FromId(legendary);
            else
            {
                IReadOnlyList<Card> pool = TreasurePool(tier);
                // Effect support never filters this native distribution.
                treasure = pool[controller.Game.Random.Next(pool.Count)];
                controller.Game.OnRandomHappened(true);
            }
            controller[TotalTag]++;
            controller[ProgressTag] = tier == (legendary == null ? 3 : 4) ? 0 : tier;
            IPlayable result = Entity.FromCard(controller, treasure, new EntityData
            {
                [GameTag.CREATOR] = source.Id,
                [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            Generic.AddHandPhase(controller, result);
            CardSets.Standard.ShroomscavateCardsGen.OnExcavated(controller, source);
            return result;
        }
    }
}
