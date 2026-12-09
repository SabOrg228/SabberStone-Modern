// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class OpeningTest
    {
        private static void Choose(Game game, Card card)
        {
            PlayerTask task = Assert.Single(game.CurrentPlayer.Options().OfType<ChooseTask>(),
                option => option.Choices.Count == 1 && game.IdEntityDic[option.Choices[0]].Card == card);
            Assert.True(game.Process(task));
        }

        [Fact]
        public void HookfistGainsArmorAndDrawsAfterFriendlyHeroAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Controller player = game.Player1;
            CardPlayTestHelper.Deck(player, "CS2_182");
            FixtureGameBuilder.PlayMinion(game, "NX2_028");
            CardPlayTestHelper.PlayFromHand(game, "CS2_106");

            CardPlayTestHelper.Attack(game, player.Hero, game.Player2.Hero);

            Assert.Equal(4, player.Hero.Armor);
            Assert.Equal("CS2_182", Assert.Single(player.HandZone).Card.Id);
            Assert.Equal(27, game.Player2.Hero.Health);
        }

        [Fact]
        public void LostExarchSpendsRemainingManaForRushingZombies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion exarch = FixtureGameBuilder.PlayMinion(game, "NX2_032");
            game.Player1.BaseMana = 7;

            FixtureGameBuilder.Kill(game, exarch);

            Assert.Equal(0, game.Player1.RemainingMana);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion =>
            {
                Assert.Equal("NX2_032t", minion.Card.Id);
                Assert.Equal((2, 2, 1), (minion.AttackDamage, minion.Health, minion[GameTag.RUSH]));
            });
        }

        [Theory]
        [InlineData("NX2_044", CardClass.WARLOCK)]
        [InlineData("REV_002", CardClass.PRIEST)]
        public void SuspiciousMinionOffersItsPoolAndGrantsCorrectGuess(string id, CardClass cardClass)
        {
            Game game = FixtureGameBuilder.NewGame(cardClass);
            CardPlayTestHelper.Deck(game.Player2, "CS2_182");
            FixtureGameBuilder.PlayMinion(game, id);
            Card[] offers = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, offers.Length);
            Assert.All(offers, card =>
            {
                if (id == "NX2_044")
                    Assert.Equal(1, card.Cost);
                else
                    Assert.Equal((CardType.MINION, Rarity.LEGENDARY), (card.Type, card.Rarity));
            });

            Choose(game, offers[0]);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(offers, CardPlayTestHelper.ChoiceCards(game));
            Choose(game, offers[0]);

            Assert.Equal(offers[0], Assert.Single(game.Player1.HandZone).Card);
            Assert.Contains(game.Player2.HandZone, entity => entity.Card == offers[0]);
        }

        [Fact]
        public void GearGrubberDiscountsAfterOwnTurnWithUnspentMana()
        {
            Game game = FixtureGameBuilder.NewGame();
            IPlayable grubber = CardPlayTestHelper.Hand(game, "ONY_002");
            Assert.Equal(4, grubber.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(3, grubber.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(3, grubber.Cost);
            game.Player1.UsedMana = game.Player1.BaseMana;
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(3, grubber.Cost);
            CardPlayTestHelper.Play(game, grubber);
            Assert.Equal(7, game.Player1.RemainingMana);
        }

        [Theory]
        [InlineData(0, 3)]
        [InlineData(4, 5)]
        public void FuriousHowlAlwaysDrawsAndFillsUpToThree(int initial, int expected)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182");
            for (int index = 0; index < initial; index++)
                CardPlayTestHelper.Hand(game, "CS2_231");

            CardPlayTestHelper.PlayFromHand(game, "ONY_008");

            Assert.Equal(expected, game.Player1.HandZone.Count);
            Assert.Equal(4 - (expected - initial), game.Player1.DeckZone.Count);
        }

        [Theory]
        [InlineData(1, 28, 30)]
        [InlineData(2, 20, 26)]
        public void BoomkinExecutesSelectedMode(int mode, int ownHealth, int opposingHealth)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            game.Player1.Hero.Damage = 10;
            CardPlayTestHelper.PlayFromHand(game, "ONY_018", mode == 2 ? game.Player2.Hero : null, mode);
            Assert.Equal(ownHealth, game.Player1.Hero.Health);
            Assert.Equal(opposingHealth, game.Player2.Hero.Health);
            Assert.Equal(5, game.Player1.RemainingMana);
        }

        [Fact]
        public void RaidNegotiatorDiscoversChooseOneAndCombinesTheChosenCard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(game, "ONY_019");
            Card[] offers = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, offers.Length);
            Assert.All(offers, card => Assert.True(card.ChooseOne));
            Choose(game, offers[0]);
            IPlayable picked = Assert.Single(game.Player1.HandZone);
            Assert.Equal(offers[0], picked.Card);
            Assert.Equal(1, picked[GameTag.CHOOSE_BOTH]);
            Assert.Equal(6, game.Player1.RemainingMana);
        }

        [Fact]
        public void StormwindAvengerGainsAttackOnlyWhenItsOwnerTargetsIt()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion avenger = FixtureGameBuilder.PlayMinion(game, "ONY_020");
            Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "CS2_087", other);
            Assert.Equal(1, avenger.AttackDamage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_087", avenger);
            Assert.Equal(6, avenger.AttackDamage);
        }

        [Fact]
        public void HitItVeryHardGrantsTenAttackAndOnlyAllowsMinionTargetsThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "ONY_023");

            Assert.Equal(10, game.Player1.Hero.AttackDamage);
            PlayerTask attack = Assert.Single(game.Player1.Options(),
                option => option.PlayerTaskType == PlayerTaskType.HERO_ATTACK);
            Assert.Same(enemy, attack.Target);
            Assert.True(game.Process(attack));
            Assert.Contains(enemy, game.Player2.GraveyardZone);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
            Assert.False(game.Player1.Hero.CantAttackHeroes);
        }

        [Fact]
        public void OnyxianDrakeDealsArmorAsDamageToAnEnemyMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            game.Player1.Hero.Armor = 3;
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            IPlayable drake = CardPlayTestHelper.Hand(game, "ONY_024");
            Assert.Null(CardPlayTestHelper.PlayOption(game, drake, friend));
            Assert.Null(CardPlayTestHelper.PlayOption(game, drake, game.Player2.Hero));
            CardPlayTestHelper.Play(game, drake, enemy);
            Assert.Equal(2, enemy.Health);
            Assert.Equal(3, game.Player1.Hero.Armor);
        }

        [Fact]
        public void SmokescreenDrawsFiveAndTriggersDrawnDeathrattle()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "FP1_002");

            CardPlayTestHelper.PlayFromHand(game, "ONY_031");

            Assert.Equal(5, game.Player1.HandZone.Count);
            Assert.Equal(1, game.Player1.DeckZone.Count);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion => Assert.Equal("FP1_002t", minion.Card.Id));
        }

        [Fact]
        public void ImpfestationSendsOneThreeThreeImpAgainstEachEnemyMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_231");

            CardPlayTestHelper.PlayFromHand(game, "ONY_033");

            Assert.Contains(first, game.Player2.GraveyardZone);
            Assert.Contains(second, game.Player2.GraveyardZone);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion =>
                Assert.Equal(("AV_316t", 3, 2), (minion.Card.Id, minion.AttackDamage, minion.Health)));
        }

        [Fact]
        public void CrookedCookDrawsAtEndOfTurnAfterThreeDamageToEnemyHero()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            game.Player2.Hero.Armor = 3;
            CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
            FixtureGameBuilder.PlayMinion(game, "REV_016");
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.Equal(0, game.Player2.Hero.Armor);

            CardPlayTestHelper.EndTurn(game);

            Assert.Equal("CS2_182", Assert.Single(game.Player1.HandZone).Card.Id);
        }

        [Fact]
        public void DinnerPerformerUsesManaRemainingAfterPayment()
        {
            Game game = FixtureGameBuilder.NewGame();
            game.Player1.BaseMana = 6;
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_231", "CS2_029");

            FixtureGameBuilder.PlayMinion(game, "REV_020");

            Assert.Equal(3, game.Player1.RemainingMana);
            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_231");
            Assert.Equal(2, game.Player1.DeckZone.Count);
        }

        [Fact]
        public void MurlocHolmesAwardsCopiesAfterAllThreeCorrectClues()
        {
            var game = new Game(new GameConfig
            {
                StartPlayer = 1,
                RandomSeed = 251952,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.MAGE,
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
                Shuffle = false,
                FillDecks = false,
                FormatType = FormatType.FT_WILD
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.Hand(game, "CS2_231", game.Player2);
            CardPlayTestHelper.Deck(game.Player2, "CS2_029");
            FixtureGameBuilder.PlayMinion(game, "REV_022");

            Choose(game, Assert.Single(CardPlayTestHelper.ChoiceCards(game), card => card.Id == "CS2_182"));
            Game clone = game.Clone(resetRandomSeed: false);
            Choose(clone, CardPlayTestHelper.ChoiceCards(clone).First(card => card.Id != "CS2_231"));
            Assert.Null(clone.Player1.Choice);
            Assert.Empty(clone.Player1.HandZone);

            foreach (string id in new[] { "CS2_231", "CS2_029" })
                Choose(game, Assert.Single(CardPlayTestHelper.ChoiceCards(game), card => card.Id == id));

            Assert.Equal(new[] { "CS2_182", "CS2_231", "CS2_029" },
                game.Player1.HandZone.Select(entity => entity.Card.Id));
            Assert.Equal("CS2_231", Assert.Single(game.Player2.HandZone).Card.Id);
            Assert.Equal("CS2_029", Assert.Single(game.Player2.DeckZone).Card.Id);
        }

        [Fact]
        public void TomeTamperingDiscardsOriginalsAndShufflesOneCostCopies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.ClearDeck(game.Player1);
            IPlayable first = CardPlayTestHelper.Hand(game, "CS2_182");
            IPlayable second = CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "REV_240");

            Assert.Empty(game.Player1.HandZone);
            Assert.Contains(first, game.Player1.GraveyardZone);
            Assert.Contains(second, game.Player1.GraveyardZone);
            Assert.Equal(new[] { "CS2_029", "CS2_182" },
                game.Player1.DeckZone.Select(entity => entity.Card.Id).OrderBy(id => id));
            Assert.All(game.Player1.DeckZone, entity => Assert.Equal(1, entity.Cost));
        }

        [Fact]
        public void PelagosSetsBothStatsToTheHigherCurrentValueAfterSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            FixtureGameBuilder.PlayMinion(game, "REV_250");
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "CS2_087", target);
            Assert.Equal((7, 7), (target.AttackDamage, target.Health));
        }

        [Theory]
        [InlineData(21, 1, 3)]
        [InlineData(20, 2, 4)]
        public void BurdenOfPrideSummonsThreeTauntsAndBuffsAtTwentyHealth(int health, int attack, int life)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            game.Player1.Hero.Damage = 30 - health;

            CardPlayTestHelper.PlayFromHand(game, "REV_334");

            Assert.Equal(3, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion =>
                Assert.Equal(("REV_334t", attack, life, true),
                    (minion.Card.Id, minion.AttackDamage, minion.Health, minion.HasTaunt)));
        }

        [Fact]
        public void RiotProtectsMinionDuringForcedAttackUntilTurnEnds()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "REV_337");

            Assert.Contains(friend, game.Player1.BoardZone);
            Assert.Equal(1, friend.Health);
            Assert.Equal(4, enemy.Health);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Attack(game, enemy, friend);
            Assert.Contains(friend, game.Player1.GraveyardZone);
        }

        [Fact]
        public void DredgerStaffBuffsOnlyMinionsInHand()
        {
            Game game = FixtureGameBuilder.NewGame();
            var target = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            Minion board = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.Hand(game, "CS2_029");
            FixtureGameBuilder.PlayMinion(game, "REV_338");

            Assert.Equal((4, 6), (target.AttackDamage, target.Health));
            Assert.Equal(5, board.Health);
        }

        [Fact]
        public void RoostingGargoyleCanTargetOnlyFriendlyBeasts()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_120");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
            Minion nonBeast = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            IPlayable gargoyle = CardPlayTestHelper.Hand(game, "REV_351");
            Assert.Null(CardPlayTestHelper.PlayOption(game, gargoyle, enemy));
            Assert.Null(CardPlayTestHelper.PlayOption(game, gargoyle, nonBeast));
            CardPlayTestHelper.Play(game, gargoyle, friend);
            Assert.Equal((4, 3), (friend.AttackDamage, friend.Health));
            Assert.Equal(2, enemy.AttackDamage);
        }
    }
}
