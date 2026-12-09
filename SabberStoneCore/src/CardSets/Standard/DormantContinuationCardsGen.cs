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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Public power definitions for the dormant cohort.
    /// Dormant lifecycle state is kept in <see cref="DormantMechanics"/> so
    /// copies, clone/replay, and death conversion use one authoritative path.
    /// </summary>
    public static class DormantContinuationCardsGen
    {
        private const int FireSpellSchool = 2;

        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["SW_077"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.PLAY_CARD, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) => DormantMechanics.AdvanceCounter((Minion)s, 3))
            });
            cards["EDR_469"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.INSPIRE, TriggerSource.HERO_POWER,
                    (g, c, s, t, st) => DormantMechanics.Awaken((Minion)s))
            });
            cards["MEND_040"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.SUMMON, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        if (c.BoardZone.IsFull)
                            DormantMechanics.Awaken((Minion)s);
                    })
            });
            cards["TOY_866"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.DEATH, TriggerSource.ALL_MINIONS,
                    (g, c, s, t, st) => DormantMechanics.AdvanceCounter((Minion)s, 7))
            });
            cards["TTN_840"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.DRAW, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) => DormantMechanics.AdvanceCounter((Minion)s, 4))
            });
            cards["TSC_657"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.CAST_SPELL, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        if (t is Spell spell)
                            DormantMechanics.AdvanceCounter((Minion)s, 5, spell.PlayedCost);
                    })
            });

            cards["EDR_979"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        c.Hero.Armor += 3;
                        Generic.Draw(c);
                    })
            });
            cards["VAC_511"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) => Summon(c, "VAC_511t", s))
            });
            cards["GDB_842"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        Minion root = (Minion)s;
                        if (!(root.Zone is Model.Zones.BoardZone board) || root.ZonePosition + 1 >= board.Count)
                            return;

                        Minion right = board[root.ZonePosition + 1];
                        if (right.Untouchable || right.IsDead || right.Card.Type != CardType.MINION)
                            return;

                        right.Destroy();
                        root[GameTag.CUSTOMTEXT1] = Math.Max(0, root[GameTag.CUSTOMTEXT1] - 2);
                        if (root[GameTag.CUSTOMTEXT1] == 0)
                            DormantMechanics.Awaken(root);
                    })
            });
            cards["EDR_416"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.AFTER_ATTACK, TriggerSource.HERO,
                    (g, c, s, t, st) => Summon(c, "EDR_416t", s))
            });

            cards["DEEP_019"] = Targeted(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion damaged) || damaged.Damage <= 0)
                        return;
                    if (Generic.Copy(c, s, damaged, Zone.PLAY) is Minion copy)
                        DormantMechanics.PutToSleep(copy, 1);
                })
            }, damaged: true);
            cards["ETC_838"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    IPlayable beast = c.HandZone.Where(p => p.Card.Type == CardType.MINION &&
                            p.Card.IsRace(Race.BEAST))
                        .OrderByDescending(p => p.Cost)
                        .FirstOrDefault();
                    if (beast == null || c.BoardZone.IsFull)
                        return;
                    c.HandZone.Remove(beast);
                    if (beast is Minion minion)
                    {
                        Generic.SummonBlock.Invoke(g, minion, -1, s);
                        DormantMechanics.PutToSleep(minion, 2);
                    }
                })
            });
            cards["JAIL_850"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.AFTER_PLAY_MINION, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        if (t is Minion played && played != s && !played.ToBeDestroyed)
                        {
                            Effects.Attack_N(3).ApplyTo(played);
                            Effects.Health_N(3).ApplyTo(played);
                            DormantMechanics.PutToSleep(played, 1);
                        }
                    })
            });
            cards["JAIL_997"] = Targeted(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target))
                        return;
                    if (target.Controller == c && target.IsRace(Race.DEMON))
                    {
                        Effects.Attack_N(3).ApplyTo(target);
                        Effects.Health_N(3).ApplyTo(target);
                    }
                    else
                        DormantMechanics.PutToSleep(target, 2);
                })
            });
            cards["TIME_022"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => 4, EffectOperator.SUB,
                    new SelfCondition(p => p.Controller.BoardZone.GetAllIncludingDormant().Any(m => m.Untouchable)))
            });
            cards["TIME_442"] = Targeted(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (s is Minion source && t is Minion target)
                    {
                        DormantMechanics.SetCapturedEntity(source, target);
                        DormantMechanics.PutToSleep(target, 10000);
                    }
                }),
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (s is Minion source && DormantMechanics.GetCapturedEntity(source) is Minion target)
                        DormantMechanics.Awaken(target);
                })
            }, enemy: true);
            cards["TOY_527"] = Targeted(new Power
            {
                PowerTask = new AddEnchantmentTask("TOY_527e", EntityType.TARGET)
            }, friendly: true);
            cards["TOY_527e"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Minion dead) || c.BoardZone.IsFull)
                        return;
                    for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
                    {
                        if (Generic.Copy(c, s, dead, Zone.PLAY, true) is Minion copy)
                            DormantMechanics.PutToSleep(copy, 2);
                    }
                })
            });
            cards["TSC_929"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
                    {
                        if (t is Minion dead && dead.Controller == c && !c.BoardZone.IsFull &&
                            Generic.Copy(c, s, dead, Zone.PLAY) is Minion copy)
                            DormantMechanics.PutToSleep(copy, 1);
                    }))
                }
            });

            cards["REV_360"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => SummonRandom(c, s,
                    new[] { "REV_360t", "REV_360t1", "REV_360t2" }, false))
            });
            cards["REV_361"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    SummonRandom(c, s, new[] { "REV_360t", "REV_360t1", "REV_360t2" }, true);
                    SummonRandom(c, s, new[] { "REV_360t", "REV_360t1", "REV_360t2" }, true);
                    DormantMechanics.HastenWildseeds(c);
                })
            });
            cards["REV_363"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("REV_360t"),
                    new SummonTask("REV_360t1"),
                    new SummonTask("REV_360t2"))
            });
            cards["REV_364"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    c.Opponent.Hero.TakeDamage((IPlayable)s, 3);
                    SummonRandom(c, s, new[] { "REV_360t", "REV_360t1", "REV_360t2" }, false);
                })
            });

            cards["EDR_820"] = new CardDef(new Power());
            cards["EDR_820a"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    SummonRandom(c, s, new[] { "EDR_840t", "EDR_840t1", "EDR_840t2" }, false);
                    SummonRandom(c, s, new[] { "EDR_840t", "EDR_840t1", "EDR_840t2" }, false);
                })
            });
            cards["EDR_820b"] = new CardDef(new Power
            {
                PowerTask = new DamageTask(2, EntityType.ALLMINIONS, true)
            });
            cards["EDR_840"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(),
                    new CustomTask((g, c, s, t, st) => SummonRandom(c, s,
                        new[] { "EDR_840t", "EDR_840t1", "EDR_840t2" }, false)))
            });
            cards["EDR_841"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => SummonRandom(c, s,
                    new[] { "EDR_840t", "EDR_840t1", "EDR_840t2" }, false)),
                DeathrattleTask = new CustomTask((g, c, s, t, st) => SummonRandom(c, s,
                    new[] { "EDR_840t", "EDR_840t1", "EDR_840t2" }, false))
            });

            cards["BT_850"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Summon(c.Opponent, "BT_850t", s);
                    Summon(c.Opponent, "BT_850t", s);
                    Summon(c.Opponent, "BT_850t", s);
                }),
                Trigger = On(TriggerType.DEATH, TriggerSource.OP_MINIONS,
                    (g, c, s, t, st) =>
                    {
                        if (!(s is Minion source) || !(t is Minion warder) || warder.Card.Id != "BT_850t")
                            return;
                        DormantMechanics.AdvanceCounter(source, 3);
                        if (!source.Untouchable)
                        {
                            foreach (Minion m in c.BoardZone.GetAll()
                                         .Concat(c.Opponent.BoardZone.GetAll())
                                         .Where(m => m != source).ToArray())
                                m.Destroy();
                        }
                    })
            });
            cards["TLC_253"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_START, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        Minion source = (Minion)s;
                        if (!source.Untouchable)
                            return;
                        if (g.Random.Next(2) == 0)
                            DormantMechanics.Awaken(source);
                        else
                        {
                            Effects.Attack_N(2).ApplyTo(source);
                            Effects.Health_N(2).ApplyTo(source);
                        }
                    })
            });
            cards["RLK_604"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.CAST_SPELL, TriggerSource.FRIENDLY,
                    (g, c, s, t, st) =>
                    {
                        if (t is Spell spell && spell.Card[GameTag.SPELL_SCHOOL] == FireSpellSchool)
                            DormantMechanics.Awaken((Minion)s);
                    })
            });
            cards["SW_323"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.DEATH, TriggerSource.MINIONS,
                    (g, c, s, t, st) =>
                    {
                        if (s is Minion source && t is Minion dead && source.Id == dead.Id)
                            return;
                        DormantMechanics.AdvanceCounter((Minion)s, 5);
                    })
            });

            foreach (string id in new[]
                     {
                         "REV_360t", "REV_360t1", "REV_360t2", "REV_360t4",
                         "EDR_840t", "EDR_840t1", "EDR_840t2", "EDR_416t", "VAC_511t", "BT_850t"
                     })
                if (!cards.ContainsKey(id)) cards[id] = new CardDef();
        }

        private static Trigger On(TriggerType type, TriggerSource source,
            Action<Game, Controller, IEntity, IPlayable, TaskStack> action)
        {
            return new Trigger(type)
            {
                TriggerSource = source,
                SingleTask = new CustomTask(action)
            };
        }

        private static CardDef Targeted(Power power, bool friendly = false, bool enemy = false,
            bool damaged = false)
        {
            var reqs = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            };
            if (friendly) reqs[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            if (enemy) reqs[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (damaged) reqs[PlayReq.REQ_DAMAGED_TARGET] = 0;
            return new CardDef(reqs, power);
        }

        private static void Summon(Controller controller, string id, IEntity source)
        {
            if (controller.BoardZone.IsFull)
                return;
            if (Entity.FromCard(controller, Cards.FromId(id)) is Minion minion)
                Generic.SummonBlock.Invoke(controller.Game, minion, -1, source);
        }

        private static void SummonRandom(Controller controller, IEntity source, string[] ids, bool distinct)
        {
            if (controller.BoardZone.IsFull || ids.Length == 0)
                return;

            string id = ids[controller.Game.Random.Next(ids.Length)];
            if (distinct && controller.BoardZone.Any(m => m.Card.Id == id && m.Untouchable))
            {
                string[] alternatives = ids.Where(candidate =>
                    !controller.BoardZone.Any(m => m.Card.Id == candidate && m.Untouchable)).ToArray();
                if (alternatives.Length == 0)
                    return;
                id = alternatives[controller.Game.Random.Next(alternatives.Length)];
            }
            Summon(controller, id, source);
        }
    }
}
