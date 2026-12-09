// SPDX-License-Identifier: AGPL-3.0-or-later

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
 public static class OutcastCardsGen
 {
  public static void AddAll(IDictionary<string,CardDef> cards)
  {
   cards.Add("BT_480", new CardDef(new Power { PowerTask = Bonus(new DrawTask()) }));
   cards.Add("BT_491", new CardDef(new Power { PowerTask = ComplexTask.Create(new DrawTask(), Bonus(new DrawTask())) }));
   cards.Add("BT_601", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,stack) =>
   {
    bool outcast=SelfCondition.IsOutcast.Eval((IPlayable)s);
    for(int i=0;i<3;i++)
    {
     var drawn=Generic.Draw(c);
     if(outcast && drawn?.Zone==c.HandZone) Effects.ReduceCost(3).ApplyTo(drawn);
    }
   }) }));
   cards.Add("VAC_928", new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,stack) =>
   {
    bool outcast=SelfCondition.IsOutcast.Eval((IPlayable)s);
    for(int i=0;i<3;i++) Generic.Draw(c);
    if(!outcast) for(int i=0;i<3;i++) Generic.Draw(c.Opponent);
   }) }));
   cards.Add("CORE_BT_480",cards["BT_480"]);
   cards.Add("CORE_BT_491",cards["BT_491"]);
   cards.Add("BT_801", Targeted(new Power {
    Aura=new AdaptiveCostEffect(p=>1,EffectOperator.SET,SelfCondition.IsOutcastPosition),
    PowerTask=new DamageTask(3,EntityType.TARGET,true) }));
   cards.Add("CORE_BT_801",cards["BT_801"]);
   cards.Add("SW_452",Targeted(new Power { PowerTask=ComplexTask.Create(
    new ConditionTask(EntityType.SOURCE,SelfCondition.IsOutcast),
    new FlagTask(true,new DamageTask(5,EntityType.TARGET,true)),
    new FlagTask(false,new DamageTask(3,EntityType.TARGET,true))) }));
   cards.Add("DMF_227",new CardDef(new Power { PowerTask=Bonus(new DamageTask(1,EntityType.ENEMIES)) }));
   cards.Add("CATA_533",new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,stack)=>
   {
    stack=stack??new TaskStack();
    int repeats=SelfCondition.IsOutcast.Eval((IPlayable)s)?2:1;
    for(int i=0;i<repeats;i++)
    {
     var board=c.Opponent.BoardZone.GetAll().Where(m=>!m.Card.Untouchable).ToArray();
     if(board.Length==0) break;
     stack.Playables=new IPlayable[] {board.First(),board.Last()}.ToList();
     new DamageTask(5,EntityType.STACK,true).Process(g,c,s,t,stack);
     g.DeathProcessingAndAuraUpdate();
    }
   }) }));
   cards.Add("TOY_640",Targeted(new Power { PowerTask=new CustomTask((g,c,s,t,stack)=>
   {
    stack=stack??new TaskStack();
    if(SelfCondition.IsOutcast.Eval((IPlayable)s)) s[GameTag.LIFESTEAL]=1;
    var minion=(Minion)t;
    var neighbors=minion.Controller.BoardZone.Where(m=>m!=minion&&System.Math.Abs(m.ZonePosition-minion.ZonePosition)==1).Cast<IPlayable>().ToList();
    int health=minion.Health;
    int dealt=Generic.DamageCharFunc.Invoke((IPlayable)s,minion,5,true);
    int excess=System.Math.Max(0,dealt-health);
    if(excess>0) {stack.Playables=neighbors; new DamageTask(excess,EntityType.STACK).Process(g,c,s,t,stack);}
   }) }));
   cards.Add("BT_490",new CardDef(new Dictionary<PlayReq,int> {
    {PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0},{PlayReq.REQ_ENEMY_TARGET,0} },
    new Power {PowerTask=ComplexTask.Create(new SilenceTask(EntityType.TARGET),Bonus(new DrawTask()))}));
   cards.Add("JAM_020",new CardDef(new Dictionary<PlayReq,int> {
    {PlayReq.REQ_TARGET_IF_AVAILABLE,0},{PlayReq.REQ_MINION_TARGET,0} },
    new Power {TargetingCondition=SelfCondition.IsOutcastPosition,
     PowerTask=Bonus(new ReturnHandTask(EntityType.TARGET))}));
   cards.Add("LEG_CS3_017",new CardDef(new Power {PowerTask=Bonus(new CustomTask((g,c,s,t,stack)=>
    Effects.Attack_N(3).ApplyTo(c.Hero,true)))}));
   cards.Add("BT_814",new CardDef(new Power {PowerTask=Bonus(new CustomTask((g,c,s,t,stack)=>
    Effects.Immune.ApplyTo(s,true)))}));
   cards.Add("TIME_021",new CardDef(new Power {PowerTask=Bonus(new AddEnchantmentTask("TRL_302e",EntityType.HERO))}));
   cards.Add("BAR_333",new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,stack)=>
   {
    var minion=(Minion)s;
    if(SelfCondition.IsOutcast.Eval(minion)) Effects.Immune.ApplyTo(minion,true);
    var enemies=c.Opponent.BoardZone.GetAll().Where(m=>!m.Card.Untouchable).ToArray();
    if(enemies.Length==0) return;
    var eventData=g.CurrentEventData;
    int attacks=minion.NumAttacksThisTurn;
    bool exhausted=minion.IsExhausted;
    foreach(var enemy in new[] {enemies.First(),enemies.Last()})
    {
     if(minion.Zone!=c.BoardZone || minion.ToBeDestroyed) break;
     if(enemy.Zone!=c.Opponent.BoardZone || enemy.ToBeDestroyed) continue;
     if(Generic.AttackBlock.Invoke(c,minion,enemy,true,false))
      c.NumOptionsPlayedThisTurn--;
     // Card-driven attacks do not spend the minion's ordinary attack allowance.
     minion.NumAttacksThisTurn=attacks;
     minion.IsExhausted=exhausted;
     g.CurrentEventData=eventData;
    }
   })}));
   cards.Add("SCH_705t",new CardDef());
   cards.Add("BT_036t",new CardDef());
   cards.Add("SCH_705",new CardDef(new Power {PowerTask=Bonus(new SummonTask("SCH_705t",2))}));
   cards.Add("ETC_411",new CardDef(new Power {PowerTask=ComplexTask.Create(
    new SummonTask("BT_036t",2),Bonus(new SummonTask("BT_036t")))}));
   cards.Add("WW_406",new CardDef(new Power {PowerTask=Bonus(new SummonCopyTask(EntityType.SOURCE))}));
   cards.Add("TSC_217",new CardDef(new Power {PowerTask=Bonus(new CustomTask((g,c,s,t,stack)=>
   {
    if(c.HandZone.IsEmpty) return;
    var edges=new[] {c.HandZone.First(),c.HandZone.Last()};
    foreach(var p in edges) Effects.ReduceCost(1).ApplyTo(p);
   }))}));
   cards.Add("SCH_356",new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,stack)=>
   {
    bool outcast=SelfCondition.IsOutcast.Eval((IPlayable)s);
    new MoveToDeck(EntityType.HAND).Process(g,c,s,t);
    for(int i=0;i<4;i++) Generic.Draw(c);
    if(!outcast) return;
    new MoveToDeck(EntityType.OP_HAND,true).Process(g,c,s,t);
    for(int i=0;i<4;i++) Generic.Draw(c.Opponent);
   })}));
   cards.Add("SCH_702",new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,stack)=>
   {
    var demons=c.HandZone.OfType<Minion>().Where(m=>m.IsRace(Race.DEMON)).ToArray();
    if(demons.Length==0) return;
    int lowest=demons.Min(m=>m.Cost);
    var eligible=demons.Where(m=>m.Cost==lowest).ToArray();
    var original=eligible[g.Random.Next(eligible.Length)];
    g.OnRandomHappened(eligible.Length>1);
    var copy=Generic.Copy(c,s,original,Zone.HAND);
    if(SelfCondition.IsOutcast.Eval((IPlayable)s))
    {
     new Enchant(Effects.AttackHealth_N(1)).ActivateTo(original);
     if(copy!=null) new Enchant(Effects.AttackHealth_N(1)).ActivateTo(copy);
    }
   })}));
   cards.Add("BAR_328",new CardDef(new Power {PowerTask=Bonus(new CustomTask((g,c,s,t,stack)=>
   {
    for(int i=0;i<2;i++) DrawMatching(c,p=>p is Minion && p.Card[GameTag.DEATHRATTLE]>0);
   }))}));
   cards.Add("SCH_422",new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,stack)=>
    DrawMatching(c,p=>p.Card[GameTag.OUTCAST]>0))}));
   cards.Add("WW_408",new CardDef(new Power {PowerTask=new CustomTask((g,c,s,t,stack)=>
   {
    var drawn=DrawMatching(c,p=>p.Card[GameTag.OUTCAST]>0);
    if(drawn?.Zone!=c.HandZone) return;
    // Adjacent swaps retain the order and modifications of every other card.
    while(drawn.ZonePosition>0) c.HandZone.Swap(drawn,c.HandZone[drawn.ZonePosition-1]);
   })}));
  }
  private static IPlayable DrawMatching(Controller c,System.Func<IPlayable,bool> predicate)
  {
   var eligible=c.DeckZone.Where(predicate).ToArray();
   if(eligible.Length==0) return null;
   var chosen=eligible[c.Game.Random.Next(eligible.Length)];
   c.Game.OnRandomHappened(eligible.Length>1);
   return Generic.Draw(c,chosen);
  }
  private static CardDef Targeted(Power power) => new CardDef(new Dictionary<PlayReq,int> {
   {PlayReq.REQ_TARGET_TO_PLAY,0},{PlayReq.REQ_MINION_TARGET,0} },power);
  private static ISimpleTask Bonus(ISimpleTask task) => ComplexTask.Create(
   new ConditionTask(EntityType.SOURCE,SelfCondition.IsOutcast),new FlagTask(true,task));
 }
}
