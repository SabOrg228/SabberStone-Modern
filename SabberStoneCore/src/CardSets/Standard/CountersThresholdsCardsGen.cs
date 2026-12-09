// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// effects for the counter/threshold/for-each family.
    ///
    /// The family reads a value from accumulated state instead of a constant:
    ///  - cost-for-each: AdaptiveCostEffect(SUB) against a Controller/zone counter
    ///    (AV_134 cards played this turn, AV_265 friendly minions died this game,
    ///    DMF_060 spells cast this game, RLK_651 current Armor, SW_062 other cards
    ///    in hand);
    ///  - for-each buffs: a one-shot count read at resolution time, applied through
    ///    Enchants.AddAttackHealthScriptTag (CATA_138 per friendly minion,
    ///    ETC_410 per minion that died this turn) or a permanent AdaptiveEffect aura
    ///    (REV_242 per Imp controlled);
    ///  - threshold: AdaptiveCostEffect(SET, Manathirst(7)) for the BT_132/BT_134
    ///    "Costs (0) if you have at least 7 Mana Crystals", and
    ///    ConditionTask -> FlagTask battlecries for BAR_313/CORE_BAR_313
    ///    (restored Health this turn) and BAR_547 (10 Hero Power damage this game).
    ///
    /// Every effect is a deterministic composition of existing engine tasks. No
    /// RandomTask / Discover / pool involvement is used, and no new engine
    /// primitive is introduced. All enchantment IDs (CATA_138e, ETC_410e, BT_132e,
    /// BAR_313e) exist in the frozen HearthstoneJSON build-251952 snapshot.
    /// </summary>
    internal static class CountersThresholdsCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // cost-for-each
            // ------------------------------------------------------------------

            // AV_134 Frostwolf Warmaster: Costs (1) less for each card played this turn.
            cards["AV_134"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsPlayedThisTurn)
            });

            // AV_265 Ur'zul Giant: Costs (1) less for each friendly minion that died this game.
            cards["AV_265"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.NumFriendlyMinionsThatDiedThisGame)
            });

            // DMF_060 Umbral Owl: Rush. Costs (1) less for each spell cast this game.
            cards["DMF_060"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.NumSpellsPlayedThisGame)
            });

            // RLK_651 Crypt Keeper: Taunt. Costs (1) less for each Armor you have.
            cards["RLK_651"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Armor)
            });

            // SW_062 Goldshire Gnoll: Rush. Costs (1) less for each other card in your hand.
            // "other" excludes the Gnoll itself, which is in the hand while the aura computes.
            cards["SW_062"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => System.Math.Max(0, p.Controller.HandZone.Count - 1))
            });

            // ------------------------------------------------------------------
            // for-each buffs
            // ------------------------------------------------------------------

            // CATA_138 Forest's Gift: Give a friendly minion +1/+1 for each minion you control.
            // CountTask counts the full friendly board (the chosen friendly minion is already
            // on the board for a spell, so it is included), then the enchantment applies the
            // count through the script tag.
            cards["CATA_138"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }
            }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new CountTask(EntityType.MINIONS),
                    new AddEnchantmentTask("CATA_138e", EntityType.TARGET, true))
            });

            // REV_242 Flustered Librarian: Has +1 Attack for each Imp you control.
            // Imps carry Race.DEMON in the frozen build (the metadata uses the (GameTag)1965
            // imp marker tag for the same set); count DEMON race on the board.
            cards["REV_242"] = new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
                    p => p.Controller.BoardZone.GetAll(q => q.IsRace(Race.DEMON)).Length)
            });

            // ETC_410 Snakebite: Rush. Battlecry: Gain +1/+1 for each minion that died this turn.
            cards["ETC_410"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => p.Controller.NumFriendlyMinionsThatDiedThisTurn),
                    new AddEnchantmentTask("ETC_410e", EntityType.SOURCE, true))
            });

            // ------------------------------------------------------------------
            // threshold costs
            // ------------------------------------------------------------------

            // BT_132 Ironbark: Give a minion +1/+3 and Taunt. Costs (0) if at least 7 Mana Crystals.
            cards["BT_132"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new AddEnchantmentTask("BT_132e", EntityType.TARGET),
                Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET, SelfCondition.Manathirst(7))
            });

            // BT_134 Bogbeam: Deal $3 damage to a minion. Costs (0) if at least 7 Mana Crystals.
            cards["BT_134"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new DamageTask(3, EntityType.TARGET, true),
                Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET, SelfCondition.Manathirst(7))
            });

            // ------------------------------------------------------------------
            // threshold battlecries
            // ------------------------------------------------------------------

            // BAR_313 / CORE_BAR_313 Priest of An'she:
            //   Taunt. Battlecry: If you've restored Health this turn, gain +3/+3.
            Power priestOfAnshe = new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.HERO,
                        new SelfCondition(me => me.Controller.AmountHealedThisTurn > 0)),
                    new FlagTask(true, new AddEnchantmentTask("BAR_313e", EntityType.SOURCE)))
            };
            cards["CORE_BAR_313"] = new CardDef(priestOfAnshe);
            cards["BAR_313"] = cards["CORE_BAR_313"];

            // BAR_547 Mordresh Fire Eye:
            //   Battlecry: If you've dealt 10 damage with your Hero Power this game, deal 10
            //   damage to all enemies.
            cards["BAR_547"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.HERO,
                        new SelfCondition(me => me.Controller.NumHeroPowerDamageThisGame >= 10)),
                    new FlagTask(true, new DamageTask(10, EntityType.ENEMIES, true)))
            });

            // ------------------------------------------------------------------
            // Native enchantments used by the effects above. These are not
            // collectible roots; they are registered so AddEnchantmentTask resolves
            // the exact snapshot IDs instead of an invented placeholder.
            // ------------------------------------------------------------------

            cards["CATA_138e"] = new CardDef(new Power
            {
                Enchant = Enchants.Enchants.AddAttackHealthScriptTag
            });
            cards["ETC_410e"] = new CardDef(new Power
            {
                Enchant = Enchants.Enchants.AddAttackHealthScriptTag
            });
            cards["BT_132e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(3), Effects.TauntEff)
            });
            cards["BAR_313e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3))
            });
        }
    }
}
