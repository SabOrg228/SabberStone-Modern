// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
	/// Carve. Bashana Runetotem (MEND_046) gives three Treants with Nature spells whose Costs add up
	/// to exactly 12 (recorded games: 39 plays, always three spells, the sum 12). A Treant casts its spell as a
	/// Battlecry and asks for the targets of that spell. Treants with a wanted spell are found by seed.
	/// </summary>
	public class CarveTest
	{
		private const GameTag Carved = (GameTag)93001;
		private const int Nature = 4;

		private static Game NewGame(int seed, FormatType format = FormatType.FT_WILD)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				FormatType = format,
				Player1HeroClass = CardClass.DRUID,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		private static Game WithTreants(int seed, FormatType format = FormatType.FT_WILD)
		{
			Game game = NewGame(seed, format);
			FixtureGameBuilder.PlayMinion(game, "MEND_046");
			return game;
		}

		private static IPlayable[] Treants(Game game) =>
			game.Player1.HandZone.Where(p => p.Card[Carved] != 0).ToArray();

		/// <summary>The carve pool, rebuilt here from the rules (collectible implemented Nature spells of the format).</summary>
		private static Card[] Pool(FormatType format) => Cards.FormatTypeCards(format)
			.Where(c => c.Type == CardType.SPELL && c.Collectible && c.Implemented && !c.HideStat && !c.IsQuest &&
				c[GameTag.SPELL_SCHOOL] == Nature).OrderBy(c => c.AssetId).ToArray();

		private static Card SpellOf(Game game, IPlayable treant) =>
			Pool(game.FormatType)[treant.Card[Carved] - 1];

		/// <summary>The first seed whose three Treants include a spell named <paramref name="name"/>.</summary>
		private static (Game game, IPlayable treant) Find(string name, FormatType format = FormatType.FT_WILD)
		{
			for (int seed = 1; seed <= 800; seed++)
			{
				Game game = WithTreants(seed, format);
				IPlayable treant = Treants(game).FirstOrDefault(t => SpellOf(game, t).Name == name);
				if (treant != null)
					return (game, treant);
			}
			throw new Xunit.Sdk.XunitException("no Carve in 800 seeds produced a Treant with " + name);
		}

		private static List<PlayerTask> PlayOptions(Game game, IPlayable treant) =>
			game.CurrentPlayer.Options().Where(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(o.Source, treant)).ToList();

		[Fact]
		public void Bashana_GivesThreeTreants_WithNatureSpellsWorthExactlyTwelve()
		{
			foreach (FormatType format in new[] { FormatType.FT_WILD, FormatType.FT_STANDARD })
				for (int seed = 1; seed <= 40; seed++)
				{
					Game game = WithTreants(seed, format);
					IPlayable[] treants = Treants(game);
					Assert.Equal(3, treants.Length);
					Assert.Equal(3, game.Player1.HandZone.Count);
					Assert.All(treants, t =>
					{
						Assert.Equal((2, 2, 1), (((Minion)t).AttackDamage, ((Minion)t).Health, t.Cost));
						Card spell = SpellOf(game, t);
						Assert.Equal(CardType.SPELL, spell.Type);
						Assert.Equal(Nature, spell[GameTag.SPELL_SCHOOL]);
						Assert.True(spell.Collectible && spell.Implemented);
						Assert.Contains(spell, Cards.FormatTypeCards(format));
					});
					Assert.Equal(12, treants.Sum(t => SpellOf(game, t).Cost));
				}
		}

		[Fact]
		public void Bashana_NeedsSevenMana_AndKeepsTheFourFourBody()
		{
			Game game = NewGame(1);
			game.Player1.BaseMana = 6;
			IPlayable bashana = CardPlayTestHelper.Hand(game, "MEND_046");
			Assert.Null(CardPlayTestHelper.PlayOption(game, bashana));
			game.Player1.BaseMana = 7;
			CardPlayTestHelper.Play(game, bashana);
			var minion = Assert.Single(game.Player1.BoardZone);
			Assert.Equal((4, 4), (minion.AttackDamage, minion.Health));
			Assert.Equal(3, Treants(game).Length);
		}

		[Fact]
		public void Bashana_WithAFullHand_BurnsTheTreantsThatDoNotFit()
		{
			Game game = NewGame(3);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "MEND_046");
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Single(Treants(game));
		}

		[Fact]
		public void Treant_WithHex_AsksForAMinion_AndTransformsIt()
		{
			(Game game, IPlayable treant) = Find("Hex");
			Minion bashana = Assert.Single(game.Player1.BoardZone);
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			List<PlayerTask> options = PlayOptions(game, treant);
			Assert.Equal(new HashSet<IPlayable> { bashana, mine, theirs },
				options.Select(o => o.Target).Cast<IPlayable>().ToHashSet());
			Assert.DoesNotContain(options, o => o.Target == null);

			CardPlayTestHelper.Play(game, treant, theirs);
			var frog = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("hexfrog", frog.Card.Id);
			Assert.Equal((0, 1), (frog.AttackDamage, frog.Health));
			Assert.True(frog.HasTaunt);
			var body = game.Player1.BoardZone.Single(m => m.Card[Carved] != 0);
			Assert.Equal((2, 2), (body.AttackDamage, body.Health));
		}

		[Fact]
		public void Treant_WithHex_AndNoMinionOnTheBoard_IsStillPlayed_WithoutACast()
		{
			(Game game, IPlayable treant) = Find("Hex");
			CardPlayTestHelper.Clear(game.Player1.BoardZone);   // Bashana is a legal Hex target
			List<PlayerTask> options = PlayOptions(game, treant);
			Assert.Single(options);
			Assert.Null(options[0].Target);
			Assert.True(game.Process(options[0]));
			var body = Assert.Single(game.Player1.BoardZone);
			Assert.Equal((2, 2), (body.AttackDamage, body.Health));
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void Treant_WithLightningBolt_CanHitAHero_ForExactlyThree_AndOverloadsOne()
		{
			(Game game, IPlayable treant) = Find("Lightning Bolt");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			List<PlayerTask> options = PlayOptions(game, treant);
			Assert.Contains(options, o => ReferenceEquals(o.Target, game.Player2.Hero));
			Assert.Contains(options, o => ReferenceEquals(o.Target, game.Player1.Hero));
			Assert.Contains(options, o => ReferenceEquals(o.Target, theirs));

			CardPlayTestHelper.Play(game, treant, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(1, game.Player1.OverloadOwed);
		}

		[Fact]
		public void Treant_WithMarkOfTheWild_GivesTauntAndExactlyTwoThree()
		{
			(Game game, IPlayable treant) = Find("Mark of the Wild");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Assert.DoesNotContain(PlayOptions(game, treant), o => o.Target is Hero);
			CardPlayTestHelper.Play(game, treant, croc);
			Assert.Equal((4, 6), (croc.AttackDamage, croc.Health));
			Assert.True(croc.HasTaunt);
		}

		[Fact]
		public void Treant_WithInnervate_AsksForNoTarget_AndGivesTheMana()
		{
			(Game game, IPlayable treant) = Find("Innervate");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int before = game.Player1.RemainingMana;
			List<PlayerTask> options = PlayOptions(game, treant);
			Assert.All(options, o => Assert.Null(o.Target));
			Assert.NotEmpty(options);
			CardPlayTestHelper.Play(game, treant);
			Assert.Equal(before - 1 + 1, game.Player1.RemainingMana);
		}

		[Fact]
		public void Treant_WithWrath_LetsThePlayerPickTheOption_WhenPlayed()
		{
			(Game game, IPlayable treant) = Find("Wrath");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			List<PlayerTask> options = PlayOptions(game, treant);
			Assert.Equal(new[] { 1, 2 }, options.Select(o => o.ChooseOne).Distinct().OrderBy(x => x).ToArray());
			Assert.DoesNotContain(options, o => o.Target is Hero);
			Assert.Contains(options, o => ReferenceEquals(o.Target, theirs) && o.ChooseOne == 1);
			Assert.Contains(options, o => ReferenceEquals(o.Target, theirs) && o.ChooseOne == 2);

			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.Play(game, treant, theirs, 1);   // "Deal 3 damage to a minion"
			Assert.Equal(2, theirs.Health);
			Assert.Equal(hand - 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Treant_WithWrath_SecondOptionDealsOneAndDraws()
		{
			(Game game, IPlayable treant) = Find("Wrath");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.Play(game, treant, theirs, 2);   // "Deal 1 damage to a minion. Draw a card"
			Assert.Equal(4, theirs.Health);
			Assert.Equal(hand, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Treant_Targets_RespectElusive_LikeTheSpellItCasts()
		{
			foreach (string name in new[] { "Hex", "Wrath" })
			{
				(Game game, IPlayable treant) = Find(name);
				Minion dragon = CardPlayTestHelper.Board(game.Player2, "NEW1_023");   // Faerie Dragon, can't be targeted by spells
				Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
				Assert.True(dragon.CantBeTargetedBySpells);
				List<PlayerTask> options = PlayOptions(game, treant);
				Assert.Contains(options, o => ReferenceEquals(o.Target, yeti));
				Assert.DoesNotContain(options, o => ReferenceEquals(o.Target, dragon));
			}
		}

		[Fact]
		public void Treants_OfOneCarve_AreIndependentCards_AndTheNameShowsTheSpell()
		{
			Game game = WithTreants(5);
			IPlayable[] treants = Treants(game);
			Assert.Equal(3, treants.Select(t => t.Id).Distinct().Count());
			Assert.All(treants, t =>
			{
				Assert.Equal("Treant", t.Card.Name);
				Assert.Contains(SpellOf(game, t).Name, t.Card.Text);
			});
		}

		[Fact]
		public void CarvedTreant_SurvivesAGameClone_AndStillCastsItsSpell()
		{
			(Game game, IPlayable treant) = Find("Hex");
			Game clone = game.Clone();
			var copy = (IPlayable)clone.IdEntityDic[treant.Id];
			Assert.Equal(treant.Card[Carved], copy.Card[Carved]);
			Minion theirs = CardPlayTestHelper.Board(clone.Player2, "CS2_182");
			CardPlayTestHelper.Play(clone, copy, theirs);
			Assert.Equal("hexfrog", Assert.Single(clone.Player2.BoardZone).Card.Id);
		}

		[Fact]
		public void CarveIsDeterministicPerSeed()
		{
			string Signature(Game g) => string.Join(",", Treants(g).Select(t => SpellOf(g, t).Id));
			Assert.Equal(Signature(WithTreants(11)), Signature(WithTreants(11)));
		}
	}
}
