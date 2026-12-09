// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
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
    /// effects for the copy/transform family.
    ///
    /// NO new engine primitive is introduced. Every card reuses tasks the engine
    /// already owns:
    ///   * SummonCopyTask(EntityType.SOURCE) builds a second minion from the
    ///     source's own native tags, so the copy carries the printed keywords.
    ///     It also returns TaskState.STOP on a full board, and Options() already
    ///     refuses to offer a minion when the board is full.
    ///   * TransformCopyTask() re-uses the played minion's board entity, copies
    ///     the target's internal attributes onto it and re-seats its zone slot.
    ///   * ConditionTask + FlagTask gate a task on observable state, the same
    ///     shape froze for hero/armor/board conditions.
    ///   * Power.ComboTask is the engine's own combo path: PlayCard activates
    ///     COMBO (and never POWER) when Card.Combo is set and COMBO_ACTIVE is 1.
    ///
    /// Deliberately NOT here, with a per-root reason recorded in the card set
    /// This includes copies into hand or deck, copies of the opponent's cards,
    /// "get a copy" of a spell or of a card from the deck, per-turn copies,
    /// copy-count modifiers (for each turn in a row / for each Dragon),
    /// random-cost transforms, Secrets, infuses, Dark Gifts, Corpses,
    /// Temporary/KINDRED tokens, Starship and Colossal forms, and any copy whose
    /// stats are then modified (a 1/1 copy, a copy with Rush granted, a copy of
    /// a card from the deck).
    /// </summary>
    internal static class CopyTransformCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // unconditional self-copy
            // ------------------------------------------------------------------

            // SCH_133 Wolpertinger: Battlecry: Summon a copy of this.
            cards["SCH_133"] = new CardDef(new Power
            {
                PowerTask = new SummonCopyTask(EntityType.SOURCE)
            });

            // TSC_960 Twin-fin Fin Twin: Rush. Battlecry: Summon a copy of this.
            cards["TSC_960"] = new CardDef(new Power
            {
                PowerTask = new SummonCopyTask(EntityType.SOURCE)
            });

            // ------------------------------------------------------------------
            // condition-gated self-copy
            // ------------------------------------------------------------------

            // BAR_846 Mor'shan Elite: Taunt. Battlecry: If your hero attacked this
            // turn, summon a copy of this. NumAttacksThisTurn is per-turn state
            // the engine already tracks: Game.cs:757 resets it on turn start.
            // EntityType.HERO resolves as IPlayable, so the gate casts to
            // ICharacter to reach the attack counter.
            cards["BAR_846"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.HERO,
                        new SelfCondition(hero =>
                            hero is ICharacter character && character.NumAttacksThisTurn > 0)),
                    new FlagTask(true, new SummonCopyTask(EntityType.SOURCE)))
            });

            // ------------------------------------------------------------------
            // combo-gated self-copy
            // ------------------------------------------------------------------

            // TIME_710 Troubled Double: Stealth. Combo: Summon a copy of this.
            // ComboTask is not a self-summoning hack: PlayCard activates COMBO
            // instead of POWER whenever Card.Combo is set and COMBO_ACTIVE is 1,
            // so the copy only happens after another card was played this turn.
            cards["TIME_710"] = new CardDef(new Power
            {
                ComboTask = new SummonCopyTask(EntityType.SOURCE)
            });

            // ------------------------------------------------------------------
            // transform into a copy of a chosen damaged minion
            // ------------------------------------------------------------------

            // YOG_501 Battleworn Faceless: Battlecry: Transform into a copy of a
            // damaged minion. TransformCopyTask copies the target's internal
            // attributes (including its damage) onto this minion's own entity and
            // re-seats the board slot, which is why the copy keeps the target's
            // remaining Health instead of its full base Health.
            cards["YOG_501"] = new CardDef(new Power
            {
                PowerTask = new TransformCopyTask()
            });
        }
    }
}