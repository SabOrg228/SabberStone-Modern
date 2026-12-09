// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Foundation for Invoke (EMPOWER = 1263) and Galakrond progression mechanics.
    /// Tracked on Controller via GameTag.INVOKE_COUNTER (1366).
    /// </summary>
    public static class InvokeMechanics
    {
        private static readonly string[] LackeyPool = new[]
        {
            "DAL_613", "DAL_614", "DAL_615", "DAL_739", "DAL_741", "ULD_616", "DRG_052"
        };

        public static int Count(Controller controller) => controller?[GameTag.INVOKE_COUNTER] ?? 0;

        public static bool HasInvokedTwice(Controller controller) => Count(controller) >= 2;

        /// <summary>
        /// Exact 1-to-1 implementation from Hearthstone client GameUtils.IsGalakrond.
        /// Identifies all 5 Galakrond hero cards across all 3 tiers.
        /// </summary>
        public static bool IsGalakrond(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return false;
            switch (cardId)
            {
                case "DRG_600":
                case "DRG_600t2":
                case "DRG_600t3":
                case "DRG_650":
                case "DRG_650t2":
                case "DRG_650t3":
                case "DRG_620":
                case "DRG_620t2":
                case "DRG_620t3":
                case "DRG_660":
                case "DRG_660t2":
                case "DRG_660t3":
                case "DRG_610":
                case "DRG_610t2":
                case "DRG_610t3":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Exact 1-to-1 implementation from Hearthstone client GameUtils.IsGalakrondInPlay.
        /// Used by Kronx Dragonhoof (DRG_099) and Galakrond progression checks.
        /// </summary>
        public static bool IsGalakrondInPlay(Controller controller)
        {
            if (controller?.Hero?.Card == null) return false;
            return IsGalakrond(controller.Hero.Card.Id);
        }

        public static CardClass ResolveGalakrondClass(Controller controller)
        {
            if (controller == null) return CardClass.WARRIOR;

            // 1. Check if controller hero is already a Galakrond
            string heroId = controller.Hero?.Card?.Id;
            if (heroId != null && IsGalakrond(heroId))
            {
                if (heroId.StartsWith("DRG_600")) return CardClass.WARLOCK;
                if (heroId.StartsWith("DRG_610")) return CardClass.ROGUE;
                if (heroId.StartsWith("DRG_620")) return CardClass.SHAMAN;
                if (heroId.StartsWith("DRG_650")) return CardClass.WARRIOR;
                if (heroId.StartsWith("DRG_660")) return CardClass.PRIEST;
            }

            // 2. Check cards in hand or deck for Galakrond
            var galakrond = controller.HandZone.Concat(controller.DeckZone)
                .FirstOrDefault(c => c.Card.Id.StartsWith("DRG_600") || c.Card.Id.StartsWith("DRG_610") ||
                                     c.Card.Id.StartsWith("DRG_620") || c.Card.Id.StartsWith("DRG_650") ||
                                     c.Card.Id.StartsWith("DRG_660"));
            if (galakrond != null)
            {
                string id = galakrond.Card.Id;
                if (id.StartsWith("DRG_600")) return CardClass.WARLOCK;
                if (id.StartsWith("DRG_610")) return CardClass.ROGUE;
                if (id.StartsWith("DRG_620")) return CardClass.SHAMAN;
                if (id.StartsWith("DRG_650")) return CardClass.WARRIOR;
                if (id.StartsWith("DRG_660")) return CardClass.PRIEST;
            }

            // 3. Fallback to Hero's native class
            return controller.Hero?.Card?.Class ?? CardClass.WARRIOR;
        }

        public static void Invoke(Controller controller, IPlayable source = null)
        {
            if (controller == null) return;

            controller[GameTag.INVOKE_COUNTER]++;

            CardClass galakrondClass = ResolveGalakrondClass(controller);
            UsePower(controller, galakrondClass, source);

            CheckGalakrondUpgrades(controller);
        }

        internal static void UsePower(Controller controller, CardClass galakrondClass, IPlayable source)
        {
            switch (galakrondClass)
            {
                case CardClass.WARRIOR:
                    // Galakrond's Might: Give your hero +3 Attack this turn
                    // One-turn enchantment (TAG_ONE_TURN_EFFECT); writing AttackDamage directly
                    // baked weapon/aura attack into the base value permanently.
                    if (controller.Hero != null)
                    {
                        Generic.AddEnchantmentBlock(controller.Game, Cards.FromId("DRG_238t10e"),
                            source ?? controller.Hero, controller.Hero);
                    }
                    break;

                case CardClass.WARLOCK:
                    // Galakrond's Malice: Summon two 1/1 Draconic Imps
                    for (int i = 0; i < 2; i++)
                    {
                        if (!controller.BoardZone.IsFull)
                        {
                            Card imp = Cards.FromId("DRG_238t12t2");
                            if (imp != null && imp.Implemented)
                            {
                                Generic.SummonBlock.Invoke(controller.Game, (Minion)Entity.FromCard(controller, imp), -1, source);
                            }
                        }
                    }
                    break;

                case CardClass.SHAMAN:
                    // Galakrond's Fury: Summon a 2/1 Storm Elemental with Rush
                    if (!controller.BoardZone.IsFull)
                    {
                        Card stormElem = Cards.FromId("DRG_238t14t3");
                        if (stormElem != null && stormElem.Implemented)
                        {
                            Generic.SummonBlock.Invoke(controller.Game, (Minion)Entity.FromCard(controller, stormElem), -1, source);
                        }
                    }
                    break;

                case CardClass.ROGUE:
                    // Galakrond's Guile: Add a random Lackey to your hand
                    if (!controller.HandZone.IsFull)
                    {
                        string lackeyId = LackeyPool[controller.Game.Random.Next(LackeyPool.Length)];
                        controller.Game.OnRandomHappened(true);
                        Card lackey = Cards.FromId(lackeyId);
                        if (lackey != null)
                        {
                            Generic.DrawCard(controller, lackey);
                        }
                    }
                    break;

                case CardClass.PRIEST:
                    // Galakrond's Wit: Add a random Priest minion to your hand
                    if (!controller.HandZone.IsFull)
                    {
                        var priestMinions = Cards.All.Where(c => c.Class == CardClass.PRIEST && c.Type == CardType.MINION && c.Collectible && c.Implemented).ToList();
                        if (priestMinions.Count > 0)
                        {
                            Card card = priestMinions[controller.Game.Random.Next(priestMinions.Count)];
                            controller.Game.OnRandomHappened(true);
                            Generic.DrawCard(controller, card);
                        }
                    }
                    break;
            }
        }

        private static void CheckGalakrondUpgrades(Controller controller)
        {
            int count = Count(controller);
            if (count != 2 && count != 4) return;

            string targetSuffix = count == 2 ? "t2" : "t3";

            foreach (var card in controller.HandZone.Concat(controller.DeckZone).ToList())
            {
                string id = card.Card.Id;
                if (id.StartsWith("DRG_600") || id.StartsWith("DRG_610") || id.StartsWith("DRG_620") ||
                    id.StartsWith("DRG_650") || id.StartsWith("DRG_660"))
                {
                    string baseId = id.Split('t')[0];
                    string targetId = baseId + targetSuffix;
                    Card upgraded = Cards.FromId(targetId);
                    if (upgraded != null && upgraded.Implemented)
                    {
                        Generic.UpgradeInHand(card, upgraded);
                    }
                }
            }
        }
    }
}
