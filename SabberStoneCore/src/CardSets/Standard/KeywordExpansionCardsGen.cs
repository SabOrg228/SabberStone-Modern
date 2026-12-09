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
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
namespace SabberStoneCore.CardSets.Standard
{
    public static class KeywordExpansionCardsGen
    {
        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards.Add("BT_009t", new CardDef());
            cards.Add("BT_127e", new CardDef());
            cards.Add("BT_305e", new CardDef());
            cards.Add("BT_737e", new CardDef());
            cards.Add("CATA_133e", new CardDef());
            cards.Add("DEEP_006", new CardDef());
            cards.Add("DEEP_015e", new CardDef());
            cards.Add("EDR_272", new CardDef());
            cards.Add("EDR_471e", new CardDef());
            cards.Add("END_002e", new CardDef());
            cards.Add("GDB_457e1", new CardDef());
            cards.Add("MAW_026e", new CardDef());
            cards.Add("MIS_025t", new CardDef());
            cards.Add("MIS_025t1", new CardDef());
            cards.Add("MIS_300", new CardDef());
            cards.Add("MIS_300t", new CardDef());
            cards.Add("MIS_307t", new CardDef());
            cards.Add("MIS_307t1", new CardDef());
            cards.Add("MIS_712e", new CardDef());
            cards.Add("MIS_918e", new CardDef());
            cards.Add("MIS_918t", new CardDef());
            cards.Add("REV_930e", new CardDef());
            cards.Add("RLK_544t", new CardDef());
            cards.Add("RLK_554t", new CardDef());
            cards.Add("RLK_602", new CardDef());
            cards.Add("TIME_046e", new CardDef());

            cards.Add("TLC_101e", new CardDef());
            cards.Add("TLC_101t", new CardDef());
            cards.Add("TLC_443t", new CardDef());
            cards.Add("TOY_312t", new CardDef());
            cards.Add("TOY_340t", new CardDef());
            cards.Add("TOY_340t1", new CardDef());
            cards.Add("TOY_341t", new CardDef());
            cards.Add("TOY_351e1", new CardDef());
            cards.Add("TOY_351t", new CardDef());
            cards.Add("TOY_375t", new CardDef());
            cards.Add("TOY_380t", new CardDef());
            cards.Add("TOY_380t2", new CardDef());

            cards.Add("TOY_513e", new CardDef());
            cards.Add("TOY_513t", new CardDef());

            cards.Add("TOY_521e1", new CardDef());
            cards.Add("TOY_521t1", new CardDef());
            cards.Add("TOY_601t", new CardDef());
            cards.Add("TOY_601t2", new CardDef());
            cards.Add("TOY_604t", new CardDef());
            cards.Add("TOY_647e2", new CardDef());
            cards.Add("TOY_647e3", new CardDef());


            cards.Add("TOY_801t", new CardDef(new string[] { "TOY_801b", "TOY_801a" }, new SabberStoneCore.Enchants.Power()));
            cards.Add("TOY_811", new CardDef());
            cards.Add("TOY_811t", new CardDef());

            cards.Add("TOY_813t", new CardDef());
            cards.Add("TOY_828e4", new CardDef());
            cards.Add("TOY_828t", new CardDef());
            cards.Add("TOY_915e", new CardDef());
            cards.Add("TOY_915t", new CardDef());
            cards.Add("TSC_647e", new CardDef());
            cards.Add("TTN_077e", new CardDef());
            cards.Add("TTN_087e", new CardDef());
            cards.Add("TTN_471e", new CardDef());
            cards.Add("TTN_852e", new CardDef());
            cards.Add("TTN_852e2", new CardDef());
            cards.Add("TTN_921e", new CardDef());
            cards.Add("TTN_923e", new CardDef());
            cards.Add("WC_035e", new CardDef());
            cards.Add("WC_035e2", new CardDef());
            cards.Add("WON_146e", new CardDef());
            cards.Add("YOD_001b", new CardDef());
            cards.Add("YOD_001c", new CardDef());
            cards.Add("YOD_001t", new CardDef());
            cards.Add("YOD_001ts", new CardDef());
            cards.Add("YOD_003", new CardDef());
            cards.Add("YOD_005e", new CardDef());
            cards.Add("YOD_005ts", new CardDef());
            cards.Add("YOD_012ts", new CardDef());
            AddEffects(cards);
        }

        private static void AddEffects(IDictionary<string, CardDef> cards)
        {
            foreach (string id in new[] { "DRG_066", "DRG_073", "DRG_079", "DRG_310" }) cards[id] = new CardDef();
            cards.Add("TOY_312", new CardDef(new Power { Trigger = new Trigger(TriggerType.HONORABLE_KILL) {
                TriggerSource = TriggerSource.SELF, SingleTask = new DrawTask() } }));
            cards.Add("TOY_340", new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_CAST) {
                TriggerSource = TriggerSource.FRIENDLY, RemoveAfterTriggered = true, SingleTask = new CustomTask((g,c,s,t,st) => Buff(s, 2, 2)) } }));
            cards.Add("TOY_341", Targeted(new Power {
                TargetingCondition = new SelfCondition(p => ((Playable)p).HasPlayedHigherCostWhileHeld),
                PowerTask = new CustomTask((g,c,s,t,st) => { if (((Playable)s).HasPlayedHigherCostWhileHeld && t is ICharacter ch) ch.TakeDamage((IPlayable)s, 4); }) }, minion: false));
            cards.Add("TOY_351", new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) => {
                IPlayable[] beasts = c.DeckZone.Where(p => p is Minion m && m.IsRace(Race.BEAST)).ToArray();
                if (beasts.Length == 0) return;
                IPlayable beast = beasts[g.Random.Next(beasts.Length)]; g.OnRandomHappened(true);
                IPlayable drawn = Generic.Copy(c, s, beast, Zone.HAND);
                if (drawn?.Zone == c.HandZone) Effects.ReduceCost(3).ApplyTo(drawn);
            }) }));
            cards.Add("TOY_375", Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                if (!(t is Minion m)) return; m.IsFrozen = true; c.Hero.Armor += m.AttackDamage;
            }) }, enemy: true));
            cards.Add("TOY_380", new CardDef(new Power { DeathrattleTask = new SummonTask("TOY_380t2") }));
            cards.Add("TOY_513", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                Effects.Attack_N(1).ApplyTo(c.Hero, true); Effects.Windfury.ApplyTo(c.Hero, true);
            }) }));
            cards.Add("TOY_521", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TOY_521e", EntityType.SOURCE) }));
            cards.Add("TOY_521e", new CardDef(new Power { Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) {
                RemoveTrigger = (TriggerType.PLAY_CARD, null) } }));
            cards.Add("TOY_601", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) {
                TriggerSource = TriggerSource.FRIENDLY, SingleTask = new CustomTask((g,c,s,t,st) => {
                    if (c.BoardZone.IsFull) return;
                    Minion bot = (Minion)Entity.FromCard(c, Cards.FromId("TOY_601t2"));
                    Generic.SummonBlock(g, bot, -1, s);
                    ICharacter[] enemies = c.Opponent.BoardZone.GetAll().Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray();
                    ICharacter defender = enemies[g.Random.Next(enemies.Length)]; g.OnRandomHappened(true);
                    Generic.AttackBlock.Invoke(c, bot, defender, true, false);
                }) } }));
            cards.Add("TOY_604", new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) => {
                Minion[] mechs = c.BoardZone.GetAll().Where(m => m.IsRace(Race.MECHANICAL) && m.HasDeathrattle).ToArray();
                if (mechs.Length == 0) return;
                Minion selected = mechs[g.Random.Next(mechs.Length)]; g.OnRandomHappened(true);
                var stack = new TaskStack { Playables = new List<IPlayable> { selected } };
                new ActivateDeathrattleTask(EntityType.STACK).Process(g,c,s,t,stack);
            }) }));
            cards.Add("TOY_801", new CardDef(new[] { "TOY_801b", "TOY_801a" }, new Power()));
            cards.Add("TOY_801b", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                Generic.AddEnchantmentBlock(g, Cards.FromId("TOY_801e"), (IPlayable)s, (IPlayable)s);
            }) }));
            cards.Add("TOY_801e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            cards.Add("TOY_801a", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                IPlayable[] spells = c.DeckZone.Where(p => p.Card.Type == CardType.SPELL).ToArray();
                if (spells.Length > 0) { g.OnRandomHappened(true); Generic.Draw(c, spells[g.Random.Next(spells.Length)]); }
            }) }));
            cards.Add("TOY_813", Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                if (!(t is Minion m)) return; var source = (Minion)s;
                Generic.AddEnchantmentBlock(g, Cards.FromId("TOY_813e3"), source, m, source.AttackDamage, source.Health);
            }) }));
            cards.Add("TOY_813e3", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            cards.Add("TOY_828", new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) => {
                foreach (Minion m in c.HandZone.OfType<Minion>().Where(m => m.IsRace(Race.UNDEAD))) Buff(m, 2, 2);
            }) }));
            cards.Add("TOY_915", Targeted(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                if (t == null) return; Effects.Attack_N(2).ApplyTo(t, true); Effects.Immune.ApplyTo(t, true);
            }) }, friendly: true, race: Race.DEMON));
            cards.Add("MIS_025", new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION) {
                TriggerSource = TriggerSource.FRIENDLY, SingleTask = new CustomTask((g,c,s,t,st) => {
                    if (!(g.CurrentEventData.EventSource is Minion played) || played == s || played.AttackDamage != ((Minion)s).AttackDamage) return;
                    new SummonCopyTask(EntityType.EVENT_SOURCE).Process(g,c,s,t,st);
                }) } }));
            cards.Add("MIS_307", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                if (c.BoardZone.IsFull) return;
                var tiny = (Minion)Entity.FromCard(c, Cards.FromId("MIS_307t"));
                tiny.AttackDamage = ((Minion)s).AttackDamage; tiny.BaseHealth = ((Minion)s).Health;
                Generic.SummonBlock(g,tiny,-1,s);
            }) }));
            cards.Add("MIS_918", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.NumHolySpellsCast) }));
            cards.Add("CATA_133", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) {
                TriggerSource = TriggerSource.FRIENDLY, SingleTask = new CustomTask((g,c,s,t,st) => {
                    foreach (Minion m in c.BoardZone.GetAll().Where(m => m != s)) Buff(m,1,1);
                }) } }));
            cards.Add("EDR_471", new CardDef(new Power { Trigger = new Trigger(TriggerType.TAKE_DAMAGE) {
                TriggerSource = TriggerSource.SELF, SingleTask = new CustomTask((g,c,s,t,st) => { c.Hero.Armor++; Effects.Attack_N(1).ApplyTo(s); }) } }));
            cards.Add("MIS_712", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => { if (c.BaseMana >= 10) Buff(s,7,7); }) }));
            cards.Add("RLK_544", new CardDef(new Power { PowerTask = new SummonTask("RLK_544t",2) }));
            cards.Add("TIME_059", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++) {
                    var copy = (Minion)Entity.FromCard(c, ((Minion)s).Card);
                    copy.AttackDamage = 2; copy.BaseHealth = 1; Generic.SummonBlock(g, copy, -1, s);
                }
            }) }));
            cards.Add("TIME_605", new CardDef(new Power { PowerTask = new SummonCopyTask(EntityType.SOURCE) }));
            cards.Add("TOY_503", new CardDef(new Power { PowerTask = new SummonCopyTask(EntityType.SOURCE) }));
            // Forms retain the effect while losing their copy-producing keyword.
            foreach (string id in new[] { "TOY_312", "TOY_340", "TOY_341", "TOY_351", "TOY_375", "TOY_380", "TOY_513", "TOY_521", "TOY_601", "TOY_604", "TOY_801", "TOY_811", "TOY_813", "TOY_828", "TOY_915", "MIS_025", "MIS_300", "MIS_307", "MIS_918" })
                foreach (string form in SizeForms(id)) cards[form] = cards[id];
        }

        private static IEnumerable<string> SizeForms(string id)
        {
            // Exact native forms for this frozen snapshot (no runtime database access during loader initialization).
            switch (id) {
                case "TOY_340": return new[] { "TOY_340t1" };
                case "TOY_521": return new[] { "TOY_521t1" };
                case "MIS_025": return new[] { "MIS_025t", "MIS_025t1" };
                case "MIS_307": return new[] { "MIS_307t1" };
                default: return new[] { id + "t" };
            }
        }
        private static void Buff(IEntity entity, int attack, int health) { Effects.Attack_N(attack).ApplyTo(entity); Effects.Health_N(health).ApplyTo(entity); }
        private static CardDef Targeted(Power power, bool minion = true, bool enemy = false, bool friendly = false, Race race = Race.INVALID)
        {
            var req = new Dictionary<PlayReq,int> { {PlayReq.REQ_TARGET_IF_AVAILABLE,0} };
            if (minion) req[PlayReq.REQ_MINION_TARGET] = 0;
            if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
            if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
            if (race != Race.INVALID) req[PlayReq.REQ_TARGET_WITH_RACE] = (int)race;
            return new CardDef(req,power);
        }
    }
}
