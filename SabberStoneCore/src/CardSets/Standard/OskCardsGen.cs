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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M71 = SabberStoneCore.CardSets.Standard.CoreMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class OskCardsGen
    {
        private static readonly string[] FormIds =
        {
            "TLC_452t1", "TLC_452t2", "TLC_452t3", "TLC_452t4", "TLC_452t5", "TLC_452t6", "TLC_452t7", "TLC_452t8", "TLC_452t9",
            "TLC_452t13", "TLC_452t14", "TLC_452t15", "TLC_452t16", "TLC_452t17", "TLC_452t18", "TLC_452t19", "TLC_452t20", "TLC_452t21", "TLC_452t22", "TLC_452t23", "TLC_452t24",
            "TLC_452t26", "TLC_452t27", "TLC_452t28", "TLC_452t29", "TLC_452t30", "TLC_452t31", "TLC_452t32", "TLC_452t33", "TLC_452t34", "TLC_452t35"
        };

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

        private static Dictionary<PlayReq, int> TargetMinion(bool enemy = false, bool friendly = false, bool optional = false, bool nonSelf = false)
        {
            var req = new Dictionary<PlayReq, int>
            {
                { optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            };
            if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            if (nonSelf) req[PlayReq.REQ_NONSELF_TARGET] = 0;
            return req;
        }

        private static Dictionary<PlayReq, int> TargetCharacter(bool enemy = false, bool friendly = false, bool optional = false)
        {
            var req = new Dictionary<PlayReq, int>
            {
                { optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 }
            };
            if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            return req;
        }

        private static bool Live(Minion minion) => minion != null && !minion.IsDead && !minion.Untouchable;

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["TLC_452"] = new CardDef();
            cards["TLC_452t1"] = new CardDef(TargetMinion(enemy: true, optional: true), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => DestroyAndGainHealth(g, c, s, t as Minion))
            });
            cards["TLC_452t2"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("TTN_737e", EntityType.CONTROLLER)
            });
            cards["TLC_452t3"] = Effect((g, c, s, t, st) => Summon(g, c, s, "TTN_737t2", 2));
            cards["TLC_452t4"] = Effect((g, c, s, t, st) =>
                M63.Discover(card => card.Type == CardType.MINION && card.Deathrattle,
                    afterPick: new AddEnchantmentTask("TTN_862t1e", EntityType.TARGET)).Process(g, c, s, null, st));
            cards["TLC_452t5"] = Effect((g, c, s, t, st) =>
            {
                foreach (IPlayable card in c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToArray())
                    Effects.ReduceCost(2).ApplyTo(card);
            });
            cards["TLC_452t6"] = Effect((g, c, s, t, st) => Summon(g, c, s, "TTN_862t4", 4));
            cards["TLC_452t7"] = Effect((g, c, s, t, st) =>
            {
                while (!c.HandZone.IsFull && c.DeckZone.Count > 0 && Generic.Draw(c) != null) { }
            });
            cards["TLC_452t8"] = Effect((g, c, s, t, st) => c.Hero.TakeFullHeal((IPlayable)s));
            cards["TLC_452t9"] = Effect((g, c, s, t, st) => c.UsedMana = 0);
            cards["TLC_452t13"] = new CardDef(TargetCharacter(optional: true), new Power
            {
                PowerTask = new DamageTask(5, EntityType.TARGET, true)
            });
            cards["TLC_452t14"] = Effect((g, c, s, t, st) =>
                g.TaskQueue.Enqueue(new CastRandomSpellTask(card => card.Class == CardClass.MAGE && card.IsSecret), c, s, null));
            cards["TLC_452t15"] = Effect((g, c, s, t, st) =>
            {
                c.Opponent[M71.NorgannonTaxUntil] = 1;
                c.Opponent[M71.NorgannonTax] += 1;
            });
            cards["TLC_452t16"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in c.Opponent.BoardZone.Where(Live).ToArray())
                {
                    Effects.SetAttack(2).ApplyTo(minion);
                    Effects.SetMaxHealth(2).ApplyTo(minion);
                    minion.Damage = 0;
                }
            });
            cards["TLC_452t17"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in c.BoardZone.Where(m => m.Id != s.Id && Live(m)).ToArray())
                {
                    Effects.Attack_N(2).ApplyTo(minion);
                    Effects.Health_N(2).ApplyTo(minion);
                }
            });
            cards["TLC_452t18"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    IPlayable drawn = DrawWhere(g, c, card => card.Card.Type == CardType.MINION);
                    if (drawn == null || drawn.Zone != c.HandZone) continue;
                    Effects.SetAttack(2).ApplyTo(drawn);
                    Effects.SetMaxHealth(2).ApplyTo(drawn);
                    Effects.SetCost(2).ApplyTo(drawn);
                }
            });
            cards["TLC_452t19"] = new CardDef(TargetMinion(optional: true), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target) || target.Card[GameTag.TITAN] != 0 || c.BoardZone.IsFull) return;
                    IPlayable copy = Generic.Copy(c, s, target, Zone.PLAY, copyNativeTags: true);
                    if (copy is Minion minion)
                    {
                        Effects.Attack_N(2).ApplyTo(minion);
                        Effects.Health_N(2).ApplyTo(minion);
                    }
                })
            })
            {
                TargetingPredicate = target => target is Minion minion && minion.Card[GameTag.TITAN] == 0
            };
            cards["TLC_452t20"] = Effect((g, c, s, t, st) =>
            {
                Card[] pool = Cards.FormatTypeCards(g.FormatType)
                    .Where(card => card.Type == CardType.MINION && card.Cost == 6 && Cards.CanGenerate(card)).ToArray();
                if (pool.Length == 0 || c.BoardZone.IsFull) return;
                Minion minion = (Minion)Entity.FromCard(c, pool[g.Random.Next(pool.Length)]);
                Generic.SummonBlock(g, minion, -1, s);
                if (minion.Zone == c.BoardZone)
                {
                    minion.HasTaunt = true;
                    minion.HasLifeSteal = true;
                }
            });
            cards["TLC_452t21"] = Effect((g, c, s, t, st) => ChooseTwoToRemove(g, c, s));
            cards["TLC_452t22"] = Effect((g, c, s, t, st) =>
            {
                Effects.Attack_N(2).ApplyTo((IPlayable)s);
                Effects.Health_N(1).ApplyTo((IPlayable)s);
                ICharacter[] enemies = c.Opponent.BoardZone.Cast<ICharacter>().Where(character => character is Minion minion && Live(minion))
                    .Concat(new[] { c.Opponent.Hero }).ToArray();
                if (enemies.Length > 0) enemies[g.Random.Next(enemies.Length)].TakeDamage((IPlayable)s, 4);
            });
            cards["TLC_452t23"] = Effect((g, c, s, t, st) =>
            {
                Effects.Attack_N(1).ApplyTo((IPlayable)s);
                Effects.Health_N(2).ApplyTo((IPlayable)s);
                Generic.Draw(c);
            });
            cards["TLC_452t24"] = Effect((g, c, s, t, st) =>
            {
                Effects.Health_N(3).ApplyTo((IPlayable)s);
                Effects.CantBeTargetedBySpellsAndHeroPowers.ApplyTo((IPlayable)s);
            });
            cards["TLC_452t26"] = new CardDef(TargetMinion(optional: true, nonSelf: true), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is Minion target && target.Id != s.Id) target.TakeDamage((IPlayable)s, 20);
                })
            });
            cards["TLC_452t27"] = Effect((g, c, s, t, st) =>
            {
                foreach (ICharacter enemy in c.Opponent.BoardZone.Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray())
                    enemy.TakeDamage((IPlayable)s, 3);
                foreach (ICharacter friendly in c.BoardZone.Cast<ICharacter>().Concat(new[] { c.Hero }).ToArray())
                    friendly.TakeHeal((IPlayable)s, 6);
            });
            cards["TLC_452t28"] = Effect((g, c, s, t, st) => Summon(g, c, s, "TTN_960t5", 2));
            cards["TLC_452t29"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => m.Id != s.Id && Live(m)).ToArray())
                    minion.Controller.SetasideZone.Add(minion.Controller.BoardZone.Remove(minion));
            });
            cards["TLC_452t30"] = Effect((g, c, s, t, st) =>
            {
                Effects.Health_N(5).ApplyTo((IPlayable)s);
                c.Hero.Armor += 5;
            });
            cards["TLC_452t31"] = Effect((g, c, s, t, st) =>
            {
                Effects.Attack_N(5).ApplyTo((IPlayable)s);
                Effects.Attack_N(5).ApplyTo(c.Hero, true);
            });
            cards["TLC_452t32"] = Effect((g, c, s, t, st) =>
            {
                Effects.Attack_N(2).ApplyTo((IPlayable)s);
                Effects.Health_N(2).ApplyTo((IPlayable)s);
                DrawWhere(g, c, card => card.Card.Type == CardType.WEAPON);
            });
            cards["TLC_452t33"] = Effect((g, c, s, t, st) =>
            {
                while (!c.HandZone.IsFull) M71.Add(c, "YOG_514", s);
            });
            cards["TLC_452t34"] = Effect((g, c, s, t, st) =>
            {
                Minion[] attackers = c.Opponent.BoardZone.Where(Live).ToArray();
                foreach (Minion attacker in attackers)
                {
                    if (!Live(attacker) || attacker.Zone != c.Opponent.BoardZone) continue;
                    Minion[] targets = c.Opponent.BoardZone.Where(m => m != attacker && Live(m)).ToArray();
                    if (targets.Length == 0) continue;
                    Generic.AttackBlock(c.Opponent, attacker, targets[g.Random.Next(targets.Length)], true, false);
                    g.DeathProcessingAndAuraUpdate();
                }
            });
            cards["TLC_452t35"] = new CardDef(TargetMinion(enemy: true, optional: true), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => TakeControl(c, t as Minion, s))
            });
        }

        internal static void OnEnterHand(Game g, Controller c, IPlayable card)
        {
            if (card?.Card.Id == "TLC_452") TransformOskInHand(g, c, card);
        }

        internal static void OnTurnStart(Game g, Controller c)
        {
            foreach (IPlayable card in c.HandZone.Where(p => p.Card.Id == "TLC_452" || IsForm(p.Card.Id)).ToArray())
                TransformOskInHand(g, c, card);
        }

        internal static bool IsForm(string id) => id != null && FormIds.Contains(id);

        internal static void TransformOskInHand(Game g, Controller c, IPlayable card)
        {
            if (card == null || card.Controller != c || card.Zone != c.HandZone) return;
            Generic.ChangeEntityBlock(c, card, Cards.FromId(FormIds[g.Random.Next(FormIds.Length)]), false);
        }

        private static void DestroyAndGainHealth(Game g, Controller c, IEntity source, Minion target)
        {
            if (target == null || target.Controller != c.Opponent || target.IsDead) return;
            int health = target.Health;
            target.Destroy();
            g.DeathProcessingAndAuraUpdate();
            if (source is IPlayable playable)
            {
                Effects.Health_N(health).ApplyTo(playable);
                Effects.Health_N(health).ApplyTo(c.Hero);
            }
        }

        private static void Summon(Game g, Controller c, IEntity source, string id, int count)
        {
            for (int i = 0; i < count && !c.BoardZone.IsFull; i++)
                Generic.SummonBlock(g, (Minion)Entity.FromCard(c, Cards.FromId(id)), -1, source);
        }

        private static IPlayable DrawWhere(Game g, Controller c, Func<IPlayable, bool> predicate)
        {
            IPlayable[] cards = c.DeckZone.Where(predicate).ToArray();
            return cards.Length == 0 ? null : Generic.Draw(c, cards[g.Random.Next(cards.Length)]);
        }

        private static void ChooseTwoToRemove(Game g, Controller c, IEntity source)
        {
            Minion[] candidates = c.Opponent.BoardZone.Where(Live).ToArray();
            if (candidates.Length == 0) return;
            M71.ChooseEntities(c, source, candidates, new CustomTask((g2, c2, s2, t2, st2) =>
            {
                if (!(t2 is Minion first)) return;
                RemoveFromGame(first);
                Minion[] second = c2.Opponent.BoardZone.Where(Live).ToArray();
                if (second.Length == 0) return;
                M71.ChooseEntities(c2, s2, second, new CustomTask((g3, c3, s3, t3, st3) =>
                {
                    if (t3 is Minion selected) RemoveFromGame(selected);
                }));
            }));
        }

        private static void RemoveFromGame(Minion minion)
        {
            if (minion.Zone == minion.Controller.BoardZone)
                minion.Controller.SetasideZone.Add(minion.Controller.BoardZone.Remove(minion));
        }

        private static void TakeControl(Controller c, Minion minion, IEntity source)
        {
            if (minion == null || minion.Controller != c.Opponent || c.BoardZone.IsFull) return;
            minion.Controller.BoardZone.Remove(minion);
            minion.Controller = c;
            Generic.SummonBlock(c.Game, minion, -1, source);
        }
    }
}
