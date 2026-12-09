// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;
using SabberStoneCore.Tasks.PlayerTasks;
namespace SabberStoneCoreTest.CardSets.Standard {
 public class ZephrysTest {
  [Fact] public void Zephrys_DirectLethalIgnoresTaunt_AndCountsArmor() {
   Game g=FixtureGameBuilder.NewGame();CardPlayTestHelper.Clear(g.Player1.DeckZone);CardPlayTestHelper.Board(g.Player2,"CS2_179");
   g.Player2.Hero.Damage=26;g.Player2.Hero.Armor=2;
   CardPlayTestHelper.PlayFromHand(g,"ULD_003");
   Assert.Equal(3,CardPlayTestHelper.ChoiceCards(g).Select(c=>c.Id).Distinct().Count());
   Assert.Equal("EX1_241",CardPlayTestHelper.ChoiceCards(g)[0].Id);CardPlayTestHelper.Pick(g,0);
   IPlayable offer=g.Player1.HandZone.Single();
   CardPlayTestHelper.Play(g,offer,g.Player2.Hero);
   Assert.Equal(1,g.Player2.Hero.Health);
   Assert.Equal(0,g.Player2.Hero.Armor);
   if(g.Player2.Hero.Health>0 && g.State!=State.COMPLETE) {
    var hp=g.Player1.Options().First(o=>o.PlayerTaskType==PlayerTaskType.HERO_POWER && (o.Target==null || o.Target==g.Player2.Hero));
    g.Process(hp);
   }
   Assert.Equal(PlayState.LOST,g.Player2.PlayState);
  }
  [Fact] public void Zephrys_OverLimitHandDoesNotThrowDuringForecast() {
   Game g=FixtureGameBuilder.NewGame();CardPlayTestHelper.Clear(g.Player1.DeckZone);
   g.Player2[GameTag.MAXHANDSIZE]=20;
   for(int i=0;i<11;i++) CardPlayTestHelper.Hand(g,"CS2_231",g.Player2);
   g.Player2[GameTag.MAXHANDSIZE]=10;
   Assert.True(g.Player2.HandZone.Count>g.Player2.HandZone.MaxSize);
   CardPlayTestHelper.PlayFromHand(g,"ULD_003");
   Assert.Equal(3,CardPlayTestHelper.ChoiceCards(g).Length);
  }
  [Fact] public void Zephrys_PrioritizesHeroPowerCombinationAtAvailableMana() {
   Game g=FixtureGameBuilder.NewGame();CardPlayTestHelper.Clear(g.Player1.DeckZone);g.Player2.Hero.Damage=23;g.Player1.UsedMana=2;
   CardPlayTestHelper.PlayFromHand(g,"ULD_003");Assert.Equal("CS2_029",CardPlayTestHelper.ChoiceCards(g)[0].Id);
  }
  [Fact] public void Zephrys_DoesNotClaimWeaponLethalThroughTaunt() {
   Game g=FixtureGameBuilder.NewGame();CardPlayTestHelper.Clear(g.Player1.DeckZone);g.Player2.Hero.Damage=24;
   CardPlayTestHelper.Board(g.Player2,"CS2_179");CardPlayTestHelper.PlayFromHand(g,"ULD_003");
   Assert.NotEqual(CardType.WEAPON,CardPlayTestHelper.ChoiceCards(g)[0].Type);
  }
  [Fact] public void WhitelistDependencies_HaveRealEffects() {
   Game g=FixtureGameBuilder.NewGame();Minion target=CardPlayTestHelper.Board(g.Player1,"CS2_182");
   CardPlayTestHelper.PlayFromHand(g,"EX1_195",target);Assert.Equal(7,target.Health);
   g.Player1.UsedMana=0;CardPlayTestHelper.PlayFromHand(g,"BT_512");Assert.Equal(8,g.Player1.Hero.AttackDamage);
   CardPlayTestHelper.EndTurn(g);Assert.Equal(0,g.Player1.Hero.AttackDamage);
  }
  [Fact] public void SoulCleave_UsesDistinctTargetsAndLifesteal() {
   Game g=FixtureGameBuilder.NewGame();g.Player1.Hero.Damage=10;
   Minion a=CardPlayTestHelper.Board(g.Player2,"CS2_200"),b=CardPlayTestHelper.Board(g.Player2,"CS2_200");
   CardPlayTestHelper.PlayFromHand(g,"BT_740");Assert.Equal(5,a.Health);Assert.Equal(5,b.Health);Assert.Equal(24,g.Player1.Hero.Health);
  }
  [Fact] public void Glaivebound_AfterHeroAttackDealsFour() {
   Game g=FixtureGameBuilder.NewGame();CardPlayTestHelper.PlayFromHand(g,"CS2_105");
   g.Process(g.Player1.Options().First(o=>o.PlayerTaskType==PlayerTaskType.HERO_ATTACK && o.Target==g.Player2.Hero));
   CardPlayTestHelper.PlayFromHand(g,"BT_495",g.Player2.Hero);Assert.Equal(22,g.Player2.Hero.Health);
  }
 }
}
