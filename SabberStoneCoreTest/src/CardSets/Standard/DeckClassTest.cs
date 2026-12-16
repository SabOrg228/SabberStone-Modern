// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DeckClassTest
	{
		private static string Code(params string[] ids) => DeckSerializer.Serialize(new Deck
		{
			HeroDbfId = Cards.HeroCard(CardClass.DEMONHUNTER).AssetId,
			Format = FormatType.FT_WILD,
			CardDbfIds = ids.GroupBy(id => Cards.FromId(id).AssetId).ToDictionary(g => g.Key, g => g.Count())
		}, false);

		[Theory]
		[InlineData("VAC_404")]
		[InlineData("WORK_017")]
		public void ArannaAllowsPriestVacationCardsOnEitherSide(string id)
		{
			string code = Code(id, "VAC_501", "SC_010", "END_004");
			GameConfig config = GameConfigBuilder.Create().SetPlayer1("A", code).SetPlayer2("B", code).Build();
			Assert.Contains(config.Player1Deck, c => c.Id == id);
			Assert.Contains(config.Player2Deck, c => c.Id == id);
		}

		[Theory]
		[InlineData("VAC_404", "CS2_182")]
		[InlineData("VAC_501", "CS2_004")]
		[InlineData("VAC_501", "VAC_957")]
		[InlineData("VAC_501", "VAC_424")]
		[InlineData("VAC_501", "VAC_501")]
		[InlineData("VAC_501", "VAC_409")]
		public void InvalidTouristImportsAreRejectedForBothPlayers(string first, string second)
		{
			string code = Code(first, second);
			Assert.Throws<ArgumentException>(() => GameConfigBuilder.Create().SetPlayer1("A", code));
			Assert.Throws<ArgumentException>(() => GameConfigBuilder.Create().SetPlayer2("B", code));
		}

		[Fact]
		public void WildGenerationExcludesClassicMirrors()
		{
			Assert.DoesNotContain(Cards.AllWild, c => c.Id.StartsWith("VAN_", StringComparison.Ordinal));
			Assert.DoesNotContain(Cards.Wild.Values.SelectMany(cards => cards), c => c.Id.StartsWith("VAN_", StringComparison.Ordinal));
			Assert.Contains(Cards.FromId("CS2_146"), Cards.AllWild);
			Assert.Equal("VAN_CS2_146", Cards.FromId("VAN_CS2_146").Id);
		}

		[Fact]
		public void BandRespectsRunesAndStartOfGameRestrictions()
		{
			for (int seed = 1; seed <= 64; seed++)
			{
				var game = new Game(new GameConfig
				{
					Player1HeroClass = CardClass.DEATHKNIGHT, Player2HeroClass = CardClass.MAGE,
					Player1Deck = new[] { "RLK_051", DeckRules.Etc }.Select(Cards.FromId).ToList(),
					Player2Deck = new List<Card>(), RandomSeed = seed, StartPlayer = 1,
					FormatType = FormatType.FT_WILD, Shuffle = false, SkipMulligan = true, Logging = false
				});
				game.StartGame();
				game.Player1.BaseMana = 10;
				CardPlayTestHelper.Play(game, game.Player1.HandZone.Single(c => c.Card.Id == DeckRules.Etc));
				Card[] cards = CardPlayTestHelper.ChoiceCards(game);
				Assert.Equal(3, cards.Length);
				Assert.All(cards, c =>
				{
					Assert.Equal(0, c[GameTag.COST_FROST] + c[GameTag.COST_UNHOLY]);
					Assert.Equal(0, c[GameTag.START_OF_GAME]);
					Assert.NotEqual("SW_050", c.Id);
				});
			}
		}

		[Fact]
		public void FourCostSummonsExcludeThreeRuneCards()
		{
			Assert.DoesNotContain(Cards.CostMinionCards(FormatType.FT_WILD)[4],
				c => c[GameTag.COST_BLOOD] + c[GameTag.COST_FROST] + c[GameTag.COST_UNHOLY] >= 3);
		}

		[Theory]
		[InlineData("CORE_DRG_024")]
		[InlineData("DRG_024")]
		public void SkyRaiderCannotGenerateEitherPrintingOfItself(string source)
		{
			for (int seed = 1; seed <= 128; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, seed: seed);
				CardPlayTestHelper.PlayFromHand(game, source);
				Card generated = Assert.Single(game.Player1.HandZone).Card;
				Assert.True(generated.IsRace(Race.PIRATE));
				Assert.DoesNotContain(generated.Id, new[] { "DRG_024", "CORE_DRG_024" });
			}
		}

		[Fact]
		public void VisibleSidequestDoesNotHideWindfuryLethal()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Clear(g.Player1.DeckZone);
			CardPlayTestHelper.PlayFromHand(g, "DRG_008");
			Assert.Single(g.Player1.SecretZone);
			g.Player1.UsedMana = 6;
			g.Player2.Hero.Damage = 18;
			for (int i = 0; i < 4; i++) CardPlayTestHelper.Board(g.Player2, "CS2_200");
			Minion ogre = CardPlayTestHelper.Board(g.Player1, "CS2_200");
			CardPlayTestHelper.PlayFromHand(g, "ULD_003");
			var p = g.Player1;
			Assert.Equal("CS2_039", CardPlayTestHelper.ChoiceCards(g)[0].Id);
			int id = p.Choice.Choices.Single(i => g.IdEntityDic[i].Card.Id == "CS2_039");
			Assert.True(g.Process(p.Options().OfType<ChooseTask>().Single(o => o.Choices.Single() == id)));
			CardPlayTestHelper.Play(g, Assert.Single(p.HandZone), ogre);
			CardPlayTestHelper.Attack(g, ogre, g.Player2.Hero);
			CardPlayTestHelper.Attack(g, ogre, g.Player2.Hero);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}
	}
}
