// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// effects for the persistent-aura family.
    ///
    /// Every effect below is a deterministic composition of the existing engine
    /// aura primitives (AuraType + Effects + SelfCondition + Restless). No new
    /// engine primitive is introduced and no enchantment card is needed: the
    /// aura carries IEffect[] directly.
    ///
    /// Spell-school filter constants come from the pinned build-251952
    /// SpellSchoolMetadata (Arcane = 1, Nature = 4), the same tag the engine
    /// stamps on every spell at load time.
    /// </summary>
    internal static class PersistentAurasCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // board stat auras
            // ------------------------------------------------------------------

            // VAN_EX1_507 Murloc Warleader: ALL other murlocs have +2/+1.
            cards["VAN_EX1_507"] = new CardDef(new Power
            {
                Aura = new MultiAura(
                    new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(2), Effects.Health_N(1)) { Condition = SelfCondition.IsRace(Race.MURLOC) },
                    new Aura(AuraType.OP_BOARD, Effects.Attack_N(2), Effects.Health_N(1)) { Condition = SelfCondition.IsRace(Race.MURLOC) })
            });

            // VAN_EX1_508 Grimscale Oracle: ALL other Murlocs have +1 Attack.
            cards["VAN_EX1_508"] = new CardDef(new Power
            {
                Aura = new MultiAura(
                    new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(1)) { Condition = SelfCondition.IsRace(Race.MURLOC) },
                    new Aura(AuraType.OP_BOARD, Effects.Attack_N(1)) { Condition = SelfCondition.IsRace(Race.MURLOC) })
            });

            // SC_412 Hellion: Your other minions have +1 Attack.
            cards["SC_412"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(1))
            });
            cards["SC_412t"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(2), Effects.Rush)
            });

            // ETC_337 Funkfin: Your minions with Divine Shield have +2 Attack.
            cards["ETC_337"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(2))
                {
                    Condition = SelfCondition.IsTagValue(GameTag.DIVINE_SHIELD, 1)
                }
            });

            // ------------------------------------------------------------------
            // board keyword auras
            // ------------------------------------------------------------------

            // DED_006 Mr. Smite: Your Pirates have Charge.
            cards["DED_006"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Charge)
                {
                    Condition = SelfCondition.IsRace(Race.PIRATE)
                }
            });

            // WW_435 Bunny Stomper: Your Beasts have Rush.
            cards["WW_435"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Rush)
                {
                    Condition = SelfCondition.IsRace(Race.BEAST)
                }
            });

            // SCH_146 Robes of Protection: Your minions have Elusive.
            // Engine Elusive = CANT_BE_TARGETED_BY_SPELLS aura effect (AuraEffects
            // index 2), which also blocks hero powers via CantBeTargetedByHeroPowers.
            cards["SCH_146"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.CantBeTargetedBySpellsAndHeroPowers)
            });

            // ------------------------------------------------------------------
            // hero / hero-power auras
            // ------------------------------------------------------------------

            // ETC_398 Eye of Shadow: Your hero has Lifesteal.
            // NOTE: NOT implementable through AuraEffects — the Hero AuraEffects
            // array is 7 slots long and Lifesteal lives at index 7 (minion-only),
            // so a HERO Lifesteal aura throws IndexOutOfRange at ApplyAuraTo.
            // Deferred with the rest of the unsupported-tag family.

            // JAIL_202 Spiderling: Your hero has +1 Attack on your turn.
            cards["JAIL_202"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HERO, Effects.Attack_N(1))
                {
                    Condition = SelfCondition.IsMyTurn,
                    Restless = true
                }
            });

            // YOP_030 Felfire Deadeye: Your Hero Power costs (1) less.
            cards["YOP_030"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.ReduceCost(1))
            });

            // TOY_381 Papercraft Angel: Your Hero Power costs (0).
            cards["TOY_381"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0))
            });

            // ------------------------------------------------------------------
            // hand cost auras
            // ------------------------------------------------------------------

            // VAN_EX1_608 Sorcerer's Apprentice: Your spells cost (1) less.
            cards["VAN_EX1_608"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = SelfCondition.IsSpell
                }
            });

            // RLK_543 Magister's Apprentice: Your Arcane spells cost (1) less.
            cards["RLK_543"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = new SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == 1)
                }
            });

            // WC_006 Lady Anacondra: Your Nature spells cost (2) less.
            cards["WC_006"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Condition = new SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == 4)
                }
            });

            // BAR_082 Barrens Trapper: Your Deathrattle cards cost (1) less.
            cards["BAR_082"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = SelfCondition.IsDeathrattleCard
                }
            });
        }
    }
}