// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
    public sealed class DeterministicDeathrattlesTest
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
            return Generic.DrawCard(game.Player1, card);
        }

        private static Minion OnBoard(Game game, bool friendly)
        {
            Controller controller = friendly ? game.Player1 : game.Player2;
            return (Minion)Entity.FromCard(controller, Cards.FromId("CS2_200"), zone: controller.BoardZone);
        }

        private static void Play(Game game, IPlayable source)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source) && option.Target == null);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        private static Minion PlayRoot(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id, cost);
            Play(game, source);
            return game.Player1.BoardZone.GetAll().Single(minion => minion.Card.Id == id);
        }

        private static (Game game, Minion source) PlayRoot(string id, int cost, CardClass playerClass)
        {
            Game game = Start(playerClass);
            return (game, PlayRoot(game, id, cost));
        }

        private static (Minion killer, int opponentHandBeforeAttack) Kill(Game game, Minion source)
        {
            source.AttackDamage = 0;
            source.HasStealth = false;
            source.HasDivineShield = false;
            Minion killer = OnBoard(game, false);
            killer.AttackDamage = 30;
            killer.BaseHealth = 100;
            killer.Health = 100;
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            int opponentHandBeforeAttack = game.Player2.HandZone.Count;
            PlayerTask attack = game.Player2.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, killer) &&
                ReferenceEquals(option.Target, source));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), minion => ReferenceEquals(minion, source));
            return (killer, opponentHandBeforeAttack);
        }

        private static void AssertTokenCount(Game game, string tokenId, int count)
        {
            Assert.Equal(count, game.Player1.BoardZone.GetAll().Count(minion => minion.Card.Id == tokenId));
        }

        private static void AssertToken(Game game, string tokenId, int attack, int health,
            bool taunt = false, bool rush = false, bool stealth = false,
            bool lifesteal = false, bool divineShield = false)
        {
            Minion[] tokens = game.Player1.BoardZone.GetAll().Where(minion => minion.Card.Id == tokenId).ToArray();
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
            });
        }

        private static void AssertOnlyDeathrattleSummons(string id, int cost, CardClass playerClass,
            string tokenId, int tokenCount, int attack, int health,
            bool taunt = false, bool rush = false, bool stealth = false,
            bool lifesteal = false, bool divineShield = false)
        {
            (Game game, Minion source) = PlayRoot(id, cost, playerClass);
            Minion killer = Kill(game, source).killer;
            AssertTokenCount(game, tokenId, tokenCount);
            AssertToken(game, tokenId, attack, health, taunt, rush, stealth, lifesteal, divineShield);
            Assert.Equal(tokenCount, game.Player1.BoardZone.Count);
            Assert.Same(killer, Assert.Single(game.Player2.BoardZone));
        }

        [Fact]
        public void AV_211() => AssertOnlyDeathrattleSummons("AV_211", 4, CardClass.DRUID, "AV_211t", 1, 2, 2, stealth:true);

        [Fact]
        public void AV_309() => AssertOnlyDeathrattleSummons("AV_309", 3, CardClass.DRUID, "AV_309t", 1, 4, 1);

        [Fact]
        public void AV_337() => AssertOnlyDeathrattleSummons("AV_337", 7, CardClass.HUNTER, "AV_337t", 2, 2, 4, taunt:true);

        [Fact]
        public void CORE_AV_337() => AssertOnlyDeathrattleSummons("CORE_AV_337", 7, CardClass.HUNTER, "AV_337t", 2, 2, 4, taunt:true);

        [Fact]
        public void BAR_072() => AssertOnlyDeathrattleSummons("BAR_072", 5, CardClass.DRUID, "BAR_072t", 1, 5, 8, taunt:true);

        [Fact]
        public void BAR_751() => AssertOnlyDeathrattleSummons("BAR_751", 1, CardClass.SHAMAN, "BAR_751t", 1, 1, 1);

        [Fact]
        public void BT_008() => AssertOnlyDeathrattleSummons("BT_008", 2, CardClass.DRUID, "BT_008t", 1, 1, 1);

        [Fact]
        public void BT_155() => AssertOnlyDeathrattleSummons("BT_155", 10, CardClass.DRUID, "BT_155t", 1, 7, 7, taunt:true);

        [Fact]
        public void BT_304() => AssertOnlyDeathrattleSummons("BT_304", 8, CardClass.WARLOCK, "BT_304t", 1, 5, 5, lifesteal:true);

        [Fact]
        public void BT_703() => AssertOnlyDeathrattleSummons("BT_703", 7, CardClass.ROGUE, "BT_703t", 1, 7, 5, stealth:true);

        [Fact]
        public void BT_726() => AssertOnlyDeathrattleSummons("BT_726", 6, CardClass.DRUID, "BT_726t", 1, 3, 4);

        [Fact]
        public void BT_728() => AssertOnlyDeathrattleSummons("BT_728", 4, CardClass.DRUID, "BT_728t", 1, 9, 1);

        [Fact]
        public void BT_761() => AssertOnlyDeathrattleSummons("BT_761", 8, CardClass.DEMONHUNTER, "BT_761t", 1, 5, 9, taunt:true);

        [Fact]
        public void DMF_223() => AssertOnlyDeathrattleSummons("DMF_223", 4, CardClass.DEMONHUNTER, "DMF_223t", 2, 1, 1, taunt:true);

        [Fact]
        public void DMF_533() => AssertOnlyDeathrattleSummons("DMF_533", 6, CardClass.WARLOCK, "DMF_533t", 2, 3, 2);

        [Fact]
        public void ETC_321() => AssertOnlyDeathrattleSummons("ETC_321", 9, CardClass.PALADIN, "BOT_270t", 3, 1, 2, taunt:true, divineShield:true);

        [Fact]
        public void ETC_526() => AssertOnlyDeathrattleSummons("ETC_526", 8, CardClass.DEATHKNIGHT, "ETC_526t", 1, 9, 9, taunt:true);

        [Fact]
        public void REV_012() => AssertOnlyDeathrattleSummons("REV_012", 6, CardClass.DRUID, "REV_012t", 1, 2, 4, taunt:true);

        [Fact]
        public void REV_356() => AssertOnlyDeathrattleSummons("REV_356", 1, CardClass.HUNTER, "REV_350t", 1, 2, 1);

        [Fact]
        public void REV_375() => AssertOnlyDeathrattleSummons("REV_375", 10, CardClass.DRUID, "REV_375t", 1, 8, 8, rush:true);

        [Fact]
        public void RLK_070() => AssertOnlyDeathrattleSummons("RLK_070", 2, CardClass.DRUID, "RLK_070t", 1, 2, 2);

        [Fact]
        public void RLK_833() => AssertOnlyDeathrattleSummons("RLK_833", 1, CardClass.DRUID, "RLK_833t", 1, 3, 3);

        [Fact]
        public void SCH_147() => AssertOnlyDeathrattleSummons("SCH_147", 2, CardClass.WARLOCK, "SCH_147t", 2, 2, 1);

        [Fact]
        public void SCH_340() => AssertOnlyDeathrattleSummons("SCH_340", 3, CardClass.HUNTER, "SCH_340t", 1, 4, 4);

        [Fact]
        public void SW_455() => AssertOnlyDeathrattleSummons("SW_455", 4, CardClass.HUNTER, "SW_455t", 5, 1, 1);

        [Fact]
        public void TLC_237() => AssertOnlyDeathrattleSummons("TLC_237", 3, CardClass.DRUID, "TLC_237t", 4, 2, 1);

        [Fact]
        public void TOY_670() => AssertOnlyDeathrattleSummons("TOY_670", 4, CardClass.DRUID, "BOT_270t", 2, 1, 2, taunt:true, divineShield:true);

        [Fact]
        public void TOY_908() => AssertOnlyDeathrattleSummons("TOY_908", 5, CardClass.WARRIOR, "GVG_110t", 2, 1, 1);

        [Fact]
        public void TOY_914() => AssertOnlyDeathrattleSummons("TOY_914", 8, CardClass.WARLOCK, "TOY_914t", 2, 4, 6, taunt:true);

        [Fact]
        public void VAC_514() => AssertOnlyDeathrattleSummons("VAC_514", 2, CardClass.DEATHKNIGHT, "VAC_514t", 1, 1, 1);

        [Fact]
        public void VAN_EX1_110() => AssertOnlyDeathrattleSummons("VAN_EX1_110", 6, CardClass.DRUID, "VAN_EX1_110t", 1, 4, 5);

        [Fact]
        public void WORK_018() => AssertOnlyDeathrattleSummons("WORK_018", 3, CardClass.HUNTER, "WORK_018t", 2, 2, 1);

        [Fact]
        public void YOG_403()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "YOG_403", 3);
            Minion battlecryToken = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "EX1_tk9");
            Minion killer = Kill(game, source).killer;
            Assert.Equal(new[] { "EX1_tk9", "EX1_tk9" }, game.Player1.BoardZone.Select(minion => minion.Card.Id));
            Assert.Contains(battlecryToken, game.Player1.BoardZone);
            Assert.Same(killer, Assert.Single(game.Player2.BoardZone));
            AssertToken(game, "EX1_tk9", 2, 2);
        }

        [Fact]
        public void TSC_640()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "TSC_640", 3);
            Minion battlecryToken = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TSC_638t");
            AssertToken(game, "TSC_638t", 1, 1, rush:true);
            Minion killer = Kill(game, source).killer;
            Minion[] tokens = game.Player1.BoardZone.GetAll();
            Assert.Equal(new[] { "TSC_638t", "TSC_638t" }, tokens.Select(minion => minion.Card.Id));
            Assert.Contains(battlecryToken, tokens);
            Assert.Same(killer, Assert.Single(game.Player2.BoardZone));
            Assert.All(tokens, token =>
            {
                Assert.Equal(1, token.Health + token.Damage);
                Assert.True(token[GameTag.RUSH] == 1);
            });
            Assert.Equal(new[] { 1, 2 }, tokens.Select(token => token.AttackDamage).OrderBy(attack => attack).ToArray());
        }

        [Fact]
        public void DINO_130()
        {
            Game game = Start(CardClass.DRUID);
            Minion ally = OnBoard(game, true);
            ally.AttackDamage = 3;
            ally.BaseHealth = 20;
            ally.Health = 20;
            Minion source = PlayRoot(game, "DINO_130", 2);
            Kill(game, source);
            AssertTokenCount(game, "DINO_130t", 1);
            Minion token = game.Player1.BoardZone.GetAll().Single(minion => minion.Card.Id == "DINO_130t");
            Assert.Equal(4, token.AttackDamage);
            Assert.Equal(4, token.Health + token.Damage);
            Assert.Equal(4, ally.AttackDamage);
            Assert.Equal(21, ally.Health + ally.Damage);
        }

        [Fact]
        public void BAR_026()
        {
            Game game = Start(CardClass.DRUID);
            game.Player1.Hero.Damage = 10;
            Minion source = PlayRoot(game, "BAR_026", 3);
            Kill(game, source);
            Assert.Equal(6, game.Player1.Hero.Damage);
        }

        [Fact]
        public void BAR_027()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "BAR_027", 4);
            Kill(game, source);
            Assert.Equal(5, game.Player1.Hero.Damage);
        }

        [Fact]
        public void BAR_310()
        {
            Game game = Start(CardClass.PRIEST);
            Minion ally = OnBoard(game, true);
            ally.BaseHealth = 20;
            ally.Health = 20;
            ally.Damage = 4;
            game.Player1.Hero.Damage = 10;
            Minion source = PlayRoot(game, "BAR_310", 6);
            Kill(game, source);
            Assert.Equal(2, game.Player1.Hero.Damage);
            Assert.Equal(0, ally.Damage);
        }

        [Fact]
        public void BAR_535()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "BAR_535", 4);
            Kill(game, source);
            Assert.Equal(5, game.Player1.Hero.Armor);
        }

        [Fact]
        public void CORE_BAR_310()
        {
            Game game = Start(CardClass.PRIEST);
            Minion ally = OnBoard(game, true);
            ally.BaseHealth = 20;
            ally.Health = 20;
            ally.Damage = 4;
            game.Player1.Hero.Damage = 10;
            Minion source = PlayRoot(game, "CORE_BAR_310", 6);
            Kill(game, source);
            Assert.Equal(2, game.Player1.Hero.Damage);
            Assert.Equal(0, ally.Damage);
        }

        [Fact]
        public void CORE_SW_068()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "CORE_SW_068", 8);
            Kill(game, source);
            Assert.Equal(8, game.Player1.Hero.Armor);
        }

        [Fact]
        public void SW_068()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "SW_068", 8);
            Kill(game, source);
            Assert.Equal(8, game.Player1.Hero.Armor);
        }

        [Fact]
        public void CORE_WC_701()
        {
            Game game = Start(CardClass.DEMONHUNTER);
            Minion target = OnBoard(game, false);
            target.BaseHealth = 20;
            target.Health = 20;
            Minion source = PlayRoot(game, "CORE_WC_701", 3);
            Kill(game, source);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(1, minion.Damage));
        }

        [Fact]
        public void WC_701()
        {
            Game game = Start(CardClass.DEMONHUNTER);
            Minion target = OnBoard(game, false);
            target.BaseHealth = 20;
            target.Health = 20;
            Minion source = PlayRoot(game, "WC_701", 3);
            Kill(game, source);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(1, minion.Damage));
        }

        [Fact]
        public void ETC_086()
        {
            Game game = Start(CardClass.DRUID);
            Minion target = OnBoard(game, false);
            target.BaseHealth = 20;
            target.Health = 20;
            Minion source = PlayRoot(game, "ETC_086", 10);
            Kill(game, source);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(3, minion.Damage));
        }

        [Fact]
        public void FIR_778()
        {
            Game game = Start(CardClass.SHAMAN);
            Minion target = OnBoard(game, false);
            target.BaseHealth = 20;
            target.Health = 20;
            Minion source = PlayRoot(game, "FIR_778", 9);
            Kill(game, source);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(9, minion.Damage));
        }

        [Fact]
        public void JAIL_007()
        {
            Game game = Start(CardClass.DRUID);
            Minion target = OnBoard(game, false);
            target.BaseHealth = 20;
            target.Health = 20;
            Minion source = PlayRoot(game, "JAIL_007", 6);
            Kill(game, source);
            Assert.Equal(2, game.Player2.Hero.Damage);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(2, minion.Damage));
        }

        [Fact]
        public void LEG_CS3_013()
        {
            Game game = Start(CardClass.PRIEST);
            Minion source = PlayRoot(game, "LEG_CS3_013", 3);
            Kill(game, source);
            Assert.Equal(3, game.Player2.Hero.Damage);
        }

        [Fact]
        public void NX2_024()
        {
            Game game = Start(CardClass.DEMONHUNTER);
            Minion source = PlayRoot(game, "NX2_024", 1);
            Kill(game, source);
            Assert.Equal(4, game.Player1.Hero.Damage);
        }

        [Fact]
        public void TOY_646()
        {
            Game game = Start(CardClass.DRUID);
            game.Player1.Hero.Damage = 10;
            Minion target = OnBoard(game, false);
            target.BaseHealth = 20;
            target.Health = 20;
            Minion source = PlayRoot(game, "TOY_646", 3);
            Kill(game, source);
            Assert.Equal(1, game.Player2.Hero.Damage);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(1, minion.Damage));
            Assert.Equal(7, game.Player1.Hero.Damage);
        }

        [Fact]
        public void TSC_001()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "TSC_001", 2);
            Kill(game, source);
            Assert.Equal(4, game.Player2.Hero.Damage);
        }

        [Fact]
        public void EDR_459()
        {
            Game game = Start(CardClass.WARRIOR);
            Minion ally = OnBoard(game, true);
            ally.BaseHealth = 20;
            ally.Health = 20;
            Minion source = PlayRoot(game, "EDR_459", 4);
            Assert.Equal(3, ally.Damage);
            Kill(game, source);
            Assert.All(game.Player2.BoardZone.GetAll(), minion => Assert.Equal(3, minion.Damage));
        }

        [Fact]
        public void BT_407()
        {
            Game game = Start(CardClass.DEMONHUNTER);
            Minion source = PlayRoot(game, "BT_407", 1);
            Kill(game, source);
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "BT_407t"));
        }

        [Fact]
        public void CORE_DRG_107()
        {
            Game game = Start(CardClass.MAGE);
            Minion source = PlayRoot(game, "CORE_DRG_107", 1);
            Kill(game, source);
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "EX1_277"));
        }

        [Fact]
        public void CORE_DMF_067()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "CORE_DMF_067", 2);
            int playerOneAfterPlay = game.Player1.HandZone.Count;
            int opponentBeforeDeath = Kill(game, source).opponentHandBeforeAttack;
            Assert.Equal(playerOneAfterPlay + 1, game.Player1.HandZone.Count);
            Assert.Equal(opponentBeforeDeath + 1, game.Player2.HandZone.Count);
        }

        [Fact]
        public void DMF_523()
        {
            Game game = Start(CardClass.WARRIOR);
            Minion source = PlayRoot(game, "DMF_523", 2);
            Kill(game, source);
            Assert.Equal(2, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "DMF_523t"));
        }

        [Fact]
        public void JAIL_720()
        {
            Game game = Start(CardClass.ROGUE);
            Minion source = PlayRoot(game, "JAIL_720", 2);
            Kill(game, source);
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "GAME_005"));
        }

        [Fact]
        public void REV_952()
        {
            Game game = Start(CardClass.PALADIN);
            Minion source = PlayRoot(game, "REV_952", 1);
            Kill(game, source);
            Assert.Equal(2, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "CS2_101t"));
        }

        [Fact]
        public void RLK_542()
        {
            Game game = Start(CardClass.MAGE);
            Minion source = PlayRoot(game, "RLK_542", 3);
            Kill(game, source);
            Assert.Equal(2, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "RLK_843"));
        }

        [Fact]
        public void SCH_707()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "SCH_707", 4);
            Kill(game, source);
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "SCH_707t"));
        }

        [Fact]
        public void SCH_708()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "SCH_708", 2);
            Kill(game, source);
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "SCH_708t"));
        }

        [Fact]
        public void SCH_709()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "SCH_709", 6);
            Kill(game, source);
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "SCH_709t"));
        }

        [Fact]
        public void SW_070()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "SW_070", 2);
            int playerOneBeforeDeath = game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "GAME_005");
            int opponentBeforeDeath = game.Player2.HandZone.GetAll().Count(card => card.Card.Id == "GAME_005");
            Kill(game, source);
            Assert.Equal(playerOneBeforeDeath, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "GAME_005"));
            Assert.Equal(opponentBeforeDeath + 1, game.Player2.HandZone.GetAll().Count(card => card.Card.Id == "GAME_005"));
        }

        [Fact]
        public void TSC_935()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "TSC_935", 4);
            int opponentBeforeDeath = Kill(game, source).opponentHandBeforeAttack;
            Assert.Equal(opponentBeforeDeath + 2, game.Player2.HandZone.Count);
        }

        [Fact]
        public void TSC_938()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "TSC_938", 3);
            int playerOneAfterPlay = game.Player1.HandZone.Count;
            Kill(game, source);
            Assert.Equal(playerOneAfterPlay + 1, game.Player1.HandZone.Count);
        }

        [Fact]
        public void WON_013()
        {
            Game game = Start(CardClass.DRUID);
            Minion source = PlayRoot(game, "WON_013", 2);
            int beforeDeath = game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "WON_013t");
            Kill(game, source);
            Assert.Equal(beforeDeath + 2, game.Player1.HandZone.GetAll().Count(card => card.Card.Id == "WON_013t"));
        }

        [Fact]
        public void YOD_016()
        {
            Game game = Start(CardClass.ROGUE);
            Minion source = PlayRoot(game, "YOD_016", 2);
            int playerOneAfterPlay = game.Player1.HandZone.Count;
            Kill(game, source);
            Assert.Equal(playerOneAfterPlay + 1, game.Player1.HandZone.Count);
        }
    }
}
