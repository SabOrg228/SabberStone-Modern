// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Damage spells. Random splits are asserted by totals or by
	/// boards where every legal sequence ends in the same state.
	/// </summary>
	public class DamageTest
	{
		// ---------------- WW_405 Fan the Hammer ----------------

		// Replays (WW_405): each missile picks the lowest Health enemy at that moment, the hero included;
		// a minion already at lethal damage stops being a target.
		[Fact]
		public void FanTheHammer_EachMissileHitsTheLowestHealthEnemy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_405");
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void FanTheHammer_HeroTakesTheMissileOnceItIsTheLowest()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			game.Player2.Hero.Damage = 24;
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_405");
			Assert.True(DrawAndTargetFixture.Dead(yeti));
			Assert.Equal(5, game.Player2.Hero.Health);
		}

		// ---------------- TTN_460 Mortal Eradication ----------------

		[Fact]
		public void MortalEradication_SplitsAmongEnemyMinions_AndHealsTwoPerKill()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			Minion[] raiders = Enumerable.Range(0, 3).Select(_ => CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider)).ToArray();
			CardPlayTestHelper.PlayFromHand(game, "TTN_460");
			Assert.All(raiders, r => Assert.True(DrawAndTargetFixture.Dead(r)));
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		// ---------------- CATA_582 Searing Fissure ----------------

		[Fact]
		public void SearingFissure_OneToAllMinions_HeroGainsThreeAttackThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_582");
			Assert.Equal(1, mine.Damage);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(3, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- END_014 Synchronized Spark ----------------

		[Fact]
		public void SynchronizedSpark_Kill_BuffsARandomFriendlyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "END_014"), raider);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(7, mine.AttackDamage);
			Assert.Equal(8, mine.Health);
		}

		[Fact]
		public void SynchronizedSpark_Survives_NoBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable card = CardPlayTestHelper.Hand(game, "END_014");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, mine));
			CardPlayTestHelper.Play(game, card, theirs);
			Assert.Equal(3, theirs.Damage);
			Assert.Equal(4, mine.AttackDamage);
		}

		// ---------------- GDB_902 Infiltrate ----------------

		[Fact]
		public void Infiltrate_DealsThreeToAllOtherMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion chosen = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GDB_902"), chosen);
			Assert.Equal(0, chosen.Damage);
			Assert.Equal(3, mine.Damage);
			Assert.Equal(3, other.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- NX2_012 Rake ----------------

		[Fact]
		public void Rake_HeroGainsTwoAttack_ThenDealsHeroAttackToAMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "NX2_012"), theirs);
			Assert.Equal(5, game.Player1.Hero.AttackDamage);
			Assert.True(DrawAndTargetFixture.Dead(theirs));
		}

		// ---------------- TIME_218 Static Shock ----------------

		[Fact]
		public void StaticShock_OneDamage_HeroGainsOneAttackThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_218"), theirs);
			Assert.Equal(1, theirs.Damage);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		// ---------------- TLC_901 Fumigate ----------------

		[Fact]
		public void Fumigate_HitsTheTargetAndAllOthersOfItsMinionType()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion myBeast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion otherBeast = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TLC_901"), target);
			Assert.True(DrawAndTargetFixture.Dead(target));
			Assert.True(DrawAndTargetFixture.Dead(myBeast));
			Assert.Equal(3, otherBeast.Damage);
			Assert.Equal(0, yeti.Damage);
		}

		// ---------------- TOY_377 Frost Lich Cross-Stitch ----------------

		[Fact]
		public void FrostLichCrossStitch_Kill_SummonsAWaterElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_377"), raider);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "CS2_033"));
		}

		[Fact]
		public void FrostLichCrossStitch_Survives_NoElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TOY_377"), yeti);
			Assert.Equal(3, yeti.Damage);
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- VAC_953 Rising Waves ----------------

		[Fact]
		public void RisingWaves_NoneDie_DealsTwoMore()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "VAC_953");
			Assert.Equal(4, a.Damage);
			Assert.Equal(4, b.Damage);
		}

		[Fact]
		public void RisingWaves_SomethingDies_StopsAtTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "VAC_953");
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(2, yeti.Damage);
		}

		// ---------------- WORK_014 Demonic Deal ----------------

		[Fact]
		public void DemonicDeal_LifestealFour_PutsABigDemonOnTopOfDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WORK_014"), theirs);
			Assert.Equal(4, theirs.Damage);
			Assert.Equal(24, game.Player1.Hero.Health);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Card top = game.Player1.DeckZone.TopCard.Card;
			Assert.True(top.IsRace(Race.DEMON));
			Assert.True(top.Cost >= 5);
		}

		// ---------------- BAR_311 Devouring Plague ----------------

		[Fact]
		public void DevouringPlague_FourSplitAmongEnemyMinions_WithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_311");
			Assert.Equal(4, a.Damage + b.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(24, game.Player1.Hero.Health);
		}

		// ---------------- END_020 Eternal Toil ----------------

		[Fact]
		public void EternalToil_Survives_DrawsACard()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "END_020"), yeti);
			Assert.Equal(1, yeti.Damage);
			Assert.Single(game.Player1.HandZone);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void EternalToil_Dies_SummonsARandomOneCostMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "END_020"), wisp);
			Assert.True(DrawAndTargetFixture.Dead(wisp));
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(1, summoned.Card.Cost);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- SW_090 Touch of the Nathrezim ----------------

		[Fact]
		public void TouchOfTheNathrezim_Kill_RestoresThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			Minion raider = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SW_090"), raider);
			Assert.True(DrawAndTargetFixture.Dead(raider));
			Assert.Equal(23, game.Player1.Hero.Health);
		}

		[Fact]
		public void TouchOfTheNathrezim_Survives_NoHeal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SW_090"), yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(20, game.Player1.Hero.Health);
		}

		// ---------------- TIME_855 Arcane Barrage ----------------

		[Fact]
		public void ArcaneBarrage_ThreeToTarget_TwoToTwoOtherEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TIME_855"), game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(2, a.Damage);
			Assert.Equal(2, b.Damage);
			Assert.Equal(0, mine.Damage);
		}

		// ---------------- BAR_801 Wound Prey ----------------

		[Fact]
		public void WoundPrey_DealsOne_SummonsARushHyena()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_801"), game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Minion hyena = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BAR_035t", hyena.Card.Id);
			Assert.True(hyena.IsRush);
		}

		// ---------------- CATA_485 Sleet Storm ----------------

		[Fact]
		public void SleetStorm_TwoToTarget_OneToARandomEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_485"), game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(1, theirs.Damage);
		}

		// ---------------- DED_518 Man the Cannons ----------------

		[Fact]
		public void ManTheCannons_ThreeToTarget_OneToAllOtherMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion other = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DED_518"), target);
			Assert.Equal(3, target.Damage);
			Assert.Equal(1, other.Damage);
			Assert.Equal(1, mine.Damage);
		}

		// ---------------- DINO_406 Fire Breath ----------------

		[Fact]
		public void FireBreath_DealsFour_BuffsYourElementals()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion elemental = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Elemental);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DINO_406"), game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(3, elemental.AttackDamage);
			Assert.Equal(4, elemental.Health);
			Assert.Equal(4, yeti.AttackDamage);
		}

		// ---------------- CORE_BAR_541 Runed Orb ----------------

		[Fact]
		public void RunedOrb_DealsTwo_DiscoversASpell()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CORE_BAR_541"), game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Equal(CardType.SPELL, c.Type));
		}

		// ---------------- YOG_301 Encroaching Insanity ----------------

		[Fact]
		public void EncroachingInsanity_BothPlayersTakeFatigueTwice()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.ClearDeck(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "YOG_301");
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(2, game.Player1.Hero.Fatigue);
			Assert.Equal(2, game.Player2.Hero.Fatigue);
		}
	}
}
