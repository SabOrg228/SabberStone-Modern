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
using M = SabberStoneCore.CardSets.Standard.CoreMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class FabledCardsGen
    {
        internal const GameTag AuraTurns = (GameTag)90160, DoubleSpell = (GameTag)90161;
        internal static Card[] ObjectiveCards() => new[] { Objective("TIME_009t1_objective", -90160), Objective("TIME_009t2_objective", -90161) };
        private static Card Objective(string id,int asset) => new Card(id,asset,new[] {
            new Tag(GameTag.CARDNAME,id),new Tag(GameTag.CARDTYPE,(int)CardType.ENCHANTMENT),
            new Tag(GameTag.CLASS,(int)CardClass.PALADIN),new Tag(GameTag.CARD_SET,(int)CardSet.TIME_TRAVEL)
        },new Dictionary<PlayReq,int>(),new string[0],new Tag[0]);
        internal static void AddAll(IDictionary<string,CardDef> cards)
        {
            LocationMechanics.Untargeted("TIME_211t1", "TIME_211t1t");
            LocationMechanics.Targets("TIME_211t2", (l,t) => t.Controller == l.Controller);
            LocationMechanics.Targets("TIME_211t2t", (l,t) => t.Controller == l.Controller);
            cards["TIME_875"] = new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                IPlayable king=c.Opponent.HandZone.FirstOrDefault(p=>p.Card.Id=="TIME_875t");
                if(king==null) return;
                c.Opponent.GraveyardZone.Add(c.Opponent.HandZone.Remove(king));
                c.Opponent.Hero.Damage += (c.Opponent.Hero.Health + 1)/2;
            })});
            cards["TIME_875t"] = new CardDef(new Power {Trigger=new Trigger(TriggerType.START_OF_GAME) {
                SingleTask=new CustomTask((g,c,s,t,st)=> {
                    if(s is IPlayable king && king.Zone!=null) {
                        king.Zone.Remove(king); king.Controller=c.Opponent; c.Opponent.DeckZone.AddAtRandomPosition(king);
                    }
                }) }, PowerTask=new CustomTask((g,c,s,t,st)=> {
                Generic.Draw(c);
                if(s is Minion m && m.Zone==c.BoardZone) {
                    c.BoardZone.Remove(m); m.ResetAttributes(); c.DeckZone.Add(m); c.DeckZone.Shuffle();
                }
            })});
            cards["TIME_875t1"] = new CardDef(new Power {Trigger=new Trigger(TriggerType.AFTER_ATTACK) {
                TriggerSource=TriggerSource.HERO, SingleTask=new CustomTask((g,c,s,t,st)=> {
                    foreach(Controller owner in new[]{c,c.Opponent}) {
                        IPlayable[] legends=owner.DeckZone.Where(p=>p.Card.Rarity==Rarity.LEGENDARY).ToArray();
                        if(legends.Length>0) Generic.Draw(owner,legends[g.Random.Next(legends.Length)]);
                    }
                }) }});
            cards["TIME_609"] = new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                int repeats=1+Sisters(c,"TIME_609t1","TIME_609t2");
                for(int i=0;i<repeats;i++) foreach(ICharacter enemy in c.Opponent.BoardZone.GetAll().Where(m=>!m.Untouchable)
                    .Cast<ICharacter>().Concat(new[]{c.Opponent.Hero}).ToArray()) enemy.TakeDamage((IPlayable)s,2);
            })});
            cards["TIME_609t1"] = new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                for(int i=0;i<1+Sisters(c,"TIME_609","TIME_609t2");i++)
                    g.TaskQueue.Enqueue(new DiscoverTask(CardType.SPELL),c,s,null);
            })});
            cards["TIME_609t2"] = new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                int n=1+Sisters(c,"TIME_609","TIME_609t1");
                foreach(IPlayable p in c.DeckZone.Where(p=>p is Minion))
                    Generic.AddEnchantmentBlock(g,Cards.FromId("TIME_609t2e"),(IPlayable)s,p,n);
            })});
            cards["TIME_609t2e"] = new CardDef(new Power {Enchant=new Enchant(Effects.Attack_N(1),Effects.Health_N(1)) {UseScriptTag=true}});
            cards["TIME_009"] = new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                foreach(IPlayable p in c.DeckZone.Where(p=>p.Card[(GameTag)3429]>0 && p is Spell)
                    .GroupBy(p=>p.Card.Id).Select(a=>a.First()).ToArray()) {
                    c.DeckZone.Remove(p); Generic.CastSpell(c,g,(Spell)p,null,0);
                }
            })});
            foreach(string id in new[]{"TIME_009t1","TIME_009t2"}) {
                cards[id]=new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                    // Objective persists as a controller enchantment, so cloning reconstructs its trigger.
                    Generic.AddEnchantmentBlock(g,Cards.FromId(s.Card.Id+"_objective"),(IPlayable)s,c,3);
                })});
                bool healing=id=="TIME_009t1";
                cards[id+"_objective"]=new CardDef(new Power {Trigger=new Trigger(TriggerType.TURN_END) {
                    TriggerSource=TriggerSource.FRIENDLY, SingleTask=new CustomTask((g,c,s,t,st)=> {
                        if(healing) {
                            foreach(ICharacter p in c.BoardZone.GetAll().Cast<ICharacter>().Concat(new[]{c.Hero})) p.TakeHeal((IPlayable)s,4);
                        } else {
                            Minion[] pool=c.BoardZone.GetAll().Where(m=>!m.Untouchable).ToArray();
                            if(pool.Length>0) {
                                Minion m=pool[g.Random.Next(pool.Length)];
                                Generic.AddEnchantmentBlock(g,Cards.FromId("TIME_009t2e"),(IPlayable)s,m);
                                m.HasDivineShield=true;
                            }
                        }
                        if(--s[GameTag.TAG_SCRIPT_DATA_NUM_1]<=0) ((Enchantment)s).Remove();
                    }) }});
            }
            cards["TIME_009t2e"]=new CardDef(new Power {Enchant=new Enchant(Effects.AttackHealth_N(4))});
            cards["TIME_211"]=new CardDef(new[] {"TIME_211a","TIME_211b"}, new Power());
            cards["TIME_211a"]=Empower("TIME_211t2","TIME_211t2t","TIME_211t1","TIME_211t1t");
            cards["TIME_211b"]=Empower("TIME_211t1","TIME_211t1t","TIME_211t2","TIME_211t2t");
            foreach(string id in new[]{"TIME_211t1","TIME_211t1t"}) {
                bool doubled=id.EndsWith("t1t");
                cards[id]=new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                    Card[] pool=Cards.FormatTypeCards(g.FormatType).Where(p=>p.Type==CardType.SPELL).ToArray();
                    while(!c.HandZone.IsFull && pool.Length>0) {
                        IPlayable spell=EmeraldDreamMechanics.AddTemporary(g,c,s,pool[g.Random.Next(pool.Length)]);
                        if(doubled && spell!=null) spell[DoubleSpell]=1;
                    }
                })});
            }
            foreach(string id in new[]{"TIME_211t2","TIME_211t2t"}) {
                bool doubled=id.EndsWith("t2t");
                cards[id]=new CardDef(new Dictionary<PlayReq,int>{{PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0},{PlayReq.REQ_FRIENDLY_TARGET,0}},
                    new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                        if(!(t is Minion m) || c.BoardZone.IsFull) return;
                        Minion copy=(Minion)Generic.Copy(c,s,m,Zone.PLAY,summon:false);
                        if(doubled) { Effects.Attack_N(m.AttackDamage).ApplyTo(copy); Effects.Health_N(m.Health).ApplyTo(copy); }
                        Generic.SummonBlock(g,copy,-1,s);
                    })});
            }
        }
        private static int Sisters(Controller c,params string[] ids) => ids.Count(id=>c.PlayHistory.Any(p=>p.SourceCard.Id==id));
        private static CardDef Empower(string from,string to,params string[] destroy) => new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
            foreach(IPlayable p in c.DeckZone.Concat(c.HandZone).Concat(c.BoardZone).ToArray()) {
                if(p.Card.Id==from) Generic.ChangeEntityBlock(c,p,Cards.FromId(to),false);
                else if(destroy.Contains(p.Card.Id)) {
                    if(p is Minion m && p.Zone==c.BoardZone) m.ToBeDestroyed=true;
                    else { p.Zone.Remove(p); c.GraveyardZone.Add(p); }
                }
            }
        })});
    }
}
