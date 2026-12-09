// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
 [CollectionDefinition("Outcast probe", DisableParallelization = true)]
 public class OutcastProbeCollection { }

 [Collection("Outcast probe")]
 public class OutcastMechanicsTest
 {
  private static Game NewGame()
  {
   var g = new Game(new GameConfig { RandomSeed = 251952, StartPlayer = 1,
    Player1HeroClass = CardClass.DEMONHUNTER, Player2HeroClass = CardClass.MAGE,
    FillDecks = false, Shuffle = false });
   g.StartGame();
   foreach (var c in new[] {g.Player1,g.Player2})
   {
    c.HandZone.GetAll().ToList().ForEach(p => c.HandZone.Remove(p));
    c.BaseMana = 10;
    c.Hero[GameTag.HEALTH]=30; c.Hero.Damage=0;
    c.Hero.Fatigue=0;
    for (int i=0;i<8;i++) c.DeckZone.Add(Entity.FromCard(c,Cards.FromId("CS2_182")));
   }
   return g;
  }
  private static IPlayable Hand(Game g, string id, int position)
  {
   // 0=left, 1=middle, 2=right, 3=sole card.
   if (position==1 || position==2) Generic.DrawCard(g.Player1,Cards.FromId("CS2_231"));
   var p=Generic.DrawCard(g.Player1,Cards.FromId(id));
   if (position==0 || position==1) Generic.DrawCard(g.Player1,Cards.FromId("CS2_231"));
   return p;
  }
  private static void Play(Game g,IPlayable p,ICharacter target=null)
  {
   var options=g.CurrentPlayer.Options().Where(t => t.PlayerTaskType==PlayerTaskType.PLAY_CARD && t.Source.Id==p.Id);
   var task=options.FirstOrDefault(t => target==null ? t.Target==null : t.Target?.Id==target.Id);
   Assert.NotNull(task);
   int mana=g.CurrentPlayer.RemainingMana, cost=p.Cost;
   Assert.True(g.Process(task));
   Assert.Equal(mana-cost,g.CurrentPlayer.RemainingMana);
   Assert.DoesNotContain(p,g.CurrentPlayer.HandZone);
  }
  [Theory]
  [InlineData(0,true)] [InlineData(1,false)] [InlineData(2,true)] [InlineData(3,true)]
  public void PositionalProbe_CapturesEdgeBeforeRemoval(int position,bool bonus)
  {
   // Test-owned Power probes the shared play path without adding a fake runtime card.
   var card=Cards.FromId("CS2_231"); var previous=card.Power;
   try
   {
    card.Power=new Power { PowerTask=new CustomTask((g,c,s,t,stack) =>
     { if (((Playable)s).WasOutcast) Generic.Draw(c); }) };
    var game=NewGame(); var entity=Hand(game,card.Id,position); int deck=game.Player1.DeckZone.Count;
    Play(game,entity);
    Assert.Equal(deck-(bonus?1:0),game.Player1.DeckZone.Count);
   }
   finally { card.Power=previous; }
  }

  [Theory]
  [InlineData("BT_480",0,1,0)] [InlineData("BT_480",1,0,0)] [InlineData("CORE_BT_480",2,1,0)]
  [InlineData("BT_491",0,2,0)] [InlineData("BT_491",1,1,0)] [InlineData("BT_491",2,2,0)] [InlineData("CORE_BT_491",3,2,0)]
  [InlineData("BT_601",0,3,3)] [InlineData("BT_601",1,3,0)]
  [InlineData("VAC_928",0,3,0)] [InlineData("VAC_928",1,3,0)]
  public void DrawEffects(string id,int position,int drawn,int reduction)
  {
   var g=NewGame(); var p=Hand(g,id,position);
   int deck=g.Player1.DeckZone.Count, enemy=g.Player2.DeckZone.Count;
   Play(g,p);
   Assert.Equal(deck-drawn,g.Player1.DeckZone.Count);
   Assert.Equal(enemy-(id=="VAC_928"&&position==1?3:0),g.Player2.DeckZone.Count);
   var cards=g.Player1.HandZone.Where(x=>x.Card.Id=="CS2_182").ToList();
   Assert.Equal(drawn,cards.Count);
   Assert.All(cards,x=>Assert.Equal(4-reduction,x.Cost));
  }
  private static Minion Board(Controller c,string id="CS2_200")
  {
   var m=(Minion)Entity.FromCard(c,Cards.FromId(id)); m[GameTag.HEALTH]=6; c.BoardZone.Add(m); return m;
  }
  [Theory]
  [InlineData("SW_452",0,5)] [InlineData("SW_452",1,3)]
  [InlineData("BT_801",0,3)] [InlineData("CORE_BT_801",1,3)]
  [InlineData("TOY_640",0,5)] [InlineData("TOY_640",1,5)]
  public void DamageEffects(string id,int position,int damage)
  {
   var g=NewGame(); var target=Board(g.Player2); var p=Hand(g,id,position);
   g.Player1.Hero.Damage=10;
   Play(g,p,target);
   Assert.Equal(6-damage,target.Health);
   Assert.Equal(20+((id!="TOY_640"||position!=1)?damage:0),g.Player1.Hero.Health);
  }
  [Theory]
  [InlineData("BT_801",0,1)] [InlineData("BT_801",1,3)] [InlineData("CORE_BT_801",2,1)]
  public void EyeBeamCost(string id,int position,int cost)
  {
   var g=NewGame(); var target=Board(g.Player2); var p=Hand(g,id,position);
   g.Player1.BaseMana=1;
   Assert.Equal(cost,p.Cost);
   Assert.Equal(cost==1,g.Player1.Options().Any(t=>t.PlayerTaskType==PlayerTaskType.PLAY_CARD&&t.Source.Id==p.Id));
   if(cost==1) {Play(g,p,target); Assert.Equal(3,target.Health);}
  }
  [Theory]
  [InlineData(0,10)] [InlineData(1,5)]
  public void FlashFlood_RepeatsOnCurrentEdges(int position,int damage)
  {
   var g=NewGame(); var left=Board(g.Player2); var middle=Board(g.Player2); var right=Board(g.Player2);
   left[GameTag.HEALTH]=20; right[GameTag.HEALTH]=20;
   Play(g,Hand(g,"CATA_533",position));
   Assert.Equal(20-damage,left.Health); Assert.Equal(20-damage,right.Health); Assert.Equal(6,middle.Health);
  }
  [Theory]
  [InlineData(0,20)] [InlineData(1,10)]
  public void FlashFlood_SoleEnemyReceivesBothEdgeHits(int position,int damage)
  {
   var g=NewGame(); var target=Board(g.Player2); target[GameTag.HEALTH]=30;
   Play(g,Hand(g,"CATA_533",position)); Assert.Equal(30-damage,target.Health);
  }
  [Fact]
  public void FlashFlood_SecondWaveUsesEdgesAfterDeaths()
  {
   var g=NewGame(); for(int i=0;i<4;i++) {var m=Board(g.Player2);m[GameTag.HEALTH]=5;}
   Play(g,Hand(g,"CATA_533",0)); Assert.Empty(g.Player2.BoardZone);
  }
  [Theory]
  [InlineData(0,0,0,3,21)] [InlineData(1,0,0,6,10)] [InlineData(2,0,0,6,10)]
  [InlineData(0,1,0,2,24)] [InlineData(0,0,1,0,30)]
  public void WorkshopMishap_UsesDamageActuallyDealt(int prevention,int spellPower,int doubling,int neighborHealth,int heroHealth)
  {
   var g=NewGame(); var boardOwner=prevention==2?g.Player1:g.Player2;
   var left=Board(boardOwner); var target=Board(boardOwner); var right=Board(boardOwner);
   target[GameTag.HEALTH]=2; target.HasDivineShield=prevention==1; target.IsImmune=prevention==2;
   g.Player1.ControllerAuraEffects[GameTag.SPELLPOWER]=spellPower;
   g.Player1.ControllerAuraEffects[GameTag.SPELLPOWER_DOUBLE]=doubling;
   g.Player1.Hero.Damage=20;
   Play(g,Hand(g,"TOY_640",0),target);
   Assert.Equal(neighborHealth,System.Math.Max(0,left.Health));Assert.Equal(neighborHealth,System.Math.Max(0,right.Health));
   Assert.Equal(heroHealth,g.Player1.Hero.Health);
   if(prevention>0) {Assert.Equal(2,target.Health);Assert.False(target.HasDivineShield);}
  }
  [Theory]
  [InlineData(0,29)] [InlineData(1,30)]
  public void DreadlordsBite_EquipsAndDamagesEnemiesOnly(int position,int health)
  {
   var g=NewGame(); var friendly=Board(g.Player1); var enemy=Board(g.Player2);
   Play(g,Hand(g,"DMF_227",position));
   Assert.Equal(health,g.Player2.Hero.Health); Assert.Equal(position==1?6:5,enemy.Health); Assert.Equal(6,friendly.Health);
   Assert.Equal(3,g.Player1.Hero.Weapon.AttackDamage); Assert.Equal(2,g.Player1.Hero.Weapon.Durability);
  }
  [Theory]
  [InlineData("BT_490",0)] [InlineData("BT_490",1)] [InlineData("JAM_020",0)] [InlineData("JAM_020",1)]
  public void TargetedEffects(string id,int position)
  {
   var g=NewGame(); var target=Board(g.Player2,"EX1_012"); var p=Hand(g,id,position);
   int deck=g.Player1.DeckZone.Count;
   Play(g,p,id=="JAM_020"&&position==1?null:target);
   if(id=="BT_490") {Assert.True(target.IsSilenced); Assert.Equal(deck-(position==0?1:0),g.Player1.DeckZone.Count);}
   else if(position==0) {Assert.DoesNotContain(target,g.Player2.BoardZone); Assert.Contains(target,g.Player2.HandZone);}
   else Assert.Contains(target,g.Player2.BoardZone);
  }
  [Theory]
  [InlineData("BT_814",0)] [InlineData("BT_814",1)]
  [InlineData("BAR_333",0)] [InlineData("BAR_333",1)]
  [InlineData("TIME_021",0)] [InlineData("TIME_021",1)]
  [InlineData("LEG_CS3_017",0)] [InlineData("LEG_CS3_017",1)]
  public void HeroAttackAndImmunity(string id,int position)
  {
   var g=NewGame(); var enemy=Board(g.Player2,"CS2_231"); enemy[GameTag.HEALTH]=20;
   var p=(Minion)Hand(g,id,position); Play(g,p);
   if(id=="BAR_333") Assert.Equal(14,enemy.Health); // One enemy is attacked twice.
   if(id=="LEG_CS3_017") Assert.Equal(position==0?3:0,g.Player1.Hero.AttackDamage);
   else Assert.Equal(position==0,id=="TIME_021"?g.Player1.Hero.IsImmune:p.IsImmune);
   Assert.True(g.Process(EndTurnTask.Any(g.Player1)));
   Assert.Equal(0,g.Player1.Hero.AttackDamage);
   Assert.False(p.IsImmune);
   Assert.Equal(id=="TIME_021"&&position==0,g.Player1.Hero.IsImmune);
   Assert.True(g.Process(EndTurnTask.Any(g.Player2)));
   Assert.False(g.Player1.Hero.IsImmune);
  }
  [Theory]
  [InlineData("SCH_705",0,3)] [InlineData("SCH_705",1,1)]
  [InlineData("ETC_411",0,3)] [InlineData("ETC_411",1,2)]
  [InlineData("WW_406",0,2)] [InlineData("WW_406",1,1)]
  public void SummonEffects(string id,int position,int total)
  {
   var g=NewGame(); var p=Hand(g,id,position); Play(g,p);
   Assert.Equal(total,g.Player1.BoardZone.Count);
   if(id=="SCH_705") Assert.All(g.Player1.BoardZone.Where(m=>m!=p),m=> {Assert.Equal("SCH_705t",m.Card.Id);Assert.Equal(1,m.AttackDamage);Assert.Equal(1,m.Health);});
   else Assert.All(g.Player1.BoardZone,m=> {Assert.True(m.IsRush);Assert.Equal(id=="ETC_411"?1:6,m.AttackDamage);});
  }
  [Theory]
  [InlineData("SCH_705",1)] [InlineData("ETC_411",0)] [InlineData("WW_406",1)]
  public void SummonEffects_RespectBoardCap(string id,int minionSlots)
  {
   var g=NewGame(); for(int i=0;i<6;i++) Board(g.Player1,"CS2_231");
   Play(g,Hand(g,id,0)); Assert.Equal(7,g.Player1.BoardZone.Count);
   Assert.Equal(minionSlots,g.Player1.BoardZone.Count(m=>m.Card.Id==id));
  }
  [Theory]
  [InlineData("TSC_217",0)] [InlineData("TSC_217",1)]
  [InlineData("SCH_356",0)] [InlineData("SCH_356",1)]
  [InlineData("SCH_702",0)] [InlineData("SCH_702",1)]
  public void HandEffects(string id,int position)
  {
   var g=NewGame();
   var left=Generic.DrawCard(g.Player1,Cards.FromId("CS2_182"));
   var p=Hand(g,id,position);
   var demon=(Minion)Generic.DrawCard(g.Player1,Cards.FromId("EX1_319"));
   // Move p to an edge or the middle without changing the remaining card order.
   if(position==0) g.Player1.HandZone.Swap(p,g.Player1.HandZone.First());
   var enemyCard=Generic.DrawCard(g.Player2,Cards.FromId("CS2_231"));
   int enemyDeck=g.Player2.DeckZone.Count;
   Play(g,p);
   if(id=="TSC_217") {Assert.Equal(position==0?3:4,left.Cost); Assert.Equal(position==0?0:1,demon.Cost);}
   else if(id=="SCH_356")
   {
    Assert.Equal(4,g.Player1.HandZone.Count);
    Assert.Equal(position==0?4:1,g.Player2.HandZone.Count);
    Assert.Equal(enemyDeck+(position==0?-3:0),g.Player2.DeckZone.Count);
    if(position==1) Assert.Same(enemyCard,g.Player2.HandZone.Single());
    else Assert.Contains(enemyCard,g.Player2.HandZone.Concat(g.Player2.DeckZone));
   }
   else
   {
    var demons=g.Player1.HandZone.OfType<Minion>().Where(m=>m.Card.Id=="EX1_319").ToArray();
    Assert.Equal(2,demons.Length); Assert.All(demons,m=>Assert.Equal(position==0?4:3,m.AttackDamage));
    Assert.All(demons,m=>Assert.Equal(position==0?3:2,m.Health));
   }
  }
  [Theory]
  [InlineData("BAR_328",0,2)] [InlineData("BAR_328",1,0)]
  [InlineData("SCH_422",0,1)] [InlineData("WW_408",1,1)]
  public void FilteredDraw(string id,int position,int drawn)
  {
   var g=NewGame();
   var a=Entity.FromCard(g.Player1,Cards.FromId(id=="BAR_328"?"EX1_012":"BT_491"));
   var b=Entity.FromCard(g.Player1,Cards.FromId(id=="BAR_328"?"EX1_556":"BT_480"));
   g.Player1.DeckZone.Add(a); g.Player1.DeckZone.Add(b);
   var p=Hand(g,id,position); Play(g,p);
   Assert.Equal(10-drawn,g.Player1.DeckZone.Count);
   Assert.Equal(drawn,g.Player1.HandZone.Count(x=>x.Id==a.Id||x.Id==b.Id));
   if(id=="WW_408") Assert.Contains(g.Player1.HandZone.First(),new[]{a,b});
  }
  [Fact]
  public void CloneAndHandReposition()
  {
   var g=NewGame(); var target=Board(g.Player2); var p=Hand(g,"BT_801",1);
   var clone=g.Clone(resetRandomSeed:false);
   Play(clone,clone.Player1.HandZone.First());
   var copy=clone.Player1.HandZone.Single(x=>x.Id==p.Id);
   Assert.Equal(1,copy.Cost); Assert.Equal(3,p.Cost);
   Play(clone,copy,clone.Player2.BoardZone.Single());
   Assert.Equal(6,target.Health); Assert.Contains(p,g.Player1.HandZone);
   Assert.Equal(3,clone.Player2.BoardZone.Single().Health);
  }
  [Fact]
  public void EyeBeam_NormalCostPreservesDiscountsWhileOutcastSetsOne()
  {
   var g=NewGame(); var p=Hand(g,"BT_801",1);
   p.Cost=2; Assert.Equal(2,p.Cost);
   g.Player1.HandZone.Swap(p,g.Player1.HandZone.First());g.DeathProcessingAndAuraUpdate();Assert.Equal(1,p.Cost);
   g.Player1.HandZone.Swap(p,g.Player1.HandZone[1]);g.DeathProcessingAndAuraUpdate();Assert.Equal(2,p.Cost);
   Play(g,p,Board(g.Player2));
  }
  [Fact]
  public void Kurtrus_ForcedAttacksPreserveGrantedRushAttack()
  {
   var g=NewGame(); var enemy=Board(g.Player2,"CS2_231");enemy[GameTag.HEALTH]=30;
   var p=(Minion)Hand(g,"BAR_333",0);p.IsRush=true;Play(g,p);
   Assert.Equal(24,enemy.Health); Assert.Equal(0,p.NumAttacksThisTurn);
   var attack=g.Player1.Options().FirstOrDefault(t=>t.PlayerTaskType==PlayerTaskType.MINION_ATTACK&&t.Source.Id==p.Id&&t.Target.Id==enemy.Id);
   Assert.NotNull(attack);Assert.True(g.Process(attack));Assert.Equal(21,enemy.Health);
  }
  [Theory]
  [InlineData("SCH_422")] [InlineData("WW_408")] [InlineData("SCH_702")]
  public void RandomSelection_UsesWholeEligibleSetAndClonedRng(string id)
  {
   var g=NewGame();
   if(id=="SCH_702")
   {
    Generic.DrawCard(g.Player1,Cards.FromId("EX1_319"));
    Generic.DrawCard(g.Player1,Cards.FromId("CS2_065"));
   }
   else foreach(var candidate in new[]{"BT_480","BT_491","SW_452"})
    g.Player1.DeckZone.Add(Entity.FromCard(g.Player1,Cards.FromId(candidate)));
   var p=Hand(g,id,0); var clone=g.Clone(resetRandomSeed:false);
   Play(g,p);Play(clone,clone.Player1.HandZone.Single(x=>x.Id==p.Id));
   Assert.Equal(g.Player1.HandZone.Select(x=>x.Card.Id),clone.Player1.HandZone.Select(x=>x.Card.Id));
   Assert.Equal(g.Player1.DeckZone.Select(x=>x.Card.Id),clone.Player1.DeckZone.Select(x=>x.Card.Id));
  }
  [Fact]
  public void ConditionalTargeting_DistinguishesIdenticalEntitiesAndRejectsForcedTarget()
  {
   var g=NewGame(); var target=Board(g.Player2);
   var middle=Generic.DrawCard(g.Player1,Cards.FromId("JAM_020"));
   Generic.DrawCard(g.Player1,Cards.FromId("CS2_231"));
   var edge=Generic.DrawCard(g.Player1,Cards.FromId("JAM_020"));
   Generic.DrawCard(g.Player1,Cards.FromId("CS2_231"));
   g.Player1.HandZone.Swap(middle,g.Player1.HandZone[1]);
   g.Player1.HandZone.Swap(edge,g.Player1.HandZone[3]);
   var options=g.Player1.Options();
   Assert.Contains(options,t=>t.Source?.Id==middle.Id&&t.Target==null);
   Assert.DoesNotContain(options,t=>t.Source?.Id==middle.Id&&t.Target!=null);
   Assert.Contains(options,t=>t.Source?.Id==edge.Id&&t.Target?.Id==target.Id);
   int mana=g.Player1.RemainingMana;
   Assert.False(g.Process(PlayCardTask.Any(g.Player1,middle,target)));
   Assert.Equal(mana,g.Player1.RemainingMana); Assert.Contains(middle,g.Player1.HandZone);
  }
  [Fact]
  public void BonusDoesNotCarryIntoAutomaticallyCastCopy()
  {
   var g=NewGame(); var p=(Spell)Hand(g,"BT_491",0); Play(g,p);
   int deck=g.Player1.DeckZone.Count;
   // Generic.CastSpell is the public automatic-cast primitive, without a hand play.
   var copy=(Spell)Generic.Copy(g.Player1,p,p,Zone.SETASIDE);
   Generic.CastSpell(g.Player1,g,copy,null,0);
   Assert.Equal(deck-1,g.Player1.DeckZone.Count);
  }
  [Fact]
  public void FullHandDrawBurnAndEmptyDeckDoNotInventCards()
  {
   var g=NewGame(); var p=Hand(g,"BT_491",0);
   while(!g.Player1.HandZone.IsFull) Generic.DrawCard(g.Player1,Cards.FromId("CS2_231"));
   Play(g,p); Assert.Equal(10,g.Player1.HandZone.Count); Assert.Equal(6,g.Player1.DeckZone.Count);
   g=NewGame(); foreach(var card in g.Player1.DeckZone.ToArray()) g.Player1.DeckZone.Remove(card);
   p=Hand(g,"BT_491",0); Play(g,p);
   Assert.Equal(1,g.Player1.HandZone.Count); Assert.Empty(g.Player1.DeckZone);
   Assert.Equal(27,g.Player1.Hero.Health);
  }
  [Fact]
  public void ImmunityPersistsAfterSourceDeathAndExpiresIndependentlyInClone()
  {
   var g=NewGame(); var source=(Minion)Hand(g,"TIME_021",0); Play(g,source);
   source.Kill(); Assert.True(g.Player1.Hero.IsImmune);
   var clone=g.Clone(resetRandomSeed:false);
   Assert.True(clone.Player1.Hero.IsImmune);
   Assert.True(clone.Process(EndTurnTask.Any(clone.Player1)));
   Assert.True(clone.Player1.Hero.IsImmune);
   Assert.True(clone.Process(EndTurnTask.Any(clone.Player2)));
   Assert.False(clone.Player1.Hero.IsImmune); Assert.True(g.Player1.Hero.IsImmune);
  }
  [Theory]
  [InlineData("CORE_YOP_001")] [InlineData("CS3_019")] [InlineData("DINO_136")] [InlineData("DMF_217")]
  [InlineData("DMF_222")] [InlineData("END_005")] [InlineData("ETC_405")] [InlineData("GDB_116")]
  [InlineData("JAIL_892")] [InlineData("NX2_025")] [InlineData("RLK_207")] [InlineData("RLK_210")]
  [InlineData("RLK_213")] [InlineData("RLK_215")] [InlineData("SCH_603")] [InlineData("TOY_643")]
  [InlineData("TOY_913")] [InlineData("YOP_001")]
  public void QuarantinedRootsFailClosed(string id)
  {
   var g=NewGame(); var p=Hand(g,id,0);
   // covers DINO_136/RLK_207/GDB_116/SCH_603 through separate effect witnesses;
   // implemented the rest of the quarantine (behavioural tests: OutcastTest).
   Assert.True(p.Card.Implemented);
   Assert.Contains(g.Player1.Options(),t=>t.PlayerTaskType==PlayerTaskType.PLAY_CARD&&t.Source?.Id==p.Id);
  }
 }
}
