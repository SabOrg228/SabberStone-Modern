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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// closure of the Outcast quarantine left by 13 collectible roots
    /// (Line Hopper, Redeemed Pariah, Kor'vas, Wretched Exile, Vengeful Walloper, Calamity's Grasp,
    /// Felerin, Illidari Studies x2, Cosmic Manifestations, Bygone Echoes, Blind Box, Ci'Cigi) and the
    /// three Ci'Cigi tokens, plus Glaivetar (ETC_405): its upgrade rule (not in the snapshot) uses a simulator rule.
    ///
    /// "Outcast card" / "card with Outcast" means a card that carries the OUTCAST tag, whatever its hand
    /// position; the position check (<see cref="SelfCondition.IsOutcast"/>) is only the keyword bonus.
    /// Random and Discover pools are the whole format pool of collectible Outcast cards, not truncated.
    /// </summary>
    internal static class AldrachiWarbladesOutcastCardsGen
    {
        private const GameTag MultipleClasses = (GameTag)476;

        private static readonly string[] CiCigiTokens = { "TOY_913t1", "TOY_913t2", "TOY_913t3" };

        private static readonly Lazy<Card[]> OutcastStandard = new Lazy<Card[]>(() => OutcastCards(FormatType.FT_STANDARD));
        private static readonly Lazy<Card[]> OutcastWild = new Lazy<Card[]>(() => OutcastCards(FormatType.FT_WILD));

        private static Card[] OutcastCards(FormatType format) =>
            Cards.FormatTypeCards(format).Where(c => c.Collectible && c[GameTag.OUTCAST] > 0).ToArray();

        private static Card[] OutcastPool(Game g) => g.FormatType == FormatType.FT_STANDARD ? OutcastStandard.Value : OutcastWild.Value;

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            Auras(cards);
            Triggers(cards);
            RandomOutcastCards(cards);
            OutcastBonuses(cards);
            CiCigi(cards);
        }

        private static readonly SelfCondition HasOutcast = new SelfCondition(p => p.Card[GameTag.OUTCAST] > 0);

        // ---------------------------------------------------------------------
        // helpers
        // ---------------------------------------------------------------------

        private static T Random<T>(Game g, IReadOnlyList<T> list)
        {
            if (list.Count == 0) return default;
            g.OnRandomHappened(list.Count > 1);
            return list[g.Random.Next(list.Count)];
        }

        private static IPlayable AddRandomOutcastToHand(Game g, Controller c)
        {
            Card card = Random(g, OutcastPool(g));
            return card == null ? null : Generic.DrawCard(c, card);
        }

        /// <summary>Own class and neutral cards plus dual-class cards that include the hero's class.</summary>
        private static bool FitsClass(Card card, CardClass cls) =>
            card.Class == cls || card.Class == CardClass.NEUTRAL ||
            card.Class == CardClass.INVALID && cls > CardClass.INVALID && (card[MultipleClasses] >> ((int)cls - 1) & 1) == 1;

        /// <summary>Discover from the full Outcast pool of the hero's class, built per call (DiscoverTask caches by criteria only).</summary>
        private static void DiscoverOutcast(Game g, Controller c, IEntity source)
        {
            CardClass cls = c.HeroClass;
            Card[] pool = OutcastPool(g).Where(card => FitsClass(card, cls)).ToArray();
            Card[] offers = DiscoverTask.GetChoices(new[]
            {
                pool.Where(card => card.Class != cls).ToArray(),
                pool.Where(card => card.Class == cls).ToArray()
            }, 3, g.Random);
            if (offers.Length == 0) return;
            g.OnRandomHappened(true);
            Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
        }

        private static ISimpleTask Bonus(ISimpleTask task) => ComplexTask.Create(
            new ConditionTask(EntityType.SOURCE, SelfCondition.IsOutcast), new FlagTask(true, task));

        private static Minion SummonRandomMinionOfCost(Game g, Controller c, int cost, IEntity source)
        {
            if (c.BoardZone.IsFull) return null;
            Card card = Random(g, Cards.CostMinionCards(g.FormatType).TryGetValue(cost, out var list) ? list : new Card[0]);
            if (card == null) return null;
            var minion = (Minion)Entity.FromCard(c, card);
            Generic.SummonBlock.Invoke(g, minion, -1, source);
            return minion;
        }

        // ---------------------------------------------------------------------
        // auras: Line Hopper, Vengeful Walloper
        // ---------------------------------------------------------------------
        private static void Auras(IDictionary<string, CardDef> cards)
        {
            // DMF_217 Line Hopper: Your Outcast cards cost (1) less.
            cards["DMF_217"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = HasOutcast }
            });

            // RLK_213 Vengeful Walloper: Rush. Costs (1) less for each Outcast card you've played this game.
            cards["RLK_213"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => e.SourceCard[GameTag.OUTCAST] > 0))
            });
        }

        // ---------------------------------------------------------------------
        // "After you play an Outcast card": Redeemed Pariah, Kor'vas, Wretched Exile
        // ---------------------------------------------------------------------
        private static Trigger AfterOutcastPlayed(ISimpleTask task) => new Trigger(TriggerType.AFTER_PLAY_CARD)
        {
            TriggerSource = TriggerSource.FRIENDLY,
            Condition = HasOutcast,
            SingleTask = task
        };

        private static void Triggers(IDictionary<string, CardDef> cards)
        {
            // DMF_222 Redeemed Pariah: After you play an Outcast card, gain +1/+1.
            cards["DMF_222"] = new CardDef(new Power
            {
                Trigger = AfterOutcastPlayed(new CustomTask((g, c, s, t, st) =>
                {
                    Effects.Attack_N(1).ApplyTo(s);
                    Effects.Health_N(1).ApplyTo(s);
                }))
            });

            // CS3_019 Kor'vas Bloodthorn: Charge, Lifesteal. After you play a card with Outcast, return this to your hand.
            cards["CS3_019"] = new CardDef(new Power
            {
                Trigger = AfterOutcastPlayed(new ReturnHandTask(EntityType.SOURCE))
            });

            // RLK_210 Wretched Exile: After you play an Outcast card, add a random Outcast card to your hand.
            cards["RLK_210"] = new CardDef(new Power
            {
                Trigger = AfterOutcastPlayed(new CustomTask((g, c, s, t, st) => AddRandomOutcastToHand(g, c)))
            });
        }

        // ---------------------------------------------------------------------
        // random / Discover Outcast pool: Calamity's Grasp, Felerin, Illidari Studies
        // ---------------------------------------------------------------------
        private static void RandomOutcastCards(IDictionary<string, CardDef> cards)
        {
            // ETC_405 Glaivetar: Deathrattle: Draw 1 card. Each Outcast card played while it is equipped
            // makes the Deathrattle draw one more card. The counter lives on the weapon (TAG_SCRIPT_DATA_NUM_1,
            // printed value 1 = cards drawn).
            cards["ETC_405"] = new CardDef(new Power
            {
                Trigger = AfterOutcastPlayed(new CustomTask((g, c, s, t, st) =>
                    s[GameTag.TAG_SCRIPT_DATA_NUM_1] = s[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1)),
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0, n = s[GameTag.TAG_SCRIPT_DATA_NUM_1]; i < n; i++)
                        Generic.Draw(c);
                })
            });

            // NX2_025 Calamity's Grasp: Deathrattle: Add a random Outcast card to your hand.
            cards["NX2_025"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) => AddRandomOutcastToHand(g, c))
            });

            // RLK_215 Felerin, the Forgotten: Battlecry: Add a random Outcast card to the left and right
            // sides of your hand. They cost (2) less.
            cards["RLK_215"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    IPlayable left = AddRandomOutcastToHand(g, c);
                    if (left != null && left.Zone == c.HandZone)
                    {
                        // Adjacent swaps keep the order and modifications of every other card.
                        while (left.ZonePosition > 0)
                            c.HandZone.Swap(left, c.HandZone[left.ZonePosition - 1]);
                        Effects.ReduceCost(2).ApplyTo(left);
                    }
                    IPlayable right = AddRandomOutcastToHand(g, c);
                    if (right != null && right.Zone == c.HandZone)
                        Effects.ReduceCost(2).ApplyTo(right);
                })
            });

            // YOP_001 Illidari Studies: Discover an Outcast card. Your next one costs (1) less.
            var studies = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    DiscoverOutcast(g, c, s);
                    KeywordCardsGen.ArmNextOutcastDiscount(c);
                })
            });
            cards["YOP_001"] = studies;
            cards["CORE_YOP_001"] = studies;
        }

        // ---------------------------------------------------------------------
        // Outcast bonus spells: Cosmic Manifestations, Bygone Echoes, Blind Box
        // ---------------------------------------------------------------------
        private static void OutcastBonuses(IDictionary<string, CardDef> cards)
        {
            // JAIL_892 Cosmic Manifestations: Deal $2 damage. Shuffle a random Demon Hunter spell into
            // your deck. Outcast: Do it again.
            cards["JAIL_892"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(Manifest(), Bonus(Manifest()))
            });

            // END_005 Bygone Echoes: Summon a random 4-Cost minion. Spend 4 Corpses to summon another.
            // Outcast: And another.
            cards["END_005"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    SummonRandomMinionOfCost(g, c, 4, s);
                    if (!c.BoardZone.IsFull && c.TrySpendCorpses(4))
                        SummonRandomMinionOfCost(g, c, 4, s);
                    if (SelfCondition.IsOutcast.Eval((IPlayable)s))
                        SummonRandomMinionOfCost(g, c, 4, s);
                })
            });

            // TOY_643 Blind Box: Get 2 random Demons. Outcast: Discover them instead.
            cards["TOY_643"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Card[] demons = Cards.FormatTypeCards(g.FormatType)
                        .Where(card => card.Type == CardType.MINION && card.IsRace(Race.DEMON)).ToArray();
                    if (demons.Length == 0) return;
                    if (SelfCondition.IsOutcast.Eval((IPlayable)s))
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var choices = DiscoverTask.GetChoices(new[] { demons }, 3, g.Random);
                            Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
                        }
                        return;
                    }
                    Generic.DrawCard(c, Random(g, demons));
                    Card second = Random(g, demons);
                    Generic.DrawCard(c, second);
                })
            });
        }

        private static ISimpleTask Manifest() => ComplexTask.Create(
            new DamageTask(2, EntityType.TARGET, true),
            new CustomTask((g, c, s, t, st) =>
            {
                Card[] spells = Cards.FormatTypeCards(g.FormatType)
                    .Where(card => card.Type == CardType.SPELL && card.Class == CardClass.DEMONHUNTER).ToArray();
                Card pick = Random(g, spells);
                if (pick != null)
                    Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, pick));
            }));

        // ---------------------------------------------------------------------
        // Ci'Cigi and its first-edition tokens
        // ---------------------------------------------------------------------
        private static void GetFirstEdition(Game g, Controller c)
        {
            Generic.DrawCard(c, Cards.FromId(Random(g, CiCigiTokens)));
        }

        private static void CiCigi(IDictionary<string, CardDef> cards)
        {
            // TOY_913 Ci'Cigi: Battlecry, Outcast, and Deathrattle: Get a random first-edition Demon Hunter card.
            cards["TOY_913"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    GetFirstEdition(g, c);
                    if (SelfCondition.IsOutcast.Eval((IPlayable)s))
                        GetFirstEdition(g, c);
                }),
                DeathrattleTask = new CustomTask((g, c, s, t, st) => GetFirstEdition(g, c))
            });

            // TOY_913t1 Aldrachi Warblades: Lifesteal.
            cards["TOY_913t1"] = new CardDef();

            // TOY_913t2 Battlefiend: After your hero attacks, gain +1 Attack.
            cards["TOY_913t2"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, st) => Effects.Attack_N(1).ApplyTo(s))
                }
            });

            // TOY_913t3 Glaivebound Adept: Battlecry: If your hero attacked this turn, deal 4 damage.
            cards["TOY_913t3"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (t is ICharacter target && c.Hero.NumAttacksThisTurn > 0)
                        Generic.DamageCharFunc.Invoke((IPlayable)s, target, 4, false);
                })
            });
        }
    }
}
