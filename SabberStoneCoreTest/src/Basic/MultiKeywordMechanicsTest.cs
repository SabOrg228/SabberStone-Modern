// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public sealed class MultiKeywordMechanicsTest
    {
        [Fact]
        public void Frenzy_Thrasher_SurvivalOneShotAndClone()
        {
            Game game = Create();
            Minion m = PlayMinion(game, "BAR_024");
            Game clone = game.Clone(resetRandomSeed: false);
            Damage(game, m, 1);
            Assert.Equal(27, game.CurrentOpponent.Hero.Health);
            Damage(game, m, 1);
            Assert.Equal(27, game.CurrentOpponent.Hero.Health);
            Assert.Equal(30, clone.CurrentOpponent.Hero.Health);
            Damage(clone, (Minion)clone.IdEntityDic[m.Id], 1);
            Assert.Equal(27, clone.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void Frenzy_DivineShieldLethalAndSilenceDoNotTrigger()
        {
            Game game = Create();
            Minion m = PlayMinion(game, "BAR_024");
            m.HasDivineShield = true;
            Damage(game, m, 1);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
            m.Silence();
            Damage(game, m, 1);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
            Minion other = PlayMinion(game, "BAR_024");
            Damage(game, other, 3);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
            Assert.DoesNotContain(other, game.CurrentPlayer.BoardZone);
        }

        internal static Game Create()
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952, StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE,
                FillDecks = true, FillDecksPredictably = true, Shuffle = false
            });
            game.StartGame();
            game.CurrentPlayer.HandZone.GetAll().ToList().ForEach(p => game.CurrentPlayer.HandZone.Remove(p));
            game.CurrentPlayer.BaseMana = 10;
            game.CurrentPlayer.UsedMana = 0;
            return game;
        }

        internal static IPlayable Hand(Game game, string id) => Generic.DrawCard(game.CurrentPlayer, Cards.FromId(id));

        internal static void Play(Game game, IPlayable card, ICharacter target = null)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == card && o.Target == target);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        internal static Minion PlayMinion(Game game, string id)
        {
            IPlayable card = Hand(game, id);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, card);
            return Assert.IsType<Minion>(card);
        }

        internal static void Damage(Game game, ICharacter target, int amount)
        {
            game.CurrentPlayer.UsedMana = 0;
            if (amount == 1)
            {
                game.CurrentPlayer.Hero.HeroPower.IsExhausted = false;
                var task = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER && o.Target == target);
                Assert.True(game.Process(task));
                return;
            }
            IPlayable spell = Hand(game, amount == 2 ? "DS1_185" : amount == 3 ? "CS2_024" : "CS2_029");
            Play(game, spell, target);
        }

        [Theory]
        [InlineData("BAR_021")]
        [InlineData("BAR_070")]
        [InlineData("BAR_071")]
        [InlineData("BAR_073")]
        [InlineData("BAR_078")]
        [InlineData("BAR_320")]
        [InlineData("BAR_538")]
        [InlineData("BAR_840")]
        [InlineData("BAR_843")]
        [InlineData("WC_008")]
        [InlineData("WC_026")]
        public void Frenzy_RootEffectsThroughLegalDamage(string id)
        {
            Game game = Create();
            Minion friend = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.BoardZone);
            Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_182"), zone: game.CurrentOpponent.BoardZone);
            Minion m = PlayMinion(game, id);
            IPlayable held = Hand(game, "CS2_182");
            int beforeEnemy = enemy.Health;
            Damage(game, m, 1);
            switch (id)
            {
                case "BAR_021": Assert.Equal(1, game.CurrentPlayer.Hero.Armor); break;
                case "BAR_070": Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(p => p.Card.Id == id)); break;
                case "BAR_071": Assert.DoesNotContain(enemy, game.CurrentOpponent.BoardZone); break;
                case "BAR_073": Assert.Equal(6, friend.AttackDamage); Assert.Equal(7, friend.BaseHealth); break;
                case "BAR_078": Assert.Equal(beforeEnemy - m.AttackDamage, enemy.Health); break;
                case "BAR_320": Assert.Equal(3, held.Cost); break;
                case "BAR_538":
                    Minion transformed = game.CurrentPlayer.BoardZone.Single(p => p.Card.Id == "BAR_538t");
                    Assert.True(transformed.HasTaunt); Assert.Equal(7, transformed.Health); break;
                case "BAR_840": Assert.Equal(beforeEnemy - 1, enemy.Health); break;
                case "BAR_843": Assert.Equal(2, m.AttackDamage); break;
                case "WC_008": Assert.Equal(4, game.CurrentPlayer.BoardZone.Count(p => p.Card.Id == "BAR_035t" && p[GameTag.RUSH] == 1 && p.AttackDamage == 1 && p.Health == 1)); break;
                case "WC_026":
                    Assert.Equal(8, game.CurrentPlayer.Hero.Armor);
                    Damage(game, m, 6); Damage(game, m, 2);
                    Assert.Equal("WC_026t", game.CurrentPlayer.Hero.Weapon.Card.Id);
                    Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.AttackDamage);
                    Assert.Equal(5, game.CurrentPlayer.Hero.Weapon.Durability);
                    break;
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Finale_AudioMedic_UsesRemainingManaAtPayment(bool finale)
        {
            Game game = Create();
            IPlayable card = Hand(game, "ETC_325");
            game.CurrentPlayer.BaseMana = finale ? 2 : 3;
            Play(game, card);
            Assert.Equal(finale, ((Minion)card).HasLifeSteal);
            Assert.Equal(finale ? 0 : 1, game.CurrentPlayer.RemainingMana);
            Assert.Equal(1, card[GameTag.RUSH]);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Quickdraw_Rehydrate_NewAndHeldCards(bool fresh)
        {
            Game game = Create();
            IPlayable card = Hand(game, "WW_823");
            if (!fresh) NextTurn(game);
            game.CurrentPlayer.Hero.Damage = 10;
            game.CurrentPlayer.UsedMana = 0;
            Game clone = game.Clone(resetRandomSeed: false);
            Play(game, card, game.CurrentPlayer.Hero);
            Assert.Equal(27, game.CurrentPlayer.Hero.Health);
            Assert.Equal(fresh ? 10 : 8, game.CurrentPlayer.RemainingMana);
            Assert.Equal(20, clone.CurrentPlayer.Hero.Health);
            Play(clone, clone.IdEntityDic[card.Id] as IPlayable, clone.CurrentPlayer.Hero);
            Assert.Equal(fresh ? 10 : 8, clone.CurrentPlayer.RemainingMana);
        }

        private static void NextTurn(Game game)
        {
            Assert.True(game.Process(game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.True(game.Process(game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            game.CurrentPlayer.BaseMana = 10;
            game.CurrentPlayer.UsedMana = 0;
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Corrupt_StrictHigherCurrentCostUpgradesInHand(bool higher)
        {
            Game game = Create();
            IPlayable card = Hand(game, "DMF_064");
            IPlayable activator = Hand(game, "CS2_182");
            activator.Cost = higher ? 6 : 5;
            Play(game, activator);
            Assert.Equal(higher ? "DMF_064t" : "DMF_064", card.Card.Id);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, card);
            var m = (Minion)card;
            Assert.Equal(higher ? 8 : 5, m.AttackDamage);
            Assert.Equal(higher ? 8 : 5, m.Health);
            Assert.Equal(higher, m.HasTaunt);
            Assert.True(m.HasDivineShield);
        }

        [Fact]
        public void Infuse_FamishedFool_FriendlyDeathsInHandUpgradeAndDrawThree()
        {
            Game game = Create();
            IPlayable card = Hand(game, "REV_019");
            KillTokens(game, 3);
            Assert.Equal("REV_019", card.Card.Id);
            Game clone = game.Clone(resetRandomSeed: false);
            KillTokens(game, 1);
            Assert.Equal("REV_019t", card.Card.Id);
            Assert.Equal("REV_019", ((IPlayable)clone.IdEntityDic[card.Id]).Card.Id);
            int hand = game.CurrentPlayer.HandZone.Count;
            Play(game, card);
            Assert.Equal(hand + 2, game.CurrentPlayer.HandZone.Count);
        }

        private static void KillTokens(Game game, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Minion m = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_171"), zone: game.CurrentPlayer.BoardZone);
                Damage(game, m, 1);
            }
        }

        [Fact]
        public void Forge_Crusher_SpendsTwoAndUpgradesWithoutPlaying()
        {
            Game game = Create();
            IPlayable card = Hand(game, "TTN_042");
            int plays = game.CurrentPlayer.NumCardsPlayedThisTurn;
            PlayerTask forge = game.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType.ToString() == "FORGE" && o.Source == card);
            Assert.NotNull(forge);
            Assert.True(game.Process(forge));
            Assert.Equal("TTN_042t", card.Card.Id);
            Assert.Equal(8, game.CurrentPlayer.RemainingMana);
            Assert.Equal(plays, game.CurrentPlayer.NumCardsPlayedThisTurn);
            Assert.Empty(game.CurrentPlayer.BoardZone);
            Play(game, card);
            Assert.Equal(6, ((Minion)card).AttackDamage);
            Assert.Equal(5, ((Minion)card).Health);
            Assert.Equal(5, game.CurrentPlayer.RemainingMana);
        }

        [Fact]
        public void Overheal_InjuredHauler_RepeatedExcessOnlyAndSilence()
        {
            Game game = Create();
            Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_182"), zone: game.CurrentOpponent.BoardZone);
            Minion hauler = PlayMinion(game, "WW_381");
            Assert.Equal(3, hauler.Health);
            Heal(game, hauler, 4);
            Assert.Equal(5, enemy.Health);
            Heal(game, hauler, 2);
            Assert.Equal(3, enemy.Health);
            hauler.Silence();
            Heal(game, hauler, 2);
            Assert.Equal(3, enemy.Health);
        }

        private static void Heal(Game game, ICharacter target, int amount)
        {
            game.CurrentPlayer.UsedMana = 0;
            if (amount == 4) Play(game, Hand(game, "DMF_174"), target);
            else
            {
                // Lesser Heal through the ordinary hero-power task.
                game.CurrentPlayer.Hero.HeroPower = (HeroPower)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS1h_001"));
                game.CurrentPlayer.Hero.HeroPower.IsExhausted = false;
                Assert.True(game.Process(game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER && o.Target == target)));
            }
        }

        [Theory]
        [InlineData("DMF_064", "DMF_064t", 5, 5, 8, 8)]
        [InlineData("DMF_073", "DMF_073t", 3, 2, 3, 2)]
        [InlineData("DMF_078", "DMF_078t", 6, 6, 6, 6)]
        [InlineData("DMF_080", "DMF_080t", 4, 4, 8, 8)]
        [InlineData("DMF_083", "DMF_083t", 1, 5, 1, 5)]
        [InlineData("DMF_184", "DMF_184t", 4, 3, 4, 7)]
        [InlineData("DMF_247", "DMF_247t", 2, 5, 3, 6)]
        [InlineData("DMF_517", "DMF_517a", 3, 2, 5, 2)]
        [InlineData("YOP_025", "YOP_025t", 3, 4, 5, 6)]
        public void Corrupt_NativeFormsAndKeywordGains(string id, string form, int baseAttack, int baseHealth, int attack, int health)
        {
            foreach (bool upgrade in new[] { false, true })
            {
                Game game = Create();
                IPlayable card = Hand(game, id);
                IPlayable activator = Hand(game, "CS2_182");
                activator.Cost = card.Cost + (upgrade ? 1 : 0);
                Play(game, activator);
                Assert.Equal(upgrade ? form : id, card.Card.Id);
                game.CurrentPlayer.UsedMana = 0;
                int cost = id == "DMF_078" && upgrade ? 0 : Cards.FromId(id).Cost;
                Assert.Equal(cost, card.Cost);
                Play(game, card);
                Minion m = (Minion)card;
                Assert.Equal(upgrade ? attack : baseAttack, m.AttackDamage);
                Assert.Equal(upgrade ? health : baseHealth, m.Health);
                if (id == "DMF_064") { Assert.True(m.HasDivineShield); Assert.Equal(upgrade, m.HasTaunt); }
                if (id == "DMF_073") { Assert.True(m.HasDivineShield); Assert.Equal(upgrade, m.IsRush); }
                if (id == "DMF_080") Assert.True(m.IsRush);
                if (id == "DMF_083") Assert.Equal(upgrade, m.Poisonous);
                if (id == "DMF_247") { Assert.True(m.HasTaunt); Assert.Equal(upgrade, m.HasLifeSteal); }
                if (id == "DMF_517") Assert.Equal(upgrade, m.HasStealth);
                Assert.Equal(10 - cost, game.CurrentPlayer.RemainingMana);
            }
        }

        [Theory]
        [InlineData("DMF_101")]
        [InlineData("DMF_174")]
        [InlineData("DMF_701")]
        [InlineData("DMF_730")]
        public void Corrupt_ActiveEffectsOrdinaryAndUpgraded(string id)
        {
            foreach (bool upgrade in new[] { false, true })
            {
                Game game = Create();
                IPlayable card = Hand(game, id);
                IPlayable activator = Hand(game, "CS2_182");
                activator.Cost = card.Cost + (upgrade ? 1 : 0);
                Play(game, activator);
                game.CurrentPlayer.UsedMana = 0;
                Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_182"), zone: game.CurrentOpponent.BoardZone);
                game.CurrentOpponent.Hero.Damage = 10;
                ICharacter target = id == "DMF_101" ? enemy : id == "DMF_730" ? null : game.CurrentOpponent.Hero;
                Play(game, card, target);
                switch (id)
                {
                    case "DMF_101": if (upgrade) Assert.DoesNotContain(enemy, game.CurrentOpponent.BoardZone); else Assert.Equal(2, enemy.Health); break;
                    case "DMF_174": Assert.Equal(upgrade ? 16 : 24, game.CurrentOpponent.Hero.Health); break;
                    case "DMF_701": Assert.Equal(16, game.CurrentOpponent.Hero.Health); Assert.Equal(upgrade ? 3 : 5, enemy.Health); break;
                    case "DMF_730": Assert.Equal(4, game.CurrentPlayer.Hero.AttackDamage); Assert.Equal(upgrade ? 6 : 0, game.CurrentPlayer.Hero.Armor); NextTurn(game); Assert.Equal(0, game.CurrentPlayer.Hero.AttackDamage); break;
                }
            }
        }

        [Theory]
        [InlineData("REV_013", 5)]
        [InlineData("REV_019", 4)]
        [InlineData("REV_601", 3)]
        [InlineData("REV_956", 3)]
        [InlineData("REV_957", 4)]
        [InlineData("NX2_011", 6)]
        public void Infuse_AllScopedRoots_BaseAndInfusedEffects(string id, int count)
        {
            foreach (bool upgrade in new[] { false, true })
            {
                Game game = Create();
                IPlayable card = Hand(game, id);
                if (upgrade) KillTokens(game, count);
                Assert.Equal(upgrade ? id + "t" : id, card.Card.Id);
                game.CurrentPlayer.UsedMana = 0;
                int hand = game.CurrentPlayer.HandZone.Count;
                ICharacter target = id == "REV_601" || id == "REV_013" && upgrade ? game.CurrentOpponent.Hero : null;
                Play(game, card, target);
                switch (id)
                {
                    case "REV_013": Assert.Equal(upgrade ? 25 : 30, game.CurrentOpponent.Hero.Health); break;
                    case "REV_019": Assert.Equal(hand - 1 + (upgrade ? 3 : 1), game.CurrentPlayer.HandZone.Count); break;
                    case "REV_601": Assert.Equal(27, game.CurrentOpponent.Hero.Health); Assert.Equal(upgrade ? hand : hand - 1, game.CurrentPlayer.HandZone.Count); if (upgrade) Assert.Equal("REV_601", game.CurrentPlayer.HandZone.Last().Card.Id); break;
                    case "REV_956": Assert.Equal(upgrade ? 4 : 2, ((Minion)card).AttackDamage); Assert.Equal(upgrade ? 5 : 3, ((Minion)card).Health); Assert.True(((Minion)card).HasTaunt); break;
                    case "REV_957": Assert.Equal(upgrade ? 10 : 6, game.CurrentPlayer.RemainingMana); Assert.True(((Minion)card).HasLifeSteal); break;
                    case "NX2_011": Assert.Equal(upgrade ? 9 : 4, game.CurrentPlayer.RemainingMana); Assert.Equal(hand + 2, game.CurrentPlayer.HandZone.Count); break;
                }
            }
        }

        [Theory]
        [InlineData("TTN_042")]
        [InlineData("TTN_457")]
        [InlineData("TTN_724")]
        [InlineData("TTN_753")]
        [InlineData("TTN_865")]
        [InlineData("YOG_502")]
        [InlineData("YOG_525")]
        [InlineData("DEEP_024")]
        public void Forge_AllScopedRoots_OriginalAndForgedEffects(string id)
        {
            foreach (bool upgrade in new[] { false, true })
            {
                Game game = Create();
                game.CurrentPlayer.GainCorpses(3);
                game.CurrentPlayer.Hero.Armor = 2;
                game.CurrentPlayer.Hero.Damage = 10;
                IPlayable card = Hand(game, id);
                IPlayable held = Hand(game, "CS2_182");
                if (upgrade) Forge(game, card);
                Assert.Equal(upgrade ? id + "t" : id, card.Card.Id);
                Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_200"), zone: game.CurrentOpponent.BoardZone);
                Minion other = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_200"), zone: game.CurrentOpponent.BoardZone);
                game.CurrentPlayer.UsedMana = 0;
                int hand = game.CurrentPlayer.HandZone.Count;
                int opposingHand = game.CurrentOpponent.HandZone.Count;
                ICharacter target = id == "TTN_753" ? enemy : id == "TTN_457" || id == "DEEP_024" ? game.CurrentOpponent.Hero : null;
                Play(game, card, target);
                switch (id)
                {
                    case "TTN_042": Assert.Equal(upgrade ? 6 : 3, ((Minion)card).AttackDamage); Assert.Equal(upgrade ? 5 : 3, ((Minion)card).Health); Assert.True(((Minion)card).IsRush); break;
                    case "TTN_457": Assert.Equal(upgrade ? 6 : 0, game.CurrentPlayer.Corpses); Assert.Equal(27, game.CurrentOpponent.Hero.Health); break;
                    case "TTN_724": Assert.Equal(upgrade ? 4 : 2, game.CurrentPlayer.RemainingMana); Assert.True(((Minion)card).HasTaunt); Assert.Equal(8, ((Minion)card).Health); break;
                    case "TTN_753": Assert.Equal(upgrade ? 4 : 9, game.CurrentOpponent.BoardZone.Sum(m => m.Health)); break;
                    case "TTN_865": Assert.Equal(upgrade ? opposingHand + 2 : hand + 1, game.CurrentPlayer.HandZone.Count); break;
                    case "YOG_502": Assert.Equal(upgrade ? 5 : 2, game.CurrentPlayer.Hero.Armor); Assert.Equal(upgrade ? 2 : 5, enemy.Health); Assert.Equal(upgrade ? 2 : 5, other.Health); break;
                    case "YOG_525": Assert.Equal(upgrade ? 6 : 5, ((Minion)held).AttackDamage); Assert.Equal(upgrade ? 7 : 6, ((Minion)held).Health); break;
                    case "DEEP_024": Assert.Equal(25, game.CurrentOpponent.Hero.Health); Assert.Equal(25, game.CurrentPlayer.Hero.Health); break;
                }
            }
        }

        private static void Forge(Game game, IPlayable card)
        {
            var task = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.FORGE && o.Source == card);
            Assert.True(game.Process(task));
        }

        [Theory]
        [InlineData("ETC_075")]
        [InlineData("ETC_099")]
        [InlineData("ETC_209")]
        [InlineData("ETC_543")]
        [InlineData("JAM_017")]
        [InlineData("JAM_024")]
        public void Finale_AllOtherScopedRoots_BonusAndNonBonus(string id)
        {
            foreach (bool bonus in new[] { false, true })
            {
                Game game = Create();
                Minion friend = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.BoardZone);
                Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_182"), zone: game.CurrentOpponent.BoardZone);
                if (id == "ETC_075")
                {
                    var weapon = Hand(game, "CS2_106");
                    Play(game, weapon);
                }
                IPlayable card = Hand(game, id);
                game.CurrentPlayer.BaseMana = card.Cost + (bonus ? 0 : 1);
                game.CurrentPlayer.UsedMana = 0;
                int hand = game.CurrentPlayer.HandZone.Count;
                ICharacter target = id == "JAM_017" ? friend : id == "ETC_209" && !bonus || id == "ETC_099" && bonus ? enemy : null;
                Play(game, card, target);
                switch (id)
                {
                    case "ETC_075": Assert.Equal(hand + 1, game.CurrentPlayer.HandZone.Count); Assert.Equal(bonus ? 5 : 3, game.CurrentPlayer.Hero.Weapon.AttackDamage); break;
                    case "ETC_099": Assert.Equal(!bonus, game.CurrentOpponent.BoardZone.Contains(enemy)); break;
                    case "ETC_209": Assert.Equal(3, enemy.Health); Assert.Equal(bonus ? 28 : 30, game.CurrentOpponent.Hero.Health); break;
                    case "ETC_543": Assert.Equal(bonus, friend.HasDivineShield); Assert.True(((Minion)card).HasDivineShield); break;
                    case "JAM_017": Assert.True(friend.IsRush); Assert.Equal(bonus ? 5 : 4, friend.AttackDamage); Assert.Equal(bonus ? 6 : 5, friend.Health); break;
                    case "JAM_024": Assert.Equal(bonus ? 6 : 4, friend.AttackDamage); Assert.Equal(bonus ? 7 : 5, friend.Health); break;
                }
                Assert.Equal(bonus ? 0 : 1, game.CurrentPlayer.RemainingMana);
            }
        }

        [Theory]
        [InlineData("WW_360")]
        [InlineData("WW_363")]
        [InlineData("WW_365")]
        [InlineData("WW_377")]
        [InlineData("WW_434")]
        [InlineData("WW_808")]
        [InlineData("DEEP_024")]
        public void Quickdraw_ScopedRoots_FreshVersusHeld(string id)
        {
            foreach (bool fresh in new[] { false, true })
            {
                Game game = Create();
                IPlayable card = Hand(game, id);
                if (!fresh) NextTurn(game);
                game.CurrentPlayer.Hero.Damage = 10;
                Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_182"), zone: game.CurrentOpponent.BoardZone);
                Minion neighbor = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_182"), zone: game.CurrentOpponent.BoardZone);
                ICharacter target = id == "WW_365" || id == "WW_377" && !fresh ? enemy : (id == "WW_434" || id == "DEEP_024") && fresh ? game.CurrentOpponent.Hero : null;
                Play(game, card, target);
                switch (id)
                {
                    case "WW_360": Assert.Equal(fresh ? 3 : 2, game.CurrentPlayer.BoardZone.Count); break;
                    case "WW_363": Assert.Equal(fresh ? 1 : 0, game.CurrentPlayer.HandZone.Count(p => p.Card.Id == "GAME_005")); break;
                    case "WW_365": Assert.Equal(!fresh, game.CurrentOpponent.BoardZone.Contains(enemy)); if (!fresh) { Assert.Equal(1, enemy.Health); Assert.Equal(1, enemy.AttackDamage); } break;
                    case "WW_377": Assert.Equal(3, enemy.Health); Assert.Equal(3, neighbor.Health); Assert.Equal(fresh ? 28 : 30, game.CurrentOpponent.Hero.Health); break;
                    case "WW_434": Assert.Equal(fresh ? 24 : 30, game.CurrentOpponent.Hero.Health); Assert.Equal(fresh ? 26 : 20, game.CurrentPlayer.Hero.Health); break;
                    case "DEEP_024": Assert.Equal(fresh ? 25 : 30, game.CurrentOpponent.Hero.Health); Assert.Equal(fresh ? 25 : 20, game.CurrentPlayer.Hero.Health); break;
                    case "WW_808": Assert.Equal(fresh, ((Minion)card).IsImmune); Assert.True(((Minion)card).Poisonous); Assert.True(((Minion)card).IsRush); NextTurn(game); Assert.False(((Minion)card).IsImmune); break;
                }
            }
        }

        [Theory]
        [InlineData("ETC_334")]
        [InlineData("JAM_024")]
        public void Overheal_OtherRoots_RepeatedAndIsolatedFromOtherHealing(string id)
        {
            Game game = Create();
            Minion friend = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.BoardZone);
            Minion card = PlayMinion(game, id);
            if (id == "ETC_334") { Assert.Equal(4, card.Health); Heal(game, card, 4); }
            Heal(game, friend, 2);
            Assert.Equal(30, game.CurrentOpponent.Hero.Health);
            Assert.Equal(4, friend.AttackDamage);
            Heal(game, card, 2);
            if (id == "ETC_334") Assert.Equal(25, game.CurrentOpponent.Hero.Health);
            else { Assert.Equal(6, friend.AttackDamage); Assert.Equal(7, friend.Health); }
            Heal(game, card, 2);
            if (id == "ETC_334") Assert.Equal(20, game.CurrentOpponent.Hero.Health);
            else Assert.Equal(8, friend.AttackDamage);
        }

        [Fact]
        public void Forge_EndlessCostReductionCloneAndManaBoundaries()
        {
            Game game = Create();
            IPlayable giant = Hand(game, "TTN_724");
            game.CurrentPlayer.BaseMana = 1;
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.FORGE);
            Assert.False(game.Process(ForgeTask.Any(game.CurrentPlayer, giant)));
            Assert.Equal("TTN_724", giant.Card.Id);
            game.CurrentPlayer.BaseMana = 10;
            Game clone = game.Clone(resetRandomSeed: false);
            for (int i = 1; i <= 5; i++)
            {
                Forge(game, giant);
                Assert.Equal(Math.Max(0, 8 - i * 2), giant.Cost);
                Assert.Equal(10 - i * 2, game.CurrentPlayer.RemainingMana);
            }
            Assert.Equal("TTN_724", ((IPlayable)clone.IdEntityDic[giant.Id]).Card.Id);
            Assert.Equal(8, ((IPlayable)clone.IdEntityDic[giant.Id]).Cost);
            Assert.Equal(10, clone.CurrentPlayer.RemainingMana);
            Assert.Equal(0, game.CurrentPlayer.NumCardsPlayedThisTurn);
            Assert.False(game.CurrentPlayer.IsComboActive);
        }

        [Fact]
        public void Forge_PreservesHandBuffDiscountAndPosition()
        {
            Game game = Create();
            IPlayable crusher = Hand(game, "TTN_042");
            PlayMinion(game, "YOG_525");
            // An existing hand-cost enchantment, not a naked modified-cost setter.
            PlayMinion(game, "BAR_320");
            Damage(game, game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "BAR_320"), 1);
            Assert.Equal(2, crusher.Cost);
            int position = crusher.ZonePosition;
            Game clone = game.Clone(resetRandomSeed: false);
            IPlayable clonedCrusher = (IPlayable)clone.IdEntityDic[crusher.Id];
            Forge(clone, clonedCrusher);
            Assert.Equal(2, clonedCrusher.Cost);
            Assert.Equal("TTN_042", crusher.Card.Id);
            Forge(game, crusher);
            Assert.Equal(position, crusher.ZonePosition);
            Assert.Equal(2, crusher.Cost);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, crusher);
            Assert.Equal(7, ((Minion)crusher).AttackDamage);
            Assert.Equal(6, ((Minion)crusher).Health);
            ((Minion)crusher).Silence();
            Assert.Equal(6, ((Minion)crusher).AttackDamage);
            Assert.Equal(5, ((Minion)crusher).Health);
        }

        [Fact]
        public void Infuse_DoesNotCountOpponentOrDeckDeathsAndResetsOnLeavingHand()
        {
            Game game = Create();
            IPlayable fool = Hand(game, "REV_019");
            Minion enemy = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_171"), zone: game.CurrentOpponent.BoardZone);
            Damage(game, enemy, 1);
            KillTokens(game, 3);
            Assert.Equal("REV_019", fool.Card.Id);
            game.CurrentPlayer.HandZone.Remove(fool);
            game.CurrentPlayer.DeckZone.GetAll().ToList().ForEach(p => game.CurrentPlayer.DeckZone.Remove(p));
            game.CurrentPlayer.DeckZone.Add(fool);
            KillTokens(game, 1);
            Assert.Equal("REV_019", fool.Card.Id);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, Hand(game, "CS2_023"));
            Assert.Contains(fool, game.CurrentPlayer.HandZone);
            KillTokens(game, 3);
            Assert.Equal("REV_019", fool.Card.Id);
            KillTokens(game, 1);
            Assert.Equal("REV_019t", fool.Card.Id);
        }

        [Fact]
        public void Corrupt_NewlyDrawnCardDoesNotUpgradeFromDrawingSpell()
        {
            Game game = Create();
            game.CurrentPlayer.DeckZone.GetAll().ToList().ForEach(p => game.CurrentPlayer.DeckZone.Remove(p));
            IPlayable cobra = Entity.FromCard(game.CurrentPlayer, Cards.FromId("DMF_083"), zone: game.CurrentPlayer.DeckZone);
            Play(game, Hand(game, "CS2_023"));
            Assert.Contains(cobra, game.CurrentPlayer.HandZone);
            Assert.Equal("DMF_083", cobra.Card.Id);
        }

        [Fact]
        public void Finale_TemporaryManaAndZeroCostAreCapturedBeforeEffects()
        {
            Game game = Create();
            Minion friend = (Minion)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.BoardZone);
            game.CurrentPlayer.BaseMana = 0;
            game.CurrentPlayer.TemporaryMana = 1;
            Play(game, Hand(game, "JAM_017"), friend);
            Assert.Equal(4, friend.AttackDamage);
            game.CurrentPlayer.TemporaryMana = 0;
            Play(game, Hand(game, "JAM_017"), friend);
            Assert.Equal(5, friend.AttackDamage);
            Assert.Equal(6, friend.Health);
        }

        [Fact]
        public void Quickdraw_ComboUsesOneCoinAndCopyOnBoardHasNoBattlecry()
        {
            Game game = Create();
            IPlayable wrangler = Hand(game, "WW_363");
            Play(game, Hand(game, "GAME_005"));
            Play(game, wrangler);
            Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "GAME_005");
            game.CurrentPlayer.UsedMana = 0;
            PlayMinion(game, "WW_360");
            Assert.Equal(3, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "WW_360"));
        }

        [Fact]
        public void Forge_SplitSpellDamageIsTotalAndSeededCloneReproducible()
        {
            Game game = Create();
            Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_052"), zone: game.CurrentPlayer.BoardZone);
            Minion one = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_200"), zone: game.CurrentOpponent.BoardZone);
            Minion two = (Minion)Entity.FromCard(game.CurrentOpponent, Cards.FromId("CS2_200"), zone: game.CurrentOpponent.BoardZone);
            one.BaseHealth = 30; two.BaseHealth = 30;
            IPlayable flames = Hand(game, "TTN_753");
            Forge(game, flames);
            Game clone = game.Clone(resetRandomSeed: false);
            Play(game, flames, one);
            Play(clone, (IPlayable)clone.IdEntityDic[flames.Id], (Minion)clone.IdEntityDic[one.Id]);
            Assert.Equal(48, game.CurrentOpponent.BoardZone.Sum(m => m.Health));
            Assert.Equal(one.Health, ((Minion)clone.IdEntityDic[one.Id]).Health);
            Assert.Equal(two.Health, ((Minion)clone.IdEntityDic[two.Id]).Health);
        }

        [Fact]
        public void WeaponDamage_TaskAmountDoesNotLeakAcrossGames()
        {
            var damage = new DamageWeaponTask(false, 2);
            Game first = Create();
            Play(first, Hand(first, "EX1_366"));
            Weapon worn = first.CurrentPlayer.Hero.Weapon;
            worn.Damage = 4;
            damage.Process(first, first.CurrentPlayer, worn, null);
            Assert.Equal(0, worn.Durability);

            Game second = Create();
            Play(second, Hand(second, "EX1_366"));
            Weapon fresh = second.CurrentPlayer.Hero.Weapon;
            damage.Process(second, second.CurrentPlayer, fresh, null);
            Assert.Equal(3, fresh.Durability);
        }

        [Fact]
        public void Finale_Cultist_DoesNotRequireTargetAtFinale()
        {
            Game game = Create();
            IPlayable cultist = Hand(game, "ETC_209");
            game.CurrentPlayer.UsedMana = 10 - cultist.Cost;
            PlayerTask play = game.CurrentPlayer.Options(skipPrePhase: false).SingleOrDefault(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == cultist && o.Target == null);
            Assert.NotNull(play);
            Assert.True(game.Process(play));
            Assert.Equal(28, game.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void Quickdraw_HeatWave_ChangesTargetRequirementsWhenFresh()
        {
            Game game = Create();
            IPlayable wave = Hand(game, "WW_377");
            PlayerTask play = game.CurrentPlayer.Options(skipPrePhase: false).SingleOrDefault(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == wave && o.Target == null);
            Assert.NotNull(play);
            Assert.True(game.Process(play));
            Assert.Equal(28, game.CurrentOpponent.Hero.Health);

            IPlayable oldWave = Hand(game, "WW_377");
            NextTurn(game);
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == oldWave);
        }
    }
}
