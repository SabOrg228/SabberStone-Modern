// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    public static partial class Generic
    {
        internal const GameTag ShudderblockActiveTag = (GameTag)90020;

        public static bool CanInfuse(IPlayable source) => source?.Zone?.Type == Zone.HAND ||
            source?.Zone?.Type == Zone.DECK && source.Controller.BoardZone.Any(m =>
                m.Card.DefinitionId == "MAW_031" && !m.IsSilenced && !m.Untouchable);

        internal static void ProcessBattlecryTasks(Controller controller, bool shudderblock, IPlayable source)
        {
            if (!shudderblock) { controller.Game.ProcessTasks(); return; }
            int previous = controller[ShudderblockActiveTag];
            controller[ShudderblockActiveTag] = source.Id;
            try { controller.Game.ProcessTasks(); }
            finally
            {
                if (previous > 0) controller[ShudderblockActiveTag] = previous;
                else controller.NativeTags.Remove(ShudderblockActiveTag);
            }
        }
        // The generated forms are native snapshot cards; summoning/copying a
        // minion does not invoke this play-only hook. Mini precedes Gigantic.
        public static void AddSizeCopies(IPlayable source)
        {
            if (source.Card[GameTag.MINIATURIZE] <= 0 && source.Card[GameTag.GIGANTIFY] <= 0) return;
            foreach (GameTag keyword in new[] { GameTag.MINIATURIZE, GameTag.GIGANTIFY })
            {
                if (source.Card[keyword] <= 0) continue;
                GameTag formTag = keyword == GameTag.MINIATURIZE ? GameTag.MINI : GameTag.GIGANTIC;
                Card form = Cards.All.FirstOrDefault(c => c.Id.StartsWith(source.Card.Id + "t", StringComparison.Ordinal) && c[formTag] > 0);
                if (form?.Implemented == true) DrawCard(source.Controller, form);
            }
            source.Controller.Game.AuraUpdate();
        }
        // Corrupt/Infuse/Forge are upgrades, so retain enchantments and update
        // the base contribution to cached stats instead of resetting the entity.
        public static IPlayable UpgradeInHand(IPlayable source, Card form)
        {
            if ((source?.Zone?.Type != Zone.HAND && !CanInfuse(source)) || form == null || !form.Implemented)
                return source;
            Card previous = source.Card;
            int cost = source.Cost;
            bool managedCost = ((Playable)source)._costManager != null;
            int attack = source is Minion m ? m.AttackDamage - (m.AuraEffects?.ATK ?? 0) : 0;
            int health = source is Minion n ? n.BaseHealth - (n.AuraEffects?.Health ?? 0) : 0;
            IPlayable upgraded = ChangeEntityBlock(source.Controller, source, form, false);
            if (!managedCost) upgraded.Cost = Math.Max(0, cost + form.Cost - previous.Cost);
            if (upgraded is Minion result)
            {
                result.AttackDamage = attack + form.ATK - previous.ATK;
                result.BaseHealth = health + form.Health - previous.Health;
                if (result._modifiedTaunt == previous.Taunt) result._modifiedTaunt = null;
                if (result._modifiedStealth == previous.Stealth) result._modifiedStealth = null;
            }
            return upgraded;
        }

        public static bool CanForge(Controller controller, IPlayable source)
        {
            if (controller == null || source == null || controller.Game.CurrentPlayer != controller ||
                controller.Game.Step != Step.MAIN_ACTION || controller.RemainingMana < 2 ||
                source.Controller != controller || !controller.HandZone.Contains(source) || source.Card[GameTag.FORGE] <= 0)
                return false;
            Card form = ForgeForm(source);
            return source.Card.Implemented && form?.Implemented == true;
        }

        public static bool ForgeCard(Controller controller, IPlayable source)
        {
            if (!CanForge(controller, source)) return false;
            int temporary = Math.Min(2, controller.TemporaryMana);
            controller.TemporaryMana -= temporary;
            controller.UsedMana += 2 - temporary;
            controller.TotalManaSpentThisGame += 2;
            Generic.NotifyManaSpent(controller, source, 2);
            int cost = source.Cost;
            IPlayable upgraded = UpgradeInHand(source, ForgeForm(source));
            // Endless Forge reduces the current cost on every forge, including at zero.
            if (upgraded.Card.Id == "TTN_724t") upgraded.Cost = Math.Max(0, cost - 2);
            // Forging returns the card to hand, activating Quickdraw.
            ((Playable)upgraded).EnteredHandTurn = controller.Game.Turn;
            // Ignis is unlocked by the fact of forging, not by the current zone
            // of the forged entity.  Keep this on the controller so playing,
            // transforming, or losing the forged card cannot clear the unlock.
            controller[(GameTag)90320] = 1;
            CardSets.Standard.KeywordCardsGen.OnForge(controller, upgraded);
            controller.Game.AuraUpdate();
            return true;
        }

        private static Card ForgeForm(IPlayable source) => Cards.FromAssetId(
            source.Card[GameTag.FORGES_INTO] > 0 ? source.Card[GameTag.FORGES_INTO] : source.Card[GameTag.COLLECTION_RELATED_CARD_DATABASE_ID]);
    }
}
