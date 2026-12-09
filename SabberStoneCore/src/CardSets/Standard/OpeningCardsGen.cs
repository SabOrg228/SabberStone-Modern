// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Combat = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class OpeningCardsGen
    {
        private const GameTag HeroDamageTurn = (GameTag)123001;
        private const GameTag HeroDamage = (GameTag)123002;

        internal static void RecordEnemyHeroDamage(Hero target, IPlayable source, int damage)
        {
            Controller player = source?.Controller;
            if (damage <= 0 || player?.Opponent != target.Controller)
                return;

            int turn = target.Game.Turn;
            if (player[HeroDamageTurn] != turn)
            {
                player[HeroDamageTurn] = turn;
                player[HeroDamage] = 0;
            }
            player[HeroDamage] += damage;
        }

        internal static int SpendRemainingMana(Controller player, IPlayable source)
        {
            int mana = Math.Max(0, player.RemainingMana);
            int temporary = Math.Min(player.TemporaryMana, mana);
            player.TemporaryMana -= temporary;
            player.UsedMana += mana - temporary;
            player.TotalManaSpentThisGame += mana;
            Generic.NotifyManaSpent(player, source, mana);
            return mana;
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["NX2_028"] = cards["CORE_NX2_028"];
            cards["NX2_032"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, player, source, target, stack) =>
                {
                    int mana = SpendRemainingMana(player, (IPlayable)source);
                    for (int i = 0; i < mana && !player.BoardZone.IsFull; i++)
                        Combat.Summon(game, player, source, Cards.FromId("NX2_032t"));
                })
            });

            cards["NX2_044"] = TomeTranslatorCardsGen.Suspicious(card => card.Cost == 1);
            cards["ONY_002"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = new CustomTask((game, player, source, target, stack) =>
                    {
                        if (player.RemainingMana > 0)
                            CardEffects.Enchant(game, source, source, "ONY_002e");
                    })
                }
            });
            cards["ONY_002e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

            cards["ONY_008"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    do
                    {
                        if (Generic.Draw(player) == null)
                            break;
                    } while (player.HandZone.Count < 3);
                })
            });

            cards["ONY_018"] = new CardDef(new[] { "ONY_018t", "ONY_018t2" }, new Power());
            cards["ONY_018t2"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }
            }, new Power { PowerTask = new DamageTask(4, EntityType.TARGET) });

            cards["ONY_019"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    Card[] offers = EmeraldDreamMechanics.DiscoverChoices(game, player, card => card.ChooseOne);
                    if (offers.Length > 0)
                        Generic.CreateChoiceCards.Invoke(player, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
                            new AddEnchantmentTask("ONY_019e", EntityType.TARGET));
                })
            });
            cards["ONY_019e"] = new CardDef(new Power
            {
                Enchant = new Enchant(GameTag.CHOOSE_BOTH, EffectOperator.SET, 1)
            });

            cards["ONY_020"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, player, source, target, stack) =>
                    {
                        if (game.CurrentEventData?.EventTarget == source)
                            CardEffects.Enchant(game, source, source, "ONY_020e");
                    })
                }
            });
            cards["ONY_020e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });

            cards["ONY_023"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("ONY_023e", EntityType.HERO) });
            cards["ONY_023e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(10), new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.ADD, 1))
                {
                    IsOneTurnEffect = true
                }
            });

            cards["ONY_024"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_ENEMY_TARGET, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    if (target is Minion enemy && player.Hero.Armor > 0)
                        Combat.Hit(source, enemy, player.Hero.Armor, false);
                })
            });

            var activateDeathrattle = new ActivateDeathrattleTask(EntityType.TARGET);
            cards["ONY_031"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    var drawn = new List<IPlayable>(5);
                    for (int i = 0; i < 5; i++)
                    {
                        IPlayable card = Generic.Draw(player);
                        if (card != null)
                            drawn.Add(card);
                    }
                    foreach (IPlayable card in drawn)
                        activateDeathrattle.Process(game, player, source, card, stack);
                })
            });

            cards["ONY_033"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    foreach (Minion enemy in Combat.EnemyMinions(player))
                    {
                        if (!Combat.Alive(enemy) || enemy.Zone != player.Opponent.BoardZone)
                            continue;
                        Minion imp = Combat.Summon(game, player, source, Cards.FromId("AV_316t"));
                        if (imp != null && Combat.Alive(imp) && Combat.Alive(enemy) && enemy.Zone == player.Opponent.BoardZone &&
                            Generic.AttackBlock.Invoke(player, imp, enemy, true, false))
                            player.NumOptionsPlayedThisTurn--;
                    }
                })
            });

            cards["REV_002"] = TomeTranslatorCardsGen.Suspicious(card => card.Type == CardType.MINION && card.Rarity == Rarity.LEGENDARY);
            cards["REV_016"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, player, source, target, stack) =>
                    {
                        if (player[HeroDamageTurn] == game.Turn && player[HeroDamage] >= 3)
                            Generic.Draw(player);
                    })
                }
            });

            cards["REV_020"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    if (player.BoardZone.IsFull)
                        return;
                    Minion pick = CardEffects.RandomOf(game, player.DeckZone.OfType<Minion>()
                        .Where(minion => minion.Cost <= player.RemainingMana).ToArray());
                    if (pick != null)
                        Generic.SummonBlock.Invoke(game, (Minion)player.DeckZone.Remove(pick), -1, source);
                })
            });

            cards["REV_022"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                    OfferClue(game, player, source, 0, Array.Empty<Card>()))
            });

            cards["REV_240"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    foreach (IPlayable original in player.HandZone.GetAll())
                    {
                        IPlayable copy = Generic.Copy(player, source, original, Zone.DECK);
                        CardEffects.Enchant(game, source, copy, "REV_240e");
                    }
                    new DiscardTask(EntityType.HAND).Process(game, player, source, null, stack);
                })
            });
            cards["REV_240e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

            cards["REV_250"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, player, source, target, stack) =>
                    {
                        if (!(game.CurrentEventData?.EventTarget is Minion minion) ||
                            minion.Zone != player.BoardZone || minion.Untouchable || !Combat.Alive(minion))
                            return;

                        int attack = minion.AttackDamage;
                        int health = minion.Health;
                        if (attack < health)
                            CardEffects.Enchant(game, source, minion, "REV_250e1", health);
                        else if (health < attack)
                        {
                            minion.Damage = 0;
                            CardEffects.Enchant(game, source, minion, "REV_250e2", attack);
                        }
                    })
                }
            });
            cards["REV_250e1"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetAttack(0)) { UseScriptTag = true }
            });
            cards["REV_250e2"] = new CardDef(new Power { Enchant = Enchants.Enchants.SetHealthScriptTag });

            cards["REV_334"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    var summoned = new List<Minion>(3);
                    for (int i = 0; i < 3 && !player.BoardZone.IsFull; i++)
                    {
                        Minion jailer = Combat.Summon(game, player, source, Cards.FromId("REV_334t"));
                        if (jailer != null)
                            summoned.Add(jailer);
                    }
                    if (player.Hero.Health <= 20)
                        foreach (Minion jailer in summoned)
                            if (jailer.Zone == player.BoardZone)
                                CardEffects.Enchant(game, source, jailer, "REV_334e");
                })
            });
            cards["REV_334e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

            cards["REV_337"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    CardEffects.Enchant(game, source, player, "REV_337e2");
                    game.AuraUpdate();
                    foreach (Minion attacker in CardEffects.Row(player).ToArray())
                    {
                        if (!Combat.Alive(attacker) || attacker.Untouchable || attacker.Zone != player.BoardZone)
                            continue;
                        Minion defender = CardEffects.RandomOf(game, Combat.EnemyMinions(player));
                        if (defender == null)
                            break;
                        if (Generic.AttackBlock.Invoke(player, attacker, defender, true, false))
                            player.NumOptionsPlayedThisTurn--;
                    }
                })
            });
            cards["REV_337e"] = cards["NEW1_036e"];
            cards["REV_337e2"] = new CardDef(new Power { Aura = new Aura(AuraType.BOARD, "REV_337e") });

            cards["REV_338"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, player, source, target, stack) =>
                {
                    foreach (Minion minion in player.HandZone.OfType<Minion>().ToArray())
                        if (minion.Card.Type == CardType.MINION)
                            CardEffects.Enchant(game, source, minion, "REV_338e");
                })
            });
            cards["REV_338e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });

            cards["REV_351"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 },
                { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
            }, new Power { PowerTask = new AddEnchantmentTask("REV_351e", EntityType.TARGET) });
            cards["REV_351e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
        }

        private static void OfferClue(Game game, Controller player, IEntity source, int clue, Card[] solved)
        {
            Controller opponent = player.Opponent;
            while (clue < 3)
            {
                IEnumerable<Card> zone = clue switch
                {
                    0 => opponent.OpeningHand.Select(entry => entry.Card),
                    1 => opponent.HandZone.Select(card => card.Card),
                    _ => opponent.DeckZone.Select(card => card.Card)
                };
                Card[] answers = zone.Distinct().ToArray();
                Card answer = CardEffects.RandomOf(game, answers);
                if (answer == null)
                {
                    clue++;
                    continue;
                }

                var decoys = opponent.DeckCards.Concat(opponent.HandZone.Select(card => card.Card))
                    .Concat(opponent.DeckZone.Select(card => card.Card))
                    .Concat(opponent.PlayHistory.Select(entry => entry.SourceCard))
                    .Where(card => card != null && !answers.Contains(card)).Distinct().ToList();
                var offers = new List<Card> { answer };
                while (offers.Count < 3)
                {
                    if (decoys.Count == 0)
                        decoys.AddRange(GoldwingMinionsCardsGen.FormatPool(game).Where(card =>
                            Cards.IsClassOrNeutral(card, opponent.HeroClass) && !answers.Contains(card) && !offers.Contains(card)));
                    Card decoy = CardEffects.RandomOf(game, decoys);
                    if (decoy == null)
                        break;
                    decoys.Remove(decoy);
                    offers.Add(decoy);
                }
                game.OnRandomHappened(true);
                for (int i = offers.Count - 1; i > 0; i--)
                {
                    int j = game.Random.Next(i + 1);
                    (offers[i], offers[j]) = (offers[j], offers[i]);
                }

                int nextClue = clue + 1;
                Generic.CreateChoiceCards.Invoke(player, source, null, ChoiceType.GENERAL, ChoiceAction.KEEP, offers.ToArray(),
                    new CustomTask((g, c, s, t, st) =>
                    {
                        if (t.Card == answer)
                            OfferClue(g, c, s, nextClue, solved.Append(answer).ToArray());
                    }));
                return;
            }

            foreach (Card card in solved)
                Combat.AddToHand(player, source, card);
        }
    }
}
