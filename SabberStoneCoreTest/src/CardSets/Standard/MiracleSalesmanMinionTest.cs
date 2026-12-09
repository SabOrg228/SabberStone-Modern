// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Minions with battlecries, deathrattles and triggers.
	/// </summary>
	public class MiracleSalesmanMinionTest
	{
		// ---------------- WW_331 Miracle Salesman ----------------

		[Fact]
		public void MiracleSalesman_Deathrattle_GetsATradeableSnakeOil()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "WW_331"));
			IPlayable oil = game.Player1.HandZone.Single(p => p.Card.Id == "WW_331t");
			Assert.Equal(0, oil.Cost);
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, oil));
		}

		[Fact]
		public void SnakeOil_DealsZeroDamage()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WW_331t"), enemy);
			Assert.Equal(0, enemy.Damage);
		}

		// ---------------- SC_010 Zergling ----------------

		[Fact]
		public void Zergling_SummonsAnotherZergling()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SC_010"));
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal("SC_010", m.Card.Id));
		}

		// ---------------- SW_075 Elwynn Boar ----------------

		private static void BoarsDie(Game game, int count)
		{
			for (int i = 0; i < count; i++)
				CardPlayTestHelper.Board(game.Player1, "SW_075");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_062")); // Hellfire: 3 damage to all characters
		}

		[Fact]
		public void ElwynnBoar_TenthBoarDies_EquipsTheSword()
		{
			Game game = DrawAndTargetFixture.NewGame();
			BoarsDie(game, 7);
			Assert.Null(game.Player1.Hero.Weapon);
			BoarsDie(game, 3);
			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal("SW_075t", game.Player1.Hero.Weapon.Card.Id);
			Assert.Equal(15, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void ElwynnBoar_NineBoars_NoSword()
		{
			Game game = DrawAndTargetFixture.NewGame();
			BoarsDie(game, 7);
			BoarsDie(game, 2);
			Assert.Null(game.Player1.Hero.Weapon);
		}

		[Fact]
		public void SwordOfAThousandTruths_AfterHeroAttacks_DestroysOpponentManaCrystals()
		{
			Game game = DrawAndTargetFixture.NewGame();
			game.Player2.BaseMana = 8;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SW_075t"));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(15, game.Player2.Hero.Damage);
			Assert.Equal(0, game.Player2.BaseMana);
		}

		// ---------------- CAP_107 Cannonmaster ----------------

		[Fact]
		public void Cannonmaster_GetsACannoneer_ThatShootsAtEndOfTurn()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CAP_107"));
			IPlayable cannoneer = game.Player1.HandZone.Single(p => p.Card.Id == "CAP_107t");
			CardPlayTestHelper.Play(game, cannoneer);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		// ---------------- VAC_938 Hozen Roughhouser ----------------

		[Fact]
		public void HozenRoughhouser_WhenAnotherPirateAttacks_GivesItPlusOne()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "VAC_938");
			Minion pirate = CardPlayTestHelper.Board(game.Player1, "CS2_146"); // Southsea Deckhand 2/1
			CardPlayTestHelper.Attack(game, pirate, game.Player2.Hero);
			Assert.Equal(3, pirate.AttackDamage);
			Assert.Equal(2, pirate.Health);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void HozenRoughhouser_NonPirateOrItself_NoBuff()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion hozen = CardPlayTestHelper.Board(game.Player1, "VAC_938");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Attack(game, yeti, game.Player2.Hero);
			CardPlayTestHelper.Attack(game, hozen, game.Player2.Hero);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(2, hozen.AttackDamage);
		}

		// ---------------- TSC_928 Security Automaton ----------------

		[Fact]
		public void SecurityAutomaton_AfterYouSummonAMech_GainsPlusOne()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion automaton = CardPlayTestHelper.Board(game.Player1, "TSC_928");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EX1_556"));
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_182"));
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EX1_556", game.Player1));
			Assert.Equal(3, automaton.AttackDamage);
			Assert.Equal(5, automaton.Health);
		}

		// ---------------- TID_098 Myrmidon ----------------

		[Fact]
		public void Myrmidon_AfterYouCastASpellOnIt_DrawsACard()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			DiscardFixture.FillDeck(game.Player1, 3);
			Minion myrmidon = CardPlayTestHelper.Board(game.Player1, "TID_098");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_087"), yeti);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_087"), myrmidon);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- MIS_703 INFERNAL! ----------------

		[Fact]
		public void Infernal_SetsRemainingHealthToFifteen()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_703"));
			Assert.Equal(15, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.BaseHealth);
		}

		[Fact]
		public void Infernal_LowHealth_IsRaisedToFifteen()
		{
			Game game = DrawAndTargetFixture.NewGame();
			game.Player1.Hero.Damage = 22;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_703"));
			Assert.Equal(15, game.Player1.Hero.Health);
		}

		// ---------------- WW_440 Thunderbringer ----------------

		[Fact]
		public void Thunderbringer_Deathrattle_SummonsAnElementalAndABeastFromDeck()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "UNG_809", "CS2_172", "CS2_182");
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "WW_440"));
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "UNG_809");
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "CS2_172");
			Assert.Single(game.Player1.DeckZone);
		}

		[Fact]
		public void Thunderbringer_NoBeastInDeck_SummonsOnlyTheElemental()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "UNG_809", "CS2_182");
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "WW_440"));
			Assert.Single(game.Player1.BoardZone);
			Assert.Equal("UNG_809", game.Player1.BoardZone[0].Card.Id);
		}

		// ---------------- TLC_255 Crystal Tender ----------------

		[Fact]
		public void CrystalTender_GainsEmptyCrystalsUpToTheOpponent()
		{
			Game game = DrawAndTargetFixture.NewGame();
			game.Player1.BaseMana = 5;
			game.Player2.BaseMana = 8;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TLC_255"));
			Assert.Equal(8, game.Player1.BaseMana);
			Assert.Equal(3, game.Player1.RemainingMana);
		}

		[Fact]
		public void CrystalTender_AlreadyAhead_NoChange()
		{
			Game game = DrawAndTargetFixture.NewGame();
			game.Player1.BaseMana = 8;
			game.Player2.BaseMana = 5;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TLC_255"));
			Assert.Equal(8, game.Player1.BaseMana);
			Assert.Equal(6, game.Player1.RemainingMana);
		}

		// ---------------- TSC_059 Bubblebot ----------------

		[Fact]
		public void Bubblebot_GivesOtherMechsDivineShieldAndTaunt()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "EX1_556");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			var bot = (Minion)CardPlayTestHelper.PlayFromHand(game, "TSC_059");
			Assert.True(golem.HasDivineShield);
			Assert.True(golem.HasTaunt);
			Assert.False(yeti.HasDivineShield);
			Assert.False(bot.HasDivineShield);
		}

		// ---------------- TSC_828 Priestess Valishj ----------------

		[Fact]
		public void PriestessValishj_RefreshesACrystalPerSpellCastThisTurn()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS1_130"), ogre); // Holy Smite
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS1_130"), ogre);
			int before = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TSC_828"));
			Assert.Equal(before - 1 + 2, game.Player1.RemainingMana);
		}

		// ---------------- WON_065 Ship's Chirurgeon ----------------

		[Fact]
		public void ShipsChirurgeon_AfterYouSummonAMinion_GivesItPlusOneHealth()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "WON_065");
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
		}

		// ---------------- AV_312 Sacrificial Summoner ----------------

		[Fact]
		public void SacrificialSummoner_DestroysAMinion_SummonsOneCostingOneMoreFromDeck()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "EX1_284", "CS2_182", "CS2_200");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "AV_312");
			CardPlayTestHelper.Play(game, card, yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "EX1_284");
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void SacrificialSummoner_NoMatchingCost_SummonsNothing()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_200");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "AV_312"), yeti);
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- SCH_526 Lord Barov ----------------

		[Fact]
		public void LordBarov_SetsOtherMinionsHealthToOne_DeathrattleDealsOneToAll()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			var barov = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_526");
			Assert.Equal(1, own.Health);
			Assert.Equal(1, enemy.Health);
			Assert.Equal(2, barov.Health);
			FixtureGameBuilder.Kill(game, barov);
			Assert.True(DrawAndTargetFixture.Dead(own));
			Assert.True(DrawAndTargetFixture.Dead(enemy));
		}
	}
}
