// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>subsystem F: Colossal minions, Herald-scaled limbs and "after this gains stats".</summary>
	public class ColossalTest
	{
		private const string Naturalize = "EX1_161";

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		private static Minion[] Mine(Game g) => g.Player1.BoardZone.GetAll().ToArray();

		private static Minion[] Limbs(Game g, string prefix) => Mine(g).Where(m => m.Card.Id.StartsWith(prefix)).ToArray();

		private static void SetHeralds(Game g, int count) => g.Player1[GameTag.HERALD_COLOSSAL_AMOUNT] = count;

		[Fact]
		public void DalaranChampion_GainsAnExtraOneOneAfterGainingStats()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion champion = FixtureGameBuilder.PlayMinion(g, "JAIL_330");
			CardPlayTestHelper.PlayFromHand(g, "CS2_092", champion); // Blessing of Kings +4/+4
			Assert.Equal(3 + 4 + 1, champion.AttackDamage);
			Assert.Equal(3 + 4 + 1, champion.Health);
		}

		[Fact]
		public void Wickerfang_GainsWhatItsLegsGain()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion fang = FixtureGameBuilder.PlayMinion(g, "CATA_139");
			Assert.Equal(4, Limbs(g, "CATA_139t").Length);
			CardPlayTestHelper.EndTurn(g);
			Assert.All(Limbs(g, "CATA_139t"), leg => Assert.Equal((1, 3), (leg.AttackDamage, leg.Health)));
			Assert.Equal(0 + 4, fang.AttackDamage);
			Assert.Equal(5 + 4, fang.Health);
		}

		[Fact]
		public void Ragnaros_EndOfTurnTriggersTheHandsDeathrattles()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(g, "CATA_150");
			Minion[] hands = Limbs(g, "CATA_150t");
			Assert.Equal(2, hands.Length);
			Assert.All(hands, h => Assert.Equal((2, 1, 2), (h.AttackDamage, h.Health, h[GameTag.TAG_SCRIPT_DATA_NUM_1])));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(30 - 2 * 2, g.Player2.Hero.Health);
			Assert.Equal(2, Limbs(g, "CATA_150t").Length);
		}

		[Fact]
		public void Ragnaros_HandsScaleWithTheHeraldLevel()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			SetHeralds(g, 2);
			FixtureGameBuilder.PlayMinion(g, "CATA_150");
			Assert.All(Limbs(g, "CATA_150t"), h => Assert.Equal((4, 2, 4), (h.AttackDamage, h.Health, h[GameTag.TAG_SCRIPT_DATA_NUM_1])));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(30 - 2 * 4, g.Player2.Hero.Health);
		}

		[Fact]
		public void Chogall_ArmsDestroyMinionsInTheEnemyDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Moonfire);
			FixtureGameBuilder.PlayMinion(g, "CATA_726");
			Minion[] arms = Limbs(g, "CATA_726t");
			Assert.Equal(2, arms.Length);
			CardPlayTestHelper.EndTurn(g);
			// Two Yetis destroyed in the deck; the opponent then drew Moonfire from the top.
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti }, g.Player2.DeckZone.Select(p => p.Card.Id).ToArray());
			Assert.Equal(2, g.Player2.GraveyardZone.Count(p => p.Card.Id == BoardAndWeaponFixture.Yeti));
			Assert.All(arms, a => Assert.Equal((1 + 2, 1 + 2), (a.AttackDamage, a.Health)));
			Assert.Equal(3, Mine(g).Length);
		}

		[Fact]
		public void Sinestra_WingsGiveCheaperOtherClassSpells_AndOtherClassSpellsCastTwice()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(g, "CATA_154");
			Assert.Equal(2, Limbs(g, "CATA_154t").Length);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.NotEqual(CardClass.ROGUE, p.Card.Class);
				Assert.Equal(System.Math.Max(0, p.Card.Cost - 1), p.Cost);
			});
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero); // Druid spell
			Assert.Equal(30 - 2, g.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(g, "CS2_072", CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti)); // Backstab, Rogue: once
			Assert.Equal(5 - 2, g.Player2.BoardZone.Single().Health);
		}


		[Fact]
		public void ArisenOnyxia_OnYourTurnHeroDamageBecomesMaxHealth()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(g, "CATA_155");
			Assert.Equal(2, Limbs(g, "CATA_155t").Length);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.True(p.Card.Type == CardType.MINION && p.Card.Cost == 2, p.Card.Id));
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, p[GameTag.CARD_COSTS_HEALTH]));
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player1.Hero);
			Assert.Equal(30 + 6, g.Player1.Hero.Health);
			Assert.Equal(30 + 6, g.Player1.Hero.BaseHealth);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player1.Hero);
			Assert.Equal(30, g.Player1.Hero.Health);
		}

		[Fact]
		public void Xhilag_StalksDealTwo_ThenOneMoreEachTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(g, "TSC_219");
			Assert.Equal(4, Limbs(g, "TSC_219t").Length);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(30 - 4 * 2, g.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(30 - 4 * 2 - 4 * 3, g.Player2.Hero.Health);
		}

		[Fact]
		public void Nellie_DiscoveredCrewComesBackFromTheShipAtOneCost()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(g, "TSC_660");
			Minion ship = Limbs(g, "TSC_660t").Single();
			var crew = new string[3];
			for (int i = 0; i < 3; i++)
			{
				Card[] offered = CardPlayTestHelper.ChoiceCards(g);
				Assert.All(offered, c => Assert.True(c.Type == CardType.MINION && c.IsRace(Race.PIRATE), c.Id));
				crew[i] = CardPlayTestHelper.Pick(g, 0).Card.Id;
			}
			Assert.Empty(g.Player1.HandZone);
			Assert.Null(g.Player1.Choice);
			FixtureGameBuilder.Kill(g, ship);
			Assert.Equal(crew.OrderBy(x => x), g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
			Assert.All(g.Player1.HandZone, p => Assert.Equal(1, p.Cost));
		}

		[Fact]
		public void Gigafin_DevoursEnemyMinions_AndSpitsThemBack()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			Minion gigafin = FixtureGameBuilder.PlayMinion(g, "TSC_962");
			Assert.Empty(g.Player2.BoardZone);
			FixtureGameBuilder.Kill(g, gigafin);
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc }, g.Player2.BoardZone.Select(m => m.Card.Id).ToArray());
		}

		[Fact]
		public void GigafinsMaw_DestroysTheDevouredMinionsForGood()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion gigafin = FixtureGameBuilder.PlayMinion(g, "TSC_962");
			Minion maw = Limbs(g, "TSC_962t").Single();
			FixtureGameBuilder.Kill(g, maw);
			Assert.Equal(1, g.Player2.GraveyardZone.Count(p => p.Card.Id == BoardAndWeaponFixture.Yeti));
			FixtureGameBuilder.Kill(g, gigafin);
			Assert.Empty(g.Player2.BoardZone);
		}

		[Fact]
		public void PrimordialLord_GetsAColossalFromThePast_ThatCostsZero()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "CATA_EVENT_000");
			IPlayable got = g.Player1.HandZone.Single();
			Assert.Equal(1, got.Card[GameTag.COLOSSAL]);
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.Equal(0, got.Cost);
		}

		[Fact]
		public void ClashOfTheColossals_BothPlayersGetOne_MineCostsTwoLess()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "TID_715");
			IPlayable mine = g.Player1.HandZone.Single();
			IPlayable theirs = g.Player2.HandZone.Single();
			Assert.Equal(1, mine.Card[GameTag.COLOSSAL]);
			Assert.Equal(1, theirs.Card[GameTag.COLOSSAL]);
			Assert.Equal(mine.Card.Cost - 2, mine.Cost);
			Assert.Equal(theirs.Card.Cost, theirs.Cost);
		}
	}
}
