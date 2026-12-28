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
using M = SabberStoneCore.CardSets.Standard.CoreMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class RazorscaleCoreCardsGen
    {
        private static Dictionary<PlayReq,int> Target(bool enemy = false, bool optional = false)
        {
            var req = new Dictionary<PlayReq,int> { { optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 } };
            if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
            return req;
        }

        internal static void AddAll(IDictionary<string,CardDef> cards)
        {
            cards["TTN_924"] = new CardDef(); // Cost floor is evaluated last, from active board auras.
            cards["CORE_BT_781"] = new CardDef();
            cards["ETC_084"] = new CardDef();
            cards["REV_504"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => c.Hero[M.AlibiUntil] = 1) });
            cards["WC_021"] = new CardDef(Target(), new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                // A random cast can reach this spell after its selected target left play.
                if (!(t is Minion target) || target.ToBeDestroyed || target.Zone?.Type != Enums.Zone.PLAY)
                    return;
                int excess=Excess((IPlayable)s,target,Generic.SpellDamageAmount((Spell)s,6));
                if(excess>0) c.Hero.TakeDamage((IPlayable)s,excess);
            }) });
            cards["REV_369"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                var pool = c.Opponent.BoardZone.GetAll().Where(m => !m.Untouchable).ToList();
                var chosen=new List<Minion>();
                for (int i = 0; i < 3 && pool.Count > 0; i++) {
                    int k = g.Random.Next(pool.Count); Minion m = pool[k]; pool.RemoveAt(k);
                    chosen.Add(m);
                }
                int amount=Generic.SpellDamageAmount((Spell)s,6), excess=0;
                foreach(Minion m in chosen) excess+=Excess((IPlayable)s,m,amount);
                if(excess>0) c.Opponent.Hero.TakeDamage((IPlayable)s,excess);
            }) });
            cards["MAW_014"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => c.Opponent[M.EdgesUntil] = 1) });

            string[] eggs = { "DINO_410", "DINO_410t2", "DINO_410t3", "DINO_410t4", "DINO_410t5", "DINO_410t" };
            for (int i = 0; i < eggs.Length - 1; i++) {
                string next = eggs[i + 1];
                cards[eggs[i]] = new CardDef(new Power { DeathrattleTask = new SummonTask(next) });
            }
            cards["DINO_410t"] = new CardDef();

            // VAC_336 is deferred: its native Discover pool includes unimplemented Alterac heroes.
            cards["VAC_957"] = new CardDef(Target(optional:true), new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                if (!(t is Minion first) || first == s) return;
                s[(GameTag)90158] = first.Id;
                M.ChooseEntities(c,s,c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).Where(m => m != s && m != first && !m.Untouchable &&
                    (m.Controller == c || !m.HasStealth && !m.IsImmune)), new CustomTask((g2,c2,s2,t2,st2) => {
                    if (!(t2 is Minion second) || second == s2 || !g2.IdEntityDic.TryGetValue(s2[(GameTag)90158],out IPlayable p) || !(p is Minion a)) return;
                    if (a.Zone != a.Controller.BoardZone || second.Zone != second.Controller.BoardZone) return;
                    int atk = a.AttackDamage, hp = a.Health;
                    SetStats(a,second.AttackDamage,second.Health); SetStats(second,atk,hp);
                }));
            }) });
            Dictionary<PlayReq,int> bonusTarget=Target(true, true);
            bonusTarget[PlayReq.REQ_TARGET_HAS_BONUS_EFFECT]=0;
            cards["JAIL_101"] = new CardDef(bonusTarget, new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                if (!(s is Minion owner) || !(t is Minion victim)) return;
                bool[] present = { victim.HasDivineShield,victim.HasTaunt,victim.IsRush,victim.HasWindfury,
                    victim.CantBeTargetedBySpells,victim.Poisonous,victim.HasLifeSteal,victim[GameTag.REBORN] > 0 };
                int n = 0;
                for (int i=0;i<present.Length;i++) if(present[i]) {
                    BonusMechanics.Take(victim,i); BonusMechanics.Give(owner,i); n++;
                }
                Effects.Attack_N(n).ApplyTo(owner); Effects.Health_N(n).ApplyTo(owner);
            }) });
            cards["GDB_118"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                M.Add(c,"GDB_118t",s,0); M.Add(c,"GDB_118t2",s);
            }) });
            foreach (string star in new[] { "GDB_118t", "GDB_118t2" })
                cards[star] = new CardDef(new Dictionary<PlayReq,int> { { PlayReq.REQ_LITERALLY_UNPLAYABLE, 0 } });
            cards["GDB_119"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                string[] crew = Enumerable.Range(1,8).Select(i=>i==1 ? "GDB_471t" : "GDB_471t"+i).ToArray();
                M.Add(c,crew[g.Random.Next(8)],s);
                Card[] demons = Cards.FormatTypeCards(g.FormatType).Where(p=>p.Type==CardType.MINION && p.IsRace(Race.DEMON) && p.Cost<=3).ToArray();
                if(demons.Length>0) M.Add(c,demons[g.Random.Next(demons.Length)].Id,s);
                M.Add(c,crew[g.Random.Next(8)],s);
            }) });
            foreach (string id in Enumerable.Range(1,8).Select(i=>i==1 ? "GDB_471t" : "GDB_471t"+i))
                cards[id] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
                    // Expand from the played position through every contiguous Crewmate in the hand.
                    int pos = Math.Min(s[(GameTag)90159],c.HandZone.Count);
                    while(!c.BoardZone.IsFull && pos>0 && IsCrew(c.HandZone[pos-1])) {
                        var m=(Minion)c.HandZone.Remove(c.HandZone[pos-1]); pos--; Generic.SummonBlock(g,m,-1,s);
                    }
                    while(!c.BoardZone.IsFull && pos<c.HandZone.Count && IsCrew(c.HandZone[pos])) {
                        var m=(Minion)c.HandZone.Remove(c.HandZone[pos]); Generic.SummonBlock(g,m,-1,s);
                    }
                }) });
            Secrets(cards);
            Aya(cards);
            FabledCardsGen.AddAll(cards);
            TitansTitanCardsGen.AddAll(cards);
        }

        private static bool IsCrew(IPlayable p) => p.Card.Id.StartsWith("GDB_471t") && p is Minion;
        internal static void BeforeHandRemoval(IPlayable p) { if(IsCrew(p)) p[(GameTag)90159]=p.ZonePosition; }
        private static void SetStats(Minion m,int atk,int hp) { Effects.SetAttack(atk).ApplyTo(m); Effects.SetMaxHealth(hp).ApplyTo(m); m.Damage=0; }
        internal static int Excess(IPlayable s,Minion m,int amount) {
            int assigned=Math.Min(Math.Max(0,m.Health),amount);
            m.TakeDamage(s,assigned);
            return amount-assigned;
        }
        internal static Card[] Pick(Game g, IEnumerable<Card> cards,int n) {
            var pool=cards.ToList(); var picked=new List<Card>();
            while(pool.Count>0 && picked.Count<n) { int k=g.Random.Next(pool.Count); picked.Add(pool[k]); pool.RemoveAt(k); }
            return picked.ToArray();
        }

        private static void Secrets(IDictionary<string,CardDef> cards)
        {
            cards["REV_828"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION) {
                TriggerSource=TriggerSource.ENEMY,
                SingleTask=ComplexTask.Secret(new CustomTask((g,c,s,t,st)=> {
                    if(!(t is Minion m) || m.Zone!=m.Controller.BoardZone || m.Untouchable) return;
                    Controller owner=m.Controller; int pos=m.ZonePosition;
                    owner.SetasideZone.Add(owner.BoardZone.Remove(m));
                    Minion sack=M.Summon(owner,"REV_828t",s,pos);
                    if(sack!=null) sack[M.Kidnapped]=m.Id;
                })) } });
            cards["REV_828t"] = new CardDef(new Power { DeathrattleTask=new CustomTask((g,c,s,t,st)=> {
                if(!g.IdEntityDic.TryGetValue(s[M.Kidnapped],out IPlayable prisoner) || prisoner.Zone!=prisoner.Controller.SetasideZone) return;
                if(prisoner is Minion returned)
                {
                    if(returned.AppliedEnchantments != null)
                        for(int i=returned.AppliedEnchantments.Count-1;i>=0;i--)
                            returned.AppliedEnchantments[i].Remove();
                    Generic.ReturnToHandBlock.Invoke(returned.Controller, returned);
                }
                else
                {
                    prisoner.Zone.Remove(prisoner);
                    Generic.AddHandPhase(prisoner.Controller, prisoner);
                }
            }) });
            cards["REV_829"] = new CardDef(new Power { DeathrattleTask=new CustomTask((g,c,s,t,st)=> {
                Spell[] secrets=c.SecretZone.Where(p=>p.IsSecret).ToArray();
                if(secrets.Length>0) secrets[g.Random.Next(secrets.Length)][M.Soul]++;
            }) });
        }

        private static void Aya(IDictionary<string,CardDef> cards)
        {
            cards["JAIL_504"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=>
                Generic.CreateChoiceCards(c,s,null,ChoiceType.GENERAL,ChoiceAction.STACK,
                    new[]{Cards.FromId("JAIL_504t"),Cards.FromId("JAIL_504t2"),Cards.FromId("JAIL_504t3")},
                    new CustomTask((g2,c2,s2,t2,st2)=> {
                        int mode=t2.Card.Id=="JAIL_504t" ? 1 : t2.Card.Id=="JAIL_504t2" ? 2 : 3;
                        c2[M.CoinMode]=mode;
                        foreach(IPlayable coin in c2.HandZone.Concat(c2.DeckZone).Where(p=>p.Card.Id=="GAME_005" || p.Card.Id=="JAIL_504t" || p.Card.Id=="JAIL_504t2" || p.Card.Id=="JAIL_504t3").ToArray())
                            Generic.ChangeEntityBlock(c2,coin,Cards.FromId(M.CoinId(mode)),false);
                        for(int i=0;i<3;i++) M.Add(c2,M.CoinId(mode),s2);
                    }))) });
            cards["JAIL_504t"]=new CardDef(new Power {PowerTask=ComplexTask.Create(new TempManaTask(1),ComplexTask.SummonJadeGolem(SummonSide.SPELL))});
            cards["JAIL_504t2"]=new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                Generic.AddTempMana(c,1);
                Minion[] pool=c.Opponent.BoardZone.GetAll().Where(m=>!m.Untouchable).ToArray();
                if(pool.Length>0) Generic.DamageCharFunc((IPlayable)s,pool[g.Random.Next(pool.Length)],2,true);
            })});
            cards["JAIL_504t3"]=new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,st)=> {
                Generic.AddTempMana(c,1);
                Card[] components=new[]{"CFM_621t2","CFM_621t3","CFM_621t4","CFM_621t5","CFM_621t6","CFM_621t8","CFM_621t9","CFM_621t10","CFM_621t37"}.Select(Cards.FromId).ToArray();
                // Kazakus stores ingredients in the entity's script-data tags, consumed by its existing potion Power.
                Card[] chosen=Pick(g,components,2);
                if(chosen.Length==2 && !c.HandZone.IsFull) {
                    Card potion=Card.CreateKazakusPotion(Cards.FromId("CFM_621t"),chosen[0],chosen[1],g.History);
                    IPlayable p=Entity.FromCard(c,potion);
                    Generic.AddHandPhase(c,p);
                }
            })});
        }
    }
}
