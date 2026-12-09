// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class LightsteedCardsGen
    {
        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

        private static Card[] RandomSpells(Game game, Controller controller, int count)
        {
            Card[] pool = M63.FormatPool(game).Where(card => card.Type == CardType.SPELL &&
                Cards.IsClassOrNeutral(card, controller.HeroClass) && Cards.CanGenerate(card)).ToArray();
            game.OnRandomHappened(pool.Length > 1);
            return DiscoverTask.GetChoices(new[] { pool }, count, game.Random);
        }

        internal static void OnHealing(IPlayable source, ICharacter target)
        {
            if (!(target is Minion minion) || minion.Zone != minion.Controller.BoardZone ||
                minion.Untouchable || minion.IsDead || source == null)
                return;
            foreach (Minion lightsteed in M74.Row(source.Controller)
                .Where(m => m.Card.Id == "YOP_008" && !m.IsSilenced && !m.IsDead && !m.Untouchable).ToArray())
                M74.Enchant(minion.Game, lightsteed, minion, "YOP_008e");
        }

        private static void SplitElemental(Game game, Controller controller, IEntity source)
        {
            if (!(M74.DrawWhere(game, controller, p => p.Card.Type == CardType.MINION &&
                p.Card.IsRace(Race.ELEMENTAL)) is Minion elemental) || elemental.Zone != controller.HandZone)
                return;
            int cost = (elemental.Cost + 1) / 2;
            int attack = (elemental.AttackDamage + 1) / 2;
            int health = (elemental.BaseHealth + 1) / 2;
            Effects.SetCost(cost).ApplyTo(elemental);
            elemental.AttackDamage = attack;
            elemental.BaseHealth = health;
            if (!controller.HandZone.IsFull)
                Generic.Copy(controller, source, elemental, Zone.HAND, copyNativeTags: true);
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["WW_428"] = Effect((g, c, s, t, st) =>
            {
                if (c.NumElementalsPlayedLastTurn == 0) return;
                Card[] choices = M64.DiscoverChoices(g, c,
                    card => card.Type == CardType.MINION && card.IsRace(Race.ELEMENTAL), anyClass: true,
                    pool: DarkGiftCardsGen.PastPool());
                if (choices.Length > 0)
                    Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
            });
            cards["WW_429"] = Effect((g, c, s, t, st) => SplitElemental(g, c, s));
            cards["YOD_004"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MECHANICAL)),
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Card mech = M74.RandomOf(g, M63.FormatPool(g)
                            .Where(card => card.Type == CardType.MINION && card.IsRace(Race.MECHANICAL)).ToArray());
                        if (mech != null) M63.AddToHand(c, s, mech);
                    })
                }
            });
            cards["YOD_007"] = Effect((g, c, s, t, st) =>
            {
                if (c.NumElementalsPlayedLastTurn > 0 && !c.BoardZone.IsFull)
                    Generic.Copy(c, s, (IPlayable)s, Zone.PLAY, copyNativeTags: true);
            });
            cards["YOD_015"] = Effect((g, c, s, t, st) =>
            {
                Card[] choices = M64.DiscoverChoices(g, c, card => card.Type == CardType.MINION && card.Cost == 2);
                if (choices.Length == 0) return;
                Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, choices,
                    new CustomTask((gg, cc, ss, pick, stack) =>
                    {
                        if (pick == null || cc.BoardZone.IsFull) return;
                        Minion minion = BreakingOutMechanics.Summon(gg, cc, ss, pick.Card);
                        if (minion != null && minion.Zone == cc.BoardZone)
                            M74.Enchant(gg, ss, minion, "YOD_015e");
                    }));
            });
            cards["YOD_015e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3)) });
            cards["YOD_024"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new SummonTask("GVG_110t", SummonSide.RIGHT)
                }
            });
            cards["YOG_505"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion minion in c.HandZone.Concat(c.DeckZone).OfType<Minion>()
                    .Concat(M74.Row(c)).Where(m => !m.Untouchable).ToArray())
                    M74.Enchant(g, s, minion, "YOG_505e");
            });
            cards["YOG_505e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });
            cards["YOG_513"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.UNDEAD }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target) || !target.Card.IsRace(Race.UNDEAD)) return;
                    M74.Enchant(g, s, target, "YOG_513e");
                    if (c.TrySpendCorpses(5) && !c.BoardZone.IsFull)
                        Generic.Copy(c, s, target, Zone.PLAY, copyNativeTags: true);
                })
            });
            cards["YOG_513e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
            cards["YOG_520"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.UNDEAD)),
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Generic.DamageCharFunc((IPlayable)s, c.Opponent.Hero, 2, false);
                        Card spell = M74.RandomOf(g, M63.FormatPool(g).Where(card => card.Type == CardType.SPELL &&
                            Cards.IsClassCard(card, CardClass.PRIEST) && card[GameTag.SPELL_SCHOOL] == 6).ToArray());
                        if (spell != null) M63.AddToHand(c, s, spell);
                    })
                }
            });
            cards["YOP_008"] = new CardDef();
            cards["YOP_008e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });
            cards["YOP_024"] = Effect((g, c, s, t, st) =>
            {
                Card[] spells = RandomSpells(g, c, 2);
                if (spells.Length == 0) return;
                Card[] options = spells.Concat(new[] { Cards.FromId("YOP_024t") }).ToArray();
                Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, options,
                    new CustomTask((gg, cc, ss, pick, stack) =>
                    {
                        if (pick?.Card.Id == "YOP_024t")
                        {
                            foreach (Card spell in spells) M63.AddToHand(cc, ss, spell);
                            cc.OverloadOwed++;
                            cc.OverloadThisGame++;
                            gg.TriggerManager.OnOverloadTrigger((IPlayable)ss, 1);
                        }
                        else if (pick != null) M63.AddToHand(cc, ss, pick.Card);
                    }));
            });
            cards["YOP_024t"] = new CardDef();
        }
    }
}
