// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class LothraxionTest
    {
        [Fact]
        public void Zai_CopiesTheLeftAndRightMostRemainingCardsInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Hand(game, "CS2_168");
            IPlayable zai = CardPlayTestHelper.Hand(game, "DMF_231");
            CardPlayTestHelper.Hand(game, "CS2_182");
            CardPlayTestHelper.Hand(game, "CS2_201");

            CardPlayTestHelper.Play(game, zai);

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_168"));
            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_201"));
        }

        [Fact]
        public void Zai_CopiesTheOnlyRemainingCardTwice()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Hand(game, "DMF_231");
            CardPlayTestHelper.Hand(game, "CS2_168");

            CardPlayTestHelper.Play(game, game.Player1.HandZone[0]);

            Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_168"));
        }

        [Fact]
        public void Lothraxion_GivesDivineShieldToRecruitsForTheRestOfTheGameAndClones()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.PlayFromHand(game, "DMF_240");
            CardPlayTestHelper.UseHeroPower(game);
            Assert.True(Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_101t").HasDivineShield);

            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.UseHeroPower(game);
            Minion[] recruits = game.Player1.BoardZone.Where(minion => minion.Card.Id == "CS2_101t").ToArray();
            Assert.Equal(2, recruits.Length);
            Assert.All(recruits, minion => Assert.True(minion.HasDivineShield));

            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PassRound(clone);
            CardPlayTestHelper.UseHeroPower(clone);
            Assert.Equal(3, CardPlayTestHelper.Count(clone.Player1.BoardZone, "CS2_101t"));
            Assert.All(clone.Player1.BoardZone.Where(minion => minion.Card.Id == "CS2_101t"),
                minion => Assert.True(minion.HasDivineShield));
        }

        [Fact]
        public void OccultConjurer_CopiesItsCurrentStats()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Entity.FromCard(game.Player1, Cards.FromId("EX1_287"), zone: game.Player1.SecretZone);
            Minion conjurer = (Minion)CardPlayTestHelper.Hand(game, "DMF_106");
            conjurer.AttackDamage += 2;
            conjurer.Health += 2;

            CardPlayTestHelper.Play(game, conjurer);

            Minion[] copies = game.Player1.BoardZone.Where(minion => minion.Card.Id == "DMF_106").ToArray();
            Assert.Equal(2, copies.Length);
            Assert.All(copies, copy =>
            {
                Assert.Equal(conjurer.AttackDamage, copy.AttackDamage);
                Assert.Equal(conjurer.Health, copy.Health);
            });
        }

        [Fact]
        public void HighExarchYrel_GainsAllFourKeywordsOnlyWithNoNeutralDeckCards()
        {
            Game restricted = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(restricted.Player1, "CS2_087", "CS2_093");
            Minion empowered = (Minion)CardPlayTestHelper.PlayFromHand(restricted, "DMF_241");
            Assert.True(empowered.IsRush);
            Assert.True(empowered.HasLifeSteal);
            Assert.True(empowered.HasTaunt);
            Assert.True(empowered.HasDivineShield);

            Game mixed = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(mixed.Player1, "CS2_182");
            Minion ordinary = (Minion)CardPlayTestHelper.PlayFromHand(mixed, "DMF_241");
            Assert.False(ordinary.IsRush);
            Assert.False(ordinary.HasLifeSteal);
            Assert.False(ordinary.HasTaunt);
            Assert.False(ordinary.HasDivineShield);
        }

        [Fact]
        public void Acrobatics_DrawsTwoMoreWhenBothInitialCardsArePlayedThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_182", "CS2_168", "CS2_168");

            CardPlayTestHelper.PlayFromHand(game, "DMF_249");
            IPlayable[] drawn = game.Player1.HandZone.ToArray();
            Assert.Equal(2, drawn.Length);
            CardPlayTestHelper.Play(game, drawn[0]);
            CardPlayTestHelper.Play(game, drawn[1]);

            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_201");
        }

        [Fact]
        public void Acrobatics_DoesNotKeepTheSecondDrawRequirementIntoTheNextTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "DMF_249");
            IPlayable[] drawn = game.Player1.HandZone.ToArray();
            Assert.Equal(2, drawn.Length);
            CardPlayTestHelper.Play(game, drawn[0]);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Play(game, drawn[1]);

            Assert.Empty(game.Player1.HandZone);
        }

        [Fact]
        public void Acrobatics_UnrelatedCardsDoNotCompleteTheDrawnPair()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            IPlayable unrelatedA = CardPlayTestHelper.Hand(game, "CS2_231");
            IPlayable unrelatedB = CardPlayTestHelper.Hand(game, "CS2_231");
            CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_182", "CS2_168", "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "DMF_249");
            CardPlayTestHelper.Play(game, unrelatedA);
            CardPlayTestHelper.Play(game, unrelatedB);
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Equal(2, game.Player1.DeckZone.Count);
            Assert.All(game.Player1.HandZone, p => Assert.Equal("CS2_168", p.Card.Id));
        }

        [Fact]
        public void Acrobatics_OverlappingInstancesCompleteTheirOwnPairs()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_182", "CS2_120", "CS2_119",
                "CS2_231", "CS2_231", "CS2_168", "DMF_249");
            CardPlayTestHelper.PlayFromHand(game, "DMF_249");
            CardPlayTestHelper.Play(game, game.Player1.HandZone.Single(p => p.Card.Id == "DMF_249"));
            CardPlayTestHelper.Play(game, game.Player1.HandZone.Single(p => p.Card.Id == "CS2_168"));
            Assert.Equal(4, game.Player1.HandZone.Count);
            foreach (IPlayable wisp in game.Player1.HandZone.Where(p => p.Card.Id == "CS2_231").ToArray())
                CardPlayTestHelper.Play(game, wisp);
            Assert.Equal(new[] { "CS2_119", "CS2_120", "CS2_182", "CS2_201" },
                game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id).ToArray());
            Assert.Empty(game.Player1.DeckZone);
        }

        [Fact]
        public void Acrobatics_PendingPairInCloneDoesNotCompleteTheOriginal()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_182", "CS2_231", "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "DMF_249");
            Game clone = game.Clone(resetRandomSeed: false);
            foreach (IPlayable wisp in clone.Player1.HandZone.ToArray()) CardPlayTestHelper.Play(clone, wisp);
            Assert.Equal(2, clone.Player1.HandZone.Count);
            Assert.Empty(clone.Player1.DeckZone);
            Assert.Equal(2, game.Player1.DeckZone.Count);
            Assert.All(game.Player1.HandZone, p => Assert.Equal("CS2_231", p.Card.Id));
        }

        [Fact]
        public void TicketMaster_ShufflesTicketsThatSummonPlushBearsWhenDrawn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.ClearDeck(game.Player1);
            Minion master = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_514");
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", master);

            Assert.Equal(3, game.Player1.DeckZone.Count);
            Assert.All(game.Player1.DeckZone, card => Assert.Equal("DMF_514t", card.Card.Id));
            CardPlayTestHelper.PlayFromHand(game, "ETC_075");

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "DMF_514t2"));
            Assert.Single(game.Player1.DeckZone);
        }

        [Fact]
        public void MalevolentStrike_CostsOneLessForEachCardAddedToTheDeck()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable added = Entity.FromCard(game.Player1, Cards.FromId("CS2_182"));
            game.Player1.DeckZone.Add(added);
            IPlayable strike = CardPlayTestHelper.Hand(game, "DMF_518");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            Assert.Equal(4, strike.Cost);
            Game clone = game.Clone(resetRandomSeed: false);
            Assert.Equal(4, clone.IdEntityDic[strike.Id].Cost);
            CardPlayTestHelper.Play(game, strike, target);

            Assert.Contains(target, game.Player2.GraveyardZone);
        }

        [Fact]
        public void FeatOfStrength_BuffsTheRandomTauntMinionInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion taunt = (Minion)CardPlayTestHelper.Hand(game, "CS2_121");
            IPlayable plain = CardPlayTestHelper.Hand(game, "CS2_168");
            int attack = taunt.AttackDamage;
            int health = taunt.Health;
            int plainAttack = ((Minion)plain).AttackDamage;
            int plainHealth = ((Minion)plain).Health;

            CardPlayTestHelper.PlayFromHand(game, "DMF_530");

            Assert.True(taunt.HasTaunt);
            Assert.Equal(attack + 5, taunt.AttackDamage);
            Assert.Equal(health + 5, taunt.Health);
            Assert.Equal(plainAttack, ((Minion)plain).AttackDamage);
            Assert.Equal(plainHealth, ((Minion)plain).Health);
        }

        [Fact]
        public void WhackAGnollHammer_BuffsTheOnlyFriendlyMinionAfterAHeroAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            Weapon hammer = (Weapon)CardPlayTestHelper.PlayFromHand(game, "DMF_705");
            int attack = minion.AttackDamage;
            int health = minion.Health;

            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

            Assert.Equal(attack + 1, minion.AttackDamage);
            Assert.Equal(health + 1, minion.Health);
            Assert.Equal(1, hammer.Durability);
        }

        [Fact]
        public void GrandTotemEysor_BuffsOtherTotemsInHandDeckAndBattlefield()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion handTotem = (Minion)CardPlayTestHelper.Hand(game, "AT_052");
            Minion deckTotem = (Minion)Assert.Single(CardPlayTestHelper.Deck(game.Player1, "AT_052"));
            Minion boardTotem = CardPlayTestHelper.Board(game.Player1, "AT_052");
            Minion eysor = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_709");

            int handAttack = handTotem.AttackDamage;
            int deckAttack = deckTotem.AttackDamage;
            int boardAttack = boardTotem.AttackDamage;
            CardPlayTestHelper.EndTurn(game);

            Assert.Equal(handAttack + 1, handTotem.AttackDamage);
            Assert.Equal(deckAttack + 1, deckTotem.AttackDamage);
            Assert.Equal(boardAttack + 1, boardTotem.AttackDamage);
            Assert.Equal(0, eysor.AttackDamage);
            Assert.Equal(4, eysor.Health);
        }
    }
}
