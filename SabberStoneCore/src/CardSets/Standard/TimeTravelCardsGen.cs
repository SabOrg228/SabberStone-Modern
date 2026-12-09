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
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class TimeTravelCardsGen
    {
        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            // Snapshot 255130 includes BE as its newest expansion.
            cards["TIME_063"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (t?.Card.Set == CardSet.BE) DormantMechanics.Hasten((Minion)s);
                    })
                }
            });
            cards["MEND_801"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new AddEnchantmentTask("MEND_801e", EntityType.CONTROLLER)
                }
            });
            cards["MEND_801e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Health_N(1))
                { Condition = new SelfCondition(p => p.Card.Name == "Silver Hand Recruit") }
            });
            cards["REV_311"] = new CardDef(new[] { "REV_311t", "REV_311t2" }, new Power());
            cards["REV_311t"] = new CardDef(new Power { PowerTask = Bud(false) });
            cards["REV_311t2"] = new CardDef(new Power { PowerTask = Bud(true) });
            cards["RLK_653"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    Minion target = M74.RandomOf(g, M74.Row(c));
                    if (target != null) M74.Enchant(g, s, target, "RLK_653e");
                })
            });
            cards["RLK_653e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_653") });
            cards["RLK_828"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        foreach (IPlayable m in M74.Row(c).Cast<IPlayable>().Concat(c.HandZone).Concat(c.DeckZone)
                            .Where(p => p.Card.Type == CardType.MINION).ToArray())
                            M74.Enchant(g, s, m, "RLK_828e");
                    })
                }
            });
            cards["RLK_828e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
            cards["TIME_006"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    int count = c.HandZone.Any(p => p.Card.IsRace(Race.DRAGON)) ? 2 : 1;
                    for (int i = 0; i < count; i++) M85.Summon(g, c, s, Cards.FromId("TIME_006t1"));
                })
            });
            cards["TIME_006t1"] = new CardDef();
            cards["TIME_013"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Card[] choices = M64.DiscoverChoices(g, c,
                            p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == 4,
                            pool: DarkGiftCardsGen.PastPool());
                        if (choices.Length > 0)
                            Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
                    })
                }
            });
            cards["TIME_032"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 2 && c.DeckZone.Count > 0; i++)
                        Generic.Draw(c, Extreme(g, c, true));
                    for (int i = 0; i < 2 && c.DeckZone.Count > 0; i++)
                    {
                        IPlayable card = Extreme(g, c, false);
                        Generic.Draw(c.Opponent, card);
                    }
                })
            });
            cards["TIME_434"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    Minion shadow = M85.Summon(g, c, s, Cards.FromId("TIME_434t"));
                    if (shadow != null) M85.AttackRandomEnemyMinion(g, c, shadow);
                })
            });
            cards["TIME_434t"] = new CardDef();
            cards["TIME_716"] = new CardDef(new Power
            { PowerTask = new AddEnchantmentTask("TIME_716e3", EntityType.CONTROLLER) });
            cards["TIME_716e3"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(1)),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (g.CurrentPlayer == c.Opponent) ((Enchantment)s).Remove();
                    })
                }
            });
        }

        private static IPlayable Extreme(Game g, Controller c, bool high)
        {
            int cost = high ? c.DeckZone.Max(p => p.Cost) : c.DeckZone.Min(p => p.Cost);
            return M74.RandomOf(g, c.DeckZone.Where(p => p.Cost == cost).ToList());
        }

        private static CustomTask Bud(bool minion) => new CustomTask((g, c, s, t, st) =>
        {
            List<IPlayable> pool = c.DeckZone.Where(p => p.Card.Type == (minion ? CardType.MINION : CardType.SPELL))
                .GroupBy(p => p.Card.Id).Select(group => M74.RandomOf(g, group.ToList())).ToList();
            var choices = new List<IPlayable>();
            while (choices.Count < 3 && pool.Count > 0)
            {
                IPlayable pick = M74.RandomOf(g, pool);
                pool.Remove(pick);
                choices.Add(pick);
            }
            if (choices.Count == 0) return;
            Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                choices.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
                {
                    if (!(t2 is IPlayable copy) || !g2.IdEntityDic.TryGetValue(copy[GameTag.LINKED_ENTITY], out IPlayable original)
                        || original.Zone != c2.DeckZone) return;
                    c2[(GameTag)90023] = g2.Turn;
                    QuestCardsGen.OnDiscover(g2, c2);
                    if (original is Minion && c2.BoardZone.IsFull) return;
                    c2.DeckZone.Remove(original);
                    if (original is Minion m) Generic.SummonBlock.Invoke(g2, m, -1, s2);
                    else new CastRandomSpellTask().Process(g2, c2, s2, original);
                }));
            Choice choice = M64.LastChoice(c);
            for (int i = 0; i < choices.Count; i++)
                g.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = choices[i].Id;
        });
    }
}
