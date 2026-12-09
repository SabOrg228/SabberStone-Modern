// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Concurrent;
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
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class SpellCardsGen
    {
        private const int ArcaneSchool = 1;
        private const int HolySchool = 5;
        private static readonly ConcurrentDictionary<int, CastRandomSpellTask> SpellsByCost =
            new ConcurrentDictionary<int, CastRandomSpellTask>();

        internal static bool VexallusDoubles(Controller controller, Spell spell) =>
            spell.Card[GameTag.SPELL_SCHOOL] == ArcaneSchool &&
            controller.BoardZone.GetAll().Any(minion => minion.Card.Id == "RLK_541" && !minion.IsSilenced);

        private static Trigger Spellburst(ISimpleTask effect) => new Trigger(TriggerType.AFTER_CAST)
        {
            TriggerSource = TriggerSource.FRIENDLY,
            RemoveAfterTriggered = true,
            SingleTask = ComplexTask.Create(
                new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE), effect)
        };

        private static int SpellCost(IPlayable spell) =>
            spell is Playable playable ? playable.PlayedCost : spell.Cost;

        private static Trigger AfterHeroAttack(ISimpleTask task) => new Trigger(TriggerType.AFTER_ATTACK)
        {
            TriggerSource = TriggerSource.HERO,
            SingleTask = task
        };

        private static void Thrusters(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
        {
            Minion host = source as Minion ?? (source as Enchantment)?.Target as Minion;
            if (host == null || host.Zone != controller.BoardZone || host.Untouchable)
                return;
            Minion[] enemies = controller.Opponent.BoardZone.GetAll();
            int count = Math.Min(enemies.Length, 2);
            game.OnRandomHappened(enemies.Length > count);
            for (int i = 0; i < count; i++)
            {
                int selected = game.Random.Next(i, enemies.Length);
                (enemies[i], enemies[selected]) = (enemies[selected], enemies[i]);
                Generic.DamageCharFunc.Invoke(host, enemies[i], host.AttackDamage, false);
            }
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["BAR_307"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int hits = controller.HandZone.Count(card => card is Spell);
                    var enemies = controller.Opponent.BoardZone.GetAll();
                    for (int i = 0; i < hits; i++)
                    {
                        Minion[] living = enemies.Where(minion => !minion.ToBeDestroyed && minion.Health > 0).ToArray();
                        if (living.Length == 0)
                            break;
                        game.OnRandomHappened(living.Length > 1);
                        Generic.DamageCharFunc.Invoke((IPlayable)source, living[game.Random.Next(living.Length)], 1, false);
                    }
                })
            });

            cards["BAR_844"] = new CardDef(new Power
            {
                Trigger = AfterHeroAttack(new CustomTask((game, controller, source, target, stack) =>
                {
                    if (game.CurrentEventData?.EventTarget is Minion defender && defender.Health <= 0)
                        Generic.Draw(controller);
                }))
            });

            cards["FIR_955"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.HERO,
                    OwnerCondition = (owner, damaged) => owner.Controller == owner.Game.CurrentPlayer,
                    SingleTask = ComplexTask.Create(
                        new RandomTask(1, EntityType.OP_MINIONS), new DamageTask(3, EntityType.STACK))
                }
            });

            cards["GDB_104"] = new CardDef(new Power { Trigger = Spellburst(new CustomTask(Thrusters)) });
            Trigger shipThrusters = Spellburst(new CustomTask(Thrusters));
            shipThrusters.OwnerCondition = (owner, spell) =>
                owner is Enchantment enchantment && enchantment.Target is Minion ship && !ship.Untouchable;
            cards["GDB_104e"] = new CardDef(new Power { Trigger = shipThrusters });

            cards["GDB_311"] = new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target == null || controller.HandZone.IsFull)
                        return;
                    int cost = SpellCost(target);
                    Card card = Pools.RandomCard(game, choice => choice.Type == CardType.MINION && choice.Cost == cost);
                    if (card == null)
                        return;
                    IPlayable result = Entity.FromCard(controller, card, creator: source);
                    Effects.SetCost(0).ApplyTo(result);
                    Generic.AddHandPhase.Invoke(controller, result);
                }))
            });

            cards["GDB_442"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target?.Card[GameTag.SPELL_SCHOOL] != HolySchool && source is Minion minion)
                        {
                            minion[GameTag.SPELLBURST] = 0;
                            minion.ActivatedTrigger?.Remove();
                        }
                        if (!controller.BoardZone.IsFull)
                            Pools.Summon(game, controller, source,
                                Pools.RandomCard(game, card => card.Type == CardType.MINION && card.Cost == 3));
                    })
                }
            });

            cards["LEG_RLK_710"] = new CardDef(new Power
            {
                Trigger = AfterHeroAttack(ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(new Conditions.SelfCondition(entity => entity is Spell)),
                    new RandomTask(1, EntityType.STACK),
                    new AddEnchantmentTask("RLK_710e", EntityType.STACK)))
            });
            cards["RLK_710e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

            cards["RLK_541"] = new CardDef();
            cards["RLK_910"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("RLK_910e", EntityType.MINIONS)
            });
            cards["RLK_910e"] = new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomTask(1, EntityType.ENEMIES), new DamageTask(3, EntityType.STACK))
            });

            cards["SCH_157"] = new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target == null)
                        return;
                    int cost = SpellCost(target);
                    SpellsByCost.GetOrAdd(cost, mana => new CastRandomSpellTask(card => card.Cost == mana && !card.IsQuest))
                        .Process(game, controller, source, null);
                }))
            });

            cards["SCH_706"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    EitherTurn = true,
                    OwnerCondition = (owner, active) => owner.Controller.Opponent.CardsPlayedThisTurn.Count != 0,
                    SingleTask = ComplexTask.Secret(new CustomTask((game, controller, source, target, stack) =>
                    {
                        foreach (Card card in controller.Opponent.CardsPlayedThisTurn.ToArray())
                            Pools.AddToHand(controller, source, card);
                    }))
                }
            });

            cards["SW_314"] = new CardDef();
        }
    }
}
