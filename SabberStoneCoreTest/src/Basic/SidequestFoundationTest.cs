// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Enums;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class SidequestFoundationTest
    {
        [Fact]
        public void LegalPlay_PersistsInSecretZoneAndRejectsDuplicate()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            IPlayable quest = MultiKeywordMechanicsTest.Hand(g, "DRG_323");
            MultiKeywordMechanicsTest.Play(g, quest);
            Assert.Contains(quest, g.CurrentPlayer.SecretZone);
            Assert.Null(g.CurrentPlayer.SecretZone.Quest);
            IPlayable duplicate = MultiKeywordMechanicsTest.Hand(g, "DRG_323");
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.PLAY_CARD && a.Source == duplicate);
            Assert.False(duplicate.IsPlayableByPlayer);
        }

        [Fact]
        public void SecretZone_SharedCapacityRejectsSixthEffectIncludingNormalQuest()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            foreach (string id in new[] { "DRG_317", "EX1_287", "EX1_289", "EX1_294", "EX1_295" })
            {
                g.CurrentPlayer.UsedMana = 0;
                MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, id));
            }

            Assert.Equal(5, g.CurrentPlayer.SecretZone.Count);
            Assert.True(g.CurrentPlayer.SecretZone.IsFull);
            Assert.Equal(4, g.CurrentPlayer.SecretZone.Count(p => p.IsSecret));
            Assert.Equal(1, g.CurrentPlayer.SecretZone.Count(p => p.IsSidequest));

            Spell normalQuest = (Spell)MultiKeywordMechanicsTest.Hand(g, "UNG_028");
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a =>
                a.PlayerTaskType == PlayerTaskType.PLAY_CARD && a.Source == normalQuest);
            Assert.False(normalQuest.IsPlayableByPlayer);

            Spell sidequestAtCapacity = (Spell)MultiKeywordMechanicsTest.Hand(g, "DRG_323");
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a =>
                a.PlayerTaskType == PlayerTaskType.PLAY_CARD && a.Source == sidequestAtCapacity);
            Assert.False(sidequestAtCapacity.IsPlayableByPlayer);

            Spell secondNormalQuest = (Spell)MultiKeywordMechanicsTest.Hand(g, "UNG_028");
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a =>
                a.PlayerTaskType == PlayerTaskType.PLAY_CARD && a.Source == secondNormalQuest);
            Assert.False(secondNormalQuest.IsPlayableByPlayer);
        }

        [Fact]
        public void MultipleSidequests_ManaOvershootCompletesOnlyOneAndRemovesTrigger()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Spell mana = (Spell)MultiKeywordMechanicsTest.Hand(g, "DRG_323");
            Spell attack = (Spell)MultiKeywordMechanicsTest.Hand(g, "DRG_317");
            MultiKeywordMechanicsTest.Play(g, mana);
            Assert.Equal(0, mana.QuestProgress);
            MultiKeywordMechanicsTest.Play(g, attack);
            Assert.Equal(1, mana.QuestProgress);
            Assert.Equal(0, attack.QuestProgress);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_029"), g.CurrentOpponent.Hero);
            Assert.Equal(5, mana.QuestProgress);
            Assert.Equal(0, attack.QuestProgress);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_032"));
            Assert.Equal(mana.QuestTotalProgress, mana.QuestProgress);
            Assert.Contains(attack, g.CurrentPlayer.SecretZone);
            Assert.DoesNotContain(mana, g.CurrentPlayer.SecretZone);
            Assert.Contains(mana, g.CurrentPlayer.GraveyardZone);
            Assert.Null(mana.ActivatedTrigger);
            Assert.Single(g.CurrentPlayer.BoardZone, m => m.Card.Id == "DRG_323t");
            Assert.Equal(6, g.CurrentPlayer.BoardZone.Single().AttackDamage);
            Assert.Equal(6, g.CurrentPlayer.BoardZone.Single().Health);
        }

        [Fact]
        public void SpendManaSidequest_UsesActualPlayedCostAfterRealDiscount()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Spell mana = (Spell)MultiKeywordMechanicsTest.Hand(g, "DRG_323");
            MultiKeywordMechanicsTest.Play(g, mana);
            Assert.Equal(0, mana.QuestProgress);

            Assert.True(g.Process(EndTurnTask.Any(g.CurrentPlayer)));
            Assert.True(g.Process(EndTurnTask.Any(g.CurrentPlayer)));
            g.CurrentPlayer.BaseMana = 10;
            g.CurrentPlayer.UsedMana = 0;

            MultiKeywordMechanicsTest.PlayMinion(g, "TTN_800");
            IPlayable fireball = MultiKeywordMechanicsTest.Hand(g, "CS2_029");
            g.AuraUpdate();
            Assert.Equal(1, fireball.Cost);

            MultiKeywordMechanicsTest.Play(g, fireball, g.CurrentOpponent.Hero);
            Assert.Equal(1, mana.QuestProgress);
        }

        [Fact]
        public void SpendManaSidequest_HealthPaymentDoesNotAdvance()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Spell quest = (Spell)MultiKeywordMechanicsTest.Hand(g, "DRG_323");
            MultiKeywordMechanicsTest.Play(g, quest);
            IPlayable fireball = MultiKeywordMechanicsTest.Hand(g, "CS2_029");
            fireball[GameTag.CARD_COSTS_HEALTH] = 1; // Fixture for the actual shared payment path.
            int used = g.CurrentPlayer.UsedMana;
            MultiKeywordMechanicsTest.Play(g, fireball, g.CurrentOpponent.Hero);
            Assert.Equal(26, g.CurrentPlayer.Hero.Health);
            Assert.Equal(used, g.CurrentPlayer.UsedMana);
            Assert.Equal(0, quest.QuestProgress);
        }

        [Fact]
        public void OrdinaryQuest_CoexistsWithSidequestAndCloneContinuesProgress()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Spell quest = (Spell)MultiKeywordMechanicsTest.Hand(g, "UNG_940");
            MultiKeywordMechanicsTest.Play(g, quest);
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "DRG_317"));
            foreach (string id in new[] { "EX1_287", "EX1_289", "EX1_294" })
            {
                g.CurrentPlayer.UsedMana = 0;
                MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, id));
            }
            Assert.True(g.CurrentPlayer.SecretZone.IsFull);
            Assert.Equal(5, g.CurrentPlayer.SecretZone.Count());
            IPlayable sixth = MultiKeywordMechanicsTest.Hand(g, "EX1_295");
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.Source == sixth);
            Game clone = g.Clone(resetRandomSeed: false);
            Spell cloneQuest = (Spell)clone.IdEntityDic[quest.Id];
            MultiKeywordMechanicsTest.PlayMinion(clone, "GDB_100");
            Assert.Equal(1, cloneQuest.QuestProgress);
            Assert.Equal(0, quest.QuestProgress);
            Assert.Same(clone.CurrentPlayer.SecretZone, cloneQuest.Zone);
        }

        [Fact]
        public void HeroAttacks_RewardExactlyOnceAndCloneIsIsolated()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Spell quest = (Spell)MultiKeywordMechanicsTest.Hand(g, "DRG_317");
            MultiKeywordMechanicsTest.Play(g, quest);
            g.CurrentPlayer.Hero.AttackDamage = 1; g.CurrentPlayer.Hero.HasWindfury = true;
            Game clone = g.Clone(resetRandomSeed: false);
            Spell cloneQuest = (Spell)clone.IdEntityDic[quest.Id];
            Assert.NotNull(quest.ActivatedTrigger);
            Assert.NotNull(cloneQuest.ActivatedTrigger);
            for (int i = 0; i < 2; i++)
                Assert.True(g.Process(g.CurrentPlayer.Options().Single(a => a.PlayerTaskType == PlayerTaskType.HERO_ATTACK && a.Target == g.CurrentOpponent.Hero)));
            Assert.Equal(3, g.CurrentPlayer.HandZone.Count(p => p.Card.Id == "CS2_005"));
            Assert.Empty(g.CurrentPlayer.SecretZone);
            Assert.Null(quest.ActivatedTrigger);
            Assert.Contains(cloneQuest, clone.CurrentPlayer.SecretZone);
            Assert.Equal(0, cloneQuest.QuestProgress);
            Assert.NotNull(cloneQuest.ActivatedTrigger);

            for (int i = 0; i < 2; i++)
                Assert.True(clone.Process(clone.CurrentPlayer.Options().Single(a => a.PlayerTaskType == PlayerTaskType.HERO_ATTACK && a.Target == clone.CurrentOpponent.Hero)));
            Assert.Empty(clone.CurrentPlayer.SecretZone);
            Assert.Contains(cloneQuest, clone.CurrentPlayer.GraveyardZone);
            Assert.Null(cloneQuest.ActivatedTrigger);
            Assert.Equal(3, clone.CurrentPlayer.HandZone.Count(p => p.Card.Id == "CS2_005"));
        }
    }
}
