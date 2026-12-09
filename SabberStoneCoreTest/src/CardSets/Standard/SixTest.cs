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
	public class SixTest
	{
		private static Game DeckGame(params string[] replacedCards)
		{
			var deck = TestUtils.VanillaDeck();
			for (int i = 0; i < deck.Count; i++)
				deck[i] = Cards.FromId(i < replacedCards.Length ? replacedCards[i] : "CS2_182");
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.DRUID, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = deck, Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			return game;
		}

		private static Game UniqueDeckGame()
		{
			string[] unique = Cards.All.Where(c => c.Collectible && c.Type == CardType.MINION && c.Class == CardClass.NEUTRAL)
				.Select(c => c.Id).Distinct().OrderBy(id => id, System.StringComparer.Ordinal).Take(30).ToArray();
			return DeckGame(unique);
		}

		private static void HeroAttack(Game game, ICharacter target)
		{
			PlayerTask attack = game.CurrentPlayer.Options()
				.First(o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && o.Target == target);
			Assert.True(game.Process(attack));
		}

		private static void MinionAttack(Game game, Minion attacker, ICharacter target)
		{
			PlayerTask attack = game.CurrentPlayer.Options()
				.First(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == attacker && o.Target == target);
			Assert.True(game.Process(attack));
		}

		// TLC_820 / TLC_813: the server creates one token; +2 on a friendly minion , -2 on an enemy .
		[Fact]
		public void TLC_820_DeathrattleAddsPurifyingVines()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion ecologist = FixtureGameBuilder.PlayMinion(game, "TLC_820");
			FixtureGameBuilder.Kill(game, ecologist);
			IPlayable vines = game.Player1.HandZone.Last();
			Assert.Equal("TLC_813", vines.Card.Id);
			Assert.Equal(1, vines.Cost);
			Assert.Equal(5, vines.Card[GameTag.SPELL_SCHOOL]);
		}

		[Fact]
		public void TLC_813_GivesFriendlyPlusTwoHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TLC_813", friend);
			Assert.Equal(7, friend.Health);
		}

		[Fact]
		public void TLC_813_TakesTwoHealthFromEnemyAndCanKill()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion big = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion small = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "TLC_813", big);
			Assert.Equal(3, big.Health);
			CardPlayTestHelper.PlayFromHand(game, "TLC_813", small);
			Assert.DoesNotContain(small, game.Player2.BoardZone);
		}

		// WW_364: CHANGE_ENTITY in hand after a card of another class .
		[Fact]
		public void WW_364_TransformsAfterPlayingAnotherClassSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "WW_364");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "WW_364t");
		}

		[Fact]
		public void WW_364_TransformsAfterPlayingAnotherClassMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "WW_364");
			FixtureGameBuilder.PlayMinion(game, "VAC_328"); // Meltemental, a class card outside Rogue
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "WW_364t");
		}

		[Fact]
		public void WW_364_IgnoresOwnClassAndNeutralCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Hand(game, "WW_364");
			FixtureGameBuilder.PlayMinion(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_072", CardPlayTestHelper.Board(game.Player2, "CS2_182"));
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "WW_364");
		}

		[Fact]
		public void WW_364_DoesNotTransformOnBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion velarok = FixtureGameBuilder.PlayMinion(game, "WW_364");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal("WW_364", velarok.Card.Id);
		}

		[Fact]
		public void WW_364t_AttackDiscoversOtherClassCardCheaper()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.NumCardsDrawnThisTurn = 0; // Isolate Velarok's discount from draw-based card costs.
			Minion velarok = FixtureGameBuilder.PlayMinion(game, "WW_364t");
			MinionAttack(game, velarok, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.False(Cards.IsClassOrNeutral(card, CardClass.ROGUE)));
			Card picked = offers[0];
			CardPlayTestHelper.Pick(game, 0);
			IPlayable result = game.Player1.HandZone.Last();
			Assert.Equal(picked.Id, result.Card.Id);
			Assert.Equal(System.Math.Max(0, picked.Cost - 3), result.Cost);
		}

		[Fact]
		public void WW_364t_CloneResolvesDiscoverIndependently()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion velarok = FixtureGameBuilder.PlayMinion(game, "WW_364t");
			Game clone = game.Clone(resetRandomSeed: false);
			MinionAttack(clone, (Minion)clone.IdEntityDic[velarok.Id], clone.Player2.Hero);
			Assert.NotNull(clone.Player1.Choice);
			Assert.Null(game.Player1.Choice);
		}

		// SCH_235:  hits one minion three times, 8 -> 7 -> 6 -> 5;  goes 1 -> 0 -> 0.
		[Fact]
		public void SCH_235_SingleTargetDevolvesThreeTimes()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int baseCost = target.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "SCH_235");
			Minion result = Assert.Single(game.Player2.BoardZone);
			Assert.Equal(baseCost - 3, result.Card.Cost);
			Assert.Equal(target.Id, result.Id);
		}

		[Fact]
		public void SCH_235_ZeroCostStaysAtZero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "SCH_235");
			Assert.Equal(0, Assert.Single(game.Player2.BoardZone).Card.Cost);
		}

		[Fact]
		public void SCH_235_NoFriendlyMinionChanges()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "SCH_235");
			Assert.Equal("CS2_182", friend.Card.Id);
		}

		// DINO_412: results are hidden in the replays; the pool follows the card text.
		[Fact]
		public void DINO_412_EndOfTurnAddsMultiTypeMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "DINO_412");
			int before = game.Player1.HandZone.Count;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(before + 1, game.Player1.HandZone.Count);
			Card card = game.Player1.HandZone.Last().Card;
			Assert.Equal(CardType.MINION, card.Type);
			Assert.True(card.HasMultipleRaces);
		}

		[Fact]
		public void DINO_412_OnlyOnOwnTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "DINO_412");
			CardPlayTestHelper.EndTurn(game);
			int hand = game.Player1.HandZone.Count;
			game.Player1.DeckZone.GetAll().ToList().ForEach(card => game.Player1.DeckZone.Remove(card));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(hand, game.Player1.HandZone.Count);
		}

		[Fact]
		public void MultipleRaces_PoolHasDualRacesAndAmalgam()
		{
			Assert.True(Cards.FromId("VAC_958").HasMultipleRaces);
			Assert.False(Cards.FromId("CS2_231").HasMultipleRaces);
			Assert.True(Cards.AllWild.Count(c => c.Type == CardType.MINION && c.HasMultipleRaces) > 10);
		}

		// TIME_444: ten replay results are all demons outside Standard, of any class.
		[Fact]
		public void TIME_444_DeathrattleGetsDemonFromThePast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TIME_444");
			Weapon glaive = game.Player1.Hero.Weapon;
			Assert.Equal(2, glaive.AttackDamage);
			Assert.Equal(2, glaive.Durability);
			glaive.Durability = 1;
			int before = game.Player1.HandZone.Count;
			HeroAttack(game, game.Player2.Hero);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(before + 1, game.Player1.HandZone.Count);
			Card demon = game.Player1.HandZone.Last().Card;
			Assert.True(demon.IsRace(Race.DEMON));
			Assert.DoesNotContain(demon, Cards.AllStandard);
		}

		// WW_824:  creates WW_824t on the board; its start-of-turn Discover costs 4 less.
		[Fact]
		public void WW_824_NoDuplicatesSummonsNest()
		{
			Game game = UniqueDeckGame();
			FixtureGameBuilder.PlayMinion(game, "WW_824");
			Minion nest = game.Player1.BoardZone.Single(m => m.Card.Id == "WW_824t");
			Assert.True(nest.Untouchable);
		}

		[Fact]
		public void WW_824_DuplicatesDoNotSummonNest()
		{
			Game game = DeckGame();
			FixtureGameBuilder.PlayMinion(game, "WW_824");
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "WW_824t");
		}

		[Fact]
		public void WW_824t_OwnTurnStartDiscoversDragonCheaper()
		{
			Game game = UniqueDeckGame();
			FixtureGameBuilder.PlayMinion(game, "WW_824");
			CardPlayTestHelper.EndTurn(game);
			Assert.Null(game.Player1.Choice);
			CardPlayTestHelper.EndTurn(game);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.True(card.IsRace(Race.DRAGON)));
			Card picked = offers[0];
			CardPlayTestHelper.Pick(game, 0);
			IPlayable result = game.Player1.HandZone.First(p => p.Card == picked);
			Assert.Equal(System.Math.Max(0, picked.Cost - 4), result.Cost);
		}
	}
}
