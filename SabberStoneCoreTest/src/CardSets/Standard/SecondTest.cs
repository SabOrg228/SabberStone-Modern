// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>second batch: auras, costs and secrets that need no new subsystem.</summary>
    public class SecondTest
    {
        private const string Voidwalker = "CS2_065";   // 1 mana Demon

        [Fact]
        public void TOY_028_StealthForOneTurnAndHeroAttackOnOwnTurnOnly()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            var minion = FixtureGameBuilder.PlayMinion(game, "TOY_028");
            Assert.True(minion.HasStealth);
            Assert.Equal(2, game.Player1.Hero.AttackDamage);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
            Assert.True(minion.HasStealth);
            CardPlayTestHelper.EndTurn(game);
            Assert.False(minion.HasStealth);
            Assert.Equal(2, game.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void TOY_028_HeroAttackLeavesWithTheMinion()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            var minion = FixtureGameBuilder.PlayMinion(game, "TOY_028");
            FixtureGameBuilder.Kill(game, minion);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void TTN_401_GrowsForEachOtherAutomatonSummonedThisGame()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            var first = FixtureGameBuilder.PlayMinion(game, "TTN_401");
            Assert.Equal((1, 2), (first.AttackDamage, first.Health));
            var second = FixtureGameBuilder.PlayMinion(game, "TTN_401");
            Assert.Equal((2, 3), (first.AttackDamage, first.Health));
            Assert.Equal((2, 3), (second.AttackDamage, second.Health));
            FixtureGameBuilder.Kill(game, second);
            Assert.Equal((2, 3), (first.AttackDamage, first.Health));
            var third = FixtureGameBuilder.PlayMinion(game, "TTN_401");
            Assert.Equal((3, 4), (first.AttackDamage, first.Health));
            Assert.Equal((3, 4), (third.AttackDamage, third.Health));
        }

        [Fact]
        public void TTN_401_CountIsPerPlayerAndCloneKeepsIt()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player2, "TTN_401");
            var mine = FixtureGameBuilder.PlayMinion(game, "TTN_401");
            Assert.Equal((1, 2), (mine.AttackDamage, mine.Health));
            var clone = game.Clone();
            var copy = clone.Player1.BoardZone[0];
            Assert.Equal((1, 2), (copy.AttackDamage, copy.Health));
            var second = (SabberStoneCore.Model.Entities.Minion)CardPlayTestHelper.Hand(clone, "TTN_401", clone.Player1);
            CardPlayTestHelper.Play(clone, second);
            Assert.Equal((2, 3), (clone.Player1.BoardZone[0].AttackDamage, clone.Player1.BoardZone[0].Health));
            Assert.Equal((1, 2), (mine.AttackDamage, mine.Health));
        }

        [Fact]
        public void BT_255_EveryThirdSpellEachTurnCostsOne()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "BT_255");
            game.Player1.UsedMana = 0;
            var spells = Enumerable.Range(0, 7).Select(_ => CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt)).ToList();
            Assert.All(spells.Take(2), s => Assert.Equal(2, s.Cost));
            CardPlayTestHelper.Play(game, spells[0], game.Player2.Hero);
            CardPlayTestHelper.Play(game, spells[1], game.Player2.Hero);
            Assert.Equal(1, spells[2].Cost);
            Assert.Equal(1, spells[6].Cost);
            CardPlayTestHelper.Play(game, spells[2], game.Player2.Hero);
            Assert.Equal(2, spells[3].Cost);
            CardPlayTestHelper.Play(game, spells[3], game.Player2.Hero);
            CardPlayTestHelper.Play(game, spells[4], game.Player2.Hero);
            Assert.Equal(1, spells[5].Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(2, spells[5].Cost);
        }

        [Fact]
        public void BT_255_StopsWhenSilenced()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            var kael = FixtureGameBuilder.PlayMinion(game, "BT_255");
            var spells = Enumerable.Range(0, 4).Select(_ => CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt)).ToList();
            CardPlayTestHelper.Play(game, spells[0], game.Player2.Hero);
            CardPlayTestHelper.Play(game, spells[1], game.Player2.Hero);
            Assert.Equal(1, spells[2].Cost);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", kael);
            Assert.Equal(2, spells[2].Cost);
        }

        [Fact]
        public void CORE_CATA_001_HeroImmuneAndNextDemonThisTurnCostsZero()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var first = CardPlayTestHelper.Hand(game, Voidwalker);
            var second = CardPlayTestHelper.Hand(game, Voidwalker);
            var other = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raider);
            var tichondrius = FixtureGameBuilder.PlayMinion(game, "CORE_CATA_001");
            Assert.True(game.Player1.Hero.IsImmune);
            Assert.Equal(0, first.Cost);
            Assert.Equal(1, other.Cost);
            CardPlayTestHelper.Play(game, other);
            Assert.Equal(0, first.Cost);
            CardPlayTestHelper.Play(game, first);
            Assert.Equal(1, second.Cost);
            game.Player1.UsedMana = 0;
            FixtureGameBuilder.Kill(game, tichondrius);
            Assert.False(game.Player1.Hero.IsImmune);
        }

        [Fact]
        public void CORE_CATA_001_UnusedDiscountEndsWithTheTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var demon = CardPlayTestHelper.Hand(game, Voidwalker);
            FixtureGameBuilder.PlayMinion(game, "CORE_CATA_001");
            Assert.Equal(0, demon.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(1, demon.Cost);
        }

        [Fact]
        public void END_024_DestroysHighestHealthEnemyMinionAtEnemyTurnEnd()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "END_024");
            var big = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var small = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);
            CardPlayTestHelper.EndTurn(game);
            Assert.Single(game.Player1.SecretZone);
            Assert.False(big.IsDead);
            CardPlayTestHelper.EndTurn(game);
            Assert.Empty(game.Player1.SecretZone);
            Assert.True(big.IsDead);
            Assert.False(small.IsDead);
        }

        [Fact]
        public void END_024_DoesNotFireAtOwnersTurnEnd()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "END_024");
            var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.EndTurn(game);
            Assert.Single(game.Player1.SecretZone);
            Assert.False(enemy.IsDead);
        }

        [Fact]
        public void END_024_PopsDivineShieldOnly()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "END_024");
            var shielded = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            shielded.HasDivineShield = true;
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.False(shielded.IsDead);
            Assert.False(shielded.HasDivineShield);
        }

        [Fact]
        public void REV_825_DrawsTwoWhenOpponentSpendsAllMana()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "REV_825");
            CardPlayTestHelper.EndTurn(game);
            game.Player2.BaseMana = 10;
            game.Player2.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Yeti);
            Assert.Single(game.Player1.SecretZone);
            Assert.Empty(game.Player1.HandZone);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Raptor);
            Assert.Equal(0, game.Player2.RemainingMana);
            Assert.Empty(game.Player1.SecretZone);
            Assert.Equal(2, game.Player1.HandZone.Count);
        }

        [Fact]
        public void REV_825_ZeroCostCardAtZeroManaDoesNotFire()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "REV_825");
            CardPlayTestHelper.EndTurn(game);
            game.Player2.UsedMana = game.Player2.BaseMana;
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Wisp);
            Assert.Single(game.Player1.SecretZone);
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(3, 3, 0)]
        [InlineData(8, 8, 0)]
        [InlineData(11, 8, 3)]
        public void CORE_WW_374_SpendsUpToEightCorpsesForMinionOfThatCost(int corpses, int cost, int left)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            game.Player1.GainCorpses(corpses);
            CardPlayTestHelper.PlayFromHand(game, "CORE_WW_374");
            Assert.Equal(left, game.Player1.Corpses);
            if (corpses == 0)
            {
                Assert.Empty(game.Player1.BoardZone);
                return;
            }
            if (cost == 8)
                RandomCostSummonAssertions.AssertRandomCostMinions(
                    game.Player1.BoardZone.ToArray(), expectedCount: 1, cost: 8, $"Corpse Explosion corpses={corpses}");
            else
            {
                Assert.Single(game.Player1.BoardZone);
                Assert.Equal(cost, game.Player1.BoardZone[0].Card.Cost);
            }
        }

        [Fact]
        public void WW_374_IsTheSameEffect()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            game.Player1.GainCorpses(4);
            CardPlayTestHelper.PlayFromHand(game, "WW_374");
            Assert.Equal(0, game.Player1.Corpses);
            Assert.Equal(4, game.Player1.BoardZone.Single().Card.Cost);
        }
        [Fact]
        public void WW_091_BattlecryGetsTwoBarrelsOfSludge()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            FixtureGameBuilder.PlayMinion(game, "WW_091");
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "WW_044t"));
        }

        [Fact]
        public void WW_091_FelSpellsCostTwoLessForOwnerOnlyAndStopWhenSilenced()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var fel = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.FelSpell);
            var other = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
            var enemyFel = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.FelSpell, game.Player2);
            var popgar = FixtureGameBuilder.PlayMinion(game, "WW_091");
            Assert.Equal(0, fel.Cost);
            Assert.Equal(2, other.Cost);
            Assert.Equal(2, enemyFel.Cost);
            Assert.All(game.Player1.HandZone.Where(p => p.Card.Id == "WW_044t"), barrel => Assert.Equal(1, barrel.Cost));
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", popgar);
            Assert.Equal(2, fel.Cost);
            Assert.True(game.Player1.HandZone.Where(p => p.Card.Id == "WW_044t").All(barrel => barrel.Cost == 3));
        }

        [Fact]
        public void WW_091_FelSpellsHaveLifesteal()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            FixtureGameBuilder.PlayMinion(game, "WW_091");
            game.Player1.UsedMana = 0;
            game.Player1.Hero.Damage = 10;
            CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var barrel = game.Player1.HandZone.First(p => p.Card.Id == "WW_044t");
            CardPlayTestHelper.Play(game, barrel);
            Assert.Equal(24, game.Player1.Hero.Health);
            // only Fel spells: a non-Fel spell of the owner does not heal
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
            Assert.Equal(24, game.Player1.Hero.Health);
        }

        [Fact]
        public void WW_044t_PlayedDealsFourToLowestHealthEnemy()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var big = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var small = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);
            CardPlayTestHelper.PlayFromHand(game, "WW_044t");
            Assert.True(small.IsDead);
            Assert.Equal(5, big.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.Equal(30, game.Player1.Hero.Health);
        }

        [Fact]
        public void WW_044t_DiscardedAlsoDealsFour()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);
            CardPlayTestHelper.Hand(game, "WW_044t");
            CardPlayTestHelper.PlayFromHand(game, "EX1_306"); // Succubus: discard a random card
            Assert.Empty(game.Player1.HandZone);
            Assert.True(target.IsDead);
        }

        [Fact]
        public void ETC_532_DiscoversCopiesOfOtherSpellsCastThisGame()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player1.Hero);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "ETC_532");
            var choices = CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id).OrderBy(id => id).ToArray();
            Assert.Equal(new[] { BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt }, choices);
            int before = game.Player1.HandZone.Count;
            CardPlayTestHelper.Pick(game, 0);
            Assert.Equal(before + 1, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Frostbolt || p.Card.Id == BoardAndWeaponFixture.Moonfire);
        }

        [Fact]
        public void ETC_532_OffersAtMostThreeAndNothingWithoutPriorSpells()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "ETC_532");
            Assert.Null(game.Player1.Choice);
            foreach (string id in new[] { BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Moonfire, "CS2_027", "CS2_025" })
                CardPlayTestHelper.PlayFromHand(game, id, id == "CS2_027" || id == "CS2_025" ? null : game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "ETC_532");
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.Equal(3, choices.Select(card => card.Id).Distinct().Count());
            Assert.DoesNotContain(choices, card => card.Id == "ETC_532");
        }

        [Fact]
        public void DMF_088_AttackDiscoversHunterSecretAndCastsIt()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(game, "DMF_088");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card =>
            {
                Assert.Equal(1, card[GameTag.SECRET]);
                Assert.Equal(CardClass.HUNTER, card.Class);
            });
            var picked = CardPlayTestHelper.Pick(game, 1);
            Assert.Empty(game.Player1.HandZone);
            Assert.Single(game.Player1.SecretZone);
            Assert.Equal(choices[1].Id, game.Player1.SecretZone.First().Card.Id);
        }
        [Fact]
        public void SW_446_BothHeroesTakeOneExtraDamageFromAnySource()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "SW_446");
            var minion = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
            Assert.Equal(26, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player1.Hero);
            Assert.Equal(26, game.Player1.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, minion);
            Assert.Equal(2, minion.Health);
        }

        [Fact]
        public void SW_446_StacksAndStopsWhenSilenced()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "SW_446");
            var second = FixtureGameBuilder.PlayMinion(game, "SW_446");
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", second);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
            Assert.Equal(25, game.Player2.Hero.Health);
        }

        [Fact]
        public void SW_446_CloneKeepsTheEffectAndTheOriginalIsUntouched()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "SW_446");
            var clone = game.Clone();
            CardPlayTestHelper.PlayFromHand(clone, BoardAndWeaponFixture.Frostbolt, clone.Player2.Hero);
            Assert.Equal(26, clone.Player2.Hero.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.Equal(30, game.Player1.Hero.Health);
        }

        [Fact]
        public void RLK_952_EnemyMinionsTakeDoubleDamageOnlyDuringOwnersTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "RLK_952");
            game.Player1.UsedMana = 0;
            var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var own = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, own);
            Assert.Equal(2, own.Health);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, enemy);
            Assert.Equal(-1, enemy.Health);
            Assert.True(enemy.IsDead);
        }

        [Fact]
        public void RLK_952_NoDoublingOnOpponentsTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "RLK_952");
            var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, enemy);
            Assert.Equal(2, enemy.Health);
        }

        [Fact]
        public void EDR_480_FriendlyBeastsDealDoubleDamage()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            FixtureGameBuilder.PlayMinion(game, "EDR_480");
            var beast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            var plain = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raider);
            var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var enemy2 = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Attack(game, beast, enemy);
            Assert.Equal(1, enemy.Health);
            CardPlayTestHelper.Attack(game, plain, enemy2);
            Assert.Equal(3, enemy2.Health);
        }

        [Fact]
        public void CAP_104_FriendlyPiratesDealOneMoreOnOwnTurnOnly()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            FixtureGameBuilder.PlayMinion(game, "CAP_104");
            var pirate = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
            var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Attack(game, pirate, enemy);
            Assert.Equal(2, enemy.Health);
            CardPlayTestHelper.EndTurn(game);
            var defender = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Deckhand);
            var other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Attack(game, other, defender);
            Assert.Equal(3, other.Health);
        }

        // Regression: the Bloated Leech (EDR_810t, MinionPlayFixture) picked a Dormant minion as the lowest-Health enemy.
        [Fact]
        public void EDR_810t_BloatedLeech_SkipsDormantMinions()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player1, "EDR_810t");
            var dormant = CardPlayTestHelper.Board(game.Player2, "GDB_100t4");
            dormant[GameTag.DORMANT] = 2;
            Assert.True(dormant.Untouchable);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(dormant.Card[GameTag.HEALTH], dormant.Health);
            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Equal(31, game.Player1.Hero.Health);
        }

        // --- TOY_528, VAC_507, NX2_033 and EDR_810 ---

        [Fact]
        public void TOY_528_HeroPowerActivatesTwice_ForOnePayment()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player1, "TOY_528");
            CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
            Assert.Equal(28, game.Player2.Hero.Health);
            Assert.Equal(2, game.Player1.UsedMana);
            Assert.Equal(2, game.Player1.HeroPowerActivationsThisTurn);
            Assert.True(game.Player1.Hero.HeroPower.IsExhausted);
        }

        [Fact]
        public void TOY_528_SecondActivationIsSkippedWhenTheTargetDied()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player1, "TOY_528");
            var boar = CardPlayTestHelper.Board(game.Player2, "CS2_171");
            CardPlayTestHelper.UseHeroPower(game, boar);
            Assert.True(ZoneType_Graveyard(boar));
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.Equal(1, game.Player1.HeroPowerActivationsThisTurn);
        }

        [Fact]
        public void TOY_528_WithoutTheMinionTheHeroPowerIsSingle()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Equal(1, game.Player1.HeroPowerActivationsThisTurn);
        }

        private static bool ZoneType_Graveyard(SabberStoneCore.Model.Entities.IPlayable p) =>
            p.Zone is SabberStoneCore.Model.Zones.GraveyardZone;

        [Fact]
        public void VAC_507_SpellsCostingTwoOrLessCastTwice()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "VAC_507");
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt), game.Player2.Hero);
            Assert.Equal(24, game.Player2.Hero.Health);
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball), game.Player2.Hero);
            Assert.Equal(18, game.Player2.Hero.Health);
        }

        [Fact]
        public void VAC_507_SecondCastIsSkippedWhenTheTargetDied()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "VAC_507");
            var boar = CardPlayTestHelper.Board(game.Player2, "CS2_171");
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Moonfire), boar);
            Assert.True(ZoneType_Graveyard(boar));
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void VAC_507_OnlyYourOwnSpellsAreDoubled()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player2, "VAC_507");
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt), game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
        }

        [Fact]
        public void NX2_033_OddCostCardsCostTwoLess_ThenTheOtherPolarityEachOwnTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "NX2_033");
            game.Player1.UsedMana = 0;
            var odd = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);   // 7
            var even = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);       // 4
            var one = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raider);      // 1
            game.AuraUpdate();   // the hand cards above were placed directly
            Assert.Equal(5, odd.Cost);
            Assert.Equal(4, even.Cost);
            Assert.Equal(0, one.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(5, odd.Cost);   // the opponent's turn does not swap it
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(7, odd.Cost);
            Assert.Equal(2, even.Cost);
            Assert.Equal(1, one.Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(5, odd.Cost);
            Assert.Equal(4, even.Cost);
        }

        [Fact]
        public void EDR_810_BattlecrySummonsTwoLeeches_AndLeechesStealOneMore()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            FixtureGameBuilder.PlayMinion(game, "EDR_810");
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "EDR_810t"));
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(26, game.Player2.Hero.Health);
            Assert.Equal(34, game.Player1.Hero.Health);
        }

        [Fact]
        public void EDR_810_LeechesStealOnlyOneWithoutTheHusk()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.Board(game.Player1, "EDR_810t");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Equal(31, game.Player1.Hero.Health);
        }

        // --- Void Soul (JAIL_730), Plague (TTN_736) and Concoction (RLK_568) ---

        private static void AddToHand(SabberStoneCore.Model.Entities.Controller c, string id) =>
            SabberStoneCore.Actions.Generic.AddHandPhase.Invoke(c, SabberStoneCore.Model.Entities.Entity.FromCard(c, Cards.FromId(id)));

        private static int DemonCost(SabberStoneCore.Model.Entities.Minion m) => m.Card.IsRace(Race.DEMON) ? m.Card.Cost : -1;

        [Fact]
        public void JAIL_730_GivesAVoidSoulAfterTheHeroAttacks_AndEachCastImprovesTheNext()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_730"));
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "JAIL_732");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            var soul = Assert.Single(game.Player1.HandZone);
            Assert.Equal("JAIL_732", soul.Card.Id);
            CardPlayTestHelper.Play(game, soul);
            var first = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(1, DemonCost(first));
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_732"));
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.Equal(2, DemonCost(game.Player1.BoardZone.Single(m => m != first)));
        }

        [Fact]
        public void TTN_736_ShufflesAPlagueIntoTheOpponentsDeckAfterTheHeroAttacks()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            int before = game.Player2.DeckZone.Count;
            CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TTN_736"));
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(before + 1, game.Player2.DeckZone.Count);
            Assert.Contains(game.Player2.DeckZone, p => p.Card.Id.StartsWith("TTN_450t"));
        }

        private static SabberStoneCore.Model.Game PlagueGame(params string[] plagues)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.ClearDeck(game.Player2);
            CardPlayTestHelper.Deck(game.Player2, plagues.SelectMany(id => new[] { "CS2_182", id }).ToArray());
            return game;
        }

        [Fact]
        public void TTN_450t_BloodPlague_HurtsTheDrawerAndHealsTheOwnerOfTheStaff()
        {
            var game = PlagueGame("TTN_450t");
            game.Player1.Hero.Damage = 5;
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(28, game.Player2.Hero.Health);
            Assert.Equal(3, game.Player1.Hero.Damage);
            Assert.DoesNotContain(game.Player2.HandZone, p => p.Card.Id == "TTN_450t");
        }

        [Fact]
        public void TTN_450t2_UnholyPlague_SummonsAnUndeadForTheOwnerOfTheStaff()
        {
            var game = PlagueGame("TTN_450t2");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(28, game.Player2.Hero.Health);
            var undead = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("RLK_070t", undead.Card.Id);
            Assert.Empty(game.Player2.BoardZone);
        }

        [Fact]
        public void TTN_450t3_FrostPlagues_StackOnTheNextCardUpToTen_AndEndWithIt()
        {
            var game = PlagueGame("TTN_450t3", "TTN_450t3", "TTN_450t3", "TTN_450t3", "TTN_450t3");
            var hound = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound, game.Player2);   // 7
            var yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);         // 4
            Assert.Equal(7, hound.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(8, hound.Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(9, hound.Cost);
            Assert.Equal(6, yeti.Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(10, hound.Cost);   // 7 + 4 Frost Fevers is capped at 10
            CardPlayTestHelper.Play(game, yeti);
            Assert.Equal(7, hound.Cost);
        }

        [Fact]
        public void RLK_568_ConcoctorAddsAConcoction_AndTheSecondOneMixesWithTheFirst()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            FixtureGameBuilder.PlayMinion(game, "RLK_568");
            var first = Assert.Single(game.Player1.HandZone);
            Assert.StartsWith("RLK_570t", first.Card.Id);
            FixtureGameBuilder.PlayMinion(game, "RLK_568");
            var mixed = Assert.Single(game.Player1.HandZone);
            Assert.True(mixed.Card.Id.Length > "RLK_570t1".Length, mixed.Card.Id);
        }

        [Fact]
        public void RLK_570_Mixed_DamageAndDraw()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            AddToHand(game.Player1, "RLK_570t3");
            AddToHand(game.Player1, "RLK_570t5");
            var mixed = Assert.Single(game.Player1.HandZone);
            Assert.Equal("RLK_570tt2", mixed.Card.Id);
            CardPlayTestHelper.Play(game, mixed, game.Player2.Hero);
            Assert.Equal(27, game.Player2.Hero.Health);
            Assert.Equal(2, game.Player1.HandZone.Count);
        }

        [Fact]
        public void RLK_570_Mixed_TwoSlimiesSummonTwoThreeCostMinions()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            AddToHand(game.Player1, "RLK_570t1");
            AddToHand(game.Player1, "RLK_570t1");
            CardPlayTestHelper.Play(game, Assert.Single(game.Player1.HandZone));
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, m => Assert.Equal(3, m.Card.Cost));
        }

        [Fact]
        public void RLK_570_Mixed_TwoDreadfulDestroyTwoEnemyMinions()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            AddToHand(game.Player1, "RLK_570t2");
            AddToHand(game.Player1, "RLK_570t2");
            CardPlayTestHelper.Play(game, Assert.Single(game.Player1.HandZone));
            Assert.Single(game.Player2.BoardZone);
        }

        [Fact]
        public void RLK_570_Mixed_TwoHazyAddTwoOtherClassCardsThatCostThreeLess()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            game.Player1.NumCardsDrawnThisTurn = 0; // Isolate the potion's discount from cards' own draw-based costs.
            AddToHand(game.Player1, "RLK_570t4");
            AddToHand(game.Player1, "RLK_570t4");
            CardPlayTestHelper.Play(game, Assert.Single(game.Player1.HandZone));
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, p =>
            {
                Assert.NotEqual(CardClass.ROGUE, p.Card.Class);
                Assert.NotEqual(CardClass.NEUTRAL, p.Card.Class);
                Assert.Equal(System.Math.Max(0, p.Card.Cost - 3), p.Cost);
            });
        }
    }
}
