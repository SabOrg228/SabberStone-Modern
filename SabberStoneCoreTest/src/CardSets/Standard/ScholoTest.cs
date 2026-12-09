// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ScholoTest
	{
		[Fact]
		public void Turalyon_SCH_135_SetsTheDefenderToThreeByThreeBeforeCombat()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			Minion defender = CardPlayTestHelper.Board(game.Player2, "EX1_032");
			Minion turalyon = FixtureGameBuilder.PlayMinion(game, "SCH_135");

			CardPlayTestHelper.Attack(game, turalyon, defender);

			Assert.Equal(3, defender.AttackDamage);
			Assert.Equal(3, defender.Health);
			Assert.Equal(9, turalyon.Health);
		}

		[Fact]
		public void DevoutPupil_SCH_139_CountsOnlyItsOwnersFriendlyTargetedSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable pupil = CardPlayTestHelper.Hand(game, "SCH_139");

			CardPlayTestHelper.PlayFromHand(game, "CS2_087", friendly);
			Assert.Equal(5, pupil.Cost);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_029", game.Player2), game.Player2.Hero);

			Assert.Equal(5, pupil.Cost);
		}

		[Fact]
		public void VoraciousReader_SCH_142_DrawsUntilThreeCardsAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "SCH_142");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void ArgentBraggart_SCH_149_UsesTheHighestBattlefieldStats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion braggart = FixtureGameBuilder.PlayMinion(game, "SCH_149");

			Assert.Equal(6, braggart.AttackDamage);
			Assert.Equal(7, braggart.Health);
		}

		[Fact]
		public void Vectus_SCH_162_CopiesADeathrattleFromAFriendlyDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion leper = CardPlayTestHelper.Board(game.Player1, "EX1_029");
			FixtureGameBuilder.Kill(game, leper);
			FixtureGameBuilder.PlayMinion(game, "SCH_162");

			Minion[] whelps = game.Player1.BoardZone.Where(m => m.Card.Id == "SCH_162t").ToArray();
			Assert.Equal(2, whelps.Length);
			Assert.Single(whelps, m => m.HasDeathrattle);
		}

		[Fact]
		public void ArchwitchWillow_SCH_181_SummonsOneDemonFromEachZone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_065");
			IPlayable handDemon = CardPlayTestHelper.Hand(game, "CS2_065");

			FixtureGameBuilder.PlayMinion(game, "SCH_181");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_065"));
			Assert.Same(game.Player1.BoardZone, handDemon.Zone);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_065"));
		}

		[Fact]
		public void TeachersPet_SCH_244_DeathrattleSummonsAThreeCostBeast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion pet = FixtureGameBuilder.PlayMinion(game, "SCH_244");
			FixtureGameBuilder.Kill(game, pet);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(CardType.MINION, summoned.Card.Type);
			Assert.Equal(3, summoned.Card.Cost);
			Assert.True(summoned.Card.IsRace(Race.BEAST), summoned.Card.Id);
		}

		[Fact]
		public void FirstDayOfSchool_SCH_247_AddsTwoOneCostMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);

			CardPlayTestHelper.PlayFromHand(game, "SCH_247");

			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card =>
			{
				Assert.Equal(CardType.MINION, card.Card.Type);
				Assert.Equal(1, card.Cost);
			});
		}

		[Fact]
		public void Marrowslicer_SCH_252_ShufflesTwoSoulFragments()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SCH_252");

			Assert.Equal(4, game.Player1.DeckZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "SCH_307t"));
		}

		[Fact]
		public void MoltenBlast_SCH_271_DealsTwoAndSummonsTwoElementals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);

			CardPlayTestHelper.PlayFromHand(game, "SCH_271", game.Player2.Hero);

			Assert.Equal(28, game.Player2.Hero.Health);
			Minion[] elementals = game.Player1.BoardZone.Where(m => m.Card.Id == "SCH_271t").ToArray();
			Assert.Equal(2, elementals.Length);
		}

		[Fact]
		public void TrueaimCrescent_SCH_279_AttacksInOrderWithoutConsumingMinionAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion first = CardPlayTestHelper.Board(game.Player1, "BT_019");
			Minion second = CardPlayTestHelper.Board(game.Player1, "BT_019");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			first.NumAttacksThisTurn = 1;
			first.IsExhausted = true;
			CardPlayTestHelper.PlayFromHand(game, "SCH_279");

			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);

			Assert.Equal(2, target.Health);
			Assert.Equal(1, first.NumAttacksThisTurn);
			Assert.Equal(0, second.NumAttacksThisTurn);
			Assert.True(first.IsExhausted);
			Assert.False(second.IsExhausted);
		}

		[Fact]
		public void ManafeederPanthara_SCH_283_DrawsAfterUsingTheHeroPower()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "SCH_283");

			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
		}

		[Fact]
		public void SchoolSpirits_SCH_307_DamagesAllMinionsAndAddsFragments()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SCH_307");

			Assert.Equal(3, friendly.Health);
			Assert.Equal(3, enemy.Health);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "SCH_307t"));
		}

		[Fact]
		public void Playmaker_SCH_317_CopiesRushMinionWithExactlyOneHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "SCH_317");

			FixtureGameBuilder.PlayMinion(game, "BT_123");

			Minion[] copies = game.Player1.BoardZone.Where(m => m.Card.Id == "BT_123").ToArray();
			Assert.Equal(2, copies.Length);
			Assert.Contains(copies, minion => minion.Health == 4);
			Assert.Contains(copies, minion => minion.Health == 1);
		}

		[Fact]
		public void ShardshatterMystic_SCH_355_ConsumesAFragmentAndDamagesOtherMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Deck(game.Player1, "SCH_307t");

			Minion mystic = FixtureGameBuilder.PlayMinion(game, "SCH_355");

			Assert.Equal(2, friendly.Health);
			Assert.Equal(2, enemy.Health);
			Assert.Equal(2, mystic.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "SCH_307t"));
		}

		[Fact]
		public void FelGuardians_SCH_357_ReducesOnlyWhileInHandWhenAFriendlyMinionDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_231"));
			IPlayable guardians = CardPlayTestHelper.Hand(game, "SCH_357");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Assert.Equal(7, guardians.Cost);

			FixtureGameBuilder.Kill(game, friendly);

			Assert.Equal(6, guardians.Cost);
		}

		[Fact]
		public void Mozaki_SCH_400_GainsSpellDamageAfterACast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "SCH_400");

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			Assert.Equal(1, game.Player1.CurrentSpellPower);
		}

		[Fact]
		public void InfiltratorLilian_SCH_426_DeathrattleAttacksTheOnlyEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			Minion lilian = FixtureGameBuilder.PlayMinion(game, "SCH_426");

			FixtureGameBuilder.Kill(game, lilian);

			Minion forsaken = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("SCH_426t", forsaken.Card.Id);
			Assert.Equal(4, forsaken.AttackDamage);
			Assert.Equal(2, forsaken.Health);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void BrittleboneDestroyer_SCH_513_DestroysATargetAfterHeroHealthChanges()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.PlayFromHand(game, "SCH_513", target);

			Assert.IsType<GraveyardZone>(target.Zone);
		}

		[Fact]
		public void ShadowlightScholar_SCH_517_ConsumesAFragmentAndDamagesTheEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "SCH_307t");

			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SCH_517"), game.Player2.Hero);

			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "SCH_307t"));
		}

		[Fact]
		public void Steeldancer_SCH_522_SummonsAMinionMatchingWeaponAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);

			CardPlayTestHelper.UseHeroPower(game);
			FixtureGameBuilder.PlayMinion(game, "SCH_522");

			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id != "SCH_522");
			Assert.Equal(1, summoned.Card.Cost);
		}

		[Fact]
		public void InFormation_SCH_525_AddsTwoTauntMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);

			CardPlayTestHelper.PlayFromHand(game, "SCH_525");

			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card =>
			{
				Assert.Equal(CardType.MINION, card.Card.Type);
				Assert.True(card.Card.Taunt, card.Card.Id);
			});
		}
	}
}
