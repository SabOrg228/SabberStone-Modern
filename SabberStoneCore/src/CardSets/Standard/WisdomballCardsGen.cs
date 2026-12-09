// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
    /// Magic Wisdomball's announced ten-card pool and an explicit approximation of its
    /// state-dependent "helpful" selector. The server's predicates and probabilities are
    /// not public; the weights below are hypotheses, not reconstructed server rules.
    /// </summary>
    internal static class WisdomballCardsGen
    {
        // The pool is fixed by the card panel. Do not replace it with only the spells seen
        // in the available replays: unseen cards remain legitimate outcomes.
        internal static readonly string[] Pool =
        {
            "CORE_CS2_023", // Arcane Intellect
            "CORE_CS2_032", // Flamestrike
            "CS2_022",      // Polymorph
            "EX1_277",      // Arcane Missiles
            "CS2_027",      // Mirror Image
            "CORE_EX1_287", // Counterspell
            "CORE_EX1_289", // Ice Barrier
            "CORE_CS2_028", // Blizzard
            "CORE_CS2_024", // Frostbolt
            "CORE_CS2_029"  // Fireball
        };

        // These inputs describe observable game state. They
        // intentionally describe only state used by this approximation, not hidden server
        // state or a claim that the original client exposes these weights.
        internal sealed class Position
        {
            public int FriendlyHand;
            public int FriendlyDeck;
            public int FriendlyBoard;
            public bool FriendlySecretZoneFull;
            public bool CounterspellActive;
            public bool IceBarrierActive;
            public int EnemyMinions;
            public int EnemyMinionTargets;
            public int EnemyCharacterTargets;
            public int EnemyHeroHealth;
        }

        internal static Position ReadPosition(Controller c)
        {
            Minion[] enemies = c.Opponent.BoardZone.GetAll()
                .Where(m => m.Card.Type == CardType.MINION && !m.ToBeDestroyed)
                .ToArray();

            return new Position
            {
                FriendlyHand = c.HandZone.Count,
                FriendlyDeck = c.DeckZone.Count,
                FriendlyBoard = c.BoardZone.Count,
                FriendlySecretZoneFull = c.SecretZone.IsFull,
                CounterspellActive = c.SecretZone.Any(p => IsCounterspell(p.Card.Id)),
                IceBarrierActive = c.SecretZone.Any(p => IsIceBarrier(p.Card.Id)),
                EnemyMinions = enemies.Length,
                EnemyMinionTargets = Cards.FromId("CS2_022").GetValidPlayTargets(in c)
                    .Count(target => target.Controller != c && !target.CantBeTargetedBySpells),
                EnemyCharacterTargets = Cards.FromId("CORE_CS2_024").GetValidPlayTargets(in c)
                    .Count(target => target.Controller != c && !target.CantBeTargetedBySpells),
                EnemyHeroHealth = c.Opponent.Hero.Health,
            };
        }

        /// <summary>
        /// Approximate utility weights. Zero means that the card is inapplicable in the
        /// current state (for example, a duplicate/full Secret or a targeted spell with no
        /// legal enemy target). Positive values retain every applicable member of the fixed
        /// pool; no value is a server probability.
        /// </summary>
        internal static Dictionary<string, double> Weights(Position p)
        {
            // The nine observed casts did not support the more elaborate utility weights
            // over this applicability baseline. Keep spell selection uniform within the
            // approximate helpful set; target selection below retains a separate heuristic.
            Dictionary<string, double> weights = Pool.ToDictionary(id => id, _ => 0.0);
            if (p.FriendlyDeck > 0 && p.FriendlyHand < Controller.MaxHandSize) weights["CORE_CS2_023"] = 1;
            if (p.EnemyMinions > 0)
            {
                weights["CORE_CS2_032"] = 1;
                weights["CORE_CS2_028"] = 1;
            }
            if (p.EnemyMinionTargets > 0) weights["CS2_022"] = 1;
            if (p.EnemyHeroHealth > 0 || p.EnemyMinions > 0) weights["EX1_277"] = 1;
            if (p.FriendlyBoard < Game.MAX_MINIONS_ON_BOARD) weights["CS2_027"] = 1;
            if (!p.FriendlySecretZoneFull && !p.CounterspellActive) weights["CORE_EX1_287"] = 1;
            if (!p.FriendlySecretZoneFull && !p.IceBarrierActive) weights["CORE_EX1_289"] = 1;
            if (p.EnemyCharacterTargets > 0)
            {
                weights["CORE_CS2_024"] = 1;
                weights["CORE_CS2_029"] = 1;
            }

            return weights;
        }

        /// <summary>
        /// Target utility used by the same approximation as <see cref="Weights(Position)"/>.
        /// The minimum weight is deliberately non-zero for a legal enemy target, so a lethal
        /// target is preferred rather than forced.
        /// </summary>
        internal static double TargetWeight(string spellId, bool enemyHero, int health, int armor, int attack)
        {
            int effectiveHealth = Math.Max(0, health) + Math.Max(0, armor);
            if (spellId == "CS2_022")
                return enemyHero ? 0 : 2 + Math.Max(0, attack) * 2;

            if (IsFireball(spellId))
                return enemyHero
                    ? 8 + (effectiveHealth <= 6 ? 16 : 0)
                    : 3 + (effectiveHealth <= 6 ? 8 : 0);

            if (IsFrostbolt(spellId))
                return enemyHero
                    ? 8 + (effectiveHealth <= 3 ? 12 : 0)
                    : 3 + (effectiveHealth <= 3 ? 5 : 0);

            return 1;
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // Puzzlemaster Khadgar: Battlecry: equip a 0/6 Wisdomball.
            cards["TOY_373"] = new CardDef(new Power { PowerTask = new WeaponTask("TOY_373t") });

            // Magic Wisdomball: at the end of its controller's turn, cast one helpful Mage
            // spell and lose one durability. The selector below is intentionally explicit as
            // an approximation because the server's helpfulness model is not documented.
            cards["TOY_373t"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new ApproximateWisdomballTask()
                }
            });

        }

        private static bool IsFireball(string id) => id == "CS2_029" || id == "CORE_CS2_029";

        private static bool IsFrostbolt(string id) => id == "CS2_024" || id == "CORE_CS2_024";

        private static bool IsCounterspell(string id) => id == "EX1_287" || id == "CORE_EX1_287";

        private static bool IsIceBarrier(string id) => id == "EX1_289" || id == "CORE_EX1_289";

        private static ICharacter SelectEnemyTarget(Spell spell, Controller c, Util.DeepCloneableRandom rnd)
        {
            List<ICharacter> targets = spell.ValidPlayTargets
                .Where(target => target.Controller != c)
                .ToList();
            if (targets.Count == 0)
                return null;

            double total = 0;
            double[] targetWeights = new double[targets.Count];
            for (int i = 0; i < targets.Count; i++)
            {
                ICharacter target = targets[i];
                bool enemyHero = target is Hero;
                int health = target is Character character ? character.Health : 0;
                int armor = target is Hero hero ? hero.Armor : 0;
                int attack = target is Minion minion ? minion.AttackDamage : 0;
                targetWeights[i] = Math.Max(0, TargetWeight(spell.Card.Id, enemyHero, health, armor, attack));
                total += targetWeights[i];
            }

            if (total <= 0)
                return null;

            double roll = rnd.NextDouble() * total;
            for (int i = 0; i < targets.Count; i++)
            {
                roll -= targetWeights[i];
                if (roll < 0)
                {
                    spell.CardTarget = targets[i].Id;
                    return targets[i];
                }
            }

            ICharacter last = targets[targets.Count - 1];
            spell.CardTarget = last.Id;
            return last;
        }

        private static void ConsumeDurability(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
        {
            // A cast-triggered effect may already have replaced the source weapon.
            if (ReferenceEquals(controller.Hero.Weapon, source))
                new DamageWeaponTask(false).Process(game, controller, source, target, stack);
        }

        private sealed class ApproximateWisdomballTask : SimpleTask
        {
            public override TaskState Process(in Game game, in Controller controller, in IEntity source,
                in IPlayable target, in TaskStack stack = null)
            {
                Dictionary<string, double> weights = Weights(ReadPosition(controller));
                double total = weights.Values.Sum(value => value > 0 ? value : 0);
                if (total <= 0)
                {
                    // This should only be reachable in an abnormal state (for example, a
                    // dead/immune enemy hero with no legal effect). Still lose durability as
                    // printed, while avoiding an empty random-pool exception.
                    ConsumeDurability(game, controller, source, target, stack);
                    return TaskState.COMPLETE;
                }

                double roll = game.Random.NextDouble() * total;
                string chosenId = Pool[Pool.Length - 1];
                foreach (string id in Pool)
                {
                    roll -= weights[id];
                    if (roll < 0)
                    {
                        chosenId = id;
                        break;
                    }
                }

                game.OnRandomHappened(true);
                Card chosenCard = Cards.FromId(chosenId);
                Spell spell = (Spell)Entity.FromCard(controller, chosenCard);
                ICharacter spellTarget = spell.Card.RequiresTarget
                    ? SelectEnemyTarget(spell, controller, game.Random)
                    : null;

                // A targeted spell with no legal enemy target is not allowed to fall through
                // to a friendly target. It fizzles and is still consumed, matching the
                // random-cast path's handling of an unavailable target.
                if (spell.Card.RequiresTarget && spellTarget == null)
                {
                    controller.GraveyardZone.Add(spell);
                    ConsumeDurability(game, controller, source, target, stack);
                    return TaskState.COMPLETE;
                }

                Choice previousChoice = controller.Choice;
                controller.Choice = null;
                game.TaskQueue.StartEvent();
                Generic.CastSpell.Invoke(controller, game, spell, spellTarget,
                    spell.ChooseOne ? game.Random.Next(1, 3) : 0);
                game.DeathProcessingAndAuraUpdate();
                game.TaskQueue.EndEvent();

                // A spell can open a follow-up Choice through its own power or a trigger.
                // Resolve those choices before restoring the trigger's prior choice; leaving
                // one behind would discard the cast's actual effect and leak stale state.
                while (controller.Choice != null)
                {
                    game.TaskQueue.StartEvent();
                    Generic.ChoicePick.Invoke(controller, game,
                        controller.Choice.Choices.Choose(game.Random));
                    game.ProcessTasks();
                    game.TaskQueue.EndEvent();
                    game.DeathProcessingAndAuraUpdate();
                }
                controller.Choice = previousChoice;

                // The trigger's source is the weapon, so false selects the controller's own
                // weapon. Attack remains unchanged; only one durability point is consumed.
                ConsumeDurability(game, controller, source, target, stack);
                return TaskState.COMPLETE;
            }
        }
    }
}
