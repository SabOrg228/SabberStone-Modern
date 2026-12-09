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
	public class TransferStudentTest
	{
		private static Game NewGame(GameBoard board)
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				RandomSeed = 251952,
				Board = board,
				FormatType = FormatType.FT_WILD,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			return game;
		}

		[Theory]
		[InlineData(GameBoard.Stormwind, "SCH_199t")]
		[InlineData(GameBoard.Orgrimmar, "SCH_199t2")]
		[InlineData(GameBoard.Pandaria, "SCH_199t3")]
		[InlineData(GameBoard.Stranglethorn, "SCH_199t4")]
		[InlineData(GameBoard.Naxxramas, "SCH_199t5")]
		[InlineData(GameBoard.GoblinsVsGnomes, "SCH_199t6")]
		[InlineData(GameBoard.BlackrockMountain, "SCH_199t7")]
		[InlineData(GameBoard.GrandTournament, "SCH_199t8")]
		[InlineData(GameBoard.LeagueOfExplorersMuseum, "SCH_199t9")]
		[InlineData(GameBoard.OldGods, "SCH_199t10")]
		[InlineData(GameBoard.Karazhan, "SCH_199t11")]
		[InlineData(GameBoard.Gadgetzan, "SCH_199t12")]
		[InlineData(GameBoard.Ungoro, "SCH_199t13")]
		[InlineData(GameBoard.FrozenThrone, "SCH_199t14")]
		[InlineData(GameBoard.KoboldsAndCatacombs, "SCH_199t15")]
		[InlineData(GameBoard.Witchwood, "SCH_199t16")]
		[InlineData(GameBoard.Boomsday, "SCH_199t17")]
		[InlineData(GameBoard.RastakhansRumble, "SCH_199t18")]
		[InlineData(GameBoard.RiseOfShadows, "SCH_199t19")]
		[InlineData(GameBoard.UldumStatue, "SCH_199t20")]
		[InlineData(GameBoard.DescentOfDragons, "SCH_199t21")]
		[InlineData(GameBoard.AshesOfOutland, "SCH_199t22")]
		[InlineData(GameBoard.Scholomance, "SCH_199t23")]
		[InlineData(GameBoard.LeagueOfExplorersExcavation, "SCH_199t24")]
		[InlineData(GameBoard.UldumWindmill, "SCH_199t25")]
		[InlineData(GameBoard.DarkmoonFaire, "SCH_199t26")]
		[InlineData(GameBoard.Barrens, "SCH_199t27")]
		[InlineData(GameBoard.UnitedInStormwind, "SCH_199t28")]
		[InlineData(GameBoard.AlteracValley, "SCH_199t29")]
		[InlineData(GameBoard.SunkenCity, "SCH_199t30")]
		[InlineData(GameBoard.CastleNathria, "SCH_199t31")]
		[InlineData(GameBoard.MarchOfTheLichKing, "SCH_199t32")]
		[InlineData(GameBoard.FestivalOfLegends, "SCH_199t33")]
		[InlineData(GameBoard.Titans, "SCH_199t34")]
		[InlineData(GameBoard.Badlands, "SCH_199t35")]
		[InlineData(GameBoard.WhizbangsWorkshop, "SCH_199t36")]
		[InlineData(GameBoard.YearOfTheRaptor, "SCH_199t37")]
		[InlineData(GameBoard.YearOfTheScarab, "SCH_199t38")]
		public void BoardSelectsOneNativeFormBeforePlay(GameBoard board, string form)
		{
			Game game = NewGame(board);
			IPlayable student = CardPlayTestHelper.Hand(game, "SCH_199");
			Assert.Equal(form, student.Card.Id);

			CardPlayTestHelper.Play(game, student);

			Assert.Equal(form, student.Card.Id);
			Assert.Equal(board == GameBoard.OldGods ? 0 : 8, game.Player1.RemainingMana);
			Assert.Same(game.Player1.BoardZone, student.Zone);
		}

		[Fact]
		public void OrgrimmarBattlecryDealsTwoAndCloneUsesSameBoard()
		{
			Game game = NewGame(GameBoard.Orgrimmar);
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PlayFromHand(clone, "SCH_199", clone.Player2.Hero);

			Assert.Equal(28, clone.Player2.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(8, clone.Player1.RemainingMana);
		}

		[Fact]
		public void OutlandAwakensAfterTwoTurnsAndDamagesTwoDifferentMinions()
		{
			Game game = NewGame(GameBoard.AshesOfOutland);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion student = FixtureGameBuilder.PlayMinion(game, "SCH_199");
			Assert.True(student.Untouchable);
			CardPlayTestHelper.PassRound(game);
			Assert.True(student.Untouchable);
			Assert.Equal(5, first.Health);
			Assert.Equal(5, second.Health);
			CardPlayTestHelper.PassRound(game);
			Assert.False(student.Untouchable);
			Assert.Equal(2, first.Health);
			Assert.Equal(2, second.Health);
		}

		[Fact]
		public void DarkmoonFormCorruptsToFourFourAfterHigherCostCard()
		{
			Game game = NewGame(GameBoard.DarkmoonFaire);
			IPlayable student = CardPlayTestHelper.Hand(game, "SCH_199");
			Assert.Equal("SCH_199t26", student.Card.Id);

			FixtureGameBuilder.PlayMinion(game, "CS2_182");

			Minion corrupted = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal("SCH_199t26t", corrupted.Card.Id);
			Assert.Equal((4, 4, 2), (corrupted.AttackDamage, corrupted.Health, corrupted.Cost));
			CardPlayTestHelper.Play(game, corrupted);
			Assert.Equal(4, game.Player1.RemainingMana);
		}

		[Theory]
		[InlineData(GameBoard.SunkenCity, CardSet.THE_SUNKEN_CITY)]
		[InlineData(GameBoard.CastleNathria, CardSet.REVENDRETH)]
		[InlineData(GameBoard.MarchOfTheLichKing, CardSet.RETURN_OF_THE_LICH_KING)]
		[InlineData(GameBoard.FestivalOfLegends, CardSet.BATTLE_OF_THE_BANDS)]
		[InlineData(GameBoard.Titans, CardSet.TITANS)]
		[InlineData(GameBoard.Badlands, CardSet.WILD_WEST)]
		[InlineData(GameBoard.WhizbangsWorkshop, CardSet.WHIZBANGS_WORKSHOP)]
		[InlineData(GameBoard.YearOfTheRaptor, CardSet.EMERALD_DREAM, CardSet.THE_LOST_CITY, CardSet.TIME_TRAVEL)]
		[InlineData(GameBoard.YearOfTheScarab, CardSet.CATACLYSM, CardSet.ESCAPEFROM_VIOLET_HOLD, CardSet.BE)]
		public void ModernFormDiscoversFromItsExpansionOrYear(GameBoard board, params CardSet[] sets)
		{
			Game game = NewGame(board);
			FixtureGameBuilder.PlayMinion(game, "SCH_199");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Contains(card.Set, sets));
			ChooseTask choice = game.Player1.Options().OfType<ChooseTask>().First();
			Assert.True(game.Process(choice));
			Assert.Contains(Assert.Single(game.Player1.HandZone).Card, offers);
		}
	}
}
