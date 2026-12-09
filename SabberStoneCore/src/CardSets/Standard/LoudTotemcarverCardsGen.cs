// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class LoudTotemcarverCardsGen
    {
        internal const GameTag HeldSpells = (GameTag)91620;
        private static readonly string[] Totemcarvers = { "JAM_012t", "JAM_012t2", "JAM_012t3", "JAM_012t4" };

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

        private static Dictionary<PlayReq, int> MinionTarget(bool friendly = false, bool optional = false)
        {
            var req = new Dictionary<PlayReq, int>
            {
                { optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            };
            if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            return req;
        }

        internal static void OnEnterHand(IPlayable card)
        {
            if (card.Card.Id == "JAM_012") ChangeTotemcarver(card);
        }

        private static void ChangeTotemcarver(IPlayable card)
        {
            Game g = card.Game;
            g.OnRandomHappened(true);
            Generic.ChangeEntityBlock(card.Controller, card, Cards.FromId(Totemcarvers[g.Random.Next(4)]), false);
        }

        internal static void OnTurnEnd(Controller c)
        {
            foreach (IPlayable card in c.HandZone.Where(p => Totemcarvers.Contains(p.Card.Id)).ToArray())
                ChangeTotemcarver(card);
        }

        internal static bool OpponentTurnElusive(Character character) =>
            character.Game.CurrentPlayer != character.Controller &&
            character.AppliedEnchantments?.Any(e => e.Card.Id == "MAW_021e") == true;

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["JAM_012"] = new CardDef();
            string[] totems = { "ETC_105", "EX1_575", "EX1_565", "JAM_010" };
            for (int i = 0; i < Totemcarvers.Length; i++)
                cards[Totemcarvers[i]] = new CardDef(new Power { PowerTask = new SummonTask(totems[i]) });

            cards["JAM_019"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (s is Minion risa && risa.Zone == c.BoardZone && Generic.ReturnToHandBlock(c, risa))
                            M74.Enchant(g, s, risa, "JAM_019e");
                    })
                }
            });
            cards["JAM_019e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });
            cards["JAM_027"] = new CardDef(MinionTarget(true, true));
            cards["JAM_027a"] = new CardDef(MinionTarget(true), new Power { PowerTask = new AddEnchantmentTask("JAM_027ae", EntityType.TARGET) });
            cards["JAM_027b"] = new CardDef(MinionTarget(true), new Power { PowerTask = new AddEnchantmentTask("JAM_027be", EntityType.TARGET) });
            cards["JAM_027ae"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), new Effect(GameTag.RUSH, EffectOperator.SET, 1)) });
            cards["JAM_027be"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2), new Effect(GameTag.LIFESTEAL, EffectOperator.SET, 1)) });

            cards["LEG_CS3_034"] = Effect((g, c, s, t, st) =>
            {
                while (!c.HandZone.IsFull)
                {
                    if (M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL) == null)
                        break;
                }
            });
            cards["LEG_RLK_034"] = new CardDef(MinionTarget(), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    new DamageTask(3, EntityType.TARGET, true).Process(g, c, s, t, st);
                    if (t is Minion m && (m.IsDead || m.ToBeDestroyed)) c[GameTag.CORPSES]++;
                })
            });
            cards["LEG_RLK_039"] = Effect((g, c, s, t, st) =>
            {
                c[GameTag.CORPSES] += 4;
                for (int i = 0; i < 4; i++) Generic.ShuffleIntoDeck(c, s, Entity.FromCard(c, Cards.FromId("RLK_039t")));
            });
            cards["RLK_039t"] = new CardDef(new Power
            {
                PowerTask = new SummonTask("RLK_070t"),
                TopdeckTask = new CustomTask((g, c, s, t, st) =>
                {
                    M63.Summon(g, c, s, Cards.FromId("RLK_070t"));
                    if (s is IPlayable crate && crate.Zone == c.SetasideZone)
                        c.GraveyardZone.Add(c.SetasideZone.Remove(crate));
                    Generic.Draw(c);
                })
            });
            cards["RLK_070t"] = new CardDef();

            cards["MAW_018"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        s[GameTag.REVEALED] = 1;
                        new MoveToGraveYard(EntityType.SOURCE).Process(g, c, s, t, st);
                        Card[] offers = M64.DiscoverChoices(g, c, p => p.IsSecret && !Cards.IsClassCard(p, c.HeroClass), true);
                        if (offers.Length > 0) Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST, offers, null);
                    })
                }
            });
            cards["MAW_021"] = new CardDef(MinionTarget(true), new Power { PowerTask = new AddEnchantmentTask("MAW_021e", EntityType.TARGET) });
            cards["MAW_021e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });
            cards["MAW_025"] = new CardDef(MinionTarget(optional: true));
            cards["MAW_025a"] = new CardDef(MinionTarget(), new Power { PowerTask = new SilenceTask(EntityType.TARGET) });
            cards["MAW_025b"] = new CardDef(MinionTarget(), new Power { PowerTask = new AddEnchantmentTask("MAW_025e", EntityType.TARGET) });
            cards["MAW_025e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.IMMUNE, EffectOperator.SET, 1)) { IsOneTurnEffect = true } });
            cards["MAW_034"] = Effect((g, c, s, t, st) =>
            {
                foreach (IPlayable card in c.DeckZone.ToArray()) c.GraveyardZone.Add(c.DeckZone.Remove(card));
                M74.Enchant(g, s, s, "MAW_034e");
            });
            cards["MAW_034e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.IMMUNE, EffectOperator.SET, 1)) });
            cards["MIS_026"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (t?.Card.Type != CardType.MINION || t.Zone != c.HandZone) return;
                        IPlayable copy = Generic.Copy(c, s, t, Zone.HAND);
                        if (copy != null) M74.Enchant(g, s, copy, "MIS_026e");
                    })
                }
            });
            cards["MIS_026e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(1), Effects.SetMaxHealth(1), Effects.SetCost(1)) });
            cards["MIS_303"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (t == null) return;
                        int cost = t.Card.Cost + 1;
                        new CastRandomSpellTask(p => p.Cost == cost && !p.IsQuest).Process(g, c, s, null, st);
                    })
                }
            });
            cards["MIS_305"] = Effect((g, c, s, t, st) =>
            {
                Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost >= 8);
                if (offers.Length == 0) return;
                Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, null);
                M64.LastChoice(c).BeforeSummonTask = new CustomTask((g2, c2, s2, t2, st2) =>
                {
                    if (t2 is Minion minion) DormantMechanics.PutToSleep(minion, 2);
                });
            });
            cards["MIS_914"] = Effect((g, c, s, t, st) =>
            {
                foreach (Card card in c.RevealedSecretCards.ToArray())
                    Generic.CastSpell(c, g, (Spell)Entity.FromCard(c, card), null, 0);
            });
            cards["NX2_008"] = new CardDef(MinionTarget(), new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target)) return;
                    Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == target.Card.Cost + 1, true);
                    if (offers.Length == 0) return;
                    int targetId = target.Id;
                    Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
                        new CustomTask((g2, c2, s2, picked, st2) =>
                        {
                            if (picked != null && g2.IdEntityDic.TryGetValue(targetId, out IPlayable entity) && entity is Minion m && m.Zone == m.Controller.BoardZone)
                                Generic.TransformBlock(m.Controller, picked.Card, m);
                        }));
                })
            });
            cards["NX2_017"] = Effect((g, c, s, t, st) =>
            {
                new DamageTask(2, EntityType.ALLMINIONS, true).Process(g, c, s, t, st);
                if (c.NumDiscardedThisGame > 0)
                    new DamageTask(1, EntityType.ALLMINIONS, true).Process(g, c, s, t, st);
            });
            cards["NX2_026"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) => s[HeldSpells]++)
                },
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (s[HeldSpells] < 3 || c.BoardZone.IsFull) return;
                    Minion demon = M74.RandomOf(g, c.DeckZone.OfType<Minion>()
                        .Where(m => m.Card.IsRace(Race.DEMON) && m.Card.Id != "NX2_026").ToList());
                    if (demon == null) return;
                    c.DeckZone.Remove(demon);
                    Generic.SummonBlock(g, demon, -1, s);
                })
            });
        }
    }
}
