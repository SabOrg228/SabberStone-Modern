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
    public sealed class FixedSummonsTest
    {
        private static Game Start(CardClass playerClass)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = CardClass.MAGE,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static Minion OnBoard(Game game, bool friendly)
        {
            Controller controller = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            return (Minion)Entity.FromCard(controller, Cards.FromId("CS2_200"), zone: controller.BoardZone);
        }

        private static void Play(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source) &&
                ReferenceEquals(option.Target, target));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        private static void AssertToken(Game game, bool friendly, string id, int attack, int health,
            bool taunt = false, bool rush = false, bool stealth = false, bool lifesteal = false,
            bool divineShield = false, bool poisonous = false, Race? race = null)
        {
            Controller controller = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            Minion[] tokens = controller.BoardZone.GetAll().Where(minion => minion.Card.Id == id).ToArray();
            Assert.NotEmpty(tokens);
            Assert.All(tokens, token =>
            {
                Assert.Equal(attack, token.AttackDamage);
                Assert.Equal(health, token.Health + token.Damage);
                Assert.Equal(taunt, token.HasTaunt);
                Assert.Equal(rush, token[GameTag.RUSH] == 1);
                Assert.Equal(stealth, token.HasStealth);
                Assert.Equal(lifesteal, token[GameTag.LIFESTEAL] == 1);
                Assert.Equal(divineShield, token.HasDivineShield);
                Assert.Equal(poisonous, token.Poisonous);
                if (race.HasValue)
                    Assert.True(token.Card.IsRace(race.Value), $"{id} should have minion type {race.Value}");
            });
        }

        private static void AssertTokenCount(Game game, bool friendly, string id, int count)
        {
            Controller controller = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            Assert.Equal(count, controller.BoardZone.GetAll().Count(minion => minion.Card.Id == id));
        }

        private static Game PlayFixed(string id, int cost, CardClass playerClass, string tokenId, int tokenCount,
            bool opponentTokens = false, bool targetEnemy = false)
        {
            Game game = Start(playerClass);
            IPlayable source = InHand(game, id, cost);
            Minion target = targetEnemy ? OnBoard(game, false) : null;
            Play(game, source, target);
            AssertTokenCount(game, !opponentTokens, tokenId, tokenCount);
            return game;
        }

        private static void AssertFixedToken(string id, int cost, CardClass playerClass, string tokenId,
            int tokenCount, int attack, int health, bool opponentTokens = false,
            bool taunt = false, bool rush = false, bool poisonous = false, Race? race = null)
        {
            Game game = PlayFixed(id, cost, playerClass, tokenId, tokenCount, opponentTokens);
            AssertToken(game, !opponentTokens, tokenId, attack, health, taunt: taunt, rush: rush,
                poisonous: poisonous, race: race);
        }

        [Fact]
        public void BAR_060()
        {
            Game game = PlayFixed("BAR_060", 3, CardClass.MAGE, "BAR_060t", 1);
            AssertToken(game, true, "BAR_060t", 2, 1, rush: true);
        }

        [Fact]
        public void BAR_327()
        {
            Game game = PlayFixed("BAR_327", 3, CardClass.DEMONHUNTER, "BAR_327t", 2);
            AssertToken(game, true, "BAR_327t", 2, 2, lifesteal: true);
        }

        [Fact]
        public void BAR_533()
        {
            Game game = PlayFixed("BAR_533", 2, CardClass.DRUID, "BAR_533t", 2);
            AssertToken(game, true, "BAR_533t", 1, 2, taunt: true);
        }

        [Fact]
        public void BT_024()
        {
            Game game = Start(CardClass.PALADIN);
            game.CurrentPlayer.Hero.Damage = 10;
            Play(game, InHand(game, "BT_024", 9));
            Assert.Equal(28, game.CurrentPlayer.Hero.Health);
            AssertToken(game, true, "BT_024t", 8, 8, taunt: true, divineShield: true);
        }

        [Fact]
        public void BT_036()
        {
            Game game = PlayFixed("BT_036", 3, CardClass.DEMONHUNTER, "BT_036t", 3);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "BT_036t"),
                minion =>
                {
                    Assert.Equal(1, minion.AttackDamage);
                    Assert.Equal(1, minion.Health + minion.Damage);
                    Assert.Equal(1, minion[GameTag.RUSH]);
                });
        }

        [Fact]
        public void BT_159()
        {
            Game game = PlayFixed("BT_159", 3, CardClass.MAGE, "BT_159t", 3, opponentTokens: true);
            Assert.All(game.CurrentOpponent.BoardZone.GetAll().Where(minion => minion.Card.Id == "BT_159t"),
                minion =>
                {
                    Assert.Equal(1, minion.AttackDamage);
                    Assert.Equal(1, minion.Health + minion.Damage);
                });
        }

        [Fact]
        public void BT_173()
        {
            Game game = PlayFixed("BT_173", 5, CardClass.DEMONHUNTER, "BT_036t", 6);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "BT_036t"),
                minion => Assert.Equal(1, minion[GameTag.RUSH]));
        }

        [Fact]
        public void BT_922()
        {
            Game game = PlayFixed("BT_922", 2, CardClass.DEMONHUNTER, "BT_922t", 2);
            AssertToken(game, true, "BT_922t", 1, 1);
        }

        [Fact]
        public void DMF_238()
        {
            Game game = PlayFixed("DMF_238", 6, CardClass.PALADIN, "DMF_238t", 1);
            AssertToken(game, true, "DMF_238t", 6, 6, taunt: true);
        }

        [Fact]
        public void EDR_492()
        {
            Game game = PlayFixed("EDR_492", 4, CardClass.MAGE, "EDR_492t", 3);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "EDR_492t"),
                minion => Assert.Equal(1, minion[GameTag.RUSH]));
        }

        [Fact]
        public void REV_307()
        {
            Game game = PlayFixed("REV_307", 2, CardClass.DRUID, "EX1_tk9", 1, targetEnemy: true);
            Assert.Equal(2, game.CurrentOpponent.BoardZone.GetAll().Single().Damage);
            AssertToken(game, true, "EX1_tk9", 2, 2);
        }

        [Fact]
        public void REV_505()
        {
            Game game = PlayFixed("REV_505", 4, CardClass.MAGE, "REV_845", 2);
            Assert.Equal(4, game.CurrentPlayer.Hero.Armor);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "REV_845"),
                minion =>
                {
                    Assert.Equal(2, minion.AttackDamage);
                    Assert.Equal(2, minion.Health + minion.Damage);
                });
        }

        [Fact]
        public void REV_936()
        {
            Game game = PlayFixed("REV_936", 4, CardClass.SHAMAN, "REV_936t", 1);
            AssertToken(game, true, "REV_936t", 3, 5, taunt: true);
        }

        [Fact]
        public void SW_076()
        {
            Game game = PlayFixed("SW_076", 6, CardClass.MAGE, "SW_076t", 2);
            AssertToken(game, true, "SW_076t", 0, 5, taunt: true);
        }

        [Fact]
        public void SW_088()
        {
            Game game = PlayFixed("SW_088", 4, CardClass.WARLOCK, "CS2_065", 2, targetEnemy: true);
            Assert.Equal(3, game.CurrentOpponent.BoardZone.GetAll().Single().Damage);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "CS2_065"),
                minion => Assert.True(minion.HasTaunt));
        }

        [Fact]
        public void CORE_SW_088()
        {
            Game game = PlayFixed("CORE_SW_088", 4, CardClass.WARLOCK, "CS2_065", 2, targetEnemy: true);
            Assert.Equal(3, game.CurrentOpponent.BoardZone.GetAll().Single().Damage);
            AssertTokenCount(game, true, "CS2_065", 2);
        }

        private static void AssertStatueWave(Game game)
        {
            AssertToken(game, true, "TSC_076t", 1, 2, taunt: true);
            AssertToken(game, true, "TSC_076t2", 2, 4, taunt: true);
            AssertToken(game, true, "TSC_076t3", 4, 8, taunt: true);
        }

        [Fact]
        public void TSC_076()
        {
            Game game = PlayFixed("TSC_076", 7, CardClass.PALADIN, "TSC_076t", 1);
            AssertStatueWave(game);
        }

        [Fact]
        public void CORE_TSC_076()
        {
            Game game = PlayFixed("CORE_TSC_076", 7, CardClass.PALADIN, "TSC_076t", 1);
            AssertStatueWave(game);
        }

        [Fact]
        public void TSC_932()
        {
            Game game = PlayFixed("TSC_932", 6, CardClass.ROGUE, "TSC_932t", 1, targetEnemy: true);
            Assert.Equal(3, game.CurrentOpponent.BoardZone.GetAll().Single().Damage);
            AssertToken(game, true, "TSC_932t", 5, 5, rush: true);
        }

        [Fact]
        public void TSC_941()
        {
            Game game = PlayFixed("TSC_941", 2, CardClass.WARRIOR, "TSC_941t", 1);
            Assert.Equal(3, game.CurrentPlayer.Hero.Armor);
            AssertToken(game, true, "TSC_941t", 2, 3, taunt: true);
        }

        [Fact]
        public void VAC_305()
        {
            Game game = PlayFixed("VAC_305", 5, CardClass.SHAMAN, "VAC_305t", 2);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "VAC_305t"),
                minion =>
                {
                    Assert.Equal(2, minion.AttackDamage);
                    Assert.Equal(4, minion.Health + minion.Damage);
                    Assert.True(minion.HasTaunt);
                });
        }

        [Fact]
        public void WW_806()
        {
            Game game = PlayFixed("WW_806", 1, CardClass.HUNTER, "WW_806t", 2);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "WW_806t"),
                minion => Assert.True(minion.HasStealth));
        }

        [Fact]
        public void WW_090()
        {
            Game game = Start(CardClass.SHAMAN);
            Minion enemy = OnBoard(game, false);
            Play(game, InHand(game, "WW_090", 7));
            Assert.Equal(6, enemy.Damage);
            AssertToken(game, true, "WW_090t", 6, 6);
        }

        [Fact]
        public void YOD_029()
        {
            Game game = PlayFixed("YOD_029", 5, CardClass.MAGE, "YOD_029t", 2);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "YOD_029t"),
                minion =>
                {
                    Assert.Equal(1, minion.AttackDamage);
                    Assert.Equal(1, minion.Health + minion.Damage);
                });
        }

        [Fact]
        public void YOP_026()
        {
            Game game = PlayFixed("YOP_026", 5, CardClass.DRUID, "EX1_tk9", 2);
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(minion => minion.Card.Id == "EX1_tk9"),
                minion =>
                {
                    Assert.Equal(4, minion.AttackDamage);
                    Assert.Equal(3, minion.Health + minion.Damage);
                });
        }

        [Fact]
        public void BOT_532() => AssertFixedToken("BOT_532", 4, CardClass.MAGE, "BOT_031", 2, 0, 2);

        [Fact]
        public void BOT_535() => AssertFixedToken("BOT_535", 3, CardClass.MAGE, "BOT_312t", 2, 1, 1);

        [Fact]
        public void CFM_648() => AssertFixedToken("CFM_648", 6, CardClass.MAGE, "CFM_648t", 1, 6, 6);

        [Fact]
        public void DAL_087() => AssertFixedToken("DAL_087", 4, CardClass.MAGE, "DAL_087t", 2, 1, 1, race: Race.ALL);

        [Fact]
        public void DRG_312() => AssertFixedToken("DRG_312", 2, CardClass.DRUID, "EX1_tk9", 1, 2, 2);

        [Fact]
        public void EX1_248() => AssertFixedToken("EX1_248", 3, CardClass.SHAMAN, "EX1_tk11", 2, 2, 3, taunt: true);

        [Fact]
        public void GIL_191() => AssertFixedToken("GIL_191", 3, CardClass.WARLOCK, "GIL_191t", 4, 1, 1); // 251952 cost 3 (build 38377: 4)

        [Fact]
        public void GIL_683() => AssertFixedToken("GIL_683", 3, CardClass.MAGE, "GIL_683t", 1, 2, 1,
            opponentTokens: true, poisonous: true);

        [Fact]
        public void GVG_110() => AssertFixedToken("GVG_110", 7, CardClass.MAGE, "GVG_110t", 2, 1, 1);

        [Fact]
        public void ICC_026() => AssertFixedToken("ICC_026", 4, CardClass.MAGE, "ICC_026t", 2, 1, 1);

        [Fact]
        public void LOOT_069() => AssertFixedToken("LOOT_069", 3, CardClass.MAGE, "LOOT_069t", 1, 2, 3);

        [Fact]
        public void OG_156() => AssertFixedToken("OG_156", 2, CardClass.MAGE, "OG_156a", 1, 1, 1, taunt: true);

        [Fact]
        public void TID_005() => AssertFixedToken("TID_005", 5, CardClass.SHAMAN, "TID_005t", 2, 5, 4,
            rush: true, race: Race.ELEMENTAL);

        [Fact]
        public void VAN_CS2_151() => AssertFixedToken("VAN_CS2_151", 5, CardClass.MAGE, "CS2_152", 1, 2, 2);

        [Fact]
        public void VAN_CS2_196() => AssertFixedToken("VAN_CS2_196", 3, CardClass.MAGE, "CS2_boar", 1, 1, 1);

        [Fact]
        public void VAN_EX1_025() => AssertFixedToken("VAN_EX1_025", 4, CardClass.MAGE, "EX1_025t", 1, 2, 1);

        [Fact]
        public void VAN_EX1_116() => AssertFixedToken("VAN_EX1_116", 4, CardClass.MAGE, "EX1_116t", 2, 1, 1,
            opponentTokens: true);

        [Fact]
        public void VAN_EX1_506() => AssertFixedToken("VAN_EX1_506", 2, CardClass.MAGE, "EX1_506a", 1, 1, 1);
    }
}
