// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public sealed class KeywordExpansionMechanicsTest
    {
        [Theory]
        [InlineData("TOY_312", "TOY_312t")]
        [InlineData("TOY_340", "TOY_340t1")]
        [InlineData("TOY_341", "TOY_341t")]
        [InlineData("TOY_351", "TOY_351t")]
        [InlineData("TOY_375", "TOY_375t")]
        [InlineData("TOY_380", "TOY_380t")]
        [InlineData("TOY_513", "TOY_513t")]
        [InlineData("TOY_521", "TOY_521t1")]
        [InlineData("TOY_601", "TOY_601t")]
        [InlineData("TOY_604", "TOY_604t")]
        [InlineData("TOY_801", "TOY_801t")]
        [InlineData("TOY_811", "TOY_811t")]
        [InlineData("TOY_813", "TOY_813t")]
        [InlineData("TOY_828", "TOY_828t")]
        [InlineData("TOY_915", "TOY_915t")]
        [InlineData("MIS_025", "MIS_025t")]
        public void Miniaturize_LegalPlayCreatesNativeMini(string id, string form)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(g, id);
            PlayerTask action = g.CurrentPlayer.Options().First(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == card);
            Assert.True(g.Process(action));
            IPlayable mini = Assert.Single(g.CurrentPlayer.HandZone, p => p.Card.Id == form);
            Assert.Equal(1, mini.Card.Cost);
            Assert.Equal(id == "TOY_521" ? 0 : 1, mini.Cost);
            if (mini is Minion small) { Assert.Equal(1, small.AttackDamage); Assert.Equal(1, small.Health); }
            else { Assert.Equal(1, ((Weapon)mini).AttackDamage); Assert.Equal(1, ((Weapon)mini).Durability); }
            Assert.Equal(0, mini.Card[(GameTag)3318]);
            Assert.Equal(card.Card.Cost, g.CurrentPlayer.UsedMana);
        }

        [Theory]
        [InlineData("MIS_025", "MIS_025t1")]
        [InlineData("MIS_300", "MIS_300t")]
        [InlineData("MIS_307", "MIS_307t1")]
        [InlineData("MIS_918", "MIS_918t")]
        public void Gigantify_LegalPlayCreatesNativeGigantic(string id, string form)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion root = MultiKeywordMechanicsTest.PlayMinion(g, id);
            Minion giant = Assert.IsType<Minion>(Assert.Single(g.CurrentPlayer.HandZone, p => p.Card.Id == form));
            Assert.Equal(8, giant.Cost);
            Assert.Equal(8, giant.AttackDamage);
            Assert.Equal(8, giant.Health);
            Assert.Equal(0, giant.Card[(GameTag)3399]);
            Assert.Equal(root.Card.Cost, g.CurrentPlayer.UsedMana);
        }

        [Fact]
        public void MiniAndGigantic_NoCopiesFromSummonOrGeneratedForm_CloneAndHandCap()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Entity.FromCard(g.CurrentPlayer, Cards.FromId("TOY_811"), zone: g.CurrentPlayer.BoardZone);
            Assert.Empty(g.CurrentPlayer.HandZone);
            Minion root = MultiKeywordMechanicsTest.PlayMinion(g, "MIS_025");
            Assert.Equal(2, g.CurrentPlayer.HandZone.Count);
            Game copy = g.Clone(resetRandomSeed: false);
            IPlayable mini = copy.CurrentPlayer.HandZone.Single(p => p.Card.Id == "MIS_025t");
            copy.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(copy, mini);
            Assert.Single(copy.CurrentPlayer.HandZone);
            Assert.Equal(2, g.CurrentPlayer.HandZone.Count);
            while (g.CurrentPlayer.HandZone.Count < 10) MultiKeywordMechanicsTest.Hand(g, "CS2_182");
            g.CurrentPlayer.BoardZone.Remove(root);
            IPlayable played = g.CurrentPlayer.HandZone.First(p => p.Card.Id == "CS2_182");
            // Remove one card for the source. After payment one slot is available;
            // combined Mini+Gigantic must honor the native Mini-first order.
            g.CurrentPlayer.HandZone.Remove(played);
            IPlayable both = MultiKeywordMechanicsTest.Hand(g, "MIS_025");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, both);
            Assert.Equal(10, g.CurrentPlayer.HandZone.Count);
            Assert.Equal(2, g.CurrentPlayer.HandZone.Count(p => p.Card.Id == "MIS_025t"));
            Assert.Single(g.CurrentPlayer.HandZone, p => p.Card.Id == "MIS_025t1");
        }

        [Theory]
        [InlineData("CATA_558")]
        [InlineData("DEEP_006")]
        [InlineData("DRG_066")]
        [InlineData("DRG_073")]
        [InlineData("DRG_079")]
        [InlineData("DRG_310")]
        [InlineData("EDR_272")]
        [InlineData("EDR_598")]
        [InlineData("MIS_300")]
        [InlineData("RLK_602")]
        [InlineData("YOD_003")]
        public void Elusive_RejectsSpellsAndHeroPowersButAllowsBattlecryAndCombat(string id)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion root = MultiKeywordMechanicsTest.PlayMinion(g, id);
            IPlayable spell = MultiKeywordMechanicsTest.Hand(g, "CS2_024");
            g.CurrentPlayer.UsedMana = 0;
            Assert.DoesNotContain(g.CurrentPlayer.Options(), o => o.Source == spell && o.Target == root);
            Assert.DoesNotContain(g.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_POWER && o.Target == root);
            IPlayable battlecry = MultiKeywordMechanicsTest.Hand(g, "CS2_189");
            Assert.Contains(g.CurrentPlayer.Options(), o => o.Source == battlecry && o.Target == root);
            Game combat = g.Clone(resetRandomSeed: false);
            End(combat);
            combat.CurrentPlayer.BaseMana = 10;
            Minion boar = MultiKeywordMechanicsTest.PlayMinion(combat, "CS2_171");
            PlayerTask attack = combat.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == boar && o.Target.Id == root.Id);
            Assert.True(combat.Process(attack));
            Game clone = g.Clone(resetRandomSeed: false);
            ((Minion)clone.IdEntityDic[root.Id]).Silence();
            Assert.Contains(clone.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_POWER && o.Target.Id == root.Id);
            Assert.True(root.CantBeTargetedBySpells);
        }

        [Theory]
        [InlineData("TOY_312", false)]
        [InlineData("TOY_312", true)]
        [InlineData("TOY_340", false)]
        [InlineData("TOY_340", true)]
        [InlineData("TOY_341", false)]
        [InlineData("TOY_341", true)]
        [InlineData("TOY_351", false)]
        [InlineData("TOY_351", true)]
        [InlineData("TOY_375", false)]
        [InlineData("TOY_375", true)]
        [InlineData("TOY_380", false)]
        [InlineData("TOY_380", true)]
        [InlineData("TOY_513", false)]
        [InlineData("TOY_513", true)]
        [InlineData("TOY_521", false)]
        [InlineData("TOY_521", true)]
        [InlineData("TOY_601", false)]
        [InlineData("TOY_601", true)]
        [InlineData("TOY_604", false)]
        [InlineData("TOY_604", true)]
        [InlineData("TOY_801", false)]
        [InlineData("TOY_801", true)]
        [InlineData("TOY_811", false)]
        [InlineData("TOY_811", true)]
        [InlineData("TOY_813", false)]
        [InlineData("TOY_813", true)]
        [InlineData("TOY_828", false)]
        [InlineData("TOY_828", true)]
        [InlineData("TOY_915", false)]
        [InlineData("TOY_915", true)]
        [InlineData("MIS_025", false)]
        [InlineData("MIS_025", true)]
        [InlineData("MIS_300", false)]
        [InlineData("MIS_300", true)]
        [InlineData("MIS_307", false)]
        [InlineData("MIS_307", true)]
        [InlineData("MIS_918", false)]
        [InlineData("MIS_918", true)]
        [InlineData("CATA_133", false)]
        [InlineData("EDR_471", false)]
        [InlineData("MIS_712", false)]
        [InlineData("RLK_544", false)]
        [InlineData("TIME_059", false)]
        [InlineData("TIME_605", false)]
        [InlineData("TOY_503", false)]
        public void RootSpecificEffects_ThroughLegalActions(string id, bool generated)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion friend = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_182"), zone: g.CurrentPlayer.BoardZone);
            Minion enemy = (Minion)Entity.FromCard(g.CurrentOpponent, Cards.FromId("CS2_182"), zone: g.CurrentOpponent.BoardZone);
            Minion demon = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId("EX1_301"), zone: g.CurrentPlayer.BoardZone);
            string form = id == "TOY_340" ? "TOY_340t1" : id == "TOY_521" ? "TOY_521t1" : id == "MIS_307" ? "MIS_307t1" : id + "t";
            IPlayable root = MultiKeywordMechanicsTest.Hand(g, generated ? form : id);
            if (id == "TOY_341")
            {
                IPlayable expensive = MultiKeywordMechanicsTest.Hand(g, "CS2_200");
                MultiKeywordMechanicsTest.Play(g, expensive);
            }
            g.CurrentPlayer.UsedMana = 0;
            PlayerTask task = g.CurrentPlayer.Options().FirstOrDefault(o => o.Source == root && o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                (id == "TOY_375" || id == "TOY_813" ? o.Target == enemy : id == "TOY_915" ? o.Target == demon : id == "TOY_341" ? o.Target == g.CurrentOpponent.Hero : o.Target == null));
            Assert.NotNull(task);
            Assert.True(g.Process(task));
            switch (id)
            {
                case "TOY_312":
                    enemy.Health = ((Minion)root).AttackDamage;
                    int hand = g.CurrentPlayer.HandZone.Count;
                    Assert.True(g.Process(g.CurrentPlayer.Options().First(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == root && o.Target == enemy)));
                    Assert.Equal(hand + 1, g.CurrentPlayer.HandZone.Count); break;
                case "TOY_340":
                    MultiKeywordMechanicsTest.Damage(g, enemy, 1); // hero power is not a spell
                    Assert.Equal(root.Card.ATK, ((Minion)root).AttackDamage);
                    IPlayable coin = MultiKeywordMechanicsTest.Hand(g, "GAME_005"); MultiKeywordMechanicsTest.Play(g, coin);
                    Assert.Equal(root.Card.ATK + 2, ((Minion)root).AttackDamage);
                    MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "GAME_005"));
                    Assert.Equal(root.Card.ATK + 2, ((Minion)root).AttackDamage); break;
                case "TOY_341": Assert.Equal(26, g.CurrentOpponent.Hero.Health); break;
                case "TOY_351":
                    foreach (IPlayable p in g.CurrentPlayer.DeckZone.ToArray()) g.CurrentPlayer.DeckZone.Remove(p);
                    Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_237"), zone: g.CurrentPlayer.DeckZone);
                    Kill(g, (Minion)root);
                    IPlayable beast = Assert.Single(g.CurrentPlayer.HandZone, p => p.Card.Id == "CS2_237");
                    Assert.Equal(Math.Max(0, Cards.FromId("CS2_237").Cost - 3), beast.Cost); Assert.Single(g.CurrentPlayer.DeckZone); break;
                case "TOY_375": Assert.True(enemy.IsFrozen); Assert.Equal(enemy.AttackDamage, g.CurrentPlayer.Hero.Armor); break;
                case "TOY_380": Kill(g, (Minion)root); Minion whelp = Assert.Single(g.CurrentPlayer.BoardZone, m => m.Card.Id == "TOY_380t2"); Assert.True(whelp.CantBeTargetedBySpells); Assert.Equal(4, whelp.AttackDamage); break;
                case "TOY_513": Assert.Equal(1, g.CurrentPlayer.Hero.AttackDamage); Assert.True(g.CurrentPlayer.Hero.HasWindfury); break;
                case "TOY_521": IPlayable held = MultiKeywordMechanicsTest.Hand(g, "CS2_182"); g.AuraUpdate(); Assert.Equal(2, held.Cost); g.CurrentPlayer.UsedMana = 0; MultiKeywordMechanicsTest.Play(g, held); Assert.Equal(4, MultiKeywordMechanicsTest.Hand(g, "CS2_182").Cost); break;
                case "TOY_601": End(g); Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == "TOY_601t2" || m.Card.Id == "TOY_601t" && m.AttackDamage == 6); Assert.True(g.Player2.Hero.Health < 30 || enemy.Health < 5); break;
                case "TOY_604":
                    Minion mech = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId("EX1_556"), zone: g.CurrentPlayer.BoardZone);
                    IPlayable replacement = MultiKeywordMechanicsTest.Hand(g, "CS2_106"); g.CurrentPlayer.UsedMana = 0; MultiKeywordMechanicsTest.Play(g, replacement);
                    Assert.Contains(g.CurrentPlayer.BoardZone, m => m.Card.Id == "skele21"); break;
                case "TOY_801": Assert.Equal(1, g.CurrentPlayer.CurrentSpellPower); break;
                case "TOY_811": Assert.True(((Minion)root).HasLifeSteal); Assert.True(((Minion)root).HasDivineShield); Assert.True(((Minion)root).IsRush); break;
                case "TOY_813": Assert.Equal(root.Card.ATK, enemy.AttackDamage); Assert.Equal(root.Card.Health, enemy.Health); break;
                case "TOY_828":
                    Minion undead = (Minion)MultiKeywordMechanicsTest.Hand(g, "RLK_745"); int attack = undead.AttackDamage; Kill(g, (Minion)root); Assert.Equal(attack + 2, undead.AttackDamage); break;
                case "TOY_915": Assert.True(demon.IsImmune); Assert.Equal(5, demon.AttackDamage); End(g); Assert.False(demon.IsImmune); Assert.Equal(3, demon.AttackDamage); break;
                case "MIS_025":
                    IPlayable matching = MultiKeywordMechanicsTest.Hand(g, "CS2_200"); ((Minion)matching).AttackDamage = ((Minion)root).AttackDamage;
                    g.CurrentPlayer.UsedMana = 0; MultiKeywordMechanicsTest.Play(g, matching);
                    Assert.Equal(2, g.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_200")); break;
                case "MIS_300": Assert.True(((Minion)root).HasLifeSteal); Assert.True(((Minion)root).HasTaunt); Assert.True(((Minion)root).CantBeTargetedBySpells); break;
                case "MIS_307": Minion tiny = Assert.Single(g.CurrentPlayer.BoardZone, m => m.Card.Id == "MIS_307t"); Assert.Equal(root.Card.ATK, tiny.AttackDamage); Assert.True(tiny.IsRush); break;
                case "MIS_918":
                    g.CurrentPlayer.UsedMana = 0; MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "AT_055"), friend);
                    Assert.Equal(7, generated ? MultiKeywordMechanicsTest.Hand(g, "MIS_918t").Cost : g.CurrentPlayer.HandZone.Single(p => p.Card.Id == "MIS_918t").Cost); break;
                case "CATA_133": End(g); Assert.Equal(5, friend.AttackDamage); break;
                case "EDR_471": g.CurrentPlayer.UsedMana = 0; MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "GIL_654")); Assert.Equal(1, g.CurrentPlayer.Hero.Armor); Assert.Equal(root.Card.ATK + 1, ((Minion)root).AttackDamage); break;
                case "MIS_712": Assert.Equal(root.Card.ATK + 7, ((Minion)root).AttackDamage); Assert.Equal(root.Card.Health + 7, ((Minion)root).Health); break;
                case "RLK_544": Assert.Equal(2, g.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "RLK_544t" && m.HasTaunt && m.CantBeTargetedBySpells)); break;
                case "TIME_059": Assert.Equal(3, g.CurrentPlayer.BoardZone.Count(m => m.Card.Id.StartsWith("TIME_059"))); break;
                case "TIME_605": case "TOY_503": Assert.Equal(2, g.CurrentPlayer.BoardZone.Count(m => m.Card.Id == id)); break;
            }
        }

        [Fact]
        public void SandArtElemental_HeroGetsExactlyTwoAttacksAndEffectExpiresAcrossClone()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(g, "TOY_513");
            Game clone = g.Clone(resetRandomSeed: false);
            Hero hero = g.CurrentPlayer.Hero;
            for (int i = 0; i < 2; i++)
            {
                PlayerTask attack = g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && o.Target == g.CurrentOpponent.Hero);
                Assert.True(g.Process(attack));
            }
            Assert.Equal(28, g.CurrentOpponent.Hero.Health);
            Assert.DoesNotContain(g.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK);
            Assert.Equal(30, clone.CurrentOpponent.Hero.Health);
            End(g);
            Assert.False(hero.HasWindfury);
            Assert.Equal(0, hero.AttackDamage);
            Assert.True(clone.CurrentPlayer.Hero.HasWindfury);
        }

        [Fact]
        public void SandboxScoundrel_DiscountExpiresAtTurnEndAndIsIndependentAcrossClone()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(g, "TOY_521");
            IPlayable generatedMini = Assert.Single(g.CurrentPlayer.HandZone, p => p.Card.Id == "TOY_521t1");
            Assert.Equal(0, generatedMini.Cost);
            IPlayable discounted = MultiKeywordMechanicsTest.Hand(g, "CS2_182");
            g.AuraUpdate();
            Assert.Equal(2, discounted.Cost);
            Game clone = g.Clone(resetRandomSeed: false);
            End(g);
            Assert.Equal(4, discounted.Cost);
            Assert.Equal(2, ((IPlayable)clone.IdEntityDic[discounted.Id]).Cost);
            clone.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(clone, (IPlayable)clone.IdEntityDic[discounted.Id]);
            Assert.Equal(2, clone.CurrentPlayer.UsedMana);
        }

        [Fact]
        public void NostalgicClown_OnlyCardsPlayedWhileHeldEnableItsTargetedDamage()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(g, "CS2_200");
            IPlayable fresh = MultiKeywordMechanicsTest.Hand(g, "TOY_341");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, fresh);
            Assert.Equal(30, g.CurrentOpponent.Hero.Health);
            IPlayable held = MultiKeywordMechanicsTest.Hand(g, "TOY_341");
            string beforeHigherCost = held.Hash();
            MultiKeywordMechanicsTest.PlayMinion(g, "CS2_200");
            Assert.NotEqual(beforeHigherCost, held.Hash());
            Game clone = g.Clone(resetRandomSeed: false);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, held, g.CurrentOpponent.Hero);
            Assert.Equal(26, g.CurrentOpponent.Hero.Health);
            clone.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(clone, (IPlayable)clone.IdEntityDic[held.Id], clone.CurrentOpponent.Hero);
            Assert.Equal(26, clone.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void WingedGuardian_RebornKeepsElusiveAndCannotRebornTwice()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(g, "YOD_003");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "EX1_312"));
            Minion restored = Assert.Single(g.CurrentPlayer.BoardZone);
            Assert.Equal("YOD_003", restored.Card.Id);
            Assert.Equal(1, restored.Health);
            Assert.True(restored.CantBeTargetedBySpells);
            Assert.Equal(1, restored[GameTag.HAS_BEEN_REBORN]);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "EX1_312"));
            Assert.Empty(g.CurrentPlayer.BoardZone);
        }

        [Theory]
        [InlineData("TOY_801")]
        [InlineData("TOY_801t")]
        public void ChiaDrake_DrawChoiceDrawsTheActualDeckSpell(string id)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            foreach (IPlayable p in g.CurrentPlayer.DeckZone.ToArray()) g.CurrentPlayer.DeckZone.Remove(p);
            Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_024"), zone: g.CurrentPlayer.DeckZone);
            IPlayable source = MultiKeywordMechanicsTest.Hand(g, id);
            PlayerTask play = g.CurrentPlayer.Options().First(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == source && o.ChooseOne == 2);
            Assert.True(g.Process(play));
            Assert.Single(g.CurrentPlayer.HandZone, p => p.Card.Id == "CS2_024");
            Assert.Empty(g.CurrentPlayer.DeckZone);
            Assert.Equal(0, g.CurrentPlayer.CurrentSpellPower);
        }

        [Theory]
        [InlineData("MIS_025t")]
        [InlineData("MIS_025t1")]
        public void ReplicatorInator_SizeFormsCopyMatchingAttackAndSilenceDisablesTheTrigger(string id)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion puppet = MultiKeywordMechanicsTest.PlayMinion(g, id);
            IPlayable matching = MultiKeywordMechanicsTest.Hand(g, "CS2_200");
            ((Minion)matching).AttackDamage = puppet.AttackDamage;
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, matching);
            Assert.Equal(2, g.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_200"));
            puppet.Silence();
            IPlayable next = MultiKeywordMechanicsTest.Hand(g, "CS2_200");
            ((Minion)next).AttackDamage = puppet.AttackDamage;
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, next);
            Assert.Equal(3, g.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_200"));
        }

        [Fact]
        public void FlickeringLightbot_HolyCastHistorySurvivesCloneAndExcludesCounteredSpells()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            IPlayable giant = MultiKeywordMechanicsTest.Hand(g, "MIS_918t");
            Minion friend = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_182"), zone: g.CurrentPlayer.BoardZone);
            End(g);
            g.CurrentPlayer.BaseMana = 10;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "EX1_287"));
            End(g);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "AT_055"), friend);
            Assert.Equal(8, giant.Cost);
            Assert.Equal(4, friend.AttackDamage);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "AT_055"), friend);
            Assert.Equal(7, giant.Cost);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(7, ((IPlayable)clone.IdEntityDic[giant.Id]).Cost);
            Assert.Equal(7, MultiKeywordMechanicsTest.Hand(clone, "MIS_918t").Cost);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "AT_055"), friend);
            Assert.Equal(6, giant.Cost);
            Assert.Equal(7, ((IPlayable)clone.IdEntityDic[giant.Id]).Cost);
        }

        [Theory]
        [InlineData("DREAM_01")]
        [InlineData("DREAM_02")]
        [InlineData("DREAM_03")]
        [InlineData("DREAM_04")]
        [InlineData("DREAM_05")]
        public void Naralex_EntireFiveCardDreamPoolIsImplementedAndResolvesThroughLegalPlay(string id)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            foreach (string dream in new[] { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" })
                Assert.True(Cards.FromId(dream).Implemented);
            IPlayable card = MultiKeywordMechanicsTest.Hand(g, id);
            if (id == "DREAM_01" || id == "DREAM_03")
            {
                MultiKeywordMechanicsTest.Play(g, card);
                Minion minion = Assert.IsType<Minion>(card);
                Assert.Equal(card.Card.ATK, minion.AttackDamage);
                if (id == "DREAM_01") Assert.True(minion.CantBeTargetedBySpells);
            }
            else if (id == "DREAM_02")
            {
                Minion ysera = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId("EX1_572"), zone: g.CurrentPlayer.BoardZone);
                MultiKeywordMechanicsTest.Play(g, card);
                Assert.Equal(25, g.CurrentPlayer.Hero.Health);
                Assert.Equal(25, g.CurrentOpponent.Hero.Health);
                Assert.Equal(ysera.Card.Health, ysera.Health);
            }
            else if (id == "DREAM_04")
            {
                Minion enemy = (Minion)Entity.FromCard(g.CurrentOpponent, Cards.FromId("CS2_182"), zone: g.CurrentOpponent.BoardZone);
                MultiKeywordMechanicsTest.Play(g, card, enemy);
                Assert.Empty(g.CurrentOpponent.BoardZone);
                Assert.Contains(g.CurrentOpponent.HandZone, p => p.Card.Id == "CS2_182");
            }
            else
            {
                Minion friend = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_182"), zone: g.CurrentPlayer.BoardZone);
                Controller owner = g.CurrentPlayer;
                MultiKeywordMechanicsTest.Play(g, card, friend);
                Assert.Equal(9, friend.AttackDamage);
                Assert.Equal(10, friend.Health);
                End(g); End(g);
                Assert.DoesNotContain(friend, owner.BoardZone);
            }
        }

        [Fact]
        public void Miniaturize_GeneratesNativeFormWithoutParentHandBuffs()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion parent = Assert.IsType<Minion>(MultiKeywordMechanicsTest.Hand(g, "TOY_811"));
            parent.AttackDamage = 9;
            parent.BaseHealth = 12;
            parent.HasTaunt = true;
            parent.HasCharge = true;
            parent.Cost = 0;
            MultiKeywordMechanicsTest.Play(g, parent);
            Minion mini = Assert.IsType<Minion>(Assert.Single(g.CurrentPlayer.HandZone));
            Assert.Equal("TOY_811t", mini.Card.Id);
            Assert.Equal(1, mini.Cost);
            Assert.Equal(1, mini.AttackDamage);
            Assert.Equal(1, mini.Health);
            Assert.False(mini.HasTaunt);
            Assert.False(mini.HasCharge);
            Assert.True(mini.HasDivineShield);
            Assert.True(mini.HasLifeSteal);
        }

        [Fact]
        public void DormantSurvivor_RemainsAlongsideTwoDiamondSpellstoneResurrections()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion sleeper = MultiKeywordMechanicsTest.PlayMinion(g, "BT_004");
            Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_182"), zone: g.CurrentPlayer.BoardZone);
            Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_237"), zone: g.CurrentPlayer.BoardZone);
            IPlayable stone = MultiKeywordMechanicsTest.Hand(g, "LOOT_507");
            for (int i = 0; i < 2; i++)
            {
                g.CurrentPlayer.UsedMana = 0;
                MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "EX1_312"));
            }
            Assert.Single(g.CurrentPlayer.BoardZone);
            Assert.True(sleeper.Untouchable);
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, stone);
            Assert.Equal(3, g.CurrentPlayer.BoardZone.Count);
            Assert.Contains(sleeper, g.CurrentPlayer.BoardZone);
            Assert.Equal(new[] { "CS2_182", "CS2_237" },
                g.CurrentPlayer.BoardZone.GetAll().Select(m => m.Card.Id).OrderBy(id => id));
        }

        [Theory]
        [InlineData("DAL_357t")]
        [InlineData("UNG_065t")]
        [InlineData("UNG_829t2")]
        public void LegacyUntouchable_DoesNotReceiveAdjacentAura(string id)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion permanent = (Minion)Entity.FromCard(g.CurrentPlayer, Cards.FromId(id), zone: g.CurrentPlayer.BoardZone);
            Assert.True(permanent.Untouchable);
            MultiKeywordMechanicsTest.PlayMinion(g, "EX1_162");
            Assert.Equal(permanent.Card.ATK, permanent.AttackDamage);
        }

        internal static void End(Game g) => Assert.True(g.Process(g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
        internal static void Kill(Game g, Minion m)
        {
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "EX1_161"), m);
        }
    }
}
