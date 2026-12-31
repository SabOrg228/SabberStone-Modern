// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class AuraCardsGen
    {
        private const GameTag TauntPlayTurn = (GameTag)90740;

        private static bool Active(Minion minion) => !minion.IsSilenced && !minion.Untouchable && !minion.IsDead;

        private static int ActiveCount(Controller controller, string id) =>
            controller.BoardZone.Count(minion => minion.Card.Id == id && Active(minion));

        internal static void RecordPlayedCard(Controller controller, IPlayable source)
        {
            if (source is Minion minion && minion.HasTaunt)
                controller[TauntPlayTurn] = controller.Game.Turn;
        }

        internal static int Cost(IPlayable source, int cost)
        {
            Controller controller = source.Controller;
            if (source.Zone != controller.HandZone)
                return cost;

            if (source is Minion minion && minion.HasTaunt && controller[TauntPlayTurn] != controller.Game.Turn)
                cost = Math.Max(0, cost - 2 * ActiveCount(controller, "BAR_537"));

            if (source is Spell)
            {
                cost = Math.Max(0, cost - SpecialCardsGen.SindragosaDiscount(source));
                if (source.Card.IsSecret && !controller.CardsPlayedThisTurn.Any(card => card.IsSecret) &&
                    ActiveCount(controller, "DMF_102") != 0)
                    cost = 1;

                if (!controller.CardsPlayedThisTurn.Any(card => card.Type == CardType.SPELL))
                {
                    int cloakfields = ActiveCount(controller, "GDB_103");
                    foreach (Minion ship in controller.BoardZone)
                    {
                        if (ship.Card[GameTag.STARSHIP] > 0 && Active(ship) && ship.AppliedEnchantments != null)
                            cloakfields += ship.AppliedEnchantments.Count(enchantment => enchantment.Card.Id == "GDB_103e");
                    }
                    cost = Math.Max(0, cost - cloakfields);
                }
            }

            if (cost > 1 && !controller.StartingDeckIds.Contains(source.Id))
                cost = Math.Max(1, cost - 2 * ActiveCount(controller, "BAR_545"));

            return cost;
        }

        internal static int InaraAttack(Hero hero) =>
            hero.Controller == hero.Game.CurrentPlayer ? 2 * ActiveCount(hero.Controller, "DMF_708") : 0;

        internal static bool GrantsStealth(Character target) =>
            target is Minion minion && minion.Card.DefinitionId != "REV_014" && target.Zone == target.Controller.BoardZone &&
            ActiveCount(target.Controller, "REV_014") != 0;

        internal static bool ImmuneWhileAttacking(Character attacker)
        {
            if (!attacker.IsAttacking)
                return false;
            if (attacker.Controller.BoardZone.Any(minion => minion != attacker &&
                minion.Card.Id == "SCH_538" && Active(minion)))
                return true;
            return attacker is Minion attackingMinion && attackingMinion.GetAdjacentMinions()
                .Any(minion => minion.Card.DefinitionId == "TOY_102" && Active(minion));
        }

        internal static bool BlocksHealing(Character character) =>
            ActiveCount(character.Controller.Opponent, "LEG_RLK_115") != 0;

        internal static bool EyeOfShadowLifesteal(Hero hero) =>
            ActiveCount(hero.Controller, "ETC_398") != 0;

        internal static int WeaponBonus(Weapon weapon) => weapon.Controller.Hero.Weapon == weapon
            ? 2 * ActiveCount(weapon.Controller, "SCH_519") +
                (weapon.Card.Id == "YOP_013" && weapon.Controller.Hero.Armor > 0 ? 3 : 0) : 0;

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            foreach (string id in new[]
            {
                "BAR_537", "BAR_545", "BT_781", "DMF_102", "DMF_708", "ETC_398", "GDB_103", "GDB_103e",
                "LEG_RLK_115", "REV_014", "SCH_519", "SCH_538", "TOY_102"
            })
                cards[id] = new CardDef();

            cards["WW_003"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = new SelfCondition(card => card.Card.Rarity == Rarity.LEGENDARY ||
                        card.Card[GameTag.EXCAVATE] > 0 || card.Card[GameTag.QUICKDRAW] > 0 || card.Card.Tradeable)
                }
            });
        }
    }
}
