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
using SabberStoneCore.Tasks.SimpleTasks;
using M = SabberStoneCore.CardSets.Standard.CoreMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class TitansTitanCardsGen
    {
        private static readonly ControlTask ReignOfChaos = new ControlTask(EntityType.TARGET);

        internal static string[] AbilityIds(string id) => id=="TTN_429" ? new[]{"TTN_429t","TTN_429t2","TTN_429t3"} :
            id=="TTN_075" ? new[]{"TTN_075t","TTN_075t2","TTN_075t3"} :
            id=="YOG_516" ? new[]{"YOG_516t","YOG_516t2","YOG_516t3"} : ShroomscavateCardsGen.AbilityIds(id);

        internal static void AddAll(IDictionary<string,CardDef> cards)
        {
            foreach(string id in new[]{"TTN_429","TTN_075","YOG_516"}) {
                cards[id]=new CardDef();
                foreach(string ability in AbilityIds(id)) cards[ability]=new CardDef(new Dictionary<PlayReq,int>{{PlayReq.REQ_LITERALLY_UNPLAYABLE,0}});
            }
        }
        internal static bool IsTargeted(string id,int ability) => id=="TTN_429" && ability<=2 ||
            id=="TTN_075" && ability==1 || id=="YOG_516" && ability==1 || ShroomscavateCardsGen.IsTargeted(id,ability);
        internal static bool ValidTarget(Minion source,int ability,ICharacter target)
        {
            if(ShroomscavateCardsGen.AbilityIds(source.Card.Id)!=null) return ShroomscavateCardsGen.ValidTarget(source,ability,target);
            if(!IsTargeted(source.Card.Id,ability)) return target==null;
            if(target==null || target.Game!=source.Game || target is Minion { Untouchable: true } || target.IsDead ||
                target.Controller!=source.Controller && (target.HasStealth || target.IsImmune)) return false;
            if(source.Card.Id=="TTN_075") return target is Hero || target.Zone==target.Controller.BoardZone;
            return target is Minion m && m.Zone==m.Controller.BoardZone &&
                (source.Card.Id=="TTN_429" && ability==1 ? m.Card[GameTag.TITAN]==0 : m.Controller!=source.Controller);
        }
        internal static bool Use(Minion source,int ability,ICharacter target)
        {
            Controller c=source.Controller; Game g=source.Game;
            switch(source.Card.Id) {
                case "TTN_429":
                    if(ability==1 && target is Minion m && !c.BoardZone.IsFull) {
                        Minion copy=(Minion)Generic.Copy(c,source,m,Zone.PLAY,summon:false);
                        Effects.Attack_N(2).ApplyTo(copy); Effects.Health_N(2).ApplyTo(copy);
                        Generic.SummonBlock(g,copy,-1,source);
                    }
                    if(ability==2 && target is Minion first) {
                        Remove(first);
                        M.ChooseEntities(c,source,c.Opponent.BoardZone.GetAll().Where(m=>!m.Untouchable && !m.HasStealth && !m.IsImmune),
                            new CustomTask((g2,c2,s2,t2,st2)=> { if(t2 is Minion second) Remove(second); Discover(g2,c2,s2); }));
                        if(c.Choice!=null) return true;
                    }
                    if(ability==3 && !c.BoardZone.IsFull) {
                        Card[] pool=Cards.FormatTypeCards(g.FormatType).Where(p=>p.Type==CardType.MINION && p.Cost==6).ToArray();
                        if(pool.Length>0) { Minion token=M.Summon(c,pool[g.Random.Next(pool.Length)].Id,source); if(token!=null){token.HasTaunt=true;token.HasLifeSteal=true;} }
                    }
                    Discover(g,c,source);
                    return true;
                case "TTN_075":
                    int used=0; for(int mask=source.TitanUsedAbilities;mask!=0;mask>>=1) used+=mask&1;
                    int n=1<<(used-1);
                    if(ability==1 && target!=null) target.TakeDamage(source,5*n);
                    if(ability==2) {
                        c.Opponent[M.NorgannonTaxUntil]=1; c.Opponent[M.NorgannonTax]+=n;
                    }
                    if(ability==3) for(int i=0;i<n;i++) g.TaskQueue.Enqueue(new CastRandomSpellTask(p=>p.Class==CardClass.MAGE && p.IsSecret),c,source,null);
                    return true;
                case "YOG_516":
                    if (ability == 1 && target is Minion victim && !c.BoardZone.IsFull)
                        ReignOfChaos.Process(g, c, source, victim);
                    if(ability==2) foreach(Minion attacker in c.Opponent.BoardZone.GetAll().Where(m=>!m.Untouchable).ToArray()) {
                        if(attacker.IsDead || attacker.Zone!=c.Opponent.BoardZone) continue;
                        Minion[] victims=c.Opponent.BoardZone.GetAll().Where(m=>m!=attacker && !m.Untouchable && !m.IsDead).ToArray();
                        if(victims.Length>0) Generic.AttackBlock(attacker.Controller,attacker,victims[g.Random.Next(victims.Length)],true,false);
                        g.DeathProcessingAndAuraUpdate();
                    }
                    if(ability==3) while(!c.HandZone.IsFull) M.Add(c,"YOG_514",source);
                    g.TaskQueue.Enqueue(new CastRandomSpellTask(),c,source,null);
                    g.TaskQueue.Enqueue(new CastRandomSpellTask(),c,source,null);
                    return true;
                default: return ShroomscavateCardsGen.Use(source,ability,target);
            }
        }
        private static void Remove(Minion m) { if(m.Zone==m.Controller.BoardZone) m.Controller.SetasideZone.Add(m.Controller.BoardZone.Remove(m)); }
        private static void Discover(Game g,Controller c,IEntity source)
        {
            Card[] options=RazorscaleCoreCardsGen.Pick(g,Cards.FormatTypeCards(g.FormatType)
                .Where(p=>p.Type==CardType.MINION && p.Rarity==Rarity.LEGENDARY),3);
            if(options.Length>0) Generic.CreateChoiceCards(c,source,null,ChoiceType.GENERAL,ChoiceAction.HAND,options,null);
        }
    }
}
