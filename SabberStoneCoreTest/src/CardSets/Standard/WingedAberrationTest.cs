// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Every check goes through Options() -> Game.Process().</summary>
	public class WingedAberrationTest
	{
		private const string WarGolem = "CS2_186";   // 7/7, 7 mana

		[Theory]
		[InlineData(true, 2, true)]
		[InlineData(false, 0, false)]
		public void WingedAberration_ComboOverloadsForImmuneAndWindfury(bool combo, int overload, bool bonus)
		{
			Game g = BoardAndWeaponFixture.NewGame();
			if (combo) CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
			Minion m = FixtureGameBuilder.PlayMinion(g, "END_032");
			Assert.Equal(overload, g.Player1.OverloadOwed);
			Assert.Equal(bonus, m.HasWindfury);
			Assert.Equal(bonus, m.IsImmune);
		}

		[Theory]
		[InlineData(true, 4)]
		[InlineData(false, 1)]
		public void Cindersword_GainsThreeAttackWithADarkGiftMinionInHand(bool gift, int attack)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			IPlayable held = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			if (gift) held[GameTag.HAS_DARK_GIFT] = 1;
			CardPlayTestHelper.PlayFromHand(g, "FIR_922");
			Assert.Equal(attack, g.Player1.Hero.Weapon.AttackDamage);
		}

		[Theory]
		[InlineData(true, 3, 6)]
		[InlineData(false, 0, 0)]
		public void DragonTurtle_HeroGainsAttackAndArmorWithADarkGiftMinionInHand(bool gift, int attack, int armor)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable held = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			if (gift) held[GameTag.HAS_DARK_GIFT] = 1;
			FixtureGameBuilder.PlayMinion(g, "FIR_956");
			Assert.Equal(attack, g.Player1.Hero.AttackDamage);
			Assert.Equal(armor, g.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void GoingDownSwinging_HeroAttacksEachEnemyMinionImmune()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion a = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);   // 2/3
			Minion b = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor); // 3/2
			CardPlayTestHelper.PlayFromHand(g, "ETC_413");
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			Assert.Equal(0, g.Player1.Hero.Damage);
			Assert.Equal(2, a.Damage);
			Assert.DoesNotContain(b, g.Player2.BoardZone);
		}

		[Fact]
		public void Combustion_DamagesNeighborsByTheExcess()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion left = CardPlayTestHelper.Board(g.Player2, WarGolem);
			Minion middle = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor);   // 3/2: excess 2
			Minion right = CardPlayTestHelper.Board(g.Player2, WarGolem);
			CardPlayTestHelper.PlayFromHand(g, "SCH_348", middle);
			Assert.Equal(2, left.Damage);
			Assert.Equal(2, right.Damage);
			Assert.DoesNotContain(middle, g.Player2.BoardZone);
		}

		[Fact]
		public void Combustion_NoExcessWhenTheMinionSurvives()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion left = CardPlayTestHelper.Board(g.Player2, WarGolem);
			Minion middle = CardPlayTestHelper.Board(g.Player2, WarGolem);
			CardPlayTestHelper.PlayFromHand(g, "SCH_348", middle);
			Assert.Equal(4, middle.Damage);
			Assert.Equal(0, left.Damage);
		}

		[Fact]
		public void Ignite_ShufflesAStrongerIgniteIntoTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.ClearDeck(g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "SW_110", g.Player2.Hero);
			Assert.Equal(2, g.Player2.Hero.Damage);
			IPlayable copy = Assert.Single(g.Player1.DeckZone);
			Assert.Equal("SW_110", copy.Card.Id);
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			Generic_Draw(g);
			CardPlayTestHelper.Play(g, g.Player1.HandZone.Single(), g.Player2.Hero);
			Assert.Equal(5, g.Player2.Hero.Damage);   // 2 + 3
			IPlayable next = Assert.Single(g.Player1.DeckZone);
			Assert.Equal("SW_110", next.Card.Id);
		}

		private static void Generic_Draw(Game g) => SabberStoneCore.Actions.Generic.Draw(g.Player1);

		[Fact]
		public void HoldTheBridge_GivesStatsShieldAndTemporaryLifesteal()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion ally = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "AV_338", ally);
			Assert.Equal(6, ally.AttackDamage);
			Assert.Equal(6, ally.Health);
			Assert.True(ally.HasDivineShield);
			Assert.True(ally.HasLifeSteal);
			CardPlayTestHelper.EndTurn(g);
			Assert.False(ally.HasLifeSteal);
		}

		[Fact]
		public void BloodrockShovel_DeathrattleExcavatesATreasure()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "WW_412");
			Assert.Empty(g.Player1.HandZone);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Ooze);
			Assert.Null(g.Player1.Hero.Weapon);
			Assert.Single(g.Player1.HandZone);
		}

		[Theory]
		[InlineData(true, true)]
		[InlineData(false, false)]
		public void BalefulBlazer_DestroysAMinionAfterAFireSpell(bool fire, bool destroyed)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, WarGolem);
			if (fire) CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(g, "CATA_EVENT_002", enemy);
			Assert.Equal(destroyed, !g.Player2.BoardZone.Contains(enemy));
		}

		[Fact]
		public void BehemothMask_SetsStatsAndForcesAnEnemyMinionToAttack()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion ally = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);   // 4/5
			CardPlayTestHelper.PlayFromHand(g, "DINO_428", ally);
			Assert.Equal(8, ally.AttackDamage);
			Assert.Equal(6, ally.Health);   // 10 - 4 from the forced attacker
			Assert.True(ally.HasLifeSteal);
			Assert.Equal(4, ally.Damage);
			Assert.DoesNotContain(enemy, g.Player2.BoardZone);   // 8 damage kills the attacker
		}

		[Fact]
		public void Stormbinder_DeathrattleUnlocksOverloadedCrystals()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion m = FixtureGameBuilder.PlayMinion(g, "CATA_724");
			Assert.Equal(3, g.Player1.OverloadOwed);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, g.Player1.OverloadLocked);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, m);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, m);   // 7 health
			Assert.Equal(0, g.Player1.OverloadLocked);
			Assert.Equal(0, g.Player1.OverloadOwed);
		}

		[Fact]
		public void MerchSeller_PutsASpellOnTopOfTheOpponentsDeckAtTurnEnd()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "CORE_ETC_111");
			CardPlayTestHelper.ClearDeck(g.Player2);
			CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(g);
			// The opponent draws the top card at the start of their turn.
			Assert.Equal(2, g.Player2.DeckZone.Count);
			Assert.Equal(CardType.SPELL, g.Player2.HandZone.Last().Card.Type);
		}
	}
}
