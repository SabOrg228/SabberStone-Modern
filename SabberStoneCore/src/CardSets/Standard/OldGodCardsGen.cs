// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Old Gods: activatable minions and their four native ability cards.</summary>
    internal static class OldGodCardsGen
    {
        internal static string[] AbilityIds(string id) => id switch
        {
            "BE_009" => new[] { "BE_009t1", "BE_009t2", "BE_009t3", "BE_009t4" },
            "BE_013" => new[] { "BE_013t1", "BE_013t2", "BE_013t3", "BE_013t4" },
            "BE_017" => new[] { "BE_017t3", "BE_017t4", "BE_017t5", "BE_017t6" },
            "BE_784" => new[] { "BE_784t1", "BE_784t2", "BE_784t3", "BE_784t4" },
            _ => null
        };

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["BE_009"] = new CardDef(new Power
            {
                // The original battlecry ends the current turn and hands an
                // extra turn to the same controller.  The post-Process hook in
                // YoggAutoplay owns the state-machine transition so this task
                // only arms it and remains safe inside the battlecry queue.
                PowerTask = new CustomTask((g, c, s, t, st) => YoggAutoplay.Arm(c))
            });
            cards["BE_013"] = new CardDef();
            cards["BE_017"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller[OldGodMechanics.NzothDeathrattleSummons])
            });
            cards["BE_784"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    int paid = c[OldGodMechanics.YshaarjManaOnMinions] -
                        ((s as Playable)?.PlayedManaCost ?? 0);
                    if (paid >= 30)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("BE_784e"), (IPlayable)s, s);
                })
            });
            cards["BE_703"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                    YoggAutoplay.DrawDrestagath(g, c))
            });

            AddYogg(cards);
            AddCthun(cards);
            AddNzoth(cards);
            AddYshaarj(cards);
        }

        private static Dictionary<PlayReq, int> Reqs(params PlayReq[] reqs) =>
            reqs.ToDictionary(r => r, _ => 0);

        private static void AddCthun(IDictionary<string, CardDef> cards)
        {
            cards["BE_013t1"] = Effect((g, c, s, t) => CthunWrath(g, c, (IPlayable)s));
            cards["BE_013t2"] = Effect((g, c, s, t) => CthunDomain(g, c, (Minion)s));
            cards["BE_013t3"] = new CardDef(Reqs(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET),
                new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is ICharacter target) CthunGlare(g, c, (IPlayable)s, target);
                }) });
            cards["BE_013t4"] = Effect((g, c, s, t) => CthunServants(g, c, (IPlayable)s));
            cards["BE_013t5"] = new CardDef();
            // BE_013t6 is the non-collectible alternate Glare row, not a
            // blank placeholder. It has the same executable effect as t3.
            cards["BE_013t6"] = cards["BE_013t3"];
            cards["BE_013t2e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });
            cards["BE_013t2e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(6), Effects.Health_N(9)) });
        }

        private static void AddYogg(IDictionary<string, CardDef> cards)
        {
            // Brain of Yogg-Saron: the normal native "cast twice" trigger is
            // intentionally reused rather than inventing a spell-copy path.
            cards["BE_009t1"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BE_009t1e", EntityType.CONTROLLER)
            });
            cards["BE_009t1e"] = new CardDef(new Power
            {
                // Native TAG_ONE_TURN_EFFECT on BE_009t1e expires an unused
                // enchantment during the ordinary turn cleanup.
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.TARGET),
                        new PlayTask(PlayType.SPELL, EntityType.EVENT_TARGET),
                        RemoveEnchantmentTask.Task)
                }
            });

            // The XML row has no PlayReq, but this ability is a manual
            // character target in the public activatable-minion path.
            cards["BE_009t2"] = new CardDef(Reqs(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is ICharacter target)
                        Generic.DamageCharFunc.Invoke((IPlayable)s, target, 10, false);
                })
            });

            // Transform each held spell into a random native spell whose base
            // cost is three higher, while retaining the card's current cost.
            // The latter is important for discounted cards: this is a
            // replacement, not a new +3 cost enchantment.
            cards["BE_009t3"] = Effect((g, c, s, t) => YoggAscent(g, c, (IPlayable)s));
            cards["BE_009t3e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AddCost(3))
            });

            cards["BE_009t4"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.DrawFromDeck(5, SelfCondition.IsSpell)
            });
        }

        private static void YoggAscent(Game g, Controller c, IPlayable source)
        {
            foreach (IPlayable spell in c.HandZone
                .Where(p => p.Card.Type == CardType.SPELL)
                .ToArray())
            {
                int preservedCost = spell.Cost;
                Card[] pool = Cards.FormatTypeCards(g.FormatType)
                    .Where(card => card.Type == CardType.SPELL &&
                                   !card.IsQuest && card.Implemented && !card.HideStat &&
                                   card.Cost == preservedCost + 3)
                    .ToArray();
                if (pool.Length == 0)
                    continue;

                g.OnRandomHappened(pool.Length > 1);
                Card replacement = pool[g.Random.Next(pool.Length)];
                IPlayable transformed = Generic.ChangeEntityBlock.Invoke(
                    c, spell, replacement, false);
                if (transformed is Playable playable)
                {
                    playable._modifiedCost = preservedCost;
                    playable._costManager?.QueueUpdate();
                }
            }
        }

        private static void AddNzoth(IDictionary<string, CardDef> cards)
        {
            cards["BE_017t3"] = Effect((g, c, s, t) => NzothDiscover(g, c, (IPlayable)s));
            cards["BE_017t4"] = new CardDef(Reqs(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET),
                new Power { PowerTask = ComplexTask.Create(
                    new ActivateDeathrattleTask(EntityType.TARGET),
                    new ActivateDeathrattleTask(EntityType.TARGET)) });
            cards["BE_017t5"] = Effect((g, c, s, t) => NzothArmy(g, c, (IPlayable)s));
            cards["BE_017t6"] = new CardDef(Reqs(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET),
                new Power { PowerTask = new AddEnchantmentTask("BE_017t6e", EntityType.TARGET) });
            cards["BE_017t6e"] = new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(2, EntityType.OP_MINIONS)
            });
        }

        private static void AddYshaarj(IDictionary<string, CardDef> cards)
        {
            cards["BE_784t1"] = Effect((g, c, s, t) => YshaarjGaze(g, c, (Minion)s));
            cards["BE_784t2"] = Effect((g, c, s, t) => YshaarjSpawn(g, c, (IPlayable)s));
            cards["BE_784t3"] = Effect((g, c, s, t) => YshaarjMight(c, (Minion)s));
            cards["BE_784t4"] = Effect((g, c, s, t) =>
                Generic.AddEnchantmentBlock(g, Cards.FromId("BE_784t4e"), (IPlayable)s, c));
            cards["BE_784t4e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(5))
                {
                    RemoveTrigger = (TriggerType.PLAY_CARD, null)
                }
            });
            cards["BE_784e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Immune),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    // "Until your next turn" expires when this controller's
                    // next turn starts, not at the current turn's cleanup.
                    SingleTask = RemoveEnchantmentTask.Task,
                    RemoveAfterTriggered = true
                }
            });
        }

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable> action) =>
            new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t))
            });

        /// <summary>Queues the selected ability power with the Old God as source.</summary>
        internal static void UseAbility(Minion source, int ability, ICharacter target)
        {
            string[] ids = AbilityIds(source.Card.Id);
            if (ids == null || ability < 1 || ability > ids.Length) return;
            Card card = Cards.FromId(ids[ability - 1]);
            ISimpleTask task = card.Power?.PowerTask;
            if (task != null)
                source.Game.TaskQueue.Enqueue(in task, source.Controller, source, target);
        }

        /// <summary>Runs a picked C'Thun ability; Glare requires a supplied target.</summary>
        internal static void UseCthunAbility(Game g, Controller c, IPlayable ability, ICharacter target = null)
        {
            switch (ability.Card.Id)
            {
                case "BE_013t1": CthunWrath(g, c, ability); break;
                case "BE_013t2": CthunDomain(g, c, null); break;
                case "BE_013t3": if (target != null) CthunGlare(g, c, ability, target); break;
                case "BE_013t4": CthunServants(g, c, ability); break;
            }
        }

        private static void CthunWrath(Game g, Controller c, IPlayable source)
        {
            int amount = CthunTripled(c, source) ? 21 : 7;
            for (int i = 0; i < amount; i++)
            {
                // Rebuild the candidate set for every one-damage ping. A previous
                // ping may mark a minion for destruction before the next ping.
                ICharacter[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.ToBeDestroyed)
                    .Cast<ICharacter>().Concat(new[] { c.Opponent.Hero })
                    .Where(character => !character.ToBeDestroyed).ToArray();
                if (enemies.Length == 0) break;
                g.OnRandomHappened(enemies.Length > 1);
                Generic.DamageCharFunc.Invoke(source, enemies[g.Random.Next(enemies.Length)], 1, false);
            }
        }

        private static void CthunDomain(Game g, Controller c, Minion source)
        {
            Minion[] friendly = c.BoardZone.GetAll().Where(m => m != source && !m.ToBeDestroyed).ToArray();
            bool tripled = CthunTripled(c, source);
            if (friendly.Length > 1) g.OnRandomHappened(true);
            foreach (Minion minion in friendly.OrderBy(_ => g.Random.Next()).Take(2))
            {
                Effects.Attack_N(tripled ? 6 : 2).ApplyTo(minion);
                Effects.Health_N(tripled ? 9 : 3).ApplyTo(minion);
            }
        }

        private static void CthunGlare(Game g, Controller c, IPlayable source, ICharacter target)
        {
            int amount = CthunTripled(c, source) ? 15 : 5;
            int dealt = Generic.DamageCharFunc.Invoke(source, target, amount, false);
            // DamageCharFunc already applies Lifesteal when the minion itself
            // has it. The ability still has Lifesteal independently, so only
            // emulate that card keyword when the source has no native copy.
            if (dealt > 0 && !source.HasLifeSteal) c.Hero.TakeHeal(source, dealt);
        }

        private static void CthunServants(Game g, Controller c, IPlayable source)
        {
            bool tripled = CthunTripled(c, source);
            for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
            {
                Minion fanatic = Entity.FromCard(c, Cards.FromId("BE_013t5")) as Minion;
                if (fanatic == null) break;
                if (tripled)
                {
                    Effects.Attack_N(4).ApplyTo(fanatic);
                    Effects.Health_N(6).ApplyTo(fanatic);
                }
                Generic.SummonBlock.Invoke(g, fanatic, -1, source);
            }
        }

        private static bool CthunTripled(Controller c, IPlayable source) =>
            source is Minion minion && minion.Card.Id == "BE_013" &&
            c[OldGodMechanics.CthunAbility1Used] > 0 && c[OldGodMechanics.CthunAbility2Used] > 0 &&
            c[OldGodMechanics.CthunAbility3Used] > 0 && c[OldGodMechanics.CthunAbility4Used] > 0;

        private static void NzothDiscover(Game g, Controller c, IPlayable source)
        {
            Card[] pool = Cards.FormatTypeClassCards(g.FormatType)[c.BaseClass]
                .Where(card => card.Type == CardType.MINION && card.Cost >= 5 && card.Deathrattle)
                .ToArray();
            Card[] offers = DiscoverTask.GetChoices(new[] { pool }, 3, g.Random);
            if (offers.Length == 0) return;
            g.OnRandomHappened(offers.Length > 1);
            Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL,
                ChoiceAction.SUMMON, offers, null);
        }

        private static void NzothArmy(Game g, Controller c, IPlayable source)
        {
            IPlayable[] dead = c.GraveyardZone.GetAll()
                .Where(p => p.Card.Type == CardType.MINION && p.Card.Deathrattle && p.ToBeDestroyed)
                .GroupBy(p => p.Card.Id).Select(group => group.First())
                .OrderBy(_ => g.Random.Next()).Take(4).ToArray();
            if (dead.Length > 1) g.OnRandomHappened(true);
            foreach (IPlayable corpse in dead)
            {
                if (c.BoardZone.IsFull) break;
                // Resurrect creates a fresh entity from the original CardDef. A
                // graveyard copy would carry damage/enchant state and can lose
                // card-specific custom powers.
                Minion resurrected = Entity.FromCard(c, corpse.Card) as Minion;
                if (resurrected != null)
                    Generic.SummonBlock.Invoke(g, resurrected, -1, source);
            }
        }

        private static void YshaarjGaze(Game g, Controller c, Minion source)
        {
            foreach (Minion enemy in c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed).ToList())
            {
                if (source.Zone != c.BoardZone || source.IsDead) break;
                if (enemy.Zone == c.Opponent.BoardZone && !enemy.IsDead && !enemy.Untouchable)
                    Generic.AttackBlock.Invoke(c.Opponent, enemy, source, true, false);
            }
        }

        private static void YshaarjSpawn(Game g, Controller c, IPlayable source)
        {
            Card[] pool = Cards.FormatTypeCards(g.FormatType)
                .Where(card => card.Type == CardType.MINION && card.Cost >= 8).ToArray();
            if (pool.Length == 0) return;
            g.OnRandomHappened(pool.Length > 1);
            Card chosen = pool[g.Random.Next(pool.Length)];
            if (!c.BoardZone.IsFull)
            {
                Minion minion = Entity.FromCard(c, chosen) as Minion;
                if (minion != null)
                    Generic.SummonBlock.Invoke(g, minion, -1, source);
            }
            // The copy is independent of whether the board had room. AddHandPhase
            // also owns the normal full-hand burn behavior.
            Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, chosen));
        }

        private static void YshaarjMight(Controller c, Minion source)
        {
            // Snapshot before applying either side so both neighbours contribute
            // their current values, not a value changed by this effect.
            (int Attack, int Health)[] stats = source.GetAdjacentMinions()
                .Select(adjacent => (adjacent.AttackDamage, adjacent.Health)).ToArray();
            foreach ((int attack, int health) in stats)
            {
                Effects.Attack_N(attack).ApplyTo(source);
                Effects.Health_N(health).ApplyTo(source);
            }
        }
    }
}
