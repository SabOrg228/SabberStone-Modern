// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class TotemcarverTest
    {
        [Theory]
        [InlineData("JAM_012t", "ETC_105")]
        [InlineData("JAM_012t2", "EX1_575")]
        [InlineData("JAM_012t3", "EX1_565")]
        [InlineData("JAM_012t4", "JAM_010")]
        public void Totemcarver_FormsSummonTheirTotem(string id, string totem)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(g, id);
            Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == totem);
        }

        [Fact]
        public void Totemcarver_ChangesInHandAndKeepsEnchantments()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            IPlayable card = CardPlayTestHelper.Hand(g, "JAM_012");
            Assert.Contains(card.Card.Id, new[] { "JAM_012t", "JAM_012t2", "JAM_012t3", "JAM_012t4" });
            CardPlayTestHelper.PlayFromHand(g, "CFM_305");
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.Play(g, card);
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.Equal(4, ((Minion)card).AttackDamage);
            Assert.Equal(3, ((Minion)card).Health);
        }

        [Fact]
        public void Risa_ReturnsAfterHeroAttackAndCostsOne()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable risa = CardPlayTestHelper.PlayFromHand(g, "JAM_019");
            CardPlayTestHelper.UseHeroPower(g);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Contains(risa, g.Player1.HandZone);
            Assert.Equal(1, risa.Cost);
        }

        [Theory]
        [InlineData(1, 4, 1, true, false)]
        [InlineData(2, 2, 3, false, true)]
        public void Fanboy_ChooseOneGivesExactBuff(int choice, int attack, int health, bool rush, bool lifesteal)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "JAM_027", target, choice);
            Assert.Equal(attack, target.AttackDamage);
            Assert.Equal(health, target.Health);
            Assert.Equal(rush, target.IsRush);
            Assert.Equal(lifesteal, target.HasLifeSteal);
        }

        [Fact]
        public void Malygos_DrawsOnlySpellsUntilFull()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat("CS2_029", 12).Prepend("CS2_168").ToArray());
            CardPlayTestHelper.PlayFromHand(g, "LEG_CS3_034");
            Assert.Equal(10, g.Player1.HandZone.Count);
            Assert.All(g.Player1.HandZone, p => Assert.Equal(CardType.SPELL, p.Card.Type));
            Assert.Equal(3, g.Player1.DeckZone.Count);
        }

        [Fact]
        public void Malygos_StopsDrawingWhenAgonyKillsTheHero()
        {
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(game.Player1, "ONY_034t", "CS2_029");
            game.Player1.Hero.Damage = 29;
            game.SetRandomSeed(1);

            CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_034");

            Assert.Equal(PlayState.LOST, game.Player1.PlayState);
            Assert.Equal("CS2_029", Assert.Single(game.Player1.DeckZone).Card.Id);
            Assert.Empty(game.Player1.HandZone);
        }

        [Fact]
        public void Malygos_CorruptedBloodUnderImmuneHeroStopsAtTheDrawCap()
        {
            // An immune hero survives the 3 damage of each Corrupted Blood, and every blood shuffles two
            // copies back into the deck it is drawn from: neither the deck nor the hand ends the chain
            // . The action resolves 1000 draw attempts: 980 bloods and 20 empty
            // decks, then the draw cap stops it and the game stays playable.
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(game.Player1, "TRL_541t", "TRL_541t");
            game.Player1.Hero.IsImmune = true;

            CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_034");

            Assert.Equal(980, game.Player1.SetasideZone.Count);
            Assert.Equal(20, game.Player1.Hero.Fatigue);
            Assert.Equal(60, game.Player1.DeckZone.Count);
            Assert.Equal(State.RUNNING, game.State);
        }

        [Fact]
        public void HeartStrike_DealsThreeAndGainsOneCorpseOnKill()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_120");
            int corpses = g.Player1[GameTag.CORPSES];
            CardPlayTestHelper.PlayFromHand(g, "LEG_RLK_034", target);
            Assert.Contains(target, g.Player2.GraveyardZone);
            Assert.Equal(corpses + 1, g.Player1[GameTag.CORPSES]);
        }

        [Fact]
        public void PlaguedGrain_AddsCorpsesAndFourCastWhenDrawnCrates()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.Deck(g.Player1);
            int corpses = g.Player1[GameTag.CORPSES];
            CardPlayTestHelper.PlayFromHand(g, "LEG_RLK_039");
            Assert.Equal(corpses + 4, g.Player1[GameTag.CORPSES]);
            Assert.Equal(4, g.Player1.DeckZone.Count);
            Assert.All(g.Player1.DeckZone, p => Assert.Equal("RLK_039t", p.Card.Id));
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(4, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal(2, m.AttackDamage); Assert.Equal(2, m.Health); });
            Assert.Empty(g.Player1.DeckZone);
        }

        [Fact]
        public void Perjury_DiscoversAnotherClassSecretAtNextTurnStart()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "MAW_018");
            Assert.Single(g.Player1.SecretZone);
            CardPlayTestHelper.PassRound(g);
            Card[] options = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, options.Length);
            Assert.All(options, c => { Assert.True(c.IsSecret); Assert.NotEqual(CardClass.ROGUE, c.Class); });
            Card chosen = CardPlayTestHelper.Pick(g).Card;
            Assert.Equal(chosen.Id, Assert.Single(g.Player1.SecretZone).Card.Id);
        }

        [Fact]
        public void ClearConscience_ElusiveOnlyOnOpponentsTurnAndSilenceRemovesIt()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "MAW_021", target);
            Assert.Equal(4, target.AttackDamage);
            Assert.Equal(4, target.Health);
            Assert.False(target.CantBeTargetedBySpells);
            CardPlayTestHelper.EndTurn(g);
            IPlayable fireball = CardPlayTestHelper.Hand(g, "CS2_029", g.Player2);
            Assert.Null(CardPlayTestHelper.PlayOption(g, fireball, target));
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_203", target);
            CardPlayTestHelper.EndTurn(g);
            Assert.NotNull(CardPlayTestHelper.PlayOption(g, fireball, target));
        }

        [Fact]
        public void ClearConscience_StillWorksWhenHistoryIsDisabled()
        {
            Game g = new Game(new GameConfig
            {
                StartPlayer = 1, RandomSeed = 251952, FormatType = FormatType.FT_WILD,
                Player1HeroClass = CardClass.PRIEST, Player2HeroClass = CardClass.MAGE,
                Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
                FillDecks = false, Shuffle = false, History = false, Logging = false
            });
            g.StartGame();
            CardPlayTestHelper.Clear(g.Player1.HandZone);
            CardPlayTestHelper.Clear(g.Player2.HandZone);
            g.Player1.BaseMana = g.Player2.BaseMana = 10;
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "MAW_021", target);
            CardPlayTestHelper.EndTurn(g);
            Assert.True(target.CantBeTargetedBySpells);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.True(clone.Player1.BoardZone[0].CantBeTargetedBySpells);
            CardPlayTestHelper.EndTurn(clone);
            CardPlayTestHelper.PlayFromHand(clone, "CS2_203", clone.Player1.BoardZone[0]);
            CardPlayTestHelper.EndTurn(clone);
            Assert.False(clone.Player1.BoardZone[0].CantBeTargetedBySpells);
            Assert.True(target.CantBeTargetedBySpells);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void Attorney_ChooseOneSilencesOrGrantsTemporaryImmune(int choice)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_121");
            CardPlayTestHelper.PlayFromHand(g, "MAW_025", target, choice);
            Assert.Equal(choice == 1, target.IsSilenced);
            Assert.Equal(choice == 2, target.IsImmune);
            CardPlayTestHelper.EndTurn(g);
            Assert.False(target.IsImmune);
        }

        [Fact]
        public void Jailer_DestroysDeckAndGainsSilenceableImmune()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(g.Player1, "CS2_029", "CS2_168");
            Minion jailer = (Minion)CardPlayTestHelper.PlayFromHand(g, "MAW_034");
            Assert.Empty(g.Player1.DeckZone);
            Assert.True(jailer.IsImmune);
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_203", jailer);
            Assert.False(jailer.IsImmune);
        }

        [Fact]
        public void Dorian_CopiesDrawnMinionAsOneOneCostingOne()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "MIS_026");
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "CS2_023");
            Minion[] drawn = g.Player1.HandZone.OfType<Minion>().ToArray();
            Assert.Equal(2, drawn.Length);
            Assert.Equal(4, drawn[0].AttackDamage);
            Assert.Equal(5, drawn[0].Health);
            Assert.Equal(1, drawn[1].AttackDamage);
            Assert.Equal(1, drawn[1].Health);
            Assert.Equal(1, drawn[1].Cost);
        }

        [Fact]
        public void DarkmoonMagician_CastsSpellCostingOneMore()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "MIS_303");
            var castCosts = new System.Collections.Generic.List<int>();
            g.TriggerManager.SpellCastResolvedTrigger += p => castCosts.Add(((IPlayable)p).Card.Cost);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", target);
            Assert.Equal(2, castCosts.Count);
            Assert.Contains(1, castCosts);
            Assert.Contains(0, castCosts);
        }

        [Fact]
        public void DelayedProduct_SummonsChosenMinionAndWakesAfterTwoTurns()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(g, "MIS_305");
            Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.True(c.Cost >= 8));
            string selected = CardPlayTestHelper.Pick(g).Card.Id;
            Minion product = Assert.Single(g.Player1.BoardZone);
            Assert.Equal(selected, product.Card.Id);
            Assert.True(product.Untouchable);
            CardPlayTestHelper.PassRound(g);
            Assert.True(product.Untouchable);
            CardPlayTestHelper.PassRound(g);
            Assert.False(product.Untouchable);
        }

        [Fact]
        public void ProductNine_RecastsSecretThatTriggeredBeforeItEnteredHand()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "EX1_610");
            CardPlayTestHelper.EndTurn(g);
            Minion attacker = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.Attack(g, attacker, g.Player1.Hero);
            Assert.Empty(g.Player1.SecretZone);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "MIS_914");
            Assert.Equal("EX1_610", Assert.Single(g.Player1.SecretZone).Card.Id);
        }

        [Fact]
        public void ProductNine_DoesNotRecastAnUntriggeredDestroyedSecret()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "EX1_610");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "OG_254");
            Assert.Empty(g.Player1.SecretZone);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "MIS_914");
            Assert.Empty(g.Player1.SecretZone);
        }

        [Fact]
        public void RevealedSecretHistory_CloneDoesNotShareMutableHistory()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "EX1_610");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.Attack(g, CardPlayTestHelper.Board(g.Player2, "CS2_182"), g.Player1.Hero);
            CardPlayTestHelper.EndTurn(g);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Single(clone.Player1.RevealedSecretCards);
            clone.Player1.RevealedSecretCards.Clear();
            CardPlayTestHelper.PlayFromHand(g, "MIS_914");
            Assert.Single(g.Player1.SecretZone);
            CardPlayTestHelper.PlayFromHand(clone, "MIS_914");
            Assert.Empty(clone.Player1.SecretZone);
            Assert.Single(g.Player1.RevealedSecretCards);
        }

        [Fact]
        public void DelayedProduct_OpenChoiceCloneResolvesIndependently()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(g, "MIS_305");
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Pick(clone);
            Assert.True(Assert.Single(clone.Player1.BoardZone).Untouchable);
            Assert.Empty(g.Player1.BoardZone);
            CardPlayTestHelper.Pick(g);
            CardPlayTestHelper.PassRound(clone);
            CardPlayTestHelper.PassRound(clone);
            Assert.False(Assert.Single(clone.Player1.BoardZone).Untouchable);
            Assert.True(Assert.Single(g.Player1.BoardZone).Untouchable);
        }

        [Fact]
        public void BlazingTransmutation_TransformsToChosenCostPlusOneMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_120");
            int position = target.ZonePosition;
            CardPlayTestHelper.PlayFromHand(g, "NX2_008", target);
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(g).Length);
            Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.Equal(3, c.Cost));
            string id = CardPlayTestHelper.Pick(g).Card.Id;
            Assert.Equal(id, g.Player2.BoardZone[position].Card.Id);
            Assert.Empty(g.Player1.HandZone);
        }

        [Theory]
        [InlineData(false, 2)]
        [InlineData(true, 3)]
        public void PlagueEruption_UsesDiscardHistory(bool discard, int damage)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            if (discard)
            {
                CardPlayTestHelper.Hand(g, "CS2_029");
                CardPlayTestHelper.PlayFromHand(g, "EX1_308", g.Player2.Hero);
            }
            g.Player1.UsedMana = 0;
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "NX2_017");
            Assert.Equal(damage, target.Damage);
        }

        [Fact]
        public void PlagueEruption_DiscardBonusIsASecondDamageWave()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Hand(g, "CS2_029");
            CardPlayTestHelper.PlayFromHand(g, "EX1_308", g.Player2.Hero);
            Minion shield = CardPlayTestHelper.Board(g.Player2, "EX1_020");
            CardPlayTestHelper.PlayFromHand(g, "NX2_017");
            Assert.False(shield.HasDivineShield);
            Assert.Equal(1, shield.Damage);
        }

        [Fact]
        public void PlagueEruption_SpellDamageAppliesToBothWaves()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Hand(g, "CS2_029");
            CardPlayTestHelper.PlayFromHand(g, "EX1_308", g.Player2.Hero);
            CardPlayTestHelper.Board(g.Player1, "EX1_284");
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_200");
            CardPlayTestHelper.PlayFromHand(g, "NX2_017");
            Assert.Equal(5, target.Damage);
        }

        [Theory]
        [InlineData(2, false)]
        [InlineData(3, true)]
        public void FelscaleEvoker_CountsSpellsWhileHeldAndExcludesItself(int spells, bool summon)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(g.Player1, "NX2_026", "EX1_306");
            IPlayable evoker = CardPlayTestHelper.Hand(g, "NX2_026");
            for (int i = 0; i < spells; i++) CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.Play(g, evoker);
            Assert.Equal(summon ? 2 : 1, g.Player1.BoardZone.Count);
            Assert.Equal(summon, g.Player1.BoardZone.Any(m => m.Card.Id == "EX1_306"));
            Assert.Contains(g.Player1.DeckZone, p => p.Card.Id == "NX2_026");
        }

        [Fact]
        public void FelscaleEvoker_HandCopyRetainsItsCompletedCondition()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
            CardPlayTestHelper.Hand(g, "NX2_026");
            for (int i = 0; i < 3; i++) CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.Deck(g.Player2, "EX1_306");
            CardPlayTestHelper.PlayFromHand(g, "CS2_003");
            CardPlayTestHelper.Play(g, Assert.Single(g.Player2.HandZone, p => p.Card.Id == "NX2_026"));
            Assert.Contains(g.Player2.BoardZone, m => m.Card.Id == "EX1_306");
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "NX2_026");
        }
    }
}


