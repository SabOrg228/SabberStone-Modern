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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M64G = SabberStoneCore.CardSets.Standard.DarkGiftCardsGen;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class MimironsCoolantCardsGen
    {
        private const GameTag SwitchFirst = (GameTag)90710;
        private const GameTag SecretOne = (GameTag)90711;

        private static readonly string[] GadgetIds =
        {
            "TTN_920t5", "TTN_920t6", "TTN_920t7", "TTN_920t8", "TTN_920t9", "TTN_920t10"
        };

        private static readonly string[] AmuletIds =
        {
            "VAC_959t01t", "VAC_959t05t", "VAC_959t06t", "VAC_959t07t",
            "VAC_959t08t", "VAC_959t09t", "VAC_959t10t"
        };

        private static readonly Dictionary<string, string> PhonyAmulets = new Dictionary<string, string>
        {
            { "VAC_959t01t", "VAC_959t01" },
            { "VAC_959t05t", "VAC_959t05" },
            { "VAC_959t06t", "VAC_959t06" },
            { "VAC_959t07t", "VAC_959t07" },
            { "VAC_959t08t", "VAC_959t08" },
            { "VAC_959t09t", "VAC_959t09" },
            { "VAC_959t10t", "VAC_959t10" }
        };

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action,
            Dictionary<PlayReq, int> requirements = null)
        {
            var task = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st));
            return requirements == null ? new CardDef(new Power { PowerTask = task }) : new CardDef(requirements, new Power { PowerTask = task });
        }

        private static Dictionary<PlayReq, int> Target(bool enemy = false, bool friendly = false,
            bool minion = false, bool damaged = false)
        {
            var result = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
            if (enemy) result[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (friendly) result[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            if (minion) result[PlayReq.REQ_MINION_TARGET] = 0;
            if (damaged) result[PlayReq.REQ_DAMAGED_TARGET] = 0;
            return result;
        }

        private static Card RandomCard(Game game, Func<Card, bool> filter) => M63.RandomCard(game, filter);

        private static Minion[] Row(Controller controller) =>
            controller.BoardZone.GetAll().Where(m => !(m is Location)).ToArray();

        private static void Buff(Game game, IEntity source, IPlayable target, string enchantment, int num1 = -1)
        {
            if (target != null)
                Generic.AddEnchantmentBlock(game, Cards.FromId(enchantment), (IPlayable)source, target, num1);
        }

        private static void AddCopy(Game game, Controller controller, IEntity source, Card card)
        {
            if (card != null)
                M64.AddCopy(controller, source, card);
        }

        private static Minion Summon(Game game, Controller controller, IEntity source, Card card)
        {
            if (card == null || controller.BoardZone.IsFull)
                return null;
            var minion = Entity.FromCard(controller, card, new EntityData
            {
                { GameTag.ZONE, (int)Zone.PLAY },
                { GameTag.DISPLAYED_CREATOR, source.Id }
            }) as Minion;
            if (minion == null)
                return null;
            Generic.SummonBlock(game, minion, -1, source);
            return minion;
        }

        private static void SummonRandom(Game game, Controller controller, IEntity source, Func<Card, bool> filter)
        {
            Summon(game, controller, source, RandomCard(game, filter));
        }

        private static int TargetedSpellCount(Controller controller)
        {
            return controller.PlayHistory.Count(entry => entry.SourceCard != null &&
                entry.SourceCard.Type == CardType.SPELL && entry.TargetController != 0);
        }

        private static Trigger FlipTrigger(string otherId)
        {
            return new Trigger(TriggerType.TURN_END)
            {
                TriggerActivation = TriggerActivation.HAND,
                TriggerSource = TriggerSource.FRIENDLY,
                SingleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (s is IPlayable card && card.Zone is HandZone)
                        Generic.ChangeEntityBlock(c, card, Cards.FromId(otherId), true);
                })
            };
        }

        private static void DrawSpellsAndDiscard(Game game, Controller controller, IEntity source, bool discard)
        {
            var drawn = new List<IPlayable>();
            for (int i = 0; i < 3; i++)
            {
                IPlayable card = Generic.Draw(controller);
                if (card?.Zone is HandZone)
                    drawn.Add(card);
            }
            if (!discard)
                return;
            while (drawn.Count > 2)
            {
                int index = game.Random.Next(drawn.Count);
                drawn.RemoveAt(index);
            }
            foreach (IPlayable card in drawn.ToArray())
                Generic.DiscardBlock.Invoke(controller, card);
        }

        private static void CastRandomPastSecret(Game game, Controller controller, IEntity source)
        {
            Card[] pool = M64G.PastPool()
                .Where(card => card.IsSecret && card.Implemented && !card.HideStat)
                .ToArray();
            if (pool.Length == 0)
                return;
            game.OnRandomHappened(true);
            M69.Recast(game, controller, source, pool[game.Random.Next(pool.Length)], false);
        }

        private static void DestroyCardInHand(Controller controller, IPlayable card)
        {
            if (card == null || card.Zone != controller.HandZone)
                return;
            Generic.RemoveFromZone(controller, card);
            controller.GraveyardZone.Add(card);
        }

        private static void CreateLinkedChoice(Game game, Controller controller, IEntity source,
            IList<Minion> minions, ISimpleTask callback)
        {
            if (minions.Count == 0)
                return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL,
                ChoiceAction.STACK, minions.Select(m => m.Card).ToArray(), callback);
            Choice choice = M64.LastChoice(controller);
            for (int i = 0; i < choice.Choices.Count; i++)
                game.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = minions[i].Id;
        }

        private static void OfferAmulet(Game game, Controller controller, IEntity source, string amuletId)
        {
            if (!PhonyAmulets.TryGetValue(amuletId, out string phony))
                return;
            AddCopy(game, controller, source, Cards.FromId(amuletId));
            AddCopy(game, controller.Opponent, source, Cards.FromId(phony));
        }

        private static void PlayAmulet(Game game, Controller controller, IEntity source, IPlayable target,
            string id)
        {
            switch (id)
            {
                case "VAC_959t01":
                case "VAC_959t01t":
                    if (!(target is Minion stolen) || stolen.Controller != controller.Opponent)
                        return;
                    new ControlTask(EntityType.TARGET).Process(game, controller, source, stolen, null);
                    Generic.AddEnchantmentBlock(game, Cards.FromId("VAC_959t01e"), (IPlayable)source, stolen);
                    if (id == "VAC_959t01")
                        Generic.AddEnchantmentBlock(game, Cards.FromId("VAC_959t01e2"), (IPlayable)source, stolen);
                    break;
                case "VAC_959t05":
                    for (int i = 0; i < 3; i++)
                    {
                        IPlayable legendary = null;
                        Card card = RandomCard(game, p => p.Rarity == Rarity.LEGENDARY);
                        if (card != null)
                            legendary = M64.AddCopy(controller, source, card);
                        if (legendary == null)
                            continue;
                        Card common = RandomCard(game, p => p.Rarity == Rarity.COMMON);
                        if (common != null && legendary.Zone is HandZone)
                            Generic.ChangeEntityBlock(controller, legendary, common, true);
                    }
                    break;
                case "VAC_959t05t":
                    for (int i = 0; i < 3; i++)
                        AddCopy(game, controller, source, RandomCard(game, p => p.Rarity == Rarity.LEGENDARY));
                    break;
                case "VAC_959t06":
                case "VAC_959t06t":
                    Minion critter = Summon(game, controller, source,
                        RandomCard(game, p => p.Type == CardType.MINION && p.Cost == 4));
                    if (critter != null)
                    {
                        critter.HasTaunt = true;
                        if (id == "VAC_959t06")
                            Generic.AddEnchantmentBlock(game, Cards.FromId("VAC_959t06e"), (IPlayable)source, critter);
                    }
                    break;
                case "VAC_959t07":
                case "VAC_959t07t":
                    if (target != null)
                        new DamageTask(6, EntityType.TARGET).Process(game, controller, source, target, null);
                    break;
                case "VAC_959t08":
                    new HealTask(12, EntityType.HERO).Process(game, controller, source, null, null);
                    new DamageTask(6, EntityType.HERO).Process(game, controller, source, null, null);
                    break;
                case "VAC_959t08t":
                    new HealTask(12, EntityType.HERO).Process(game, controller, source, null, null);
                    break;
                case "VAC_959t09":
                    DrawSpellsAndDiscard(game, controller, source, true);
                    break;
                case "VAC_959t09t":
                    DrawSpellsAndDiscard(game, controller, source, false);
                    break;
                case "VAC_959t10":
                    foreach (IPlayable cardInHand in controller.HandZone.Where(p => p.Card.Type != CardType.SPELL).ToArray())
                        Effects.ReduceCost(1).ApplyTo(cardInHand);
                    break;
                case "VAC_959t10t":
                    foreach (IPlayable cardInHand in controller.HandZone.ToArray())
                        Effects.ReduceCost(1).ApplyTo(cardInHand);
                    break;
            }
        }

        private static void AddWarlockDiscover(Game game, Controller controller, IEntity source, int remaining = 2)
        {
            if (remaining <= 0)
                return;
            Card[] choices = M64.DiscoverChoices(game, controller, p => Cards.IsClassCard(p, CardClass.WARLOCK),
                anyClass: true);
            if (choices.Length == 0)
                return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND,
                choices, remaining == 1
                    ? null
                    : new CustomTask((g, c, s, t, st) => AddWarlockDiscover(g, c, s, remaining - 1)));
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["TTN_475"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    int draws = 1 + Math.Max(0, c.NumElementalsPlayedLastTurn);
                    for (int i = 0; i < draws; i++)
                        Generic.Draw(c);
                })
            });

            cards["TTN_477"] = Effect((g, c, s, t, st) =>
            {
                int casts = s.Card.Id == "TTN_477t1" ? 2 : 1;
                for (int i = 0; i < casts; i++)
                {
                    if (t != null)
                        new DamageTask(3, EntityType.TARGET, spellDmg: true).Process(g, c, s, t, st);
                    AddCopy(g, c, s, RandomCard(g, p => p.Type == CardType.SPELL));
                }
            }, Target());
            cards["TTN_477t1"] = Effect((g, c, s, t, st) =>
            {
                // The forged spell repeats the original spell's two effects twice.
                for (int i = 0; i < 2; i++)
                {
                    if (t != null)
                        new DamageTask(3, EntityType.TARGET, spellDmg: true).Process(g, c, s, t, st);
                    AddCopy(g, c, s, RandomCard(g, p => p.Type == CardType.SPELL));
                }
            }, Target());

            cards["TTN_714"] = new CardDef(new Power
            {
                PowerTask = M63.Discover(p => p.Type == CardType.WEAPON, anyClass: true)
            });

            cards["TTN_803"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    IPlayable first = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
                    if (first == null)
                        return;
                    Buff(g, s, first, "TTN_803e");
                    if (c.Hero.Armor < 3)
                        return;
                    c.Hero.Armor -= 3;
                    IPlayable second = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
                    if (second != null)
                        Buff(g, s, second, "TTN_803e");
                })
            });
            cards["TTN_803e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

            cards["TTN_854"] = Effect((g, c, s, t, st) =>
                Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_854e"), (IPlayable)s, c, 2));
            cards["TTN_854e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = new SelfCondition(p => p.Card.IsRace(Race.MECHANICAL))
                },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = M81.Counted((g, c, e) => { })
                }
            });

            cards["TTN_866"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(s is Minion terror))
                            return;
                        foreach (Minion enemy in Row(c.Opponent).ToArray())
                            if (enemy.Zone == c.Opponent.BoardZone)
                                Generic.AttackBlock.Invoke(c.Opponent, enemy, terror, true, false);
                    })
                }
            });

            cards["TTN_920"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (t?.Card.IsRace(Race.MECHANICAL) != true)
                            return;
                        // Gadget tokens are non-collectible and therefore are not in the
                        // native random-card format pool.  The card's six-token pool is
                        // explicit, so select from those definitions while preserving RNG.
                        g.OnRandomHappened(true);
                        Card gadget = Cards.FromId(GadgetIds[g.Random.Next(GadgetIds.Length)]);
                        AddCopy(g, c, s, gadget);
                    })
                }
            });
            cards["TTN_920e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });
            cards["TTN_920e2"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)),
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.AFTER_PLAY_CARD)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        RemoveAfterTriggered = true,
                        SingleTask = RemoveEnchantmentTask.Task
                    },
                    new Trigger(TriggerType.TURN_END)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = RemoveEnchantmentTask.Task
                    })
            });
            cards["TTN_920e3"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)),
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.AFTER_PLAY_CARD)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        RemoveAfterTriggered = true,
                        SingleTask = RemoveEnchantmentTask.Task
                    },
                    new Trigger(TriggerType.TURN_END)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = RemoveEnchantmentTask.Task
                    })
            });
            cards["TTN_920t10"] = Effect((g, c, s, t, st) =>
            {
                if (t != null)
                    new DamageTask(3, EntityType.TARGET, spellDmg: true).Process(g, c, s, t, st);
            }, Target());
            cards["TTN_920t4e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3), Effects.TauntEff) });
            cards["TTN_920t5"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("TTN_920e2", EntityType.CONTROLLER)
            });
            cards["TTN_920t6"] = Effect((g, c, s, t, st) =>
            {
                if (t != null)
                    Buff(g, s, t, "TTN_920t6e1");
            }, Target(friendly: true, minion: true));
            cards["TTN_920t6e1"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3), Effects.StealthEff),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = RemoveEnchantmentTask.Task,
                    RemoveAfterTriggered = true
                }
            });
            cards["TTN_920t7"] = Effect((g, c, s, t, st) =>
            {
                List<Minion> minions = Row(c).Concat(Row(c.Opponent)).ToList();
                CreateLinkedChoice(g, c, s, minions, new CustomTask((g2, c2, s2, t2, st2) =>
                {
                    if (!(t2 is IPlayable first) || first[GameTag.LINKED_ENTITY] <= 0)
                        return;
                    c2[SwitchFirst] = first[GameTag.LINKED_ENTITY];
                    List<Minion> remaining = Row(c2).Concat(Row(c2.Opponent))
                        .Where(m => m.Id != c2[SwitchFirst]).ToList();
                    CreateLinkedChoice(g2, c2, s2, remaining, new CustomTask((g3, c3, s3, t3, st3) =>
                    {
                        if (!(t3 is IPlayable second) || second[GameTag.LINKED_ENTITY] <= 0 ||
                            !g3.IdEntityDic.TryGetValue(c3[SwitchFirst], out IPlayable firstEntity))
                            return;
                        if (!(firstEntity is Minion left) || !(g3.IdEntityDic[second[GameTag.LINKED_ENTITY]] is Minion right))
                            return;
                        int leftAttack = left.AttackDamage;
                        int leftHealth = left.Health;
                        int rightAttack = right.AttackDamage;
                        int rightHealth = right.Health;
                        left.AttackDamage = rightAttack;
                        left.BaseHealth = Math.Max(1, rightHealth);
                        left.Damage = 0;
                        right.AttackDamage = leftAttack;
                        right.BaseHealth = Math.Max(1, leftHealth);
                        right.Damage = 0;
                        c3.NativeTags.Remove(SwitchFirst);
                    }));
                }));
            });
            cards["TTN_920t7e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) });
            cards["TTN_920t8"] = Effect((g, c, s, t, st) =>
            {
                if (t == null)
                    return;
                Effects.TauntEff.ApplyTo(t);
                if (t is Minion minion)
                    minion.HasDivineShield = true;
            }, Target(minion: true));
            cards["TTN_920t9"] = Effect((g, c, s, t, st) =>
            {
                if (t is Minion minion)
                    Generic.ReturnToHandBlock.Invoke(minion.Controller, minion);
            }, Target(minion: true));

            cards["VAC_417"] = Effect((g, c, s, t, st) =>
            {
                Minion original = M74.RandomOf(g, Row(c.Opponent).ToList());
                if (original == null || c.BoardZone.IsFull)
                    return;
                Generic.Copy(c, s, original, Zone.PLAY, copyNativeTags: true);
                if (c.Hero.Health <= 20)
                    original.Destroy();
            });

            cards["VAC_431"] = Effect((g, c, s, t, st) =>
            {
                string sourceId = (s as IPlayable)?.Card?.Id;
                IPlayable spell = M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL && p.Card.Id != sourceId);
                if (spell != null)
                    SummonRandom(g, c, s, p => p.Type == CardType.MINION && p.Cost == spell.Card.Cost);
            });

            cards["VAC_524"] = Effect((g, c, s, t, st) =>
                Generic.AddEnchantmentBlock(g, Cards.FromId("VAC_524e"), (IPlayable)s, c, 2));
            cards["VAC_524e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HANDS, Effects.SetCost(5))
                {
                    Condition = new SelfCondition(p => p.Card.Type == CardType.SPELL)
                },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = M81.Counted((g, c, e) => { })
                }
            });
            cards["VAC_524e2"] = cards["VAC_524e"];

            cards["VAC_558"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => TargetedSpellCount(p.Controller)),
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 3; i++)
                        Summon(g, c, s, Cards.FromId("VAC_558t"));
                })
            });
            cards["VAC_558t"] = new CardDef();

            cards["VAC_959"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Card[] pool = AmuletIds.Select(Cards.FromId).ToArray();
                    Card[] choices = M64.DiscoverChoices(g, c, p => AmuletIds.Contains(p.Id), true, pool);
                    if (choices.Length == 0)
                        return;
                    Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, choices,
                        new CustomTask((g2, c2, s2, t2, st2) =>
                        {
                            if (t2 != null)
                                OfferAmulet(g2, c2, s2, t2.Card.Id);
                        }));
                })
            });
            cards["VAC_959t01"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t01"), Target(enemy: true, minion: true));
            cards["VAC_959t01e"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(s is Enchantment e) || !(e.Target is Minion minion) ||
                            g.CurrentPlayer != c || minion.Controller != c)
                            return;
                        new ControlTask(EntityType.TARGET, true).Process(g, c, e, minion, st);
                        e.Remove();
                    })
                }
            });
            cards["VAC_959t01e2"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetAttack(1)) { IsOneTurnEffect = true }
            });
            cards["VAC_959t01t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t01t"), Target(enemy: true, minion: true));
            cards["VAC_959t05"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t05"));
            cards["VAC_959t05t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t05t"));
            cards["VAC_959t06"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t06"));
            cards["VAC_959t06e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.CANT_ATTACK, EffectOperator.SET, 1)) });
            cards["VAC_959t06t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t06t"));
            cards["VAC_959t07"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t07"), Target(minion: true));
            cards["VAC_959t07t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t07t"), Target());
            cards["VAC_959t08"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t08"));
            cards["VAC_959t08t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t08t"));
            cards["VAC_959t09"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t09"));
            cards["VAC_959t09t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t09t"));
            cards["VAC_959t10"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t10"));
            cards["VAC_959t10t"] = Effect((g, c, s, t, st) => PlayAmulet(g, c, s, t, "VAC_959t10t"));

            cards["WC_022"] = Effect((g, c, s, t, st) =>
            {
                if (!(t is Minion target))
                    return;
                new DamageTask(1, EntityType.TARGET, spellDmg: true).Process(g, c, s, t, st);
                if (!target.IsDead)
                    return;
                string[] adventurers = { "WC_034t", "WC_034t2", "WC_034t3", "WC_034t4", "WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8" };
                Summon(g, c, s, Cards.FromId(adventurers[g.Random.Next(adventurers.Length)]));
                g.OnRandomHappened(true);
            }, Target(minion: true));

            cards["WON_040"] = Effect((g, c, s, t, st) =>
            {
                // Keep the IDs of this card's secrets: existing secrets must survive the
                // expiry, and a full secret zone can make fewer than five casts succeed.
                var before = new HashSet<int>(c.SecretZone.Select(secret => secret.Id));
                Generic.AddEnchantmentBlock(g, Cards.FromId("WON_040e"), (IPlayable)s, c);
                Enchantment marker = c.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "WON_040e");
                for (int i = 0; i < 5; i++)
                    CastRandomPastSecret(g, c, s);
                if (marker == null)
                    return;
                int[] created = c.SecretZone.Where(secret => !before.Contains(secret.Id))
                    .Select(secret => secret.Id).Take(5).ToArray();
                for (int i = 0; i < created.Length; i++)
                    marker[(GameTag)((int)SecretOne + i)] = created[i];
            });
            cards["WON_040e"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Enchantment marker = (Enchantment)s;
                        for (int i = 0; i < 5; i++)
                        {
                            int id = marker[(GameTag)((int)SecretOne + i)];
                            // A secret can change owners before the expiry (a steal effect): the card
                            // goes to the graveyard of the controller it belongs to, not of the caster.
                            if (id > 0 && g.IdEntityDic.TryGetValue(id, out IPlayable secret) &&
                                secret.Zone?.Type == Zone.SECRET)
                                secret.Controller.GraveyardZone.Add(secret.Zone.Remove(secret));
                        }
                        marker.Remove();
                    })
                }
            });

            cards["WORK_023"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new ArmorTask(3)
                }
            });

            cards["WORK_031"] = Effect((g, c, s, t, st) =>
            {
                IPlayable highest = c.HandZone.Where(p => p != s).OrderByDescending(p => p.Card.Cost).FirstOrDefault();
                if (highest == null)
                    return;
                c.HandZone.Remove(highest);
                c.DeckZone.Add(highest);
            });

            cards["WORK_050"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
                        if (drawn != null)
                            Buff(g, s, drawn, "WORK_050e");
                    }
                }),
                Trigger = FlipTrigger("WORK_050t")
            });
            cards["WORK_050e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
            cards["WORK_050t"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL);
                        if (drawn != null)
                            Effects.ReduceCost(1).ApplyTo(drawn);
                    }
                }),
                Trigger = FlipTrigger("WORK_050")
            });

            cards["WW_334"] = Effect((g, c, s, t, st) =>
                ComplexTask.Create(new ArmorTask(6), new ExcavateTask()).Process(g, c, s, t, st));

            cards["WW_341"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                    Generic.AddEnchantmentBlock(g, Cards.FromId("WW_341e"), (IPlayable)s, c, 3))
            });
            cards["WW_341e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(2), Effects.Lifesteal)
                {
                    Restless = true,
                    Condition = new SelfCondition(p =>
                        p is Minion minion &&
                        minion.Controller.BoardZone.FirstOrDefault(m => !(m is Location)) == minion)
                },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        // The duration is measured in the aura owner's turns.  TURN_END
                        // is emitted for both controllers, so opponent endings must not
                        // consume the remaining duration.
                        if (g.CurrentPlayer != c || !(s is Enchantment e))
                            return;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
                            return;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_1]-- <= 1)
                            e.Remove();
                    })
                }
            });

            cards["WW_380"] = Effect((g, c, s, t, st) =>
            {
                if (!(t is Minion damaged) || damaged.Damage <= 0)
                    return;
                damaged.Destroy();
                new ExcavateTask().Process(g, c, s, t, st);
            }, Target(enemy: true, minion: true, damaged: true));

            cards["WW_392"] = Effect((g, c, s, t, st) =>
            {
                if (!MovementOfEnvyCardsGen.DeckStartedWithoutDuplicates(c))
                    return;
                List<IPlayable> pool = c.DeckZone.Where(p => p.Card.Type == CardType.MINION)
                    .GroupBy(p => p.Card.Id).Select(group => group.First()).ToList();
                for (int i = 0; i < 4 && pool.Count > 0 && !c.BoardZone.IsFull; i++)
                {
                    IPlayable pick = M74.RandomOf(g, pool);
                    pool.Remove(pick);
                    Minion summoned = Summon(g, c, s, pick.Card);
                    if (summoned != null)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("WW_392e"), (IPlayable)s, summoned);
                }
            });
            cards["WW_392e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(5), Effects.SetMaxHealth(5)) });

            cards["WW_399"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    IPlayable own = Generic.Draw(c);
                    IPlayable opponent = Generic.Draw(c.Opponent);
                    if (own == null || opponent == null || own.Cost == opponent.Cost)
                        return;
                    if (own.Cost < opponent.Cost)
                        DestroyCardInHand(c, own);
                    else
                        DestroyCardInHand(c.Opponent, opponent);
                })
            });

            cards["WW_600"] = Effect((g, c, s, t, st) =>
            {
                IPlayable pick = M74.RandomOf(g, c.Opponent.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
                if (pick == null)
                    return;
                Minion summoned = Summon(g, c, s, pick.Card);
                if (summoned != null)
                    Generic.AddEnchantmentBlock(g, Cards.FromId("WW_600e"), (IPlayable)s, summoned);
            });
            cards["WW_600e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(4), Effects.SetMaxHealth(4)) });

            cards["WW_812"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in Row(c).ToArray())
                    Generic.AddEnchantmentBlock(g, Cards.FromId("WW_812e"), (IPlayable)s, minion);
            });
            cards["WW_812e"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                    SummonRandom(g, c, s, p => p.Type == CardType.MINION && p.IsRace(Race.BEAST) && p.Cost <= 3))
            });

            cards["YOD_025"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => AddWarlockDiscover(g, c, s))
            });
        }
    }
}
