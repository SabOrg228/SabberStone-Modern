// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class InzahTest
    {
        [Fact]
        public void Inzah_ReducesTheCostOfOverloadCardsForTheGame()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            IPlayable overload = CardPlayTestHelper.Hand(game, "VAN_EX1_248");
            Assert.Equal(3, overload.Cost);

            CardPlayTestHelper.PlayFromHand(game, "ETC_371");

            Assert.Equal(2, overload.Cost);
        }

        [Fact]
        public void ZokFogsnout_SummonsTwoTauntQuilboar()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);

            CardPlayTestHelper.PlayFromHand(game, "ETC_386");

            Minion[] fans = game.Player1.BoardZone.Where(m => m.Card.Id == "ETC_386t").ToArray();
            Assert.Equal(2, fans.Length);
            Assert.All(fans, fan =>
            {
                Assert.Equal(1, fan.AttackDamage);
                Assert.Equal(1, fan.Health);
                Assert.True(fan.HasTaunt);
            });
        }

        [Fact]
        public void ZokFogsnout_UsesHeroAttackAndArmorGainedThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            game.Player1.Hero.Armor = 7;
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.UseHeroPower(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_005");

            CardPlayTestHelper.PlayFromHand(game, "ETC_386");

            Minion[] fans = game.Player1.BoardZone.Where(m => m.Card.Id == "ETC_386t").ToArray();
            Assert.Equal(2, fans.Length);
            Assert.All(fans, fan =>
            {
                Assert.Equal(4, fan.AttackDamage);
                Assert.Equal(4, fan.Health);
                Assert.True(fan.HasTaunt);
            });
        }

        [Fact]
        public void DJManastorm_SetsHandSpellCostsToZeroAndRaisesTheOthersAfterOneCast()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
            IPlayable intellect = CardPlayTestHelper.Hand(game, "CS2_023");

            CardPlayTestHelper.PlayFromHand(game, "ETC_395");

            Assert.Equal(0, fireball.Cost);
            Assert.Equal(0, intellect.Cost);
            CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
            Assert.Equal(1, intellect.Cost);
        }

        [Fact]
        public void DJManastorm_CopyKeepsTheCostSequenceAfterTheMinionDies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Hand(game, "CS2_029");
            Minion dj = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_395");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_003");
            CardPlayTestHelper.PlayFromHand(game, "CS2_003");
            IPlayable[] copies = game.Player2.HandZone.Where(p => p.Card.Id == "CS2_029").ToArray();
            Assert.Equal(2, copies.Length);
            CardPlayTestHelper.PlayFromHand(game, "EX1_161", dj);
            CardPlayTestHelper.Play(game, copies[0], game.Player1.Hero);
            Assert.Equal(1, copies[1].Cost);
        }

        [Fact]
        public void MishMashMosher_AttacksAgainAfterGainingAttack()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.Health = 10;
            enemy.AttackDamage = 0;
            Minion mosher = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_419");

            CardPlayTestHelper.Attack(game, mosher, enemy);

            Assert.Equal(6, mosher.AttackDamage);
            Assert.Equal(3, mosher.NumAttacksThisTurn);
            Assert.Contains(enemy, game.Player2.GraveyardZone);
        }

        [Fact]
        public void HarmonicMetal_BuffsFourMinionsInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            Minion first = (Minion)CardPlayTestHelper.Hand(game, "CS2_168");
            Minion second = (Minion)CardPlayTestHelper.Hand(game, "CS2_172");
            Minion third = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            Minion fourth = (Minion)CardPlayTestHelper.Hand(game, "CS2_065");
            int firstAttack = first.AttackDamage;
            int secondHealth = second.Health;

            CardPlayTestHelper.PlayFromHand(game, "ETC_427");

            Assert.Equal(firstAttack + 2, first.AttackDamage);
            Assert.Equal(secondHealth + 2, second.Health);
            Assert.Equal(third.Card.ATK + 2, third.AttackDamage);
            Assert.Equal(fourth.Card.Health + 2, fourth.Health);
        }

        [Fact]
        public void PsychicConjurer_CopiesTheTopCardOfTheOpponentsDeck()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player2, "CS2_029");

            CardPlayTestHelper.PlayFromHand(game, "EX1_193");

            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_029");
        }

        [Fact]
        public void KeeperOfFlame_BuffsHandMinionsAndDestroysThemAfterThreeTurns()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion first = (Minion)CardPlayTestHelper.Hand(game, "CS2_168");
            Minion second = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            int firstAttack = first.AttackDamage;
            int secondHealth = second.Health;

            CardPlayTestHelper.PlayFromHand(game, "FIR_928");

            Assert.Equal(firstAttack + 3, first.AttackDamage);
            Assert.Equal(secondHealth + 3, second.Health);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PassRound(game);
            Assert.DoesNotContain(first, game.Player1.HandZone);
            Assert.DoesNotContain(second, game.Player1.HandZone);
        }

        [Fact]
        public void ZaqaliFlamemancer_ReducesEveryHandCostWhenCostsAreDistinct()
        {
            Game game = FixtureGameBuilder.NewGame();
            IPlayable one = CardPlayTestHelper.Hand(game, "CS2_168");
            IPlayable two = CardPlayTestHelper.Hand(game, "CS2_172");
            IPlayable four = CardPlayTestHelper.Hand(game, "CS2_029");

            CardPlayTestHelper.PlayFromHand(game, "FIR_940");

            Assert.Equal(0, one.Cost);
            Assert.Equal(0, two.Cost);
            Assert.Equal(2, four.Cost);
        }

        [Fact]
        public void TendingDragonkin_CopiesTheLowestCostBeastInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Hand(game, "CS2_172");
            CardPlayTestHelper.Hand(game, "CS2_171");

            CardPlayTestHelper.PlayFromHand(game, "FIR_960");

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_171"));
            Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_172");
        }

        [Fact]
        public void StarlightReactor_RecastsAnArcaneSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168", "CS2_168", "CS2_168");
            IPlayable intellect = CardPlayTestHelper.Hand(game, "CS2_023");
            Minion reactor = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_108");

            CardPlayTestHelper.Play(game, intellect);

            Assert.Empty(game.Player1.DeckZone);
            Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_168"));
        }

        [Fact]
        public void HeartOfTheLegion_BuildsALifestealStarshipPiece()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);

            Minion legion = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_109");

            Assert.Equal(3, legion.AttackDamage);
            Assert.Equal(2, legion.Health);
            Assert.True(legion.HasLifeSteal);

            FixtureGameBuilder.Kill(game, legion);

            Minion ship = StarshipMechanics.Construction(game.Player1);
            Assert.NotNull(ship);
            Assert.Equal(3, ship.AttackDamage);
            Assert.Equal(2, ship.BaseHealth);
            Assert.True(ship.HasLifeSteal);
        }

        [Fact]
        public void Dirdra_ShufflesEightCrewmatesAndDrawsTwoOnDeath()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1);

            Minion dirdra = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_117");

            string[] crewmates = { "GDB_471t", "GDB_471t2", "GDB_471t3", "GDB_471t4", "GDB_471t5", "GDB_471t6", "GDB_471t7", "GDB_471t8" };
            Assert.Equal(8, game.Player1.DeckZone.Count);
            Assert.All(game.Player1.DeckZone, card => Assert.Contains(card.Card.Id, crewmates));
            Assert.True(dirdra.IsRush);

            FixtureGameBuilder.Kill(game, dirdra);

            Assert.Equal(6, game.Player1.DeckZone.Count);
            Assert.Equal(2, game.Player1.HandZone.Count(card => crewmates.Contains(card.Card.Id)));
        }

        [Fact]
        public void BlackHole_DestroysNonDemonsAndLeavesDemons()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion friendlyDemon = CardPlayTestHelper.Board(game.Player1, "CS2_065");
            Minion enemyDemon = CardPlayTestHelper.Board(game.Player2, "CS2_065");
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "GDB_126");

            Assert.Contains(friendlyDemon, game.Player1.BoardZone);
            Assert.Contains(enemyDemon, game.Player2.BoardZone);
            Assert.DoesNotContain(friendly, game.Player1.BoardZone);
            Assert.DoesNotContain(enemy, game.Player2.BoardZone);
        }

        [Fact]
        public void LibramOfFaith_ZeroCostSummonsRushDivineShieldDraenei()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            IPlayable libram = CardPlayTestHelper.Hand(game, "GDB_139");
            for (int i = 0; i < 6; i++)
                CardPlayTestHelper.PlayFromHand(game, "BT_020");
            CardPlayTestHelper.Clear(game.Player1.BoardZone);

            Assert.Equal(0, libram.Cost);

            CardPlayTestHelper.Play(game, libram);

            Minion[] draenei = game.Player1.BoardZone.Where(m => m.Card.Id == "GDB_139t").ToArray();
            Assert.Equal(3, draenei.Length);
            Assert.All(draenei, minion =>
            {
                Assert.Equal(3, minion.AttackDamage);
                Assert.Equal(3, minion.Health);
                Assert.True(minion.HasDivineShield);
                Assert.True(minion.IsRush);
            });
        }

        [Fact]
        public void LibramOfFaith_AtNormalCostDoesNotGrantRush()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            IPlayable libram = CardPlayTestHelper.Hand(game, "GDB_139");
            Assert.Equal(6, libram.Cost);

            CardPlayTestHelper.Play(game, libram);

            Minion[] draenei = game.Player1.BoardZone.Where(m => m.Card.Id == "GDB_139t").ToArray();
            Assert.Equal(3, draenei.Length);
            Assert.All(draenei, minion =>
            {
                Assert.Equal(3, minion.AttackDamage);
                Assert.Equal(3, minion.Health);
                Assert.True(minion.HasDivineShield);
                Assert.False(minion.IsRush);
            });
        }

        [Fact]
        public void Yrel_GetsTheThreeOlderLibramsOnDeath()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion yrel = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_141");

            FixtureGameBuilder.Kill(game, yrel);

            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "BT_011");
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "BT_024");
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "BT_025");
        }

        [Fact]
        public void ExpeditionSergeant_MakesTheNextDraeneiAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.Health = 10;
            CardPlayTestHelper.PlayFromHand(game, "GDB_229");

            Minion draenei = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_230");

            Assert.Equal(7, enemy.Damage + game.Player2.Hero.Damage);
            Assert.Equal(1, draenei.NumAttacksThisTurn);
        }

        [Fact]
        public void StalwartAvenger_IsImmuneWhileAttackingAndSwapsStatsAtTurnEnd()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.Health = 20;
            Minion avenger = (Minion)CardPlayTestHelper.PlayFromHand(game, "GDB_230");
            CardPlayTestHelper.PassRound(game);

            CardPlayTestHelper.Attack(game, avenger, enemy);

            Assert.Equal(0, avenger.Damage);
            Assert.Equal(7, enemy.Damage);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(2, avenger.AttackDamage);
            Assert.Equal(7, avenger.Health);
        }
    }
}
