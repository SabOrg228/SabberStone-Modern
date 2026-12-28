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
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    public static class TitanCardsGen
    {
        public static string[] AbilityIds(string id)
        {
            switch(id)
            {
                case "TTN_092": return new[] { "TTN_092t1", "TTN_092t2", "TTN_092t3" };
                case "TTN_415": return new[] { "TTN_415t", "TTN_415t2", "TTN_415t3" };
                case "TTN_721": return new[] { "TTN_721t", "TTN_721t1", "TTN_721t2" };
                case "TTN_800": return new[] { "TTN_800t", "TTN_800t2", "TTN_800t3" };
                case "TTN_858": return new[] { "TTN_858t1", "TTN_858t2", "TTN_858t3" };
                case "TTN_903": return new[] { "TTN_903t", "TTN_903t2", "TTN_903t3" };
                case "TTN_960": return new[] { "TTN_960t2", "TTN_960t3", "TTN_960t4" };
                default: return TitansTitanCardsGen.AbilityIds(id);
            }
        }

        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards.Add("TTN_092", new CardDef(new Power { PowerTask = new WeaponTask("TTN_092t") }));
            cards.Add("TTN_092t", new CardDef());
            cards.Add("TTN_092e", new CardDef(new Power { PowerTask = new DrawTask() }));
            cards.Add("TTN_092e2", new CardDef(new Power { PowerTask = new SummonTask("TTN_092e2t", SummonSide.SPELL) }));
            cards.Add("TTN_092e3", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2),
                    new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.ADD, 1))
            }));
            cards.Add("TTN_415", new CardDef());
            cards.Add("TTN_721", new CardDef());
            cards.Add("TTN_858", new CardDef());
            cards.Add("TTN_903", new CardDef());
            cards.Add("TTN_800", new CardDef(new Power { Aura = new SwitchingAura(AuraType.HAND, SelfCondition.SpellsPlayedThisTurn(0), TriggerType.CAST_SPELL, Effects.ReduceCost(3)) { Condition = SelfCondition.IsSpell } }));
            cards.Add("TTN_960", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                Minion portal = Summon(c, "TTN_960t", s);
                s[GameTag.TAG_SCRIPT_DATA_NUM_1] = portal?.Id ?? 0;
            }) }));
            cards.Add("TTN_960t", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) {
                TriggerSource = TriggerSource.FRIENDLY, SingleTask = new CustomTask((g,c,s,t,st) =>
                    PortalDemons((Minion)s, "TTN_960t6")) } }));
            foreach(string id in new[] { "TTN_092e2t", "TTN_903t4", "TTN_960t5", "TTN_960t6" })
                cards.Add(id, new CardDef());
            foreach(string root in new[] { "TTN_092", "TTN_415", "TTN_721", "TTN_800", "TTN_858", "TTN_903", "TTN_960" })
                foreach(string id in AbilityIds(root)) cards.Add(id, new CardDef(new Dictionary<PlayReq,int> {
                    { PlayReq.REQ_LITERALLY_UNPLAYABLE, 0 } }));
        }

        private static Minion Summon(Controller c, string id, IEntity source)
        {
            if(c.BoardZone.IsFull) return null;
            Minion minion = (Minion)Entity.FromCard(c, Cards.FromId(id));
            Generic.SummonBlock(c.Game, minion, -1, source);
            return minion;
        }

        private static void PortalDemons(Minion portal, string id)
        {
            for(int i=0;i<2 && !portal.Controller.BoardZone.IsFull;i++)
            {
                Minion demon = (Minion)Entity.FromCard(portal.Controller, Cards.FromId(id));
                if(portal[GameTag.TAG_SCRIPT_DATA_NUM_2] != 0) {
                    Effects.Health_N(2).ApplyTo(demon); Effects.TauntEff.ApplyTo(demon);
                }
                // Power.log shows the right summon first, including when only one slot is free.
                int position = portal.Zone == portal.Controller.BoardZone
                    ? portal.ZonePosition + (i == 0 ? 1 : 0) : -1;
                Generic.SummonBlock(portal.Game, demon, position, portal);
            }
        }

        private static IPlayable DrawWhere(Controller c, System.Func<IPlayable,bool> predicate)
        {
            IPlayable[] pool = c.DeckZone.Where(predicate).ToArray();
            return pool.Length == 0 ? null : Generic.Draw(c, pool[c.Game.Random.Next(pool.Length)]);
        }

        internal static void OnHeroAttack(Hero hero)
        {
            // The enchantments follow the weapon when it is moved, copied, or equipped by a new hero.
            if (hero.Weapon?.AppliedEnchantments == null)
                return;

            foreach (Enchantment enchantment in hero.Weapon.AppliedEnchantments)
                if (enchantment.Card.Id == "TTN_092e" || enchantment.Card.Id == "TTN_092e2")
                    hero.Game.TaskQueue.Enqueue(enchantment.Power.PowerTask, hero.Controller, enchantment, null);
        }

        public static void UseAbility(Minion source, int index, ICharacter target)
        {
            if (TitansTitanCardsGen.Use(source, index, target)) return;
            Controller c = source.Controller;
            Game g = source.Game;
            switch(source.Card.Id)
            {
                case "TTN_092":
                    if (c.Hero.Weapon is Weapon weapon)
                    {
                        if (index == 3)
                            Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_092e3"), source, weapon);
                        else
                            Enchantment.GetInstance(c, source, weapon, Cards.FromId(index == 1 ? "TTN_092e" : "TTN_092e2"));
                    }
                    break;
                case "TTN_415":
                    if(index == 1) { Effects.Attack_N(2).ApplyTo(source); Effects.Health_N(2).ApplyTo(source);
                        DrawWhere(c, p => p.Card.Type == CardType.WEAPON); }
                    if(index == 2) { Effects.Attack_N(5).ApplyTo(source); Effects.Attack_N(5).ApplyTo(c.Hero, true); }
                    if(index == 3) { Effects.Health_N(5).ApplyTo(source); c.Hero.Armor += 5; }
                    Effects.Immune.ApplyTo(source, true);
                    Minion[] enemies = c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.IsDead).ToArray();
                    if(enemies.Length > 0) {
                        int attacks = source.NumAttacksThisTurn; bool exhausted = source.IsExhausted;
                        Generic.AttackBlock(c, source, enemies[g.Random.Next(enemies.Length)], true, false);
                        source.NumAttacksThisTurn = attacks; source.IsExhausted = exhausted;
                    }
                    break;
                case "TTN_721":
                    Minion[] friends = c.BoardZone.Where(m => m != source && !m.Untouchable && !m.IsDead).ToArray();
                    Minion repeat = friends.Length > 0 ? friends[g.Random.Next(friends.Length)] : null;
                    foreach(Minion receiver in repeat == null ? new[] {source} : new[] {source,repeat}) {
                        if(index == 1) {
                            Effects.Attack_N(2).ApplyTo(receiver); Effects.Health_N(1).ApplyTo(receiver);
                            ICharacter[] victims = c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.IsDead).Cast<ICharacter>()
                                .Concat(new[] {c.Opponent.Hero}).ToArray();
                            victims[g.Random.Next(victims.Length)].TakeDamage(receiver, 4);
                        }
                        if(index == 2) { Effects.Attack_N(1).ApplyTo(receiver); Effects.Health_N(2).ApplyTo(receiver); Generic.Draw(c); }
                        if(index == 3) { Effects.Health_N(3).ApplyTo(receiver); Effects.CantBeTargetedBySpellsAndHeroPowers.ApplyTo(receiver); }
                    }
                    break;
                case "TTN_800":
                    if(index == 1) {
                        foreach(ICharacter enemy in c.Opponent.BoardZone.Where(m => !m.Untouchable).Cast<ICharacter>().Concat(new[] {c.Opponent.Hero}).ToArray()) enemy.TakeDamage(source,3);
                        foreach(ICharacter friend in c.BoardZone.Where(m => !m.Untouchable).Cast<ICharacter>().Concat(new[] {c.Hero}).ToArray()) friend.TakeHeal(source,6);
                    }
                    if(index == 2) target.TakeDamage(source,20);
                    if(index == 3) for(int i=0;i<3;i++) DrawWhere(c, p => p.Card.Overload > 0);
                    break;
                case "TTN_858":
                    if(index == 1) for(int i=0;i<2;i++) {
                        IPlayable drawn = DrawWhere(c, p => p is Minion);
                        if(drawn != null && drawn.Zone == c.HandZone) {
                            Effects.SetAttack(2).ApplyTo(drawn); Effects.SetMaxHealth(2).ApplyTo(drawn); Effects.SetCost(2).ApplyTo(drawn);
                        }
                    }
                    if(index == 2) foreach(Minion m in c.BoardZone.Where(m => m != source && !m.Untouchable).ToArray()) {
                        Effects.Attack_N(2).ApplyTo(m); Effects.Health_N(2).ApplyTo(m);
                    }
                    if(index == 3) foreach(Minion m in c.Opponent.BoardZone.Where(m => !m.Untouchable).ToArray()) {
                        Effects.SetAttack(2).ApplyTo(m); Effects.SetMaxHealth(2).ApplyTo(m); m.Damage=0;
                    }
                    break;
                case "TTN_903":
                    if(index == 1) while(!c.HandZone.IsFull) { if(Generic.Draw(c) == null) break; }
                    if(index == 2) c.Hero.TakeFullHeal(source);
                    if(index == 3) c.UsedMana=0;
                    Summon(c,"TTN_903t4",source);
                    break;
                case "TTN_960":
                    Minion ownPortal = c.BoardZone.FirstOrDefault(m => m.Id == source[GameTag.TAG_SCRIPT_DATA_NUM_1] && m.Card.Id == "TTN_960t")
                        ?? c.BoardZone.FirstOrDefault(m => m.Card.Id == "TTN_960t");
                    if(ownPortal == null) break;
                    if(index == 1) foreach(Minion m in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => m != source && !m.Untouchable).ToArray()) {
                        m.Controller.BoardZone.Remove(m); m.Controller.SetasideZone.Add(m);
                    }
                    if(index == 2) PortalDemons(ownPortal,"TTN_960t5");
                    if(index == 3) ownPortal[GameTag.TAG_SCRIPT_DATA_NUM_2]=1;
                    break;
            }
        }
    }
}
