// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>First simple replay queue slice. Every test uses Options/Process through CardPlayTestHelper helpers.</summary>
    public sealed class YseraTest
    {
        [Fact]
        public void Ysera_AddsOneOfEachDreamCard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_033");
            Assert.Equal(new[] { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" },
                game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id));
        }

        [Fact]
        public void ClumsySteward_MakesDrawnCardTemporary()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            CardPlayTestHelper.Deck(game.Player2, "CS2_182");
            CardPlayTestHelper.Board(game.Player1, "WORK_040");
            CardPlayTestHelper.EndTurn(game);
            IPlayable drawn = Assert.Single(game.Player2.HandZone);
            Assert.Equal("CS2_182", drawn.Card.Id);
            Assert.Equal(1, drawn[GameTag.TEMPORARY]);

            CardPlayTestHelper.EndTurn(game);
            Assert.Contains(game.Player2.GraveyardZone, card => card == drawn);
            IPlayable p1Drawn = Assert.Single(game.Player1.HandZone);
            Assert.Equal("CS2_182", p1Drawn.Card.Id);
            Assert.Equal(1, p1Drawn[GameTag.TEMPORARY]);

            CardPlayTestHelper.EndTurn(game);
            Assert.Contains(game.Player1.GraveyardZone, card => card == p1Drawn);
        }

        [Fact]
        public void Arator_DoublesSilverHandRecruitAndAddsTaunt()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            Minion recruit = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
            Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "MEND_804");
            Assert.Equal(2, recruit.AttackDamage);
            Assert.Equal(2, recruit.Health);
            Assert.True(recruit.HasTaunt);
            Assert.Equal(4, other.AttackDamage);
            Assert.Equal(5, other.Health);
            Assert.False(other.HasTaunt);
        }

        [Fact]
        public void TwistedPack_AddsFiveTemporaryOtherClassCards()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST, 7);
            CardPlayTestHelper.PlayFromHand(game, "MIS_708");
            Assert.Equal(5, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, card =>
            {
                Assert.NotEqual(CardClass.ROGUE, card.Card.Class);
                Assert.NotEqual(CardClass.NEUTRAL, card.Card.Class);
                Assert.Equal(1, card[GameTag.TEMPORARY]);
            });
        }

        [Fact]
        public void AthleticStudies_DiscoverRushAndDiscountNextRush()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST, 11);
            CardPlayTestHelper.PlayFromHand(game, "SCH_237");
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card => Assert.Equal(1, card[GameTag.RUSH]));
            IPlayable picked = CardPlayTestHelper.Pick(game, 0);
            Assert.Equal(Math.Max(0, picked.Card.Cost - 1), picked.Cost);

            IPlayable ordinary = CardPlayTestHelper.Hand(game, "CS2_182");
            Assert.Equal(ordinary.Card.Cost, ordinary.Cost);
            CardPlayTestHelper.Play(game, ordinary);
            Assert.Equal(Math.Max(0, picked.Card.Cost - 1), picked.Cost);
        }

        [Fact]
        public void SoulSeeker_SwapsWithOpponentDeckMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player2, "CS2_023", "CS2_182");
            Minion seeker = (Minion)CardPlayTestHelper.PlayFromHand(game, "MAW_004");
            Assert.DoesNotContain(seeker, game.Player1.BoardZone);
            Assert.Contains(game.Player2.DeckZone, card => card.Card.Id == "MAW_004");
            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_182");
            Assert.Contains(game.Player2.DeckZone, card => card.Card.Id == "CS2_023");
        }

        [Fact]
        public void Bibliomite_ShufflesChosenHandCard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
            IPlayable handCard = CardPlayTestHelper.Hand(game, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "REV_511");
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Contains(handCard.Card.Id, choices.Select(card => card.Id));
            CardPlayTestHelper.Pick(game, choices.ToList().FindIndex(card => card.Id == "CS2_182"));
            Assert.DoesNotContain(handCard, game.Player1.HandZone);
            Assert.Contains(game.Player1.DeckZone, card => card.Card.Id == "CS2_182");
        }

        [Fact]
        public void ChamberOfAspects_BuffsChosenMinionInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            IPlayable handCard = CardPlayTestHelper.Hand(game, "CS2_182");
            Location location = (Location)CardPlayTestHelper.PlayFromHand(game, "CATA_477");
            LocationAndEnchantFixture.Activate(game, location);
            Assert.Equal(new[] { "CS2_182" }, CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id));
            CardPlayTestHelper.Pick(game);
            Minion buffed = Assert.IsType<Minion>(handCard);
            Assert.Equal(6, buffed.AttackDamage);
            Assert.Equal(7, buffed.Health);
        }

        [Fact]
        public void HerosWelcome_DiscoversLegendaryAndSummonsItAsTenTen()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "DINO_424");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card =>
            {
                Assert.Equal(CardType.MINION, card.Type);
                Assert.Equal(Rarity.LEGENDARY, card.Rarity);
            });

            IPlayable picked = CardPlayTestHelper.Pick(game);
            Minion summoned = Assert.IsType<Minion>(picked);
            Assert.Equal(10, summoned.AttackDamage);
            Assert.Equal(10, summoned.Health);
            Assert.Contains(game.Player1.BoardZone, minion => ReferenceEquals(minion, summoned));
        }

        [Fact]
        public void Charity_CopiesFriendlyMinionThatDiedThisTurnWithThreeThree()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
            Minion dead = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            FixtureGameBuilder.Kill(game, dead);
            CardPlayTestHelper.PlayFromHand(game, "MEND_805");

            Minion copy = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
            Assert.Equal("CS2_182", copy.Card.Id);
            Assert.Equal(7, copy.AttackDamage);
            Assert.Equal(8, copy.Health);
        }

        [Fact]
        public void HulkingOverfiend_MayAttackAgainAfterKillingMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_172");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_172");
            Minion overfiend = FixtureGameBuilder.PlayMinion(game, "BT_487");
            Assert.True(overfiend.IsRush);

            CardPlayTestHelper.Attack(game, overfiend, first);
            Assert.True(first.Zone is GraveyardZone);
            Assert.Contains(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(option.Source, overfiend) && ReferenceEquals(option.Target, second));

            CardPlayTestHelper.Attack(game, overfiend, second);
            Assert.True(second.Zone is GraveyardZone);
        }

        [Fact]
        public void Firegill_KindredGivesOtherFriendlyMinionsRush()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "CS2_033");
            CardPlayTestHelper.PassRound(game);
            Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion firegill = FixtureGameBuilder.PlayMinion(game, "DINO_404");

            Assert.True(other.IsRush);
            Assert.False(firegill.IsRush);
        }

        [Fact]
        public void SpontaneousCombustion_ChoosesTargetAfterPlayingElementalLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "CS2_033");
            CardPlayTestHelper.PassRound(game);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_172");
            CardPlayTestHelper.PlayFromHand(game, "GDB_456", enemy);

            Assert.Equal(4, enemy.Damage);
        }

        [Fact]
        public void DiscipleOfDemise_DestroysOneMoreMinionPerHeldDragon()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
            CardPlayTestHelper.Hand(game, "EX1_561");
            CardPlayTestHelper.Board(game.Player2, "CS2_172");
            CardPlayTestHelper.Board(game.Player2, "CS2_172");
            CardPlayTestHelper.PlayFromHand(game, "TIME_EVENT_301");

            Assert.Equal(0, game.Player2.BoardZone.Count);
        }

        [Fact]
        public void WindowShopper_DiscoversDemonAndSetsPickedStatsAndCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST, 251953);
            Minion shopper = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_652");
            Assert.Equal(6, shopper.AttackDamage);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "TOY_652t");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card =>
            {
                Assert.Equal(CardType.MINION, card.Type);
                Assert.True(card.IsRace(Race.DEMON));
            });

            Minion picked = Assert.IsType<Minion>(CardPlayTestHelper.Pick(game));
            Assert.IsType<HandZone>(picked.Zone);
            Assert.Equal(6, picked.AttackDamage);
            Assert.Equal(5, picked.Health);
            Assert.Equal(5, picked.Cost);
        }

        [Fact]
        public void Serpentbloom_GivesFriendlyBeastPoisonous()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
            Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
            CardPlayTestHelper.PlayFromHand(game, "WC_007", beast);

            Assert.True(beast.Poisonous);
        }

        [Fact]
        public void DoggieBiscuit_BuffsMinionAndTradeGivesRush()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
            Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "DED_009", minion);
            Assert.Equal(6, minion.AttackDamage);
            Assert.Equal(8, minion.Health);

            IPlayable tradeable = CardPlayTestHelper.Hand(game, "DED_009");
            PlayerTask trade = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(option.Source, tradeable));
            Assert.True(game.Process(trade));
            Assert.True(minion.IsRush);
        }

        [Fact]
        public void WorgenRoadie_SummonsInstrumentCaseForOpponent()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "ETC_098");

            Minion instrument = Assert.Single(game.Player2.BoardZone, minion => minion.Card.Id == "ETC_098t");
            Assert.Equal(0, instrument.AttackDamage);
            Assert.Equal(3, instrument.Health);
            Assert.Same(game.Player2, instrument.Controller);
        }

        [Fact]
        public void StranglethornHeart_ResurrectsOnlyFriendlyBeastsCostFiveOrMore()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
            Minion largeBeast = CardPlayTestHelper.Board(game.Player1, "EX1_534");
            Minion smallBeast = CardPlayTestHelper.Board(game.Player1, "CS2_172");
            FixtureGameBuilder.Kill(game, largeBeast);
            FixtureGameBuilder.Kill(game, smallBeast);

            CardPlayTestHelper.PlayFromHand(game, "ETC_208");

            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "EX1_534");
            Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_172");
        }

        [Fact]
        public void UnpopularHasBeen_SummonsFiveCostMinionFromPastOnDeath()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion source = FixtureGameBuilder.PlayMinion(game, "ETC_349");
            FixtureGameBuilder.Kill(game, source);

            Minion summoned = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(5, summoned.Card.Cost);
            Assert.Contains(Cards.AllWild, card => card.Id == summoned.Card.Id);
            Assert.DoesNotContain(Cards.AllStandard, card => card.Id == summoned.Card.Id);
        }

        [Fact]
        public void Pozzik_AddsTwoBotsToOpponentAndSummonsThemOnDeath()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion source = FixtureGameBuilder.PlayMinion(game, "ETC_425");

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.HandZone, "ETC_425t"));
            FixtureGameBuilder.Kill(game, source);

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "ETC_425t"));
            Assert.All(game.Player1.BoardZone.Where(minion => minion.Card.Id == "ETC_425t"), minion => Assert.Equal(3, minion.Health));
        }

        [Fact]
        public void RecordScratcher_RefreshesManaWhenItsDeathrattleBreaksWeapon()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_172");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_172");
            CardPlayTestHelper.PlayFromHand(game, "ETC_518");

            CardPlayTestHelper.Attack(game, game.Player1.Hero, first);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, second);

            Assert.Null(game.Player1.Hero.Weapon);
            Assert.Equal(7, game.Player1.RemainingMana);
        }

        [Fact]
        public void DeathbringerSaurfang_ReturnsToHandAndUsesHealthAsCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable source = CardPlayTestHelper.PlayFromHand(game, "LEG_RLK_082");
            CardPlayTestHelper.PlayFromHand(game, "EX1_161", Assert.IsType<Minion>(source));

            IPlayable returned = Assert.Single(game.Player1.HandZone);
            Assert.Same(source, returned);
            Assert.Equal(1, returned[GameTag.CARD_COSTS_HEALTH]);
            Assert.True(returned.CostsHealth);
        }

        [Fact]
        public void SurvivalOfTheFittest_BuffsMinionsInHandDeckAndBattlefield()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
            Minion battlefield = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion hand = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_182"));
            Minion deck = Assert.IsType<Minion>(CardPlayTestHelper.Deck(game.Player1, "CS2_182").Single());
            CardPlayTestHelper.PlayFromHand(game, "SCH_609");

            Assert.Equal((8, 9), (battlefield.AttackDamage, battlefield.Health));
            Assert.Equal((8, 9), (hand.AttackDamage, hand.Health));
            Assert.Equal((8, 9), (deck.AttackDamage, deck.Health));
        }

        [Fact]
        public void CallOfTheGrave_DiscoversOnlyDeathrattleMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "SW_440");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card =>
            {
                Assert.Equal(CardType.MINION, card.Type);
                Assert.Equal(1, card[GameTag.DEATHRATTLE]);
            });
            IPlayable picked = CardPlayTestHelper.Pick(game);
            Assert.NotNull(picked);
        }

        [Fact]
        public void PMMInfinitizer_SetsFriendlyMinionEightEightAndBlocksHeroAttacks()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "TIME_043", target);

            Assert.Equal(8, target.AttackDamage);
            Assert.Equal(8, target.Health);
            Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
                ReferenceEquals(option.Source, target) && ReferenceEquals(option.Target, game.Player2.Hero));
        }

        [Fact]
        public void DivineAugur_SetsEachHandMinionToItsHigherStat()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion yeti = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_182"));
            Minion raptor = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_172"));
            CardPlayTestHelper.PlayFromHand(game, "TIME_429");

            Assert.Equal((5, 5), (yeti.AttackDamage, yeti.Health));
            Assert.Equal((3, 3), (raptor.AttackDamage, raptor.Health));
        }

        [Fact]
        public void Solitude_DiscoversTwoMinionsAndDiscountsHandWhenDeckHasNoMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029");
            IPlayable handMinion = CardPlayTestHelper.Hand(game, "CS2_182");
            IPlayable handSpell = CardPlayTestHelper.Hand(game, "CS2_029");

            CardPlayTestHelper.PlayFromHand(game, "TIME_448");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card => Assert.Equal(CardType.MINION, card.Type));
            IPlayable first = CardPlayTestHelper.Pick(game);
            choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card => Assert.Equal(CardType.MINION, card.Type));
            IPlayable second = CardPlayTestHelper.Pick(game);
            Assert.Equal(2, handMinion.Cost);
            Assert.Equal(Math.Max(0,first.Card.Cost-2),first.Cost);
            Assert.Equal(Math.Max(0,second.Card.Cost-2),second.Cost);
            Assert.Equal(4,handSpell.Cost);
        }

        [Fact]
        public void Anomalize_SummonsOneTenCostAndOneOneCostMinionWithScrambledStats()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            int before = game.Player1.BoardZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "TIME_859");

            List<Minion> summoned = game.Player1.BoardZone.Skip(before).ToList();
            Assert.Equal(2, summoned.Count);
            Assert.Contains(summoned, minion => minion.Card.Cost == 10);
            Assert.Contains(summoned, minion => minion.Card.Cost == 1);
            Assert.Equal(summoned.SelectMany(p=>new[]{p.Card.ATK,p.Card.Health}).OrderBy(n=>n),
                summoned.SelectMany(p=>new[]{p.AttackDamage,p.Health}).OrderBy(n=>n));
        }

        [Fact]
        public void Anomalize_CanMoveStatsBetweenTheTwoMinions()
        {
            bool crossed=false;
            for(int seed=0;seed<20 && !crossed;seed++)
            {
                Game game=FixtureGameBuilder.NewGame(seed:seed);
                CardPlayTestHelper.PlayFromHand(game,"TIME_859");
                Minion[] minions=game.Player1.BoardZone.Concat(game.Player1.GraveyardZone.OfType<Minion>())
                    .Where(p=>p.Card.Collectible && (p.Card.Cost==10 || p.Card.Cost==1)).ToArray();
                if(minions.Length!=2) continue;
                Assert.Equal(minions.SelectMany(p=>new[]{p.Card.ATK,p.Card.Health}).OrderBy(n=>n),
                    minions.SelectMany(p=>new[]{p.AttackDamage,p.Health}).OrderBy(n=>n));
                crossed=minions.Any(p=>!new[]{p.Card.ATK,p.Card.Health}.Contains(p.AttackDamage) ||
                    !new[]{p.Card.ATK,p.Card.Health}.Contains(p.Health));
            }
            Assert.True(crossed);
        }

        [Fact]
        public void DarkIronHarbinger_SummonsDoomsayerThatDestroysAllMinionsOnYourNextTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
            CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion source = FixtureGameBuilder.PlayMinion(game, "TIME_EVENT_300");
            FixtureGameBuilder.Kill(game, source);

            Minion doomsayer = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "CORE_NEW1_021");
            Assert.Equal(0, doomsayer.AttackDamage);
            Assert.Equal(7, doomsayer.Health);

            CardPlayTestHelper.PassRound(game);
            Assert.Empty(game.Player1.BoardZone);
            Assert.Empty(game.Player2.BoardZone);
        }

        [Fact]
        public void EternalBloodpetal_LeavesASeedlingThatReturnsTheBloodpetal()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
            Minion source = FixtureGameBuilder.PlayMinion(game, "TLC_234");
            FixtureGameBuilder.Kill(game, source);

            Minion seedling = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("TLC_234t", seedling.Card.Id);
            Assert.Equal(0, seedling.AttackDamage);
            Assert.Equal(1, seedling.Health);

            FixtureGameBuilder.Kill(game, seedling);
            Minion bloodpetal = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("TLC_234", bloodpetal.Card.Id);
            Assert.Equal(5, bloodpetal.AttackDamage);
            Assert.Equal(1, bloodpetal.Health);
        }

        [Fact]
        public void PrimalfinChallengerScope_RequiresKeywordWideRepeatSupport()
        {
            new KindredTest().PrimalfinChallenger_KindredSummonsTheEffectTwiceAndConsumesOneMarker();
        }

        [Fact]
        public void CausticFumes_KindredDestroysEnemyAndDamagesAllMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "DEEP_013");
            CardPlayTestHelper.PassRound(game);
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "TLC_447", enemy);

            Assert.Equal(3, friendly.Health);
            Assert.DoesNotContain(game.Player2.BoardZone, minion => minion.Card.Id == "CS2_182");
        }

        [Fact]
        public void RavenousDevilsaur_KindredGainsTheDestroyedMinionsStats()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "CS2_172");
            CardPlayTestHelper.PassRound(game);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            Minion devilsaur = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "TLC_829"));
            CardPlayTestHelper.Play(game, devilsaur, enemy);

            Assert.Equal(7, devilsaur.AttackDamage);
            Assert.Equal(8, devilsaur.Health);
            Assert.DoesNotContain(game.Player2.BoardZone, minion => minion.Card.Id == "CS2_182");
        }

        [Fact]
        public void PterrordaxEgg_SummonsPterrordaxAndStealsHealthFromOtherMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion egg = FixtureGameBuilder.PlayMinion(game, "TLC_831");
            FixtureGameBuilder.Kill(game, egg);

            Minion pterrordax = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TLC_831t");
            Assert.Equal(3, pterrordax.AttackDamage);
            Assert.Equal(5, pterrordax.Health);
            Assert.Equal(4, friendly.Health);
            Assert.Equal(4, enemy.Health);
        }

        [Fact]
        public void QuestingAssistant_DealsThreeDamageAfterAQuestWasPlayed()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "SW_091");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "TLC_987", enemy);

            Assert.Equal(2, enemy.Health);
        }

        [Fact]
        public void QuestingAssistant_StillWorksAfterTheQuestIsCompleted()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            game.Player1.BaseMana=20;
            CardPlayTestHelper.PlayFromHand(game,"ULD_291");
            for(int i=0;i<6;i++) CardPlayTestHelper.PlayFromHand(game,"CS2_189",game.Player2.Hero);
            Assert.Null(game.Player1.SecretZone.Quest);
            Minion enemy=CardPlayTestHelper.Board(game.Player2,"CS2_182");
            CardPlayTestHelper.PlayFromHand(game,"TLC_987",enemy);
            Assert.Equal(2,enemy.Health);
        }

        [Fact]
        public void BounceAround_RestoresPrintedCostOnTheNextTurn()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion yeti=CardPlayTestHelper.Board(game.Player1,"CS2_182");
            CardPlayTestHelper.PlayFromHand(game,"ETC_079");
            Assert.Equal(1,yeti.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(4,yeti.Cost);
        }

        [Fact]
        public void BounceAround_CloneExpiresItsCostAuraIndependently()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion yeti=CardPlayTestHelper.Board(game.Player1,"CS2_182");
            CardPlayTestHelper.PlayFromHand(game,"ETC_079");
            Game clone=game.Clone(resetRandomSeed:false);
            CardPlayTestHelper.PassRound(clone);
            Assert.Equal(4,clone.Player1.HandZone.Single(p=>p.Id==yeti.Id).Cost);
            Assert.Equal(1,yeti.Cost);
        }

        [Fact]
        public void PastGnomeregan_AdvancesThroughThreeTargetedForms()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Location location = LocationAndEnchantFixture.PlayLocation(game, "TIME_044");

            LocationAndEnchantFixture.Activate(game, location, target);
            Assert.Equal((6, 6), (target.AttackDamage, target.Health));

            CardPlayTestHelper.PassRound(game);
            LocationAndEnchantFixture.Activate(game, location, target);
            Assert.Equal((8, 7), (target.AttackDamage, target.Health));
            Assert.Contains(target.AppliedEnchantments, enchantment => enchantment.Card.Id == "TIME_044t1e");

            CardPlayTestHelper.PassRound(game);
            LocationAndEnchantFixture.Activate(game, location, target);
            Assert.Equal((10, 8), (target.AttackDamage, target.Health));
            Assert.True(target.HasDivineShield);
        }

        [Fact]
        public void WildpawGnoll_RetainsDiscountForClassCardsPlayedEarlierThisGame()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            IPlayable earlier = CardPlayTestHelper.Hand(game, "DINO_404");
            CardPlayTestHelper.Play(game, earlier);

            Minion gnoll = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "AV_298"));
            Assert.Equal(5, gnoll.Cost);
            Assert.True(gnoll.IsRush);

            IPlayable laterClassCard = CardPlayTestHelper.Hand(game, "DINO_404");
            CardPlayTestHelper.Play(game, laterClassCard);
            Assert.Equal(4, gnoll.Cost);
        }

        [Fact]
        public void WildpawGnoll_CountsDiscardedAndDrawnClassCardsBeforeEnteringHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            IPlayable discarded = CardPlayTestHelper.Hand(game, "DINO_404");
            IPlayable discardSpell = CardPlayTestHelper.Hand(game, "TRL_245");
            CardPlayTestHelper.Play(game, discardSpell);
            Assert.IsType<GraveyardZone>(discarded.Zone);

            CardPlayTestHelper.Deck(game.Player1, "DINO_404");
            CardPlayTestHelper.PassRound(game);
            IPlayable drawn = Assert.Single(game.Player1.HandZone);
            Assert.Equal("DINO_404", drawn.Card.Id);
            CardPlayTestHelper.Play(game, drawn);

            Minion gnoll = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "AV_298"));
            Assert.Equal(3, gnoll.Cost);
        }

        [Fact]
        public void StormcoilMothership_SummonsTwoLowCostMechsOnDeath()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion source = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "TSC_645"));
            FixtureGameBuilder.Kill(game, source);

            Minion[] mechs = game.Player1.BoardZone.Where(minion => minion.IsRace(Race.MECHANICAL)).ToArray();
            Assert.Equal(2, mechs.Length);
            Assert.All(mechs, mech => Assert.InRange(mech.Card.Cost, 0, 3));
        }

        [Fact]
        public void ElizaGoreblade_PermanentlyGivesFriendlyMinionsAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
            Minion existing = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion eliza = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "VAC_426"));
            FixtureGameBuilder.Kill(game, eliza);

            Assert.Equal(5, existing.AttackDamage);
            CardPlayTestHelper.PassRound(game);
            Minion later = FixtureGameBuilder.PlayMinion(game, "CS2_172");
            Assert.Equal(4, later.AttackDamage);
        }

        [Fact]
        public void EudoraScope_RequiresCompleteTreasureEffects()
        {
            new EudoraTest().Eudora_CompletesSidequest_AndCreatesTwoSequentialDiscoverChoices();
        }

        [Fact]
        public void CursedSouvenir_BuffsMinionAndDamagesHeroAtNextTurnStart()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "VAC_944", target);

            Assert.Equal((7, 8), (target.AttackDamage, target.Health));
            Assert.Equal(30, game.Player1.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(27, game.Player1.Hero.Health);
        }

        [Fact]
        public void LivingPrairie_SummonsTwoRushCowsAfterAnElementalTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "DINO_404");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            CardPlayTestHelper.PlayFromHand(game, "WW_024");
            Minion[] cows = game.Player1.BoardZone.Where(minion => minion.Card.Id == "WW_024t").ToArray();
            Assert.Equal(2, cows.Length);
            Assert.All(cows, cow =>
            {
                Assert.Equal((3, 3), (cow.AttackDamage, cow.Health));
                Assert.True(cow.IsRush);
            });
        }

        [Fact]
        public void IcebloodTower_CastsASpellFromTheDeckAtTurnEnd()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_023", "CS2_023", "CS2_023");
            CardPlayTestHelper.PlayFromHand(game, "AV_290");
            CardPlayTestHelper.EndTurn(game);

            Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "CS2_023");
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_023"));
        }

        [Fact]
        public void RefreshingSpringWater_RefreshesTwoCrystalsPerSpellDrawn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_023", "CS2_023");
            CardPlayTestHelper.PlayFromHand(game, "BAR_542");

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_023"));
            Assert.Equal(9, game.Player1.RemainingMana);
        }

        [Fact]
        public void IcebloodTower_UsesRandomLegalTargetsAndExpiresAfterThreeFriendlyTurns()
        {
            Game game=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(game.Player1,"CS2_029","CS2_029","CS2_029","CS2_182","CS2_182","CS2_182");
            CardPlayTestHelper.PlayFromHand(game,"AV_290");
            Assert.Single(game.Player1.SecretZone);
            for(int tick=0;tick<3;tick++)
            {
                CardPlayTestHelper.EndTurn(game);
                Assert.Equal(1+tick,game.Player1.GraveyardZone.Count(p=>p.Card.Id=="CS2_029"));
                if(tick<2) CardPlayTestHelper.EndTurn(game);
            }
            Assert.Empty(game.Player1.SecretZone);
            Assert.Single(game.Player1.GraveyardZone,p=>p.Card.Id=="AV_290");
        }

        [Fact]
        public void RighteousDefense_SetsTargetToOneOneAndTransfersLostStats()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion recipient = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_182"));
            CardPlayTestHelper.PlayFromHand(game, "DED_502", target);

            Assert.Equal((1, 1), (target.AttackDamage, target.Health));
            Assert.Equal((7, 9), (recipient.AttackDamage, recipient.Health));
        }

        [Fact]
        public void PossessedAnimancer_SummonsABeastFromTheDeckWithLifesteal()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_172");
            Minion source = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "DINO_131"));
            FixtureGameBuilder.Kill(game, source);

            Minion summoned = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("CS2_172", summoned.Card.Id);
            Assert.True(summoned.HasLifeSteal);
        }

        [Fact]
        public void ClawMachine_DrawsAndBuffsAMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            Minion source = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "DMF_069"));
            FixtureGameBuilder.Kill(game, source);

            Minion drawn = Assert.Single(game.Player1.HandZone.OfType<Minion>());
            Assert.Equal("CS2_182", drawn.Card.Id);
            Assert.Equal((7, 8), (drawn.AttackDamage, drawn.Health));
        }

        [Fact]
        public void BounceAround_ReturnsFriendlyMinionsAtOneCostForThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.Board(game.Player1, "CS2_172");
            CardPlayTestHelper.PlayFromHand(game, "ETC_079");

            Minion[] returned = game.Player1.HandZone.OfType<Minion>().ToArray();
            Assert.Equal(2, returned.Length);
            Assert.All(returned, minion => Assert.Equal(1, minion.Cost));
        }

        [Fact]
        public void MisterMukla_FillsTheOpponentsHandWithTenBananas()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.PlayFromHand(game, "ETC_836");

            Assert.Equal(10, CardPlayTestHelper.Count(game.Player2.HandZone, "EX1_014t"));
        }
    }
}






