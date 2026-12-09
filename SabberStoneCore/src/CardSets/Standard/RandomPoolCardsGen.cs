// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// effects for the random-pool family: a printed random choice
    /// that the engine resolves by itself, with no offer shown to the player.
    ///
    /// NO new engine primitive is introduced. Every root is a composition of tasks
    /// the engine already ships, each of which has at least one already-registered
    /// card proving the exact same task call:
    ///
    ///   * ComplexTask.DamageRandomTargets(targets, entityType, amount) is the whole
    ///     "damage to a random enemy" mechanism. It already spells the two EntityType
    ///     variants this card set needs, and the difference between them is the
    ///     printed difference between "a random enemy" and "a random enemy minion":
    ///       - EntityType.ENEMIES   -> IncludeTask returns the opponent hero plus the
    ///         opponent board (IncludeTask.cs:295), so the hero is a legal target.
    ///       - EntityType.OP_MINIONS -> opponent board only, hero excluded.
    ///     Already-registered precedents: BOT_606 DeathrattleTask over OP_MINIONS
    ///     (BoomsdayCardsGen.cs:3222), NEW1_019 AFTER_SUMMON over ENEMIES
    ///     (Expert1CardsGen.cs:5142), EX1_298 TURN_END over ENEMIES
    ///     (HofCardsGen.cs:439).
    ///
    ///   * ComplexTask.SummonRandomMinion(GameTag.COST, N) is the whole
    ///     "summon a random N-Cost minion" mechanism. RandomMinionTask reads
    ///     Cards.CostMinionCards(game.FormatType)[N], which is grouped from the
    ///     whole format pool of MINION-type collectible cards, so it is not
    ///     class-restricted and it is not deck-relative. Already-registered
    ///     precedents: DalaranCardsGen.cs:2592 and :2951.
    ///
    ///   * Randomness is the seeded Game.Random. RandomMinionTask and
    ///     RandomTask both call game.OnRandomHappened(true) and draw through
    ///     Game.Random, which is seeded from GameConfig.RandomSeed, so the same
    ///     seed reproduces the same draw. No test in this card set asserts which
    ///     particular card was drawn.
    ///
    /// Deliberately NOT here, with a per-root reason recorded in the card set
    /// REMAINDEr: "discard a random card" (no collectible unregistered root has
    /// that text on its own -- every printed variant also names a copy, a school
    /// filter, a second player's hand or a Kindred swap), multi-target pools,
    /// "damage randomly split among all enemies" (a different mechanism than
    /// DamageRandomTargets: it splits one amount across several targets), pools
    /// with a second clause (Corrupt, Kindred, Imbue, Manathirst, Outcast, a stat
    /// grant, a Taunt grant, a Dormant turn count), "for each card in your hand"
    /// and other count-relative pools, Discover-shaped random pools (
    /// owns those), and cards whose random pool is relative to a zone
    /// (from your hand, from your deck).
    /// </summary>
    internal static class RandomPoolCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ------------------------------------------------------------------
            // deathrattle: damage to a random enemy, hero included
            // ------------------------------------------------------------------

            // RLK_029 Shatterskin Gargoyle (Neutral 6, 4/6, Taunt, Undead):
            //   Taunt. Deathrattle: Deal 4 damage to a random enemy.
            // ENEMIES, not OP_MINIONS: the printed text says "enemy" and the
            // engine's own convention (NEW1_019, EX1_298) maps bare "a random
            // enemy" onto ENEMIES, whose pool contains the opponent hero.
            cards["RLK_029"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 4)
            });

            // ------------------------------------------------------------------
            // battlecry: damage to a random enemy MINION only
            // ------------------------------------------------------------------

            // TTN_456 Thornveil Tentacle (Warlock 2, 2/2, Lifesteal):
            //   Lifesteal. Battlecry: Deal 2 damage to a random enemy minion.
            // OP_MINIONS is the printed difference from RLK_029: the hero is not
            // an "enemy minion", so it must not be in the pool. Lifesteal needs
            // no task of its own -- Character.TakeDamage reads HasLifeSteal on
            // the damage SOURCE (Character.cs:435) and heals by the damage
            // actually dealt, and the LIFESTEAL flag rides the metadata row.
            cards["TTN_456"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 2)
            });

            // ------------------------------------------------------------------
            // deathrattle: summon a random N-Cost minion
            // ------------------------------------------------------------------

            // SCH_711 Plagued Protodrake (Neutral 8, 8/8, Dragon):
            //   Deathrattle: Summon a random 7-Cost minion.
            cards["SCH_711"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 7)
            });

            // ------------------------------------------------------------------
            // battlecry: summon a random N-Cost minion
            // ------------------------------------------------------------------

            // CORE_REV_308 Maze Guide (Neutral 2, 1/1):
            //   Battlecry: Summon a random 2-Cost minion.
            cards["CORE_REV_308"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.SummonRandomMinion(GameTag.COST, 2)
            });

            // ------------------------------------------------------------------
            // end of your turn: damage to a random enemy minion
            // ------------------------------------------------------------------

            // YOP_034 / CORE_YOP_034 Runaway Blackwing (Neutral 10, 10/10, Dragon):
            //   At the end of your turn, deal 10 damage to a random enemy minion.
            // TURN_END with EitherTurn left at its default false, which is what
            // makes it "your turn": Trigger.cs:643 returns early when the firing
            // controller is not the owner, so the opponent's turn end does not
            // trigger it. That is the same shape as EX1_298, the already
            // registered "At the end of your turn, deal N damage to a random
            // enemy". The printed "minion" half is the OP_MINIONS pool.
            Power endOfTurnRandomEnemyMinion = new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 10)
                }
            };
            cards["YOP_034"] = new CardDef(endOfTurnRandomEnemyMinion);
            cards["CORE_YOP_034"] = new CardDef(endOfTurnRandomEnemyMinion);
        }
    }
}