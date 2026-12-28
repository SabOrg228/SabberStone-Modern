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
    public sealed class TitanMechanicsTest
    {
        [Theory]
        [InlineData("TTN_092")]
        [InlineData("TTN_415")]
        [InlineData("TTN_721")]
        [InlineData("TTN_800")]
        [InlineData("TTN_858")]
        [InlineData("TTN_903")]
        [InlineData("TTN_960")]
        public void Titan_LegalPlayOffersThreeAbilitiesAndConsumesOne(string id)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Enemy(g, "CS2_182");
            Minion titan = MultiKeywordMechanicsTest.PlayMinion(g, id);
            Assert.Equal(titan.Card.Cost, g.CurrentPlayer.UsedMana);
            Assert.Equal(new[] { 1, 2, 3 }, Abilities(g, titan).Select(a => a.ChooseOne).Distinct().OrderBy(a => a).ToArray());
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == titan);
            Assert.True(g.Process(Abilities(g, titan).First(a => a.ChooseOne == 1)));
            Assert.Empty(Abilities(g, titan));
            Next(g);
            Assert.Equal(new[] { 2, 3 }, Abilities(g, titan).Select(a => a.ChooseOne).Distinct().OrderBy(a => a).ToArray());
            Assert.DoesNotContain(g.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == titan);
        }

        [Theory]
        [InlineData("TTN_092", 1)] [InlineData("TTN_092", 2)] [InlineData("TTN_092", 3)]
        [InlineData("TTN_415", 1)] [InlineData("TTN_415", 2)] [InlineData("TTN_415", 3)]
        [InlineData("TTN_721", 1)] [InlineData("TTN_721", 2)] [InlineData("TTN_721", 3)]
        [InlineData("TTN_800", 1)] [InlineData("TTN_800", 2)] [InlineData("TTN_800", 3)]
        [InlineData("TTN_858", 1)] [InlineData("TTN_858", 2)] [InlineData("TTN_858", 3)]
        [InlineData("TTN_903", 1)] [InlineData("TTN_903", 2)] [InlineData("TTN_903", 3)]
        [InlineData("TTN_960", 1)] [InlineData("TTN_960", 2)] [InlineData("TTN_960", 3)]
        public void Titan_AllThreeConcreteAbilities(string id, int ability)
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Controller c = g.CurrentPlayer;
            c.DeckZone.GetAll().ToList().ForEach(p => c.DeckZone.Remove(p));
            foreach (string card in new[] { "CS2_106", "EX1_250", "CS2_182", "CS2_024", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182" })
                Entity.FromCard(c, Cards.FromId(card), zone: c.DeckZone);
            Minion ally = (Minion)Entity.FromCard(c, Cards.FromId("CS2_182"), zone: c.BoardZone);
            Minion enemy = Enemy(g, "CS2_182");
            enemy.Health = 30;
            c.Hero.Damage = 18;
            Minion titan = MultiKeywordMechanicsTest.PlayMinion(g, id);
            int hand = c.HandZone.Count;
            int deck = c.DeckZone.Count;
            int heroHealth = c.Hero.Health;
            int attack = titan.AttackDamage;
            int health = titan.Health;
            PlayerTask action = Abilities(g, titan).First(a => a.ChooseOne == ability &&
                (id != "TTN_800" || ability != 2 || a.Target == enemy));
            Assert.True(g.Process(action));
            switch (id)
            {
                case "TTN_092":
                    Assert.Equal("TTN_092t", c.Hero.Weapon.Card.Id);
                    if (ability == 3) Assert.Equal(5, c.Hero.Weapon.AttackDamage);
                    int beforeAttack = c.HandZone.Count;
                    Assert.True(g.Process(c.Options().First(a => a.PlayerTaskType == PlayerTaskType.HERO_ATTACK && a.Target == enemy)));
                    if (ability == 1) Assert.Equal(beforeAttack + 1, c.HandZone.Count);
                    if (ability == 2) Assert.Single(c.BoardZone, m => m.Card.Id == "TTN_092e2t" && m.HasTaunt);
                    if (ability == 3) Assert.Equal(heroHealth, c.Hero.Health);
                    break;
                case "TTN_415":
                    Assert.Equal(attack + (ability == 1 ? 2 : ability == 2 ? 5 : 0), titan.AttackDamage);
                    Assert.Equal(health + (ability == 1 ? 2 : ability == 3 ? 5 : 0), titan.Health);
                    Assert.True(titan.IsImmune);
                    Assert.Equal(30 - titan.AttackDamage, enemy.Health);
                    if (ability == 1) Assert.Single(c.HandZone, p => p.Card.Id == "CS2_106");
                    if (ability == 2) Assert.Equal(5, c.Hero.AttackDamage);
                    if (ability == 3) Assert.Equal(5, c.Hero.Armor);
                    Next(g);
                    Assert.False(titan.IsImmune);
                    break;
                case "TTN_721":
                    if (ability == 1) { Assert.Equal(attack + 2, titan.AttackDamage); Assert.Equal(8, enemy.Damage + g.CurrentOpponent.Hero.Damage); }
                    if (ability == 2) { Assert.Equal(health + 2, titan.Health); Assert.Equal(hand + 2, c.HandZone.Count); }
                    if (ability == 3) { Assert.Equal(health + 3, titan.Health); Assert.Equal(8, ally.Health); Assert.True(ally.CantBeTargetedBySpells); }
                    break;
                case "TTN_800":
                    if (ability == 1) { Assert.Equal(27, enemy.Health); Assert.Equal(heroHealth + 6, c.Hero.Health); Assert.Equal(3, g.CurrentOpponent.Hero.Damage); }
                    if (ability == 2) Assert.Equal(10, enemy.Health);
                    if (ability == 3) { Assert.Single(c.HandZone, p => p.Card.Id == "EX1_250"); Assert.Equal(deck - 1, c.DeckZone.Count); }
                    break;
                case "TTN_858":
                    if (ability == 1) { Assert.Equal(hand + 2, c.HandZone.Count); Assert.All(c.HandZone, p => { Assert.Equal(2, p.Cost); Assert.Equal(2, ((Minion)p).Health); Assert.Equal(2, ((Minion)p).AttackDamage); }); }
                    if (ability == 2) { Assert.Equal(6, ally.AttackDamage); Assert.Equal(7, ally.Health); Assert.Equal(attack, titan.AttackDamage); }
                    if (ability == 3) { Assert.Equal(2, enemy.AttackDamage); Assert.Equal(2, enemy.Health); }
                    break;
                case "TTN_903":
                    Assert.Single(c.BoardZone, m => m.Card.Id == "TTN_903t4" && m.Health == 5 && m.HasTaunt);
                    if (ability == 1) Assert.Equal(10, c.HandZone.Count);
                    if (ability == 2) Assert.Equal(30, c.Hero.Health);
                    if (ability == 3) Assert.Equal(0, c.UsedMana);
                    break;
                case "TTN_960":
                    if (ability == 1) Assert.Empty(g.CurrentOpponent.BoardZone);
                    if (ability == 1) { Assert.DoesNotContain(c.BoardZone, m => m == ally); Assert.DoesNotContain(c.GraveyardZone, p => p.Id == ally.Id); }
                    if (ability == 2) Assert.Equal(2, c.BoardZone.Count(m => m.Card.Id == "TTN_960t5" && m.Health == 6));
                    End(g);
                    Assert.Equal(2, c.BoardZone.Count(m => m.Card.Id == "TTN_960t6"));
                    if (ability == 3) Assert.All(c.BoardZone.Where(m => m.Card.Id == "TTN_960t6"), m => { Assert.Equal(4, m.Health); Assert.True(m.HasTaunt); });
                    break;
            }
        }

        [Fact]
        public void Titan_FreezeWindfurySilenceCloneCopyAndBounce()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion titan = MultiKeywordMechanicsTest.PlayMinion(g, "TTN_903");
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_024"), titan);
            Assert.Empty(Abilities(g, titan));
            Next(g);
            Assert.False(titan.IsFrozen);
            Assert.True(g.Process(Abilities(g, titan).First(a => a.ChooseOne == 3)));
            Game copy = g.Clone(resetRandomSeed: false);
            Next(copy);
            Minion clonedTitan = (Minion)copy.IdEntityDic[titan.Id];
            Assert.DoesNotContain(Abilities(copy, clonedTitan), a => a.ChooseOne == 3);
            Assert.True(g.Process(g.CurrentPlayer.Options().First(a => a.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Equal(g.CurrentOpponent.Id, copy.CurrentPlayer.Id);
            Game silence = MultiKeywordMechanicsTest.Create();
            Minion fresh = MultiKeywordMechanicsTest.PlayMinion(silence, "TTN_903");
            MultiKeywordMechanicsTest.Play(silence, MultiKeywordMechanicsTest.Hand(silence, "EX1_332"), fresh);
            Assert.Empty(Abilities(silence, fresh));
            Assert.DoesNotContain(silence.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == fresh);

            Game wind = MultiKeywordMechanicsTest.Create();
            Minion original = MultiKeywordMechanicsTest.PlayMinion(wind, "TTN_903");
            wind.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(wind, MultiKeywordMechanicsTest.Hand(wind, "CS2_039"), original);
            Assert.True(wind.Process(Abilities(wind, original).First(a => a.ChooseOne == 3)));
            Assert.Equal(2, Abilities(wind, original).Count());
            Assert.True(wind.Process(Abilities(wind, original).First(a => a.ChooseOne == 2)));
            Assert.Empty(Abilities(wind, original));
            Assert.False(wind.Process(SabberStoneCore.Tasks.PlayerTasks.TitanAbilityTask.Any(wind.CurrentPlayer, original, 2)));
            Next(wind);
            Assert.True(wind.Process(Abilities(wind, original).Single(a => a.ChooseOne == 1)));
            Assert.Contains(wind.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == original);

            Game copied = MultiKeywordMechanicsTest.Create();
            Minion donor = MultiKeywordMechanicsTest.PlayMinion(copied, "TTN_903");
            Assert.True(copied.Process(Abilities(copied, donor).First(a => a.ChooseOne == 3)));
            IPlayable faceless = MultiKeywordMechanicsTest.Hand(copied, "EX1_564");
            copied.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(copied, faceless, donor);
            Minion boardCopy = copied.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "TTN_903" && m.Id != donor.Id);
            Assert.Equal(4, boardCopy.TitanUsedAbilities);
            Assert.Equal(2, Abilities(copied, boardCopy).Count());
            Assert.True(copied.Process(Abilities(copied, boardCopy).First(a => a.ChooseOne == 2)));
            Assert.Equal(4, donor.TitanUsedAbilities);
            copied.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(copied, MultiKeywordMechanicsTest.Hand(copied, "EX1_049"), donor);
            Assert.Equal(0, donor.TitanUsedAbilities);
            copied.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(copied, donor);
            Assert.Equal(3, Abilities(copied, donor).Count());

            Game mega = MultiKeywordMechanicsTest.Create();
            Minion machine = MultiKeywordMechanicsTest.PlayMinion(mega, "TTN_721");
            machine[GameTag.MEGA_WINDFURY] = 1;
            Assert.True(mega.Process(Abilities(mega, machine).First(a => a.ChooseOne == 1)));
            Assert.True(mega.Process(Abilities(mega, machine).First(a => a.ChooseOne == 2)));
            Assert.True(mega.Process(Abilities(mega, machine).First(a => a.ChooseOne == 3)));
            Assert.Contains(mega.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == machine);
            Assert.True(mega.Process(mega.CurrentPlayer.Options().First(a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == machine)));
            Assert.DoesNotContain(mega.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == machine);

            Game loseWind = MultiKeywordMechanicsTest.Create();
            Minion older = MultiKeywordMechanicsTest.PlayMinion(loseWind, "TTN_721");
            Next(loseWind);
            MultiKeywordMechanicsTest.Play(loseWind, MultiKeywordMechanicsTest.Hand(loseWind, "CS2_039"), older);
            Assert.True(loseWind.Process(Abilities(loseWind, older).First(a => a.ChooseOne == 1)));
            MultiKeywordMechanicsTest.Play(loseWind, MultiKeywordMechanicsTest.Hand(loseWind, "EX1_332"), older);
            Assert.DoesNotContain(loseWind.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == older);

            Game loseMega = MultiKeywordMechanicsTest.Create();
            Minion ordinary = MultiKeywordMechanicsTest.PlayMinion(loseMega, "WW_382");
            Minion durableEnemy = Enemy(loseMega, "CS2_182"); durableEnemy.Health = 30; durableEnemy.AttackDamage = 0;
            Assert.True(loseMega.Process(loseMega.CurrentPlayer.Options().First(a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == ordinary && a.Target == durableEnemy)));
            loseMega.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(loseMega, MultiKeywordMechanicsTest.Hand(loseMega, "EX1_332"), ordinary);
            Assert.DoesNotContain(loseMega.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == ordinary);

            Game freshRush = MultiKeywordMechanicsTest.Create();
            Minion rushed = MultiKeywordMechanicsTest.PlayMinion(freshRush, "WW_382");
            Enemy(freshRush, "CS2_182");
            MultiKeywordMechanicsTest.Play(freshRush, MultiKeywordMechanicsTest.Hand(freshRush, "EX1_332"), rushed);
            Assert.False(rushed.IsRush);
            Assert.DoesNotContain(freshRush.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == rushed);
        }

        [Fact]
        public void Titan_TargetedAbilityAndNonSpellDamage()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion titan = MultiKeywordMechanicsTest.PlayMinion(g, "TTN_800");
            Assert.DoesNotContain(Abilities(g, titan), a => a.ChooseOne == 2);
            Enemy(g, "DRG_079");
            Minion target = Enemy(g, "CS2_182"); target.Health = 30;
            Entity.FromCard(g.CurrentPlayer, Cards.FromId("CS2_052"), zone: g.CurrentPlayer.BoardZone);
            Assert.True(g.Process(Abilities(g, titan).First(a => a.ChooseOne == 2 && a.Target == target)));
            Assert.Equal(10, target.Health);

            Game blockers = MultiKeywordMechanicsTest.Create();
            Minion storm = MultiKeywordMechanicsTest.PlayMinion(blockers, "TTN_800");
            Minion hidden = Enemy(blockers, "CS2_182"); hidden.HasStealth = true;
            Minion immune = Enemy(blockers, "CS2_182"); immune.IsImmune = true;
            Minion dormant = Enemy(blockers, "CS2_182"); dormant[GameTag.DORMANT] = 1;
            Assert.DoesNotContain(Abilities(blockers, storm), a => a.ChooseOne == 2);
            Assert.False(blockers.Process(SabberStoneCore.Tasks.PlayerTasks.TitanAbilityTask.Any(blockers.CurrentPlayer, storm, 2, hidden)));
            Assert.Equal(0, storm.TitanUsedAbilities);
            Minion elusive = Enemy(blockers, "DRG_079"); elusive.Health = 30; elusive.HasDivineShield = false;
            Assert.True(elusive.CantBeTargetedBySpells);
            Entity.FromCard(blockers.CurrentOpponent, Cards.FromId("EX1_287"), zone: blockers.CurrentOpponent.SecretZone);
            int casts = blockers.CurrentPlayer.NumSpellsPlayedThisGame;
            Assert.True(blockers.Process(Abilities(blockers, storm).First(a => a.ChooseOne == 2 && a.Target == elusive)));
            Assert.Equal(10, elusive.Health);
            Assert.Equal(casts, blockers.CurrentPlayer.NumSpellsPlayedThisGame);
            Assert.Single(blockers.CurrentOpponent.SecretZone);
        }

        [Theory]
        [InlineData(true, 1)]
        [InlineData(true, 2)]
        [InlineData(false, 1)]
        [InlineData(false, 2)]
        public void Sargeras_SummonsRightThenLeftOfPortal(bool inferno, int slots)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Controller c = game.CurrentPlayer;
            Minion titan = MultiKeywordMechanicsTest.PlayMinion(game, "TTN_960");
            Minion portal = c.BoardZone.Single(m => m.Card.Id == "TTN_960t");
            while (c.BoardZone.Count < 7 - slots)
                Entity.FromCard(c, Cards.FromId("CS2_182"), zone: c.BoardZone);
            Minion[] before = c.BoardZone.ToArray();
            int position = Array.IndexOf(before, portal);
            if (inferno)
                Assert.True(game.Process(Abilities(game, titan).First(a => a.ChooseOne == 2)));
            else
                End(game);
            Minion[] demons = c.BoardZone.Where(m => m.Card.Id == (inferno ? "TTN_960t5" : "TTN_960t6"))
                .OrderBy(m => m.Id).ToArray();
            Assert.Equal(slots, demons.Length);
            var expected = before.ToList();
            expected.Insert(position + 1, demons[0]);
            if (slots == 2) expected.Insert(position, demons[1]);
            Assert.Equal(expected.Select(m => m.Id), c.BoardZone.Select(m => m.Id));
        }

        [Fact]
        public void Titan_PassivesAndPortalBoundaries()
        {
            Game g = MultiKeywordMechanicsTest.Create();
            Minion amitus = MultiKeywordMechanicsTest.PlayMinion(g, "TTN_858");
            int hp = amitus.Health;
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_029"), amitus);
            Assert.Equal(hp - 2, amitus.Health);
            amitus.Silence();
            g.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(g, MultiKeywordMechanicsTest.Hand(g, "CS2_029"), amitus);
            Assert.Equal(hp - 8, amitus.Health);
            Game sleeping = MultiKeywordMechanicsTest.Create();
            Minion dormantAmitus = MultiKeywordMechanicsTest.PlayMinion(sleeping, "TTN_858");
            Minion unprotected = (Minion)Entity.FromCard(sleeping.CurrentPlayer, Cards.FromId("CS2_182"), zone: sleeping.CurrentPlayer.BoardZone);
            unprotected.Health = 10;
            sleeping.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(sleeping, MultiKeywordMechanicsTest.Hand(sleeping, "BT_737"), dormantAmitus);
            Assert.True(dormantAmitus.Untouchable);
            sleeping.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(sleeping, MultiKeywordMechanicsTest.Hand(sleeping, "CS2_029"), unprotected);
            Assert.Equal(4, unprotected.Health);

            Game discount = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(discount, "TTN_800");
            IPlayable spell = MultiKeywordMechanicsTest.Hand(discount, "CS2_029");
            discount.AuraUpdate();
            Assert.Equal(1, spell.Cost);
            discount.CurrentPlayer.UsedMana = 0;
            MultiKeywordMechanicsTest.Play(discount, spell, discount.CurrentOpponent.Hero);
            IPlayable second = MultiKeywordMechanicsTest.Hand(discount, "CS2_029");
            discount.AuraUpdate();
            Assert.Equal(4, second.Cost);

            Next(discount);
            IPlayable renewed = MultiKeywordMechanicsTest.Hand(discount, "CS2_029"); discount.AuraUpdate();
            Assert.Equal(1, renewed.Cost);
            discount.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "TTN_800").Silence(); discount.AuraUpdate();
            Assert.Equal(4, renewed.Cost);

            Game portalGame = MultiKeywordMechanicsTest.Create();
            Minion destroyer = MultiKeywordMechanicsTest.PlayMinion(portalGame, "TTN_960");
            Minion portal = portalGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "TTN_960t");
            Assert.True(portal.Untouchable);
            Assert.DoesNotContain(portalGame.CurrentPlayer.Options(), a => a.PlayerTaskType == PlayerTaskType.MINION_ATTACK && a.Source == portal);
            Assert.True(portalGame.Process(Abilities(portalGame, destroyer).First(a => a.ChooseOne == 3)));
            Game portalClone = portalGame.Clone(resetRandomSeed: false, history: portalGame.History);
            End(portalGame); End(portalClone);
            Assert.Equal(portalGame.Hash(), portalClone.Hash());
            Assert.Equal(portalGame.CurrentPlayer.Id, portalClone.CurrentPlayer.Id);
            Assert.Equal(portalGame.CurrentOpponent.BoardZone.Select(m => (m.Card.Id,m.Health,m.HasTaunt)).ToArray(),
                portalClone.CurrentOpponent.BoardZone.Select(m => (m.Card.Id,m.Health,m.HasTaunt)).ToArray());
            Assert.All(portalGame.CurrentOpponent.BoardZone.Where(m => m.Card.Id == "TTN_960t6"), m => { Assert.True(m.HasTaunt); Assert.Equal(4, m.Health); });
            Assert.Equal(2, portalGame.CurrentOpponent.BoardZone.Count(m => m.Card.Id == "TTN_960t6"));
            Next(portalClone); // return to owner after opponent's end, then one more full turn
            while(portalClone.CurrentPlayer.BoardZone.Count < 7)
                Entity.FromCard(portalClone.CurrentPlayer, Cards.FromId("CS2_182"), zone: portalClone.CurrentPlayer.BoardZone);
            int full = portalClone.CurrentPlayer.BoardZone.Count;
            End(portalClone);
            Assert.Equal(full, portalClone.CurrentOpponent.BoardZone.Count);

            Game inheritedPortal = MultiKeywordMechanicsTest.Create();
            Minion originalSargeras = MultiKeywordMechanicsTest.PlayMinion(inheritedPortal, "TTN_960");
            Minion inherited = inheritedPortal.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "TTN_960t");
            MultiKeywordMechanicsTest.Play(inheritedPortal, MultiKeywordMechanicsTest.Hand(inheritedPortal, "EX1_332"), originalSargeras);
            Minion replacement = (Minion)Entity.FromCard(inheritedPortal.CurrentPlayer, Cards.FromId("TTN_960"), zone: inheritedPortal.CurrentPlayer.BoardZone);
            Assert.True(inheritedPortal.Process(Abilities(inheritedPortal, replacement).First(a => a.ChooseOne == 3)));
            End(inheritedPortal);
            Assert.Equal(2, inheritedPortal.CurrentOpponent.BoardZone.Count(m => m.Card.Id == "TTN_960t6"));
            Assert.All(inheritedPortal.CurrentOpponent.BoardZone.Where(m => m.Card.Id == "TTN_960t6"), m => { Assert.Equal(4, m.Health); Assert.True(m.HasTaunt); });

            Game enemyPortal = MultiKeywordMechanicsTest.Create();
            Minion foreign = Enemy(enemyPortal, "TTN_960t");
            Minion isolated = (Minion)Entity.FromCard(enemyPortal.CurrentPlayer, Cards.FromId("TTN_960"), zone: enemyPortal.CurrentPlayer.BoardZone);
            Assert.True(enemyPortal.Process(Abilities(enemyPortal, isolated).First(a => a.ChooseOne == 2)));
            Assert.Equal(2, isolated.TitanUsedAbilities);
            Assert.DoesNotContain(enemyPortal.CurrentPlayer.BoardZone, m => m.Card.Id == "TTN_960t5");
            Assert.DoesNotContain(enemyPortal.CurrentOpponent.BoardZone, m => m.Card.Id == "TTN_960t5");

            Game empty = MultiKeywordMechanicsTest.Create();
            Minion life = MultiKeywordMechanicsTest.PlayMinion(empty, "TTN_903");
            empty.CurrentPlayer.DeckZone.GetAll().ToList().ForEach(p => empty.CurrentPlayer.DeckZone.Remove(p));
            int fatigueHealth = empty.CurrentPlayer.Hero.Health;
            Assert.True(empty.Process(Abilities(empty, life).First(a => a.ChooseOne == 1)));
            Assert.Equal(fatigueHealth - 1, empty.CurrentPlayer.Hero.Health);
            Assert.Empty(empty.CurrentPlayer.HandZone);
        }

        [Fact]
        public void Titan_ExcludedFromRandomGenerationPools()
        {
            string[] roots = { "TTN_092", "TTN_415", "TTN_721", "TTN_800", "TTN_858", "TTN_903", "TTN_960" };
            Assert.All(roots, id => Assert.DoesNotContain(Cards.FormatTypeCards(FormatType.FT_WILD), c => c.Id == id));
            Assert.All(Cards.CostMinionCards(FormatType.FT_WILD).Values, cards => Assert.DoesNotContain(cards, c => roots.Contains(c.Id)));
        }

        private static PlayerTask[] Abilities(Game g, Minion m) => g.CurrentPlayer.Options().Where(a => a.Source == m && a.PlayerTaskType.ToString() == "TITAN_ABILITY").ToArray();
        private static Minion Enemy(Game g, string id) => (Minion)Entity.FromCard(g.CurrentOpponent, Cards.FromId(id), zone: g.CurrentOpponent.BoardZone);
        private static void End(Game g) => Assert.True(g.Process(g.CurrentPlayer.Options().Single(a => a.PlayerTaskType == PlayerTaskType.END_TURN)));
        private static void Next(Game g) { End(g); End(g); g.CurrentPlayer.BaseMana = 10; g.CurrentPlayer.UsedMana = 0; }
    }
}
