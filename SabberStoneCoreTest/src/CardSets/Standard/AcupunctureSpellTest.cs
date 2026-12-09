// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Spells (damage, armor, mana, draw, summons).
	/// </summary>
	public class AcupunctureSpellTest
	{
		// ---------------- VAC_419 Acupuncture ----------------

		[Fact]
		public void Acupuncture_DealsFourToBothHeroes()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "VAC_419"));
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		// ---------------- REV_249 The Light! It Burns! ----------------

		[Fact]
		public void TheLightItBurns_DealsDamageEqualToTheMinionsAttack()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "REV_249"), enemy);
			Assert.Equal(4, enemy.Damage);
		}

		// ---------------- VAC_428 Go with the Flow ----------------

		[Fact]
		public void GoWithTheFlow_EnemyMinion_IsFrozen()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "VAC_428"), enemy);
			Assert.True(enemy.IsFrozen);
			Assert.Equal(0, game.Player2.CurrentSpellPower);
		}

		[Fact]
		public void GoWithTheFlow_FriendlyMinion_GetsSpellDamage()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "VAC_428"), yeti);
			Assert.False(yeti.IsFrozen);
			Assert.Equal(1, game.Player1.CurrentSpellPower);
		}

		// ---------------- AV_109 Frozen Buckler ----------------

		[Fact]
		public void FrozenBuckler_GainsTen_LosesFiveAtTheStartOfYourNextTurn()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "AV_109"));
			Assert.Equal(10, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(10, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		// ---------------- BT_117 Bladestorm ----------------

		[Fact]
		public void Bladestorm_RepeatsUntilAMinionDies()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_117"));
			Assert.True(DrawAndTargetFixture.Dead(croc));
			Assert.Equal(3, yeti.Damage);
		}

		[Fact]
		public void Bladestorm_NoMinions_DoesNothing()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_117"));
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- CATA_528 Sigil of the Seas ----------------

		[Fact]
		public void SigilOfTheSeas_StartOfYourNextTurn_SummonsATauntNaga()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_528"));
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.PassRound(game);
			Minion naga = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CATA_528t", naga.Card.Id);
			Assert.True(naga.HasTaunt);
			CardPlayTestHelper.PassRound(game);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- EX1_197 Shadow Word: Ruin ----------------

		[Fact]
		public void ShadowWordRuin_DestroysMinionsWithFiveOrMoreAttack()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			Minion bigEnemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.CoreHound);
			Minion bigFriend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.CoreHound);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EX1_197"));
			Assert.True(DrawAndTargetFixture.Dead(bigEnemy));
			Assert.True(DrawAndTargetFixture.Dead(bigFriend));
			Assert.False(DrawAndTargetFixture.Dead(yeti));
		}

		// ---------------- AV_266 Windchill ----------------

		[Fact]
		public void Windchill_FreezesAMinion_AndDraws()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.SHAMAN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "AV_266"), enemy);
			Assert.True(enemy.IsFrozen);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- AV_295 Capture Coldtooth Mine ----------------

		[Theory]
		[InlineData(1, MinionPlayFixture.Croc)]
		[InlineData(2, MinionPlayFixture.CoreHound)]
		public void CaptureColdtoothMine_DrawsLowestOrHighestCost(int choice, string expected)
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, MinionPlayFixture.CoreHound, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "AV_295"), null, choice);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(expected, drawn.Card.Id);
		}

		// ---------------- BT_130 Overgrowth ----------------

		[Fact]
		public void Overgrowth_GainsTwoEmptyManaCrystals()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 5;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_130"));
			Assert.Equal(7, game.Player1.BaseMana);
			Assert.Equal(1, game.Player1.RemainingMana);
		}

		// ---------------- TTN_463 Wing Welding ----------------

		[Fact]
		public void WingWelding_DiscardsHighestCost_DealsItsCostToAllMinions()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			IPlayable croc = CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			IPlayable hound = CardPlayTestHelper.Hand(game, MinionPlayFixture.CoreHound);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "AT_020"); // 6/8
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "AT_020");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TTN_463"));
			Assert.True(DiscardFixture.Discarded(hound));
			Assert.Contains(croc, game.Player1.HandZone);
			Assert.Equal(7, enemy.Damage);
			Assert.Equal(7, friendly.Damage);
		}

		// ---------------- AV_322 Snowed In ----------------

		[Fact]
		public void SnowedIn_DestroysADamagedMinion_FreezesAllOthers()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			Minion damaged = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			damaged.Damage = 1;
			IPlayable card = CardPlayTestHelper.Hand(game, "AV_322");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, enemy));
			CardPlayTestHelper.Play(game, card, damaged);
			Assert.True(DrawAndTargetFixture.Dead(damaged));
			Assert.True(enemy.IsFrozen);
			Assert.True(friendly.IsFrozen);
		}

		// ---------------- BAR_913 Altar of Fire ----------------

		[Fact]
		public void AltarOfFire_DestroysTheTopThreeCardsOfEachDeck()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARLOCK);
			DiscardFixture.FillDeck(game.Player1, 5);
			DiscardFixture.FillDeck(game.Player2, 5);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_913"));
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player2.DeckZone.Count);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- GDB_852 Arkonite Revelation ----------------

		[Fact]
		public void ArkoniteRevelation_DrawnSpell_CostsOneLess()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, "CS2_029");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_852"));
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(3, drawn.Cost);
		}

		[Fact]
		public void ArkoniteRevelation_DrawnMinion_FullCost()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_852"));
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(4, drawn.Cost);
		}

		// ---------------- CATA_302 Mend ----------------

		[Fact]
		public void Mend_RestoresAMinionToFull_AndDraws()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			yeti.Damage = 4;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_302"), yeti);
			Assert.Equal(0, yeti.Damage);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- EDR_814 Infested Breath / EDR_810t Bloated Leech ----------------

		[Fact]
		public void InfestedBreath_DealsTwo_AndSummonsABloatedLeech()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EDR_814"), enemy);
			Assert.Equal(2, enemy.Damage);
			Minion leech = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("EDR_810t", leech.Card.Id);
		}

		/// <summary>
		/// Replays: the steal is two enchantments (EDR_810e -1 Health on the enemy, EDR_810e2 +1 Health on the hero,
		/// 30 -> 31), not damage and healing.
		/// </summary>
		[Fact]
		public void BloatedLeech_EndOfTurn_HeroStealsOneHealthFromTheLowestHealthEnemy()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Board(game.Player1, "EDR_810t");
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			game.Player1.Hero.Damage = 5;
			CardPlayTestHelper.EndTurn(game);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(5, yeti.Health);
			Assert.Equal(31, game.Player1.Hero.BaseHealth);
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		// ---------------- END_007 Press the Advantage ----------------

		[Fact]
		public void PressTheAdvantage_DamageAttackDrawArmor()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			DiscardFixture.FillDeck(game.Player1, 3);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "END_007"), game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(1, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- TIME_023 Contingency ----------------

		[Fact]
		public void Contingency_DrawsTheBottomTwoCards()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", MinionPlayFixture.Croc, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_023"));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, MinionPlayFixture.Croc));
		}

		// ---------------- BT_175 Twin Slice ----------------

		[Fact]
		public void TwinSlice_GivesPlusTwoAttack_AndAddsSecondSlice()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_175"));
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			IPlayable second = game.Player1.HandZone.Single(p => p.Card.Id == "BT_175t");
			CardPlayTestHelper.Play(game, second);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- ONY_021 Scale of Onyxia ----------------

		[Fact]
		public void ScaleOfOnyxia_FillsTheBoardWithRushWhelps()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ONY_021"));
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "ONY_001t"));
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == "ONY_001t"), m => Assert.True(m.IsRush));
		}

		// ---------------- MIS_301 Overgrown Beanstalk ----------------

		[Fact]
		public void OvergrownBeanstalk_SummonsATreant_DrawsPerTreant()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.DRUID);
			DiscardFixture.FillDeck(game.Player1, 5);
			CardPlayTestHelper.Board(game.Player1, "SW_422t");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_301"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "MIS_301t"));
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- TIME_750 Precursory Strike ----------------

		[Fact]
		public void PrecursoryStrike_HoldingAFiveCostMinion_DrawsAMinion()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Croc, "CS2_029", "CS2_029");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.CoreHound);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_750"), enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, MinionPlayFixture.Croc));
		}

		[Fact]
		public void PrecursoryStrike_NoBigMinion_NoDraw()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Croc, "CS2_029", "CS2_029");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_750"), enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Single(game.Player1.HandZone);
		}
	}
}
