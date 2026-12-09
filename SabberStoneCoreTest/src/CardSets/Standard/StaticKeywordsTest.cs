// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Tests 210 minions with static keywords against snapshot stats.
    // Each case plays the card through Options, checks its tags and exercises its keyword in a fresh game.
    public sealed class StaticKeywordsTest
    {
        private static Game CreateGame()
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.PRIEST,
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = TestUtils.VanillaDeck(),
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static void EndTurn(Game game)
        {
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
        }

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static Minion Boar(Game game, bool friendly)
        {
            var player = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            return (Minion)Entity.FromCard(player, Cards.FromId("CS2_171"), zone: player.BoardZone);
        }

        private static Minion Ogre(Game game, bool friendly)
        {
            var player = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            return (Minion)Entity.FromCard(player, Cards.FromId("CS2_200"), zone: player.BoardZone);
        }

        private static Minion PlayChecked(Game game, IPlayable source, string id, int cost, int atk, int health, ICharacter target = null)
        {
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) && ReferenceEquals(o.Target, target));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion result = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, result.AttackDamage);
            Assert.Equal(health, result.Health + result.Damage);
            return result;
        }

        private static void ProveTaunt(string id, int cost, int atk, int health, bool hasShield)
        {
            Game game = CreateGame();
            Minion taunt = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, taunt[GameTag.TAUNT]);
            Ogre(game, true);
            Minion boar = Boar(game, false);
            EndTurn(game);
            var attacks = game.CurrentPlayer.Options().Where(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK).ToList();
            Assert.NotEmpty(attacks);
            Assert.All(attacks, o => Assert.True(ReferenceEquals(o.Target, taunt)));
            Assert.True(game.Process(attacks.First(o => ReferenceEquals(o.Source, boar))));
            if (hasShield)
            {
                Assert.False(taunt.HasDivineShield);
                Assert.Equal(0, taunt.Damage);
            }
            else
            {
                Assert.Equal(1, taunt.Damage);
            }
        }

        private static void ProveCharge(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.CHARGE]);
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.Equal(30 - atk, game.CurrentOpponent.Hero.Health);
        }

        private static void ProveRush(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion enemy = Ogre(game, false);
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.RUSH]);
            Assert.Contains(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, enemy));
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
        }

        private static void ProveWindfury(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.WINDFURY]);
            EndTurn(game);
            EndTurn(game);
            for (int i = 0; i < 2; i++)
            {
                PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                    ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
                Assert.NotNull(attack);
                Assert.True(game.Process(attack));
            }
            Assert.Equal(30 - 2 * atk, game.CurrentOpponent.Hero.Health);
        }

        private static void ProveDivineShield(string id, int cost, int atk, int health, bool hasStealth)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.True(played.HasDivineShield);
            if (hasStealth)
            {
                Minion dropTarget = Boar(game, false);
                EndTurn(game);
                EndTurn(game);
                PlayerTask drop = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                    ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, dropTarget));
                Assert.NotNull(drop);
                Assert.True(game.Process(drop));
                Assert.False(played.HasDivineShield);
                Assert.Equal(0, played.Damage);
                Minion finisher = Boar(game, false);
                EndTurn(game);
                PlayerTask kill = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                    ReferenceEquals(o.Source, finisher) && ReferenceEquals(o.Target, played));
                Assert.NotNull(kill);
                Assert.True(game.Process(kill));
                Assert.Equal(1, played.Damage);
                return;
            }
            Minion boar = Boar(game, false);
            EndTurn(game);
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, boar) && ReferenceEquals(o.Target, played));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.False(played.HasDivineShield);
            Assert.Equal(0, played.Damage);
            Assert.Equal(health, played.Health);
        }

        private static void ProveStealth(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.STEALTH]);
            Minion visible = Ogre(game, true);
            Boar(game, false);
            EndTurn(game);
            var attacks = game.CurrentPlayer.Options().Where(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK).ToList();
            Assert.Contains(attacks, o => ReferenceEquals(o.Target, visible));
            Assert.DoesNotContain(attacks, o => ReferenceEquals(o.Target, played));
        }

        private static void ProveElusive(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.CANT_BE_TARGETED_BY_SPELLS]);
            Assert.Equal(1, played[GameTag.CANT_BE_TARGETED_BY_HERO_POWERS]);
            IPlayable fireball = Generic.DrawCard(game.CurrentOpponent, Cards.FromId("CS2_029"));
            EndTurn(game);
            Assert.Contains(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, fireball));
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
                (o.PlayerTaskType == PlayerTaskType.PLAY_CARD || o.PlayerTaskType == PlayerTaskType.HERO_POWER) &&
                ReferenceEquals(o.Target, played));
        }

        private static void ProvePoisonous(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion enemy = Ogre(game, false);
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.POISONOUS]);
            EndTurn(game);
            EndTurn(game);
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, enemy));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.DoesNotContain(game.CurrentOpponent.BoardZone.GetAll(), m => ReferenceEquals(m, enemy));
        }

        private static void ProveLifesteal(string id, int cost, int atk, int health, bool fireballPoke)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.LIFESTEAL]);
            if (fireballPoke)
            {
                IPlayable pokeSpell = Generic.DrawCard(game.CurrentOpponent, Cards.FromId("CS2_029"));
                EndTurn(game);
                PlayerTask poke = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                    ReferenceEquals(o.Source, pokeSpell) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
                Assert.NotNull(poke);
                Assert.True(game.Process(poke));
            }
            else
            {
                Minion boar = Boar(game, false);
                EndTurn(game);
                PlayerTask poke = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                    ReferenceEquals(o.Source, boar) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
                Assert.NotNull(poke);
                Assert.True(game.Process(poke));
            }
            int hurt = game.Player1.Hero.Health;
            Assert.True(hurt < 30);
            EndTurn(game);
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.Equal(30 - atk, game.CurrentOpponent.Hero.Health);
            Assert.Equal(hurt + atk > 30 ? 30 : hurt + atk, game.CurrentPlayer.Hero.Health);
        }

        private static void ProveReborn(string id, int cost, int atk, int health, bool hasStealth)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.REBORN]);
            if (hasStealth)
            {
                Minion dropTarget = Boar(game, false);
                EndTurn(game);
                EndTurn(game);
                PlayerTask drop = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                    ReferenceEquals(o.Source, played) && ReferenceEquals(o.Target, dropTarget));
                Assert.NotNull(drop);
                Assert.True(game.Process(drop));
            }
            bool died = false;
            for (int turn = 0; turn < health + 2; turn++)
            {
                if (!game.CurrentPlayer.BoardZone.GetAll().Any(m => ReferenceEquals(m, played)))
                {
                    died = true;
                    break;
                }
                Minion boar = Boar(game, false);
                EndTurn(game);
                PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                    o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                    ReferenceEquals(o.Source, boar) && ReferenceEquals(o.Target, played));
                Assert.NotNull(attack);
                Assert.True(game.Process(attack));
                EndTurn(game);
            }
            Assert.True(died);
            Minion copy = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(1, copy.Health);
        }

        private static void ProveSpellPower(string id, int cost, int atk, int health, int value)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(value, played[GameTag.SPELLPOWER]);
            Assert.Equal(value, game.CurrentPlayer.CurrentSpellPower);
            game.CurrentPlayer.UsedMana = 0;
            IPlayable fireball = InHand(game, "CS2_029", 4);
            PlayerTask cast = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, fireball) && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
            Assert.NotNull(cast);
            Assert.True(game.Process(cast));
            Assert.Equal(30 - 6 - value, game.CurrentOpponent.Hero.Health);
        }

        private static void ProveCantAttack(string id, int cost, int atk, int health)
        {
            Game game = CreateGame();
            Minion played = PlayChecked(game, InHand(game, id, cost), id, cost, atk, health);
            Assert.Equal(1, played[GameTag.CANT_ATTACK]);
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, played));
            EndTurn(game);
            EndTurn(game);
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, played));
        }

        [Fact]
        public void AT_087()
        {
            ProveCharge("AT_087", 3, 2, 1);
            ProveDivineShield("AT_087", 3, 2, 1, false);
        }

        [Fact]
        public void AT_093()
        {
            ProveSpellPower("AT_093", 4, 2, 6, 1);
        }

        [Fact]
        public void AT_095()
        {
            ProveDivineShield("AT_095", 3, 2, 2, true);
            ProveStealth("AT_095", 3, 2, 2);
        }

        [Fact]
        public void AT_097()
        {
            ProveTaunt("AT_097", 1, 2, 1, false);
        }

        [Fact]
        public void AT_114()
        {
            ProveTaunt("AT_114", 4, 5, 4, false);
        }

        [Fact]
        public void BOT_050()
        {
            ProveTaunt("BOT_050", 5, 2, 6, false);
            ProveLifesteal("BOT_050", 5, 2, 6, true);
        }

        [Fact]
        public void BOT_414()
        {
            ProveDivineShield("BOT_414", 2, 1, 2, true);
            ProveStealth("BOT_414", 2, 1, 2);
        }

        [Fact]
        public void BOT_534()
        {
            ProveDivineShield("BOT_534", 9, 9, 7, false);
        }

        [Fact]
        public void BOT_603()
        {
            ProveRush("BOT_603", 4, 5, 1);
        }

        [Fact]
        public void BOT_604()
        {
            ProveSpellPower("BOT_604", 4, 4, 3, 2);
        }

        [Fact]
        public void BT_423()
        {
            ProveTaunt("BT_423", 4, 3, 5, false);
            ProveLifesteal("BT_423", 4, 3, 5, true);
        }

        [Fact]
        public void BT_701()
        {
            ProveStealth("BT_701", 1, 3, 1);
        }

        [Fact]
        public void CATA_558()
        {
            ProveElusive("CATA_558", 1, 2, 2);
        }

        [Fact]
        public void CFM_039()
        {
            ProveSpellPower("CFM_039", 3, 0, 7, 2);
        }

        [Fact]
        public void CFM_300()
        {
            ProveTaunt("CFM_300", 2, 0, 7, false);
        }

        [Fact]
        public void CFM_636()
        {
            ProveStealth("CFM_636", 3, 5, 1);
        }

        [Fact]
        public void CFM_653()
        {
            ProveTaunt("CFM_653", 3, 4, 3, false);
        }

        [Fact]
        public void CFM_666()
        {
            ProveWindfury("CFM_666", 5, 3, 5);
        }

        [Fact]
        public void CFM_815()
        {
            ProveTaunt("CFM_815", 3, 3, 3, true);
            ProveDivineShield("CFM_815", 3, 3, 3, false);
            ProveLifesteal("CFM_815", 3, 3, 3, true);
        }

        [Fact]
        public void CFM_854()
        {
            ProveTaunt("CFM_854", 6, 3, 8, false);
        }

        [Fact]
        public void CORE_BT_701()
        {
            ProveStealth("CORE_BT_701", 1, 3, 1);
        }

        [Fact]
        public void CORE_CS2_179()
        {
            ProveTaunt("CORE_CS2_179", 4, 3, 5, false);
        }

        [Fact]
        public void CORE_DRG_079()
        {
            ProveRush("CORE_DRG_079", 6, 5, 4);
            ProveDivineShield("CORE_DRG_079", 6, 5, 4, false);
            ProveElusive("CORE_DRG_079", 6, 5, 4);
        }

        [Fact]
        public void CORE_EX1_010()
        {
            ProveStealth("CORE_EX1_010", 1, 2, 1);
        }

        [Fact]
        public void CORE_EX1_028()
        {
            ProveStealth("CORE_EX1_028", 5, 5, 5);
        }

        [Fact]
        public void CORE_GIL_558()
        {
            ProveLifesteal("CORE_GIL_558", 1, 2, 1, false);
        }

        [Fact]
        public void CORE_GVG_085()
        {
            ProveTaunt("CORE_GVG_085", 2, 1, 2, true);
            ProveDivineShield("CORE_GVG_085", 2, 1, 2, false);
        }

        [Fact]
        public void CORE_ICC_038()
        {
            ProveTaunt("CORE_ICC_038", 1, 1, 1, true);
            ProveDivineShield("CORE_ICC_038", 1, 1, 1, false);
        }

        [Fact]
        public void CORE_LOOT_137()
        {
            ProveTaunt("CORE_LOOT_137", 9, 6, 12, false);
        }

        [Fact]
        public void CORE_NEW1_023()
        {
            ProveElusive("CORE_NEW1_023", 2, 3, 2);
        }

        [Fact]
        public void CORE_ULD_723()
        {
            ProveReborn("CORE_ULD_723", 1, 1, 1, false);
        }

        [Fact]
        public void CS1_042()
        {
            ProveTaunt("CS1_042", 1, 1, 2, false);
        }

        [Fact]
        public void CS1_069()
        {
            ProveTaunt("CS1_069", 5, 3, 6, false);
        }

        [Fact]
        public void CS2_065()
        {
            ProveTaunt("CS2_065", 1, 1, 3, false);
        }

        [Fact]
        public void CS2_121()
        {
            ProveTaunt("CS2_121", 2, 2, 2, false);
        }

        [Fact]
        public void CS2_124()
        {
            ProveCharge("CS2_124", 3, 3, 1);
        }

        [Fact]
        public void CS2_125()
        {
            ProveTaunt("CS2_125", 3, 3, 3, false);
        }

        [Fact]
        public void CS2_127()
        {
            ProveTaunt("CS2_127", 3, 1, 4, false);
        }

        [Fact]
        public void CS2_131()
        {
            ProveCharge("CS2_131", 4, 2, 5);
        }

        [Fact]
        public void CS2_142()
        {
            ProveSpellPower("CS2_142", 2, 2, 2, 1);
        }

        [Fact]
        public void CS2_155()
        {
            ProveSpellPower("CS2_155", 6, 4, 7, 1);
        }

        [Fact]
        public void CS2_161()
        {
            ProveStealth("CS2_161", 7, 7, 5);
        }

        [Fact]
        public void CS2_162()
        {
            ProveTaunt("CS2_162", 6, 6, 5, false);
        }

        [Fact]
        public void CS2_169()
        {
            ProveWindfury("CS2_169", 1, 1, 1);
        }

        [Fact]
        public void CS2_171()
        {
            ProveCharge("CS2_171", 1, 1, 1);
        }

        [Fact]
        public void CS2_173()
        {
            ProveCharge("CS2_173", 2, 2, 1);
        }

        [Fact]
        public void CS2_179()
        {
            ProveTaunt("CS2_179", 4, 3, 5, false);
        }

        [Fact]
        public void CS2_187()
        {
            ProveTaunt("CS2_187", 5, 5, 4, false);
        }

        [Fact]
        public void CS2_197()
        {
            ProveSpellPower("CS2_197", 4, 4, 4, 1);
        }

        [Fact]
        public void CS2_213()
        {
            ProveCharge("CS2_213", 6, 5, 2);
        }

        [Fact]
        public void CS2_232()
        {
            ProveTaunt("CS2_232", 8, 8, 8, false);
        }

        [Fact]
        public void CS3_030()
        {
            ProveRush("CS3_030", 4, 5, 4);
        }

        [Fact]
        public void CS3_038()
        {
            ProveRush("CS3_038", 2, 3, 1);
        }

        [Fact]
        public void DAL_047()
        {
            ProveRush("DAL_047", 8, 4, 8);
            ProveWindfury("DAL_047", 8, 4, 8);
            ProveLifesteal("DAL_047", 8, 4, 8, false);
        }

        [Fact]
        public void DAL_085()
        {
            ProveDivineShield("DAL_085", 5, 5, 4, false);
        }

        [Fact]
        public void DAL_090()
        {
            ProveStealth("DAL_090", 3, 3, 3);
        }

        [Fact]
        public void DAL_096()
        {
            ProveTaunt("DAL_096", 6, 4, 7, false);
            ProveSpellPower("DAL_096", 6, 4, 7, 1);
        }

        [Fact]
        public void DAL_748()
        {
            ProveSpellPower("DAL_748", 2, 0, 6, 1);
        }

        [Fact]
        public void DAL_760()
        {
            ProveRush("DAL_760", 9, 9, 9);
        }

        [Fact]
        public void DEEP_006()
        {
            ProveTaunt("DEEP_006", 6, 2, 8, true);
            ProveDivineShield("DEEP_006", 6, 2, 8, false);
            ProveElusive("DEEP_006", 6, 2, 8);
            ProveLifesteal("DEEP_006", 6, 2, 8, true);
        }

        [Fact]
        public void DMF_044()
        {
            ProveTaunt("DMF_044", 2, 5, 1, false);
        }

        [Fact]
        public void DMF_059()
        {
            ProveTaunt("DMF_059", 9, 10, 10, false);
            ProveRush("DMF_059", 9, 10, 10);
        }

        [Fact]
        public void DMF_114()
        {
            ProveTaunt("DMF_114", 2, 1, 5, false);
        }

        [Fact]
        public void DMF_190()
        {
            ProveWindfury("DMF_190", 4, 3, 5);
        }

        [Fact]
        public void EDR_272()
        {
            ProveTaunt("EDR_272", 6, 6, 7, false);
            ProveElusive("EDR_272", 6, 6, 7);
            ProveLifesteal("EDR_272", 6, 6, 7, true);
        }

        [Fact]
        public void EDR_486()
        {
            ProveRush("EDR_486", 9, 7, 9);
            ProveLifesteal("EDR_486", 9, 7, 9, false);
        }

        [Fact]
        public void EDR_598()
        {
            ProveElusive("EDR_598", 3, 5, 1);
        }

        [Fact]
        public void END_031()
        {
            ProveStealth("END_031", 3, 3, 3);
            ProveSpellPower("END_031", 3, 3, 3, 1);
        }

        [Fact]
        public void ETC_357()
        {
            ProveTaunt("ETC_357", 4, 3, 3, true);
            ProveRush("ETC_357", 4, 3, 3);
            ProveWindfury("ETC_357", 4, 3, 3);
            ProveDivineShield("ETC_357", 4, 3, 3, false);
        }

        [Fact]
        public void EX1_008()
        {
            ProveDivineShield("EX1_008", 1, 1, 1, false);
        }

        [Fact]
        public void EX1_010()
        {
            ProveStealth("EX1_010", 1, 2, 1);
        }

        [Fact]
        public void EX1_017()
        {
            ProveStealth("EX1_017", 3, 4, 2);
        }

        [Fact]
        public void EX1_020()
        {
            ProveDivineShield("EX1_020", 3, 3, 1, false);
        }

        [Fact]
        public void EX1_021()
        {
            ProveWindfury("EX1_021", 3, 2, 3);
        }

        [Fact]
        public void EX1_023()
        {
            ProveDivineShield("EX1_023", 4, 3, 3, false);
        }

        [Fact]
        public void EX1_028()
        {
            ProveStealth("EX1_028", 5, 5, 5);
        }

        [Fact]
        public void EX1_032()
        {
            ProveTaunt("EX1_032", 6, 4, 5, true);
            ProveDivineShield("EX1_032", 6, 4, 5, false);
        }

        [Fact]
        public void EX1_033()
        {
            ProveWindfury("EX1_033", 6, 4, 5);
        }

        [Fact]
        public void EX1_045()
        {
            ProveCantAttack("EX1_045", 2, 4, 5);
        }

        [Fact]
        public void EX1_067()
        {
            ProveCharge("EX1_067", 6, 4, 2);
            ProveDivineShield("EX1_067", 6, 4, 2, false);
        }

        [Fact]
        public void EX1_170()
        {
            ProvePoisonous("EX1_170", 3, 2, 3);
        }

        [Fact]
        public void EX1_396()
        {
            ProveTaunt("EX1_396", 4, 1, 7, false);
        }

        [Fact]
        public void EX1_405()
        {
            ProveTaunt("EX1_405", 1, 0, 4, false);
        }

        [Fact]
        public void EX1_522()
        {
            ProveStealth("EX1_522", 2, 1, 2);
            ProvePoisonous("EX1_522", 2, 1, 2);
        }

        [Fact]
        public void EX1_543()
        {
            ProveCharge("EX1_543", 9, 8, 8);
        }

        [Fact]
        public void EX1_563()
        {
            ProveSpellPower("EX1_563", 9, 4, 12, 5);
        }

        [Fact]
        public void EX1_582()
        {
            ProveSpellPower("EX1_582", 3, 1, 4, 1);
        }

        [Fact]
        public void FP1_008()
        {
            ProveElusive("FP1_008", 5, 4, 6);
        }

        [Fact]
        public void FP1_010()
        {
            ProvePoisonous("FP1_010", 6, 2, 8);
        }

        [Fact]
        public void GDB_452()
        {
            ProveTaunt("GDB_452", 6, 4, 8, true);
            ProveDivineShield("GDB_452", 6, 4, 8, false);
            ProveLifesteal("GDB_452", 6, 4, 8, true);
        }

        [Fact]
        public void GIL_113()
        {
            ProveRush("GIL_113", 3, 3, 3);
        }

        [Fact]
        public void GIL_120()
        {
            ProveTaunt("GIL_120", 7, 5, 9, false);
        }

        [Fact]
        public void GIL_121()
        {
            ProveSpellPower("GIL_121", 7, 2, 8, 2);
        }

        [Fact]
        public void GIL_143()
        {
            ProveRush("GIL_143", 2, 1, 3);
            ProveLifesteal("GIL_143", 2, 1, 3, false);
        }

        [Fact]
        public void GIL_527()
        {
            ProveTaunt("GIL_527", 4, 1, 6, false);
            ProveLifesteal("GIL_527", 4, 1, 6, true);
        }

        [Fact]
        public void GIL_545()
        {
            ProveRush("GIL_545", 5, 3, 4);
            ProveDivineShield("GIL_545", 5, 3, 4, false);
        }

        [Fact]
        public void GIL_558()
        {
            ProveLifesteal("GIL_558", 1, 2, 1, false);
        }

        [Fact]
        public void GIL_562()
        {
            ProveRush("GIL_562", 5, 1, 3);
            ProvePoisonous("GIL_562", 5, 1, 3);
        }

        [Fact]
        public void GIL_809()
        {
            ProveTaunt("GIL_809", 4, 0, 9, false);
        }

        [Fact]
        public void GVG_018()
        {
            ProveLifesteal("GVG_018", 2, 1, 4, false);
        }

        [Fact]
        public void GVG_037()
        {
            ProveWindfury("GVG_037", 2, 3, 2);
        }

        [Fact]
        public void GVG_058()
        {
            ProveDivineShield("GVG_058", 2, 2, 2, false);
        }

        [Fact]
        public void GVG_079()
        {
            ProveDivineShield("GVG_079", 8, 7, 7, false);
        }

        [Fact]
        public void GVG_081()
        {
            ProveStealth("GVG_081", 2, 2, 3);
        }

        [Fact]
        public void GVG_084()
        {
            ProveWindfury("GVG_084", 3, 1, 4);
        }

        [Fact]
        public void GVG_085()
        {
            ProveTaunt("GVG_085", 2, 1, 2, true);
            ProveDivineShield("GVG_085", 2, 1, 2, false);
        }

        [Fact]
        public void GVG_091()
        {
            ProveTaunt("GVG_091", 4, 2, 5, false);
            ProveElusive("GVG_091", 4, 2, 5);
        }

        [Fact]
        public void GVG_093()
        {
            ProveTaunt("GVG_093", 0, 0, 2, false);
        }

        [Fact]
        public void GVG_098()
        {
            ProveTaunt("GVG_098", 3, 1, 4, false);
            ProveCharge("GVG_098", 3, 1, 4);
        }

        [Fact]
        public void GVG_109()
        {
            ProveStealth("GVG_109", 3, 3, 1);
            ProveSpellPower("GVG_109", 3, 3, 1, 1);
        }

        [Fact]
        public void ICC_032()
        {
            ProvePoisonous("ICC_032", 5, 2, 5);
        }

        [Fact]
        public void ICC_038()
        {
            ProveTaunt("ICC_038", 1, 1, 1, true);
            ProveDivineShield("ICC_038", 1, 1, 1, false);
        }

        [Fact]
        public void ICC_212()
        {
            ProveLifesteal("ICC_212", 3, 3, 3, false);
        }

        [Fact]
        public void ICC_220()
        {
            ProveLifesteal("ICC_220", 1, 1, 1, false);
        }

        [Fact]
        public void ICC_419()
        {
            ProveElusive("ICC_419", 3, 4, 3);
        }

        [Fact]
        public void ICC_820()
        {
            ProveCharge("ICC_820", 4, 3, 2);
            ProveLifesteal("ICC_820", 4, 3, 2, false);
        }

        [Fact]
        public void ICC_856()
        {
            ProveSpellPower("ICC_856", 6, 4, 4, 2);
        }

        [Fact]
        public void ICC_905()
        {
            ProveLifesteal("ICC_905", 5, 4, 4, false);
        }

        [Fact]
        public void ICC_913()
        {
            ProveDivineShield("ICC_913", 2, 1, 1, false);
            ProveSpellPower("ICC_913", 2, 1, 1, 1);
        }

        [Fact]
        public void JAIL_942()
        {
            ProveTaunt("JAIL_942", 2, 2, 6, false);
            ProveCantAttack("JAIL_942", 2, 2, 6);
        }

        [Fact]
        public void JAM_007()
        {
            ProveDivineShield("JAM_007", 4, 3, 1, false);
            ProveReborn("JAM_007", 4, 3, 1, false);
        }

        [Fact]
        public void KAR_011()
        {
            ProveTaunt("KAR_011", 2, 3, 2, false);
        }

        [Fact]
        public void LEG_CS3_037()
        {
            ProveRush("LEG_CS3_037", 1, 2, 1);
        }

        [Fact]
        public void LOE_010()
        {
            ProvePoisonous("LOE_010", 1, 2, 1);
        }

        [Fact]
        public void LOE_022()
        {
            ProveTaunt("LOE_022", 3, 3, 4, false);
        }

        [Fact]
        public void LOOT_117()
        {
            ProveTaunt("LOOT_117", 1, 0, 2, true);
            ProveDivineShield("LOOT_117", 1, 0, 2, false);
        }

        [Fact]
        public void LOOT_125()
        {
            ProveDivineShield("LOOT_125", 3, 1, 1, false);
            ProvePoisonous("LOOT_125", 3, 1, 1);
        }

        [Fact]
        public void LOOT_137()
        {
            ProveTaunt("LOOT_137", 9, 6, 12, false);
        }

        [Fact]
        public void LOOT_315()
        {
            ProveTaunt("LOOT_315", 5, 1, 5, false);
            ProvePoisonous("LOOT_315", 5, 1, 5);
        }

        [Fact]
        public void NEW1_010()
        {
            ProveTaunt("NEW1_010", 8, 3, 6, true);
            ProveCharge("NEW1_010", 8, 3, 6);
            ProveWindfury("NEW1_010", 8, 3, 6);
            ProveDivineShield("NEW1_010", 8, 3, 6, false);
        }

        [Fact]
        public void NEW1_011()
        {
            ProveCharge("NEW1_011", 4, 4, 3);
        }

        [Fact]
        public void NEW1_023()
        {
            ProveElusive("NEW1_023", 2, 3, 2);
        }

        [Fact]
        public void OG_082()
        {
            ProveSpellPower("OG_082", 4, 2, 2, 2);
        }

        [Fact]
        public void OG_145()
        {
            ProveTaunt("OG_145", 5, 3, 4, true);
            ProveDivineShield("OG_145", 5, 3, 4, false);
        }

        [Fact]
        public void OG_152()
        {
            ProveWindfury("OG_152", 7, 5, 5);
        }

        [Fact]
        public void OG_153()
        {
            ProveTaunt("OG_153", 7, 6, 8, false);
        }

        [Fact]
        public void OG_247()
        {
            ProveStealth("OG_247", 2, 3, 1);
        }

        [Fact]
        public void OG_327()
        {
            ProveTaunt("OG_327", 3, 2, 4, false);
        }

        [Fact]
        public void OG_340()
        {
            ProveTaunt("OG_340", 9, 5, 9, false);
            ProveElusive("OG_340", 9, 5, 9);
        }

        [Fact]
        public void RLK_602()
        {
            ProveTaunt("RLK_602", 6, 4, 8, false);
            ProveRush("RLK_602", 6, 4, 8);
            ProveElusive("RLK_602", 6, 4, 8);
        }

        [Fact]
        public void SCH_143()
        {
            ProveDivineShield("SCH_143", 4, 5, 1, false);
        }

        [Fact]
        public void SCH_310()
        {
            ProveSpellPower("SCH_310", 1, 1, 3, 1);
        }

        [Fact]
        public void SCH_712()
        {
            ProveLifesteal("SCH_712", 6, 4, 9, false);
        }

        [Fact]
        public void TIME_045()
        {
            ProvePoisonous("TIME_045", 3, 1, 4);
            ProveReborn("TIME_045", 3, 1, 4, false);
        }

        [Fact]
        public void TIME_056()
        {
            ProveDivineShield("TIME_056", 3, 4, 1, false);
            ProveLifesteal("TIME_056", 3, 4, 1, false);
        }

        [Fact]
        public void TIME_856()
        {
            ProveSpellPower("TIME_856", 5, 4, 7, 2);
        }

        [Fact]
        public void TRL_513()
        {
            ProveTaunt("TRL_513", 8, 2, 14, true);
            ProveDivineShield("TRL_513", 8, 2, 14, false);
        }

        [Fact]
        public void TRL_550()
        {
            ProveTaunt("TRL_550", 7, 5, 7, false);
            ProveRush("TRL_550", 7, 5, 7);
        }

        [Fact]
        public void TSC_053()
        {
            ProveSpellPower("TSC_053", 2, 2, 3, 1);
        }

        [Fact]
        public void TTN_931()
        {
            ProveTaunt("TTN_931", 4, 7, 7, false);
            ProveCantAttack("TTN_931", 4, 7, 7);
        }

        [Fact]
        public void ULD_205()
        {
            ProveReborn("ULD_205", 3, 3, 2, false);
        }

        [Fact]
        public void ULD_206()
        {
            ProveRush("ULD_206", 4, 3, 2);
            ProveReborn("ULD_206", 4, 3, 2, false);
        }

        [Fact]
        public void ULD_207()
        {
            ProveLifesteal("ULD_207", 4, 4, 2, false);
            ProveReborn("ULD_207", 4, 4, 2, false);
        }

        [Fact]
        public void ULD_274()
        {
            ProveStealth("ULD_274", 5, 4, 2);
            ProveReborn("ULD_274", 5, 4, 2, true);
        }

        [Fact]
        public void ULD_275()
        {
            ProveTaunt("ULD_275", 4, 2, 5, false);
            ProveReborn("ULD_275", 4, 2, 5, false);
        }

        [Fact]
        public void ULD_721()
        {
            ProveDivineShield("ULD_721", 10, 10, 10, false);
            ProveReborn("ULD_721", 10, 10, 10, false);
        }

        [Fact]
        public void ULD_723()
        {
            ProveReborn("ULD_723", 1, 1, 1, false);
        }

        [Fact]
        public void UNG_019()
        {
            ProveElusive("UNG_019", 1, 3, 1);
        }

        [Fact]
        public void UNG_071()
        {
            ProveTaunt("UNG_071", 9, 6, 12, false);
        }

        [Fact]
        public void UNG_808()
        {
            ProveTaunt("UNG_808", 2, 1, 3, false);
            ProvePoisonous("UNG_808", 2, 1, 3);
        }

        [Fact]
        public void UNG_810()
        {
            ProveTaunt("UNG_810", 4, 2, 6, false);
        }

        [Fact]
        public void UNG_812()
        {
            ProveStealth("UNG_812", 6, 8, 2);
        }

        [Fact]
        public void UNG_813()
        {
            ProveWindfury("UNG_813", 7, 4, 8);
        }

        [Fact]
        public void UNG_814()
        {
            ProveStealth("UNG_814", 3, 2, 2);
            ProvePoisonous("UNG_814", 3, 2, 2);
        }

        [Fact]
        public void UNG_844()
        {
            ProveCantAttack("UNG_844", 3, 4, 8);
        }

        [Fact]
        public void UNG_852()
        {
            ProveTaunt("UNG_852", 10, 14, 14, false);
            ProveElusive("UNG_852", 10, 14, 14);
        }

        [Fact]
        public void VAN_CS1_042()
        {
            ProveTaunt("VAN_CS1_042", 1, 1, 2, false);
        }

        [Fact]
        public void VAN_CS1_069()
        {
            ProveTaunt("VAN_CS1_069", 5, 3, 6, false);
        }

        [Fact]
        public void VAN_CS2_065()
        {
            ProveTaunt("VAN_CS2_065", 1, 1, 3, false);
        }

        [Fact]
        public void VAN_CS2_121()
        {
            ProveTaunt("VAN_CS2_121", 2, 2, 2, false);
        }

        [Fact]
        public void VAN_CS2_124()
        {
            ProveCharge("VAN_CS2_124", 3, 3, 1);
        }

        [Fact]
        public void VAN_CS2_125()
        {
            ProveTaunt("VAN_CS2_125", 3, 3, 3, false);
        }

        [Fact]
        public void VAN_CS2_127()
        {
            ProveTaunt("VAN_CS2_127", 3, 1, 4, false);
        }

        [Fact]
        public void VAN_CS2_131()
        {
            ProveCharge("VAN_CS2_131", 4, 2, 5);
        }

        [Fact]
        public void VAN_CS2_142()
        {
            ProveSpellPower("VAN_CS2_142", 2, 2, 2, 1);
        }

        [Fact]
        public void VAN_CS2_155()
        {
            ProveSpellPower("VAN_CS2_155", 6, 4, 7, 1);
        }

        [Fact]
        public void VAN_CS2_161()
        {
            ProveStealth("VAN_CS2_161", 7, 7, 5);
        }

        [Fact]
        public void VAN_CS2_162()
        {
            ProveTaunt("VAN_CS2_162", 6, 6, 5, false);
        }

        [Fact]
        public void VAN_CS2_169()
        {
            ProveWindfury("VAN_CS2_169", 1, 1, 1);
        }

        [Fact]
        public void VAN_CS2_171()
        {
            ProveCharge("VAN_CS2_171", 1, 1, 1);
        }

        [Fact]
        public void VAN_CS2_173()
        {
            ProveCharge("VAN_CS2_173", 2, 2, 1);
        }

        [Fact]
        public void VAN_CS2_179()
        {
            ProveTaunt("VAN_CS2_179", 4, 3, 5, false);
        }

        [Fact]
        public void VAN_CS2_187()
        {
            ProveTaunt("VAN_CS2_187", 5, 5, 4, false);
        }

        [Fact]
        public void VAN_CS2_197()
        {
            ProveSpellPower("VAN_CS2_197", 4, 4, 4, 1);
        }

        [Fact]
        public void VAN_CS2_213()
        {
            ProveCharge("VAN_CS2_213", 6, 5, 2);
        }

        [Fact]
        public void VAN_CS2_232()
        {
            ProveTaunt("VAN_CS2_232", 8, 8, 8, false);
        }

        [Fact]
        public void VAN_EX1_008()
        {
            ProveDivineShield("VAN_EX1_008", 1, 1, 1, false);
        }

        [Fact]
        public void VAN_EX1_010()
        {
            ProveStealth("VAN_EX1_010", 1, 2, 1);
        }

        [Fact]
        public void VAN_EX1_017()
        {
            ProveStealth("VAN_EX1_017", 3, 4, 2);
        }

        [Fact]
        public void VAN_EX1_020()
        {
            ProveDivineShield("VAN_EX1_020", 3, 3, 1, false);
        }

        [Fact]
        public void VAN_EX1_021()
        {
            ProveWindfury("VAN_EX1_021", 3, 2, 3);
        }

        [Fact]
        public void VAN_EX1_023()
        {
            ProveDivineShield("VAN_EX1_023", 4, 3, 3, false);
        }

        [Fact]
        public void VAN_EX1_028()
        {
            ProveStealth("VAN_EX1_028", 5, 5, 5);
        }

        [Fact]
        public void VAN_EX1_032()
        {
            ProveTaunt("VAN_EX1_032", 6, 4, 5, true);
            ProveDivineShield("VAN_EX1_032", 6, 4, 5, false);
        }

        [Fact]
        public void VAN_EX1_033()
        {
            ProveWindfury("VAN_EX1_033", 6, 4, 5);
        }

        [Fact]
        public void VAN_EX1_067()
        {
            ProveCharge("VAN_EX1_067", 6, 4, 2);
            ProveDivineShield("VAN_EX1_067", 6, 4, 2, false);
        }

        [Fact]
        public void VAN_EX1_396()
        {
            ProveTaunt("VAN_EX1_396", 4, 1, 7, false);
        }

        [Fact]
        public void VAN_EX1_405()
        {
            ProveTaunt("VAN_EX1_405", 1, 0, 4, false);
        }

        [Fact]
        public void VAN_EX1_543()
        {
            ProveCharge("VAN_EX1_543", 9, 8, 8);
        }

        [Fact]
        public void VAN_EX1_563()
        {
            ProveSpellPower("VAN_EX1_563", 9, 4, 12, 5);
        }

        [Fact]
        public void VAN_EX1_582()
        {
            ProveSpellPower("VAN_EX1_582", 3, 1, 4, 1);
        }

        [Fact]
        public void VAN_NEW1_010()
        {
            ProveTaunt("VAN_NEW1_010", 8, 3, 5, true);
            ProveCharge("VAN_NEW1_010", 8, 3, 5);
            ProveWindfury("VAN_NEW1_010", 8, 3, 5);
            ProveDivineShield("VAN_NEW1_010", 8, 3, 5, false);
        }

        [Fact]
        public void VAN_NEW1_011()
        {
            ProveCharge("VAN_NEW1_011", 4, 4, 3);
        }

        [Fact]
        public void VAN_NEW1_023()
        {
            ProveElusive("VAN_NEW1_023", 2, 3, 2);
        }

        [Fact]
        public void WON_312()
        {
            ProveTaunt("WON_312", 3, 3, 3, true);
            ProveDivineShield("WON_312", 3, 3, 3, false);
            ProveLifesteal("WON_312", 3, 3, 3, true);
        }

        [Fact]
        public void WON_365()
        {
            ProveSpellPower("WON_365", 3, 0, 7, 2);
        }

        [Fact]
        public void WW_376()
        {
            ProvePoisonous("WW_376", 2, 5, 1);
        }

        [Fact]
        public void YOD_003()
        {
            ProveTaunt("YOD_003", 7, 6, 8, false);
            ProveElusive("YOD_003", 7, 6, 8);
            ProveReborn("YOD_003", 7, 6, 8, false);
        }

        [Fact]
        public void YOD_010()
        {
            ProveReborn("YOD_010", 2, 2, 2, false);
        }

        [Fact]
        public void YOP_031()
        {
            ProveRush("YOP_031", 2, 1, 4);
            ProveWindfury("YOP_031", 2, 1, 4);
        }
    }
}
