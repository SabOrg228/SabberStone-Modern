// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// bottom and order of the deck. Observed behavior in Power.log:
	/// deck cards are shown as SETASIDE copies linked to the original (LINKED_ENTITY); the pick acts on the original.
	/// The engine's top of the deck is the last index (DeckZone.TopCard), the bottom is index 0.
	/// Every effect goes through Options() -> PLAY_CARD / CHOOSE -> Game.Process.
	/// </summary>
	public class DeckOrderTest
	{
		private const int FireSpellSchool = 2;

		private static Game NewGame(CardClass p1 = CardClass.MAGE) => FixtureGameBuilder.NewGame(p1);

		private static string[] DeckIds(Controller c) => c.DeckZone.Select(p => p.Card.Id).ToArray();

		/// <summary>The deck originals behind the options of the current choice.</summary>
		private static List<IPlayable> Originals(Game game) =>
			game.CurrentPlayer.Choice.Choices
				.Select(id => game.IdEntityDic[game.IdEntityDic[id][GameTag.LINKED_ENTITY]]).ToList();

		// ---------------------------------------------------------------- WW_092

		[Fact]
		public void Fracking_ShowsTheBottomThree_DrawsThePick_AndDestroysTheOthers()
		{
			Game game = NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172", "EX1_015", "CS2_106");
			int drawn = game.Player1.NumCardsDrawnThisTurn;

			CardPlayTestHelper.PlayFromHand(game, "WW_092");
			List<IPlayable> shown = Originals(game);
			Assert.Equal(new[] { deck[0], deck[1], deck[2] }.OrderBy(p => p.Id), shown.OrderBy(p => p.Id));
			Assert.All(game.Player1.Choice.Choices, id => Assert.Equal(Zone.SETASIDE, game.IdEntityDic[id].Zone.Type));

			IPlayable pick = shown[1];
			CardPlayTestHelper.Pick(game, 1);
			Assert.Single(game.Player1.HandZone);
			Assert.Same(pick, game.Player1.HandZone[0]);
			Assert.Equal(drawn + 1, game.Player1.NumCardsDrawnThisTurn);
			Assert.All(shown.Where(p => p != pick), p => Assert.Contains(p, game.Player1.GraveyardZone));
			Assert.Equal(new[] { "EX1_015", "CS2_106" }, DeckIds(game.Player1));
		}

		[Fact]
		public void Fracking_KeepsDuplicateOptions()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_120", "CS2_106");
			CardPlayTestHelper.PlayFromHand(game, "WW_092");
			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			Assert.Equal(2, CardPlayTestHelper.ChoiceCards(game).Count(c => c.Id == "CS2_182"));
		}

		[Fact]
		public void Fracking_WithTwoCards_ShowsTwo()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "WW_092");
			Assert.Equal(2, game.Player1.Choice.Choices.Count);
			CardPlayTestHelper.Pick(game, 0);
			Assert.Empty(game.Player1.DeckZone);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------------------------------------------------------- TIME_701

		[Fact]
		public void Waveshaping_DiscoversDistinctDeckCards_DrawsThePick_AndPutsTheOthersOnTheBottom()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_120", "CS2_172", "EX1_015", "CS2_106", "CS2_106");
			CardPlayTestHelper.PlayFromHand(game, "TIME_701");
			List<IPlayable> shown = Originals(game);
			Assert.Equal(3, shown.Count);
			Assert.Equal(3, shown.Select(p => p.Card.Id).Distinct().Count());

			IPlayable pick = shown[0];
			CardPlayTestHelper.Pick(game, 0);
			Assert.Same(pick, game.Player1.HandZone.Single());
			Assert.Equal(6, game.Player1.DeckZone.Count);
			var bottom = new HashSet<IPlayable> { game.Player1.DeckZone[0], game.Player1.DeckZone[1] };
			Assert.Equal(new HashSet<IPlayable>(shown.Skip(1)), bottom);
		}

		// ---------------------------------------------------------------- SCH_259

		private static Weapon EquipSphere(Game game)
		{
			CardPlayTestHelper.PlayFromHand(game, "SCH_259");
			Assert.Equal("SCH_259", game.Player1.Hero.Weapon.Card.Id);
			return game.Player1.Hero.Weapon;
		}

		[Fact]
		public void Sphere_AtTheStartOfTurn_ShowsTheTopCard_BeforeTheDraw()
		{
			Game game = NewGame(CardClass.WARRIOR);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172", "EX1_015");
			EquipSphere(game);
			CardPlayTestHelper.PassRound(game);

			Assert.Same(game.Player1, game.CurrentPlayer);
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(new[] { "EX1_015", "SCH_259t" }, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());
			Assert.Same(deck[3], game.IdEntityDic[game.IdEntityDic[game.Player1.Choice.Choices[0]][GameTag.LINKED_ENTITY]]);
			Assert.Empty(game.Player1.HandZone);
			Assert.All(game.Player1.Options(), o => Assert.Equal(PlayerTaskType.CHOOSE, o.PlayerTaskType));
		}

		[Fact]
		public void Sphere_KeepingTheTopCard_DrawsIt()
		{
			Game game = NewGame(CardClass.WARRIOR);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172", "EX1_015");
			Weapon sphere = EquipSphere(game);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Pick(game, 0);

			Assert.Null(game.Player1.Choice);
			Assert.Same(deck[3], game.Player1.HandZone.Single());
			Assert.Equal(4, sphere.Durability);
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.END_TURN);
		}

		[Fact]
		public void Sphere_ANewFate_PutsTheTopCardOnTheBottom_LosesDurability_AndDrawsTheNext()
		{
			Game game = NewGame(CardClass.WARRIOR);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172", "EX1_015");
			Weapon sphere = EquipSphere(game);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Pick(game, 1);

			Assert.Null(game.Player1.Choice);
			Assert.Same(deck[2], game.Player1.HandZone.Single());
			Assert.Same(deck[3], game.Player1.DeckZone[0]);
			Assert.Equal(3, sphere.Durability);
		}

		[Fact]
		public void Sphere_WithAnEmptyDeck_ShowsNothing()
		{
			Game game = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.ClearDeck(game.Player1);
			EquipSphere(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Null(game.Player1.Choice);
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.END_TURN);
		}

		// ---------------------------------------------------------------- SCH_428

		[Fact]
		public void LorekeeperPolkelt_OrdersTheDeckFromHighestCostOnTopToLowest()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "EX1_015", "CS2_106", "CS2_120", "CS2_201", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "SCH_428");
			int[] fromTop = game.Player1.DeckZone.Reverse().Select(p => p.Cost).ToArray();
			Assert.Equal(6, fromTop.Length);
			Assert.Equal(fromTop.OrderByDescending(c => c), fromTop);
			Assert.Equal("CS2_201", game.Player1.DeckZone.TopCard.Card.Id);
		}

		// ---------------------------------------------------------------- TIME_061

		[Fact]
		public void TimelessCausality_ReversesTheDeck()
		{
			Game game = NewGame();
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "EX1_015", "CS2_106", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "TIME_061");
			Assert.Equal(Enumerable.Reverse(deck), game.Player1.DeckZone.ToList());
		}

		// ---------------------------------------------------------------- VAC_444

		[Fact]
		public void Overplanner_PutsThreeChosenCardsOnTopInThatOrder()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "EX1_015", "CS2_106", "CS2_120", "CS2_201", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "VAC_444");
			var picked = new List<IPlayable>();
			for (int i = 0; i < 3; i++)
			{
				List<IPlayable> shown = Originals(game);
				Assert.Equal(3, shown.Count);
				Assert.DoesNotContain(shown, picked.Contains);
				picked.Add(shown[2]);
				CardPlayTestHelper.Pick(game, 2);
			}
			Assert.Null(game.Player1.Choice);
			Assert.Equal(6, game.Player1.DeckZone.Count);
			int top = game.Player1.DeckZone.Count - 1;
			Assert.Same(picked[0], game.Player1.DeckZone[top]);
			Assert.Same(picked[1], game.Player1.DeckZone[top - 1]);
			Assert.Same(picked[2], game.Player1.DeckZone[top - 2]);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------------------------------------------------------- GDB_302

		[Fact]
		public void BlazingAccretion_DrawsFireSpellsAndElementals_FromTheTopThree_AndDestroysTheRest()
		{
			Assert.Equal(FireSpellSchool, Cards.FromId("CS2_029")[GameTag.SPELL_SCHOOL]);
			Assert.True(Cards.FromId("CS2_042").IsRace(Race.ELEMENTAL));
			Game game = NewGame();
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_042", "CS2_182", "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "GDB_302");
			Assert.Equal(new[] { deck[3], deck[1] }.OrderBy(p => p.Id), game.Player1.HandZone.OrderBy(p => p.Id));
			Assert.Contains(deck[2], game.Player1.GraveyardZone);
			Assert.Equal(new[] { "CS2_120" }, DeckIds(game.Player1));
		}

		// ---------------------------------------------------------------- ETC_113

		[Fact]
		public void PhotographerFizzle_SnapshotsTheHand_AndTheSnapshotGivesItBack()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_120");
			CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "ETC_113");
			Assert.Equal(new[] { "CS2_120", "CS2_029" }, game.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			IPlayable snapshot = game.Player1.DeckZone.Single(p => p.Card.Id == "ETC_113t");
			Assert.Equal(2, game.Player1.DeckZone.Count);

			// Draw the snapshot through the engine and cast it.
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			SabberStoneCore.Actions.Generic.Draw(game.Player1, snapshot);
			CardPlayTestHelper.Play(game, snapshot);
			Assert.Equal(new[] { "CS2_120", "CS2_029" }.OrderBy(x => x),
				game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
		}

		[Fact]
		public void PhotographerFizzle_OncePerGame()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "ETC_113");
			CardPlayTestHelper.PlayFromHand(game, "ETC_113");
			Assert.Equal(1, game.Player1.DeckZone.Count(p => p.Card.Id == "ETC_113t"));
		}

		// ---------------------------------------------------------------- GDB_145

		[Fact]
		public void Kiljaeden_ReplacesTheDeckWithAsManyDemons_AndTheDeckNeverRunsOut()
		{
			Game game = NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "GDB_145");
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.All(deck, p => Assert.Contains(p, game.Player1.SetasideZone));
			Assert.All(game.Player1.DeckZone, p => Assert.True(p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DEMON)));
			Assert.All(game.Player1.DeckZone, p => Assert.True(p.Card.Implemented, p.Card.Id));

			for (int i = 0; i < 5; i++)
				SabberStoneCore.Actions.Generic.Draw(game.Player1);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(5, game.Player1.HandZone.Count);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void Kiljaeden_DemonsDrawnLaterGainTwoMorePerOwnTurn()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "GDB_145");
			IPlayable now = SabberStoneCore.Actions.Generic.Draw(game.Player1);
			Assert.Equal(now.Card.ATK, ((Minion)now).AttackDamage);

			CardPlayTestHelper.PassRound(game);  // the turn draw: +2/+2 after one turn end of the owner
			IPlayable next = game.Player1.HandZone.Last();
			Assert.Equal(next.Card.ATK + 2, ((Minion)next).AttackDamage);
			Assert.Equal(next.Card.Health + 2, ((Minion)next).Health);

			CardPlayTestHelper.PassRound(game);
			IPlayable third = game.Player1.HandZone.Last();
			Assert.Equal(third.Card.ATK + 4, ((Minion)third).AttackDamage);
			Assert.Equal(next.Card.ATK + 2, ((Minion)next).AttackDamage);
		}

		[Fact]
		public void Kiljaeden_InStandard_DrawsOnlyStandardDemons()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_STANDARD,
				Player1HeroClass = CardClass.WARLOCK, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false, Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "GDB_145");
			for (int i = 0; i < 10; i++)
				SabberStoneCore.Actions.Generic.Draw(game.Player1);
			Assert.All(game.Player1.HandZone.Concat(game.Player1.DeckZone),
				p => Assert.Contains(p.Card, Cards.AllStandard));
		}

		// ---------------------------------------------------------------- VAC_935

		[Fact]
		public void CarryOnGrub_PacksTheTopTwo_AndTheSuitcaseGivesCopies()
		{
			Game game = NewGame();
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_120", "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "VAC_935");
			IPlayable suitcase = game.Player1.HandZone.Single();
			Assert.Equal("VAC_935t", suitcase.Card.Id);
			Assert.Equal(new[] { "CS2_182" }, DeckIds(game.Player1));
			Assert.Contains(deck[1], game.Player1.SetasideZone);
			Assert.Contains(deck[2], game.Player1.SetasideZone);

			int drawn = game.Player1.NumCardsDrawnThisTurn;
			CardPlayTestHelper.Play(game, suitcase);
			Assert.Equal(new[] { "CS2_120", "CS2_172" }.OrderBy(x => x),
				game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
			Assert.DoesNotContain(game.Player1.HandZone, p => p == deck[1] || p == deck[2]);
			Assert.Equal(drawn, game.Player1.NumCardsDrawnThisTurn);
		}

		[Fact]
		public void CarryOnGrub_WithOneCard_GivesTheOneCardSuitcase()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "VAC_935");
			IPlayable suitcase = game.Player1.HandZone.Single();
			Assert.Equal("VAC_935t2", suitcase.Card.Id);
			CardPlayTestHelper.Play(game, suitcase);
			Assert.Equal("CS2_172", game.Player1.HandZone.Single().Card.Id);
		}

		// ---------------------------------------------------------------- Regression cases

		[Fact]
		public void Soularium_CardSummonedFromHand_IsNotDiscardedFromTheBoard()
		{
			// Piloted Reaper summoned a minion drawn by The Soularium; its Fleeting Soul stayed on
			// the board (RemoveWhenPlayed only covers a play) and the end-of-turn discard threw ZoneException.
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168", "CS2_168");
			Minion reaper = CardPlayTestHelper.Board(game.Player1, "BOT_267");
			CardPlayTestHelper.PlayFromHand(game, "BOT_568");
			Assert.Equal(3, game.Player1.HandZone.Count);
			FixtureGameBuilder.Kill(game, reaper);
			Minion summoned = game.Player1.BoardZone.Single(m => m.Card.Id == "CS2_168");
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(summoned, game.Player1.BoardZone);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(clone);
			Assert.Single(clone.Player1.BoardZone, m => m.Card.Id == "CS2_168");
		}

		[Fact]
		public void PhotographerFizzle_SnapshotCopy_KeepsTheCloneHash()
		{
			// Regression: a snapshot copy of Death Metal Knight carried the hand card's ongoing aura; after it
			// died the clone still held the aura and the hashes differed.
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.Hand(game, "ETC_523");
			CardPlayTestHelper.PlayFromHand(game, "ETC_113");
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			SabberStoneCore.Actions.Generic.Draw(game.Player1, game.Player1.DeckZone.Single(p => p.Card.Id == "ETC_113t"));
			CardPlayTestHelper.Play(game, game.Player1.HandZone.Single());
			var knight = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == "ETC_523");
			CardPlayTestHelper.Play(game, knight);
			FixtureGameBuilder.Kill(game, knight);
			Assert.Equal(game.Hash(), game.Clone().Hash());
		}

		[Fact]
		public void HeatWave_CastAtRandomWithoutAnEnemyMinion_DoesNothing()
		{
			// Regression: Solarian Prime cast WW_377 Heat Wave with no enemy minion; the null target threw.
			// CastRandomSpellTask casts through Generic.CastSpell with a null target, as here.
			Game game = NewGame();
			var heatWave = (Spell)Entity.FromCard(game.Player1, Cards.FromId("WW_377"));
			game.Player1.SetasideZone.Add(heatWave);
			game.TaskQueue.StartEvent();
			SabberStoneCore.Actions.Generic.CastSpell.Invoke(game.Player1, game, heatWave, null, 0);
			game.TaskQueue.EndEvent();
			Assert.Equal(30, game.Player2.Hero.Health);
		}
	}
}
