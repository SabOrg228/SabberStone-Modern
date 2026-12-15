// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;
using CardPlayTestHelper = SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper;

namespace SabberStoneCoreTest.Tasks
{
	/// <summary>
	/// Random effect pools cached in static storage for the whole process.
	///
	/// The first game in a process built the cache, but the key omitted some pool inputs
	/// (player class, opponent class, and format). Every later game got the first game's pool:
	/// Priest Discover offered Mage cards, and Standard games offered Wild cards. As a result,
	/// CloneStressTest.CloneSameSame depended on which tests had run earlier in the process.
	/// Replaying a full run reproduced this: clearing DiscoverTask caches before the test
	/// turned ZoneException into PASS.
	///
	/// Each test plays several games in sequence with different classes or formats and
	/// checks that each receives its own pool. The first game is the one whose pool would
	/// otherwise leak into the others.
	/// </summary>
	public class StaticPoolCacheTest
	{
		private static Game NewGame(int seed, CardClass p1, CardClass p2, FormatType format = FormatType.FT_STANDARD,
			List<Card> p1Deck = null, List<Card> p2Deck = null)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				FormatType = format,
				Player1HeroClass = p1,
				Player2HeroClass = p2,
				Player1Deck = p1Deck,
				Player2Deck = p2Deck,
				FillDecks = true,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}

		private static void Play(Game game, string cardId)
		{
			IPlayable card = Generic.DrawCard(game.Player1, Cards.FromId(cardId));
			PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));
			Assert.NotNull(task);
			Assert.True(game.Process(task));
		}

		private static Card[] Choices(Game game)
		{
			Assert.NotNull(game.Player1.Choice);
			return game.Player1.Choice.Choices.Select(id => game.IdEntityDic[id].Card).ToArray();
		}

		private static Card[] ThreeDistinctChoices(Game game)
		{
			Card[] offered = Choices(game);
			Assert.Equal(3, offered.Length);
			Assert.Equal(3, offered.Select(card => card.Id).Distinct().Count());
			return offered;
		}

		private static void AssertAllIn(IEnumerable<Card> offered, IEnumerable<Card> pool, string context)
		{
			var legal = new HashSet<Card>(pool);
			foreach (Card card in offered)
				Assert.True(legal.Contains(card), $"{context}: {card.Id} ({card.Class}, {card.Set}) is outside the pool");
		}

		private static readonly CardClass[] Alternating =
			{ CardClass.PRIEST, CardClass.MAGE, CardClass.WARRIOR, CardClass.PRIEST, CardClass.MAGE, CardClass.WARRIOR };

		// UNG_072 Stonehill Defender: Discover a Taunt minion (DiscoverType.TAUNT, pool of the player's class).
		[Fact]
		public void DiscoverByType_UsesThePlayersClassInEveryGame()
		{
			for (int i = 0; i < Alternating.Length * 3; i++)
			{
				CardClass cls = Alternating[i % Alternating.Length];
				Game game = NewGame(1000 + i, cls, CardClass.HUNTER);
				Play(game, "UNG_072");
				AssertAllIn(ThreeDistinctChoices(game), Cards.Standard[cls], $"game {i} as {cls}");
			}
		}

		// LOE_076 Sir Finley Mrrgglton: Discover a basic Hero Power other than your own.
		[Fact]
		public void DiscoverBasicHeroPowers_ExcludesTheCurrentHeroPower()
		{
			for (int i = 0; i < Alternating.Length * 3; i++)
			{
				CardClass cls = Alternating[i % Alternating.Length];
				Game game = NewGame(2000 + i, cls, CardClass.HUNTER);
				Card own = game.Player1.Hero.HeroPower.Card;
				Play(game, "LOE_076");
				Assert.DoesNotContain(own, Choices(game));
			}
		}

		// UNG_072 again, Wild first: a Standard game must not be offered Wild-only cards.
		[Fact]
		public void DiscoverByType_UsesTheGamesFormat()
		{
			for (int i = 0; i < 12; i++)
			{
				FormatType format = i % 2 == 0 ? FormatType.FT_WILD : FormatType.FT_STANDARD;
				Game game = NewGame(3000 + i, CardClass.MAGE, CardClass.HUNTER, format);
				Play(game, "UNG_072");
				AssertAllIn(ThreeDistinctChoices(game), Cards.FormatTypeClassCards(format)[CardClass.MAGE], $"game {i} {format}");
			}
		}

		// DAL_609 Kalecgos: Discover a spell (criteria-based Discover of the player's class).
		[Fact]
		public void DiscoverByCriteria_UsesTheGamesFormat()
		{
			for (int i = 0; i < 12; i++)
			{
				FormatType format = i % 2 == 0 ? FormatType.FT_WILD : FormatType.FT_STANDARD;
				Game game = NewGame(4000 + i, CardClass.MAGE, CardClass.HUNTER, format);
				Play(game, "DAL_609");
				AssertAllIn(ThreeDistinctChoices(game), Cards.FormatTypeClassCards(format)[CardClass.MAGE], $"game {i} {format}");
			}
		}

		// UNG_035 Curious Glimmerroot: the three cards come from the current opponent's class.
		[Fact]
		public void CuriousGlimmerroot_UsesTheCurrentOpponent()
		{
			for (int i = 0; i < Alternating.Length * 2; i++)
			{
				CardClass op = Alternating[i % Alternating.Length];
				// the opponent's deck holds a class card explicitly; a filled deck can have
				// none (seed 5008 after additional card registrations), and then nothing is offered.
				Card classCard = Cards.FormatTypeClassCards(FormatType.FT_STANDARD)[op].First(c => c.Class == op);
				Game game = NewGame(5000 + i, CardClass.HUNTER, op, p2Deck: new List<Card> { classCard });
				Play(game, "UNG_035");
				Card[] offered = Choices(game);
				Assert.All(offered, card => Assert.Equal(op, card.Class));
				Assert.Contains(offered, card => game.Player2.DeckCards.Contains(card));
			}
		}

		// Swashburglar generates a card of another class from the game's format.
		[Fact]
		public void RandomCard_UsesTheGamesFormat()
		{
			for (int i = 0; i < 24; i++)
			{
				FormatType format = i % 2 == 0 ? FormatType.FT_WILD : FormatType.FT_STANDARD;
				// explicit deck. After the DiscountFixture registrations seed 6022 fills P1's deck with JAIL_504
				// Aya, Lotus Kingpin ("You always go second"), so P1 is not the current player and has no play option.
				Game game = NewGame(6000 + i, CardClass.ROGUE, CardClass.MAGE, format, p1Deck: TestUtils.VanillaDeck());
				int lastId = game.IdEntityDic.Values.Max(p => p.Id);
				Play(game, "KAR_069");
				// the added card is looked up by entity, not as the last card in hand: after the
				// BLACK_TEMPLE registrations seed 6000 adds DRG_056 Parachute Brigand, which summons itself from
				// hand after a Pirate (Swashburglar) is played.
				// a Shatter card enters the hand as two halves (SHATTERED); the added card is the original.
				// after the location registrations seed 6018 adds EDR_872 Spark of Life, whose Choose One
				// options (EDR_872A/B) are created in SETASIDE with it; they are not added cards.
				IPlayable[] created = game.IdEntityDic.Values.Where(p => p.Id > lastId && p.Card.Id != "KAR_069"
					&& p.Card.Type != CardType.ENCHANTMENT && p.Controller == game.Player1
					&& p.Zone?.Type != Zone.SETASIDE).ToArray();
				IPlayable[] halves = created.Where(p => p.Card[GameTag.SHATTERED] == 1).ToArray();
				Card added = Assert.Single(created, p => p.Card[GameTag.SHATTERED] != 1).Card;
				Assert.False(Cards.IsClassOrNeutral(added, CardClass.ROGUE));
				if (halves.Length > 0)
				{
					Assert.Equal(2, halves.Length);
					Assert.Equal(1, added[GameTag.SHATTER]);
				}
				if (added.Type == CardType.HERO)
				{
					Assert.True(added.Collectible);
					Assert.True(added.Implemented);
					Assert.NotEqual(CardSet.HERO_SKINS, added.Set);
					Assert.NotEqual(CardSet.CORE_HIDDEN, added.Set);
					if (format == FormatType.FT_STANDARD)
						Assert.Contains(added.Set, Cards.StandardSets);
				}
				else
					AssertAllIn(new[] { added }, Cards.FormatTypeCards(format), $"game {i} {format}");
			}
		}

		// KAR_096 Prince Malchezaar: 5 extra Legendary minions of your class or neutral (RandomMinionTask).
		// Setup as in KaraCardsGenTest.PrinceMalchezaar_KAR_096: the cards are added after the mulligan.
		[Fact]
		public void RandomMinion_ClassOnlyPoolUsesThePlayersClass()
		{
			for (int i = 0; i < Alternating.Length; i++)
			{
				CardClass cls = Alternating[i % Alternating.Length];
				var game = new Game(new GameConfig
				{
					RandomSeed = 7000 + i,
					StartPlayer = 1,
					FormatType = FormatType.FT_WILD,
					Player1HeroClass = cls,
					Player2HeroClass = CardClass.HUNTER,
					// Explicit deck (DrawAndTargetFixture: a filled SW_306 Pack Mule in the opening hand adds a copy of itself).
					Player1Deck = new List<Card> { Cards.FromId("KAR_096") }.Concat(TestUtils.VanillaDeck().Skip(1)).ToList(),
					FillDecks = true,
					FillDecksPredictably = true,
					Shuffle = false,
					SkipMulligan = false,
					Logging = false
				});
				game.StartGame();
				game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
				game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
				game.NextStep = Step.MAIN_BEGIN; // end the mulligan phase

				Card[] own = game.Player1.DeckZone.Concat(game.Player1.HandZone)
					.Select(p => p.Card).Where(c => c.Id != "GAME_005").ToArray();
				Assert.Equal(35, own.Length); // 30 + 5 legendaries
				AssertAllIn(own, Cards.Wild[cls], $"game {i} as {cls}");
			}
		}

		// OG_087 Servant of Yogg-Saron: cast a random spell that costs (5) or more.
		[Fact]
		public void CastRandomSpell_KeepsTheCostConditionOnEveryPlay()
		{
			for (int i = 0; i < 40; i++)
			{
				Game game = NewGame(8000 + i, CardClass.PRIEST, CardClass.HUNTER,
					p1Deck: TestUtils.VanillaDeck(), p2Deck: TestUtils.VanillaDeck());
				CardPlayTestHelper.Board(game.Player2, "CS2_182");
				int lastId = game.IdEntityDic.Max(kv => kv.Key);
				int historyStart = game.PowerHistory.Full.Count;
				Play(game, "OG_087");
				// The spell is selected even if its own targeting requirements prevent resolution.
				IPlayable selected = game.IdEntityDic
					.Where(kv => kv.Key > lastId && kv.Value.Card.Type == CardType.SPELL)
					.OrderBy(kv => kv.Key).Select(kv => kv.Value).FirstOrDefault();
				Assert.True(selected != null, $"game {i}: the Battlecry did not select a spell");
				Assert.InRange(selected.Card.Cost, 5, int.MaxValue);
				Assert.Contains(selected.Card, Cards.FormatTypeCards(game.FormatType));
				// Seed 8000 resolves a spell in this board state, with no shortage of targets.
				if (i == 0)
					Assert.Contains(game.PowerHistory.Full.Skip(historyStart).OfType<PowerHistoryBlockStart>(),
						block => block.BlockType == BlockType.POWER && block.Source == selected.Id);
			}
		}

		// ICC_828 Deathstalker Rexxar, hero power Build-A-Beast, Wild first.
		[Fact]
		public void BuildABeast_UsesTheGamesFormat()
		{
			for (int i = 0; i < 8; i++)
			{
				FormatType format = i % 2 == 0 ? FormatType.FT_WILD : FormatType.FT_STANDARD;
				Game game = NewGame(9000 + i, CardClass.HUNTER, CardClass.MAGE, format);
				Play(game, "ICC_828");
				PlayerTask heroPower = Assert.Single(game.Player1.Options().OfType<HeroPowerTask>());
				Assert.True(game.Process(heroPower));
				Card[] first = ThreeDistinctChoices(game);
				Assert.True(game.Process(game.Player1.Options().OfType<ChooseTask>().First()));
				Card[] second = ThreeDistinctChoices(game);
				AssertAllIn(first.Concat(second), Cards.FormatTypeClassCards(format)[CardClass.HUNTER], $"game {i} {format}");
			}
		}
	}
}
