// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>complex Wild queue A. Every effect is exercised through the public action path.</summary>
    public class ComplexATest
    {
        [Fact]
        public void AV_107_Glaciate_OffersEightCostMinionsAndFreezesTheSummonedChoice()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            game.SetRandomSeed(1);
            CardPlayTestHelper.PlayFromHand(game, "AV_107");

            Card[] offers = CardPlayTestHelper.ChoiceCards(game);
            Assert.NotEmpty(offers);
            Assert.All(offers, card => Assert.True(card.Type == CardType.MINION && card.Cost == 8));

            CardPlayTestHelper.Pick(game);
            Minion summoned = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(offers[0].Id, summoned.Card.Id);
            Assert.True(summoned.IsFrozen);
        }

        [Fact]
        public void AV_257_BearonGlaShear_SummonsOneFrozenElementalPerFrostSpellThisGame()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "CS2_037", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_037", game.Player2.Hero);

            FixtureGameBuilder.PlayMinion(game, "AV_257");

            Minion[] summoned = BoardAndWeaponFixture.BoardOf(game.Player1, "AV_257t");
            Assert.Equal(2, summoned.Length);
            Assert.All(summoned, minion => Assert.Equal((3, 4), (minion.AttackDamage, minion.Health)));
        }

        [Fact]
        public void AV_257_BearonGlaShear_CountsAFrostSpellCastWhenDrawn()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1, "CS2_037");

            FixtureGameBuilder.PlayMinion(game, "SW_447");
            FixtureGameBuilder.PlayMinion(game, "EX1_015");
            CardPlayTestHelper.PassRound(game);

            FixtureGameBuilder.PlayMinion(game, "AV_257");

            Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "AV_257t"));
        }

        [Fact]
        public void AV_257_FrozenElemental_FreezesCharactersItDamages()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            FixtureGameBuilder.PlayMinion(game, "AV_257");
            Minion summoned = CardPlayTestHelper.Board(game.Player1, "AV_257t");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);

            CardPlayTestHelper.Attack(game, summoned, enemy);

            Assert.True(enemy.IsFrozen);
        }

        [Fact]
        public void AV_292_HeartOfTheWild_BuffsTheTargetAndAllFriendlyBeasts()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            Minion otherBeast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
            Minion nonBeast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);

            CardPlayTestHelper.PlayFromHand(game, "AV_292", target);

            Assert.Equal((5, 6), (target.AttackDamage, target.Health));
            Assert.Equal((4, 3), (otherBeast.AttackDamage, otherBeast.Health));
            Assert.Equal((4, 5), (nonBeast.AttackDamage, nonBeast.Health));
        }

        [Fact]
        public void AV_292_HeartOfTheWild_AllowsAnEnemyMinionTargetButOnlyBuffsFriendlyBeasts()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            Minion friendlyBeast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);

            CardPlayTestHelper.PlayFromHand(game, "AV_292", enemy);

            Assert.Equal((6, 7), (enemy.AttackDamage, enemy.Health));
            Assert.Equal((3, 4), (friendlyBeast.AttackDamage, friendlyBeast.Health));
        }

        [Fact]
        public void AV_333_RevivePet_OffersOnlyFriendlyDeadBeastsAndSummonsThePick()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            Minion deadBeast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            FixtureGameBuilder.Kill(game, deadBeast);

            CardPlayTestHelper.PlayFromHand(game, "AV_333");
            Card[] offers = CardPlayTestHelper.ChoiceCards(game);
            Assert.NotEmpty(offers);
            Assert.All(offers, card => Assert.True(card.Type == CardType.MINION && card.IsRace(Race.BEAST)));

            CardPlayTestHelper.Pick(game);
            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == offers[0].Id);
        }

        [Fact]
        public void AV_333_RevivePet_OffersRatKingAfterItDiesAndGoesDormant()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            Minion ratKing = FixtureGameBuilder.PlayMinion(game, "SW_323");
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", ratKing);
            Assert.Contains(ratKing, game.Player1.BoardZone);
            Assert.DoesNotContain(ratKing, game.Player1.GraveyardZone);

            CardPlayTestHelper.PassRound(game);
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "AV_333");

            Assert.Equal("SW_323", Assert.Single(CardPlayTestHelper.ChoiceCards(clone)).Id);
            CardPlayTestHelper.Pick(clone);
            Assert.Single(clone.Player1.BoardZone, minion => minion.Card.Id == "SW_323" && minion.Id != ratKing.Id);
            Assert.Null(game.Player1.Choice);
        }

        [Fact]
        public void BAR_030_PackKodo_OffersBeastsSecretsAndWeapons()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            FixtureGameBuilder.PlayMinion(game, "BAR_030");

            Card[] offers = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, offers.Length);
            Assert.Single(offers, card => card.Type == CardType.MINION && card.IsRace(Race.BEAST));
            Assert.Single(offers, card => card.IsSecret);
            Assert.Single(offers, card => card.Type == CardType.WEAPON);
            Assert.DoesNotContain(offers, card => card.Id == "BAR_030");
            Assert.All(offers, card => Assert.True(
                card.Class == CardClass.HUNTER || card.Class == CardClass.NEUTRAL));

            CardPlayTestHelper.Pick(game);
            Assert.Single(game.Player1.HandZone);
            Assert.Equal(offers[0].Id, game.Player1.HandZone[0].Card.Id);
        }

        [Fact]
        public void BAR_539_CelestialAlignment_SetsTheCasterManaToZeroAndOwnHandDeckCostsToOne()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            IPlayable friendlyHand = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            IPlayable friendlyDeck = CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raptor).Single();
            IPlayable enemyHand = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Senjin, game.Player2);
            IPlayable enemyDeck = CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Yeti).Single();
            game.Player1.OverloadOwed = 2;

            CardPlayTestHelper.PlayFromHand(game, "BAR_539");

            Assert.Equal(0, game.Player1.BaseMana);
            Assert.Equal(0, game.Player1.RemainingMana);
            Assert.Equal(10, game.Player2.BaseMana);
            Assert.Equal(10, game.Player2.RemainingMana);
            Assert.Equal(1, friendlyHand.Cost);
            Assert.Equal(1, friendlyDeck.Cost);
            Assert.Equal(4, enemyHand.Cost);
            Assert.Equal(4, enemyDeck.Cost);
            Assert.Equal(2, game.Player1.OverloadOwed);
        }

        [Fact]
        public void BT_114_ShatteredRumbler_DealsTwoToAllOtherMinionsAfterASpellLastTurn()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
            CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
            CardPlayTestHelper.PassRound(game);
            Minion friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);

            FixtureGameBuilder.PlayMinion(game, "BT_114");

            Assert.Equal(2, friendly.Damage);
            Assert.Equal(2, enemy.Damage);
        }

        [Fact]
        public void BT_292_HandOfAdal_BuffsATargetAndDrawsACard()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
            Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);

            CardPlayTestHelper.PlayFromHand(game, "BT_292", target);

            Assert.Equal((5, 3), (target.AttackDamage, target.Health));
            Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.HandZone).Card.Id);
        }

        [Fact]
        public void BT_301_NightshadeMatron_RushesAndDiscardsTheHighestCostCard()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            IPlayable low = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Moonfire);
            IPlayable high = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);

            Minion matron = FixtureGameBuilder.PlayMinion(game, "BT_301");

            Assert.True(matron.IsRush);
            Assert.DoesNotContain(game.Player1.HandZone, card => ReferenceEquals(card, high));
            Assert.Contains(game.Player1.HandZone, card => ReferenceEquals(card, low));
        }

        [Fact]
        public void BT_341_SkeletalDragon_AddsARandomDragonAtYourTurnEnd()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            FixtureGameBuilder.PlayMinion(game, "BT_341");

            CardPlayTestHelper.EndTurn(game);

            IPlayable dragon = Assert.Single(game.Player1.HandZone);
            Assert.Equal(CardType.MINION, dragon.Card.Type);
            Assert.True(dragon.Card.IsRace(Race.DRAGON));
        }
    }
}
