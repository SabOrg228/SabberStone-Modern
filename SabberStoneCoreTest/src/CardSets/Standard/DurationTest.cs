// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// effects that last N turns or fire on a later turn. Every test drives Controller.Options() -> Game.Process();
	/// the turn numbers follow the replays (a "Lasts 3" card cast on T ticks at the ends of T, T+2, T+4).
	/// </summary>
	public class DurationTest
	{
		private const string SeaGiant = "EX1_586";   // 8/8
		private const string Gruul = "NEW1_038";     // 7/7, at the end of your turn +1/+1
		private const string ArcaneIntellect = "CS2_023";

		private static Game NewGame(CardClass cls, CardClass opponent = CardClass.PRIEST) => BoardAndWeaponFixture.NewGame(cls, opponent);

		private static void Rounds(Game game, int n)
		{
			for (int i = 0; i < n; i++)
				CardPlayTestHelper.PassRound(game);
		}

		private static string[] Wisps(int n) => Enumerable.Repeat(BoardAndWeaponFixture.Wisp, n).ToArray();

		// ------------------------------------------------------------------ LEG_TTN_908

		[Fact]
		public void LEG_TTN_908_BuffsTheAttackerBeforeDamage()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PlayFromHand(game, "LEG_TTN_908");

			CardPlayTestHelper.Attack(game, yeti, target);

			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(6, yeti.BaseHealth);
			Assert.Equal(3, yeti.Damage);
			Assert.IsType<GraveyardZone>(target.Zone);   // 6 damage kills the 5-health Senjin; 4 would not
		}

		[Fact]
		public void LEG_TTN_908_LastsThreeOwnTurnsAndTheBuffStays()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "LEG_TTN_908");
			int[] expected = { 6, 8, 10 };
			for (int turn = 0; turn < 3; turn++)
			{
				CardPlayTestHelper.Attack(game, yeti, CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp));
				Assert.Equal(expected[turn], yeti.AttackDamage);
				Rounds(game, 1);
			}

			CardPlayTestHelper.Attack(game, yeti, CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp));
			Assert.Equal(10, yeti.AttackDamage);
		}

		[Fact]
		public void LEG_TTN_908_TwoCopiesGiveDoubleAndHeroAttacksAreIgnored()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "LEG_TTN_908");
			CardPlayTestHelper.PlayFromHand(game, "LEG_TTN_908");

			CardPlayTestHelper.Attack(game, yeti, CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp));

			Assert.Equal(8, yeti.AttackDamage);
			Assert.Equal(7, yeti.BaseHealth);
		}

		// ------------------------------------------------------------------ AV_660

		[Fact]
		public void AV_660_DamagesAllMinionsAtTheEndOfYourThreeTurns()
		{
			Game game = NewGame(CardClass.WARRIOR);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Senjin);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PlayFromHand(game, "AV_660");
			Assert.Equal(0, theirs.Damage);

			for (int tick = 1; tick <= 3; tick++)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(tick, mine.Damage);
				Assert.Equal(tick, theirs.Damage);
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(tick, theirs.Damage);   // the opponent's end of turn does not tick
			}

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, mine.Damage);
			Assert.Equal(3, theirs.Damage);
		}

		[Fact]
		public void AV_660_SpellDamageApplies()
		{
			Game game = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PlayFromHand(game, "AV_660");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(2, theirs.Damage);
		}

		// ------------------------------------------------------------------ END_011

		[Fact]
		public void END_011_GivesATemporaryCrystalAtTheStartOfTheNextThreeTurns()
		{
			Game game = NewGame(CardClass.PALADIN);
			game.Player1.BaseMana = 5;
			CardPlayTestHelper.PlayFromHand(game, "END_011");
			Assert.Equal(0, game.Player1.TemporaryMana);   // the turn it is cast does not count

			for (int turn = 1; turn <= 3; turn++)
			{
				Rounds(game, 1);
				Assert.Equal(1, game.Player1.TemporaryMana);
				if (turn == 1)
					Assert.Equal(game.Player1.BaseMana + 1, game.Player1.RemainingMana);
			}

			Rounds(game, 1);
			Assert.Equal(0, game.Player1.TemporaryMana);
		}

		// ------------------------------------------------------------------ REV_960

		[Fact]
		public void REV_960_OpponentTakesTwoForEachDrawNextTurn()
		{
			Game game = NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "REV_960");
			Assert.Equal(30, game.Player2.Hero.Health);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player2.Hero.Health);   // the turn's own draw counts

			CardPlayTestHelper.PlayFromHand(game, ArcaneIntellect);
			Assert.Equal(24, game.Player2.Hero.Health);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(24, game.Player2.Hero.Health);   // the turn after: no damage
		}

		[Fact]
		public void REV_960_StaysAfterTheMinionDied()
		{
			Game game = NewGame(CardClass.MAGE);
			Minion elemental = FixtureGameBuilder.PlayMinion(game, "REV_960");
			FixtureGameBuilder.Kill(game, elemental);

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(28, game.Player2.Hero.Health);
		}

		// ------------------------------------------------------------------ GDB_874

		[Fact]
		public void GDB_874_DiscoversASpellAtTheStartOfTheNextTurn()
		{
			Game game = NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "GDB_874");
			Assert.Null(game.Player1.Choice);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Equal(CardType.SPELL, card.Type));
			IPlayable picked = CardPlayTestHelper.Pick(game, 1);
			Assert.IsType<HandZone>(picked.Zone);

			CardPlayTestHelper.PassRound(game);
			Assert.Null(game.Player1.Choice);   // once only
		}

		[Fact]
		public void GDB_874_StillDiscoversAfterTheMinionDied()
		{
			Game game = NewGame(CardClass.MAGE);
			Minion minion = FixtureGameBuilder.PlayMinion(game, "GDB_874");
			FixtureGameBuilder.Kill(game, minion);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
		}

		// ------------------------------------------------------------------ TTN_930 / TTN_950

		[Fact]
		public void TTN_930_BlossomsAfterThreeOfYourTurnEndsInHand()
		{
			Game game = NewGame(CardClass.DRUID);
			IPlayable seedling = CardPlayTestHelper.Hand(game, "TTN_930");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);   // the opponent's end of turn does not count
			Assert.Equal("TTN_930", seedling.Card.Id);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("TTN_930", seedling.Card.Id);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("TTN_930t", seedling.Card.Id);
			CardPlayTestHelper.EndTurn(game);

			int hand = game.Player1.HandZone.Count;
			int armor = game.Player1.Hero.Armor;
			CardPlayTestHelper.Play(game, seedling);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);   // drew 2, spent the blossom
			Assert.Equal(armor + 10, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TTN_930_PlayedEarlyDrawsOneAndGainsFiveArmor()
		{
			Game game = NewGame(CardClass.DRUID);
			int armor = game.Player1.Hero.Armor;

			CardPlayTestHelper.PlayFromHand(game, "TTN_930");

			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.Equal(armor + 5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void TTN_950_SummonsTwoSaplingsAndBlossomsAfterTwoTurnEnds()
		{
			Game game = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "TTN_950");
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "TTN_950t").Length);

			IPlayable seedlings = CardPlayTestHelper.Hand(game, "TTN_950");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("TTN_950", seedlings.Card.Id);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("TTN_950t3", seedlings.Card.Id);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Play(game, seedlings);
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, "TTN_950t2").Length);
		}

		// ------------------------------------------------------------------ WORK_026

		[Fact]
		public void WORK_026_DrawnCardsBurnAtTheThirdEndOfTurnAndLeaveTheGameQuietly()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, Wisps(12));
			CardPlayTestHelper.PlayFromHand(game, "WORK_026");
			List<IPlayable> burning = game.Player1.HandZone.ToList();
			Assert.Equal(3, burning.Count);
			Assert.All(burning, p => Assert.True(LocationAndEnchantFixture.HasEnchantment(p, "WORK_026e3")));

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, burning[0]);   // played in time
			Assert.Contains(burning[1], game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(burning[1], game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);

			Assert.IsType<BoardZone>(burning[0].Zone);
			Assert.Equal(Zone.SETASIDE, burning[1].Zone.Type);
			Assert.Equal(Zone.SETASIDE, burning[2].Zone.Type);
			Assert.DoesNotContain(burning[1], game.Player1.GraveyardZone);
		}

		[Fact]
		public void WORK_026_OverdrawnCardsAreNotMarked()
		{
			Game game = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, Wisps(12));
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Wisp);
			IPlayable burndown = CardPlayTestHelper.Hand(game, "WORK_026");
			Assert.Equal(10, game.Player1.HandZone.Count);

			CardPlayTestHelper.Play(game, burndown);

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.HandZone.Count(p => LocationAndEnchantFixture.HasEnchantment(p, "WORK_026e3")));
		}

		// ------------------------------------------------------------------ FIR_902

		[Fact]
		public void FIR_902_SixDamageSplitAmongEnemiesAtTheNextStart()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "FIR_902");
			Assert.Equal(30, game.Player2.Hero.Health);

			Rounds(game, 1);

			Assert.Equal(24, game.Player2.Hero.Health);
			Rounds(game, 1);
			Assert.Equal(24, game.Player2.Hero.Health);   // once
		}

		[Fact]
		public void FIR_902_ImmuneToSpellDamageAndSplitOverBoardAndHero()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			Minion giant = CardPlayTestHelper.Board(game.Player2, SeaGiant);
			CardPlayTestHelper.PlayFromHand(game, "FIR_902");

			Rounds(game, 1);

			Assert.Equal(6, game.Player2.Hero.Damage + giant.Damage);
		}

		[Fact]
		public void FIR_902_TwoSigilsBothFire()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "FIR_902");
			CardPlayTestHelper.PlayFromHand(game, "FIR_902");

			Rounds(game, 1);

			Assert.Equal(18, game.Player2.Hero.Health);
		}

		// ------------------------------------------------------------------ VAC_508

		[Fact]
		public void VAC_508_TwoTemporaryCrystalsNextTurnOnly()
		{
			Game game = NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 5;
			CardPlayTestHelper.PlayFromHand(game, "VAC_508");
			Assert.Equal(0, game.Player1.TemporaryMana);

			Rounds(game, 1);
			Assert.Equal(2, game.Player1.TemporaryMana);
			Assert.Equal(game.Player1.BaseMana + 2, game.Player1.RemainingMana);

			Rounds(game, 1);
			Assert.Equal(0, game.Player1.TemporaryMana);
		}

		// ------------------------------------------------------------------ JAIL_327

		[Fact]
		public void JAIL_327_SummonsACheapMinionFromTheDeckAtTheEndOfThreeTurns()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, new[] { BoardAndWeaponFixture.Yeti }.Concat(Enumerable.Repeat(BoardAndWeaponFixture.Croc, 8)).ToArray());
			CardPlayTestHelper.PlayFromHand(game, "JAIL_327");
			Assert.Equal(9, game.Player1.DeckZone.Count);

			CardPlayTestHelper.EndTurn(game);
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(8, game.Player1.DeckZone.Count);
			CardPlayTestHelper.EndTurn(game);
			for (int tick = 2; tick <= 3; tick++)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(tick, BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Croc).Length);
				CardPlayTestHelper.EndTurn(game);
			}

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Croc).Length);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void JAIL_327_TicksWithoutAnEligibleCard()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 8).ToArray());
			CardPlayTestHelper.PlayFromHand(game, "JAIL_327");

			CardPlayTestHelper.EndTurn(game);

			Assert.Empty(game.Player1.BoardZone);
		}

		// ------------------------------------------------------------------ TIME_700

		[Fact]
		public void TIME_700_SummonsATauntDrakeAtTheEndOfThreeTurns()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "TIME_700");

			for (int tick = 1; tick <= 3; tick++)
			{
				CardPlayTestHelper.EndTurn(game);
				Minion[] drakes = BoardAndWeaponFixture.BoardOf(game.Player1, "TIME_700t");
				Assert.Equal(tick, drakes.Length);
				Assert.True(drakes[0].HasTaunt);
				Assert.Equal((3, 5), (drakes[0].AttackDamage, drakes[0].Health));
				CardPlayTestHelper.EndTurn(game);
			}

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, BoardAndWeaponFixture.BoardOf(game.Player1, "TIME_700t").Length);
		}

		[Fact]
		public void TIME_700_FullBoardDoesNotThrow()
		{
			Game game = NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "TIME_700");
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);

			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(BoardAndWeaponFixture.BoardOf(game.Player1, "TIME_700t"));   // the tick is spent on a full board

			CardPlayTestHelper.EndTurn(game);
			FixtureGameBuilder.Kill(game, BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Wisp)[0]);
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "TIME_700t"));
		}

		// ------------------------------------------------------------------ AV_661

		[Fact]
		public void AV_661_FriendlyMinionsHavePlusOneAttackForThreeTurns()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "AV_661");
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(2, enemy.AttackDamage);

			Minion raptor = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Raptor);
			Assert.Equal(4, raptor.AttackDamage);

			Rounds(game, 1);
			Rounds(game, 1);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(4, raptor.AttackDamage);
			Rounds(game, 1);
			Assert.Equal(2, croc.AttackDamage);
			Assert.Equal(3, raptor.AttackDamage);
		}

		[Fact]
		public void AV_661_CloneKeepsTheAuraAndItsCounter()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "AV_661");
			Game clone = game.Clone();
			Assert.Equal(3, clone.Player1.BoardZone[0].AttackDamage);

			Rounds(clone, 3);

			Assert.Equal(2, clone.Player1.BoardZone[0].AttackDamage);
			Assert.Equal(3, game.Player1.BoardZone[0].AttackDamage);
		}

		// ------------------------------------------------------------------ CATA_480

		[Fact]
		public void CATA_480_EndOfTurnEffectsTriggerTwiceAndTheAuraCountsOnce()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion gruul = CardPlayTestHelper.Board(game.Player1, Gruul);
			CardPlayTestHelper.PlayFromHand(game, "CATA_480");

			// Gruul triggers at the end of every turn; the doubling follows ICC_901 and covers the opponent's ends too
			// (unknown on the server). After each of my ends: 7 → 9, opponent 11, mine 13, opponent 15, mine 17 (the
			// third counted end), opponent 18 (single), mine 19 (the aura is gone).
			int[] expected = { 9, 13, 17, 19 };
			foreach (int attack in expected)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(attack, gruul.AttackDamage);
				CardPlayTestHelper.EndTurn(game);
			}
		}

		// ------------------------------------------------------------------ TTN_851

		[Fact]
		public void TTN_851_OpponentSpellsCostOneMoreForTwoOfTheirTurns()
		{
			Game game = NewGame(CardClass.PALADIN);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			IPlayable croc = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TTN_851");
			Assert.Equal(3, bolt.Cost);
			Assert.Equal(2, croc.Cost);

			CardPlayTestHelper.EndTurn(game);   // my end of turn does not tick
			Assert.Equal(3, bolt.Cost);
			CardPlayTestHelper.EndTurn(game);   // their first end of turn
			Assert.Equal(3, bolt.Cost);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, bolt.Cost);
			CardPlayTestHelper.EndTurn(game);   // their second end of turn
			Assert.Equal(2, bolt.Cost);
		}

		[Fact]
		public void TTN_851_TwoCopiesStack()
		{
			Game game = NewGame(CardClass.PALADIN);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TTN_851");
			CardPlayTestHelper.PlayFromHand(game, "TTN_851");

			Assert.Equal(4, bolt.Cost);
		}

		// ------------------------------------------------------------------ AV_268

		[Fact]
		public void AV_268_SummonsAFreezingElementalAtTheEndOfThreeTurns()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "AV_268");

			for (int tick = 1; tick <= 3; tick++)
			{
				CardPlayTestHelper.EndTurn(game);
				Assert.Equal(tick, BoardAndWeaponFixture.BoardOf(game.Player1, "AV_257t").Length);
				CardPlayTestHelper.EndTurn(game);
			}

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, BoardAndWeaponFixture.BoardOf(game.Player1, "AV_257t").Length);
		}

		[Fact]
		public void AV_268_TheElementalFreezesWhatItDamages()
		{
			Game game = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "AV_268");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Minion stagguard = BoardAndWeaponFixture.BoardOf(game.Player1, "AV_257t")[0];
			Assert.Equal((3, 4), (stagguard.AttackDamage, stagguard.Health));
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);

			CardPlayTestHelper.Attack(game, stagguard, enemy);

			Assert.True(enemy.IsFrozen);
		}

		// ------------------------------------------------------------------ BE_726

		[Fact]
		public void BE_726_ChoosesACthunAbilityOnTheSecondStart()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "BE_726");

			Rounds(game, 1);
			Assert.Null(game.Player1.Choice);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(new[] { "BE_013t1", "BE_013t2", "BE_013t3", "BE_013t4" }, offers.Select(c => c.Id).ToArray());
			CardPlayTestHelper.Pick(game, 0);   // Wrath: 7 damage split among the enemies

			Assert.Equal(23, game.Player2.Hero.Health);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id.StartsWith("BE_013t"));
			Assert.Null(game.Player1.Choice);

			Rounds(game, 2);
			Assert.Null(game.Player1.Choice);   // once
		}

		[Fact]
		public void BE_726_DomainBuffsTwoMinionsAndGlareWithoutATargetIsHarmless()
		{
			Game game = NewGame(CardClass.WARLOCK);
			Minion first = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion second = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PlayFromHand(game, "BE_726");
			Rounds(game, 1);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Pick(game, 1);   // Domain: +2/+3 to two friendly minions

			Assert.Equal(first.Card.ATK + 2, first.AttackDamage);
			Assert.Equal(second.Card.Health + 3, second.Health);

			Game other = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(other, "BE_726");
			Rounds(other, 1);
			CardPlayTestHelper.EndTurn(other);
			CardPlayTestHelper.EndTurn(other);
			CardPlayTestHelper.Pick(other, 2);   // Glare without a target
			Assert.Null(other.Player1.Choice);
			Assert.Equal(30, other.Player2.Hero.Health);
		}

		// ------------------------------------------------------------------ RLK_527

		[Fact]
		public void RLK_527_DragonsSummonedUntilTheEndOfYourNextTurnGainTauntAndDivineShield()
		{
			Game game = NewGame(CardClass.PALADIN);
			Minion timewarden = FixtureGameBuilder.PlayMinion(game, "RLK_527");
			Assert.False(timewarden.HasDivineShield);
			Minion now = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.SmallDragon);
			Assert.True(now.HasTaunt && now.HasDivineShield);
			Minion notDragon = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Croc);
			Assert.False(notDragon.HasTaunt || notDragon.HasDivineShield);

			Rounds(game, 1);
			Minion next = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.SmallDragon);
			Assert.True(next.HasTaunt && next.HasDivineShield);

			Rounds(game, 1);
			Minion late = FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.SmallDragon);
			Assert.False(late.HasTaunt || late.HasDivineShield);
		}

		// ------------------------------------------------------------------ TTN_744

		[Fact]
		public void TTN_744_BothDrawTwoAndTheOpponentCannotPlayTheirsNextTurn()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(game.Player2, Wisps(12));
			CardPlayTestHelper.PlayFromHand(game, "TTN_744");
			Assert.Equal(2, game.Player1.HandZone.Count);
			List<IPlayable> frozen = game.Player2.HandZone.ToList();
			Assert.Equal(2, frozen.Count);

			CardPlayTestHelper.EndTurn(game);
			List<IPlayable> playable = game.Player2.Options()
				.Where(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD).Select(o => o.Source).Distinct().ToList();
			Assert.Single(playable);
			Assert.DoesNotContain(playable[0], frozen);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			playable = game.Player2.Options()
				.Where(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD).Select(o => o.Source).Distinct().ToList();
			Assert.All(frozen, card => Assert.Contains(card, playable));
		}

		[Fact]
		public void TTN_744_AFullHandBurnsTheExtraCardWithoutBreakingTheEffect()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(game.Player2, Wisps(12));
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Wisp, game.Player2);
			List<IPlayable> before = game.Player2.HandZone.ToList();

			CardPlayTestHelper.PlayFromHand(game, "TTN_744");

			Assert.Equal(10, game.Player2.HandZone.Count);
			IPlayable drawn = game.Player2.HandZone.Single(p => !before.Contains(p));

			CardPlayTestHelper.EndTurn(game);   // the start-of-turn draw burns against the full hand
			List<IPlayable> playable = game.Player2.Options()
				.Where(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD).Select(o => o.Source).Distinct().ToList();
			Assert.DoesNotContain(drawn, playable);
			Assert.Equal(9, playable.Count);
		}
	}
}
