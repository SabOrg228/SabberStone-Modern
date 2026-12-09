// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;
namespace SabberStoneCoreTest.CardSets.Standard {
 public class HandRegressionTest {
  [Fact] public void Passage_PreservesSavedEntityCost_AndDoesNotDrawTemporaryCards() {
   Game g=FixtureGameBuilder.NewGame();CardPlayTestHelper.Clear(g.Player1.DeckZone);
   IPlayable own=CardPlayTestHelper.Hand(g,"CS2_182");own.Cost=0;
   CardPlayTestHelper.Deck(g.Player1,"CS2_189","CS2_168","CS2_120","CS2_118");
   int draws=g.Player1.NumCardsDrawnThisTurn;
   CardPlayTestHelper.PlayFromHand(g,"SCH_305");
   Assert.Equal(draws,g.Player1.NumCardsDrawnThisTurn);
   Assert.Equal(4,g.Player1.HandZone.Count);
   Game clone=g.Clone(resetRandomSeed:false);
   CardPlayTestHelper.EndTurn(clone);CardPlayTestHelper.EndTurn(clone);
   Assert.Contains(clone.Player1.HandZone,p=>p.Id==own.Id && p.Cost==0);
   Assert.Equal(4,g.Player1.HandZone.Count);
   Assert.Same(g.Player1.SetasideZone,own.Zone);
   Assert.Equal(g.Hash(),g.Clone(resetRandomSeed:false).Hash());
  }
  [Fact] public void Theotar_ChoiceInClone_DoesNotSwapOriginalHands() {
   Game g=FixtureGameBuilder.NewGame();IPlayable own=CardPlayTestHelper.Hand(g,"CS2_182"),enemy=CardPlayTestHelper.Hand(g,"CS2_189",g.Player2);
   own.Cost=0;enemy.Cost=1;
   CardPlayTestHelper.PlayFromHand(g,"REV_238");
   Game clone=g.Clone(history:g.History,resetRandomSeed:false);Assert.Equal(g.Hash(),clone.Hash());CardPlayTestHelper.Pick(clone,0);CardPlayTestHelper.Pick(clone,0);
   Assert.Same(g.Player1.HandZone,own.Zone);Assert.Same(g.Player2.HandZone,enemy.Zone);
   Assert.Contains(clone.Player1.HandZone,p=>p.Id==enemy.Id && p.Cost==1);
   Assert.Contains(clone.Player2.HandZone,p=>p.Id==own.Id && p.Cost==0);
   CardPlayTestHelper.Pick(g,0);CardPlayTestHelper.Pick(g,0);Assert.Equal(g.Hash(),clone.Hash());
  }
  [Fact] public void CustomPotion_PartsAffectHash_AndClonePreservesThem() {
   Game g=FixtureGameBuilder.NewGame();Card root=Cards.FromId("CFM_621t"),a=Cards.FromId("CFM_621t2"),b=Cards.FromId("CFM_621t3"),other=Cards.FromId("CFM_621t4");
   IPlayable one=Entity.FromCard(g.Player1,Card.CreateKazakusPotion(root,a,b,false));g.Player1.HandZone.Add(one);
   Game clone=g.Clone(resetRandomSeed:false);Assert.Equal(g.Hash(),clone.Hash());
   clone.Player1.HandZone.Single().Card=Card.CreateKazakusPotion(root,a,other,false);
   Assert.NotEqual(g.Hash(),clone.Hash());
  }
 }
}
