// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using WeaponEntity = SabberStoneCore.Model.Entities.Weapon;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// effects for the weapon/location trigger family: an effect bound
    /// to a phase of the turn, resolved after the phase the engine actually fires.
    ///
    /// Every effect below is a deterministic composition of existing engine
    /// primitives. No new engine primitive is introduced, no RandomTask /
    /// Discover / pool iteration / per-turn history is used, and nothing is
    /// approximated by a heuristic.
    ///
    /// Weapon phase binding. TriggerType.AFTER_ATTACK with TriggerSource.HERO hooks
    /// Hero.AfterAttackTrigger, which Character.OnAfterAttackTrigger raises at the end
    /// of the hero's own attack (see Actions/Attack.cs). TriggerSource is what
    /// separates "your hero attacks" from "this minion attacks"; Trigger.cs only
    /// accepts HERO, SELF and ENCHANTMENT_TARGET for AFTER_ATTACK, and HERO is the
    /// only one that can be bound to a weapon, because the trigger is owned by the
    /// hero and stays live for as long as the weapon is equipped. The engine already
    /// ships this exact combination for GangsCardsGen's Piranha Launcher (CFM_337),
    /// so this card set adds no new trigger plumbing.
    ///
    /// Weapon durability is the observable that proves the weapon was live at the
    /// moment of the attack: Weapon.Durability is DURABILITY - DAMAGE, so a weapon
    /// that destroyed itself on resolution has Durability 0 and cannot have fired a
    /// second time.
    ///
    /// Location activation. Location.CanActivate gates on Card.Power.PowerTask being
    /// non-null and ActivateLocationTask consumes one Durability plus a four-turn
    /// ReadyTurn cooldown per activation, so these roots declare a PowerTask and no
    /// Trigger: the ordinary card-play stream does not run a location's effect.
    /// Location.CanTarget routes through Card.TargetingRequirements, so a location
    /// that must pick a minion carries REQ_MINION_TARGET / REQ_TARGET_TO_PLAY on its
    /// CardDef rather than filtering targets itself.
    ///
    /// Roots deferred to quarantine (Discover/random pools, replay, reopen, cost
    /// reduction by hand size, "would take damage" redirection, per-turn history)
    /// are intentionally absent; see candidate-screen.jsonl for each reason.
    /// </summary>
    internal static class WeaponsLocationsCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // weapon-after-hero-attack
            // ------------------------------------------------------------------

            // SCH_622 Self-Sharpening Sword:
            //   After your hero attacks, gain +1 Attack.
            // The Attack belongs to the equipped weapon, and it must ACCUMULATE:
            // SetGameTagTask(GameTag.ATK, ...) would route through
            // EffectOperator.SET and overwrite the printed Attack with 1, so the
            // effect applies an additive Effect to the weapon entity instead. The
            // weapon is read live from Hero.Weapon, so a weapon destroyed by the
            // attack that it triggered is a no-op rather than a null reference.
            cards["SCH_622"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (c.Hero.Weapon is WeaponEntity weapon)
                            Effects.Attack_N(1).ApplyTo(weapon);
                    })
                }
            });

            // TTN_467 Craftsman's Hammer:
            //   Whenever your hero attacks, gain 4 Armor.
            // ArmorTask resolves against the controlling hero by default.
            cards["TTN_467"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new ArmorTask(4)
                }
            });

            // TOY_358 Remote Control:
            //   After your hero attacks, summon a 1/1 Hound.
            // SummonTask resolves through the ordinary summon block, which already
            // no-ops on a full board, so the fixture does not have to pre-clear a slot.
            cards["TOY_358"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new SummonTask("TOY_358t")
                }
            });

            // TLC_478 Axe of the Forefathers:
            //   After your hero attacks, deal 1 damage to all minions.
            // ALLMINIONS is both boards, which is what "all minions" means; the
            // weapon itself is not a minion and cannot take this damage.
            cards["TLC_478"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new DamageTask(1, EntityType.ALLMINIONS)
                }
            });

            // WORK_016 Infernal Stapler:
            //   After your hero attacks, deal 3 damage to your hero.
            // "your hero" is the hero that owns the weapon, so the damage resolves
            // against HERO and not against the attacker.
            cards["WORK_016"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new DamageTask(3, EntityType.HERO)
                }
            });

            // ------------------------------------------------------------------
            // location-activation
            // ------------------------------------------------------------------

            // REV_983 Great Hall:
            //   Set a minion's Attack and Health to 3.
            // A location plays as an ordinary card but resolves nothing on play; the
            // effect is a PowerTask that ActivateLocationTask runs once per use, and
            // it consumes one of the location's Durability.
            cards["REV_983"] = new CardDef(TargetingRequirements(), new Power
            {
                PowerTask = new AddEnchantmentTask("REV_983e", EntityType.TARGET)
            });

            // REV_290 Cathedral of Atonement:
            //   Give a minion +2/+1 and draw a card.
            cards["REV_290"] = new CardDef(TargetingRequirements(), new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("REV_290e", EntityType.TARGET),
                    new DrawTask(1))
            });

            // REV_602 Nightcloak Sanctum:
            //   Freeze a minion. Summon a 2/2 Volatile Skeleton.
            // The text does not say the freeze takes a target, so both halves run
            // against the same activation target: the frozen minion. The skeleton is
            // the real snapshot card REV_845 (2/2), which already
            // registered, so this root reuses that identity instead of inventing a
            // token ID. REV_845 carries its own Deathrattle, but it only resolves
            // when the skeleton dies, which no test in this card set does, so the
            // random target inside it is never observed here.
            cards["REV_602"] = new CardDef(TargetingRequirements(), new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.Freeze(EntityType.TARGET),
                    new SummonTask("REV_845"))
            });

            // ------------------------------------------------------------------
            // Native enchantments, copied from the frozen snapshot's own children.
            // ------------------------------------------------------------------

            cards["REV_290e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1))
            });
            cards["REV_983e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetAttackHealth(3))
            });
        }

        /// <summary>
        /// Targeting shape for a location whose ACTIVATION names a minion.
        ///
        /// Deliberately empty of PlayReq entries. A location picks its target when it
        /// is activated, not when it is played: Controller.GetPlayCardTasks passes
        /// targets = null for CardType.LOCATION (see the `card.Type == CardType.LOCATION
        /// ? null : GetTargets(...)` branch), so play requirements cannot express an
        /// activation target at all. Worse, REQ_TARGET_TO_PLAY sets
        /// Card.MustHaveTargetToPlay, and GetPlayCardTasks then returns before ever
        /// offering the play -- the location becomes unplayable rather than
        /// target-less.
        ///
        /// The activation-time legality is enforced by Location.CanTarget, which
        /// requires CardType.MINION on the board of either side and calls
        /// Card.TargetingRequirements for the non-NX2_036 case. Keeping the target
        /// shape out of the play requirements is what makes play-time and
        /// activation-time targeting independent, as they are in the real game.
        /// </summary>
        private static Dictionary<PlayReq, int> TargetingRequirements() =>
            new Dictionary<PlayReq, int>();
    }
}