// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// after the review: the Fabled bundles of Medivh the Hallowed (Atiesh, Karazhan) and Lo'Gosh
	/// (Broll, Valeera), and the Herald level of Al'Akir's Charged Hands (replays: +1 / +2 / +4 by the Heralds before).
	/// </summary>
	public class FabledTest
	{
		private const string Medivh = "TIME_890", Atiesh = "TIME_890t", Karazhan = "TIME_890t2";
		private const string LoGosh = "TIME_850", Broll = "TIME_850t", Valeera = "TIME_850t1";

		private static Game Start(params string[] first)
		{
			List<Card> deck = first.Select(Cards.FromId)
				.Concat(Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 30 - first.Length)).ToList();
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.WARRIOR,
				Player1Deck = deck,
				Player2Deck = Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 30).ToList(),
				FillDecks = false,
				Shuffle = false,
				SkipMulligan = true,
				Logging = false
			});
			game.StartGame();
			return game;
		}

		private static int Count(Controller c, string id) =>
			c.DeckZone.Count(p => p.Card.Id == id) + c.HandZone.Count(p => p.Card.Id == id);

		[Fact]
		public void Medivh_BringsAtieshAndKarazhanIntoTheDeck()
		{
			Game game = Start(Medivh);
			Assert.Equal(1, Count(game.Player1, Atiesh));
			Assert.Equal(1, Count(game.Player1, Karazhan));
		}

		[Fact]
		public void LoGosh_BringsBrollAndValeeraIntoTheDeck()
		{
			Game game = Start(LoGosh);
			Assert.Equal(1, Count(game.Player1, Broll));
			Assert.Equal(1, Count(game.Player1, Valeera));
		}

		[Fact]
		public void Atiesh_CostsZeroWithMedivh_AndDoublesSpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable staff = CardPlayTestHelper.Hand(game, Atiesh);
			Assert.Equal(10, staff.Cost);
			FixtureGameBuilder.PlayMinion(game, Medivh);   // 10 mana spent
			Assert.Equal(0, staff.Cost);
			CardPlayTestHelper.Play(game, staff);
			Assert.Equal(Atiesh, game.Player1.Hero.Weapon?.Card.Id);
			int before = game.Player2.Hero.Health;
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Equal(before - 12, game.Player2.Hero.Health);
		}

		[Fact]
		public void Karazhan_CostsZeroWhileWieldingAtiesh_SummonsTwoEightCostMinions_AndMakesMedivhFree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable medivh = CardPlayTestHelper.Hand(game, Medivh);
			BoardAndWeaponFixture.PlayWeapon(game, Atiesh);   // 10 mana spent
			IPlayable sanctum = CardPlayTestHelper.Hand(game, Karazhan);
			Assert.Equal(0, sanctum.Cost);
			CardPlayTestHelper.Play(game, sanctum);
			Assert.Equal(0, medivh.Cost);
			LocationAndEnchantFixture.Activate(game, (Location)sanctum);
			List<Minion> summoned = game.Player1.BoardZone.Where(m => !(m is Location)).ToList();
            RandomCostSummonAssertions.AssertRandomCostMinions(
                summoned.ToArray(), expectedCount: 2, cost: 8, "Karazhan");
		}

		[Theory]
		[InlineData(0, 4)]    // level x1: +1 per Hand
		[InlineData(2, 6)]    // 2-3 Heralds: +2
		[InlineData(4, 10)]   // 4+ Heralds: +4
		public void AlAkir_ChargedHandsFollowTheHeraldLevel(int heralds, int attack)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			game.Player1[GameTag.HERALD_COLOSSAL_AMOUNT] = heralds;
			Minion alakir = FixtureGameBuilder.PlayMinion(game, "CATA_153");
			Assert.Equal(attack, alakir.AttackDamage);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(attack, p.Card.Cost));
		}
	}
}
