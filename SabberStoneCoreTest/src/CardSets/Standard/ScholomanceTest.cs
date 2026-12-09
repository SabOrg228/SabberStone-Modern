// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ScholomanceTest
	{
		[Fact]
		public void SCH_273_RasFrostwhisper_DamagesAllEnemiesAtEndOfTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			game.Player2.Hero.Damage = 5;

			CardPlayTestHelper.PlayFromHand(game, "SCH_273");
			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(1, enemy.Damage);
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SCH_300_CarrionStudies_OffersOnlyDeathrattleMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "SCH_300");

			Assert.NotEmpty(game.CurrentPlayer.Choice.Choices);
			Assert.All(game.CurrentPlayer.Choice.Choices,
				id => Assert.True(game.IdEntityDic[id].HasDeathrattle));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == picked.Card.Id);
		}

		[Fact]
		public void SCH_343_VoidDrinker_ConsumesSoulFragmentAndGainsThreeThree()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "SCH_307t", "CS2_182");

			Minion drinker = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_343");

			Assert.Equal(7, drinker.AttackDamage);
			Assert.Equal(8, drinker.Health);
			Assert.DoesNotContain(game.Player1.DeckZone, card => card.Card.Id == "SCH_307t");
		}

		[Fact]
		public void SCH_351_JandiceBarov_SummonsTwoFiveCostMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "SCH_351");

			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id != "SCH_351"), minion => Assert.Equal(5, minion.Cost));
			CardPlayTestHelper.Pick(game);
		}

		[Fact]
		public void SCH_354_AncientVoidHound_StealsAttackAndHealthAtEndOfTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion hound = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_354");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(3, enemy.AttackDamage);
			Assert.Equal(4, enemy.Health);
			Assert.Equal(11, hound.AttackDamage);
			Assert.Equal(11, hound.Health);
		}

		[Fact]
		public void SCH_425_DoctorKrastinov_BuffsWeaponWhenItAttacks()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Weapon weapon = (Weapon)CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Minion krastinov = (Minion)CardPlayTestHelper.PlayFromHand(game, "SCH_425");

			CardPlayTestHelper.Attack(game, krastinov, enemy);

			Assert.Equal(4, weapon.AttackDamage);
			Assert.Equal(3, weapon.Durability);
		}

		[Fact]
		public void SCH_507_InstructorFireheart_OffersSpellsCostingAtLeastOne()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "SCH_507");

			Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card =>
			{
				Assert.Equal(CardType.SPELL, card.Type);
				Assert.True(card.Cost >= 1);
			});
		}

		[Fact]
		public void SCH_512_Initiation_SummonsACopyWhenFourDamageKills()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.Health = 4;

			CardPlayTestHelper.PlayFromHand(game, "SCH_512", target);

			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CS2_182", copy.Card.Id);
			Assert.Equal(5, copy.Health);
			Assert.Contains(target, game.Player2.GraveyardZone);
			Assert.NotSame(target, copy);
		}

		[Fact]
		public void SCH_521_Coerce_DestroysDamagedMinionWithoutCombo()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.Damage = 1;

			CardPlayTestHelper.PlayFromHand(game, "SCH_521", target);

			Assert.IsType<SabberStoneCore.Model.Zones.GraveyardZone>(target.Zone);
		}

		[Fact]
		public void SCH_535_TidalWave_DamagesAllMinionsAndLifestealsExactlyThree()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			game.Player1.Hero.Damage = 5;

			CardPlayTestHelper.PlayFromHand(game, "SCH_535");

			Assert.Equal(3, friendly.Damage);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}

		[Fact]
		public void SCH_610_GuardianAnimals_SummonsTwoEligibleBeastsWithRush()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_172", "CS2_182", "CS2_172");

			CardPlayTestHelper.PlayFromHand(game, "SCH_610");

			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.True(minion.Card.IsRace(Race.BEAST));
				Assert.True(minion.IsRush);
			});
			Assert.DoesNotContain(game.Player1.DeckZone, card => card.Card.Id == "CS2_172");
			Assert.Contains(game.Player1.DeckZone, card => card.Card.Id == "CS2_182");
		}

		[Fact]
		public void SCH_621_Rattlegore_ResummonsWithOneLessAttackAndHealth()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "SCH_621");
			FixtureGameBuilder.Kill(game, Assert.Single(game.Player1.BoardZone));

			Minion resummoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SCH_621", resummoned.Card.Id);
			Assert.Equal(8, resummoned.AttackDamage);
			Assert.Equal(8, resummoned.Health);
		}

		[Fact]
		public void SC_406_YamatoCannon_BattlecryDestroysTheOnlyEnemyMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SC_406");

			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void SC_406_YamatoCannon_TriggersAgainWhenTheShipLaunches()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			C65Ship.Build(game, "SC_406");

			C65Ship.Launch(game);

			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void SC_410_LiftOff_DrawsTwoTerranCardsAndBuildsAStarshipPiece()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "SC_405", "SC_401");

			CardPlayTestHelper.PlayFromHand(game, "SC_410");

			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "SC_401");
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "SC_405");
			Minion piece = Assert.Single(game.Player1.BoardZone, minion => minion.Card[GameTag.STARSHIP_PIECE] == 1);
			Assert.Equal(2, piece.AttackDamage);
			Assert.Equal(1, piece.Health);
			Assert.Equal(1, piece.Card[GameTag.STARSHIP_PIECE]);
		}
	}
}
