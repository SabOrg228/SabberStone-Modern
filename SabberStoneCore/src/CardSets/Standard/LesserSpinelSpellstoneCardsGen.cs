// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Conditions;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class LesserSpinelSpellstoneCardsGen
    {
        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action,
            Dictionary<PlayReq, int> requirements = null)
        {
            return requirements == null
                ? new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) })
                : new CardDef(requirements, new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });
        }

        private static Dictionary<PlayReq, int> Target(bool enemy = false, bool friendly = false)
        {
            var result = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
            if (enemy) result[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (friendly) result[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            return result;
        }

        private static Card RandomCard(Game game, Func<Card, bool> predicate)
            => GoldwingMinionsCardsGen.RandomCard(game, predicate);

        private static void SummonRandom(Game game, Controller controller, IEntity source, Func<Card, bool> predicate)
        {
            if (controller.BoardZone.IsFull) return;
            Card card = RandomCard(game, predicate);
            if (card != null) GoldwingMinionsCardsGen.Summon(game, controller, source, card);
        }

        private static IPlayable AddRandomToHand(Game game, Controller controller, IEntity source, Func<Card, bool> predicate)
        {
            if (controller.HandZone.IsFull) return null;
            Card card = RandomCard(game, predicate);
            return card == null ? null : EmeraldDreamMechanics.AddCopy(controller, source, card);
        }

        private static void Buff(IEntity source, IPlayable target, int attack, int health, string enchantmentId)
        {
            if (target == null) return;
            Generic.AddEnchantmentBlock(source.Controller.Game, Cards.FromId(enchantmentId), (IPlayable)source, target, attack, health);
        }

        private const GameTag AuraSpell = (GameTag)3429;
        internal const GameTag TaughtSpell = (GameTag)90938;
        internal const GameTag SpellstoneProgress = (GameTag)90939;

        /// <summary>Engine counter used by Chained Guardian and updated when a plague enters a deck.</summary>
        internal const GameTag PlagueCount = (GameTag)90937;

        /// <summary>Advance Spellstones held in hand after the actual corpse gain, independently of spent corpses.</summary>
        internal static void OnCorpsesGained(Controller controller, int gained)
        {
            if (gained <= 0)
                return;

            foreach (IPlayable held in controller.HandZone.ToArray())
            {
                IPlayable card = held;
                if (card.Card.Id != "TOY_825" && card.Card.Id != "TOY_825t" && card.Card.Id != "TOY_825t2")
                    continue;

                int progress = checked(card[SpellstoneProgress] + gained);
                if (card.Card.Id == "TOY_825" && progress >= 5)
                    card = Generic.ChangeEntityBlock.Invoke(controller, card, Cards.FromId("TOY_825t"), false);
                if (card != null && card.Card.Id == "TOY_825t" && progress >= 10)
                    card = Generic.ChangeEntityBlock.Invoke(controller, card, Cards.FromId("TOY_825t2"), false);
                if (card != null)
                    card[SpellstoneProgress] = progress;
            }
        }

        /// <summary>Extend Paladin Aura markers in hand/deck and active Aura counters on this controller.</summary>
        private static void IncreaseAuraDurations(Controller controller)
        {
            foreach (IPlayable card in controller.HandZone.Concat(controller.DeckZone).ToArray())
            {
                if (card.Card[(GameTag)3429] > 0)
                    card[DeadlyAdventurerCardsGen.ExtraTurn]++;
            }

            IEnumerable<Enchantment> active = (controller.AppliedEnchantments ?? Enumerable.Empty<Enchantment>())
                .Concat(controller.BoardZone.GetAll().SelectMany(p => p.AppliedEnchantments ?? Enumerable.Empty<Enchantment>()))
                .ToArray();
            foreach (Enchantment enchantment in active)
            {
                if (enchantment[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
                    continue;

                bool aura = enchantment.Creator is IPlayable creator && creator.Card[AuraSpell] > 0;
                if (!aura && enchantment[ObjectiveMechanics.OfSpell] != 0 &&
                    controller.Game.IdEntityDic.TryGetValue(enchantment[ObjectiveMechanics.OfSpell], out IPlayable owner) &&
                    owner.Card[AuraSpell] > 0)
                    aura = true;
                if (!aura)
                    continue;

                enchantment[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
                ObjectiveMechanics.Counted(enchantment);
            }
        }

        private static void TakeOpponentCard(Game game, Controller controller, IPlayable source,
            IPlayable card)
        {
            if (card == null)
                return;
            if (card.Zone == controller.Opponent.HandZone)
                controller.Opponent.HandZone.Remove(card);
            else if (card.Zone == controller.Opponent.DeckZone)
                controller.Opponent.DeckZone.Remove(card);
            else
                return;
            if (controller.HandZone.IsFull)
            {
                controller.Opponent.GraveyardZone.Add(card);
                return;
            }
            card.Controller = controller;
            card[GameTag.CONTROLLER] = controller.PlayerId;
            Generic.AddHandPhase.Invoke(controller, card);
        }

        private static void TakeSupplies(Game game, Controller controller, IPlayable source)
        {
            for (int i = 0; i < 5 && controller.Opponent.DeckZone.Count > 0; i++)
            {
                IPlayable card = controller.Opponent.DeckZone[game.Random.Next(controller.Opponent.DeckZone.Count)];
                TakeOpponentCard(game, controller, source, card);
            }
        }

        private static void TakeGold(Game game, Controller controller, IPlayable source)
        {
            for (int i = 0; i < 2 && controller.Opponent.HandZone.Count > 0; i++)
            {
                IPlayable card = controller.Opponent.HandZone[game.Random.Next(controller.Opponent.HandZone.Count)];
                TakeOpponentCard(game, controller, source, card);
            }
        }

        private static void TakeShip(Game game, Controller controller, IPlayable source)
        {
            Minion[] ships = controller.Opponent.BoardZone
                .Where(m => !(m is Location))
                .Where(m => !m.Untouchable)
                .GroupBy(m => m[GameTag.ATK])
                .OrderByDescending(g => g.Key)
                .FirstOrDefault()?.ToArray();
            Minion ship = ships == null || ships.Length == 0
                ? null
                : ships[game.Random.Next(ships.Length)];
            if (ship != null)
                new ControlTask(EntityType.TARGET).Process(game, controller, source, ship, null);
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            CardEventCounters.HoldingCards.Add("TSC_215");
            cards["TIME_703"] = Effect((g, c, s, t, st) =>
            {
                if (c.Hero.Health > 10 || !(s is Minion minion)) return;
                Buff(s, minion, 5, 5, "TIME_703e");
                if (!c.BoardZone.IsFull)
                    new SummonCopyTask(EntityType.SOURCE).Process(g, c, s, null, st);
            });

            cards["TIME_704"] = Effect((g, c, s, t, st) =>
            {
                Card[] choices = EmeraldDreamMechanics.DiscoverChoices(g, c,
                    card => card.Type == CardType.SPELL && card.Cost >= 7, true,
                    DarkGiftCardsGen.PastPool());
                if (choices.Length == 0 || c.HandZone.IsFull)
                    return;
                Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, choices,
                    new CustomTask((g2, c2, s2, picked, st2) =>
                    {
                        if (!(picked is IPlayable spell))
                            return;
                        IPlayable pupil = Entity.FromCard(c2, Cards.FromId("TIME_704t"), new EntityData
                        {
                            { GameTag.DISPLAYED_CREATOR, s2.Id },
                            { TaughtSpell, spell.Card.AssetId }
                        });
                        Generic.AddHandPhase.Invoke(c2, pupil);
                    }));
            });

            cards["TIME_872"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < c.Opponent.BoardZone.MaxSize && !c.Opponent.BoardZone.IsFull; i++)
                    SummonRandom(g, c.Opponent, s, card => card.Type == CardType.MINION && card.Cost == 1);
            });

            cards["TLC_102"] = Effect((g, c, s, t, st) =>
            {
                IPlayable kindred = StrangeEnergyMinionsCardsGen.DrawWhere(g, c, p => p.Card[GameTag.KINDRED] > 0);
                if (kindred == null)
                    return;
                StrangeEnergyMinionsCardsGen.DrawWhere(g, c, p => p != kindred &&
                    (EmeraldDreamMechanics.Shares(kindred.Card, p.Card) ||
                     (kindred.Card.Type == CardType.MINION && p.Card.Type == CardType.MINION &&
                      kindred.Card.IsRace(Race.ALL))));
            });

            cards["TLC_107"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
					int count = EmeraldDreamMechanics.KindredCount(c, ((IPlayable)s).Card);
					for (int i = 0; i < count; i++)
                        Effects.Rush.ApplyTo((IPlayable)s);
                }),
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        ICharacter defender = g.CurrentEventData?.EventTarget as ICharacter;
                        if (defender != null) new DamageTask(3, EntityType.TARGET).Process(g, c, s, defender, st);
                    })
                }
            });

            cards["TLC_242"] = Effect((g, c, s, t, st) =>
            {
                Card[] options =
                {
                    Cards.FromId("UNG_999t6"),
                    Cards.FromId("UNG_999t13"),
                    Cards.FromId("UNG_999t14")
                };
                Generic.CreateChoiceCards.Invoke(c, s, new List<IPlayable> { (IPlayable)s },
                    ChoiceType.GENERAL, ChoiceAction.ADAPT, options, null);
            });
            cards["TLC_247"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Minion victim = g.CurrentEventData?.EventTarget as Minion;
                        if (victim == null || victim.Controller == c || (!victim.ToBeDestroyed && victim.Health > 0)) return;
                        new CopyTask(EntityType.TARGET, Zone.HAND).Process(g, c, s, victim, st);
                    })
                }
            });
            cards["TLC_250"] = Effect((g, c, s, t, st) =>
                Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_250e"), (IPlayable)s, c.Opponent.Hero));

            cards["TLC_467"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g, c, s, t, st) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    IPlayable spell = AddRandomToHand(g, c, s,
                        card => card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == 7);
                    if (spell != null)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_467e"), (IPlayable)s, spell);
                }
            }) });
            cards["TLC_469"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        Card card = RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 2);
                        if (card != null)
                            EmeraldDreamMechanics.AddTemporary(g, c, s, card);
                    }
                })
            });
            cards["TLC_513"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SHUFFLE_INTO_DECK)
                {
                    TriggerSource = TriggerSource.FRIENDLY_EVENT_SOURCE,
                    Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventNumber == 1),
                    SingleTask = new QuestProgressTask("TLC_513t")
                }
            });
            cards["TLC_516"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                    AddRandomToHand(g, c, s, card => card.Type == CardType.WEAPON && card.Class != c.BaseClass)),
                ComboTask = new CustomTask((g, c, s, t, st) =>
                {
                    IPlayable weapon = AddRandomToHand(g, c, s,
                        card => card.Type == CardType.WEAPON && card.Class != c.BaseClass);
                    if (weapon != null)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_516e"), (IPlayable)s, weapon);
                })
            });
            cards["TLC_621"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 3 && c.DeckZone.Count > 0; i++) DeckMechanics.Destroy(c, c.DeckZone.TopCard);
                })
            });
            cards["TLC_624"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in c.BoardZone.Where(m => m.Damage > 0).ToArray())
                {
                    if (c.BoardZone.IsFull) break;
                    Minion copy = Generic.Copy(c, s, minion, Zone.PLAY, summon: false) as Minion;
                    if (copy == null) continue;
                    Effects.Rush.ApplyTo(copy);
                    Generic.SummonBlock.Invoke(g, copy, -1, s);
                }
            });

            cards["TOY_371"] = Effect((g, c, s, t, st) =>
            {
                bool hasMinion = c.DeckZone.Any(p => p.Card.Type == CardType.MINION);
                for (int i = 0; i < 3; i++)
                {
                    IPlayable drawn = StrangeEnergyMinionsCardsGen.DrawWhere(g, c, p => true);
                    if (!hasMinion && drawn != null)
                        Effects.ReduceCost(3).ApplyTo(drawn);
                }
            });
            cards["TOY_703"] = Effect((g, c, s, t, st) =>
            {
                IPlayable drawn = StrangeEnergyMinionsCardsGen.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
                // Draw triggers can replace the drawn minion with a spell before this effect resumes.
                if (drawn?.Card.Type != CardType.MINION) return;
                foreach (Minion minion in c.BoardZone.ToArray())
                    if (minion != s) Generic.ChangeEntityBlock(c, minion, drawn.Card, true);
            });
            cards["TOY_809"] = Effect((g, c, s, t, st) => IncreaseAuraDurations(c));
            cards["TOY_825"] = Effect((g, c, s, t, st) =>
            {
                string enchantment = ((IPlayable)s).Card.Id switch
                {
                    "TOY_825t" => "TOY_825e2",
                    "TOY_825t2" => "TOY_825e3",
                    _ => "TOY_825e"
                };
                foreach (IPlayable card in c.HandZone.Where(p => p.Card.IsRace(Race.UNDEAD)).ToArray())
                    Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, card);
            });
            cards["TOY_825t"] = cards["TOY_825"];
            cards["TOY_825t2"] = Effect((g, c, s, t, st) =>
            {
                foreach (IPlayable card in c.HandZone.Where(p => p.Card.IsRace(Race.UNDEAD)).ToArray())
                    Generic.AddEnchantmentBlock(g, Cards.FromId("TOY_825e3"), (IPlayable)s, card);
            });
            cards["TOY_881"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is Minion minion && minion[GameTag.DIVINE_SHIELD] > 0)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("TOY_881e"), (IPlayable)s, minion);
                })
            })
            {
                TargetingPredicate = target => target is Minion minion && minion.HasDivineShield
            };

            cards["TSC_006"] = Effect((g, c, s, t, st) =>
            {
                Effects.Attack_N(2).ApplyTo(c.Hero, true);
                new Effect((GameTag)90940, EffectOperator.SET, 1).ApplyTo(c.Hero, true);
                ComplexTask.ExtraAttacksThisTurn(EntityType.HERO).Process(g, c, s, t, st);
            });
            cards["TSC_215"] = Effect((g, c, s, t, st) =>
            {
                if (t != null) Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_215e"), (IPlayable)s, t);
                if (CardEventCounters.PlayedWhileHeld((IPlayable)s,
                        card => card.Type == CardType.MINION && card.IsRace(Race.NAGA)))
                    EmeraldDreamMechanics.AddCopy(c, s, Cards.FromId("TSC_215"));
            }, new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }
            });
            cards["TSC_218"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        ICharacter target = c.Opponent.BoardZone.Cast<ICharacter>()
                            .Where(m => !(m is Location))
                            .Cast<ICharacter>()
                            .Concat(new[] { (ICharacter)c.Opponent.Hero })
                            .OrderBy(m => m.Health)
                            .FirstOrDefault();
                        if (target != null) Generic.AttackBlock.Invoke(c, (Minion)s, target, true, false);
                    })
                }
            });
            cards["TSC_653"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (c.DeckZone.IsFull) return;
                    IPlayable card = Entity.FromCard(c, Cards.FromId("TSC_653"), null, c.DeckZone, -1, 0, s);
                    if (card == null) return;
                    foreach (IEffect effect in Effects.AttackHealth_N(2)) effect.ApplyTo(card);
                })
            });
            cards["TSC_934"] = Effect((g, c, s, t, st) =>
            {
                if (c.NumPiratesSummonedThisGame < 7) return;
                Card[] choices = { Cards.FromId("TSC_934t"), Cards.FromId("TSC_934t2"), Cards.FromId("TSC_934t3") };
                Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, choices,
                    new CustomTask((g2, c2, s2, picked, st2) =>
                    {
                        if (picked is IPlayable option)
                            option.ActivateTask(PowerActivation.POWER);
                    }));
            });

            cards["TTN_459"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => Math.Min(p.Card.Cost, p.Controller.Opponent[PlagueCount]))
            });
            cards["TIME_704t"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Card spell = s[TaughtSpell] > 0 ? Cards.FromAssetId(s[TaughtSpell]) : null;
                    if (spell != null)
                        CardEventCounters.Recast(g, c, s, spell, false);
                })
            });
            cards["TIME_703e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(5))
            });
            cards["TLC_513e1"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (s is Enchantment enchantment && enchantment.Target is IPlayable target &&
                            target.Zone != null && !c.DeckZone.IsFull)
                        {
                            Generic.ShuffleIntoDeck.Invoke(c, enchantment, target);
                        }
                    })
                }
            });
            cards["TLC_513e2"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(t is Minion dead) || dead.Card.Id != "TLC_513t2" || c.DeckZone.IsFull)
                            return;
                        IPlayable ninja = Entity.FromCard(c, Cards.FromId("TLC_513t2"));
                        Generic.ShuffleIntoDeck.Invoke(c, s, ninja);
                    })
                }
            });
            cards["TLC_513t"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
                        GoldwingMinionsCardsGen.Summon(g, c, s, Cards.FromId("TLC_513t2"));
                    Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_513e2"), (IPlayable)s, c);
                })
            });
            cards["TLC_513hp"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 2; i++)
                        StrangeEnergyMinionsCardsGen.DrawWhere(g, c, CardEventCounters.DidNotStartInDeck);
                })
            });
            cards["TSC_934t"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => TakeSupplies(g, c, (IPlayable)s))
            });
            cards["TSC_934t2"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => TakeGold(g, c, (IPlayable)s))
            });
            cards["TSC_934t3"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => TakeShip(g, c, (IPlayable)s))
            });
            cards["WORK_050e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });
            cards["TLC_250e"] = new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.CANT_BE_HEALED, EffectOperator.SET, 1)),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = RemoveEnchantmentTask.Task,
                    RemoveAfterTriggered = true
                }
            });
            cards["TLC_467e"] = new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1))
            });
            cards["TLC_516e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
            cards["TOY_371e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });
            cards["TOY_825e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });
            cards["TOY_825e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2)) });
            cards["TOY_825e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3)) });
            cards["TOY_881e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });
            cards["TSC_215e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });
            cards["TSC_006e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });
            cards["TSC_006e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
            cards["WW_812e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DEATHRATTLE, EffectOperator.SET, 1)) });

            MimironsCoolantCardsGen.AddAll(cards);
        }
    }
}
