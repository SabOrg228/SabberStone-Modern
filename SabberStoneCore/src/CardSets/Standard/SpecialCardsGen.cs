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
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class SpecialCardsGen
    {
        private const GameTag CurseCount = (GameTag)90741;
        private const GameTag CurseGiver = (GameTag)90742;
        private const GameTag CurseDamage = GameTag.TAG_SCRIPT_DATA_NUM_1;
        private const GameTag CurseTurns = GameTag.TAG_SCRIPT_DATA_NUM_2;
        private const int Fire = 2;
        private const int Frost = 3;
        private const int Nature = 4;
        private static readonly string[] ForkForms = { "JAM_015t", "JAM_015t2", "JAM_015t3", "JAM_015t4" };

        private static bool Active(Minion minion) => !minion.IsSilenced && !minion.Untouchable && !minion.IsDead;

        private static bool AnotherDragon(Minion dragon) => dragon.Controller.BoardZone
            .Any(minion => minion != dragon && !minion.IsDead && !minion.Untouchable && minion.IsRace(Race.DRAGON));

        internal static bool HasAzshara(Controller controller) =>
            controller.BoardZone.Any(minion => minion.Card.Id == "CATA_151" && Active(minion));

        internal static bool RhyssaDoubles(Controller controller) =>
            controller.BoardZone.Any(minion => minion.Card.Id == "DAL_573" && Active(minion));

        internal static int FireSpellDamage(Spell spell) => spell.Card[GameTag.SPELL_SCHOOL] == Fire
            ? 2 * spell.Controller.BoardZone.Count(minion => minion.Card.Id == "TSC_635" && Active(minion)) : 0;

        internal static int SindragosaDiscount(IPlayable card) => card is Spell && card.Card[GameTag.SPELL_SCHOOL] == 1
            ? 2 * card.Controller.BoardZone.Count(minion => minion.Card.Id == "TIME_852" && Active(minion) && AnotherDragon(minion)) : 0;

        internal static bool MalygosDoubles(Controller controller, Spell spell) => spell.Card[GameTag.SPELL_SCHOOL] == 1 &&
            controller.BoardZone.Any(minion => minion.Card.Id == "TIME_852t1" && Active(minion) && AnotherDragon(minion));

        internal static void RemixOnAdd(IPlayable source)
        {
            if (source.Card.Id == "JAM_015")
                Remix(source, ForkForms);
        }

        internal static void Remix(IPlayable source, string[] forms)
        {
            int previous = Array.IndexOf(forms, source.Card.Id);
            int next = source.Game.Random.Next(previous < 0 ? forms.Length : forms.Length - 1);
            if (previous >= 0 && next >= previous)
                next++;
            source.Game.OnRandomHappened(true);
            Generic.ChangeEntityBlock(source.Controller, source, Cards.FromId(forms[next]), false);
        }

        private static void Guess(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
        {
            Controller opponent = controller.Opponent;
            IPlayable[] hand = opponent.HandZone.ToArray();
            if (hand.Length == 0)
                return;
            var handNames = new HashSet<string>(hand.Select(card => card.Card.Name));
            Card[] decoys = opponent.DeckZone.Select(card => card.Card).Where(card => !handNames.Contains(card.Name)).ToArray();
            if (decoys.Select(card => card.Name).Distinct().Count() < 2)
                decoys = opponent.DeckCards.Where(card => !handNames.Contains(card.Name)).ToArray();
            IPlayable actual = hand[game.Random.Next(hand.Length)];
            int actualId = actual.Id;
            Card actualCard = actual.Card;
            Card[] offers = DiscoverTask.GetChoices(new[] { decoys }, 2, game.Random);
            var mixed = offers.ToList();
            mixed.Insert(game.Random.Next(mixed.Count + 1), actualCard);
            game.OnRandomHappened(true);
            Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, mixed.ToArray(),
                new CustomTask((g, c, s, picked, st) =>
                {
                    if (picked?.Card == actualCard && !c.HandZone.IsFull &&
                        g.IdEntityDic.TryGetValue(actualId, out IPlayable original))
                        Generic.Copy(c, s, original, Zone.HAND);
                }));
        }

        internal static void GiveCurse(Game game, Controller giver, IEntity source, IPlayable target, TaskStack stack)
        {
            int damage = ++giver[CurseCount];
            IPlayable curse = Entity.FromCard(giver.Opponent, Cards.FromId("TSC_955t"), new EntityData
            {
                { CurseDamage, damage },
                { CurseTurns, 2 },
                { CurseGiver, giver.PlayerId }
            }, creator: source);
            Generic.AddHandPhase(giver.Opponent, curse);
        }

        private static void TickCurse(Game game, Controller holder, IEntity source, IPlayable target, TaskStack stack)
        {
            if (source is not Spell curse || curse.Zone != holder.HandZone)
                return;
            int amount = Generic.DamageCharFunc.Invoke(curse, holder.Hero, curse[CurseDamage], false);
            Controller giver = game.Player1.PlayerId == curse[CurseGiver] ? game.Player1 : game.Player2;
            Minion zaqul = giver.BoardZone.FirstOrDefault(minion => minion.Card.Id == "TSC_959" && Active(minion));
            if (amount > 0 && zaqul != null)
                giver.Hero.TakeHeal(zaqul, amount);
            if (--curse[CurseTurns] <= 0 && curse.Zone == holder.HandZone)
                holder.GraveyardZone.Add(holder.HandZone.Remove(curse));
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["AV_293"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.HONORABLE_KILL)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = new SummonTask("AV_293t")
                }
            });
            cards["AV_293t"] = new CardDef();
            cards["CATA_151"] = new CardDef();
            cards["CATA_151t"] = new CardDef();
            cards["CATA_151t1"] = new CardDef();
            cards["DAL_573"] = new CardDef();
            cards["DRG_306"] = new CardDef(new Power { PowerTask = new CustomTask(Guess) });

            var remix = new Trigger(TriggerType.TURN_START)
            {
                TriggerActivation = TriggerActivation.HAND,
                TriggerSource = TriggerSource.FRIENDLY,
                SingleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (s is IPlayable card && card.Zone == c.HandZone)
                        Remix(card, ForkForms);
                })
            };
            cards["JAM_015"] = new CardDef(new Power { Trigger = remix });
            cards["JAM_015t"] = new CardDef(new Power
            {
                Trigger = remix,
                PowerTask = new AddEnchantmentTask("JAM_015e", EntityType.SOURCE)
            });
            cards["JAM_015e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.ATK, EffectOperator.ADD, 2)) });
            cards["JAM_015t2"] = new CardDef(new Power { Trigger = remix, PowerTask = new ArmorTask(5) });
            cards["JAM_015t3"] = new CardDef(new Power { Trigger = remix });
            cards["JAM_015t4"] = new CardDef(new Power
            {
                Trigger = remix,
                PowerTask = Pools.Discover(card => card.Type == CardType.MINION && card.Taunt)
            });

            cards["TIME_852"] = new CardDef();
            cards["TIME_852t1"] = new CardDef();
            cards["TIME_852t3"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Card[] dragons = controller.MinionCardsThatDied.Where(card => card.IsRace(Race.DRAGON)).ToArray();
                    foreach (Card dragon in dragons)
                    {
                        if (controller.BoardZone.IsFull)
                            break;
                        Pools.Summon(game, controller, source, dragon);
                    }
                })
            });

            cards["TSC_635"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = new SelfCondition(card => card is Spell && card.Card[GameTag.SPELL_SCHOOL] == Nature)
                },
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(card => card is Spell && card.Card[GameTag.SPELL_SCHOOL] == Frost),
                    SingleTask = new ArmorTask(3)
                }
            });

            cards["TSC_959"] = new CardDef(new Power { PowerTask = new CustomTask(GiveCurse) });
            cards["TSC_955t"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask(TickCurse)
                }
            });
        }
    }
}
