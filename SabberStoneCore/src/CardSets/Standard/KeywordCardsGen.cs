// SPDX-License-Identifier: AGPL-3.0-or-later

// keyword-continuation effect definitions.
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
    public static class KeywordCardsGen
    {
        // Card set-local state tags stay outside the engine's existing script-data
        // slots.  Root owns 90001; these values must remain cloneable per controller
        // and must not be reused by shared mechanics.
        private const GameTag AsteroidBonusTag = (GameTag)90010;
        private const GameTag ShudderblockPendingTag = (GameTag)90011;
        private const GameTag InfuseAttackTag = (GameTag)90012;
        private const GameTag OutcastDiscountTag = (GameTag)90014;
        private const GameTag Rev906BonusTag = (GameTag)90015;

        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            AddCorrupt(cards);
            AddDream(cards);
            AddForge(cards);
            AddFrenzy(cards);
            AddInfuse(cards);
            AddSparkbots(cards);
            AddOutcast(cards);
            AddSpellburst(cards);
            AddAsteroids(cards);
            AddShudderblock(cards);
        }

        private static CardDef Effect(ISimpleTask task)
            => new CardDef(new Power { PowerTask = task });

        private static CardDef Effect(ISimpleTask task, Trigger trigger)
            => new CardDef(new Power { PowerTask = task, Trigger = trigger });

        private static Trigger Spellburst(ISimpleTask task, bool removeAfterTriggered = true)
            => new Trigger(TriggerType.CAST_SPELL)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                RemoveAfterTriggered = removeAfterTriggered,
                SingleTask = ComplexTask.Create(
                    task,
                    new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
            };

        private static void AddCorrupt(IDictionary<string, CardDef> cards)
        {
            cards["TSC_940"] = Effect(ComplexTask.Create(
                new CustomTask((g, c, s, t, st) =>
                {
                    foreach (IPlayable card in c.DeckZone.GetAll().Take(5))
                        Effects.ReduceCost(3).ApplyTo(card);
                }),
                new DredgeTask()));

            cards["DMF_117"] = Effect(DestroyRandomEnemyMinions(1),
                MultiKeywordCardsGen.Corrupt("DMF_117t"));
            cards["DMF_117t"] = Effect(DestroyRandomEnemyMinions(2),
                MultiKeywordCardsGen.Corrupt("DMF_117t2"));
            cards["DMF_117t2"] = Effect(DestroyRandomEnemyMinions(3));

            cards["DMF_124"] = new CardDef(new Power
            {
                Trigger = MultiKeywordCardsGen.Corrupt("DMF_124t")
            });
            cards["DMF_124t"] = new CardDef(new Power
            {
                Trigger = EndlessCorruptGrowth()
            });

            cards["YOP_007"] = Effect(new CustomTask((g, c, s, t, st) =>
            {
                foreach (IPlayable card in c.HandZone.Concat(c.DeckZone))
                    if (card.Card[GameTag.CORRUPT] > 0 || card.Card[GameTag.CORRUPTED] > 0)
                        Effects.ReduceCost(2).ApplyTo(card);
            }));
        }

        private static Trigger EndlessCorruptGrowth()
            => new Trigger(TriggerType.AFTER_PLAY_CARD)
            {
                TriggerActivation = TriggerActivation.HAND,
                TriggerSource = TriggerSource.FRIENDLY,
                SingleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Playable owner) || owner.Zone?.Type != Zone.HAND ||
                        owner.CostAtLastFriendlyPlay < 0 || !(t is Playable played) ||
                        played.PlayedCost <= owner.CostAtLastFriendlyPlay)
                        return;
                    Effects.Attack_N(1).ApplyTo(owner);
                    Effects.Health_N(1).ApplyTo(owner);
                })
            };

        private static void AddDream(IDictionary<string, CardDef> cards)
        {
            cards["EDR_846"] = Effect(new CustomTask((g, c, s, t, st) =>
            {
                bool corrupted = s is Playable playable && playable.HasPlayedHigherCostWhileHeld;
                string[] ids = corrupted
                    ? new[] { "EDR_846t1", "EDR_846t2", "EDR_846t3", "EDR_846t4", "EDR_846t5" }
                    : new[] { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" };
                foreach (string id in ids)
                    Generic.DrawCard(c, Cards.FromId(id));
            }));

            cards["EDR_846t1"] = MultiKeywordCardsGen.Targeted(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is Minion target)
                    {
                        Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_846t1e"), (IPlayable)s, target);
                        Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_846te2"), (IPlayable)s, target);
                    }
                })
            }, minion: true);
            cards["EDR_846t1e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(5), Effects.Health_N(5))
            });
            cards["EDR_846te2"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Immune)
                {
                    IsOneTurnEffect = true
                }
            });
            cards["EDR_846t2"] = MultiKeywordCardsGen.Targeted(
                new Power { PowerTask = new ReturnSelectedMinionToDeckTask() }, minion: true);
            cards["EDR_846t3"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HERO, Effects.CantBeTargetedBySpellsAndHeroPowers)
            });
            cards["EDR_846t4"] = Effect(new DamageTask(5, EntityType.ENEMIES));
            cards["EDR_846t5"] = new CardDef();
        }

        private static void AddForge(IDictionary<string, CardDef> cards)
        {
            // Generic.ForgeCard calls OnForge after upgrading the entity.
            cards["TTN_729"] = Effect(new CustomTask((g, c, s, t, st) =>
                c.Game.AuraUpdate()));
        }

        public static void OnForge(Controller controller, IPlayable forged)
        {
            if (controller == null || forged == null) return;
            foreach (Minion maker in controller.BoardZone
                         .Where(m => m.Card.Id == "TTN_729" && !m.IsSilenced)
                         .ToList())
                Generic.Copy(controller, maker, forged, Zone.HAND);
        }

        private static void AddFrenzy(IDictionary<string, CardDef> cards)
        {
            cards["BAR_334"] = Effect(new CustomTask((g, c, s, t, st) =>
            {
                IPlayable[] deadFrenzy = c.GraveyardZone
                    .Where(p => p is Minion m && m.IsDead && p.Card[GameTag.FRENZY] > 0)
                    .OrderBy(_ => g.Random.Next())
                    .Take(2)
                    .ToArray();

                foreach (IPlayable dead in deadFrenzy)
                {
                    if (c.BoardZone.IsFull) break;
                    Generic.Copy(c, (IPlayable)s, dead, Zone.PLAY);
                }

                foreach (Minion minion in c.BoardZone.Concat(c.Opponent.BoardZone)
                             .Where(m => m != s && !m.Untouchable).ToList())
                    minion.TakeDamage((IPlayable)s, 1);
            }));
        }

        private static void AddInfuse(IDictionary<string, CardDef> cards)
        {
            cards["MAW_012"] = Effect(SummonDeadDemons(1),
                MultiKeywordCardsGen.Infuse(3, "MAW_012t"));
            cards["MAW_012t"] = Effect(SummonDeadDemons(3));

            cards["MAW_031"] = Effect(new CustomTask((g, c, s, t, st) =>
                c.Game.AuraUpdate()));

            cards["REV_843"] = new CardDef(new Power
            {
                Trigger = InfuseWithAttack(3, "REV_843t")
            });
            cards["REV_843t"] = new CardDef();

            cards["REV_906"] = new CardDef(new Power
            {
                PowerTask = DenathriusBattlecry(),
                Trigger = EndlessInfuse()
            });
            cards["REV_906t"] = new CardDef(new Power
            {
                PowerTask = DenathriusBattlecry(),
                Trigger = EndlessInfuse()
            });
        }

        private static Trigger InfuseWithAttack(int count, string form)
            => new Trigger(TriggerType.DEATH)
            {
                TriggerActivation = TriggerActivation.HAND_OR_DECK,
                TriggerSource = TriggerSource.MINIONS,
                SingleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Playable owner)) return;
                    if (!Generic.CanInfuse(owner)) return;

                    int attack = t is Minion dead
                        ? dead.AttackDamage
                        : g.CurrentEventData?.EventSource is Minion queuedDead
                            ? queuedDead.AttackDamage
                            : 0;
                    owner.InfuseProgress++;
                    owner[InfuseAttackTag] += attack;
                    if (owner.InfuseProgress < count) return;

                    int accumulated = owner[InfuseAttackTag];
                    IPlayable upgraded = Generic.ChangeEntityBlock.Invoke(owner.Controller, owner,
                        Cards.FromId(form), false);
                    if (upgraded is Minion minion)
                    {
                        minion.AttackDamage += accumulated;
                        minion.BaseHealth += accumulated;
                    }
                })
            };

        private static ISimpleTask DenathriusBattlecry()
            => new CustomTask((g, c, s, t, st) =>
            {
                if (!(s is IPlayable source)) return;
                int amount = 5 + source[Rev906BonusTag];
                // "Amongst enemies" is a sequence of one-damage pings.  A
                // single DamageTask(amount, ...) would choose one target and
                // would not model the native random split.
                DamageRandomCharacters(g, c, source, 1, amount);
            });

        private static Trigger EndlessInfuse()
            => new Trigger(TriggerType.DEATH)
            {
                TriggerActivation = TriggerActivation.HAND_OR_DECK,
                TriggerSource = TriggerSource.MINIONS,
                RemoveAfterTriggered = false,
                SingleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Playable owner) || !Generic.CanInfuse(owner))
                        return;
                    if (!(t is Minion) && !(g.CurrentEventData?.EventSource is Minion)) return;
                    owner.InfuseProgress++;
                    if (owner.InfuseProgress % 2 != 0) return;
                    owner[Rev906BonusTag]++;
                    if (owner.Card.DefinitionId == "REV_906")
                        Generic.UpgradeInHand(owner, Cards.FromId("REV_906t"));
                })
            };

        private static void AddSparkbots(IDictionary<string, CardDef> cards)
        {
            string[] sparkbots =
            {
                "TTN_719t", "TTN_719t1", "TTN_719t2", "TTN_719t3",
                "TTN_719t4", "TTN_719t5", "TTN_719t6", "TTN_719t7"
            };
            foreach (string id in sparkbots)
                cards[id] = new CardDef();

            foreach (string id in sparkbots)
            {
                cards[id] = new CardDef(new Power { PowerTask = new MagneticTask() });
                cards[id.Replace("TTN_719t", "TTN_719e")] = SparkbotEnchant(id);
            }

            cards["TTN_719"] = Effect(AddSparkbots(3, sparkbots));
            cards["TTN_860"] = Effect(AddSparkbots(1, sparkbots));

            cards["TTN_734"] = new CardDef(new Power
            {
                PowerTask = new MagneticTask(),
                DeathrattleTask = LeaperDeathrattle()
            });
            cards["TTN_734e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true },
                DeathrattleTask = LeaperDeathrattle()
            });
            cards["TTN_734e2"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2)),
                DeathrattleTask = LeaperDeathrattle()
            });
        }

        private static CardDef SparkbotEnchant(string tokenId)
        {
            string suffix = tokenId.Substring("TTN_719t".Length);
            IEffect effect = suffix switch
            {
                "" => new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1),
                "1" => Effects.TauntEff,
                "2" => Effects.Rush,
                "3" => Effects.Windfury,
                "4" => new Effect(GameTag.POISONOUS, EffectOperator.SET, 1),
                "5" => Effects.CantBeTargetedBySpellsAndHeroPowers,
                "6" => new Effect(GameTag.REBORN, EffectOperator.SET, 1),
                "7" => Effects.Lifesteal,
                _ => throw new ArgumentOutOfRangeException(nameof(tokenId), tokenId, null)
            };
            return new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0), effect)
                {
                    UseScriptTag = true
                }
            });
        }

        private static ISimpleTask AddSparkbots(int count, string[] pool)
            => new CustomTask((g, c, s, t, st) =>
            {
                for (int i = 0; i < count; i++)
                {
                    string id = pool[g.Random.Next(pool.Length)];
                    g.OnRandomHappened(pool.Length > 1);
                    Generic.DrawCard(c, Cards.FromId(id));
                }
            });

        private static ISimpleTask LeaperDeathrattle()
            => new CustomTask((g, c, s, t, st) =>
            {
                Minion[] pool = c.BoardZone
                    .Where(m => m != s && m.IsRace(Race.MECHANICAL) && !m.Untouchable)
                    .ToArray();
                if (pool.Length == 0) return;
                Minion target = pool[g.Random.Next(pool.Length)];
                g.OnRandomHappened(pool.Length > 1);
                if (s is IPlayable source)
                    Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_734e2"), source, target);
            });

        private static void AddOutcast(IDictionary<string, CardDef> cards)
        {
            cards["DINO_136"] = Effect(new CustomTask((g, c, s, t, st) =>
            {
                bool outcast = s is Playable played && played.WasOutcast;
                for (int i = 0; i < 3 && !c.BoardZone.IsFull; i++)
                {
                    Minion raptor = Entity.FromCard(c, Cards.FromId("DINO_136t")) as Minion;
                    if (raptor == null) continue;
                    Generic.SummonBlock.Invoke(g, raptor, -1, (IEntity)s);
                    if (outcast)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("DINO_136e"), (IPlayable)s, raptor);
                }
            }));
            cards["DINO_136t"] = new CardDef();
            cards["DINO_136e"] = new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.SET, 1))
                {
                    IsOneTurnEffect = true
                }
            });

            cards["RLK_207"] = Effect(new CustomTask((g, c, s, t, st) =>
            {
                if (s is Playable played && played.WasOutcast)
                    ArmNextOutcastDiscount(c);
            }));

            cards["GDB_116"] = Effect(ConditionalOutcast(ShuffleHand()),
                Spellburst(ShuffleHand()));
            cards["SCH_603"] = Effect(ConditionalOutcast(ChooseOpponentHandCard()));
        }

        private static ISimpleTask ConditionalOutcast(ISimpleTask task)
            => ComplexTask.Create(
                new ConditionTask(EntityType.SOURCE, SelfCondition.IsOutcast),
                new FlagTask(true, task));

        // Root's PlayCard path consumes this controller-scoped pending effect
        // before evaluating the next Outcast card.  Keeping the pending bit on
        // the controller lets it survive silence, death, and hand reordering of
        // the RLK_207 source minion.
        public static void ArmNextOutcastDiscount(Controller controller)
        {
            if (controller != null) controller[OutcastDiscountTag] = 1;
        }

        public static bool ConsumeNextOutcastDiscount(Controller controller)
        {
            if (controller == null || controller[OutcastDiscountTag] <= 0)
                return false;
            controller[OutcastDiscountTag] = 0;
            return true;
        }

        private static ISimpleTask ShuffleHand()
            => new CustomTask((g, c, s, t, st) =>
            {
                IPlayable[] hand = c.HandZone.GetAll().ToArray();
                for (int i = hand.Length - 1; i > 0; i--)
                {
                    int j = g.Random.Next(i + 1);
                    if (i != j) c.HandZone.Swap(hand[i], hand[j]);
                }
                g.OnRandomHappened(hand.Length > 1);
            });

        private static ISimpleTask ChooseOpponentHandCard()
            => new CustomTask((g, c, s, t, st) =>
            {
                IPlayable[] allHand = c.Opponent.HandZone.GetAll().ToArray();
                IPlayable[] hand = allHand.Length <= 3
                    ? allHand
                    : allHand.OrderBy(_ => g.Random.Next()).Take(3).ToArray();
                if (hand.Length == 0) return;
                g.OnRandomHappened(allHand.Length > 3);
                var choice = new Choice(c)
                {
                    ChoiceType = ChoiceType.GENERAL,
                    // STACK has no zone side effect.  The public ChooseTask.Pick
                    // path invokes the after-task below for the selected opponent
                    // hand entity.
                    ChoiceAction = ChoiceAction.STACK,
                    Choices = hand.Select(card => card.Id).ToList(),
                    SourceId = s.Id,
                    AfterChooseTask = new CustomTask((choiceGame, choiceController,
                        source, target, stack) =>
                    {
                        if (!(target is IPlayable selected) || selected.Zone == null)
                            return;
                        Controller owner = selected.Controller;
                        if (selected.Zone != owner.HandZone) return;
                        owner.HandZone.Remove(selected);
                        Generic.ShuffleIntoDeck.Invoke(owner, source, selected);
                    })
                };
                c.Choice = choice;
            });

        private static void AddSpellburst(IDictionary<string, CardDef> cards)
        {
            cards["GDB_127"] = new CardDef(new Power
            {
                Trigger = KaraSpellburst()
            });

            cards["GDB_143"] = Effect(null, Spellburst(GrantShaffarBeacon()));
            cards["GDB_143e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3)),
                Trigger = ShaffarBeaconTrigger()
            });

            cards["GDB_463"] = Effect(null, Spellburst(DrawMatching(c => c.Card.IsRace(Race.DRAENEI))));
            cards["GDB_728"] = Effect(DrawMatching(IsLibram),
                Spellburst(DrawMatching(IsLibram)));

            cards["GDB_843"] = new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
                    p => p.Controller[(GameTag)90023] == p.Game.Turn ? 2 : 0),
                Trigger = Spellburst(new CustomTask((g, c, s, t, st) =>
                    Effects.Immune.ApplyTo(c.Hero, true)))
            });

            cards["SCH_141"] = Effect(null, Spellburst(CastRandomDeckSpell()));

            cards["SCH_238"] = new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, st) =>
                {
                    if (s is Weapon weapon)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("SCH_238e"), weapon, weapon);
                }))
            });

            cards["SCH_238e"] = new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.TAG_SCRIPT_DATA_NUM_1, EffectOperator.ADD, 1))
                {
                    IsOneTurnEffect = true
                }
            });

            cards["SCH_523"] = Effect(null, Spellburst(SummonStudentFromSpellCost()));
            cards["SCH_523t"] = new CardDef();
        }

        private static ISimpleTask StealHealth(int amount)
            => new CustomTask((g, c, s, t, st) =>
            {
                ICharacter[] targets = c.Opponent.BoardZone.Cast<ICharacter>()
                    .Concat(new[] { c.Opponent.Hero })
                    .Where(ch => !ch.IsDead && !(ch is Minion m && m.Untouchable))
                    .ToArray();
                if (targets.Length == 0) return;
                ICharacter target = targets[g.Random.Next(targets.Length)];
                g.OnRandomHappened(targets.Length > 1);
                // Steal Health changes the target's maximum/current health. It
                // does not deal damage: armour and Divine Shield are ignored,
                // and the transfer must not create Lifesteal/OnDamage events.
                if (target is Character enemy)
                {
                    enemy.BaseHealth = Math.Max(0, enemy.BaseHealth - amount);
                    if (enemy.Health <= 0)
                        enemy.ToBeDestroyed = true;
                }
                if (s is Minion owner)
                    owner.BaseHealth += amount;
            });

        private static bool IsLibram(IPlayable card)
            => card != null && new[]
            {
                "BT_011", "BT_024", "BT_025", "GDB_137", "GDB_138", "GDB_139", "YOP_011"
            }.Contains(card.Card.Id);

        private static ISimpleTask GrantShaffarBeacon()
            => new CustomTask((g, c, s, t, st) =>
            {
                if (!(s is IPlayable source)) return;
                Minion target = c.HandZone.OfType<Minion>()
                    .FirstOrDefault(m => !(m.AppliedEnchantments?.Any(e => e.Card.Id == "GDB_143e") ?? false));
                if (target == null) return;
                Generic.AddEnchantmentBlock(g, Cards.FromId("GDB_143e"), source, target);
                target[GameTag.SPELLBURST] = 1;
            });

        private static Trigger ShaffarBeaconTrigger()
            => new Trigger(TriggerType.CAST_SPELL)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                // A beacon is attached while its minion is still in hand.
                // Keep the trigger subscribed until that minion is played;
                // a spell cast while it is held must not consume the beacon.
                RemoveAfterTriggered = false,
                SingleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Enchantment beacon) || !(beacon.Target is Minion owner)) return;
                    if (owner.Zone?.Type != Zone.PLAY || owner[GameTag.SPELLBURST] <= 0) return;
                    Minion target = c.HandZone.OfType<Minion>()
                        .FirstOrDefault(m => !(m.AppliedEnchantments?.Any(e => e.Card.Id == "GDB_143e") ?? false));
                    if (target != null)
                    {
                        Generic.AddEnchantmentBlock(g, Cards.FromId("GDB_143e"), beacon, target);
                        target[GameTag.SPELLBURST] = 1;
                    }
                    owner[GameTag.SPELLBURST] = 0;
                    beacon.ActivatedTrigger?.Remove();
                })
            };

        private static Trigger KaraSpellburst()
            => new Trigger(TriggerType.CAST_SPELL)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                RemoveAfterTriggered = false,
                SingleTask = ComplexTask.Create(
                    StealHealth(2),
                    new CustomTask((g, c, s, t, st) =>
                    {
                        IPlayable spell = g.CurrentEventData?.EventSource as IPlayable;
                        // Shadow spells explicitly leave K'ara's Spellburst in
                        // place; every other friendly spell consumes it once.
                        if (spell?.Card[GameTag.SPELL_SCHOOL] == 6) return;
                        if (s is IPlayable source)
                        {
                            source[GameTag.SPELLBURST] = 0;
                            source.ActivatedTrigger?.Remove();
                        }
                    }))
            };

        private static ISimpleTask DrawMatching(Func<IPlayable, bool> predicate)
            => new CustomTask((g, c, s, t, st) =>
            {
                IPlayable[] eligible = c.DeckZone.Where(predicate).ToArray();
                if (eligible.Length == 0) return;
                IPlayable selected = eligible[g.Random.Next(eligible.Length)];
                g.OnRandomHappened(eligible.Length > 1);
                Generic.Draw(c, selected);
            });

        private static ISimpleTask CastRandomDeckSpell()
            => new CustomTask((g, c, s, t, st) =>
            {
                // A secret, quest or sidequest the secret zone would refuse (full, second quest, duplicate sidequest) can't be cast.
                Spell[] spells = c.DeckZone.OfType<Spell>().Where(c.SecretZone.CanAdd).ToArray();
                if (spells.Length == 0) return;
                Spell spell = spells[g.Random.Next(spells.Length)];
                g.OnRandomHappened(spells.Length > 1);
                c.DeckZone.Remove(spell);
                ICharacter target = null;
                if (s is ICharacter self && spell.Card.TargetingType != TargetingType.None &&
                    spell.TargetingRequirements(self))
                {
                    target = self;
                    spell.CardTarget = self.Id;
                }
                else
                    target = spell.GetRandomValidTarget();
                if (spell.Card.MustHaveTargetToPlay && target == null)
                {
                    c.DeckZone.Add(spell);
                    return;
                }
                Generic.CastSpell.Invoke(c, g, spell, target, 0);
            });

        private static ISimpleTask SummonStudentFromSpellCost()
            => new CustomTask((g, c, s, t, st) =>
            {
                int cost = g.CurrentEventData?.EventSource is Playable played
                    ? played.PlayedCost
                    : g.CurrentEventData?.EventSource?.Cost ?? 0;
                if (c.BoardZone.IsFull) return;
                Minion student = Entity.FromCard(c, Cards.FromId("SCH_523t")) as Minion;
                if (student == null) return;
                Generic.SummonBlock.Invoke(g, student, -1, (IEntity)s);
                student.AttackDamage = cost;
                // Setting Health also marks a zero-cost student for death
                // processing; changing BaseHealth alone leaves a 0/0 body
                // outside Game.DeadMinions.
                student.Health = cost;
                student.HasTaunt = true;
            });

        private static void AddAsteroids(IDictionary<string, CardDef> cards)
        {
            cards["GDB_430"] = new CardDef(new Power
            {
                // Casts-When-Drawn cards execute through TopdeckTask.  Keep a
                // normal PowerTask as a safe direct-play fallback for fixtures.
                TopdeckTask = AsteroidTopdeck(),
                PowerTask = AsteroidDamage()
            });

            cards["GDB_434"] = Effect(new CustomTask((g, c, s, t, st) =>
            {
                c[AsteroidBonusTag]++;
            }), Spellburst(new CustomTask((g, c, s, t, st) =>
            {
                for (int i = 0; i < 3 && !c.DeckZone.IsFull; i++)
                {
                    IPlayable asteroid = Entity.FromCard(c, Cards.FromId("GDB_430"));
                    Generic.ShuffleIntoDeck.Invoke(c, (IEntity)s, asteroid);
                }
            })));
        }

        public static int AsteroidDamageBonus(Controller controller)
            => controller?[AsteroidBonusTag] ?? 0;

        private static ISimpleTask AsteroidTopdeck()
            => ComplexTask.Create(AsteroidDamage(), new DrawTask());

        private static ISimpleTask AsteroidDamage()
            => new CustomTask((g, c, s, t, st) =>
            {
                int bonus = c[AsteroidBonusTag];
                DamageRandomCharacters(g, c, (IPlayable)s, 2 + bonus, 1);
            });

        private static void AddShudderblock(IDictionary<string, CardDef> cards)
        {
            cards["TOY_501"] = Effect(new CustomTask((g, c, s, t, st) =>
                c[ShudderblockPendingTag] = 1));
            cards["TOY_501t"] = Effect(new CustomTask((g, c, s, t, st) =>
                c[ShudderblockPendingTag] = 1));
            cards["TOY_501e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(0))
            });
        }

        public static bool ConsumeShudderblock(Controller controller)
        {
            if (controller == null || controller[ShudderblockPendingTag] <= 0)
                return false;
            controller[ShudderblockPendingTag] = 0;
            return true;
        }

        private static ISimpleTask SummonDeadDemons(int count)
            => new CustomTask((g, c, s, t, st) =>
            {
                IPlayable[] dead = c.GraveyardZone
                    .Where(p => p is Minion m && m.IsDead && p.Card.IsRace(Race.DEMON))
                    .OrderBy(_ => g.Random.Next())
                    .Take(count)
                    .ToArray();
                foreach (IPlayable source in dead)
                {
                    if (c.BoardZone.IsFull) break;
                    Generic.Copy(c, (IPlayable)s, source, Zone.PLAY);
                }
            });

        private static ISimpleTask DestroyRandomEnemyMinions(int count)
            => new CustomTask((g, c, s, t, st) =>
            {
                for (int i = 0; i < count; i++)
                {
                    Minion[] targets = c.Opponent.BoardZone
                        .Where(m => !m.IsDead && !m.Untouchable)
                        .ToArray();
                    if (targets.Length == 0) break;
                    Minion selected = targets[g.Random.Next(targets.Length)];
                    g.OnRandomHappened(targets.Length > 1);
                    selected.Destroy();
                    g.DeathProcessingAndAuraUpdate();
                }
            });

        private static void DamageRandomCharacters(Game g, Controller c, IPlayable source, int amount, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ICharacter[] targets = c.Opponent.BoardZone.Cast<ICharacter>()
                    .Concat(new[] { c.Opponent.Hero })
                    .Where(ch => !ch.IsDead && !(ch is Minion m && m.Untouchable))
                    .ToArray();
                if (targets.Length == 0) return;
                ICharacter target = targets[g.Random.Next(targets.Length)];
                g.OnRandomHappened(targets.Length > 1);
                Generic.DamageCharFunc.Invoke(source, target, amount, source is Spell);
            }
        }

        private sealed class ReturnSelectedMinionToDeckTask : SimpleTask
        {
            public override TaskState Process(in Game game, in Controller controller,
                in IEntity source, in IPlayable target, in TaskStack stack = null)
            {
                if (!(target is Minion minion) || minion.Zone?.Type != Zone.PLAY)
                    return TaskState.COMPLETE;
                Controller owner = minion.Controller;
                owner.BoardZone.Remove(minion);
                Generic.ShuffleIntoDeck.Invoke(owner, source, minion);
                return TaskState.COMPLETE;
            }
        }
    }
}
