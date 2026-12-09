// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// SECRET family (11 collectible roots + 2 summoned
    /// tokens, all read from the frozen HearthstoneJSON build-251952 snapshot).
    ///
    /// Registration notes:
    /// - LOE_021 Dart Trap and LOE_027 Sacred Trial are already registered and
    ///   covered by regression tests via
    ///   LoeCardsGen; re-registering would replace the legacy implementations,
    ///   so they are excluded.
    /// - AV_226 Ice Trap ("When your opponent casts a spell, return it to their
    ///   hand instead. It costs (1) more.") requires bouncing a spell back to
    ///   hand. The engine counter flow (PlaySpell: if (spell.IsCountered)
    ///   c.GraveyardZone.Add(spell)) unconditionally sends a countered spell to
    ///   the graveyard, and CastSpell.Invoke also ends in the graveyard; no
    ///   task moves a non-minion Playable back to the hand zone. The card is
    ///   therefore deferred with this recorded reason and not registered here.
    ///
    /// Trigger semantics used below (verified against Trigger.cs and legacy
    /// secrets): in an ATTACK trigger TARGET/source = the attacking character
    /// and CurrentEventData.EventTarget = the defender; in a CAST_SPELL /
    /// AFTER_PLAY_MINION trigger TARGET/source = the spell / played minion.
    /// A secret's trigger fires only on the opponent's turn (secret owner
    /// exhaustion), so "a friendly minion is attacked" is expressed by
    /// IsProposedDefender(CardType.MINION) and "an enemy minion attacks" needs
    /// no friendship check (the attacker is always the opponent's minion).
    /// </summary>
    public class SecretsCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            RevealingSecretIds(cards);
        }

        private static void RevealingSecretIds(IDictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------
            // SPELL - HUNTER
            // [CORE_ULD_152] Pressure Plate - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["CORE_ULD_152"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new RandomTask(1, EntityType.OP_MINIONS),
                        new DestroyTask(EntityType.STACK))
                }
            });

            // ------------------------------------------------------------
            // SPELL - HUNTER
            // [MAW_010] Motion Denied - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["MAW_010"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = new SelfCondition(p => p.Controller.NumCardsPlayedThisTurn >= 3),
                    SingleTask = ComplexTask.Secret(new DamageTask(6, EntityType.OP_HERO, true))
                }
            });

            // ------------------------------------------------------------
            // SPELL - HUNTER
            // [TTN_504] Bait and Switch - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["TTN_504"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(
                        new AddEnchantmentTask("TTN_504e", EntityType.EVENT_TARGET))
                }
            });

            // ------------------------------------------------------------
            // SPELL - MAGE
            // [BAR_812] Oasis Ally - COST:3
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["BAR_812"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(new SummonTask("CS2_033"))
                }
            });

            // ------------------------------------------------------------
            // SPELL - MAGE
            // [BT_003] Netherwind Portal - COST:3
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["BT_003"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(
                        new RandomMinionTask(GameTag.COST, 4),
                        new SummonTask(SummonSide.SPELL))
                }
            });

            // ------------------------------------------------------------
            // SPELL - ROGUE
            // [BT_042] Bamboozle - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["BT_042"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(
                        new TransformMinionTask(EntityType.EVENT_TARGET, 3))
                }
            });

            // ------------------------------------------------------------
            // SPELL - ROGUE
            // [BT_707] Ambush - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["BT_707"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new SummonTask("BT_707t"))
                }
            });

            // ------------------------------------------------------------
            // SPELL - ROGUE
            // [BT_709] Dirty Tricks - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["BT_709"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new DrawTask(2))
                }
            });

            // ------------------------------------------------------------
            // SPELL - ROGUE
            // [DMF_513] Shadow Clone - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["DMF_513"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    // only a minion's attack (as EX1_594); a hero attack threw in SummonCopyTask
                    TriggerSource = TriggerSource.OP_MINIONS,
                    Condition = SelfCondition.IsProposedDefender(CardType.HERO),
                    SingleTask = ComplexTask.Secret(
                        new SummonCopyTask(EntityType.TARGET, addToStack: true),
                        new SetGameTagTask(GameTag.STEALTH, 1, EntityType.STACK))
                }
            });

            // ------------------------------------------------------------
            // SPELL - ROGUE
            // [REV_827] Sticky Situation - COST:2
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["REV_827"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new SummonTask("REV_827t"))
                }
            });

            // ------------------------------------------------------------
            // SPELL - PALADIN
            // [WC_033] Judgment of Justice - COST:1
            // GameTag: SECRET = 1
            // ------------------------------------------------------------
            cards["WC_033"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = SelfCondition.IsMinion,
                    SingleTask = ComplexTask.Secret(
                        new SetGameTagTask(GameTag.ATK, 1, EntityType.TARGET),
                        new SetGameTagTask(GameTag.HEALTH, 1, EntityType.TARGET))
                }
            });

            // ------------------------------------------------------------
            // TOKEN - ROGUE
            // [BT_707t] Ambusher - COST:2 [2/3] <b>Poisonous</b>
            // ------------------------------------------------------------
            cards["BT_707t"] = new CardDef(new Power
            {
            });

            // ------------------------------------------------------------
            // TOKEN - ROGUE
            // [REV_827t] Spider - COST:3 [3/4] <b>Stealth</b>
            // ------------------------------------------------------------
            cards["REV_827t"] = new CardDef(new Power
            {
            });

            // ------------------------------------------------------------
            // ENCHANTMENT - HUNTER
            // [TTN_504e] Bait and Switched - +3/+3
            // ------------------------------------------------------------
            cards["TTN_504e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3))
            });
        }
    }
}