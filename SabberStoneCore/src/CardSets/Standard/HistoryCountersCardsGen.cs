// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// effects for the history/counters family.
    ///
    /// NO new engine primitive is introduced. Every root reuses tasks the engine
    /// already owns, and each call has an already-registered precedent:
    ///
    ///   * AT_003 Fallen Hero already ships the exact aura
    ///     Aura(AuraType.HERO, Effect(GameTag.HEROPOWER_DAMAGE, ADD, 1)) in
    ///     TgtCardsGen.cs:718-721 and it works (probe: hero power did 2). The
    ///     card set keeps the existing def — nothing to add here.
    ///   * AT_004 Arcane Blast already ships
    ///     FuncNumberTask(2 + CurrentSpellPower * 2) in TgtCardsGen.cs:843-848
    ///     and it works (probe: no spell power -> 2, +1 -> 4). Nothing to add here.
    ///   * AT_005 Polymorph: Boar is the ONE defective root: the CardDef in
    ///     TgtCardsGen.cs:863-868 has PowerTask commented out, so the spell
    ///     plays but never transforms. This class overrides the key with the
    ///     same TransformTask call the normal Polymorph (CS2_022) already uses
    ///     (CoreCardsGen.cs:801): TransformTask("AT_005t", EntityType.TARGET).
    ///     AT_005t is the snapshot's own token (Boar 4/2, Charge, Beast,
    ///     cards["AT_005t"] = new CardDef() in TgtCardsGen.cs:3235).
    ///
    /// AT_003 and AT_004 retain their existing definitions in TgtCardsGen.
    /// </summary>
    internal static class HistoryCountersCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // transform to token
            // ------------------------------------------------------------------

            // AT_005 Polymorph: Boar (Mage 3, spell): Transform a minion into a
            // 4/2 Boar with Charge. Public path: the spell resolves
            // PowerTask = TransformTask over EntityType.TARGET, and
            // Generic.ChangeEntityBlock re-seats the board slot onto the token
            // AT_005t (type change spell->minion branch, Generic.cs:411-472).
            cards["AT_005"] = new CardDef(
                new Dictionary<PlayReq, int>
                {
                    { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                    { PlayReq.REQ_MINION_TARGET, 0 }
                },
                new Power
                {
                    PowerTask = new TransformTask("AT_005t", EntityType.TARGET)
                });
        }
    }
}