// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ToyTest
	{
		[Fact]
		public void Hemet_AfterAFriendlyBeastDies_AddsAPastLegendaryBeastWithTwoLessCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "EX1_534", "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "TOY_355");
			Minion beast = FixtureGameBuilder.PlayMinion(game, "CS2_172");
			FixtureGameBuilder.Kill(game, beast);

			IPlayable result = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, result.Card.Type);
			Assert.Equal(Rarity.LEGENDARY, result.Card.Rarity);
			Assert.True(result.Card.IsRace(Race.BEAST));
			Assert.Equal(Math.Max(0, result.Card.Cost - 2), result.Cost);
		}

		[Fact]
		public void KingPlush_ShufflesEveryLowerAttackMinionToItsOwnersDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion friendlyLow = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion friendlyHigh = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			CardPlayTestHelper.EndTurn(game);
			Minion enemyLow = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.EndTurn(game);

			FixtureGameBuilder.PlayMinion(game, "TOY_357");

			Assert.Same(game.Player1.DeckZone, friendlyLow.Zone);
			Assert.Same(game.Player2.DeckZone, enemyLow.Zone);
			Assert.Contains(friendlyLow, game.Player1.DeckZone);
			Assert.Contains(enemyLow, game.Player2.DeckZone);
			Assert.DoesNotContain(friendlyLow, game.Player1.SetasideZone);
			Assert.DoesNotContain(enemyLow, game.Player2.SetasideZone);
			Assert.Same(game.Player1.BoardZone, friendlyHigh.Zone);
		}

		[Fact]
		public void JungleGym_DealsOneDamagePerFriendlyBeastToRandomEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Minion nonBeast = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Location location = LocationAndEnchantFixture.PlayLocation(game, "TOY_359");

			LocationAndEnchantFixture.Activate(game, location);

			Assert.Equal(3, enemy.Damage + game.Player2.Hero.Damage);
			Assert.Equal(0, nonBeast.Damage);
		}

		[Fact]
		public void ChalkArtist_DrawsAMinionAndTransformsItToALegendaryKeepingStatsAndCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_029");
			Minion artist = FixtureGameBuilder.PlayMinion(game, "TOY_388");

			Assert.Same(artist, Assert.Single(game.Player1.BoardZone));
			Assert.Same(game.Player1.BoardZone, artist.Zone);
			Assert.Equal("CS2_029", Assert.Single(game.Player1.DeckZone).Card.Id);
			IPlayable result = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, result.Card.Type);
			Assert.Equal(Rarity.LEGENDARY, result.Card.Rarity);
			Assert.Equal(2, result.Cost);
			Minion minion = Assert.IsType<Minion>(result);
			Assert.Equal(2, minion.AttackDamage);
			Assert.Equal(3, minion.Health);
		}

		[Fact]
		public void ClearancePromoter_ReducesTwoSpellsInHandAfterDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			Minion promoter = FixtureGameBuilder.PlayMinion(game, "TOY_390");
			FixtureGameBuilder.Kill(game, promoter);

			Assert.Equal(3, fireball.Cost);
			Assert.Equal(1, frostbolt.Cost);
		}

		[Fact]
		public void ClearancePromoter_SignalsRandomnessWhenChoosingTwoOfThreeSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			IPlayable[] spells = { CardPlayTestHelper.Hand(game, "CS2_029"), CardPlayTestHelper.Hand(game, "CS2_024"), CardPlayTestHelper.Hand(game, "CS2_023") };
			int[] originalCosts = spells.Select(spell => spell.Cost).ToArray();
			Minion promoter = FixtureGameBuilder.PlayMinion(game, "TOY_390");
			bool randomSignaled = false;
			game.RandomHappenedEvent += (_, happened) => randomSignaled |= happened;

			FixtureGameBuilder.Kill(game, promoter);

			Assert.Equal(new[] { 0, 1, 1 }, spells.Select((spell, index) => originalCosts[index] - spell.Cost).OrderBy(discount => discount));
			Assert.True(randomSignaled);
		}

		[Fact]
		public void OnceUponATime_SummonsOneThreeCostMinionOfEachPrintedRace()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "TOY_506");

			Minion[] summoned = game.Player1.BoardZone.ToArray();
			Assert.Equal(4, summoned.Length);
			Assert.All(summoned, minion => Assert.Equal(3, minion.Card.Cost));
			Assert.Contains(summoned, minion => minion.Card.IsRace(Race.BEAST));
			Assert.Contains(summoned, minion => minion.Card.IsRace(Race.DRAGON));
			Assert.Contains(summoned, minion => minion.Card.IsRace(Race.ELEMENTAL));
			Assert.Contains(summoned, minion => minion.Card.IsRace(Race.MURLOC));
		}

		[Fact]
		public void WindUpMusician_DealsOneDamageToEveryEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "TOY_509");

			Assert.Equal(1, first.Damage);
			Assert.Equal(1, second.Damage);
		}

		[Fact]
		public void CrystalCove_SetsTheNextFriendlySummonedMinionToFourFour()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Location location = LocationAndEnchantFixture.PlayLocation(game, "TOY_512");
			LocationAndEnchantFixture.Activate(game, location);
			Minion summoned = FixtureGameBuilder.PlayMinion(game, "CS2_182");

			Assert.Equal(4, summoned.AttackDamage);
			Assert.Equal(4, summoned.Health);
		}

		[Fact]
		public void SonyaWaterdancer_AfterAOneCostMinionIsPlayed_AddsAZeroCostCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "TOY_515");
			FixtureGameBuilder.PlayMinion(game, "CS2_189");

			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_189", copy.Card.Id);
			Assert.Equal(0, copy.Cost);
		}

		[Fact]
		public void SonyaWaterdancer_UsesTheMinionsCostAtPlay()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "TOY_515");
			Minion grizzly = CardPlayTestHelper.Board(game.Player1, "CS2_125");
			CardPlayTestHelper.PlayFromHand(game, "EX1_144", grizzly);
			IPlayable discounted = Assert.Single(game.Player1.HandZone);
			Assert.Equal(1, discounted.Cost);
			CardPlayTestHelper.Play(game, discounted);

			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_125", copy.Card.Id);
			Assert.Equal(0, copy.Cost);

			Minion raider = CardPlayTestHelper.Board(game.Player1, "CS2_189");
			CardPlayTestHelper.PlayFromHand(game, "EX1_144", raider);
			IPlayable free = Assert.Single(game.Player1.HandZone, minion => minion.Card.Id == "CS2_189");
			Assert.Equal(0, free.Cost);
			CardPlayTestHelper.Play(game, free);
			Assert.Same(copy, Assert.Single(game.Player1.HandZone));
		}

		[Fact]
		public void PlayhouseGiant_CostsOneLessForEachCardDrawnThisGame()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			IPlayable giant = CardPlayTestHelper.Hand(game, "TOY_530");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			Assert.Equal(22, giant.Cost);
		}

		[Fact]
		public void LiNaShopManager_AfterACardIsCast_FillsTheBoardWithMinionsOfItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion manager = FixtureGameBuilder.PlayMinion(game, "TOY_531");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, manager.Card.Cost);
			Assert.All(game.Player1.BoardZone.Where(minion => minion != manager), minion => Assert.Equal(4, minion.Card.Cost));
		}

		[Fact]
		public void ChemicalSpill_SummonsTheHighestCostMinionInHandAndDealsFiveDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			IPlayable high = CardPlayTestHelper.Hand(game, "EX1_563");
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "TOY_602");

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Same(high, summoned);
			// The summoned Malygos grants Spell Damage before the damage step.
			Assert.Equal(10, summoned.Damage);
		}

		[Fact]
		public void WreckemAndDeckem_CopiesAFriendlyMech_AttacksThenDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion mech = CardPlayTestHelper.Board(game.Player1, "GVG_085");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion nonMech = CardPlayTestHelper.Board(game.Player1, "CS2_172");
			IPlayable spell = CardPlayTestHelper.Hand(game, "TOY_603");
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == spell && option.Target == nonMech);
			CardPlayTestHelper.Play(game, spell, mech);

			Assert.Same(game.Player1.BoardZone, mech.Zone);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(1, enemy.Damage + game.Player2.Hero.Damage);
			Assert.Equal(1, mech.AttackDamage);
			Assert.Equal(2, mech.Health);
		}

		[Fact]
		public void InventorBoom_ResurrectsTwoDifferentHighCostMechsAndTheyAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			Minion first = CardPlayTestHelper.Board(game.Player1, "GVG_106");
			Minion second = CardPlayTestHelper.Board(game.Player1, "GVG_111");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.BaseHealth = 20;
			enemy.Health = 20;
			FixtureGameBuilder.Kill(game, first);
			FixtureGameBuilder.Kill(game, second);
			FixtureGameBuilder.PlayMinion(game, "TOY_607");

			Assert.Equal(3, game.Player1.BoardZone.Count);
			Minion resurrectedJunkbot = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "GVG_106");
			Minion resurrectedHead = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "GVG_111");
			Assert.Equal(1, resurrectedJunkbot.AttackDamage);
			Assert.Equal(5, resurrectedJunkbot.BaseHealth);
			Assert.Equal(4, resurrectedHead.AttackDamage);
			Assert.Equal(5, resurrectedHead.BaseHealth);
			Assert.Equal(5, enemy.Damage + game.Player2.Hero.Damage);
		}
	}
}
