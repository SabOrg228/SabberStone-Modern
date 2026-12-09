// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
using P63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using P64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using P66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    public static class FiveKeywordCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            cards["WW_001"] = new CardDef(new Power { PowerTask = new ExcavateTask() });
            var crystal = new Power { DeathrattleTask = new ArmorTask(4) };
            var biopod = new Power { DeathrattleTask = new CustomTask((g, c, s, t, st) =>
            {
                var enemies = c.Opponent.BoardZone.GetAll().Cast<ICharacter>().Append(c.Opponent.Hero)
                    .Where(p => !p.ToBeDestroyed && p.Health > 0).ToArray();
                if (enemies.Length > 0)
                {
                    g.OnRandomHappened(true);
                    enemies[g.Random.Next(enemies.Length)].TakeDamage((IPlayable)s, ((Minion)s).AttackDamage);
                }
            }) };
            cards["GDB_100"] = new CardDef(crystal);
            cards["GDB_100e"] = new CardDef(crystal);
            cards["GDB_111"] = new CardDef(biopod);
            cards["GDB_111e"] = new CardDef(biopod);
            foreach (string id in new[] { "GDB_100t2", "GDB_100t4", "GDB_100t5", "GDB_100t6", "GDB_100t7", "GDB_100t8", "GDB_100t9", "SC_999t" })
                cards[id] = new CardDef();
            cards["GVG_065"] = new CardDef();
            cards["DRG_317"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_ATTACK)
            {
                TriggerSource = TriggerSource.HERO,
                SingleTask = new QuestProgressTask(new CustomTask((g, c, s, t, st) =>
                {
                    for (int i = 0; i < 3; i++) Generic.DrawCard(c, Cards.FromId("CS2_005"));
                }))
            } });
            cards["DRG_323"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                Condition = new SelfCondition(p => p is Spell),
                SingleTask = new QuestProgressTask(new SummonTask("DRG_323t", SummonSide.DEFAULT), eventCost: true)
            } });
            cards["DRG_323t"] = new CardDef();

            // Fixed/native treasure effects. Global generated-card pools remain
            // unimplemented: keep their metadata in the full excavation pools.
            cards["WW_001t"] = Targeted(new Power { PowerTask = new DamageTask(3, EntityType.TARGET, true) }, minion: false);
            cards["WW_001t2"] = Targeted(new Power { PowerTask = ComplexTask.Create(new HealTask(3, EntityType.TARGET), new DrawTask()) }, minion: false);
            cards["WW_001t18"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            { Generic.DrawCard(c, Cards.FromId("GAME_005")); Generic.DrawCard(c, Cards.FromId("GAME_005")); }) });
            foreach (string id in new[] { "WW_001t4", "WW_001t13", "WW_001t17" }) cards[id] = new CardDef();
            cards["WW_001t5"] = Targeted(new Power { PowerTask = ComplexTask.Create(
                new DamageTask(3, EntityType.TARGET, true), new DamageTask(3, EntityType.OP_HERO, true)) });
            cards["WW_001t7"] = Targeted(new Power { PowerTask = new ReturnHandTask(EntityType.TARGET) });
            cards["WW_001t8"] = Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (!(t is Minion minion)) return;
                var targets = minion.Controller.BoardZone.GetAll().Where(m => System.Math.Abs(m.ZonePosition - minion.ZonePosition) <= 1).ToArray();
                foreach (Minion m in targets) { Effects.Attack_N(1).ApplyTo(m); Effects.Health_N(2).ApplyTo(m); }
            }) });
            cards["WW_001t11"] = Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            { if (t is Minion m) { m.AttackDamage = 6; m.BaseHealth = 7; m.Damage = 0; } }) });
            cards["WW_001t12"] = new CardDef(new Power { PowerTask = new DamageTask(3, EntityType.ENEMIES, true) });
            cards["DEEP_999t1"] = Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (t is Minion m) foreach (IEffect effect in Effects.AttackHealth_N(2)) effect.ApplyTo(m);
                Minion[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.ToBeDestroyed).ToArray();
                if (enemies.Length > 0)
                {
                    g.OnRandomHappened(true);
                    Generic.DamageCharFunc((IPlayable)s, enemies[g.Random.Next(enemies.Length)], 2, true);
                }
            }) }, friendly: true);
            cards["DEEP_999t2"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END)
            { SingleTask = new DamageTask(2, EntityType.ENEMIES) } });
            cards["WW_001t25"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            { c.Opponent.Hero.BaseHealth -= 10; c.Hero.BaseHealth += 10; }) });
            cards["DEEP_999t4"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                foreach (Minion m in c.BoardZone.GetAll().Concat(c.HandZone.OfType<Minion>()).Concat(c.DeckZone.OfType<Minion>()).Where(m => m != s))
                    foreach (IEffect effect in Effects.AttackHealth_N(3)) effect.ApplyTo(m);
            }) });
            cards["WW_001t26"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (c.BoardZone.IsFull) return;
                Minion[] dead = c.GraveyardZone.OfType<Minion>().ToArray();
                if (dead.Length == 0) return;
                int highest = dead.Max(m => m.Card.Cost);
                Minion[] pool = dead.Where(m => m.Card.Cost == highest).ToArray();
                Minion result = (Minion)Generic.Copy(c, s, pool[g.Random.Next(pool.Length)], Zone.PLAY, summon: false);
                foreach (IEffect effect in Effects.AttackHealth_N(2)) effect.ApplyTo(result);
                result[GameTag.REBORN] = 1; result.HasLifeSteal = true;
                Generic.SummonBlock(g, result, -1, s);
            }) });

            // The other nine treasures use the effects below.
            // Replays cover only WW_001t3 and WW_001t9: the offers are class cards plus neutrals of that cost
            // (the engine's discover weighting), the picked card goes to hand with the enchantment WW_001t14e (cost 0),
            // the other offers are dropped. The other seven have no replay: their shapes come from the card text and
            // the closest implemented analogs (see the comment at each card).
            cards["WW_001t14e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });
            cards["WW_001t3"] = DiscoverFree(2);
            cards["WW_001t9"] = DiscoverFree(3);
            cards["WW_001t14"] = DiscoverFree(5);

            // Living Stone: Taunt is a card tag; the deathrattle is the same as Plagued Protodrake's (SCH_711), 2-Cost.
            cards["WW_001t16"] = new CardDef(new Power { DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 2) });

            // The Azerite Scorpion: four independent random spells of the native pool, each cut by the Excavates made
            // so far (counted when the battlecry resolves), never below 1 and never raised.
            cards["WW_001t23e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });
            cards["WW_001t23"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
            {
                int excavated = ExcavateMechanics.Total(c);
                for (int i = 0; i < 4; i++)
                {
                    IPlayable spell = P66.AddToHand(c, s, P63.RandomCard(g, p => p.Type == CardType.SPELL));
                    // Use the card's base Cost: an Outcast AdaptiveCostEffect can report
                    // 1 while the spell sits at a hand edge, which would make cut 0 and
                    // lose the reduction once the card moves away from the edge.
                    int cut = spell == null ? 0 : System.Math.Min(excavated, System.Math.Max(0, spell.Card.Cost - 1));
                    if (cut > 0)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("WW_001t23e"), (IPlayable)s, spell, cut);
                }
            }) });

            // The Azerite Hawk: Titans are not in Cards.AllStandard/AllWild (the pool of Discover/random), so the pool is
            // every collectible Titan, whatever the format (all seven are TITANS-set cards).
            cards["WW_001t24"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
            {
                Card[] titans = Cards.All.Where(p => p.Collectible && p[GameTag.TITAN] > 0).ToArray();
                if (titans.Length == 0) return;
                g.OnRandomHappened(true);
                IPlayable titan = P66.AddToHand(c, s, titans[g.Random.Next(titans.Length)]);
                if (titan != null) Effects.SetCost(1).ApplyTo(titan);
            }) });

            // The Azerite Ox: two Discovers of 8-Cost minions, each pick is summoned (ChoiceAction.SUMMON, as
            // DiscoverTask does for DAL_578). Both choices are created at once and resolve one after the other.
            cards["WW_001t27"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    Card[] offers = P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 8);
                    if (offers.Length > 0)
                        Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, null);
                }
            }) });

            // World Pillar Fragment: no analog and no replay; the pick is summoned, the other offers go to hand.
            cards["DEEP_999t3"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
            {
                Card[] offers = P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.ELEMENTAL));
                if (offers.Length == 0) return;
                Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                    new CustomTask((g2, c2, s2, t2, st2) =>
                    {
                        foreach (int id in c2.Choice.Choices.ToArray())
                        {
                            IPlayable other = g2.IdEntityDic[id];
                            if (other != t2 && Generic.RemoveFromZone.Invoke(c2, other))
                                Generic.AddHandPhase.Invoke(c2, other);
                        }
                    }));
            }) });

            // The Azerite Murloc: each other friendly minion becomes a random minion whose printed Cost is 3 higher;
            // DEEP_999t5e then sets the new minion's Cost back to the printed Cost of the old one.
            cards["DEEP_999t5e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } });
            cards["DEEP_999t5"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
            {
                foreach (Minion old in c.BoardZone.GetAll().Where(m => m != s))
                {
                    int cost = old.Card.Cost, position = old.ZonePosition;
                    Card into = P63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost + 3);
                    if (into != null && Generic.TransformBlock.Invoke(c, into, old))
                        Generic.AddEnchantmentBlock(g, Cards.FromId("DEEP_999t5e"), (IPlayable)s, c.BoardZone[position], cost);
                }
            }) });
        }

        /// <summary>Discover a card of the given Cost; the picked card goes to hand and costs (0).</summary>
        private static CardDef DiscoverFree(int cost) => new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
        {
            Card[] offers = P64.DiscoverChoices(g, c, p => p.Cost == cost);
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
                new CustomTask((g2, c2, s2, t2, st2) =>
                {
                    if (t2 is IPlayable picked && picked.Zone is HandZone)
                        Generic.AddEnchantmentBlock(g2, Cards.FromId("WW_001t14e"), (IPlayable)s2, picked);
                }));
        }) });

        private static CardDef Targeted(Power power, bool minion = true, bool friendly = false)
        {
            var requirements = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
            if (minion) requirements.Add(PlayReq.REQ_MINION_TARGET, 0);
            if (friendly) requirements.Add(PlayReq.REQ_FRIENDLY_TARGET, 0);
            return new CardDef(requirements, power);
        }
    }
}
