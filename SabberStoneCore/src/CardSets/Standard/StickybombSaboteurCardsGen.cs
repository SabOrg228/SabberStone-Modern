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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
 internal static class StickybombSaboteurCardsGen
 {
  internal static void AddAll(IDictionary<string, CardDef> cards)
  {
   cards["CATA_186"]=new CardDef(new Power { PowerTask=new AddCardTo("CATA_186t",EntityType.OP_HAND) });
   cards["CATA_186t"]=new CardDef(new Power { Aura=new SabotageAura() });
   cards["WW_006"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) => {
    int first = 0;
    for (int i=0;i<2;i++) {
     var pool = c.Opponent.BoardZone.Where(m => !(m is Location) && !m.ToBeDestroyed).ToArray();
     if(pool.Length==0) break;
     g.OnRandomHappened(true); var hit=pool[g.Random.Next(pool.Length)];
     if(i==1 && hit.Id==first) M64.AddCopy(c,s,Cards.FromId("GAME_005"));
     first=hit.Id; Generic.DamageCharFunc.Invoke((IPlayable)s,hit,2,true);
     g.DeathProcessingAndAuraUpdate();
    }
   }) });
   cards["YOG_500"] = new CardDef(new Power {
    PowerTask = new ArmorTask(4),
    DeathrattleTask = new CustomTask((g,c,s,t,st) => {
     if(c.Hero.Armor<4) return;
     c.Hero.Armor-=4; M63.Summon(g,c,s,Cards.FromId("YOG_500"));
    })
   });
   cards["YOP_002"] = new CardDef(new Power { Aura = new AdaptiveEffect(new SelfCondition(p => p.Controller.Hero.NumAttacksThisTurn==0),GameTag.CANT_ATTACK) });
   cards["AV_147"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("AV_147e",EntityType.CONTROLLER) });
   cards["AV_147e"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) {
    SingleTask = new CustomTask((g,c,s,t,st) => {
     if(s[GameTag.TAG_SCRIPT_DATA_NUM_1]>=3) return;
     s[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
     var drawn=M74.DrawWhere(g,c,p=>p.Card.IsSecret);
     if(drawn!=null) Effects.SetCost(1).ApplyTo(drawn);
    })
   } });
   string[] spells={"AV_282","AV_282t2","AV_282t4"};
   string[] minions={"AV_282t","AV_282t3","AV_282t5"};
   for(int i=0;i<3;i++) {
    int rank=i;
    cards[spells[i]]=new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st)=> {
     M63.Summon(g,c,s,Cards.FromId(minions[rank]));
     if(rank<2) M64.AddCopy(c,s,Cards.FromId(spells[rank+1]));
    }) });
    cards[minions[i]]=new CardDef(new Power { Trigger = new Trigger(TriggerType.DEAL_DAMAGE) {
     TriggerSource=TriggerSource.SELF, SingleTask=new SetGameTagTask(GameTag.FROZEN, 1, EntityType.TARGET)
    } });
   }
   cards["BAR_315"] = new CardDef(new Dictionary<PlayReq,int> { {PlayReq.REQ_TARGET_IF_AVAILABLE,0},{PlayReq.REQ_MINION_TARGET,0},{PlayReq.REQ_ENEMY_TARGET,0} }, new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    if(!(s is Minion src) || !(t is Minion dst)) return;
    int atk=dst.AttackDamage<src.AttackDamage?0:(dst.AttackDamage-src.AttackDamage)/2+1;
    int hp=dst.Health<src.Health?0:(dst.Health-src.Health)/2+1;
    Effects.Attack_N(atk).ApplyTo(src); Effects.Health_N(hp).ApplyTo(src);
    Effects.Attack_N(-atk).ApplyTo(dst); Effects.Health_N(-hp).ApplyTo(dst);
   }) });
   string[] ranks={"BAR_880","BAR_880t","BAR_880t2"};
   for(int i=0;i<3;i++) {
    int rank=i;
    cards[ranks[i]]=new CardDef(new Power {
     Trigger=VolumeCardsGen.RankUp(ranks),
     PowerTask=new CustomTask((g,c,s,t,st)=> {
      var pool=c.BoardZone.Where(m=>!(m is Location)).ToList();
      int n=1+VolumeCardsGen.RankOf(c,rank);
      while(n-->0 && pool.Count>0) { g.OnRandomHappened(true); int k=g.Random.Next(pool.Count); M74.Enchant(g,s,pool[k],"BAR_880e"); pool.RemoveAt(k); }
     })
    });
   }
   cards["BAR_880e"]=new CardDef(new Power { Enchant=new Enchant(Effects.Attack_N(3)) });
   cards["BE_093"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    if(!(s is Minion src)) return;
    foreach(var dst in c.BoardZone.Where(m=>m!=src && Math.Abs(m.ZonePosition-src.ZonePosition)==1).ToArray()) {
     new ChangeEntityTask("BE_093",EntityType.TARGET).Process(g,c,s,dst,st);
     dst.AttackDamage=src.AttackDamage; dst.BaseHealth=src.Health; dst.Damage=0;
    }
   }) });
   cards["BT_214"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    var pool=c.HandZone.OfType<Minion>().Where(m=>m.IsRace(Race.BEAST)).ToList();
    for(int i=0;i<3 && pool.Count>0 && !c.BoardZone.IsFull;i++) { g.OnRandomHappened(true); int k=g.Random.Next(pool.Count); var m=pool[k];pool.RemoveAt(k);c.HandZone.Remove(m);Generic.SummonBlock(g,m,-1,s); }
   }) });
   cards["BT_323"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    var pool=c.DeckZone.ToList(); var offers=new List<IPlayable>();
    while(offers.Count<3 && pool.Count>0) { g.OnRandomHappened(true);int k=g.Random.Next(pool.Count);offers.Add(pool[k]);pool.RemoveAt(k); }
    DeckMechanics.ShowDeckCards(g,c,s,offers,(g2,c2,s2,picked,copy,others)=> { if(picked!=null) DeckMechanics.PutOnTop(c2,picked); });
   }) });
   cards["DED_524"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    int mask=c[LightOfTheNewMoonCardsGen.SpellSchoolsCast];
    while(mask!=0) { mask&=mask-1; new DrawTask().Process(g,c,s,t,st); }
   }) });
   cards["DEEP_013"]=new CardDef(new Power { PowerTask=ComplexTask.Create(new DamageTask(2,EntityType.ALLMINIONS,true),new AddEnchantmentTask("DEEP_013t",EntityType.CONTROLLER)) });
   cards["DEEP_013t"]=new CardDef(new Power { Trigger=new Trigger(TriggerType.TURN_START) { RemoveAfterTriggered=true, SingleTask=new CustomTask((g,c,s,t,st)=>new DamageTask(2,EntityType.ALLMINIONS,true).Process(g,c,((Enchantment)s).Creator,t,st)) } });
   cards["DEEP_028"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    for(int i=0;i<3;i++) { if(c.BaseMana<c[GameTag.MAXRESOURCES]) {c.BaseMana++;c.UsedMana++;} else M63.Summon(g,c,s,Cards.FromId("DEEP_028t")); }
   }) });
   cards["DEEP_028t"]=new CardDef();
   foreach(string id in new[]{"DMF_186","DMF_186a"}) {
    int cost=id=="DMF_186"?4:7;
    cards[id]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> { var card=M63.RandomCard(g,p=>p.Type==CardType.MINION && p.Cost==cost);if(card!=null) M63.Summon(g,c,s,card); }) });
   }
   cards["DMF_186"].Power.Trigger=MultiKeywordCardsGen.Corrupt("DMF_186a");
   cards["BE_EVENT_103"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    var first=Generic.Draw(c);var second=Generic.Draw(c);
    if(first?.Zone==c.HandZone && second?.Zone==c.HandZone) {
     first[(GameTag)90930]=second.Id;second[(GameTag)90930]=first.Id;
     Generic.AddEnchantmentBlock(g,Cards.FromId("BE_EVENT_103e"),(IPlayable)s,first);
     Generic.AddEnchantmentBlock(g,Cards.FromId("BE_EVENT_103e"),(IPlayable)s,second);
    }
   }) });
   cards["BE_EVENT_103e"]=new CardDef(new Power { Trigger=new Trigger(TriggerType.AFTER_PLAY_CARD) {
    TriggerSource=TriggerSource.FRIENDLY,
    SingleTask=new CustomTask((g,c,s,t,st)=> {
     if(s is Enchantment binding && binding.Target is IPlayable bound &&
      t?.Id==bound[(GameTag)90930] && bound.Zone==c.HandZone)
      new DiscardTask(EntityType.TARGET).Process(g,c,s,bound,st);
    })
   } });
   cards["CATA_307"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    c.Hero.Damage=Math.Max(0,c.Hero.BaseHealth-15);Generic.AddEnchantmentBlock(g,Cards.FromId("CATA_307e"),(IPlayable)s,c.Hero);
   }) });
   cards["CATA_307e"]=new CardDef(new Power { Trigger=new Trigger(TriggerType.HEAL) {
    TriggerSource=TriggerSource.ALL,
    SingleTask=new CustomTask((g,c,s,t,st)=> {
     if(g.CurrentEventData?.EventTarget==c.Hero && c.Hero.Damage==0 && s[GameTag.TAG_SCRIPT_DATA_NUM_1]==0) {
      s[GameTag.TAG_SCRIPT_DATA_NUM_1]=1;Generic.DamageCharFunc.Invoke((IPlayable)s,c.Opponent.Hero,15,false);
      // Power.log: the deferred enchantment leaves play after the damage trigger.
      RemoveEnchantmentTask.Task.Process(g,c,s,null);
     }
    })
   } });
   foreach(string id in new[]{"DMF_105","DMF_105t"}) {
    int count=id=="DMF_105"?1:2;
    cards[id]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> Secret(g,c,s,count)) });
   }
   cards["DMF_105"].Power.Trigger=MultiKeywordCardsGen.Corrupt("DMF_105t");
   cards["DMF_004"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=> {
    if(c.NumSpellsPlayedThisGame<10) return;
    g.OnRandomHappened(true); int roll=g.Random.Next(100);
    int result=roll<95?roll/19:5;
    s[(GameTag)90931]=result+1;
    Wheel(g,c,(IPlayable)s,result);
   }) });
   cards["DMF_004t1e"]=new CardDef(new Power { Enchant=new Enchant(Effects.ReduceCost(0)) { UseScriptTag=true, IsOneTurnEffect=true } });
   for(int i=0;i<6;i++) {int result=i;cards["DMF_004t"+(i+1)]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=>Wheel(g,c,(IPlayable)s,result)) });}
  }
  private static void Wheel(Game g,Controller c,IPlayable source,int result) {
   switch(result) {
    case 0:
     int n=c.NumSpellsPlayedThisGame;
     for(int i=0;i<n && !c.Hero.IsDead && !c.Opponent.Hero.IsDead;i++) new CastRandomSpellTask().Process(g,c,source,null);
     break;
    case 1:
     while(!c.HandZone.IsFull) {
      Card spell=M63.RandomCard(g,p=>p.Type==CardType.SPELL);
      if(spell==null) break;
      var added=M64.AddCopy(c,source,spell);if(added!=null) Generic.AddEnchantmentBlock(g,Cards.FromId("DMF_004t1e"),source,added,added.Cost);
     }
     break;
    case 2:
     foreach(var player in new[]{c,c.Opponent}) while(!player.BoardZone.IsFull) {
      Card minion=M63.RandomCard(g,p=>p.Type==CardType.MINION);if(minion==null) break;
      var before=player.BoardZone.Select(p=>p.Id).ToArray();
      M63.Summon(g,player,source,minion);
      if(player==c) foreach(var summoned in player.BoardZone.Where(p=>!before.Contains(p.Id))) Effects.Rush.ApplyTo(summoned);
     }
     break;
    case 3:
     for(int i=0;i<3;i++) {var pool=c.Opponent.BoardZone.Where(p=>!(p is Location)).ToList();if(pool.Count==0) break;
      var target=M74.RandomOf(g,pool);new ControlTask(EntityType.TARGET).Process(g,c,source,target);g.DeathProcessingAndAuraUpdate();}
     break;
    case 4:
     var victims=c.BoardZone.Concat(c.Opponent.BoardZone).Where(p=>p!=source && !(p is Location)).ToArray();
     int attack=victims.Sum(p=>p.AttackDamage),health=victims.Sum(p=>p.Health);
     foreach(var victim in victims) victim.Destroy();
     Effects.Attack_N(attack).ApplyTo(source);Effects.Health_N(health).ApplyTo(source);g.DeathProcessingAndAuraUpdate();
     break;
    case 5:
     // Rod of Roasting awards the caster the game at the historical 60-cast limit.
     for(int i=0;i<60 && !c.Hero.IsDead && !c.Opponent.Hero.IsDead;i++) {
      var pyro=(Spell)Entity.FromCard(c,Cards.FromId("EX1_279"));
      Generic.CastSpell(c,g,pyro,pyro.GetRandomValidTarget(),0);g.DeathProcessingAndAuraUpdate();
     }
     if(!c.Hero.IsDead && !c.Opponent.Hero.IsDead) c.Opponent.Hero.Destroy();
     break;
   }
  }
  private static void Secret(Game g,Controller c,IEntity s,int count) {
   if(count<=0 || c.SecretZone.IsFull) return;
   var offers=M64.DiscoverChoices(g,c,p=>p.IsSecret && !c.SecretZone.Any(x=>x.Card.Id==p.Id));
   if(offers.Length==0) return;
   Generic.CreateChoiceCards.Invoke(c,s,null,ChoiceType.GENERAL,ChoiceAction.CAST,offers,
    new CustomTask((g2,c2,s2,t2,st2)=>Secret(g2,c2,s2,count-1)));
  }
  internal sealed class SabotageAura : IAura {
   public IPlayable Owner {get;private set;}
   private readonly List<int> applied=new List<int>();
   private static readonly IEffect Cost=Effects.ReduceCost(-1);
   public void Activate(IPlayable owner) { var aura=new SabotageAura {Owner=owner};owner.OngoingEffect=aura;owner.Game.Auras.Add(aura); }
   public void Clone(IPlayable clone) { var aura=new SabotageAura {Owner=clone};aura.applied.AddRange(applied);clone.OngoingEffect=aura;clone.Game.Auras.Add(aura); }
   public void Update() {
    var wanted=Owner.Zone==Owner.Controller.HandZone ? Owner.Controller.HandZone.Where(p=>Math.Abs(p.ZonePosition-Owner.ZonePosition)==1).Select(p=>p.Id).ToArray() : Array.Empty<int>();
    foreach(int id in applied.Where(id=>!wanted.Contains(id)).ToArray()) {Cost.RemoveAuraFrom(Owner.Game.IdEntityDic[id]);applied.Remove(id);}
    foreach(int id in wanted.Where(id=>!applied.Contains(id))) {Cost.ApplyAuraTo(Owner.Game.IdEntityDic[id]);applied.Add(id);}
   }
   public void Remove() {foreach(int id in applied) Cost.RemoveAuraFrom(Owner.Game.IdEntityDic[id]);applied.Clear();Owner.Game.Auras.Remove(this);Owner.OngoingEffect=null;}
  }
 }
}

