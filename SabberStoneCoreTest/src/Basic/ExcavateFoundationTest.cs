// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class ExcavateFoundationTest
    {
        private static readonly string[][] ExpectedTiers =
        {
            new[] { "WW_001t", "WW_001t2", "WW_001t3", "WW_001t4", "WW_001t18", "DEEP_999t1" },
            new[] { "WW_001t5", "WW_001t7", "WW_001t8", "WW_001t9", "WW_001t16", "DEEP_999t2" },
            new[] { "WW_001t11", "WW_001t12", "WW_001t13", "WW_001t14", "WW_001t17", "DEEP_999t3" }
        };

        private static readonly string[] RewardIds =
        {
            "WW_001t23", "WW_001t24", "WW_001t25", "WW_001t26", "WW_001t27", "DEEP_999t4", "DEEP_999t5"
        };

        // The nine treasures with implemented effects
        // (WW_001t3, t9, t14, t16, t23, t24, t27, DEEP_999t3, DEEP_999t5) are implemented and listed here like the rest.
        private static readonly string[] FixedTreasureIds =
        {
            "WW_001t", "WW_001t2", "WW_001t3", "WW_001t4", "WW_001t5", "WW_001t7", "WW_001t8", "WW_001t9",
            "WW_001t11", "WW_001t12", "WW_001t13", "WW_001t14", "WW_001t16", "WW_001t17", "WW_001t18", "DEEP_999t1",
            "DEEP_999t2", "DEEP_999t3", "WW_001t23", "WW_001t24", "WW_001t25", "WW_001t26", "WW_001t27",
            "DEEP_999t4", "DEEP_999t5"
        };

        private static Game Create(CardClass playerClass = CardClass.MAGE,
            CardClass opponentClass = CardClass.MAGE)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.CurrentPlayer.HandZone.GetAll().ToList().ForEach(card => game.CurrentPlayer.HandZone.Remove(card));
            game.CurrentPlayer.BaseMana = 10;
            game.CurrentPlayer.UsedMana = 0;
            return game;
        }

        private static IPlayable Producer(Game game) => MultiKeywordMechanicsTest.Hand(game, "WW_001");

        private static IPlayable Excavate(Game game, IPlayable producer) =>
            ExcavateMechanics.Excavate(game.CurrentPlayer, producer);

        private static Minion AddMinion(Controller controller, string id, IZone zone) =>
            Assert.IsType<Minion>(Entity.FromCard(controller, Cards.FromId(id), zone: zone));

        private static void ProcessPlay(Game game, IPlayable card, ICharacter target = null)
        {
            PlayerTask task = game.CurrentPlayer.Options()
                .FirstOrDefault(option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                    ReferenceEquals(option.Source, card) && ReferenceEquals(option.Target, target));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        private static void EndTurn(Game game)
        {
            PlayerTask task = game.CurrentPlayer.Options()
                .FirstOrDefault(option => option.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        [Fact]
        public void NativeProducer_BattlecryExcavatesThroughLegalOptionsAndProcess()
        {
            Game game = Create();
            for (int i = 0; i < 4; i++)
            {
                Minion miner = MultiKeywordMechanicsTest.PlayMinion(game, "WW_001");
                Assert.Equal(1, miner.Card[GameTag.EXCAVATE]);
                Assert.Equal(i + 1, game.CurrentPlayer.HandZone.Count);
                IPlayable treasure = game.CurrentPlayer.HandZone.Last();
                Assert.Equal(i == 3 ? Rarity.LEGENDARY : i == 2 ? Rarity.EPIC : i == 1 ? Rarity.RARE : Rarity.COMMON, treasure.Card.Rarity);
                Assert.Equal(miner.Id, treasure[GameTag.CREATOR]);
                Assert.Equal(i + 1, ExcavateMechanics.Total(game.CurrentPlayer));
            }
            Assert.Equal("WW_001t24", game.CurrentPlayer.HandZone.Last().Card.Id);
            Assert.Equal(0, ExcavateMechanics.Progress(game.CurrentPlayer));
        }

        [Theory]
        [InlineData(CardClass.ROGUE, "WW_001t23")]
        [InlineData(CardClass.MAGE, "WW_001t24")]
        [InlineData(CardClass.WARLOCK, "WW_001t25")]
        [InlineData(CardClass.DEATHKNIGHT, "WW_001t26")]
        [InlineData(CardClass.WARRIOR, "WW_001t27")]
        [InlineData(CardClass.PALADIN, "DEEP_999t4")]
        [InlineData(CardClass.SHAMAN, "DEEP_999t5")]
        public void SupportedClass_UsesCurrentHeroClassRewardAndRestarts(
            CardClass playerClass, string rewardId)
        {
            Game game = Create(playerClass, CardClass.MAGE);
            IPlayable producer = Producer(game);

            Assert.Equal(playerClass, game.CurrentPlayer.Hero.Card.Class);
            Assert.Equal(Rarity.COMMON, Excavate(game, producer).Card.Rarity);
            Assert.Equal(Rarity.RARE, Excavate(game, producer).Card.Rarity);
            Assert.Equal(Rarity.EPIC, Excavate(game, producer).Card.Rarity);

            IPlayable reward = Excavate(game, producer);
            Assert.Equal(rewardId, reward.Card.Id);
            Assert.Equal(Rarity.LEGENDARY, reward.Card.Rarity);
            Assert.Equal(4, ExcavateMechanics.Total(game.CurrentPlayer));
            Assert.Equal(0, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(producer.Id, reward[GameTag.CREATOR]);
            Assert.Equal(producer.Id, reward[GameTag.DISPLAYED_CREATOR]);
        }

        [Theory]
        [InlineData(CardClass.DRUID)]
        [InlineData(CardClass.HUNTER)]
        [InlineData(CardClass.PRIEST)]
        [InlineData(CardClass.DEMONHUNTER)]
        public void UnsupportedClass_RunsCommonRareEpicThenResetsToCommon(CardClass playerClass)
        {
            Game game = Create(playerClass, CardClass.MAGE);
            IPlayable producer = Producer(game);

            Assert.Null(ExcavateMechanics.Legendary(game.CurrentPlayer.Hero.Card.Class));
            Assert.Equal(Rarity.COMMON, Excavate(game, producer).Card.Rarity);
            Assert.Equal(1, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(Rarity.RARE, Excavate(game, producer).Card.Rarity);
            Assert.Equal(2, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(Rarity.EPIC, Excavate(game, producer).Card.Rarity);
            Assert.Equal(0, ExcavateMechanics.Progress(game.CurrentPlayer));

            IPlayable restarted = Excavate(game, producer);
            Assert.Equal(Rarity.COMMON, restarted.Card.Rarity);
            Assert.Equal(4, ExcavateMechanics.Total(game.CurrentPlayer));
            Assert.Equal(1, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(producer.Id, restarted[GameTag.CREATOR]);
            Assert.Equal(producer.Id, restarted[GameTag.DISPLAYED_CREATOR]);
        }

        [Fact]
        public void TreasurePools_HaveExactSixMemberNativeTiersAndCompletePartition()
        {
            Rarity[] rarities = { Rarity.COMMON, Rarity.RARE, Rarity.EPIC };
            foreach (int tier in Enumerable.Range(1, 3))
            {
                IReadOnlyList<Card> pool = ExcavateMechanics.TreasurePool(tier);
                Assert.Equal(6, pool.Count);
                Assert.Equal(ExpectedTiers[tier - 1].OrderBy(id => id), pool.Select(card => card.Id).OrderBy(id => id));
                Assert.All(pool, card => Assert.Equal(rarities[tier - 1], card.Rarity));
            }

            string[] tierIds = ExpectedTiers.SelectMany(ids => ids).ToArray();
            string[] allNativeIds = tierIds.Concat(RewardIds).ToArray();
            Assert.Equal(18, tierIds.Length);
            Assert.Equal(18, tierIds.Distinct().Count());
            Assert.Equal(25, allNativeIds.Length);
            Assert.Equal(25, allNativeIds.Distinct().Count());
            Assert.Equal(allNativeIds.OrderBy(id => id), FixedTreasureIds.OrderBy(id => id));
        }

        [Fact]
        public void FullHandBurn_ExcavateStillAdvancesAndKeepsCreatorTags()
        {
            Game game = Create(CardClass.MAGE, CardClass.ROGUE);
            IPlayable producer = Producer(game);
            while (game.CurrentPlayer.HandZone.Count < 10)
                MultiKeywordMechanicsTest.Hand(game, "CS2_182");

            IPlayable burned = Excavate(game, producer);
            Assert.Equal(10, game.CurrentPlayer.HandZone.Count);
            Assert.Same(game.CurrentPlayer.GraveyardZone, burned.Zone);
            Assert.Equal(Rarity.COMMON, burned.Card.Rarity);
            Assert.Equal(1, ExcavateMechanics.Total(game.CurrentPlayer));
            Assert.Equal(1, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(producer.Id, burned[GameTag.CREATOR]);
            Assert.Equal(producer.Id, burned[GameTag.DISPLAYED_CREATOR]);

            game.CurrentPlayer.HandZone.GetAll().Take(2).ToList()
                .ForEach(card => game.CurrentPlayer.HandZone.Remove(card));
            IPlayable rare = Excavate(game, producer);
            Assert.Same(game.CurrentPlayer.HandZone, rare.Zone);
            Assert.Equal(Rarity.RARE, rare.Card.Rarity);
            Assert.Equal(2, ExcavateMechanics.Total(game.CurrentPlayer));
            Assert.Equal(2, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(producer.Id, rare[GameTag.CREATOR]);
        }

        [Fact]
        public void Clone_PreservesNextTreasureAndSeparatesOpponentState()
        {
            Game game = Create(CardClass.MAGE, CardClass.ROGUE);
            IPlayable producer = Producer(game);
            Excavate(game, producer);
            Game clone = game.Clone(resetRandomSeed: false);
            IPlayable cloneProducer = (IPlayable)clone.IdEntityDic[producer.Id];

            IPlayable originalNext = Excavate(game, producer);
            IPlayable cloneNext = Excavate(clone, cloneProducer);
            Assert.Equal(originalNext.Card.Id, cloneNext.Card.Id);
            Assert.Equal(2, ExcavateMechanics.Total(game.CurrentPlayer));
            Assert.Equal(2, ExcavateMechanics.Total(clone.CurrentPlayer));
            Assert.Equal(2, ExcavateMechanics.Progress(game.CurrentPlayer));
            Assert.Equal(2, ExcavateMechanics.Progress(clone.CurrentPlayer));
            Assert.Equal(producer.Id, originalNext[GameTag.CREATOR]);
            Assert.Equal(cloneProducer.Id, cloneNext[GameTag.CREATOR]);

            Assert.NotSame(game.CurrentOpponent, clone.CurrentOpponent);
            int originalOpponentHand = game.CurrentOpponent.HandZone.Count;
            int cloneOpponentHand = clone.CurrentOpponent.HandZone.Count;
            Generic.DrawCard(clone.CurrentOpponent, Cards.FromId("CS2_182"));
            Assert.Equal(originalOpponentHand, game.CurrentOpponent.HandZone.Count);
            Assert.Equal(cloneOpponentHand + 1, clone.CurrentOpponent.HandZone.Count);
        }

        [Theory]
        [InlineData("WW_001t")]
        [InlineData("WW_001t2")]
        [InlineData("WW_001t4")]
        [InlineData("WW_001t5")]
        [InlineData("WW_001t7")]
        [InlineData("WW_001t8")]
        [InlineData("WW_001t11")]
        [InlineData("WW_001t12")]
        [InlineData("WW_001t13")]
        [InlineData("WW_001t17")]
        [InlineData("WW_001t18")]
        [InlineData("DEEP_999t1")]
        [InlineData("DEEP_999t2")]
        [InlineData("WW_001t25")]
        [InlineData("WW_001t26")]
        [InlineData("DEEP_999t4")]
        [InlineData("WW_001t3")]
        [InlineData("WW_001t9")]
        [InlineData("WW_001t14")]
        [InlineData("WW_001t16")]
        [InlineData("WW_001t23")]
        [InlineData("WW_001t24")]
        [InlineData("WW_001t27")]
        [InlineData("DEEP_999t3")]
        [InlineData("DEEP_999t5")]
        public void FixedTreasure_UsesPublicOptionsAndProcess(string id)
        {
            Game game = Create(CardClass.MAGE, CardClass.ROGUE);
            IPlayable treasure = MultiKeywordMechanicsTest.Hand(game, id);
            Assert.True(treasure.Card.Implemented, id);

            switch (id)
            {
                case "WW_001t": WitnessRock(game, treasure); break;
                case "WW_001t2": WitnessWaterSource(game, treasure); break;
                case "WW_001t4":
                    ProcessPlay(game, treasure);
                    Assert.True(Assert.IsType<Minion>(treasure).IsRush);
                    break;
                case "WW_001t5": WitnessFallingStalactite(game, treasure); break;
                case "WW_001t7": WitnessCanary(game, treasure); break;
                case "WW_001t8": WitnessGlyph(game, treasure); break;
                case "WW_001t11": WitnessOgrefistLocation(game, treasure); break;
                case "WW_001t12": WitnessCollapse(game, treasure); break;
                case "WW_001t13":
                    ProcessPlay(game, treasure);
                    Minion mole = Assert.IsType<Minion>(treasure);
                    Assert.True(mole.HasTaunt);
                    Assert.Equal(1, mole[GameTag.REBORN]);
                    Assert.Equal(1, mole[GameTag.CANT_BE_TARGETED_BY_SPELLS]);
                    break;
                case "WW_001t17":
                    ProcessPlay(game, treasure);
                    Minion drake = Assert.IsType<Minion>(treasure);
                    Assert.True(drake.IsRush);
                    Assert.True(drake.HasDivineShield);
                    Assert.True(drake.HasLifeSteal);
                    break;
                case "WW_001t18":
                    ProcessPlay(game, treasure);
                    Assert.Equal(2, game.CurrentPlayer.HandZone.Count(card => card.Card.Id == "GAME_005"));
                    break;
                case "DEEP_999t1": WitnessHeartblossom(game, treasure); break;
                case "DEEP_999t2": WitnessGeode(game, treasure); break;
                case "WW_001t25": WitnessSnake(game, treasure); break;
                case "WW_001t26": WitnessRat(game, treasure); break;
                case "DEEP_999t4": WitnessDragon(game, treasure); break;
                case "WW_001t3": WitnessDiscoverFree(game, treasure, 2); break;
                case "WW_001t9": WitnessDiscoverFree(game, treasure, 3); break;
                case "WW_001t14": WitnessDiscoverFree(game, treasure, 5); break;
                case "WW_001t16":
                    ProcessPlay(game, treasure);
                    Minion stone = Assert.IsType<Minion>(treasure);
                    Assert.True(stone.HasTaunt);
                    Assert.NotNull(stone.Card.Power.DeathrattleTask);
                    break;
                case "WW_001t23":
                    ProcessPlay(game, treasure);
                    Assert.Equal(4, game.CurrentPlayer.HandZone.Count(card => card.Card.Type == CardType.SPELL));
                    break;
                case "WW_001t24":
                    ProcessPlay(game, treasure);
                    IPlayable titan = Assert.Single(game.CurrentPlayer.HandZone);
                    Assert.True(titan.Card[GameTag.TITAN] > 0);
                    Assert.Equal(1, titan.Cost);
                    break;
                case "WW_001t27":
                    ProcessPlay(game, treasure);
                    Assert.NotNull(game.CurrentPlayer.Choice);
                    Assert.All(game.CurrentPlayer.Choice.Choices,
                        choice => Assert.Equal(8, game.IdEntityDic[choice].Card.Cost));
                    break;
                case "DEEP_999t3":
                    ProcessPlay(game, treasure);
                    Assert.NotNull(game.CurrentPlayer.Choice);
                    Assert.All(game.CurrentPlayer.Choice.Choices,
                        choice => Assert.True(game.IdEntityDic[choice].Card.IsRace(Race.ELEMENTAL)));
                    break;
                case "DEEP_999t5":
                    Minion ally = AddMinion(game.CurrentPlayer, "CS2_173", game.CurrentPlayer.BoardZone);
                    ProcessPlay(game, treasure);
                    Assert.DoesNotContain(ally, game.CurrentPlayer.BoardZone);
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count);
                    Minion moved = game.CurrentPlayer.BoardZone.Single(m => m != treasure);
                    Assert.Equal(ally.Card.Cost + 3, moved.Card.Cost);
                    Assert.Equal(ally.Card.Cost, moved.Cost);
                    break;
            }
        }

        private static void WitnessDiscoverFree(Game game, IPlayable treasure, int cost)
        {
            ProcessPlay(game, treasure);
            Controller player = game.CurrentPlayer;
            Assert.NotNull(player.Choice);
            Assert.All(player.Choice.Choices, choice => Assert.Equal(cost, game.IdEntityDic[choice].Card.Cost));
            int picked = player.Choice.Choices[0];
            Assert.True(game.Process(ChooseTask.Pick(player, picked)));
            Assert.Equal(0, game.IdEntityDic[picked].Cost);
            Assert.Same(player.HandZone, game.IdEntityDic[picked].Zone);
        }

        private static void WitnessRock(Game game, IPlayable treasure)
        {
            int health = game.CurrentOpponent.Hero.Health;
            ProcessPlay(game, treasure, game.CurrentOpponent.Hero);
            Assert.Equal(health - 3, game.CurrentOpponent.Hero.Health);
        }

        private static void WitnessWaterSource(Game game, IPlayable treasure)
        {
            game.CurrentPlayer.Hero.Damage = 5;
            int health = game.CurrentPlayer.Hero.Health;
            int draws = game.CurrentPlayer[GameTag.NUM_CARDS_DRAWN_THIS_TURN];
            ProcessPlay(game, treasure, game.CurrentPlayer.Hero);
            Assert.Equal(health + 3, game.CurrentPlayer.Hero.Health);
            Assert.Equal(draws + 1, game.CurrentPlayer[GameTag.NUM_CARDS_DRAWN_THIS_TURN]);
        }

        private static void WitnessFallingStalactite(Game game, IPlayable treasure)
        {
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_200", game.CurrentOpponent.BoardZone);
            int enemyHealth = enemy.Health;
            int heroHealth = game.CurrentOpponent.Hero.Health;
            ProcessPlay(game, treasure, enemy);
            Assert.Equal(enemyHealth - 3, enemy.Health);
            Assert.Equal(heroHealth - 3, game.CurrentOpponent.Hero.Health);
        }

        private static void WitnessCanary(Game game, IPlayable treasure)
        {
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_200", game.CurrentOpponent.BoardZone);
            ProcessPlay(game, treasure, enemy);
            Assert.DoesNotContain(enemy, game.CurrentOpponent.BoardZone);
            Assert.Contains(enemy, game.CurrentOpponent.HandZone);
        }

        private static void WitnessGlyph(Game game, IPlayable treasure)
        {
            Minion left = AddMinion(game.CurrentPlayer, "CS2_200", game.CurrentPlayer.BoardZone);
            Minion target = AddMinion(game.CurrentPlayer, "CS2_200", game.CurrentPlayer.BoardZone);
            Minion right = AddMinion(game.CurrentPlayer, "CS2_200", game.CurrentPlayer.BoardZone);
            int leftAttack = left.AttackDamage;
            int targetAttack = target.AttackDamage;
            int rightAttack = right.AttackDamage;
            int leftHealth = left.BaseHealth;
            int targetHealth = target.BaseHealth;
            int rightHealth = right.BaseHealth;

            ProcessPlay(game, treasure, target);
            Assert.Equal(leftAttack + 1, left.AttackDamage);
            Assert.Equal(targetAttack + 1, target.AttackDamage);
            Assert.Equal(rightAttack + 1, right.AttackDamage);
            Assert.Equal(leftHealth + 2, left.BaseHealth);
            Assert.Equal(targetHealth + 2, target.BaseHealth);
            Assert.Equal(rightHealth + 2, right.BaseHealth);
        }

        private static void WitnessOgrefistLocation(Game game, IPlayable treasure)
        {
            Minion target = AddMinion(game.CurrentPlayer, "CS2_200", game.CurrentPlayer.BoardZone);
            target.Damage = 1;
            ProcessPlay(game, treasure);
            Location location = Assert.IsType<Location>(treasure);
            PlayerTask activate = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == location && option.Target == target);
            Assert.NotNull(activate);
            Assert.True(game.Process(activate));
            Assert.Equal(6, target.AttackDamage);
            Assert.Equal(7, target.BaseHealth);
            Assert.Equal(0, target.Damage);
        }

        private static void WitnessCollapse(Game game, IPlayable treasure)
        {
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_200", game.CurrentOpponent.BoardZone);
            int enemyHealth = enemy.Health;
            int heroHealth = game.CurrentOpponent.Hero.Health;
            ProcessPlay(game, treasure);
            Assert.Equal(enemyHealth - 3, enemy.Health);
            Assert.Equal(heroHealth - 3, game.CurrentOpponent.Hero.Health);
        }

        private static void WitnessHeartblossom(Game game, IPlayable treasure)
        {
            Minion friendly = AddMinion(game.CurrentPlayer, "CS2_200", game.CurrentPlayer.BoardZone);
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_200", game.CurrentOpponent.BoardZone);
            int friendlyAttack = friendly.AttackDamage;
            int friendlyHealth = friendly.BaseHealth;
            int enemyHealth = enemy.Health;
            ProcessPlay(game, treasure, friendly);
            Assert.Equal(friendlyAttack + 2, friendly.AttackDamage);
            Assert.Equal(friendlyHealth + 2, friendly.BaseHealth);
            Assert.Equal(enemyHealth - 2, enemy.Health);
        }

        private static void WitnessGeode(Game game, IPlayable treasure)
        {
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_200", game.CurrentOpponent.BoardZone);
            int enemyHealth = enemy.Health;
            int heroHealth = game.CurrentOpponent.Hero.Health;
            ProcessPlay(game, treasure);
            Hero enemyHero = game.CurrentOpponent.Hero;
            EndTurn(game);
            Assert.Equal(enemyHealth - 2, enemy.Health);
            Assert.Equal(heroHealth - 2, enemyHero.Health);
        }

        private static void WitnessSnake(Game game, IPlayable treasure)
        {
            Assert.Equal("<b>Battlecry:</b> Your hero\nsteals 10 Health from\nthe enemy hero.", treasure.Card.Text);
            game.CurrentPlayer.Hero.Damage = 5;
            game.CurrentOpponent.Hero.Damage = 7;
            ProcessPlay(game, treasure);
            Assert.Equal(40, game.CurrentPlayer.Hero.BaseHealth);
            Assert.Equal(35, game.CurrentPlayer.Hero.Health);
            Assert.Equal(20, game.CurrentOpponent.Hero.BaseHealth);
            Assert.Equal(13, game.CurrentOpponent.Hero.Health);
        }

        private static void WitnessRat(Game game, IPlayable treasure)
        {
            Minion low = AddMinion(game.CurrentPlayer, "CS2_173", game.CurrentPlayer.GraveyardZone);
            Minion high = AddMinion(game.CurrentPlayer, "CS2_200", game.CurrentPlayer.GraveyardZone);
            Assert.True(high.Card.Cost > low.Card.Cost);
            ProcessPlay(game, treasure);

            Minion resurrected = game.CurrentPlayer.BoardZone.Single(minion => minion.Card.Id == "CS2_200");
            Assert.Equal(high.Card[GameTag.ATK] + 2, resurrected.AttackDamage);
            Assert.Equal(high.Card[GameTag.HEALTH] + 2, resurrected.BaseHealth);
            Assert.Equal(1, resurrected[GameTag.REBORN]);
            Assert.True(resurrected.HasLifeSteal);
            Assert.Equal(1, game.CurrentPlayer.BoardZone.Count(minion => minion.Card.Id == "CS2_200"));
        }

        private static void WitnessDragon(Game game, IPlayable treasure)
        {
            Minion boardMinion = AddMinion(game.CurrentPlayer, "CS2_173", game.CurrentPlayer.BoardZone);
            Minion handMinion = AddMinion(game.CurrentPlayer, "CS2_173", game.CurrentPlayer.HandZone);
            Minion deckMinion = AddMinion(game.CurrentPlayer, "CS2_173", game.CurrentPlayer.DeckZone);
            int boardAttack = boardMinion.AttackDamage;
            int handAttack = handMinion.AttackDamage;
            int deckAttack = deckMinion.AttackDamage;
            int boardHealth = boardMinion.BaseHealth;
            int handHealth = handMinion.BaseHealth;
            int deckHealth = deckMinion.BaseHealth;

            ProcessPlay(game, treasure);
            Assert.Equal(boardAttack + 3, boardMinion.AttackDamage);
            Assert.Equal(handAttack + 3, handMinion.AttackDamage);
            Assert.Equal(deckAttack + 3, deckMinion.AttackDamage);
            Assert.Equal(boardHealth + 3, boardMinion.BaseHealth);
            Assert.Equal(handHealth + 3, handMinion.BaseHealth);
            Assert.Equal(deckHealth + 3, deckMinion.BaseHealth);
            Minion dragon = Assert.IsType<Minion>(treasure);
            Assert.Equal(treasure.Card[GameTag.ATK], dragon.AttackDamage);
            Assert.Equal(treasure.Card[GameTag.HEALTH], dragon.BaseHealth);
        }
    }
}
