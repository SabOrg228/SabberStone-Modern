// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class CombatTest
    {
        [Theory]
        [InlineData("DRG_061")]
        [InlineData("DRG_065")]
        [InlineData("JAIL_942")]
        [InlineData("TTN_931")]
        [InlineData("ULD_193")]
        [InlineData("ULD_194")]
        [InlineData("ULD_450")]
        public void NativeCombatRoots_LegalPlayAttackRestrictionsAndSilence(string id)
        {
            Game g = Create();
            Minion target = Board(g.Player2, "CS2_200");
            Minion m = (Minion)Hand(g.Player1, id);
            Play(g, m);
            if (m.Card.Rush)
            {
                Assert.Contains(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == m && o.Target == target);
                Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == m && o.Target == g.Player2.Hero);
                Attack(g, m, target);
                Assert.Equal(1, m.NumAttacksThisTurn);
                if (id == "DRG_061") Assert.False(m.IsExhausted);
            }
            else if (m.Card.CantAttack)
            {
                m.IsExhausted = false;
                Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == m);
            }
            else
            {
                Turn(g); Turn(g);
                g.Player1.Hero.Damage = 10;
                Attack(g, m, target);
                if (id == "ULD_194") Assert.DoesNotContain(target, g.Player2.BoardZone);
                if (id == "ULD_450") Assert.Equal(8, g.Player1.Hero.Damage);
            }
            if (m.Zone == g.Player1.BoardZone)
            {
                Play(g, Hand(g.Player1, "EX1_332"), m);
                Assert.True(m.IsSilenced);
                Assert.False(m.Poisonous);
                Assert.False(m.HasTaunt);
            }
        }

        [Theory]
        [InlineData("EDR_110")]
        [InlineData("TLC_468")]
        [InlineData("TOY_517")]
        [InlineData("WW_300")]
        public void PoisonousRoots_EffectsThroughPublicActions(string id)
        {
            Game g = Create();
            Minion enemy = Board(g.Player2, "CS2_200");
            if (id == "TOY_517")
            {
                Entity.FromCard(g.Player1, Cards.FromId("CS2_200"), zone: g.Player1.DeckZone);
                Entity.FromCard(g.Player1, Cards.FromId("DRG_065"), zone: g.Player1.DeckZone);
            }
            Minion source = (Minion)Hand(g.Player1, id);
            Play(g, source);
            Assert.True(source.Poisonous);
            if (id == "TOY_517")
            {
                Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "DRG_065");
                Assert.Single(g.Player1.DeckZone);
            }
            else if (id == "WW_300")
            {
                Assert.True(source.HasStealth);
                Turn(g);
                Minion played = (Minion)Hand(g.Player2, "CS2_200");
                Play(g, played);
                Assert.DoesNotContain(played, g.Player2.BoardZone);
                Assert.Contains(enemy, g.Player2.BoardZone);
            }
            else
            {
                Play(g, Hand(g.Player1, "CS2_029"), source);
                Assert.DoesNotContain(source, g.Player1.BoardZone);
                if (id == "EDR_110") Assert.DoesNotContain(enemy, g.Player2.BoardZone);
                if (id == "TLC_468")
                {
                    Assert.Equal(2, g.Player1.BoardZone.Count);
                    Assert.Contains(g.Player1.BoardZone, m => m.Poisonous && m.Health == 2);
                    Assert.Contains(g.Player1.BoardZone, m => m.HasTaunt && m.Health == 2);
                }
            }
        }

        [Theory]
        [InlineData("DMF_070", false)]
        [InlineData("DMF_070", true)]
        public void PoisonousRabbit_CleaveDeathOrderingAndDivineShield(string id, bool shield)
        {
            Game g = Create();
            Minion left = Board(g.Player2, "CS2_200");
            Minion center = Board(g.Player2, "CS2_200");
            Minion right = Board(g.Player2, "CS2_200");
            left.AttackDamage = center.AttackDamage = right.AttackDamage = 0;
            right.HasDivineShield = shield;
            Minion rabbit = (Minion)Hand(g.Player1, id);
            Play(g, rabbit);
            Attack(g, rabbit, center);
            Assert.DoesNotContain(left, g.Player2.BoardZone);
            Assert.DoesNotContain(center, g.Player2.BoardZone);
            Assert.Equal(shield ? 1 : 0, g.Player2.BoardZone.Count);
            if (shield) { Assert.Equal(right.Card.Health, right.Health); Assert.False(right.HasDivineShield); }
        }

        [Theory]
        [InlineData("RLK_529", false)]
        [InlineData("RLK_529", true)]
        public void NoxiousInfiltrator_OnlyRecentFriendlyUndeadActivateBattlecry(string id, bool recent)
        {
            Game g = Create();
            Minion enemy = Board(g.Player2, "CS2_200");
            if (recent)
            {
                Minion undead = Board(g.Player1, "RLK_720");
                Play(g, Hand(g.Player1, "CS2_029"), undead);
            }
            g.Player1.UsedMana = 0;
            Minion source = (Minion)Hand(g.Player1, id);
            if (!recent) Assert.DoesNotContain(g.Player1.Options(), o => o.Source == source && o.Target != null);
            Play(g, source, recent ? enemy : null);
            Assert.Equal(recent ? 0 : 1, g.Player2.BoardZone.Count);
            Assert.True(source.Poisonous);
            if (!recent) Assert.Equal(enemy.Card.Health, enemy.Health);
            if (recent)
            {
                Game extra = Create();
                extra.Player1.NumTurnsLeft = 2;
                Minion dead = Board(extra.Player1, "RLK_720");
                Play(extra, Hand(extra.Player1, "CS2_029"), dead);
                Turn(extra);
                Assert.Equal(extra.Player1, extra.CurrentPlayer);
                Minion survivor = Board(extra.Player2, "CS2_200");
                IPlayable infiltrator = Hand(extra.Player1, id);
                Assert.DoesNotContain(extra.Player1.Options(), o => o.Source == infiltrator && o.Target != null);
                Play(extra, infiltrator);
                Assert.Contains(survivor, extra.Player2.BoardZone);
                Assert.Equal(survivor.Card.Health, survivor.Health);
            }
        }

        [Theory]
        [InlineData("BT_072")]
        [InlineData("CORE_BT_072")]
        [InlineData("DEEP_016")]
        [InlineData("DEEP_032")]
        [InlineData("VAN_CS2_033")]
        public void FreezeRoots_LegalTargetsAndActualFrozenState(string id)
        {
            Game g = Create();
            Minion target = Board(g.Player2, "CS2_200");
            if (id == "DEEP_032")
            {
                Board(g.Player2, "CS2_200");
                int before = g.Player1.Hero.Damage;
                Play(g, Hand(g.Player1, id), target);
                Assert.All(g.Player2.BoardZone, m => Assert.True(m.IsFrozen));
                Assert.Equal(before + 2, g.Player1.Hero.Damage);
            }
            else if (id == "BT_072" || id == "CORE_BT_072")
            {
                Play(g, Hand(g.Player1, id), target);
                Assert.True(target.IsFrozen);
                Assert.Equal(2, g.Player1.BoardZone.Count);
                Assert.All(g.Player1.BoardZone, m => Assert.Equal("CS2_033", m.Card.Id));
            }
            else if (id == "DEEP_016")
            {
                g.Player1.Hero.Damage = 10;
                Play(g, Hand(g.Player1, id));
                g.Player1.Hero.IsExhausted = false;
				Assert.Equal(3, g.Player1.Hero.Weapon.AttackDamage);
				Assert.Equal(3, g.Player1.Hero.Weapon.Durability);
				Assert.False(g.Player1.Hero.IsFrozen);
				Assert.True(g.Player1.Hero.CanAttack);
                Attack(g, g.Player1.Hero, target);
                Assert.True(target.IsFrozen);
                Assert.Equal(13, g.Player1.Hero.Damage); // Ogre hits for 6, heals 3
            }
            else
            {
                Minion water = (Minion)Hand(g.Player1, id);
                Play(g, water); Turn(g); Turn(g);
                Attack(g, water, target);
                Assert.True(target.IsFrozen);
            }
        }

        [Theory]
        [InlineData("VAN_CS2_033")]
        [InlineData("DEEP_016")]
        public void FreezeRoots_CloneEndTurnSilenceAndDamageSource(string id)
        {
            Game g = Create();
            if (id == "DEEP_016")
            {
                Play(g, Hand(g.Player1, id));
                Game weaponClone = g.Clone();
                foreach (Game current in new[] {g, weaponClone})
                {
                    Turn(current); Turn(current); // empty deck fatigue is not damage caused by the weapon
                    Assert.False(current.Player1.Hero.IsFrozen);
                }
                return;
            }
            Minion water = (Minion)Hand(g.Player1, id);
            Play(g, water);
            Play(g, Hand(g.Player1, "EX1_332"), water);
            Turn(g); Turn(g);
            Minion target = Board(g.Player2, "CS2_200");
            Game clone = g.Clone();
            Attack(g, water, target);
            Assert.False(target.IsFrozen);
            Assert.False(((Minion)clone.IdEntityDic[target.Id]).IsFrozen);
        }

        [Theory]
        [InlineData("CAP_803")]
        [InlineData("GDB_468")]
        [InlineData("RLK_592")]
        public void RebornRoots_DeathrattleAndSecondLife(string id)
        {
            Game g = Create();
            Minion ally = Board(g.Player1, "RLK_720");
            if (id == "GDB_468")
            {
                Minion previous = Board(g.Player1, "EX1_556");
                Play(g, Hand(g.Player1, "CS2_029"), previous);
            }
            g.Player1.UsedMana = 0;
            g.Player1.Hero.Damage = 10;
            Minion source = (Minion)Hand(g.Player1, id);
            Play(g, source);
            if (id == "RLK_592") Assert.Equal(10, ally.AttackDamage);
            source.Damage = source.BaseHealth - 1;
            g.Player1.UsedMana = 0;
            Play(g, Hand(g.Player1, "CS2_008"), source);
            Minion second = g.Player1.BoardZone.Single(m => m.Card.Id == id);
            Assert.NotEqual(source.Id, second.Id);
            Assert.Equal(1, second.Health);
            Assert.Equal(1, second[GameTag.HAS_BEEN_REBORN]);
            if (id == "CAP_803") Assert.Equal(7, g.Player1.Hero.Damage);
            if (id == "GDB_468") Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == "EX1_556");
            if (id == "RLK_592") Assert.Equal(15, ally.AttackDamage);
            g.Player1.UsedMana = 0;
            Play(g, Hand(g.Player1, "CS2_008"), second);
            Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == id);
        }

        [Theory]
        [InlineData("CAP_800")]
        public void RebornSteed_FullHealthPermanentEnchantmentsAndClone(string id)
        {
            Game g = Create();
            Minion source = (Minion)Hand(g.Player1, id);
            Play(g, source);
            Play(g, Hand(g.Player1, "CS2_009"), source);
            Assert.Equal(6, source.BaseHealth); // Mark of the Wild +2/+3
            Game clone = g.Clone();
            foreach (Game current in new[] { g, clone })
            {
                Minion victim = (Minion)current.IdEntityDic[source.Id];
                current.Player1.UsedMana = 0;
                Play(current, Hand(current.Player1, "CS2_029"), victim);
                Minion second = current.Player1.BoardZone.Single(m => m.Card.Id == id);
                Assert.Equal(6, second.Health);
                Assert.Equal(6, second.BaseHealth);
                Assert.Equal(4, second.AttackDamage);
                Assert.Equal(1, second[GameTag.HAS_BEEN_REBORN]);
                current.Player1.UsedMana = 0;
                Play(current, Hand(current.Player1, "EX1_332"), second);
                Assert.Equal(3, second.BaseHealth);
                Assert.Equal(2, second.AttackDamage);
            }
            Game temporary = Create();
            Minion steed = (Minion)Hand(temporary.Player1, id);
            Play(temporary, steed);
            Play(temporary, Hand(temporary.Player1, "CS2_188"), steed);
            Assert.Equal(4, steed.AttackDamage);
            Play(temporary, Hand(temporary.Player1, "CS2_029"), steed);
            Minion reborn = temporary.Player1.BoardZone.Single(m => m.Card.Id == id);
            Assert.Equal(4, reborn.AttackDamage);
            Turn(temporary);
            Assert.Equal(2, reborn.AttackDamage);
            Game blocked = Create();
            Minion blockedSteed = (Minion)Hand(blocked.Player1, id);
            Play(blocked, blockedSteed);
            Play(blocked, Hand(blocked.Player1, "CS2_188"), blockedSteed);
            for (int i = 0; i < 5; i++) Board(blocked.Player1, "CS2_200");
            blocked.Player1.UsedMana = 0;
            Play(blocked, Hand(blocked.Player1, "EX1_158"));
            blocked.Player1.UsedMana = 0;
            Play(blocked, Hand(blocked.Player1, "CS2_029"), blockedSteed);
            Assert.Equal(7, blocked.Player1.BoardZone.Count);
            Assert.DoesNotContain(blocked.Player1.BoardZone, m => m.Card.Id == id);
            Game blockedClone = blocked.Clone(resetRandomSeed: false);
            Turn(blockedClone);
            Assert.Equal(7, blockedClone.Player1.BoardZone.Count);
        }

        private static Game Create()
        {
            var g = new Game(new GameConfig { RandomSeed = 251952, StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE, FillDecks = false, Shuffle = false });
            g.StartGame();
            foreach (Controller c in new[] { g.Player1, g.Player2 })
            {
                foreach (IPlayable p in c.HandZone.ToArray()) c.HandZone.Remove(p);
                foreach (IPlayable p in c.DeckZone.ToArray()) c.DeckZone.Remove(p);
                c.BaseMana = 10; c.UsedMana = 0;
            }
            return g;
        }
        private static IPlayable Hand(Controller c, string id) => Generic.DrawCard(c, Cards.FromId(id));
        private static Minion Board(Controller c, string id) => (Minion)Entity.FromCard(c, Cards.FromId(id), zone: c.BoardZone);
        private static void Play(Game g, IPlayable source, IPlayable target = null)
        {
            var option = g.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == source && (target == null || o.Target == target));
            Assert.NotNull(option); g.Process(option);
        }
        private static void Attack(Game g, ICharacter source, ICharacter target)
        {
            var option = g.CurrentPlayer.Options().FirstOrDefault(o =>
                (source is Hero ? o.PlayerTaskType == PlayerTaskType.HERO_ATTACK : o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == source)
                && o.Target == target);
            Assert.NotNull(option); g.Process(option);
        }
        private static void Turn(Game g)
        {
            g.Process(g.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN));
            g.CurrentPlayer.UsedMana = 0;
        }
    }
}
