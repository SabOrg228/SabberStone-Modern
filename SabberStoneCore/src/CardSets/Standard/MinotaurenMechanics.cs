// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class MinotaurenMechanics
    {
        internal const GameTag SpellManaSpent = (GameTag)112051;

        internal static void OnManaPaid(Controller controller, IPlayable source, int amount)
        {
            if (source is Spell && amount > 0)
                controller[SpellManaSpent] += amount;
        }

        internal static void OnDamageDealt(IPlayable source, int amount)
        {
            if (amount > 0 && source is Minion minotaur && minotaur.Card.Id == "TTN_466" &&
                !minotaur.IsSilenced && minotaur.Zone == minotaur.Controller.BoardZone)
                minotaur.Controller.Hero.GainArmor(minotaur, amount);
        }
    }
}
