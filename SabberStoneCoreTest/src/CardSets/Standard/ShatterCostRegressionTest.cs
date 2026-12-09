// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ShatterCostRegressionTest
	{
		[Fact]
		public void FirstTurnDraw_SplitsBeforeTheFirstOptions()
		{
			var deck = Enumerable.Repeat(Cards.FromId(MinionPlayFixture.Raider), 30).ToList();
			deck[3] = deck[26] = Cards.FromId("CATA_479");
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.PALADIN, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck, Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false, Logging = false
			});
			game.StartGame();
			Assert.Equal(new[] { "CATA_479t", MinionPlayFixture.Raider, MinionPlayFixture.Raider, MinionPlayFixture.Raider, "CATA_479t2" },
				game.Player1.HandZone.Select(p => p.Card.Id));
			Assert.NotEmpty(game.Player1.Options());
		}

		[Theory]
		[InlineData(false, false)]
		[InlineData(true, false)]
		[InlineData(false, true)]
		[InlineData(true, true)]
		public void BrightEyedScout_SetCost_SurvivesSplittingAndRecombination(bool history, bool reduceAfterSet)
		{
			Game game = FixtureGameBuilder.NewGame().Clone(resetRandomSeed: false, history: history);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, "CATA_479");
			FixtureGameBuilder.PlayMinion(game, "UNG_113");
			IPlayable[] halves = game.Player1.HandZone.Where(p => p.Card[GameTag.SHATTERED] == 1).ToArray();
			Assert.Equal(2, halves.Length);
			Assert.All(halves, half => Assert.Equal(5, half.Cost));
			if (reduceAfterSet)
			{
				FixtureGameBuilder.PlayMinion(game, "BRM_028"); // Emperor Thaurissan: SET 5, then reduce by 1 on each half.
				CardPlayTestHelper.PassRound(game);
				Assert.All(halves, half => Assert.Equal(4, half.Cost));
			}
			Game source = game;
			game = game.Clone(resetRandomSeed: false, history: history);
			Assert.Equal(source.Hash(), game.Hash());
			CardPlayTestHelper.Play(game, Assert.Single(game.Player1.HandZone, p => p.Card.Id == MinionPlayFixture.Raider));
			IPlayable combined = Assert.Single(game.Player1.HandZone, p => p.Card.Type == CardType.SPELL);
			Assert.Equal("CATA_479", combined.Card.Id);
			Assert.Equal(reduceAfterSet ? 4 : 5, combined.Cost);
			Assert.Equal(2, source.Player1.HandZone.Count(p => p.Card[GameTag.SHATTERED] == 1));
		}

		[Fact]
		public void BrightEyedScout_SetCost_StaysAfterTheAuraLeaves()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion apprentice = FixtureGameBuilder.PlayMinion(game, "EX1_608");
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, "CATA_479");
			FixtureGameBuilder.PlayMinion(game, "UNG_113");
			Assert.All(game.Player1.HandZone.Where(p => p.Card[GameTag.SHATTERED] == 1), half => Assert.Equal(4, half.Cost));
			CardPlayTestHelper.Play(game, Assert.Single(game.Player1.HandZone, p => p.Card.Id == MinionPlayFixture.Raider));
			IPlayable combined = Assert.Single(game.Player1.HandZone);
			Assert.Equal(4, combined.Cost);
			FixtureGameBuilder.Kill(game, apprentice);
			Assert.Equal(5, combined.Cost);
		}

		[Fact]
		public void TemporaryCostReduction_ExpiresOnBothHalvesAfterTheyCombine()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			IPlayable root = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Raider, "CATA_479").Last();
			// Fixture: a temporary instance of the native Thaurissan cost effect on the deck card.
			Cards.FromId("BRM_028e").Power.Enchant.Effects[0].ApplyTo(root, true);
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			IPlayable[] halves = game.Player1.HandZone.Where(p => p.Card[GameTag.SHATTERED] == 1).ToArray();
			Assert.Equal(2, halves.Length);
			Assert.All(halves, half => Assert.Equal(3, half.Cost));
			for (int i = 0; i < 2; i++)
				CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == MinionPlayFixture.Raider));
			IPlayable combined = Assert.Single(game.Player1.HandZone);
			Assert.Equal(2, combined.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, combined.Cost);
		}

		[Theory]
		[InlineData("CATA_479")]
		[InlineData("CATA_134")]
		[InlineData("CATA_489")]
		public void FarSight_DiscountsBothHalves_AndClonePaysTheDiscount(string cardId)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			IPlayable original = Assert.Single(CardPlayTestHelper.Deck(game.Player1, cardId));
			CardPlayTestHelper.PlayFromHand(game, "CS2_053");

			IPlayable first = Assert.Single(game.Player1.HandZone, p => p.Card.Id == cardId + "t");
			IPlayable second = Assert.Single(game.Player1.HandZone, p => p.Card.Id == cardId + "t2");
			Assert.Same(original, first);
			Assert.Equal(1, first.Cost);
			Assert.Equal(1, second.Cost);
			Assert.Equal(new[] { cardId + "t", MinionPlayFixture.Raider, cardId + "t2" },
				game.Player1.HandZone.Select(p => p.Card.Id));

			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable clonedSecond = clone.IdEntityDic[second.Id];
			Assert.Equal(1, clonedSecond.Cost);
			int manaBefore = clone.Player1.RemainingMana;
			CardPlayTestHelper.Play(clone, clonedSecond);
			Assert.Equal(manaBefore - 1, clone.Player1.RemainingMana);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(1, second.Cost);
		}

		[Theory]
		[InlineData(0, 0)] // Both reductions survive immediate recombination: 4 - 3 - 3.
		[InlineData(9, 1)] // Only the discounted left half fits.
		public void FarSight_EmptyOrNearlyFullHand_PreservesTheDiscount(int fillers, int cost)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			for (int i = 0; i < fillers; i++) CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, "CATA_479");
			CardPlayTestHelper.PlayFromHand(game, "CS2_053");
			IPlayable spell = Assert.Single(game.Player1.HandZone, p => p.Card.Type == CardType.SPELL);
			Assert.Equal(fillers == 0 ? "CATA_479" : "CATA_479t", spell.Card.Id);
			Assert.Equal(fillers + 1, game.Player1.HandZone.Count);
			Assert.Equal(cost, spell.Cost);
		}

		[Fact]
		public void SkullOfGuldan_DirectCostEffect_ReachesBothHalves()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Raider, MinionPlayFixture.Raider, "CATA_489");
			CardPlayTestHelper.PlayFromHand(game, "BT_601"); // Rightmost card: Outcast, real six mana.
			IPlayable[] halves = game.Player1.HandZone.Where(p => p.Card[GameTag.SHATTERED] == 1).ToArray();
			Assert.Equal(2, halves.Length);
			Assert.All(halves, half => Assert.Equal(1, half.Cost));
		}

		[Fact]
		public void FarSight_AuraIsAppliedOnce_AndRemovedFromBothHalves()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion apprentice = FixtureGameBuilder.PlayMinion(game, "VAN_EX1_608");
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Deck(game.Player1, "CATA_489");
			CardPlayTestHelper.PlayFromHand(game, "CS2_053");
			IPlayable[] halves = game.Player1.HandZone.Where(p => p.Card[GameTag.SHATTERED] == 1).ToArray();
			Assert.Equal(2, halves.Length);
			Assert.All(halves, half => Assert.Equal(0, half.Cost));
			FixtureGameBuilder.Kill(game, apprentice);
			Assert.All(halves, half => Assert.Equal(1, half.Cost));
		}
	}
}
