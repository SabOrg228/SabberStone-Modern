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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class DarkmoonFaireCardsGen
    {
        private const GameTag GuessCost = (GameTag)91500;
        private const GameTag SecretTriggers = (GameTag)91501;
        private const GameTag AcrobaticsTurn = (GameTag)91504;
        private const GameTag AcrobaticsPlayed = (GameTag)91505;

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

        private static Dictionary<PlayReq, int> Target(bool minion = false, bool friendly = false,
            bool enemy = false, Race? race = null, bool required = false)
        {
            var requirements = new Dictionary<PlayReq, int>
            {
                { required ? PlayReq.REQ_TARGET_TO_PLAY : PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
            };
            if (minion) requirements[PlayReq.REQ_MINION_TARGET] = 0;
            if (friendly) requirements[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            if (enemy) requirements[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (race.HasValue) requirements[PlayReq.REQ_TARGET_WITH_RACE] = (int)race.Value;
            return requirements;
        }

        internal static void OnSecretRevealed(IEntity sender)
        {
            if (sender is IPlayable secret && secret.Controller != null && secret.Card.IsSecret)
                secret.Controller[SecretTriggers]++;
        }

        private static void CompleteAcrobatics(Enchantment marker, IPlayable source)
        {
            if (source == null || marker[AcrobaticsTurn] != marker.Game.Turn) return;
            if (source.Id == marker.ScriptTag1) marker[AcrobaticsPlayed] |= 1;
            if (source.Id == marker.ScriptTag2) marker[AcrobaticsPlayed] |= 2;
            if (marker[AcrobaticsPlayed] != 3) return;
            marker.Remove();
            Generic.Draw(marker.Controller);
            Generic.Draw(marker.Controller);
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["DMF_075"] = Effect((g, c, s, t, st) =>
            {
                IPlayable drawn = Generic.Draw(c);
                if (drawn == null || c.DeckZone.Count == 0)
                    return;

                s[GuessCost] = drawn.Card.Cost;
                Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                    new[] { Cards.FromId("DMF_075a"), Cards.FromId("DMF_075a2") },
                    new CustomTask((g2, c2, s2, picked, st2) =>
                    {
                        if (!(picked is IPlayable choice) || c2.DeckZone.Count == 0)
                            return;
                        bool more = choice.Card.Id == "DMF_075a";
                        bool correct = more
                            ? c2.DeckZone.TopCard.Card.Cost > s2[GuessCost]
                            : c2.DeckZone.TopCard.Card.Cost < s2[GuessCost];
                        if (correct)
                            Generic.Draw(c2, c2.DeckZone.TopCard);
                    }));
            });
            cards["DMF_075a"] = new CardDef();
            cards["DMF_075a2"] = new CardDef();

            cards["DMF_079"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Spell secret = M74.RandomOf(g, c.DeckZone.OfType<Spell>()
                        .Where(p => p.Card.IsSecret && c.SecretZone.CanAdd(p)).ToList());
                    if (secret == null)
                        return;
                    c.DeckZone.Remove(secret);
                    Generic.CastSpell.Invoke(c, g, secret, null, 0);
                })
            });

            cards["DMF_081"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Card card = M69.RandomMinionOfCost(g, 4);
                    if (card != null)
                        Generic.AddHandPhase.Invoke(c.Opponent, Entity.FromCard(c.Opponent, card));
                })
            });

            cards["DMF_085"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        ICharacter[] enemies = M74.Row(c.Opponent).Cast<ICharacter>()
                            .Concat(new[] { c.Opponent.Hero })
                            .Where(character => !character.IsDead &&
                                (!(character is Minion minion) || !minion.Untouchable))
                            .ToArray();
                        if (enemies.Length == 0)
                            return;
                        g.OnRandomHappened(enemies.Length > 1);
                        ICharacter target = enemies[g.Random.Next(enemies.Length)];
                        Generic.DamageCharFunc.Invoke((IPlayable)s, target, 2, false);
                        g.DeathProcessingAndAuraUpdate();
                    }
                })
            });

            cards["DMF_104"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 1 + c.NumElementalsPlayedLastTurn && !c.BoardZone.IsFull; i++)
                    M63.Summon(g, c, s, Cards.FromId("DMF_104t"));
            });
            cards["DMF_104t"] = new CardDef();

            cards["DMF_106"] = Effect((g, c, s, t, st) =>
            {
                if (c.SecretZone.Count > 0 && !c.BoardZone.IsFull)
                    Generic.Copy(c, s, (IPlayable)s, Zone.PLAY);
            });

            cards["DMF_109"] = Effect((g, c, s, t, st) =>
            {
                int count = 1 + c[SecretTriggers];
                for (int i = 0; i < count; i++)
                    Generic.Draw(c);
            });

            cards["DMF_110"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in M74.Row(c).Concat(M74.Row(c.Opponent))
                    .Where(m => !m.Card.IsRace(Race.DEMON)).ToArray())
                    Generic.DamageCharFunc.Invoke((IPlayable)s, minion, 2, false);
                g.DeathProcessingAndAuraUpdate();
            });

            cards["DMF_111"] = new CardDef(Target(minion: true, friendly: true, race: Race.DEMON), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is Minion)
                        M74.Enchant(g, s, t, "DMF_111e");
                })
            });
            cards["DMF_111e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3), Effects.Lifesteal) { IsOneTurnEffect = true }
            });

            cards["DMF_195"] = Effect((g, c, s, t, st) =>
            {
                Card[] choices = M64.DiscoverChoices(g, c, card => card.Type == CardType.SPELL);
                if (choices.Length == 0)
                    return;
                Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
                    new CustomTask((g2, c2, s2, picked, st2) =>
                    {
                        if (picked is IPlayable spell)
                            c2.Hero.TakeHeal((IPlayable)s2, spell.Card.Cost);
                    }));
            });

            cards["DMF_231"] = Effect((g, c, s, t, st) =>
            {
                IPlayable[] remaining = c.HandZone.Where(p => p != s).ToArray();
                if (remaining.Length == 0)
                    return;
                Generic.Copy(c, s, remaining[0], Zone.HAND);
                if (remaining.Length > 1)
                    Generic.Copy(c, s, remaining[remaining.Length - 1], Zone.HAND);
                else
                    Generic.Copy(c, s, remaining[0], Zone.HAND);
            });

            cards["DMF_240"] = Effect((g, c, s, t, st) =>
                Generic.AddEnchantmentBlock(g, Cards.FromId("DMF_240e"), (IPlayable)s, c));
            cards["DMF_240e"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p.Card.Id == "CS2_101t"),
                    SingleTask = new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET)
                }
            });

            cards["DMF_241"] = Effect((g, c, s, t, st) =>
            {
                if (!c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL) && s is Minion minion)
                {
                    minion.IsRush = true;
                    minion.HasLifeSteal = true;
                    minion.HasTaunt = true;
                    minion.HasDivineShield = true;
                }
            });

            cards["DMF_249"] = Effect((g, c, s, t, st) =>
            {
                foreach (Enchantment marker in c.AppliedEnchantments?
                    .Where(e => e.Card.Id == "DMF_249e" && e[AcrobaticsTurn] != g.Turn).ToArray() ?? Array.Empty<Enchantment>())
                    marker.Remove();
                IPlayable first = Generic.Draw(c);
                IPlayable second = Generic.Draw(c);
                if (first != null && second != null)
                {
                    Generic.AddEnchantmentBlock(g, Cards.FromId("DMF_249e"), (IPlayable)s, c, first.Id, second.Id);
                    Enchantment created = c.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "DMF_249e");
                    if (created != null)
                        created[AcrobaticsTurn] = g.Turn;
                }
            });
            cards["DMF_249e"] = new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.AFTER_PLAY_CARD)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = new CustomTask((g, c, s, t, st) => CompleteAcrobatics((Enchantment)s, t))
                    },
                    new Trigger(TriggerType.TURN_END)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = RemoveEnchantmentTask.Task,
                        RemoveAfterTriggered = true
                    })
            });

            cards["DMF_514"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 3 && !c.DeckZone.IsFull; i++)
                        Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, Cards.FromId("DMF_514t")));
                })
            });
            cards["DMF_514t"] = new CardDef(new Power
            {
                TopdeckTask = new SummonTask("DMF_514t2"),
                PowerTask = new SummonTask("DMF_514t2")
            });
            cards["DMF_514t2"] = new CardDef();

            cards["DMF_518"] = new CardDef(Target(minion: true, required: true), new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.DeckZone.Count(M69.DidNotStartInDeck)),
                PowerTask = new DestroyTask(EntityType.TARGET)
            });

            cards["DMF_530"] = Effect((g, c, s, t, st) =>
            {
                Minion target = M74.RandomOf(g, c.HandZone.OfType<Minion>().Where(m => m.HasTaunt).ToList());
                if (target != null)
                    M74.Enchant(g, s, target, "DMF_530e");
            });
            cards["DMF_530e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(5))
            });

            cards["DMF_705"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Minion target = M74.RandomOf(g, M74.Row(c).ToList());
                        if (target != null)
                            M74.Enchant(g, s, target, "DMF_705e");
                    })
                }
            });
            cards["DMF_705e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1))
            });

            cards["DMF_709"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        foreach (IPlayable totem in c.HandZone.Concat(c.DeckZone).Concat(c.BoardZone)
                            .Where(p => p != s && p.Card.IsRace(Race.TOTEM)).ToArray())
                            M74.Enchant(g, s, totem, "DMF_709e");
                    })
                }
            });
            cards["DMF_709e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1))
            });
        }
    }
}
