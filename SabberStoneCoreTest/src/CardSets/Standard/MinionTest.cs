// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// cheap minions, weapons and triggers.
	/// </summary>
	public class MinionTest
	{
		// ---------------- SCH_311 Animated Broomstick ----------------

		[Fact]
		public void AnimatedBroomstick_GivesOtherFriendlyMinionsRush()
		{
			Game game = DiscardFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var broom = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_311");
			Assert.Equal(1, broom.AttackDamage);
			Assert.Equal(1, broom.Health);
			Assert.True(broom.IsRush);
			Assert.True(yeti.IsRush);
			Assert.False(enemy.IsRush);
		}

		[Fact]
		public void AnimatedBroomstick_RushStaysAfterTheBroomstickDies()
		{
			Game game = DiscardFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			var broom = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_311");
			FixtureGameBuilder.Kill(game, broom);
			Assert.True(yeti.IsRush);
		}

		// ---------------- AV_137 Irondeep Trogg ----------------

		[Fact]
		public void IrondeepTrogg_OpponentCastsSpell_SummonsAnotherTrogg()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			var trogg = (Minion)CardPlayTestHelper.PlayFromHand(game, "AV_137");
			Assert.Equal(1, trogg.AttackDamage);
			Assert.Equal(2, trogg.Health);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023", game.Player2));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "AV_137"));
			Assert.Equal(game.Player1.BoardZone[0], trogg);
		}

		[Fact]
		public void IrondeepTrogg_OwnSpell_DoesNothing()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "AV_137");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023"));
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void IrondeepTrogg_TwoTroggs_EachSummonsOne()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "AV_137");
			CardPlayTestHelper.PlayFromHand(game, "AV_137");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023", game.Player2));
			Assert.Equal(4, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void IrondeepTrogg_OpponentMinion_DoesNothing()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "AV_137");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- YOD_022 Risky Skipper ----------------

		[Fact]
		public void RiskySkipper_AfterYouPlayAMinion_DamagesAllMinions()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion skipper = CardPlayTestHelper.Board(game.Player1, "YOD_022");
			Assert.Equal(1, skipper.AttackDamage);
			Assert.Equal(3, skipper.Health);
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(1, yeti.Damage);
			Assert.Equal(1, enemy.Damage);
			Assert.Equal(1, skipper.Damage);
		}

		[Fact]
		public void RiskySkipper_OnlyTheFirstTriggersWhenPlayingASecond()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var first = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOD_022");
			Assert.Equal(3, first.Health);
			Assert.Equal(0, enemy.Damage);
			var second = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOD_022");
			Assert.Equal(2, first.Health);
			Assert.Equal(2, second.Health);
			Assert.Equal(1, enemy.Damage);
		}

		[Fact]
		public void RiskySkipper_SpellsAndEnemyMinions_DoNotTrigger()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion skipper = CardPlayTestHelper.Board(game.Player1, "YOD_022");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023"));
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(0, skipper.Damage);
		}

		// ---------------- TOY_518 Treasure Distributor ----------------

		[Fact]
		public void TreasureDistributor_SummonedPirate_GetsPlusOneAttack()
		{
			Game game = DiscardFixture.NewGame();
			Minion distributor = CardPlayTestHelper.Board(game.Player1, "TOY_518");
			Assert.Equal(1, distributor.AttackDamage);
			Assert.Equal(2, distributor.Health);
			var pirate = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_146");
			Assert.Equal(pirate.Card.ATK + 1, pirate.AttackDamage);
			Assert.Equal(1, distributor.AttackDamage);
		}

		[Fact]
		public void TreasureDistributor_NonPirateAndEnemyPirate_NoBuff()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "TOY_518");
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(4, yeti.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			var enemyPirate = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_146");
			Assert.Equal(enemyPirate.Card.ATK, enemyPirate.AttackDamage);
		}

		[Fact]
		public void TreasureDistributor_PlayedItself_IsNotBuffed()
		{
			Game game = DiscardFixture.NewGame();
			var distributor = (Minion)CardPlayTestHelper.PlayFromHand(game, "TOY_518");
			Assert.Equal(1, distributor.AttackDamage);
		}

		// ---------------- WW_391 Gold Panner ----------------

		[Fact]
		public void GoldPanner_EndOfYourTurn_DrawsACard()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 4);
			var panner = (Minion)CardPlayTestHelper.PlayFromHand(game, "WW_391");
			Assert.Equal(1, panner.AttackDamage);
			Assert.Equal(2, panner.Health);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void GoldPanner_OpponentsTurnEnd_DoesNotDraw()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 4);
			CardPlayTestHelper.PlayFromHand(game, "WW_391");
			CardPlayTestHelper.EndTurn(game);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.EndTurn(game); // the opponent's turn ends, then own turn starts (turn draw only)
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
		}

		// ---------------- DEEP_014 Quick Pick ----------------

		[Fact]
		public void QuickPick_AfterHeroAttacks_DrawsACard()
		{
			Game game = DiscardFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 4);
			IPlayable weapon = CardPlayTestHelper.Hand(game, "DEEP_014");
			Assert.Equal(2, weapon.Cost);
			CardPlayTestHelper.Play(game, weapon);
			var pick = (Weapon)weapon;
			Assert.Equal(1, pick.AttackDamage);
			Assert.Equal(2, pick.Durability);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		// ---------------- RLK_924 Blood Matriarch Liadrin ----------------

		[Fact]
		public void BloodMatriarchLiadrin_SummonedMinionWithLessAttack_GetsShieldAndRush()
		{
			Game game = DiscardFixture.NewGame();
			var liadrin = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_924");
			Assert.Equal(3, liadrin.AttackDamage);
			Assert.Equal(2, liadrin.Health);
			var wisp = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231"); // 1 Attack < 3
			Assert.True(wisp.HasDivineShield);
			Assert.True(wisp.IsRush);
		}

		[Fact]
		public void BloodMatriarchLiadrin_EqualOrHigherAttack_AndEnemyMinions_Ignored()
		{
			Game game = DiscardFixture.NewGame();
			var liadrin = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_924");
			var equal = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_924"); // 3 Attack, not less than 3
			Assert.False(equal.HasDivineShield);
			Assert.False(liadrin.HasDivineShield);
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.False(yeti.HasDivineShield);
			CardPlayTestHelper.EndTurn(game);
			var enemyWisp = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.False(enemyWisp.HasDivineShield);
		}

		[Fact]
		public void BloodMatriarchLiadrin_SummonedByAnEffect_AlsoCounts()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "RLK_924");
			var broken = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_059")); // Blood Imp: Stealth, no summon; sanity that spells do not break it
			Assert.True(broken.HasDivineShield);
		}

		// ---------------- TSC_926 Smothering Starfish ----------------

		[Fact]
		public void SmotheringStarfish_SilencesAllOtherMinions()
		{
			Game game = DiscardFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_121"); // Taunt
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_121");
			var starfish = (Minion)CardPlayTestHelper.PlayFromHand(game, "TSC_926");
			Assert.Equal(2, starfish.AttackDamage);
			Assert.Equal(4, starfish.Health);
			Assert.False(mine.HasTaunt);
			Assert.False(theirs.HasTaunt);
			Assert.True(mine.IsSilenced);
			Assert.True(theirs.IsSilenced);
			Assert.False(starfish.IsSilenced);
		}

		// ---------------- SCH_312 Tour Guide ----------------

		[Fact]
		public void TourGuide_NextHeroPowerCostsZero_ThenBackToNormal()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 5);
			var guide = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_312");
			Assert.Equal(1, guide.AttackDamage);
			Assert.Equal(1, guide.Health);
			Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(mana, game.Player1.RemainingMana); // Life Tap cost nothing
			Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
		}

		[Fact]
		public void TourGuide_DoesNotAffectTheOpponentsHeroPower()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "SCH_312");
			Assert.Equal(2, game.Player2.Hero.HeroPower.Cost);
		}

		// ---------------- TSC_936 Swiftscale Trickster ----------------

		[Fact]
		public void SwiftscaleTrickster_NextSpellThisTurnCostsZero()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable fireball2 = CardPlayTestHelper.Hand(game, "CS2_029");
			var trickster = (Minion)CardPlayTestHelper.PlayFromHand(game, "TSC_936");
			Assert.Equal(4, trickster.AttackDamage);
			Assert.Equal(4, trickster.Health);
			Assert.Equal(0, fireball.Cost);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(mana, game.Player1.RemainingMana);
			Assert.Equal(4, fireball2.Cost);
		}

		[Fact]
		public void SwiftscaleTrickster_MinionsStayFullPrice()
		{
			Game game = DiscardFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "TSC_936");
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182");
			Assert.Equal(4, yeti.Cost);
		}

		[Fact]
		public void SwiftscaleTrickster_UnusedDiscountExpiresAtTheEndOfTheTurn()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "TSC_936");
			Assert.Equal(0, fireball.Cost);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, fireball.Cost);
		}

		// ---------------- NX2_050 Mistake ----------------

		[Fact]
		public void Mistake_HasAllMinionTypes()
		{
			Game game = DiscardFixture.NewGame();
			// HIDE_STATS: the card cannot be played from hand (a token), it only appears on the board
			Minion mistake = CardPlayTestHelper.Board(game.Player1, "NX2_050");
			Assert.Equal(1, mistake.AttackDamage);
			Assert.Equal(3, mistake.Health);
			Assert.True(mistake.IsRace(Race.MURLOC));
			Assert.True(mistake.IsRace(Race.DRAGON));
			Assert.True(mistake.IsRace(Race.PIRATE));
		}

		// ---------------- WW_051 Showdown! ----------------

		[Fact]
		public void Showdown_BothPlayersSummonThreeOutlaws_OnlyYoursHaveRush()
		{
			Game game = DiscardFixture.NewGame(CardClass.PALADIN, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "WW_051");
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player2.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("WW_051t", m.Card.Id);
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(3, m.Health);
				Assert.True(m.IsRush);
			});
			Assert.All(game.Player2.BoardZone, m =>
			{
				Assert.Equal("WW_051t", m.Card.Id);
				Assert.False(m.IsRush);
			});
		}

		[Fact]
		public void Showdown_PartlyFullBoards_SummonsWhatFits()
		{
			Game game = DiscardFixture.NewGame(CardClass.PALADIN, CardClass.MAGE);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WW_051"));
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(7, game.Player2.BoardZone.Count);
		}
	}
}
