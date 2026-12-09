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
	/// buff / stat-setting / conditional-battlecry cards.
	/// Everything goes through Options() -> Game.Process (CardPlayTestHelper helpers); deaths come from Naturalize played from hand
	/// (or from an enemy minion attacking, for Elusive targets).
	/// </summary>
	public class BuffTest
	{
		private const string Blessing = "CS2_092";       // Paladin, +4/+4
		private const string SearingTotem = "CS2_050";   // 1/1 Totem
		private const string Voidwalker = "CS2_065";     // 1/3 Taunt, 1 mana
		private const int Frost = 3;                     // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		/// <summary>Plays a minion from hand at an exact board position (Options() lists one PLAY_CARD per position).</summary>
		private static Minion PlayAt(Game game, string id, int position)
		{
			IPlayable minion = CardPlayTestHelper.Hand(game, id);
			PlayerTask task = game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, minion) &&
				o is PlayCardTask play && play.ZonePosition == position);
			Assert.True(game.Process(task));
			return (Minion)minion;
		}

		private static Minion InZone(IEnumerable<IPlayable> zone, string id) =>
			(Minion)zone.First(p => p.Card.Id == id);

		// ---------------- AV_112 Snowblind Harpy ----------------

		[Fact]
		public void SnowblindHarpy_HoldingAFrostSpell_GainsFiveArmor()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Assert.Equal(Frost, Cards.FromId(BoardAndWeaponFixture.Frostbolt)[GameTag.SPELL_SCHOOL]);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion harpy = FixtureGameBuilder.PlayMinion(game, "AV_112");
			Assert.Equal(5, game.Player1.Hero.Armor);
			Assert.Equal(3, harpy.AttackDamage);
			Assert.Equal(4, harpy.Health);
		}

		[Fact]
		public void SnowblindHarpy_NoFrostSpellInHand_NoArmor()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);   // Fire, not Frost
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt);   // a deck is not a hand
			FixtureGameBuilder.PlayMinion(game, "AV_112");
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		// ---------------- BAR_308 Power Word: Fortitude ----------------

		[Fact]
		public void PowerWordFortitude_GivesPlusThreePlusFive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_308", yeti);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(10, yeti.Health);
		}

		/// <summary>Assumption: the spell itself counts as "a spell in your hand" (no "other" in the text), so only the difference is asserted.</summary>
		[Fact]
		public void PowerWordFortitude_CostsOneLessForEachSpellInHand_NotForMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			IPlayable fortitude = CardPlayTestHelper.Hand(game, "BAR_308");
			game.AuraUpdate();   // CardPlayTestHelper.Hand fills the hand outside the public path
			int alone = fortitude.Cost;
			Assert.InRange(alone, 7, 8);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			game.AuraUpdate();
			Assert.Equal(alone, fortitude.Cost);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			game.AuraUpdate();
			Assert.Equal(alone - 2, fortitude.Cost);
		}

		// ---------------- BE_151 Vaultkeeper ----------------

		[Fact]
		public void Vaultkeeper_Battlecry_GivesAdjacentMinionsPlusTwoPlusTwo_OnlyThem()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			Minion senjin = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Senjin);
			Minion vault = PlayAt(game, "BE_151", 1);
			Assert.Equal(1, vault.ZonePosition);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(5, croc.Health);
			Assert.Equal(5, raptor.AttackDamage);
			Assert.Equal(4, raptor.Health);
			Assert.Equal(3, senjin.AttackDamage);
			Assert.Equal(5, senjin.Health);
			Assert.Equal(3, vault.AttackDamage);
			Assert.Equal(3, vault.Health);
		}

		[Fact]
		public void Vaultkeeper_Deathrattle_GivesAdjacentMinionsPlusTwoPlusTwoAgain()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			Minion senjin = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Senjin);
			Minion vault = PlayAt(game, "BE_151", 1);
			FixtureGameBuilder.Kill(game, vault);
			Assert.Equal(6, croc.AttackDamage);
			Assert.Equal(7, croc.Health);
			Assert.Equal(7, raptor.AttackDamage);
			Assert.Equal(6, raptor.Health);
			Assert.Equal(3, senjin.AttackDamage);
			Assert.Equal(5, senjin.Health);
		}

		[Fact]
		public void Vaultkeeper_AtTheEdgeOfTheBoard_BuffsTheSingleNeighbour()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			PlayAt(game, "BE_151", 0);   // vault, croc, raptor: only the croc is adjacent
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(5, croc.Health);
			Assert.Equal(3, raptor.AttackDamage);
			Assert.Equal(2, raptor.Health);
		}

		// ---------------- BE_169 Mantid Precursor ----------------

		[Fact]
		public void MantidPrecursor_WithAWeapon_GainsPlusOnePlusOneAndRush()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Minion mantid = FixtureGameBuilder.PlayMinion(game, "BE_169");
			Assert.Equal(4, mantid.AttackDamage);
			Assert.Equal(4, mantid.Health);
			Assert.True(mantid.IsRush);
		}

		[Fact]
		public void MantidPrecursor_NoWeapon_StaysThreeThreeWithoutRush()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion mantid = FixtureGameBuilder.PlayMinion(game, "BE_169");
			Assert.Equal(3, mantid.AttackDamage);
			Assert.Equal(3, mantid.Health);
			Assert.False(mantid.IsRush);
		}

		// ---------------- BT_113 Totemic Reflection ----------------

		/// <summary>Assumption: the copy is summoned after the buff, so it is also 3/3; only the count and card id of the copy are asserted.</summary>
		[Fact]
		public void TotemicReflection_OnATotem_BuffsItAndSummonsACopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion totem = CardPlayTestHelper.Board(game.Player1, SearingTotem);
			Assert.True(totem.Card.IsRace(Race.TOTEM));
			CardPlayTestHelper.PlayFromHand(game, "BT_113", totem);
			Assert.Equal(3, totem.AttackDamage);
			Assert.Equal(3, totem.Health);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(2, BoardAndWeaponFixture.BoardOf(game.Player1, SearingTotem).Length);
		}

		[Fact]
		public void TotemicReflection_OnANonTotem_OnlyBuffs()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BT_113", yeti);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- BT_253 Psyche Split ----------------

		/// <summary>Assumption: the copy is made after the buff, so both end up 5/7 (literal order of the text).</summary>
		[Fact]
		public void PsycheSplit_GivesPlusOnePlusTwoAndSummonsACopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BT_253", yeti);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => !ReferenceEquals(m, yeti));
			Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
			Assert.Equal(5, copy.AttackDamage);
			Assert.Equal(7, copy.Health);
		}

		// ---------------- CAP_801 Haunt ----------------

		[Fact]
		public void Haunt_GivesPlusTwoPlusThreeRebornAndTaunt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Assert.False(croc.HasTaunt);
			CardPlayTestHelper.PlayFromHand(game, "CAP_801", croc);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(6, croc.Health);
			Assert.True(croc.HasTaunt);
			Assert.Equal(1, croc[GameTag.REBORN]);
		}

		[Fact]
		public void Haunt_RebornMakesTheMinionComeBackWithOneHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CAP_801", yeti);
			FixtureGameBuilder.Kill(game, yeti);
			Minion back = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, BoardAndWeaponFixture.Yeti));
			Assert.NotEqual(yeti.Id, back.Id);
			Assert.Equal(1, back.Health);
		}

		// ---------------- CORE_BT_292 Hand of A'dal ----------------

		[Fact]
		public void HandOfAdal_GivesPlusTwoPlusOneAndDrawsACard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);   // Croc on top
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PlayFromHand(game, "CORE_BT_292", raptor);
			Assert.Equal(5, raptor.AttackDamage);
			Assert.Equal(3, raptor.Health);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Croc, game.Player1.HandZone[0].Card.Id);
			Assert.Single(game.Player1.DeckZone);
		}

		// ---------------- CS3_027 Focused Will ----------------

		[Fact]
		public void FocusedWill_SilencesAndGivesPlusThreeHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion senjin = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);
			Assert.True(senjin.HasTaunt);
			CardPlayTestHelper.PlayFromHand(game, "CS3_027", senjin);
			Assert.False(senjin.HasTaunt);
			Assert.Equal(3, senjin.AttackDamage);
			Assert.Equal(8, senjin.Health);
		}

		[Fact]
		public void FocusedWill_SilenceRemovesEarlierBuffsBeforeTheHealthIsGiven()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, Blessing, yeti);
			Assert.Equal(8, yeti.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "CS3_027", yeti);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(8, yeti.Health);
		}

		// ---------------- DINO_421 Seismopod ----------------

		/// <summary>Seismopod is Elusive (untargetable by spells), so it is killed in combat by a 9/5 enemy minion.</summary>
		[Fact]
		public void Seismopod_Deathrattle_GivesMinionsInHandAndDeckPlusThreePlusThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion handYeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Croc);
			Minion enemyHandMinion = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			Minion seismopod = FixtureGameBuilder.PlayMinion(game, "DINO_421");
			Assert.True(seismopod.HasTaunt);
			Assert.Equal(8, seismopod.AttackDamage);
			Minion hound = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, hound, seismopod);
			Assert.True(seismopod.Zone is GraveyardZone);
			Assert.Equal(7, handYeti.AttackDamage);
			Assert.Equal(8, handYeti.Health);
			Minion deckCroc = InZone(game.Player1.DeckZone, BoardAndWeaponFixture.Croc);
			Assert.Equal(5, deckCroc.AttackDamage);
			Assert.Equal(6, deckCroc.Health);
			Assert.Equal(4, enemyHandMinion.AttackDamage);
			Assert.Equal(5, enemyHandMinion.Health);
		}

		// ---------------- EDR_252 Mark of Ursol ----------------

		[Fact]
		public void MarkOfUrsol_EnemyMinion_SetsStatsToOneOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "EDR_252", theirs);
			Assert.Equal(1, theirs.AttackDamage);
			Assert.Equal(1, theirs.Health);
		}

		[Fact]
		public void MarkOfUrsol_FriendlyMinion_SetsStatsToThreeThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "EDR_252", mine);
			Assert.Equal(3, mine.AttackDamage);
			Assert.Equal(3, mine.Health);
		}

		// ---------------- EDR_257 Lightmender ----------------

		/// <summary>Assumption: choice 1 is the first option of the text (+3 Attack and Divine Shield), choice 2 the second.</summary>
		[Fact]
		public void Lightmender_ChooseOne_PlusThreeAttackAndDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			var mender = (Minion)CardPlayTestHelper.PlayFromHand(game, "EDR_257", null, 1);
			Assert.Equal(6, mender.AttackDamage);
			Assert.Equal(3, mender.Health);
			Assert.True(mender.HasDivineShield);
			Assert.False(mender.HasLifeSteal);
			Assert.True(mender.HasTaunt);
		}

		[Fact]
		public void Lightmender_ChooseTwo_PlusThreeHealthAndLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			var mender = (Minion)CardPlayTestHelper.PlayFromHand(game, "EDR_257", null, 2);
			Assert.Equal(3, mender.AttackDamage);
			Assert.Equal(6, mender.Health);
			Assert.True(mender.HasLifeSteal);
			Assert.False(mender.HasDivineShield);
			Assert.True(mender.HasTaunt);
		}

		// ---------------- END_021 Dimensional Weaponsmith ----------------

		[Fact]
		public void DimensionalWeaponsmith_GivesPlusTwoAttackToMinionsAndWeaponsInHand_Only()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion handYeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			var handAxe = (Weapon)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.WarAxe);
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion boardCroc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raptor);
			Minion smith = FixtureGameBuilder.PlayMinion(game, "END_021");
			Assert.Equal(6, handYeti.AttackDamage);
			Assert.Equal(5, handYeti.Health);
			Assert.Equal(5, handAxe.AttackDamage);
			Assert.Equal(2, handAxe.Durability);
			Assert.Equal(2, boardCroc.AttackDamage);
			Assert.Equal(2, smith.AttackDamage);
			Assert.Equal(3, InZone(game.Player1.DeckZone, BoardAndWeaponFixture.Raptor).AttackDamage);
			Assert.Equal(BoardAndWeaponFixture.Frostbolt, bolt.Card.Id);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		// ---------------- ETC_102 Air Guitarist ----------------

		[Fact]
		public void AirGuitarist_WithAWeapon_GivesItPlusOneDurability()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
			FixtureGameBuilder.PlayMinion(game, "ETC_102");
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
			Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
		}

		[Fact]
		public void AirGuitarist_WithoutAWeapon_JustLandsAsAOneOne()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion guitarist = FixtureGameBuilder.PlayMinion(game, "ETC_102");
			Assert.Equal(1, guitarist.AttackDamage);
			Assert.Equal(1, guitarist.Health);
			Assert.Null(game.Player1.Hero.Weapon);
		}

		// ---------------- GDB_464 Gravity Lapse ----------------

		[Fact]
		public void GravityLapse_SetsEveryMinionsAttackAndHealthToTheLowerOfTheTwo_OnBothSides()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);       // 4/5 -> 4/4
			Minion raptor = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);   // 3/2 -> 2/2
			Minion hound = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound); // 9/5 -> 5/5
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);       // 2/3 -> 2/2
			Minion wisp = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Wisp);       // 1/1 stays
			CardPlayTestHelper.PlayFromHand(game, "GDB_464");
			Assert.Equal((4, 4), (yeti.AttackDamage, yeti.Health));
			Assert.Equal((2, 2), (raptor.AttackDamage, raptor.Health));
			Assert.Equal((5, 5), (hound.AttackDamage, hound.Health));
			Assert.Equal((2, 2), (croc.AttackDamage, croc.Health));
			Assert.Equal((1, 1), (wisp.AttackDamage, wisp.Health));
		}

		[Fact]
		public void GravityLapse_CostsZeroAndLeavesHeroesAlone()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			IPlayable lapse = CardPlayTestHelper.Hand(game, "GDB_464");
			Assert.Equal(0, lapse.Cost);
			CardPlayTestHelper.Play(game, lapse);
			Assert.Equal(0, game.Player1.UsedMana);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- MAW_017 Class Action Lawyer ----------------

		[Fact]
		public void ClassActionLawyer_DeckWithoutNeutralCards_SetsAMinionsStatsToOneOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball);   // Mage cards only
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "MAW_017", theirs);
			Assert.Equal(1, theirs.AttackDamage);
			Assert.Equal(1, theirs.Health);
		}

		[Fact]
		public void ClassActionLawyer_DeckWithANeutralCard_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);   // Yeti is Neutral
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion lawyer = (Minion)CardPlayTestHelper.PlayFromHand(game, "MAW_017");
			Assert.Equal(9, theirs.AttackDamage);
			Assert.Equal(5, theirs.Health);
			Assert.Equal(2, lawyer.AttackDamage);
			Assert.Equal(3, lawyer.Health);
		}

		// ---------------- RLK_814 Crystalsmith Cultist ----------------

		[Fact]
		public void CrystalsmithCultist_HoldingAShadowSpell_GainsPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, DiscountFixture.ShadowSpell);
			Minion cultist = FixtureGameBuilder.PlayMinion(game, "RLK_814");
			Assert.Equal(2, cultist.AttackDamage);
			Assert.Equal(3, cultist.Health);
		}

		[Fact]
		public void CrystalsmithCultist_NoShadowSpellInHand_StaysOneTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion cultist = FixtureGameBuilder.PlayMinion(game, "RLK_814");
			Assert.Equal(1, cultist.AttackDamage);
			Assert.Equal(2, cultist.Health);
		}

		// ---------------- RLK_918 For Quel'Thalas! ----------------

		[Fact]
		public void ForQuelThalas_GivesAFriendlyMinionPlusThreeAndTheHeroPlusTwoThisTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_918", yeti);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void ForQuelThalas_HeroAttackBonusEndsWithTheTurn_MinionBuffStays()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "RLK_918", yeti);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			Assert.Equal(7, yeti.AttackDamage);
		}

		[Fact]
		public void ForQuelThalas_CannotTargetAnEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "RLK_918");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, theirs));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, mine));
		}

		// ---------------- SCH_617 Adorable Infestation ----------------

		[Fact]
		public void AdorableInfestation_BuffsSummonsACubAndAddsACubToHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SCH_617", yeti);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
			Minion cub = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "SCH_617t"));
			Assert.Equal(1, cub.AttackDamage);
			Assert.Equal(1, cub.Health);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			IPlayable inHand = Assert.Single(game.Player1.HandZone);
			Assert.Equal("SCH_617t", inHand.Card.Id);
		}

		// ---------------- SW_316 Noble Mount ----------------

		[Fact]
		public void NobleMount_GivesPlusOnePlusOneAndDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Assert.False(yeti.HasDivineShield);
			CardPlayTestHelper.PlayFromHand(game, "SW_316", yeti);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
			Assert.True(yeti.HasDivineShield);
		}

		[Fact]
		public void NobleMount_WhenTheMinionDies_SummonsAWarhorseWithDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SW_316", yeti);
			FixtureGameBuilder.Kill(game, yeti);
			Minion horse = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SW_316t", horse.Card.Id);
			Assert.Equal(1, horse.AttackDamage);
			Assert.Equal(1, horse.Health);
			Assert.True(horse.HasDivineShield);
		}

		// ---------------- TIME_449 Lasting Legacy ----------------

		/// <summary>Assumption: "give any in hand +4 Attack" is read as every minion in hand.</summary>
		[Fact]
		public void LastingLegacy_DeckWithoutMinions_HeroAndHandMinionsGetPlusFourAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball);   // no minions
			Minion handYeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TIME_449");
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.Equal(8, handYeti.AttackDamage);
			Assert.Equal(5, handYeti.Health);
		}

		[Fact]
		public void LastingLegacy_DeckWithAMinion_OnlyTheHeroGetsPlusFour()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Croc);
			Minion handYeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TIME_449");
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			Assert.Equal(4, handYeti.AttackDamage);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		// ---------------- TLC_835 Story of Amara ----------------

		[Fact]
		public void StoryOfAmara_SetsTheHeroHealthToForty()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Assert.Equal(30, game.Player1.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, "TLC_835");
			Assert.Equal(40, game.Player1.Hero.Health);
			Assert.Equal(40, game.Player1.Hero.BaseHealth);
			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- WORK_005 Sharp Shipment ----------------

		[Fact]
		public void SharpShipment_GivesYourWeaponPlusTwoPlusTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);
			var enemyAxe = (Weapon)Entity.FromCard(game.Player2, Cards.FromId(BoardAndWeaponFixture.WarAxe));
			game.Player2.Hero.AddWeapon(enemyAxe);
			CardPlayTestHelper.PlayFromHand(game, "WORK_005");
			Weapon axe = game.Player1.Hero.Weapon;
			Assert.Equal(5, axe.AttackDamage);
			Assert.Equal(4, axe.Durability);
			Assert.Equal(3, enemyAxe.AttackDamage);
			Assert.Equal(2, enemyAxe.Durability);
		}

		// ---------------- WW_342 Lawful Longarm ----------------

		[Fact]
		public void LawfulLongarm_Battlecry_GainsOneAttackForEachCardInHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Minion longarm = FixtureGameBuilder.PlayMinion(game, "WW_342");
			Assert.Equal(4, longarm.AttackDamage);
			Assert.Equal(5, longarm.Health);
			Assert.True(longarm.IsRush);
			Assert.True(longarm.HasLifeSteal);
		}

		[Fact]
		public void LawfulLongarm_EmptyHand_StaysOneFive()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion longarm = FixtureGameBuilder.PlayMinion(game, "WW_342");
			Assert.Equal(1, longarm.AttackDamage);
			Assert.Equal(5, longarm.Health);
		}

		// ---------------- WW_367 Unlucky Powderman ----------------

		[Fact]
		public void UnluckyPowderman_Deathrattle_GivesTauntMinionsInHandAndDeckPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion handTaunt = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Senjin);
			Minion handPlain = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, Voidwalker);
			Minion powderman = FixtureGameBuilder.PlayMinion(game, "WW_367");
			Assert.True(powderman.HasTaunt);
			FixtureGameBuilder.Kill(game, powderman);
			Assert.Equal(4, handTaunt.AttackDamage);
			Assert.Equal(6, handTaunt.Health);
			Assert.Equal(4, handPlain.AttackDamage);
			Assert.Equal(5, handPlain.Health);
			Minion deckTaunt = InZone(game.Player1.DeckZone, Voidwalker);
			Assert.Equal(2, deckTaunt.AttackDamage);
			Assert.Equal(4, deckTaunt.Health);
			Minion deckPlain = InZone(game.Player1.DeckZone, BoardAndWeaponFixture.Croc);
			Assert.Equal(2, deckPlain.AttackDamage);
			Assert.Equal(3, deckPlain.Health);
		}
	}
}
