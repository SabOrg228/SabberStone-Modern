// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// <summary>
	/// cards that change the deck before the game. Replays: the deck is already built with the rule
	/// before the mulligan (Azalina's 20 copies are created then); the starting Health of 40 is set after the mulligan,
	/// in the Start of Game window.
	/// </summary>
	public class DeckRuleTest
	{
		private const string Yeti = "CS2_182";   // 4/5, 4 mana
		private const string Croc = "CS2_120";   // 2/3, 2 mana, Beast
		private const string Raptor = "CS2_172"; // Bloodfen Raptor 3/2, 2 mana, Beast
		private const string Boar = "CS2_171";   // Stonetusk Boar 1/1, 1 mana, Beast

		private static List<Card> Deck(params (string id, int count)[] parts) =>
			parts.SelectMany(p => Enumerable.Repeat(Cards.FromId(p.id), p.count)).ToList();

		private static Game NewGame(List<Card> deck1, List<Card> deck2 = null, CardClass p1 = CardClass.HUNTER,
			bool mulligan = false, Dictionary<string, List<Card>> choices = null, bool fill = false, int seed = 251952)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = p1,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = deck1,
				Player2Deck = deck2 ?? Deck((Yeti, 30)),
				Player1DeckRuleChoices = choices,
				FillDecks = fill,
				Shuffle = false,
				SkipMulligan = !mulligan,
				Logging = false
			});
			game.StartGame();
			return game;
		}

		// Deck and hand without The Coin of the second player.
		private static int Cards66(Controller c) => c.DeckZone.Count + c.HandZone.Count(p => p.Card.Id != "GAME_005");

		private static void Ready(Game game)
		{
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
		}

		private static string[] Sideboard(Game game) => game.Player1.SetasideZone
			.Where(e => e[GameTag.TAG_SCRIPT_DATA_NUM_2] == Cards.FromId(DeckRules.Etc).AssetId)
			.Select(e => e.Card.Id).OrderBy(x => x).ToArray();

		private static void Pick(Game game, string id)
		{
			Controller player = game.Player1;
			int pick = player.Choice.Choices.Single(n => game.IdEntityDic[n].Card.Id == id);
			Assert.True(game.Process(player.Options().OfType<ChooseTask>().Single(o => o.Choices.Single() == pick)));
		}

		// ---------------- REV_018 Prince Renathal ----------------

		[Fact]
		public void Renathal_FortyCards_HealthFortyAfterTheMulligan()
		{
			Game game = NewGame(Deck((Yeti, 39), (DeckRules.Renathal, 1)), mulligan: true);
			Assert.Equal(40, Cards66(game.Player1));
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.True(game.Process(ChooseTask.Mulligan(game.Player1, new List<int>())));
			Assert.True(game.Process(ChooseTask.Mulligan(game.Player2, new List<int>())));
			game.NextStep = Step.MAIN_BEGIN;
			Assert.Equal(40, game.Player1.Hero.Health);
			Assert.Equal(40, game.Player1.Hero.BaseHealth);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void Renathal_RandomFill_BuildsAFortyCardDeck()
		{
			// Deck construction finishes before effects that add cards at Start of Game.
			Game game = NewGame(Deck((DeckRules.Renathal, 1)), mulligan: true, fill: true, seed: 251954);
			Assert.Equal(40, Cards66(game.Player1));
			Assert.Equal(30, Cards66(game.Player2));
		}

		[Fact]
		public void Renathal_FromTheStartingHand_StillSetsForty()
		{
			// Shuffle is off: the first card of the list is drawn first.
			Game game = NewGame(Deck((DeckRules.Renathal, 1), (Yeti, 39)));
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == DeckRules.Renathal);
			Assert.Equal(40, game.Player1.Hero.Health);
		}

		// ---------------- JAIL_430 Azalina Soulsever ----------------

		[Fact]
		public void Azalina_TwentyPlusTwentyEnemyCopies_HealthForty()
		{
			Game game = NewGame(Deck((Yeti, 19), (DeckRules.Azalina, 1)), Deck((Croc, 30)), CardClass.PRIEST);
			Controller p1 = game.Player1;
			Assert.Equal(40, Cards66(p1));
			int azalina = p1.DeckZone.Concat(p1.HandZone).First(p => p.Card.Id == DeckRules.Azalina).Id;
			List<IPlayable> copies = p1.DeckZone.Concat(p1.HandZone).Where(p => p.Card.Id == Croc).ToList();
			Assert.Equal(20, copies.Count);
			Assert.All(copies, p => Assert.Equal(azalina, p[GameTag.DISPLAYED_CREATOR]));
			Assert.Equal(40, p1.Hero.Health);
			Assert.Equal(30, Cards66(game.Player2));
		}

		[Fact]
		public void Visitor_DiscountsAzalinaCopiesButNotOwnCards()
		{
			Game game = NewGame(Deck((Croc, 19), (DeckRules.Azalina, 1)), Deck((Yeti, 30)), CardClass.PRIEST);
			Controller player = game.Player1;
			player.BaseMana = 10;
			IPlayable copy = Generic.Draw(player, player.DeckZone.First(p => p.Card.Id == Yeti));
			IPlayable own = CardPlayTestHelper.Hand(game, Yeti);
			Assert.Equal(4, copy.Cost);
			CardPlayTestHelper.PlayFromHand(game, "REV_246");
			Assert.Equal(1, copy.Cost);
			Assert.Equal(4, own.Cost);
		}

		[Fact]
		public void Azalina_Battlecry_DrawsUntilTheHandIsFull()
		{
			Game game = NewGame(Deck((Yeti, 20)), Deck((Croc, 30)), CardClass.PRIEST);
			Ready(game);
			FixtureGameBuilder.PlayMinion(game, DeckRules.Azalina);
			Assert.Equal(10, game.Player1.HandZone.Count);
		}

		// ---------------- JAIL_397 Commander Beatrix ----------------

		[Fact]
		public void Beatrix_TenCopiesOfThePickedMinionJoinTheDeck()
		{
			var choices = new Dictionary<string, List<Card>> { [DeckRules.Beatrix] = new List<Card> { Cards.FromId(Croc) } };
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Beatrix, 1)), choices: choices, p1: CardClass.PALADIN);
			Assert.Equal(40, Cards66(game.Player1));
			Assert.Equal(10, game.Player1.DeckZone.Concat(game.Player1.HandZone).Count(p => p.Card.Id == Croc));
		}

		[Fact]
		public void Beatrix_WithoutAPick_TenCopiesOfARandomTwoCostMinion()
		{
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Beatrix, 1)), p1: CardClass.PALADIN);
			Controller p1 = game.Player1;
			Assert.Equal(40, Cards66(p1));
			IGrouping<string, IPlayable> picked = Assert.Single(p1.DeckZone.Concat(p1.HandZone)
				.Where(p => p.Card.Id != Yeti && p.Card.Id != DeckRules.Beatrix).GroupBy(p => p.Card.Id));
			Assert.Equal(10, picked.Count());
			Card card = picked.First().Card;
			Assert.Equal(CardType.MINION, card.Type);
			Assert.Equal(2, card.Cost);
			Assert.Contains(card.Class, new[] { CardClass.PALADIN, CardClass.NEUTRAL });
		}

		// ---------------- JAIL_831 King of the Underbelly ----------------

		[Fact]
		public void King_DiscoversThePickedBeasts_OneLessEachTime_CostThreeLess()
		{
			var beasts = new List<Card> { Cards.FromId(Croc), Cards.FromId(Raptor), Cards.FromId(Boar) };
			var choices = new Dictionary<string, List<Card>> { [DeckRules.King] = beasts };
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.King, 1)), choices: choices);
			Ready(game);

			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.King);
			Assert.Equal(new[] { Croc, Raptor, Boar }.OrderBy(x => x), CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));
			IPlayable first = CardPlayTestHelper.Pick(game);
			Assert.Same(first, Assert.Single(game.Player1.HandZone));
			Assert.Equal(System.Math.Max(0, first.Card.Cost - 3), first.Cost);

			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.King);
			Card[] rest = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(2, rest.Length);
			Assert.DoesNotContain(first.Card, rest);
			IPlayable second = CardPlayTestHelper.Pick(game);

			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.King);
			Assert.Null(game.Player1.Choice);
			IPlayable last = game.Player1.HandZone.Last();
			Assert.DoesNotContain(last.Card.Id, new[] { first.Card.Id, second.Card.Id });

			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.King);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void King_WithoutAPick_ThreeRandomBeasts()
		{
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.King, 1)));
			Ready(game);
			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.King);
			Card[] options = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, options.Length);
			Assert.All(options, c => Assert.True(c.IsRace(Race.BEAST)));
		}

		[Fact]
		public void King_Sideboard_SurvivesAClone()
		{
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.King, 1)));
			Ready(game);
			Game clone = game.Clone(resetRandomSeed: false);
			FixtureGameBuilder.PlayMinion(clone, DeckRules.King);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(clone).Length);
			Assert.Null(game.Player1.Choice);
		}

		// ---------------- ETC_080 E.T.C., Band Manager ----------------

		[Fact]
		public void Etc_AutofillIncludesSpellsAndWeapons()
		{
			var types = new HashSet<CardType>();
			for (int seed = 1; seed <= 64; seed++)
			{
				Game game = NewGame(Deck((Yeti, 29), (DeckRules.Etc, 1)), p1: CardClass.WARRIOR, seed: seed);
				Ready(game);
				CardPlayTestHelper.PlayFromHand(game, DeckRules.Etc);
				Card[] options = CardPlayTestHelper.ChoiceCards(game);
				Assert.Equal(3, options.Distinct().Count());
				foreach (Card card in options)
				{
					Assert.True(Cards.IsClassOrNeutral(card, CardClass.WARRIOR));
					Assert.DoesNotContain(card.Id, new[] { Yeti, DeckRules.Etc });
					types.Add(card.Type);
				}
			}
			Assert.Contains(CardType.SPELL, types);
			Assert.Contains(CardType.WEAPON, types);
		}

		[Theory]
		[InlineData(DeckRules.Etc, 0)]
		[InlineData(DeckRules.King, 3)]
		public void Sideboard_ChooseInCloneConsumesOnlyItsOwnPick(string rule, int discount)
		{
			var band = Deck((Croc, 1), (Raptor, 1), (Boar, 1));
			Game game = NewGame(Deck((Yeti, 29), (rule, 1)),
				choices: new Dictionary<string, List<Card>> { [rule] = band });
			Ready(game);
			CardPlayTestHelper.PlayFromHand(game, rule);
			Game clone = game.Clone(resetRandomSeed: false);

			void Choose(Game branch, string id)
			{
				Controller player = branch.Player1;
				int pick = player.Choice.Choices.Single(n => branch.IdEntityDic[n].Card.Id == id);
				Assert.True(branch.Process(player.Options().OfType<ChooseTask>().Single(o => o.Choices.Single() == pick)));
				IPlayable selected = Assert.Single(player.HandZone);
				Assert.Equal(id, selected.Card.Id);
				Assert.Equal(System.Math.Max(0, selected.Card.Cost - discount), selected.Cost);
				player.UsedMana = 0;
				CardPlayTestHelper.PlayFromHand(branch, rule);
				Assert.Equal(band.Where(card => card.Id != id).Select(card => card.Id).OrderBy(x => x),
					CardPlayTestHelper.ChoiceCards(branch).Select(card => card.Id).OrderBy(x => x));
			}

			Choose(clone, Croc);
			Assert.Empty(game.Player1.HandZone);
			Choose(game, Raptor);
		}

		[Fact]
		public void Etc_DiscoversFromTheBand_AtFullCost()
		{
			var band = new List<Card> { Cards.FromId(Yeti), Cards.FromId(Raptor), Cards.FromId(Boar) };
			var choices = new Dictionary<string, List<Card>> { [DeckRules.Etc] = band };
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Etc, 1)), choices: choices);
			Ready(game);
			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Cost, picked.Cost);
			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Assert.Equal(2, CardPlayTestHelper.ChoiceCards(game).Length);
		}

		[Fact]
		public void Etc_UnderBrann_SecondDiscoverOffersOnlyRemainingBandCards()
		{
			var choices = new Dictionary<string, List<Card>> { [DeckRules.Etc] = Deck((Croc, 1), (Raptor, 1), (Boar, 1)) };
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Etc, 1)), choices: choices);
			Ready(game);
			CardPlayTestHelper.Board(game.Player1, "LOE_077");
			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Assert.Equal(new[] { Croc, Boar, Raptor },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));

			Pick(game, Croc);
			Assert.Equal(new[] { Boar, Raptor },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));
			Assert.Equal(new[] { Boar, Raptor }, Sideboard(game));

			Pick(game, Raptor);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(new[] { Boar }, Sideboard(game));
			Assert.Equal(new[] { Croc, Raptor }, game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
		}

		[Fact]
		public void Etc_DuplicateSideboardCopy_RemovesOnlyOneCopyPerPick()
		{
			var choices = new Dictionary<string, List<Card>> { [DeckRules.Etc] = Deck((Croc, 2), (Raptor, 1)) };
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Etc, 1)), choices: choices);
			Ready(game);

			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Assert.Equal(new[] { Croc, Raptor },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));
			Pick(game, Croc);
			Assert.Equal(new[] { Croc, Raptor }, Sideboard(game));

			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Pick(game, Raptor);
			Assert.Equal(new[] { Croc }, Sideboard(game));

			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Assert.Null(game.Player1.Choice);
			Assert.Empty(Sideboard(game));
			Assert.Equal(new[] { Croc, Croc, Raptor }, game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
		}

		[Fact]
		public void Etc_DuplicateSideboard_LeavingOneDistinctOptionAutoGrantsOneCopy()
		{
			var choices = new Dictionary<string, List<Card>> { [DeckRules.Etc] = Deck((Croc, 2), (Raptor, 1)) };
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Etc, 1)), choices: choices);
			Ready(game);
			CardPlayTestHelper.Board(game.Player1, "LOE_077");
			FixtureGameBuilder.PlayMinion(game, DeckRules.Etc);
			Assert.Equal(new[] { Croc, Raptor },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(x => x));

			Pick(game, Raptor);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(new[] { Croc }, Sideboard(game));
			Assert.Equal(new[] { Croc, Raptor }, game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
		}

		// ---------------- SW_050 Maestra of the Masquerade ----------------

		[Fact]
		public void Maestra_StartsDisguised_UntilARogueCardIsPlayed()
		{
			Game game = NewGame(Deck((Yeti, 29), (DeckRules.Maestra, 1)), p1: CardClass.ROGUE);
			Controller p1 = game.Player1;
			Assert.Equal(CardClass.ROGUE, p1.BaseClass);
			Assert.NotEqual(CardClass.ROGUE, p1.HeroClass);
			Assert.Equal(p1.HeroClass, p1.Hero.HeroPower.Card.Class);
			Ready(game);
			p1.Hero.Damage = 5;

			FixtureGameBuilder.PlayMinion(game, Yeti);
			Assert.NotEqual(CardClass.ROGUE, p1.HeroClass);

			CardPlayTestHelper.PlayFromHand(game, "EX1_129"); // Fan of Knives
			Assert.Equal(CardClass.ROGUE, p1.HeroClass);
			Assert.Equal(CardClass.ROGUE, p1.Hero.HeroPower.Card.Class);
			Assert.Equal(25, p1.Hero.Health);

			CardPlayTestHelper.PlayFromHand(game, "EX1_129");
			Assert.Equal(CardClass.ROGUE, p1.HeroClass);
		}
	}
}
