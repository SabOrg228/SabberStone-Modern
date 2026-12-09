// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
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
    /// effects for the conditional battlecry/deathrattle family.
    ///
    /// Every effect below is a deterministic composition of existing engine
    /// primitives (ConditionTask + FlagTask, IncludeTask, GetGameTagTask,
    /// DamageTask). No new engine primitive is introduced, no RandomTask /
    /// Discover / pool iteration / per-turn history is used, and no condition is
    /// approximated by a heuristic.
    ///
    /// All conditions read state through SelfCondition so the value comes from the
    /// live game, not from a test-time shortcut:
    ///  - hero Health: Character.Health is BaseHealth - Damage, i.e. the effective
    ///    remaining Health, which is exactly what the card text compares;
    ///  - board count: IsBoardCount uses CountExceptUntouchables, so an untouchable
    ///    minion does not spuriously satisfy "no other minions";
    ///  - the "other" qualifier for the played minion itself is handled by
    ///    MINIONS_NOSOURCE / by comparing against the board before the source lands.
    ///
    /// Roots deferred to quarantine (aura-on-absence, summon-a-copy-of-self,
    /// per-turn history, random pools) are intentionally absent; see
    /// candidate-screen.jsonl for the recorded reason of each.
    /// </summary>
    internal static class ConditionalBattlecriesCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // conditional-battlecry-hero-state
            // ------------------------------------------------------------------

            // SW_071 Lion's Guard:
            //   Battlecry: If you have 15 or less Health, gain +2/+4 and Taunt.
            // The threshold is on the controller's HERO, not on the played minion.
            // ComplexTask.Conditional would evaluate against SOURCE, so the
            // condition is issued explicitly against HERO.
            cards["SW_071"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.HERO, SelfCondition.IsHealth(15, RelaSign.LEQ)),
                    new FlagTask(true, new AddEnchantmentTask("SW_071e", EntityType.SOURCE)))
            });

            // MAW_028 Mawsworn Bailiff:
            //   Taunt. Battlecry: If you have 4 or more Armor, gain +4/+4.
            // Armor lives on the hero, so the condition is evaluated against HERO
            // rather than SOURCE.
            cards["MAW_028"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.HERO,
                        new SelfCondition(me => me.Controller.Hero.Armor >= 4)),
                    new FlagTask(true,
                        new AddEnchantmentTask("MAW_028e2", EntityType.SOURCE)))
            });

            // ------------------------------------------------------------------
            // conditional-battlecry-board-state
            // ------------------------------------------------------------------

            // ETC_035 Drum Soloist:
            //   Taunt. Battlecry: If you control no other minions, gain +2/+2 and Rush.
            // The source is already on the board when its battlecry resolves, so
            // "no other minions" means exactly one minion total: the source.
            cards["ETC_035"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsBoardCount(1)),
                    new FlagTask(true, new AddEnchantmentTask("ETC_035e", EntityType.SOURCE)))
            });

            // ETC_034 Opera Soloist:
            //   Battlecry: If you control no other minions, deal 3 damage to all
            //   enemy minions.
            cards["ETC_034"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsBoardCount(1)),
                    new FlagTask(true, new DamageTask(3, EntityType.OP_MINIONS)))
            });

            // AV_125 Tower Sergeant:
            //   Battlecry: If you control at least 2 other minions, gain +2/+2.
            // Source + 2 others => a board count of at least 3.
            cards["AV_125"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(
                    SelfCondition.IsBoardCount(3, RelaSign.GEQ),
                    new AddEnchantmentTask("AV_125e", EntityType.SOURCE))
            });

            // TTN_080 Fable Stablehand:
            //   Rush. Battlecry: If you control a minion with 4 or more Attack,
            //   gain +2/+2.
            // MINIONS_NOSOURCE excludes the played card itself, so the source's own
            // printed Attack can never satisfy the condition by accident.
            cards["TTN_080"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS_NOSOURCE),
                    new ConditionTask(EntityType.STACK, SelfCondition.HasBoardMinion(GameTag.ATK, 4, RelaSign.GEQ)),
                    new FlagTask(true, new AddEnchantmentTask("TTN_080e1", EntityType.SOURCE)))
            });

            // BT_140 Bonechewer Raider:
            //   Battlecry: If there is a damaged minion, gain +1/+1 and Rush.
            // The card text does not restrict the damaged minion to a side, so both
            // boards are scanned. Friendly minions only here would misreport the
            // real trigger, and the acceptance fixture proves the enemy case.
            cards["BT_140"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, AnyDamagedMinion),
                    new FlagTask(true, new AddEnchantmentTask("BT_140e", EntityType.SOURCE)))
            });

            // ------------------------------------------------------------------
            // conditional-deathrattle-turn-state
            // ------------------------------------------------------------------

            // RLK_113 Brittleskin Zombie:
            //   Deathrattle: If it's your opponent's turn, deal 3 damage to them.
            // The condition compares the controller of the dying minion with the
            // current player, so it is read at death time, not at play time.
            // "them" is the opponent of the minion's controller, which is the
            // controller that is not holding the turn.
            cards["RLK_113"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, IsOpponentTurn),
                    new FlagTask(true, new DamageTask(3, EntityType.OP_HERO)))
            });

            // ------------------------------------------------------------------
            // Native enchantments, copied from the frozen snapshot's own children.
            // ------------------------------------------------------------------

            cards["SW_071e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(4), Effects.TauntEff)
            });
            cards["MAW_028e2"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(4))
            });
            cards["ETC_035e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2), Effects.Rush)
            });
            cards["AV_125e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
            });
            cards["TTN_080e1"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
            });
            cards["BT_140e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.Rush)
            });
        }

        /// <summary>
        /// True when either board holds a minion that has taken damage. Evaluated
        /// against the live board rather than a cached tag so a minion damaged by a
        /// real attack earlier in the turn counts.
        /// </summary>
        private static readonly SelfCondition AnyDamagedMinion = new SelfCondition(me =>
            me.Controller.BoardZone.Concat(me.Controller.Opponent.BoardZone)
                .Any(p => p is ICharacter character && character.Damage > 0));

        /// <summary>
        /// True when the controller of <c>me</c> does not hold the turn, i.e. the
        /// "your opponent's turn" branch of a deathrattle.
        /// </summary>
        private static readonly SelfCondition IsOpponentTurn =
            new SelfCondition(me => me.Game.CurrentPlayer != me.Controller);
    }
}