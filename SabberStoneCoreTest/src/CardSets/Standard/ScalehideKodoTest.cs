// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class KindredAndBoardEffectsTest
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ScalehideKodo_DestroysLowestOrKindredHighestAttack(bool kindred)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion low = CardPlayTestHelper.Board(g.Player2, "CS2_168");
            Minion high = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            if (kindred) { CardPlayTestHelper.PlayFromHand(g, "CS2_171"); CardPlayTestHelper.PassRound(g); }
            CardPlayTestHelper.PlayFromHand(g, "TLC_454");
            Assert.Contains(kindred ? high : low, g.Player2.GraveyardZone);
            Assert.Contains(kindred ? low : high, g.Player2.BoardZone);
        }

        [Fact]
        public void EyesInTheSky_PutsTheChosenExistingCardOnTop()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            var deck = CardPlayTestHelper.Deck(g.Player2, "CS2_029", "CS2_023", "CS2_120");
            CardPlayTestHelper.PlayFromHand(g, "TLC_521");
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(g).Length);
            string picked = CardPlayTestHelper.Pick(g).Card.Id;
            Assert.Equal(picked, g.Player2.DeckZone.TopCard.Card.Id);
            Assert.Equal(3, g.Player2.DeckZone.Count);
            Assert.All(deck, card => Assert.Contains(card, g.Player2.DeckZone));
        }

        [Fact]
        public void OddMap_OffersOddAttackBeastsAndAnotherOfTheOriginalOptionsAfterPlay()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "TLC_824");
            Card[] offers = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, offers.Length);
            Assert.All(offers, card => { Assert.True(card.IsRace(Race.BEAST)); Assert.Equal(1, card.ATK % 2); });
            IPlayable picked = CardPlayTestHelper.Pick(g);
            g.Player1.UsedMana = 0;
            var option = g.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && o.Source == picked);
            Assert.True(g.Process(option));
            while (g.Player1.Choice != null && CardPlayTestHelper.ChoiceCards(g).Any(card => !offers.Contains(card))) CardPlayTestHelper.Pick(g);
            Card[] remaining = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(2, remaining.Length);
            Assert.All(remaining, card => Assert.Contains(card, offers.Where(c => c != picked.Card)));
            IPlayable second = CardPlayTestHelper.Pick(g);
            Assert.Contains(second, g.Player1.HandZone);
        }

        [Fact]
        public void Toru_JarsReleaseTheirOriginalMinions()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Hand(g, "CS2_120");
            CardPlayTestHelper.Hand(g, "CS2_029");
            CardPlayTestHelper.PlayFromHand(g, "TLC_841");
            IPlayable jar = Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TLC_841t");
            Assert.Equal(1, jar.Cost);
            Assert.Equal(0, ((Minion)jar).AttackDamage);
            Assert.Equal(1, ((Minion)jar).Health);
            CardPlayTestHelper.Play(g, jar);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", (Minion)jar);
            Minion released = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "CS2_120");
            Assert.Equal(2, released.AttackDamage);
            Assert.Equal(3, released.Health);
        }

        [Fact]
        public void IncredibleValue_OffersFourCostMinionsAndSetsBothStatsToSeven()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(g, "TOY_046");
            Assert.All(CardPlayTestHelper.ChoiceCards(g), card => { Assert.Equal(4, card.Cost); Assert.Equal(CardType.MINION, card.Type); });
            Minion selected = (Minion)CardPlayTestHelper.Pick(g);
            Assert.Equal(7, selected.AttackDamage);
            Assert.Equal(7, selected.Health);
            Assert.Equal(4, selected.Cost);
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(10, false)]
        public void WarsongGrunt_ReadiesOnlyAfterKillingItsDefender(int health, bool ready)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_168");
            enemy.Health = health;
            CardPlayTestHelper.Board(g.Player2, "CS2_200");
            Minion grunt = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_103");
            CardPlayTestHelper.Attack(g, grunt, enemy);
            Assert.Equal(ready, g.Player1.Options().Any(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == grunt));
        }

        [Fact]
        public void YoggInTheBox_CastsFiveNativeSpellsFromTheRestrictedPool()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, seed: 112);
            CardPlayTestHelper.Deck(g.Player1, "CS2_029", "CS2_023", "CS2_024", "CS2_025");
            g.Player1.Hero.Health = g.Player2.Hero.Health = 1000;
            int previous = g.IdEntityDic.Values.Max(p => p.Id);
            CardPlayTestHelper.PlayFromHand(g, "TOY_372");
            while (g.CurrentPlayer.Choice != null) CardPlayTestHelper.Pick(g);
            Spell[] generated = g.Player1.GraveyardZone.OfType<Spell>().Where(p => p.Id > previous && p.Card.Id != "TOY_372").ToArray();
            Assert.Equal(5, generated.Length);
            Assert.All(generated, spell => Assert.InRange(spell.Card.Cost, 5, int.MaxValue));
        }

        [Fact]
        public void Raza_ShufflesFiveZeroCostCopiesOfFriendlyDeaths()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            for (int i = 0; i < 5; i++)
            {
                Minion minion = CardPlayTestHelper.Board(g.Player1, "CS2_168");
                g.Player1.UsedMana = 0;
                CardPlayTestHelper.PlayFromHand(g, "EX1_161", minion);
            }
            CardPlayTestHelper.Deck(g.Player1);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "TOY_383");
            Assert.Equal(5, g.Player1.DeckZone.Count);
            Assert.All(g.Player1.DeckZone, card => { Assert.Equal("CS2_168", card.Card.Id); Assert.Equal(0, card.Cost); });
        }

        [Fact]
        public void PurifyingPower_SilencesBeforeBuffingEveryFriendlyMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion minion = CardPlayTestHelper.Board(g.Player1, "CS2_120");
            CardPlayTestHelper.PlayFromHand(g, "CS2_009", minion);
            CardPlayTestHelper.PlayFromHand(g, "TOY_384");
            Assert.True(minion.IsSilenced);
            Assert.Equal(3, minion.AttackDamage);
            Assert.Equal(5, minion.Health);
        }

        [Theory]
        [InlineData(7, false)]
        [InlineData(8, true)]
        public void Zarimi_GrantsAtMostOneExtraTurnAfterEightOtherDragons(int count, bool extra)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            for (int i = 0; i < count; i++)
            {
                g.Player1.UsedMana = 0;
                Minion dragon = (Minion)CardPlayTestHelper.PlayFromHand(g, "EX1_043");
                CardPlayTestHelper.PlayFromHand(g, "EX1_161", dragon);
            }
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "TOY_385");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(extra ? g.Player1 : g.Player2, g.CurrentPlayer);
            if (extra)
            {
                CardPlayTestHelper.PlayFromHand(g, "TOY_385");
                CardPlayTestHelper.EndTurn(g);
                Assert.Equal(g.Player2, g.CurrentPlayer);
            }
        }
    }

    public sealed class DragonDrawAndSummonEffectsTest
    {
        [Fact]
        public void ScaleReplica_DrawsLowestAndHighestCostDragons()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Deck(g.Player1, "NEW1_023", "EX1_572", "CS2_029");
            CardPlayTestHelper.PlayFromHand(g, "TOY_387");
            Assert.Equal(2, g.Player1.HandZone.Count);
            Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "NEW1_023");
            Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "EX1_572");
            Assert.Equal("CS2_029", Assert.Single(g.Player1.DeckZone).Card.Id);
        }

        [Fact]
        public void Goldbeard_SummonsAnAttackingCopyThenDestroysOnlyTheCopy()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "TOY_511");
            Minion pirate = (Minion)CardPlayTestHelper.PlayFromHand(g, "NEW1_025");
            Assert.Equal(29, g.Player2.Hero.Health);
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.Contains(pirate, g.Player1.BoardZone);
            Assert.Single(g.Player1.GraveyardZone, p => p.Card.Id == "NEW1_025");
        }

        [Fact]
        public void Watercannon_SummonsAPirateThatAttacksAfterTheHero()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "TOY_522");
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Equal(26, g.Player2.Hero.Health);
            Minion pirate = Assert.Single(g.Player1.BoardZone);
            Assert.Equal("TOY_522t", pirate.Card.Id);
            Assert.Equal(1, pirate.NumAttacksThisTurn);
            Assert.Equal(2, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void Nemsy_DrawsADemonAndSwapsPlacesWithTheDrawnEntity()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            IPlayable demon = CardPlayTestHelper.Deck(g.Player1, "EX1_306").Single();
            Minion nemsy = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_524");
            Assert.Contains(demon, g.Player1.HandZone);
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", nemsy);
            Assert.Contains(demon, g.Player1.BoardZone);
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TOY_524");
        }

        [Fact]
        public void TestingDummy_DealsEightDeathrattleDamageToEnemyMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            enemy.Health = 20;
            Minion dummy = (Minion)CardPlayTestHelper.PlayFromHand(g, "TOY_606");
            Assert.True(dummy.HasTaunt);
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", dummy);
            Assert.Equal(8, enemy.Damage);
            Assert.Equal(30, g.Player2.Hero.Health);
        }

        [Fact]
        public void OpalSpellstone_UpgradesAfterTwoHeroAttacksPerStage()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable stone = CardPlayTestHelper.Hand(g, "TOY_645");
            CardPlayTestHelper.PlayFromHand(g, "EX1_567");
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Equal("TOY_645", stone.Card.Id);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Equal("TOY_645t", stone.Card.Id);
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Equal("TOY_645t1", stone.Card.Id);
            CardPlayTestHelper.Clear(g.Player1.HandZone);
            g.Player1.HandZone.Add(stone);
            CardPlayTestHelper.Deck(g.Player1, "CS2_120", "CS2_168", "CS2_182");
            CardPlayTestHelper.Play(g, stone);
            Assert.Equal(3, g.Player1.HandZone.Count);
        }

        [Fact]
        public void FlyOffTheShelves_RepeatsOncePerHeldDragon()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            CardPlayTestHelper.Hand(g, "NEW1_023");
            CardPlayTestHelper.Hand(g, "EX1_572");
            CardPlayTestHelper.PlayFromHand(g, "TOY_714");
            Assert.Equal(3, enemy.Damage);
        }

        [Fact]
        public void SparklingPhial_DiscountsOnlyTheNextCardByActualDamage()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable first = CardPlayTestHelper.Hand(g, "CS2_200");
            IPlayable second = CardPlayTestHelper.Hand(g, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "TOY_800", g.Player2.Hero);
            Assert.Equal(28, g.Player2.Hero.Health);
            Assert.Equal(4, first.Cost);
            CardPlayTestHelper.Play(g, first);
            Assert.Equal(6, second.Cost);
            Assert.Equal(8, g.Player1.UsedMana);
        }

        [Theory]
        [InlineData(false, 5)]
        [InlineData(true, 2)]
        public void WoodlandWonders_HasConditionalCostAndSummonsTwoTauntBeetles(bool spellDamage, int cost)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            if (spellDamage) CardPlayTestHelper.Board(g.Player1, "EX1_284");
            IPlayable spell = CardPlayTestHelper.Hand(g, "TOY_804");
            Assert.Equal(cost, spell.Cost);
            CardPlayTestHelper.Play(g, spell);
            Minion[] beetles = g.Player1.BoardZone.Where(m => m.Card.Id == "TOY_804t").ToArray();
            Assert.Equal(2, beetles.Length);
            Assert.All(beetles, m => { Assert.Equal(2, m.AttackDamage); Assert.Equal(5, m.Health); Assert.True(m.HasTaunt); });
        }

        [Fact]
        public void Ensmallen_ReducesDeckMinionCostAndAttackButLeavesSpellsAlone()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable[] deck = CardPlayTestHelper.Deck(g.Player1, "CS2_200", "CS2_029").ToArray();
            CardPlayTestHelper.PlayFromHand(g, "TOY_805");
            Assert.Equal(5, deck[0].Cost);
            Assert.Equal(5, ((Minion)deck[0]).AttackDamage);
            Assert.Equal(7, ((Minion)deck[0]).Health);
            Assert.Equal(4, deck[1].Cost);
        }
    }

    public sealed class MechAndClassSynergiesTest
    {
        [Fact]
        public void ForgottenAnimatronic_DestroysALowerAttackMinionAtTurnEnd()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion low = CardPlayTestHelper.Board(g.Player2, "CS2_168");
            Minion high = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "TOY_820");
            CardPlayTestHelper.EndTurn(g);
            Assert.Contains(low, g.Player2.GraveyardZone);
            Assert.Contains(high, g.Player2.BoardZone);
        }

        [Theory]
        [InlineData(4, 1, 4)]
        [InlineData(5, 2, 0)]
        public void ShamblingZombietank_SpendsFiveCorpsesOnlyWhenAvailable(int corpses, int count, int left)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            g.Player1[GameTag.CORPSES] = corpses;
            CardPlayTestHelper.PlayFromHand(g, "TOY_827");
            Assert.Equal(count, g.Player1.BoardZone.Count);
            Assert.Equal(left, g.Player1[GameTag.CORPSES]);
            Assert.All(g.Player1.BoardZone, m => Assert.True(m.HasTaunt));
        }

        [Fact]
        public void MechaShark_FiresThreeDamageAfterAnotherMechIsSummoned()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(g, "TSC_054");
            CardPlayTestHelper.PlayFromHand(g, "GVG_006");
            Assert.Equal(27, g.Player2.Hero.Health);
        }

        [Fact]
        public void HelmetHermit_CannotAttackUntilSilenced()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion hermit = (Minion)CardPlayTestHelper.PlayFromHand(g, "TSC_065");
            CardPlayTestHelper.PassRound(g);
            Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == hermit);
            CardPlayTestHelper.PlayFromHand(g, "CS2_203", hermit);
            CardPlayTestHelper.Attack(g, hermit, g.Player2.Hero);
            Assert.Equal(26, g.Player2.Hero.Health);
        }

        [Fact]
        public void RajNazjan_DealsThePlayedSpellsCostToTheEnemyHero()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "TSC_073");
            CardPlayTestHelper.PlayFromHand(g, "CS2_023");
            Assert.Equal(27, g.Player2.Hero.Health);
        }

        [Fact]
        public void Kotori_RecastsAHolyBuffOnAnotherFriendlyMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion other = CardPlayTestHelper.Board(g.Player1, "CS2_120");
            Minion kotori = (Minion)CardPlayTestHelper.PlayFromHand(g, "TSC_074");
            CardPlayTestHelper.PlayFromHand(g, "CS2_092", kotori);
            Assert.Equal(6, kotori.AttackDamage);
            Assert.Equal(7, kotori.Health);
            Assert.Equal(6, other.AttackDamage);
            Assert.Equal(7, other.Health);
        }

        [Theory]
        [InlineData(2, 1)]
        [InlineData(3, 3)]
        public void CoilskarCommander_CountsSpellsCastWhileHeld(int casts, int count)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            IPlayable commander = CardPlayTestHelper.Hand(g, "TSC_609");
            for (int i = 0; i < casts; i++) CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.Play(g, commander);
            Assert.Equal(count, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal("TSC_609", m.Card.Id); Assert.True(m.HasTaunt); });
        }

        [Fact]
        public void QueenAzshara_OffersAllFourRelicsAfterThreeHeldSpellCasts()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable queen = CardPlayTestHelper.Hand(g, "TSC_641");
            for (int i = 0; i < 3; i++) CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.Play(g, queen);
            Assert.Equal(new[] { "TSC_641ta", "TSC_641tb", "TSC_641tc", "TSC_641td" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).OrderBy(x => x));
            IPlayable relic = CardPlayTestHelper.Pick(g, 1);
            Assert.Equal("TSC_641tb", relic.Card.Id);
            CardPlayTestHelper.Play(g, relic);
            IPlayable colossal = Assert.Single(g.Player1.HandZone);
            Assert.Equal(1, colossal.Cost);
            Assert.True(colossal.Card[GameTag.COLOSSAL] > 0);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Spellcoiler_RequiresASpellCastWhileHeld(bool cast)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable coiler = CardPlayTestHelper.Hand(g, "TSC_643");
            if (cast) CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.Play(g, coiler);
            Assert.Equal(cast, g.Player1.Choice != null);
            if (cast) Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.Equal(CardType.SPELL, c.Type));
        }

        [Fact]
        public void AzsharanMooncatcher_PutsASunkenCopyOnBottomAndTheSunkenBattlecryCopiesIt()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(g.Player1, "CS2_029", "CS2_023");
            CardPlayTestHelper.PlayFromHand(g, "TSC_644");
            Assert.Equal("TSC_644t", g.Player1.DeckZone[0].Card.Id);
            CardPlayTestHelper.PlayFromHand(g, "TSC_644t");
            Assert.Equal(3, g.Player1.BoardZone.Count);
            Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "TSC_644t"));
            Assert.All(g.Player1.BoardZone, m => Assert.True(m.HasDivineShield));
        }
    }
}
