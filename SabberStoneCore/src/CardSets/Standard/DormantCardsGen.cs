// SPDX-License-Identifier: AGPL-3.0-or-later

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
    public static class DormantCardsGen
    {
        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards.Add("BT_004", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        foreach (Minion enemy in c.Opponent.BoardZone.GetAll())
                            enemy.TakeDamage((IPlayable)s, 2);
                    })
                }
            }));
            cards.Add("BT_009", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new SummonTask("BT_009t", 2)
                }
            }));
            cards.Add("BT_121", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new ReplaceWeaponTask("CS2_106")
                }
            }));
            cards.Add("BT_127", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Minion[] hand = c.HandZone.OfType<Minion>().ToArray();
                        if (hand.Length == 0)
                            return;

                        Minion selected = hand[g.Random.Next(hand.Length)];
                        g.OnRandomHappened(hand.Length > 1);
                        Generic.AddEnchantmentBlock(g, Cards.FromId("BT_127e"), (IPlayable)s, selected);
                    })
                }
            }));
            cards.Add("BT_156", new CardDef());
            cards.Add("BT_211", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        ICharacter[] enemies = ((Minion)s).ValidAttackTargets.ToArray();
                        if (enemies.Length == 0)
                            return;

                        ICharacter target = enemies[g.Random.Next(enemies.Length)];
                        g.OnRandomHappened(enemies.Length > 1);
                        Generic.AttackBlock.Invoke(c, (Minion)s, target, true, false);
                    })
                }
            }));
            cards.Add("BT_258", new CardDef());
            cards.Add("BT_305", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        foreach (Minion minion in c.HandZone.OfType<Minion>().ToArray())
                            Generic.AddEnchantmentBlock(g, Cards.FromId("BT_305e"), (IPlayable)s, minion);
                    })
                }
            }));
            cards.Add("BT_737", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => DormantMechanics.PutToSleep((Minion)t, 2))
            }));
            cards.Add("BT_934", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        for (int i = 0; i < 10; i++)
                        {
                            ICharacter[] enemies = c.Opponent.BoardZone.GetAll(m => !m.ToBeDestroyed).Cast<ICharacter>()
                                .Concat(new[] { c.Opponent.Hero })
                                .ToArray();
                            ICharacter target = enemies[g.Random.Next(enemies.Length)];
                            g.OnRandomHappened(enemies.Length > 1);
                            target.TakeDamage((IPlayable)s, 1);
                        }
                    })
                }
            }));
            cards.Add("CORE_BT_156", new CardDef());
            cards.Add("MAW_026", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => DormantMechanics.PutToSleep((Minion)t, 3))
            }));
            cards.Add("TIME_046", new CardDef());
            cards.Add("TOY_644", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => DormantMechanics.PutToSleep((Minion)t, 2))
            }));
            cards.Add("TOY_647", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        c.Opponent.Hero.TakeDamage((IPlayable)s, 3);
                        foreach (Minion enemy in c.Opponent.BoardZone.GetAll())
                            enemy.TakeDamage((IPlayable)s, 3);
                    })
                }
            }));
            cards.Add("TSC_007", new CardDef());
            cards.Add("TSC_013", new CardDef());
            cards.Add("TSC_647", new CardDef());
            cards.Add("WC_035", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        string[] dreamPool = { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" };
                        string selected = dreamPool[g.Random.Next(dreamPool.Length)];
                        g.OnRandomHappened(true);
                        Generic.DrawCard(c, Cards.FromId(selected));
                    })
                }
            }));
            cards.Add("WON_146", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        foreach (Minion dragon in c.HandZone.OfType<Minion>().Where(m => m.IsRace(Race.DRAGON)).ToArray())
                            Generic.AddEnchantmentBlock(g, Cards.FromId("WON_146e"), (IPlayable)s, dragon);
                    })
                }
            }));
            cards.Add("YOP_010", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        foreach (Minion minion in c.BoardZone.GetAll())
                            minion.HasDivineShield = true;
                        ((Minion)s)[GameTag.SPELLBURST] = 0;
                    })
                }
            }));
            cards.Add("YOP_021", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        ((Minion)s).SpellPower = 2;
                    })
                }
            }));

            cards["BT_127e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(5))
            });
            cards["BT_305e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
            });
            cards["WON_146e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(4))
            });
        }
    }
}
