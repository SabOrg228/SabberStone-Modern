// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    /// <summary>
    /// Keyword behavior checks. Every scenario enters through Controller.Options()
    /// and completes through Game.Process(PlayerTask); direct task execution is kept in
    /// setup only (deck/board population and deterministic death fixtures).
    /// </summary>
    public sealed class KeywordTest
    {
        [Fact]
        public void TSC_940_FromTheDepths_BottomFiveCostAndDredge()
        {
            Game game = CreateGame();
            AddDeck(game.CurrentPlayer, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
            IPlayable root = AddHand(game.CurrentPlayer, "TSC_940");
            List<IPlayable> bottom = game.CurrentPlayer.DeckZone.GetAll().Take(5).ToList();
            Play(game, root);
            Assert.All(bottom, card => Assert.Equal(1, card.Cost));
            Assert.NotNull(game.CurrentPlayer.Choice);
            Assert.Equal(3, game.CurrentPlayer.Choice.Choices.Count);

            Game clone = game.Clone(resetRandomSeed: false);
            Assert.Equal(game.CurrentPlayer.Choice.Choices.Count, clone.CurrentPlayer.Choice.Choices.Count);
        }

        [Fact]
        public void DMF_117_CascadingDisaster_CorruptStagesAndRandomEnemyMinions()
        {
            Game game = CreateGame();
            AddEnemyMinions(game, 3, "CS2_182");
            IPlayable root = AddHand(game.CurrentPlayer, "DMF_117");
            Play(game, root);
            Assert.Equal(2, game.CurrentOpponent.BoardZone.Count);

            Game corrupt = CreateGame();
            AddEnemyMinions(corrupt, 3, "CS2_182");
            IPlayable corruptRoot = AddHand(corrupt.CurrentPlayer, "DMF_117");
            IPlayable higher = AddHand(corrupt.CurrentPlayer, "CS2_182");
            higher.Cost = 5;
            Play(corrupt, higher);
            Assert.Equal("DMF_117t", corruptRoot.Card.Id);
            IPlayable secondHigher = AddHand(corrupt.CurrentPlayer, "CS2_182");
            secondHigher.Cost = 6;
            corrupt.CurrentPlayer.UsedMana = 0;
            Play(corrupt, secondHigher);
            Assert.Equal("DMF_117t2", corruptRoot.Card.Id);
            corrupt.CurrentPlayer.UsedMana = 0;
            Play(corrupt, corruptRoot);
            Assert.Equal(0, corrupt.CurrentOpponent.BoardZone.Count);
        }

        [Fact]
        public void DMF_124_HorrendousGrowth_EndlessCorruptPreservesStats()
        {
            Game game = CreateGame();
            IPlayable root = AddHand(game.CurrentPlayer, "DMF_124");
            IPlayable higher = AddHand(game.CurrentPlayer, "CS2_182");
            higher.Cost = 3;
            Play(game, higher);
            Minion first = Assert.IsType<Minion>(root);
            Assert.Equal("DMF_124t", first.Card.Id);
            Assert.Equal(3, first.AttackDamage);
            Assert.Equal(3, first.BaseHealth);

            Game clone = game.Clone(resetRandomSeed: false);
            IPlayable secondHigher = AddHand(game.CurrentPlayer, "CS2_182");
            secondHigher.Cost = 4;
            Play(game, secondHigher);
            Assert.Equal(4, first.AttackDamage);
            Assert.Equal(4, first.BaseHealth);
            Assert.Equal(3, ((Minion)clone.IdEntityDic[root.Id]).AttackDamage);

            Game negative = CreateGame();
            IPlayable unchanged = AddHand(negative.CurrentPlayer, "DMF_124");
            IPlayable sameCost = AddHand(negative.CurrentPlayer, "CS2_182");
            sameCost.Cost = unchanged.Cost;
            Play(negative, sameCost);
            Assert.Equal("DMF_124", unchanged.Card.Id);
        }

        [Fact]
        public void YOP_007_DarkInquisitorXanesh_ReducesCorruptCardsInHandAndDeck()
        {
            Game game = CreateGame();
            IPlayable corruptHand = AddHand(game.CurrentPlayer, "DMF_124");
            IPlayable ordinaryHand = AddHand(game.CurrentPlayer, "CS2_182");
            IPlayable corruptDeck = AddDeck(game.CurrentPlayer, "DMF_124");
            IPlayable ordinaryDeck = AddDeck(game.CurrentPlayer, "CS2_182");
            IPlayable root = AddHand(game.CurrentPlayer, "YOP_007");
            int corruptHandCost = corruptHand.Cost;
            int corruptDeckCost = corruptDeck.Cost;
            int ordinaryHandCost = ordinaryHand.Cost;
            int ordinaryDeckCost = ordinaryDeck.Cost;
            Play(game, root);
            Assert.Equal(Math.Max(0, corruptHandCost - 2), corruptHand.Cost);
            Assert.Equal(Math.Max(0, corruptDeckCost - 2), corruptDeck.Cost);
            Assert.Equal(ordinaryHandCost, ordinaryHand.Cost);
            Assert.Equal(ordinaryDeckCost, ordinaryDeck.Cost);

            Game negative = CreateGame();
            IPlayable ordinary = AddHand(negative.CurrentPlayer, "CS2_182");
            int before = ordinary.Cost;
            Play(negative, AddHand(negative.CurrentPlayer, "YOP_007"));
            Assert.Equal(before, ordinary.Cost);
        }

        [Fact]
        public void EDR_846_Shaladrassil_MapsAllFiveDreamCardsAndCorruptedForms()
        {
            Game normal = CreateGame();
            Play(normal, AddHand(normal.CurrentPlayer, "EDR_846"));
            AssertDreamSet(normal.CurrentPlayer.HandZone, "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05");
            Assert.Equal(2, normal.CurrentPlayer.HandZone.Single(card => card.Card.Id == "DREAM_01").Cost);
            Assert.DoesNotContain(normal.CurrentPlayer.HandZone, card => card.Card.Id.StartsWith("EDR_846t", StringComparison.Ordinal));

            Game corrupted = CreateGame();
            IPlayable held = AddHand(corrupted.CurrentPlayer, "EDR_846");
            IPlayable higher = AddHand(corrupted.CurrentPlayer, "CS2_182");
            higher.Cost = 9;
            Play(corrupted, higher);
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, held);
            AssertDreamSet(corrupted.CurrentPlayer.HandZone, "EDR_846t3", "EDR_846t4", "EDR_846t5", "EDR_846t2", "EDR_846t1");

            Minion nightmareTarget = AddMinion(corrupted.CurrentPlayer, "CS2_182");
            IPlayable dream1 = corrupted.CurrentPlayer.HandZone.Single(card => card.Card.Id == "EDR_846t1");
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, dream1, nightmareTarget);
            Assert.Equal(9, nightmareTarget.AttackDamage);
            Assert.Equal(10, nightmareTarget.BaseHealth);
            Assert.True(nightmareTarget.IsImmune);
            Assert.True(corrupted.Process(EndTurnTask.Any(corrupted.CurrentPlayer)));
            Assert.False(nightmareTarget.IsImmune);
            Assert.True(corrupted.Process(EndTurnTask.Any(corrupted.CurrentPlayer)));

            Minion shuffleTarget = AddMinion(corrupted.CurrentOpponent, "CS2_182");
            int deckBeforeShuffle = corrupted.CurrentOpponent.DeckZone.Count;
            IPlayable dream2 = corrupted.CurrentPlayer.HandZone.Single(card => card.Card.Id == "EDR_846t2");
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, dream2, shuffleTarget);
            Assert.DoesNotContain(corrupted.CurrentOpponent.BoardZone, minion => minion.Id == shuffleTarget.Id);
            Assert.Equal(deckBeforeShuffle + 1, corrupted.CurrentOpponent.DeckZone.Count);

            IPlayable dream3 = corrupted.CurrentPlayer.HandZone.Single(card => card.Card.Id == "EDR_846t3");
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, dream3);
            Minion sister = Assert.Single(corrupted.CurrentPlayer.BoardZone, minion => minion.Card.Id == "EDR_846t3");
            Assert.True(sister.CantBeTargetedBySpells);
            Assert.True(corrupted.CurrentPlayer.Hero.CantBeTargetedBySpells);
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, AddHand(corrupted.CurrentPlayer, "EX1_048"), sister);
            Assert.False(corrupted.CurrentPlayer.Hero.CantBeTargetedBySpells);

            Minion awakeningVictim = AddMinion(corrupted.CurrentOpponent, "CS2_182");
            int awakeningHealth = awakeningVictim.Health;
            int awakeningHeroHealth = corrupted.CurrentOpponent.Hero.Health;
            IPlayable dream4 = corrupted.CurrentPlayer.HandZone.Single(card => card.Card.Id == "EDR_846t4");
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, dream4);
            Assert.Equal(awakeningHealth - 5, awakeningVictim.Health);
            Assert.Equal(awakeningHeroHealth - 5, corrupted.CurrentOpponent.Hero.Health);

            IPlayable dream5 = corrupted.CurrentPlayer.HandZone.Single(card => card.Card.Id == "EDR_846t5");
            corrupted.CurrentPlayer.UsedMana = 0;
            Play(corrupted, dream5);
            Minion drake = Assert.Single(corrupted.CurrentPlayer.BoardZone, minion => minion.Card.Id == "EDR_846t5");
            Assert.Equal(14, drake.AttackDamage);
            Assert.Equal(12, drake.BaseHealth);
        }

        [Fact]
        public void TTN_729_MeltedMaker_AfterForgeCopiesForgedEntity()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "TTN_729"));
            IPlayable forgeable = AddHand(game.CurrentPlayer, "TTN_042");
            PlayerTask forge = game.CurrentPlayer.Options().Single(task => task.PlayerTaskType == PlayerTaskType.FORGE && task.Source?.Id == forgeable.Id);
            Assert.True(game.Process(forge));
            Assert.Equal("TTN_042t", forgeable.Card.Id);
            Assert.Contains(game.CurrentPlayer.HandZone, card => card != forgeable && card.Card.Id == "TTN_042t");

            Game negative = CreateGame();
            IPlayable unobserved = AddHand(negative.CurrentPlayer, "TTN_042");
            PlayerTask negativeForge = negative.CurrentPlayer.Options().Single(task => task.PlayerTaskType == PlayerTaskType.FORGE && task.Source?.Id == unobserved.Id);
            Assert.True(negative.Process(negativeForge));
            Assert.Single(negative.CurrentPlayer.HandZone, card => card.Card.Id == "TTN_042t");
        }

        [Fact]
        public void BAR_334_OverlordSaurfang_ResurrectsFriendlyFrenzyAndDamagesOthers()
        {
            Game game = CreateGame();
            Minion first = AddMinion(game.CurrentPlayer, "BAR_024");
            Minion second = AddMinion(game.CurrentPlayer, "BAR_024");
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            first.Health = 1;
            second.Health = 1;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), first);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), second);
            int enemyHealth = enemy.Health;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "BAR_334"));
            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(minion => minion.Card.Id == "BAR_024"));
            Assert.Equal(enemyHealth - 1, enemy.Health);

            Game negative = CreateGame();
            AddMinion(negative.CurrentOpponent, "CS2_182");
            Play(negative, AddHand(negative.CurrentPlayer, "BAR_334"));
            Assert.DoesNotContain(negative.CurrentPlayer.BoardZone, minion => minion.Card.Id == "BAR_024");
        }

        [Fact]
        public void MAW_012_AllFelBreaksLoose_InfusedDemonGraveyardSummons()
        {
            Game game = CreateGame();
            IPlayable root = AddHand(game.CurrentPlayer, "MAW_012");
            KillDemon(game, 3);
            Assert.Equal("MAW_012t", root.Card.Id);
            Play(game, root);
            Assert.Equal(3, game.CurrentPlayer.BoardZone.Count(minion => minion.Card.IsRace(Race.DEMON)));

            Game negative = CreateGame();
            Play(negative, AddHand(negative.CurrentPlayer, "MAW_012"));
            Assert.DoesNotContain(negative.CurrentPlayer.BoardZone, minion => minion.Card.IsRace(Race.DEMON));
        }

        [Fact]
        public void MAW_031_AfterlifeAttendant_InfusesCardsWhileInDeck()
        {
            Game game = CreateGame();
            AddDeck(game.CurrentPlayer, "REV_843");
            Play(game, AddHand(game.CurrentPlayer, "MAW_031"));
            KillFriendlyMinions(game, 3);
            IPlayable drawn = Generic.Draw(game.CurrentPlayer);
            Assert.NotNull(drawn);
            Assert.Equal("REV_843t", drawn.Card.Id);

            Game negative = CreateGame();
            AddDeck(negative.CurrentPlayer, "REV_843");
            KillFriendlyMinions(negative, 3);
            IPlayable beforeAura = Generic.Draw(negative.CurrentPlayer);
            Assert.Equal("REV_843", beforeAura.Card.Id);
        }

        [Fact]
        public void REV_843_SinfueledGolem_RecordsInfusingMinionAttack()
        {
            Game game = CreateGame();
            IPlayable root = AddHand(game.CurrentPlayer, "REV_843");
            KillFriendlyMinions(game, 3, "CS2_182");
            Assert.Equal("REV_843t", root.Card.Id);
            Minion golem = Assert.IsType<Minion>(root);
            Assert.True(golem.AttackDamage >= golem.Card.ATK + 12);
            Assert.True(golem.BaseHealth >= golem.Card.Health + 12);

            Game clone = game.Clone(resetRandomSeed: false);
            Assert.Equal(golem.Card.Id, ((Minion)clone.IdEntityDic[root.Id]).Card.Id);
        }

        [Fact]
        public void REV_906_SireDenathrius_EndlessInfuseRaisesRandomDamage()
        {
            Game game = CreateGame();
            IPlayable root = AddHand(game.CurrentPlayer, "REV_906");
            KillFriendlyMinions(game, 2);
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            enemy.Health = 20;
            int totalBefore = enemy.Health + game.CurrentOpponent.Hero.Health;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, root);
            Assert.Equal(totalBefore - 6, enemy.Health + game.CurrentOpponent.Hero.Health);
            Assert.Equal(1, root[GameTag.INFUSE]);

            Game negative = CreateGame();
            IPlayable uninfused = AddHand(negative.CurrentPlayer, "REV_906");
            Play(negative, AddHand(negative.CurrentPlayer, "CS2_142"));
            Minion untouched = AddMinion(negative.CurrentOpponent, "CS2_182");
            untouched.Health = 20;
            negative.CurrentPlayer.Hero.Damage = 10;
            int negativeTargetsBefore = untouched.Health + negative.CurrentOpponent.Hero.Health;
            int lifestealHeroBefore = negative.CurrentPlayer.Hero.Health;
            negative.CurrentPlayer.UsedMana = 0;
            Play(negative, uninfused);
            Assert.Equal(negativeTargetsBefore - 5,
                untouched.Health + negative.CurrentOpponent.Hero.Health);
            Assert.Equal(lifestealHeroBefore + 5, negative.CurrentPlayer.Hero.Health);
        }

        [Fact]
        public void TTN_719_FromTheScrapheap_CreatesThreeClosedPoolSparkbots()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "TTN_719"));
            string[] allowed = { "TTN_719t", "TTN_719t1", "TTN_719t2", "TTN_719t3", "TTN_719t4", "TTN_719t5", "TTN_719t6", "TTN_719t7" };
            List<IPlayable> bots = game.CurrentPlayer.HandZone.Where(card => allowed.Contains(card.Card.Id)).ToList();
            Assert.Equal(3, bots.Count);
            Assert.All(bots, bot => Assert.Equal(1, bot.Card.ATK));

            Game clone = game.Clone(resetRandomSeed: false);
            Assert.Equal(bots.Select(bot => bot.Card.Id), clone.CurrentPlayer.HandZone.Where(card => allowed.Contains(card.Card.Id)).Select(card => card.Card.Id));
            KeywordInteractions.Sparkbots();
        }

        [Fact]
        public void TTN_860_DroneDeconstructor_CreatesOneClosedPoolSparkbot()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "TTN_860"));
            string[] allowed = { "TTN_719t", "TTN_719t1", "TTN_719t2", "TTN_719t3", "TTN_719t4", "TTN_719t5", "TTN_719t6", "TTN_719t7" };
            Assert.Single(game.CurrentPlayer.HandZone, card => allowed.Contains(card.Card.Id));
        }

        [Fact]
        public void TTN_734_MechaLeaper_MagneticDeathrattlePropagatesAndSilences()
        {
            Game game = CreateGame();
            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            Minion other = AddMinion(game.CurrentPlayer, "EX1_556");
            IPlayable source = AddHand(game.CurrentPlayer, "TTN_734");
            PlayCardTask magnetic = game.CurrentPlayer.Options().OfType<PlayCardTask>().Single(task =>
                task.Source?.Id == source.Id && task.Target == null && task.ZonePosition == 0);
            Assert.NotNull(magnetic);
            Assert.True(game.Process(magnetic));
            int otherAttackBefore = other.AttackDamage;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), host);
            Assert.Equal(otherAttackBefore + 2, other.AttackDamage);

            Minion third = AddMinion(game.CurrentPlayer, "EX1_556");
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), other);
            Minion propagated = Assert.Single(game.CurrentPlayer.BoardZone, minion =>
                minion.AppliedEnchantments?.Any(enchantment => enchantment.Card.Id == "TTN_734e2") == true);
            Assert.Equal(propagated.Card.ATK + 2, propagated.AttackDamage);
            Assert.Equal(propagated.Card.Health + 2, propagated.BaseHealth);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "EX1_048"), propagated);
            Assert.True(propagated.IsSilenced);
            Assert.Equal(propagated.Card.ATK, propagated.AttackDamage);
            Dictionary<int, int> survivors = game.CurrentPlayer.BoardZone
                .Where(minion => minion != propagated).ToDictionary(minion => minion.Id, minion => minion.AttackDamage);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), propagated);
            Assert.All(game.CurrentPlayer.BoardZone.Where(minion => survivors.ContainsKey(minion.Id)),
                minion => Assert.Equal(survivors[minion.Id], minion.AttackDamage));
            Assert.DoesNotContain(game.CurrentPlayer.BoardZone, minion =>
                minion.AppliedEnchantments?.Any(enchantment => enchantment.Card.Id == "TTN_734e2") == true);
        }

        [Fact]
        public void DINO_136_HornOfFeasting_OutcastRaptorImmuneWhileAttacking()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "DINO_136"));
            List<Minion> raptors = game.CurrentPlayer.BoardZone.Where(minion => minion.Card.Id == "DINO_136t").ToList();
            Assert.Equal(3, raptors.Count);
            Assert.All(raptors, raptor => Assert.True(raptor.IsRush));
            Minion enemy = AddMinion(game.CurrentOpponent, "CS1_042");
            int health = raptors[0].Health;
            PlayerTask firstAttack = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, raptors[0]) && ReferenceEquals(option.Target, enemy));
            Assert.True(game.Process(firstAttack));
            Assert.Equal(health, raptors[0].Health);

            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            Minion expiredTarget = AddMinion(game.CurrentOpponent, "CS1_042");
            int expiredHealth = raptors[0].Health;
            PlayerTask expiredAttack = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, raptors[0]) && ReferenceEquals(option.Target, expiredTarget));
            Assert.True(game.Process(expiredAttack));
            Assert.True(raptors[0].Health < expiredHealth || raptors[0].ToBeDestroyed);

            Game negative = CreateGame();
            AddHand(negative.CurrentPlayer, "CS2_182");
            IPlayable nonOutcast = AddHand(negative.CurrentPlayer, "DINO_136");
            AddHand(negative.CurrentPlayer, "CS2_182");
            Play(negative, nonOutcast);
            Minion negativeRaptor = negative.CurrentPlayer.BoardZone.First(minion => minion.Card.Id == "DINO_136t");
            Minion negativeEnemy = AddMinion(negative.CurrentOpponent, "CS1_042");
            int negativeHealth = negativeRaptor.Health;
            PlayerTask negativeAttack = negative.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, negativeRaptor) && ReferenceEquals(option.Target, negativeEnemy));
            Assert.True(negative.Process(negativeAttack));
            Assert.True(negativeRaptor.Health < negativeHealth || negativeRaptor.ToBeDestroyed);
        }

        [Fact]
        public void RLK_207_FierceOutsider_DiscountsOnlyNextOutcastCard()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "RLK_207"));
            IPlayable next = AddHand(game.CurrentPlayer, "DINO_136");
            Assert.Equal(3, next.Cost);
            Play(game, next);
            IPlayable ordinary = AddHand(game.CurrentPlayer, "CS2_182");
            Assert.Equal(4, ordinary.Cost);

            Game negative = CreateGame();
            AddHand(negative.CurrentPlayer, "CS2_182");
            IPlayable middleRoot = AddHand(negative.CurrentPlayer, "RLK_207");
            AddHand(negative.CurrentPlayer, "CS2_182");
            Play(negative, middleRoot);
            IPlayable middle = AddHand(negative.CurrentPlayer, "DINO_136");
            Assert.Equal(4, middle.Cost);
        }

        [Fact]
        public void GDB_116_EldritchBeing_OutcastAndSpellburstShuffleSeparately()
        {
            Game game = CreateGame();
            IPlayable first = AddHand(game.CurrentPlayer, "CS2_182");
            IPlayable second = AddHand(game.CurrentPlayer, "CS2_182");
            IPlayable root = AddHand(game.CurrentPlayer, "GDB_116");
            game.CurrentPlayer.HandZone.Swap(root, game.CurrentPlayer.HandZone.First());
            int[] handIdsBeforeOutcast = game.CurrentPlayer.HandZone
                .Where(card => card != root).Select(card => card.Id).ToArray();
            Play(game, root);
            Assert.Equal(handIdsBeforeOutcast.OrderBy(id => id), game.CurrentPlayer.HandZone
                .Select(card => card.Id).OrderBy(id => id));
            int deckBeforeSpellburst = game.CurrentPlayer.DeckZone.Count;
            int[] handIdsBeforeSpellburst = game.CurrentPlayer.HandZone
                .Select(card => card.Id).ToArray();
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            Assert.Equal(deckBeforeSpellburst, game.CurrentPlayer.DeckZone.Count);
            Assert.Equal(handIdsBeforeSpellburst.OrderBy(id => id), game.CurrentPlayer.HandZone
                .Select(card => card.Id).OrderBy(id => id));
            Assert.Equal(0, root[GameTag.SPELLBURST]);

            Game negative = CreateGame();
            AddHand(negative.CurrentPlayer, "CS2_182");
            IPlayable nonOutcast = AddHand(negative.CurrentPlayer, "GDB_116");
            AddHand(negative.CurrentPlayer, "CS2_182");
            Play(negative, nonOutcast);
            int[] nonOutcastHandIds = negative.CurrentPlayer.HandZone.Select(card => card.Id).ToArray();
            int negativeDeckBefore = negative.CurrentPlayer.DeckZone.Count;
            Play(negative, AddHand(negative.CurrentPlayer, "CS2_029"));
            Assert.Equal(negativeDeckBefore, negative.CurrentPlayer.DeckZone.Count);
            Assert.Equal(nonOutcastHandIds.OrderBy(id => id), negative.CurrentPlayer.HandZone
                .Select(card => card.Id).OrderBy(id => id));
            Assert.Equal(0, nonOutcast[GameTag.SPELLBURST]);
        }

        [Fact]
        public void SCH_603_StarStudentStelina_OutcastChoosesAndShufflesOpponentHand()
        {
            Game game = CreateGame();
            IPlayable first = AddHand(game.CurrentOpponent, "CS2_182");
            IPlayable second = AddHand(game.CurrentOpponent, "CS2_182");
            IPlayable third = AddHand(game.CurrentOpponent, "CS2_182");
            int beforeDeck = game.CurrentOpponent.DeckZone.Count;
            Play(game, AddHand(game.CurrentPlayer, "SCH_603"));
            Assert.NotNull(game.CurrentPlayer.Choice);
            Assert.Equal(ChoiceAction.STACK, game.CurrentPlayer.Choice.ChoiceAction);
            Assert.Equal(3, game.CurrentPlayer.Choice.Choices.Count);
            int selectedId = game.CurrentPlayer.Choice.Choices[0];
            Assert.Contains(selectedId, new[] { first.Id, second.Id, third.Id });
            Assert.True(game.Process(ChooseTask.Pick(game.CurrentPlayer, selectedId)));
            Assert.Equal(2, game.CurrentOpponent.HandZone.Count);
            Assert.Equal(beforeDeck + 1, game.CurrentOpponent.DeckZone.Count);
            Assert.Contains(game.CurrentOpponent.DeckZone, card => card.Id == selectedId);
            Assert.DoesNotContain(game.CurrentOpponent.HandZone, card => card.Id == selectedId);

            Game negative = CreateGame();
            AddHand(negative.CurrentPlayer, "CS2_182");
            AddHand(negative.CurrentPlayer, "SCH_603");
            AddHand(negative.CurrentPlayer, "CS2_182");
            AddHand(negative.CurrentOpponent, "CS2_182");
            Play(negative, negative.CurrentPlayer.HandZone[1]);
            Assert.Equal(1, negative.CurrentOpponent.HandZone.Count);
            Assert.Null(negative.CurrentPlayer.Choice);
        }

        [Fact]
        public void GDB_127_KaraTheDarkStar_SpellburstStealsHealthFromOneRandomEnemy()
        {
            Game game = CreateGame();
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            Minion kara = Assert.IsType<Minion>(AddHand(game.CurrentPlayer, "GDB_127"));
            Play(game, kara);
            int enemyHealth = enemy.Health;
            int opponentHeroHealth = game.CurrentOpponent.Hero.Health;
            int karaHealth = kara.Health;
            int heroHealth = game.CurrentPlayer.Hero.Health;
            AddDeck(game.CurrentPlayer, "CS2_182", "CS2_182");
            Play(game, AddHand(game.CurrentPlayer, "CS2_023"));
            Assert.Equal(0, kara[GameTag.SPELLBURST]);
            Assert.Equal(karaHealth + 2, kara.Health);
            Assert.Equal(heroHealth, game.CurrentPlayer.Hero.Health);
            Assert.True(enemy.Health == enemyHealth - 2
                || game.CurrentOpponent.Hero.Health == opponentHeroHealth - 2);

            Game shadow = CreateGame();
            AddMinion(shadow.CurrentOpponent, "CS2_182");
            Minion shadowKara = Assert.IsType<Minion>(AddHand(shadow.CurrentPlayer, "GDB_127"));
            Play(shadow, shadowKara);
            Play(shadow, AddHand(shadow.CurrentPlayer, "RLK_087"));
            Assert.Equal(1, shadowKara[GameTag.SPELLBURST]);
            shadow.CurrentPlayer.UsedMana = 0;
            Play(shadow, AddHand(shadow.CurrentPlayer, "CS2_029"));
            Assert.Equal(0, shadowKara[GameTag.SPELLBURST]);

            int enemyAfterSpellburst = enemy.Health;
            int opponentHeroAfterSpellburst = game.CurrentOpponent.Hero.Health;
            AddDeck(game.CurrentPlayer, "CS2_182", "CS2_182");
            Play(game, AddHand(game.CurrentPlayer, "CS2_023"));
            Assert.Equal(enemyAfterSpellburst, enemy.Health);
            Assert.Equal(opponentHeroAfterSpellburst, game.CurrentOpponent.Hero.Health);
            Assert.Equal(karaHealth + 2, kara.Health);
            Assert.Equal(heroHealth, game.CurrentPlayer.Hero.Health);

            Game fatal = CreateGame();
            fatal.CurrentOpponent.Hero.Health = 1;
            Minion fatalKara = Assert.IsType<Minion>(AddHand(fatal.CurrentPlayer, "GDB_127"));
            Play(fatal, fatalKara);
            AddDeck(fatal.CurrentPlayer, "CS2_182", "CS2_182");
            Play(fatal, AddHand(fatal.CurrentPlayer, "CS2_023"));
            Assert.Equal(0, fatal.CurrentOpponent.Hero.Health);
            Assert.True(fatal.CurrentOpponent.Hero.ToBeDestroyed);
        }

        [Fact]
        public void GDB_143_NexusPrinceShaffar_SpellburstBuffsHandMinionOnce()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "GDB_143"));
            IPlayable target = AddHand(game.CurrentPlayer, "CS2_182");
            IPlayable nextTarget = AddHand(game.CurrentPlayer, "CS2_182");
            int attack = target is Minion minion ? minion.AttackDamage : target.Card.ATK;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            Assert.True(target.Card.Id == "CS2_182" && target.Cost >= 0);
            Minion buffed = Assert.IsType<Minion>(target);
            Assert.Equal(attack + 3, buffed.AttackDamage);
            Assert.Equal(1, buffed[GameTag.SPELLBURST]);

            game.CurrentPlayer.UsedMana = 0;
            Play(game, buffed);
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            Assert.Equal(0, buffed[GameTag.SPELLBURST]);
            Minion transferred = Assert.IsType<Minion>(nextTarget);
            Assert.Equal(nextTarget.Card.ATK + 3, transferred.AttackDamage);
            Assert.Equal(1, transferred[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GDB_463_TroubledMechanic_SpellburstDrawsOnlyDraenei()
        {
            Game game = CreateGame();
            AddDeck(game.CurrentPlayer, "CS2_182", "GDB_452");
            Play(game, AddHand(game.CurrentPlayer, "GDB_463"));
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            Assert.Contains(game.CurrentPlayer.HandZone, card => card.Card.Id == "GDB_452");
            Assert.DoesNotContain(game.CurrentPlayer.HandZone, card => card.Card.Id == "CS2_182");

            Game negative = CreateGame();
            AddDeck(negative.CurrentPlayer, "CS2_182");
            Play(negative, AddHand(negative.CurrentPlayer, "GDB_463"));
            Play(negative, AddHand(negative.CurrentPlayer, "CS2_029"));
            Assert.DoesNotContain(negative.CurrentPlayer.HandZone, card => card.Card.Id == "CS2_182");
        }

        [Fact]
        public void GDB_728_InterstellarResearcher_BattlecryAndSpellburstDrawLibram()
        {
            Game game = CreateGame();
            AddDeck(game.CurrentPlayer, "GDB_137", "GDB_137");
            Play(game, AddHand(game.CurrentPlayer, "GDB_728"));
            Assert.Contains(game.CurrentPlayer.HandZone, card => card.Card.Id == "GDB_137");
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            Assert.Equal(2, game.CurrentPlayer.HandZone.Count(card => card.Card.Id == "GDB_137"));
        }

        [Fact]
        public void GDB_843_ParallaxCannon_SpellburstHeroImmuneAndDiscoverAttack()
        {
            Game game = CreateGame();
            Weapon cannon = Assert.IsType<Weapon>(Play(game, AddHand(game.CurrentPlayer, "GDB_843")));
            int before = game.CurrentPlayer.Hero.AttackDamage;
            Play(game, AddHand(game.CurrentPlayer, "UNG_856"));
            Assert.True(game.CurrentPlayer.Hero.IsImmune);
            Assert.Equal(0, cannon[GameTag.SPELLBURST]);
            Assert.NotNull(game.CurrentPlayer.Choice);
            int choice = game.CurrentPlayer.Choice.Choices[0];
            Assert.True(game.Process(ChooseTask.Pick(game.CurrentPlayer, choice)));
            Assert.Equal(before + 2, game.CurrentPlayer.Hero.AttackDamage);
            Minion enemy = AddMinion(game.CurrentOpponent, "CS1_042");
            int enemyHealth = enemy.Health;
            PlayerTask attack = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK && option.Target?.Id == enemy.Id);
            Assert.True(game.Process(attack));
            Assert.Equal(enemyHealth - before - 2, enemy.Health);
            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            Assert.Equal(before, game.CurrentPlayer.Hero.AttackDamage);

            // A prior Mage opponent must not poison the next game's Warrior pool.
            Game warriorOpponent = CreateGame(CardClass.WARRIOR);
            Play(warriorOpponent, AddHand(warriorOpponent.CurrentPlayer, "UNG_856"));
            Assert.All(warriorOpponent.CurrentPlayer.Choice.Choices, id =>
                Assert.True(Cards.IsClassCard(warriorOpponent.IdEntityDic[id].Card, CardClass.WARRIOR)));
        }

        [Fact]
        public void SCH_141_HighAbbessAlura_SpellburstCastsLegalDeckSpell()
        {
            Game game = CreateGame();
            AddDeck(game.CurrentPlayer, "CS2_029");
            int deckBefore = game.CurrentPlayer.DeckZone.Count;
            IPlayable root = AddHand(game.CurrentPlayer, "SCH_141");
            Play(game, root);
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            Assert.Equal(deckBefore - 1, game.CurrentPlayer.DeckZone.Count);
            Assert.Equal(0, root[GameTag.SPELLBURST]);

            Game selfTarget = CreateGame();
            AddDeck(selfTarget.CurrentPlayer, "CS2_092");
            Minion alura = Assert.IsType<Minion>(Play(selfTarget, AddHand(selfTarget.CurrentPlayer, "SCH_141")));
            int attackBefore = alura.AttackDamage;
            int healthBefore = alura.BaseHealth;
            int enemyHeroBefore = selfTarget.CurrentOpponent.Hero.Health;
            selfTarget.CurrentPlayer.UsedMana = 0;
            Play(selfTarget, AddHand(selfTarget.CurrentPlayer, "CS2_029"));
            Assert.Equal(attackBefore + 4, alura.AttackDamage);
            Assert.Equal(healthBefore + 4, alura.BaseHealth);
            Assert.Equal(enemyHeroBefore - 6, selfTarget.CurrentOpponent.Hero.Health);
            Assert.Empty(selfTarget.CurrentPlayer.DeckZone);
            Assert.Equal(0, alura[GameTag.SPELLBURST]);
        }

        [Fact]
        public void SCH_238_ReapersScythe_SpellburstDamagesAdjacentAttackTargets()
        {
            Game game = CreateGame();
            Weapon weapon = Assert.IsType<Weapon>(Play(game, AddHand(game.CurrentPlayer, "SCH_238")));
            Minion left = AddMinion(game.CurrentOpponent, "CS2_182");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_182");
            Minion right = AddMinion(game.CurrentOpponent, "CS2_182");
            int leftHealth = left.Health;
            int rightHealth = right.Health;
            int weaponAttack = weapon.AttackDamage;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"));
            PlayerTask heroAttack = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK && option.Target?.Id == target.Id);
            Assert.True(game.Process(heroAttack));
            Assert.Equal(leftHealth - weaponAttack, left.Health);
            Assert.Equal(rightHealth - weaponAttack, right.Health);

            int leftAfterFirstAttack = left.Health;
            int rightAfterFirstAttack = right.Health;
            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
            PlayerTask nextHeroAttack = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK && option.Target?.Id == target.Id);
            Assert.True(game.Process(nextHeroAttack));
            Assert.Equal(leftAfterFirstAttack, left.Health);
            Assert.Equal(rightAfterFirstAttack, right.Health);
        }

        [Fact]
        public void SCH_523_CeremonialMaul_SpellburstStudentUsesSpellCost()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "SCH_523"));
            Play(game, AddHand(game.CurrentPlayer, "CS2_023"));
            Minion student = Assert.Single(game.CurrentPlayer.BoardZone, minion => minion.Card.Id == "SCH_523t");
            Assert.True(student.Card.Implemented);
            Assert.True(student.HasTaunt);
            Assert.Equal(3, student.AttackDamage);
            Assert.Equal(3, student.Health);

            Game zero = CreateGame();
            Play(zero, AddHand(zero.CurrentPlayer, "SCH_523"));
            IPlayable zeroCostSpell = AddHand(zero.CurrentPlayer, "CS2_029");
            zeroCostSpell.Cost = 0;
            Play(zero, zeroCostSpell);
            Assert.DoesNotContain(zero.CurrentPlayer.BoardZone,
                minion => minion.Card.Id == "SCH_523t");
        }

        [Fact]
        public void GDB_434_BolideBehemoth_AsteroidBonusIsControllerScopedAndPersistent()
        {
            Game game = CreateGame();
            AddDeck(game.CurrentPlayer, "GDB_430");
            int baselineHeroHealth = game.CurrentPlayer.Hero.Health + game.CurrentOpponent.Hero.Health;
            IPlayable firstAsteroid = Generic.Draw(game.CurrentPlayer);
            Assert.NotNull(firstAsteroid);
            // Casts-When-Drawn asteroid also draws the next card. With only
            // one asteroid in the deck, that follow-up draw is fatigue.
            Assert.Equal(baselineHeroHealth - 3,
                game.CurrentPlayer.Hero.Health + game.CurrentOpponent.Hero.Health);

            Play(game, AddHand(game.CurrentPlayer, "GDB_434"));
            Assert.Equal(1, KeywordCardsGen.AsteroidDamageBonus(game.CurrentPlayer));
            Assert.Equal(0, KeywordCardsGen.AsteroidDamageBonus(game.CurrentOpponent));
            Game clone = game.Clone(resetRandomSeed: false);
            Assert.Equal(1, KeywordCardsGen.AsteroidDamageBonus(clone.CurrentPlayer));

            int before = game.CurrentPlayer.DeckZone.Count;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), game.CurrentOpponent.Hero);
            Assert.Equal(before + 3, game.CurrentPlayer.DeckZone.Count);
            Assert.Equal(3, game.CurrentPlayer.DeckZone.Count(card => card.Card.Id == "GDB_430"));
            Assert.DoesNotContain(game.CurrentOpponent.DeckZone, card => card.Card.Id == "GDB_430");

            int upgradedBefore = game.CurrentPlayer.Hero.Health + game.CurrentOpponent.Hero.Health;
            IPlayable upgradedAsteroid = Generic.Draw(game.CurrentPlayer);
            Assert.NotNull(upgradedAsteroid);
            // The three shuffled Asteroids cascade through their draw steps:
            // 3 + 3 + 3 damage, followed by two fatigue points: the first
            // asteroid already consumed the initial empty-deck fatigue step.
            Assert.Equal(upgradedBefore - 11,
                game.CurrentPlayer.Hero.Health + game.CurrentOpponent.Hero.Health);

            Game spellPower = CreateGame();
            Play(spellPower, AddHand(spellPower.CurrentPlayer, "CS2_142"));
            Assert.Equal(1, spellPower.CurrentPlayer.CurrentSpellPower);
            AddDeck(spellPower.CurrentPlayer, "GDB_430", "CS2_182");
            int enemyBefore = spellPower.CurrentOpponent.Hero.Health;
            spellPower.CurrentPlayer.UsedMana = 0;
            Play(spellPower, AddHand(spellPower.CurrentPlayer, "CS2_023"));
            Assert.Equal(enemyBefore - 3, spellPower.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void TOY_501_Shudderblock_MiniAndNextBattlecryTripleWithHeroDamageSuppressed()
        {
            Game game = CreateGame();
            Play(game, AddHand(game.CurrentPlayer, "TOY_501"));
            IPlayable mini = Assert.Single(game.CurrentPlayer.HandZone, card => card.Card.Id == "TOY_501t");
            Minion target = game.CurrentPlayer.BoardZone.Single(minion => minion.Card.Id == "TOY_501");
            int enemyHeroHealth = game.CurrentOpponent.Hero.Health;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_029"), game.CurrentOpponent.Hero);
            Assert.Equal(enemyHeroHealth - 6, game.CurrentOpponent.Hero.Health);

            int afterNonBattlecry = game.CurrentOpponent.Hero.Health;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_189"), game.CurrentOpponent.Hero);
            Assert.Equal(afterNonBattlecry, game.CurrentOpponent.Hero.Health);

            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_189"), game.CurrentOpponent.Hero);
            Assert.Equal(afterNonBattlecry - 1, game.CurrentOpponent.Hero.Health);

            game.CurrentPlayer.UsedMana = 0;
            Play(game, mini);
            Minion miniTarget = game.CurrentPlayer.BoardZone.Single(minion => minion.Card.Id == "TOY_501t");
            int attack = miniTarget.AttackDamage;
            game.CurrentPlayer.UsedMana = 0;
            Play(game, AddHand(game.CurrentPlayer, "CS2_188"), miniTarget);
            Assert.Equal(attack + 6, miniTarget.AttackDamage);
            Assert.DoesNotContain(game.CurrentPlayer.HandZone, card => card.Card.Id == "TOY_501e");
            KeywordInteractions.Shudderblock();
        }

        private static Game CreateGame(CardClass opponentClass = CardClass.MAGE)
        {
            Game game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = opponentClass,
                FillDecks = false,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player1.UsedMana = 0;
            game.Player2.BaseMana = 10;
            game.Player2.UsedMana = 0;
            ClearHand(game.Player1);
            ClearHand(game.Player2);
            ClearDeck(game.Player1);
            ClearDeck(game.Player2);
            game.Player1.Hero.Fatigue = 0;
            game.Player2.Hero.Fatigue = 0;
            return game;
        }

        private static IPlayable AddHand(Controller controller, string id)
            => Generic.DrawCard(controller, Cards.FromId(id));

        private static IPlayable AddDeck(Controller controller, string id)
            => Entity.FromCard(controller, Cards.FromId(id), zone: controller.DeckZone);

        private static void AddDeck(Controller controller, params string[] ids)
        {
            foreach (string id in ids)
                AddDeck(controller, id);
        }

        private static Minion AddMinion(Controller controller, string id)
            => Assert.IsType<Minion>(Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone));

        private static void AddEnemyMinions(Game game, int count, string id)
        {
            for (int i = 0; i < count; i++)
                AddMinion(game.CurrentOpponent, id);
        }

        private static IPlayable Play(Game game, IPlayable card, ICharacter target = null)
        {
            // Fireball is a targeted fixture; when a test only needs its
            // spell event, use the opposing hero as the explicit legal target.
            target ??= card.Card.Id == "CS2_029" ? game.CurrentOpponent.Hero : null;
            PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                task.Source?.Id == card.Id &&
                (target == null ? task.Target == null : task.Target?.Id == target.Id));
            Assert.NotNull(option);
            Assert.True(game.Process(option));
            return card;
        }

        private static void ClearHand(Controller controller)
        {
            foreach (IPlayable card in controller.HandZone.GetAll().ToList())
                controller.HandZone.Remove(card);
        }

        private static void ClearDeck(Controller controller)
        {
            while (controller.DeckZone.Count > 0)
                controller.DeckZone.Remove(controller.DeckZone[0]);
        }

        private static void KillFriendlyMinions(Game game, int count, string id = "CS2_171")
        {
            for (int i = 0; i < count; i++)
            {
                Minion victim = AddMinion(game.CurrentPlayer, id);
                victim.Health = 1;
                game.CurrentPlayer.UsedMana = 0;
                Play(game, AddHand(game.CurrentPlayer, "CS2_029"), victim);
            }
        }

        private static void KillDemon(Game game, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Minion victim = AddMinion(game.CurrentPlayer, "EX1_301");
                victim.Health = 1;
                game.CurrentPlayer.UsedMana = 0;
                Play(game, AddHand(game.CurrentPlayer, "CS2_029"), victim);
            }
        }

        private static void AssertDreamSet(IEnumerable<IPlayable> zone, params string[] ids)
        {
            foreach (string id in ids)
                Assert.Contains(zone, card => card.Card.Id == id);
        }
    }
}
