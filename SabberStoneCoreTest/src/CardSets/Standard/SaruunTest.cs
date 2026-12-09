// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class SaruunTest
    {
        private static int[] BonusEffects(Minion minion)
        {
            var effects = new List<int>();
            if (minion.HasDivineShield) effects.Add(0);
            if (minion.HasTaunt) effects.Add(1);
            if (minion.IsRush) effects.Add(2);
            if (minion.HasWindfury) effects.Add(3);
            if (minion.CantBeTargetedBySpells) effects.Add(4);
            if (minion.Poisonous) effects.Add(5);
            if (minion.HasLifeSteal) effects.Add(6);
            if (minion[GameTag.REBORN] > 0) effects.Add(7);
            return effects.ToArray();
        }

        [Fact]
        public void Saruun_GivesFireSpellDamageOnlyToElementalsInDeck()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Elemental, MinionPlayFixture.Yeti).ToArray();
            IPlayable elemental = deck[0];
            IPlayable ordinary = deck[1];

            FixtureGameBuilder.PlayMinion(game, "GDB_304");

            Assert.Single(elemental.AppliedEnchantments, e => e.Card.Id == "GDB_304e");
            Assert.Equal(0, ordinary[GameTag.SPELLPOWER]);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            CardPlayTestHelper.Play(game, elemental);
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Assert.Equal(1, game.Player2.Hero.Damage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            Assert.Equal(8, game.Player2.Hero.Damage);
        }

        [Fact]
        public void FarseerNobundo_DeathrattleOpensTheGalaxysLens()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion farseer = FixtureGameBuilder.PlayMinion(game, "GDB_447");

            FixtureGameBuilder.Kill(game, farseer);

            Location lens = Assert.Single(game.Player1.BoardZone.OfType<Location>());
            Assert.Equal("GDB_136t", lens.Card.Id);
            Assert.Equal(2, lens.Durability);
            Assert.True(lens.Untouchable);
            Assert.Equal(1, lens[GameTag.SPELLBURST]);
        }

        [Fact]
        public void GalaxysLens_AbsorbsSpellAndClonedLocationCastsItAtChosenTarget()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion farseer = FixtureGameBuilder.PlayMinion(game, "GDB_447");
            FixtureGameBuilder.Kill(game, farseer);
            Location lens = Assert.Single(game.Player1.BoardZone.OfType<Location>());
            Assert.False(lens.CanActivate);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            Assert.Equal(6, game.Player2.Hero.Damage);
            Assert.Equal(0, lens[GameTag.SPELLBURST]);
            Assert.All(game.Player1.SetasideZone.OfType<Spell>(), spell =>
                Assert.Equal(0, spell[(GameTag)90620]));
            Assert.True(lens.CanActivate);
            Game clone = game.Clone(resetRandomSeed: false);
            Location clonedLens = Assert.Single(clone.Player1.BoardZone.OfType<Location>());
            var cast = clone.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                o.Source == clonedLens && o.Target == clone.Player2.Hero);
            Assert.True(clone.Process(cast));
            Assert.Equal(12, clone.Player2.Hero.Damage);
            Assert.Equal(6, game.Player2.Hero.Damage);
            Assert.Equal(1, clonedLens.Durability);
            Assert.Equal(2, lens.Durability);
            Assert.False(clonedLens.CanActivate);
        }

        [Fact]
        public void GalaxysLens_PreservesUpgradedIgniteForBothActivations()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1);
            CardPlayTestHelper.PlayFromHand(game, "SW_110", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            IPlayable upgraded = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "SW_110");
            CardPlayTestHelper.PassRound(game);
            Minion farseer = FixtureGameBuilder.PlayMinion(game, "GDB_447");
            FixtureGameBuilder.Kill(game, farseer);
            Location lens = Assert.Single(game.Player1.BoardZone.OfType<Location>());
            CardPlayTestHelper.Play(game, upgraded, game.Player2.Hero);
            Assert.Equal(5, game.Player2.Hero.Damage);
            var action = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                o.Source == lens && o.Target == game.Player2.Hero);
            Assert.True(game.Process(action));
            Assert.Equal(8, game.Player2.Hero.Damage);
            CardPlayTestHelper.PassRound(game);
            action = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                o.Source == lens && o.Target == game.Player2.Hero);
            Assert.True(game.Process(action));
            Assert.Equal(11, game.Player2.Hero.Damage);
            Assert.Contains(lens, game.Player1.GraveyardZone);
        }

        [Fact]
        public void Saruun_CopiedBuffAndSilenceWorkWithoutHistory()
        {
            Game game = new Game(new SabberStoneCore.Config.GameConfig
            {
                StartPlayer = 1, RandomSeed = 251952, FormatType = FormatType.FT_WILD,
                Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.PRIEST,
                Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
                FillDecks = false, Shuffle = false, History = false, Logging = false
            });
            game.StartGame();
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            game.Player1.BaseMana = game.Player2.BaseMana = 10;
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", MinionPlayFixture.Elemental);
            FixtureGameBuilder.PlayMinion(game, "GDB_304");
            CardPlayTestHelper.PassRound(game);
            IPlayable original = Assert.Single(game.Player1.HandZone, p => p.Card.Id == MinionPlayFixture.Elemental);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_003");
            IPlayable copy = Assert.Single(game.Player2.HandZone, p => p.Card.Id == MinionPlayFixture.Elemental);
            CardPlayTestHelper.Play(game, copy);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            Assert.Equal(7, game.Player1.Hero.Damage);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_203", (Minion)copy);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            Assert.Equal(13, game.Player1.Hero.Damage);
            Assert.Single(original.AppliedEnchantments, e => e.Card.Id == "GDB_304e");
        }

        [Fact]
        public void AceWayfinder_GivesTwoEffectsAndPassesThemToTheNextDraenei()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion ace = FixtureGameBuilder.PlayMinion(game, "GDB_450");

            Assert.Equal(2, BonusEffects(ace).Length);
            Minion next = FixtureGameBuilder.PlayMinion(game, "GDB_720");

            Assert.Equal(BonusEffects(ace), BonusEffects(next));
        }

        [Fact]
        public void AceWayfinder_PendingEffectsSurviveClone()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion ace = FixtureGameBuilder.PlayMinion(game, "GDB_450");
            Game clone = game.Clone(resetRandomSeed: false);

            Minion originalNext = FixtureGameBuilder.PlayMinion(game, "GDB_720");
            Minion clonedNext = FixtureGameBuilder.PlayMinion(clone, "GDB_720");

            Assert.Equal(2, BonusEffects(ace).Length);
            Assert.Equal(BonusEffects(ace), BonusEffects(originalNext));
            Assert.Equal(BonusEffects(ace), BonusEffects(clonedNext));
        }

        [Fact]
        public void Askara_CopiesTheNextTwoDraenei()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            FixtureGameBuilder.PlayMinion(game, "GDB_455");
            FixtureGameBuilder.PlayMinion(game, "GDB_720");
            FixtureGameBuilder.PlayMinion(game, "GDB_720");

            Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "GDB_720"));
        }

        [Fact]
        public void Askara_PendingCopiesSurviveClone()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            FixtureGameBuilder.PlayMinion(game, "GDB_455");
            Game clone = game.Clone(resetRandomSeed: false);

            FixtureGameBuilder.PlayMinion(game, "GDB_720");
            FixtureGameBuilder.PlayMinion(game, "GDB_720");
            FixtureGameBuilder.PlayMinion(clone, "GDB_720");
            FixtureGameBuilder.PlayMinion(clone, "GDB_720");

            Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "GDB_720"));
            Assert.Equal(4, CardPlayTestHelper.Count(clone.Player1.BoardZone, "GDB_720"));
        }

        [Fact]
        public void BarrelRoll_DealsFiveToAnUndamagedCharacter_AndCostsOneWhileBuilding()
        {
            Game normal = C65Ship.NewGame();
            IPlayable fullPrice = CardPlayTestHelper.Hand(normal, "GDB_465");
            Assert.Equal(3, fullPrice.Cost);

            Game building = C65Ship.NewGame();
            C65Ship.Build(building, C65Ship.Capacitor);
            IPlayable discounted = CardPlayTestHelper.Hand(building, "GDB_465");
            Assert.Equal(1, discounted.Cost);
            CardPlayTestHelper.Play(building, discounted, building.Player2.Hero);

            Assert.Equal(5, building.Player2.Hero.Damage);
        }

        [Fact]
        public void AuchenaiDeathSpeaker_CopiesAMinionAfterItIsReborn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            FixtureGameBuilder.PlayMinion(game, "GDB_469");
            Minion reborn = CardPlayTestHelper.Board(game.Player1, "GDB_471t8");

            FixtureGameBuilder.Kill(game, reborn);

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "GDB_471t8"));
            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "GDB_469"));
            Minion copy = game.Player1.BoardZone.Last(m => m.Card.Id == "GDB_471t8");
            CardPlayTestHelper.PassRound(game);
            FixtureGameBuilder.Kill(game, copy);
            Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "GDB_471t8");
        }

        [Fact]
        public void VoroneiRecruiter_AtEndOfTurnGetsACrewmateWithOneBonusEffect()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            FixtureGameBuilder.PlayMinion(game, "GDB_471");

            CardPlayTestHelper.EndTurn(game);

            IPlayable generated = Assert.Single(game.Player1.HandZone,
                p => p.Card.Id.StartsWith("GDB_471t"));
            Minion crewmate = (Minion)generated;
            Assert.Equal(4, generated.Cost);
            Assert.Equal(4, crewmate.AttackDamage);
            Assert.Equal(4, crewmate.Health);
            Assert.Single(BonusEffects(crewmate));
        }

        [Fact]
        public void StarlightWanderer_BuffsTheNextDraeneiByTwoAndOne()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.PlayMinion(game, "GDB_720");
            Minion next = FixtureGameBuilder.PlayMinion(game, "GDB_720");

            Assert.Equal(next.Card.ATK + 2, next.AttackDamage);
            Assert.Equal(next.Card.Health + 1, next.Health);
        }

        [Fact]
        public void StarlightWanderer_PendingBuffSurvivesClone()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.PlayMinion(game, "GDB_720");
            Game clone = game.Clone(resetRandomSeed: false);

            Minion originalNext = FixtureGameBuilder.PlayMinion(game, "GDB_720");
            Minion clonedNext = FixtureGameBuilder.PlayMinion(clone, "GDB_720");

            Assert.Equal(originalNext.Card.ATK + 2, originalNext.AttackDamage);
            Assert.Equal(originalNext.Card.Health + 1, originalNext.Health);
            Assert.Equal(clonedNext.Card.ATK + 2, clonedNext.AttackDamage);
            Assert.Equal(clonedNext.Card.Health + 1, clonedNext.Health);
        }

        [Fact]
        public void CrimsonCommander_BattlecryAndDeathrattleBuffDraeneiInHand()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion first = (Minion)CardPlayTestHelper.Hand(game, "GDB_131");
            Minion commander = FixtureGameBuilder.PlayMinion(game, "GDB_722");

            Assert.Equal(first.Card.ATK + 2, first.AttackDamage);
            Assert.Equal(first.Card.Health + 1, first.Health);

            Minion second = (Minion)CardPlayTestHelper.Hand(game, "GDB_131");
            FixtureGameBuilder.Kill(game, commander);

            Assert.Equal(first.Card.ATK + 4, first.AttackDamage);
            Assert.Equal(first.Card.Health + 2, first.Health);
            Assert.Equal(second.Card.ATK + 2, second.AttackDamage);
            Assert.Equal(second.Card.Health + 1, second.Health);
        }

        [Fact]
        public void ExtraterrestrialEgg_SummonsAThreeFiveBeastThatAttacksTheLowestHealthEnemy()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion egg = CardPlayTestHelper.Board(game.Player1, "GDB_840");
            Minion low = CardPlayTestHelper.Board(game.Player2, "EX1_405");
            Minion high = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);

            FixtureGameBuilder.Kill(game, egg);

            Minion beast = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "GDB_840t");
            Assert.Equal(3, beast.AttackDamage);
            Assert.Equal(5, beast.Health);
            Assert.Equal(3, low.Damage);
            Assert.Equal(1, low.Health);
            Assert.Equal(5, high.Health);
        }

        [Fact]
        public void StrandedSpaceman_GivesTheNextDraeneiTwoHealthAndRush()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.PlayMinion(game, "GDB_861");
            Minion next = FixtureGameBuilder.PlayMinion(game, "GDB_720");

            Assert.Equal(next.Card.Health + 2, next.Health);
            Assert.True(next.IsRush);
        }

        [Fact]
        public void StrandedSpaceman_PendingBuffSurvivesClone()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.PlayMinion(game, "GDB_861");
            Game clone = game.Clone(resetRandomSeed: false);

            Minion originalNext = FixtureGameBuilder.PlayMinion(game, "GDB_720");
            Minion clonedNext = FixtureGameBuilder.PlayMinion(clone, "GDB_720");

            Assert.Equal(originalNext.Card.Health + 2, originalNext.Health);
            Assert.True(originalNext.IsRush);
            Assert.Equal(clonedNext.Card.Health + 2, clonedNext.Health);
            Assert.True(clonedNext.IsRush);
        }

        [Fact]
        public void EscapePod_DeathrattleBuffsBothAdjacentMinions()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion left = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
            Minion pod = CardPlayTestHelper.Board(game.Player1, "GDB_877");
            Minion right = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);

            FixtureGameBuilder.Kill(game, pod);

            Assert.Equal(left.Card.ATK + 1, left.AttackDamage);
            Assert.Equal(left.Card.Health + 1, left.Health);
            Assert.True(left.IsRush);
            Assert.Equal(right.Card.ATK + 1, right.AttackDamage);
            Assert.Equal(right.Card.Health + 1, right.Health);
            Assert.True(right.IsRush);
        }

        [Fact]
        public void Braingill_GivesAnotherMurlocADrawDeathrattle()
        {
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti);
            Minion otherMurloc = CardPlayTestHelper.Board(game.Player1, "EX1_506");
            FixtureGameBuilder.PlayMinion(game, "GDB_878");

            FixtureGameBuilder.Kill(game, otherMurloc);

            Assert.Single(game.Player1.HandZone, p => p.Card.Id == MinionPlayFixture.Yeti);
        }

        [Fact]
        public void PressurePoints_DealsThreeAndReducesComboCardsByOne()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion target = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
            IPlayable combo = CardPlayTestHelper.Hand(game, "EX1_124");

            CardPlayTestHelper.PlayFromHand(game, "GDB_881", target);

            Assert.Equal(3, target.Damage);
            Assert.Equal(combo.Card.Cost - 1, combo.Cost);
        }

        [Fact]
        public void ArthasGift_DiscoversTheFullTemporaryDeathKnightSpellPool()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GIFT_04"));

            string[] expected = { "RLK_015", "RLK_024", "RLK_057" };
            Assert.Equal(expected.OrderBy(id => id), CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id).OrderBy(id => id));

            IPlayable picked = CardPlayTestHelper.Pick(game);
            Assert.Equal(1, picked[GameTag.TEMPORARY]);
        }

        [Fact]
        public void HollowHound_DamagesTheAttackedMinionAndBothNeighborsWithLifesteal()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            game.Player1.Hero.Damage = 15;
            Minion left = CardPlayTestHelper.Board(game.Player2, "EX1_405");
            Minion middle = CardPlayTestHelper.Board(game.Player2, "EX1_405");
            Minion right = CardPlayTestHelper.Board(game.Player2, "EX1_405");
            Minion hound = FixtureGameBuilder.PlayMinion(game, "JAM_004");
            var healthAtHeal = new List<int[]>();
            game.TriggerManager.HealTrigger += _ => healthAtHeal.Add(new[] { left.Damage, middle.Damage, right.Damage });

            Assert.True(hound.IsRush);
            Assert.True(hound.HasLifeSteal);
            CardPlayTestHelper.Attack(game, hound, middle);

            Assert.Equal(3, left.Damage);
            Assert.Equal(3, middle.Damage);
            Assert.Equal(3, right.Damage);
            Assert.Equal(1, left.Health);
            Assert.Equal(1, middle.Health);
            Assert.Equal(1, right.Health);
            Assert.Equal(6, game.Player1.Hero.Damage);
            Assert.Equal(3, healthAtHeal.Count);
            Assert.All(healthAtHeal, damage => Assert.Equal(new[] { 3, 3, 3 }, damage));
        }
    }
}
