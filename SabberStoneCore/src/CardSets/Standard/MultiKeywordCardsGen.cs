// SPDX-License-Identifier: AGPL-3.0-or-later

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

namespace SabberStoneCore.CardSets.Standard
{
    public static class MultiKeywordCardsGen
    {
        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            AddFrenzy(cards);
            AddFinale(cards);
            AddQuickdraw(cards);
            AddCorrupt(cards);
            AddInfuse(cards);
            AddForge(cards);
            AddOverheal(cards);
            // Vanilla upgraded forms and tokens; effect-bearing definitions above
            // take precedence. No unselected roots are registered here.
            cards.Add("BAR_035t", new CardDef());
            cards.Add("BAR_538t", new CardDef());
            cards.Add("DMF_064t", new CardDef());
            cards.Add("DMF_073t", new CardDef());
            cards.Add("DMF_078t", new CardDef());
            cards.Add("DMF_080t", new CardDef());
            cards.Add("DMF_083t", new CardDef());
            cards.Add("DMF_184t", new CardDef());
            cards.Add("DMF_247t", new CardDef());
            cards.Add("DMF_517a", new CardDef());
            cards.Add("REV_956t", new CardDef());
            cards.Add("REV_957t", new CardDef());
            cards.Add("WC_026t", new CardDef());
            cards.Add("YOP_025t", new CardDef());
        }

        internal static Trigger Frenzy(ISimpleTask task) => new Trigger(TriggerType.FRENZY)
        {
            TriggerSource = TriggerSource.SELF, SingleTask = task
        };

        private static void AddFrenzy(IDictionary<string, CardDef> cards)
        {
            cards.Add("BAR_024", new CardDef(new Power { Trigger = Frenzy(new DamageTask(3, EntityType.OP_HERO)) }));
            cards.Add("BAR_021", new CardDef(new Power { Trigger = Frenzy(new CustomTask((g,c,s,t,st) => c.Hero.Armor += g.CurrentEventData.EventNumber)) }));
            cards.Add("BAR_070", new CardDef(new Power { Trigger = Frenzy(new SummonTask("BAR_070")) }));
            cards.Add("BAR_071", new CardDef(new Power { Trigger = Frenzy(ComplexTask.Create(new RandomTask(1, EntityType.OP_MINIONS), new DestroyTask(EntityType.STACK))) }));
            cards.Add("BAR_073", new CardDef(new Power { Trigger = Frenzy(new CustomTask((g,c,s,t,st) =>
            {
                foreach (Minion m in c.BoardZone.GetAll().Where(m => m != s && m.Card.Type == CardType.MINION))
                {
                    Effects.Attack_N(2).ApplyTo(m); Effects.Health_N(2).ApplyTo(m);
                }
            })) }));
            cards.Add("BAR_078", new CardDef(new Power { Trigger = Frenzy(new CustomTask((g,c,s,t,st) =>
            {
                int damage = ((Minion)s).AttackDamage;
                foreach (Minion m in c.Opponent.BoardZone.GetAll().Where(m => m.Card.Type == CardType.MINION)) m.TakeDamage((IPlayable)s, damage);
            })) }));
            cards.Add("BAR_320", new CardDef(new Power { Trigger = Frenzy(new CustomTask((g,c,s,t,st) =>
            {
                foreach (IPlayable p in c.HandZone) Effects.ReduceCost(1).ApplyTo(p);
            })) }));
            cards.Add("BAR_538", new CardDef(new Power { Trigger = Frenzy(new TransformTask("BAR_538t", EntityType.SOURCE)) }));
            cards.Add("BAR_840", new CardDef(new Power { PowerTask = new DamageTask(1, EntityType.ALLMINIONS_NOSOURCE), Trigger = Frenzy(new DamageTask(1, EntityType.ALLMINIONS_NOSOURCE)) }));
            cards.Add("BAR_843", new CardDef(new Power { Trigger = Frenzy(new CustomTask((g,c,s,t,st) =>
            {
                int count = c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).Count(m => m.Card.Type == CardType.MINION && m.Damage > 0);
                if (c.Hero.Damage > 0) count++;
                if (c.Opponent.Hero.Damage > 0) count++;
                Effects.Attack_N(count).ApplyTo(s);
            })) }));
            cards.Add("WC_008", new CardDef(new Power { Trigger = Frenzy(new SummonTask("BAR_035t", 4)) }));
            cards.Add("WC_026", new CardDef(new Power { Trigger = Frenzy(new ArmorTask(8)), DeathrattleTask = new WeaponTask("WC_026t") }));
        }

        internal static ISimpleTask Finale(ISimpleTask effect) => ComplexTask.Create(new ConditionTask(EntityType.SOURCE, SelfCondition.IsFinaleActive), new FlagTask(true, effect));

        private static void AddFinale(IDictionary<string, CardDef> cards)
        {
            cards.Add("ETC_325", new CardDef(new Power { PowerTask = Finale(new SetGameTagTask(GameTag.LIFESTEAL, 1, EntityType.SOURCE)) }));
            cards.Add("ETC_075", new CardDef(new Power { PowerTask = ComplexTask.Create(new DrawTask(2), Finale(new CustomTask((g,c,s,t,st) =>
            {
                if (c.Hero.Weapon != null) c.Hero.Weapon.AttackDamage += 2;
            }))) }));
            cards.Add("ETC_099", Targeted(new Power { TargetingCondition = new SelfCondition(p => p.Controller.RemainingMana == p.Cost), PowerTask = Finale(new DestroyTask(EntityType.TARGET)) }, minion: true, enemy: true, optional: true));
            cards.Add("ETC_209", Targeted(new Power { TargetingCondition = new SelfCondition(p => p.Controller.RemainingMana != p.Cost), PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (((Playable)s).WasFinale)
                {
                    foreach (Minion m in c.Opponent.BoardZone.GetAll().Where(m => m.Card.Type == CardType.MINION)) m.TakeDamage((IPlayable)s, 2);
                    c.Opponent.Hero.TakeDamage((IPlayable)s, 2);
                }
                else if (t is ICharacter character) character.TakeDamage((IPlayable)s, 2);
            }) }, optional: true));
            cards.Add("ETC_543", new CardDef(new Power { PowerTask = Finale(new CustomTask((g,c,s,t,st) =>
            {
                int position = ((IPlayable)s).ZonePosition;
                foreach (Minion m in c.BoardZone.GetAll().Where(m => m.Card.Type == CardType.MINION && System.Math.Abs(m.ZonePosition - position) == 1)) m.HasDivineShield = true;
            })) }));
            cards.Add("JAM_017", Targeted(new Power { PowerTask = ComplexTask.Create(new SetGameTagTask(GameTag.RUSH, 1, EntityType.TARGET), Finale(new CustomTask((g,c,s,t,st) =>
            {
                Effects.Attack_N(1).ApplyTo(t); Effects.Health_N(1).ApplyTo(t);
            }))) }, minion: true));
            cards.Add("JAM_024", new CardDef(new Power
            {
                PowerTask = Finale(RandomFriendlyBuff()),
                Trigger = new Trigger(TriggerType.OVERHEAL) { TriggerSource = TriggerSource.SELF, SingleTask = RandomFriendlyBuff() }
            }));
        }

        private static ISimpleTask RandomFriendlyBuff() => new CustomTask((g,c,s,t,st) =>
        {
            Minion[] pool = c.BoardZone.GetAll().Where(m => m != s && m.Card.Type == CardType.MINION).ToArray();
            if (pool.Length == 0) return;
            Minion selected = pool[g.Random.Next(pool.Length)];
            Effects.Attack_N(2).ApplyTo(selected); Effects.Health_N(2).ApplyTo(selected);
        });

        internal static ISimpleTask Quickdraw(ISimpleTask task) => ComplexTask.Create(new ConditionTask(EntityType.SOURCE, SelfCondition.IsQuickdrawActive), new FlagTask(true, task));

        internal static CardDef Targeted(Power power, bool minion = false, bool enemy = false, bool optional = false)
        {
            var reqs = new Dictionary<PlayReq,int> { { optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 } };
            if (minion) reqs.Add(PlayReq.REQ_MINION_TARGET, 0);
            if (enemy) reqs.Add(PlayReq.REQ_ENEMY_TARGET, 0);
            return new CardDef(reqs, power);
        }

        private static void AddQuickdraw(IDictionary<string, CardDef> cards)
        {
            cards.Add("WW_823", Targeted(new Power { PowerTask = ComplexTask.Create(new HealTask(7, EntityType.TARGET), Quickdraw(new CustomTask((g,c,s,t,st) => c.UsedMana = System.Math.Max(0, c.UsedMana - 2)))) }));
            cards.Add("WW_360", new CardDef(new Power { PowerTask = ComplexTask.Create(new CopyTask(EntityType.SOURCE, Zone.PLAY), Quickdraw(new CopyTask(EntityType.SOURCE, Zone.PLAY))) }));
            var coin = new AddCardTo("GAME_005", EntityType.HAND);
            cards.Add("WW_363", new CardDef(new Power { PowerTask = Quickdraw(coin), ComboTask = coin }));
            cards.Add("WW_365", Targeted(new Power { PowerTask = ComplexTask.Create(new CustomTask((g,c,s,t,st) =>
            {
                Minion m = (Minion)t; m.AttackDamage = 1; m.BaseHealth = 1; m.Damage = 0;
            }), Quickdraw(new DamageTask(1, EntityType.TARGET, true))) }, minion: true));
            cards.Add("WW_377", Targeted(new Power { TargetingCondition = new SelfCondition(p => !SelfCondition.IsQuickdrawActive.Eval(p)), PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                var source = (IPlayable)s;
                if (SelfCondition.IsQuickdrawActive.Eval(source))
                    new DamageTask(2, EntityType.ENEMIES, true).Process(g,c,s,t,st);
                else
                {
                    // A random cast (Solarian Prime) can come without a target (Regression:, ).
                    if (!(t is Minion m))
                        return;
                    TaskStack damageStack = st ?? new TaskStack();
                    damageStack.Playables = m.Controller.BoardZone.GetAll().Where(p => p.Card.Type == CardType.MINION && System.Math.Abs(p.ZonePosition - m.ZonePosition) <= 1).Cast<IPlayable>().ToList();
                    new DamageTask(2, EntityType.STACK, true).Process(g,c,s,t,damageStack);
                }
            }) }, minion: true, enemy: true));
            cards.Add("WW_434", Targeted(new Power { TargetingCondition = SelfCondition.IsQuickdrawActive, PowerTask = Quickdraw(new DamageTask(6, EntityType.TARGET)) }, optional: true));
            cards.Add("WW_808", new CardDef(new Power { PowerTask = Quickdraw(new CustomTask((g,c,s,t,st) => Effects.Immune.ApplyTo(s, true))) }));
            cards.Add("DEEP_024", Targeted(new Power { TargetingCondition = SelfCondition.IsQuickdrawActive, PowerTask = Quickdraw(new DamageTask(5, EntityType.TARGET)) }, optional: true));
            cards.Add("DEEP_024t", Targeted(new Power { PowerTask = new DamageTask(5, EntityType.TARGET) }, optional: true));
        }

        /// <summary>Card ids of Corrupted forms (the snapshot carries no CORRUPTED tag): filled by <see cref="Corrupt"/>.</summary>
        internal static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> CorruptedForms =
            new System.Collections.Concurrent.ConcurrentDictionary<string, bool>();

        internal static Trigger Corrupt(string form)
        {
            CorruptedForms.TryAdd(form, true);
            return new Trigger(TriggerType.AFTER_PLAY_CARD)
            {
                TriggerActivation = TriggerActivation.HAND,
                TriggerSource = TriggerSource.FRIENDLY,
                SingleTask = new CustomTask((g,c,s,t,st) =>
                {
                    var owner = (Playable)s;
                    if (owner.Zone?.Type == Zone.HAND && owner.CostAtLastFriendlyPlay >= 0 && t is Playable played && played.PlayedCost > owner.CostAtLastFriendlyPlay)
                        Generic.UpgradeInHand(owner, Cards.FromId(form));
                })
            };
        }

        private static void AddCorrupt(IDictionary<string, CardDef> cards)
        {
            cards.Add("DMF_064", new CardDef(new Power { Trigger = Corrupt("DMF_064t") }));
            cards.Add("DMF_073", new CardDef(new Power { Trigger = Corrupt("DMF_073t") }));
            cards.Add("DMF_078", new CardDef(new Power { Trigger = Corrupt("DMF_078t") }));
            cards.Add("DMF_080", new CardDef(new Power { Trigger = Corrupt("DMF_080t") }));
            cards.Add("DMF_083", new CardDef(new Power { Trigger = Corrupt("DMF_083t") }));
            cards.Add("DMF_184", new CardDef(new Power { Trigger = Corrupt("DMF_184t") }));
            cards.Add("DMF_247", new CardDef(new Power { Trigger = Corrupt("DMF_247t") }));
            cards.Add("DMF_517", new CardDef(new Power { Trigger = Corrupt("DMF_517a") }));
            cards.Add("YOP_025", new CardDef(new Power { Trigger = Corrupt("YOP_025t") }));
            cards.Add("DMF_101", Targeted(new Power { Trigger = Corrupt("DMF_101t"), PowerTask = new DamageTask(3, EntityType.TARGET) }, minion: true, optional: true));
            cards.Add("DMF_101t", Targeted(new Power { PowerTask = new DamageTask(12, EntityType.TARGET) }, minion: true, optional: true));
            cards.Add("DMF_174", Targeted(new Power { Trigger = Corrupt("DMF_174t"), PowerTask = new HealTask(4, EntityType.TARGET) }, optional: true));
            cards.Add("DMF_174t", Targeted(new Power { PowerTask = new DamageTask(4, EntityType.TARGET) }, optional: true));
            cards.Add("DMF_701", Targeted(new Power { Trigger = Corrupt("DMF_701t"), PowerTask = new DamageTask(4, EntityType.TARGET, true) }));
            cards.Add("DMF_701t", Targeted(new Power { PowerTask = ComplexTask.Create(new DamageTask(4, EntityType.TARGET, true), new DamageTask(2, EntityType.OP_MINIONS, true)) }));
            var heroAttack = new CustomTask((g,c,s,t,st) => Effects.Attack_N(4).ApplyTo(c.Hero, true));
            cards.Add("DMF_730", new CardDef(new Power { Trigger = Corrupt("DMF_730t"), PowerTask = heroAttack }));
            cards.Add("DMF_730t", new CardDef(new Power { PowerTask = ComplexTask.Create(heroAttack, new ArmorTask(6)) }));
        }

        internal static Trigger Infuse(int count, string form) => new Trigger(TriggerType.DEATH)
        {
            TriggerActivation = TriggerActivation.HAND_OR_DECK,
            TriggerSource = TriggerSource.MINIONS,
            SingleTask = new CustomTask((g,c,s,t,st) =>
            {
                var owner = (Playable)s;
                if (!Generic.CanInfuse(owner)) return;
                owner.InfuseProgress++;
                if (owner.InfuseProgress >= count) Generic.UpgradeInHand(owner, Cards.FromId(form));
            })
        };

        private static void AddInfuse(IDictionary<string, CardDef> cards)
        {
            cards.Add("REV_019", new CardDef(new Power { Trigger = Infuse(4, "REV_019t"), PowerTask = new DrawTask() }));
            cards.Add("REV_019t", new CardDef(new Power { PowerTask = new DrawTask(3) }));
            cards.Add("REV_956", new CardDef(new Power { Trigger = Infuse(3, "REV_956t") }));
            cards.Add("REV_957", new CardDef(new Power { Trigger = Infuse(4, "REV_957t") }));
            cards.Add("REV_013", new CardDef(new Power { Trigger = Infuse(5, "REV_013t") }));
            cards.Add("REV_013t", Targeted(new Power { PowerTask = new DamageTask(5, EntityType.TARGET) }, optional: true));
            cards.Add("NX2_011", new CardDef(new Power { Trigger = Infuse(6, "NX2_011t"), PowerTask = new DrawTask(3) }));
            cards.Add("NX2_011t", new CardDef(new Power { PowerTask = new DrawTask(3) }));
            cards.Add("REV_601", Targeted(new Power { Trigger = Infuse(3, "REV_601t"), PowerTask = new DamageTask(3, EntityType.TARGET, true) }));
            cards.Add("REV_601t", Targeted(new Power { PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), new AddCardTo("REV_601", EntityType.HAND)) }));
        }

        private static void AddForge(IDictionary<string, CardDef> cards)
        {
            // The two native forms define vanilla stats, keywords and costs.
            cards.Add("TTN_042", new CardDef());
            cards.Add("TTN_042t", new CardDef());
            cards.Add("TTN_724", new CardDef());
            cards.Add("TTN_724t", new CardDef());
            cards.Add("TTN_457", Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (t is ICharacter character && c.TrySpendCorpses(3)) character.TakeDamage((IPlayable)s, 3);
            }) }, optional: true));
            cards.Add("TTN_457t", Targeted(new Power { PowerTask = ComplexTask.Create(new CustomTask((g,c,s,t,st) => c.GainCorpses(3)), new DamageTask(3, EntityType.TARGET)) }, optional: true));
            cards.Add("TTN_753", Targeted(new Power { PowerTask = new DamageTask(5, EntityType.TARGET, true) }, minion: true));
            cards.Add("TTN_753t", Targeted(new Power { PowerTask = ComplexTask.Create(new DamageTask(5, EntityType.TARGET, true), new EnqueueTask(5, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1), true)) }, minion: true));
            cards.Add("TTN_865", new CardDef(new Power { PowerTask = new DrawTask(2) }));
            cards.Add("TTN_865t", new CardDef(new Power { PowerTask = ComplexTask.Create(new CustomTask((g,c,s,t,st) =>
            {
                int count = c.Opponent.HandZone.Count - c.HandZone.Count;
                for (int i = 0; i < count; i++) Generic.Draw(c);
            }), new DrawTask(2)) }));
            var sanitize = new CustomTask((g,c,s,t,st) => new DamageTask(c.Hero.Armor, EntityType.ALLMINIONS, true).Process(g,c,s,t,st));
            cards.Add("YOG_502", new CardDef(new Power { PowerTask = sanitize }));
            cards.Add("YOG_502t", new CardDef(new Power { PowerTask = ComplexTask.Create(new ArmorTask(3), sanitize) }));
            cards.Add("YOG_525", new CardDef(new Power { PowerTask = HandBuff(1) }));
            cards.Add("YOG_525t", new CardDef(new Power { PowerTask = HandBuff(2) }));
        }

        private static ISimpleTask HandBuff(int n) => new CustomTask((g,c,s,t,st) =>
        {
            foreach (Minion m in c.HandZone.OfType<Minion>())
            {
                Effects.Attack_N(n).ApplyTo(m); Effects.Health_N(n).ApplyTo(m);
            }
        });

        private static void AddOverheal(IDictionary<string, CardDef> cards)
        {
            cards.Add("ETC_334", new CardDef(new Power
            {
                PowerTask = new DamageTask(4, EntityType.SOURCE),
                Trigger = new Trigger(TriggerType.OVERHEAL) { TriggerSource = TriggerSource.SELF, SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 5) }
            }));
            cards.Add("WW_381", new CardDef(new Power
            {
                PowerTask = new DamageTask(4, EntityType.SOURCE),
                Trigger = new Trigger(TriggerType.OVERHEAL) { TriggerSource = TriggerSource.SELF, SingleTask = new DamageTask(2, EntityType.OP_MINIONS) }
            }));
        }
    }
}
