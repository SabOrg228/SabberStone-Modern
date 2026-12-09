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
	/// <summary>Public-path checks for Stormwind cards with deterministic board or deck outcomes.</summary>
	public sealed class StormwindStormwindTest
	{
		[Fact]
		public void SW_021_CowardlyGrunt_DeathrattleSummonsAMinionFromItsDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			Minion grunt = FixtureGameBuilder.PlayMinion(game, "SW_021");

			FixtureGameBuilder.Kill(game, grunt);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_182"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_182"));
		}

		[Fact]
		public void SW_042_PersistentPeddler_DeathrattleSummonsAnotherPeddlerFromItsDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "SW_042");
			Minion peddler = FixtureGameBuilder.PlayMinion(game, "SW_042");

			FixtureGameBuilder.Kill(game, peddler);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "SW_042"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_042"));
		}

		[Fact]
		public void SW_027_ShiverTheirTimbers_DealsTwoWithoutAFriendlyPirate()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SW_027", target);

			Assert.Equal(2, target.Damage);
		}

		[Fact]
		public void SW_027_ShiverTheirTimbers_DealsFiveWithAFriendlyPirate()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "CS2_146");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SW_027", target);

			Assert.Equal(5, target.Damage);
		}

		[Fact]
		public void SW_056_SpiceBreadBaker_RestoresExactlyTheRemainingHandSize()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			LocationAndEnchantFixture.DealToOwnHero(game, 4);
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_182");
			int damageBefore = game.Player1.Hero.Damage;

			CardPlayTestHelper.PlayFromHand(game, "SW_056");

			Assert.Equal(damageBefore - 3, game.Player1.Hero.Damage);
		}

		[Fact]
		public void SW_067_StockadesGuard_GivesTauntToTheChosenFriendlyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Assert.False(target.HasTaunt);

			CardPlayTestHelper.PlayFromHand(game, "SW_067", target);

			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void SW_087_DreadedMount_GivesExactlyPlusOnePlusOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SW_087", target);

			Assert.Equal(5, target.AttackDamage);
			Assert.Equal(6, target.Health);
		}

		[Fact]
		public void SW_097_RemoteControlledGolem_ShufflesTwoGolemPartsAfterTakingDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion golem = FixtureGameBuilder.PlayMinion(game, "SW_097");

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", golem);

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "SW_097t"));
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void SW_317_CatacombGuard_DealsExactlyItsAttackAndHasLifesteal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			LocationAndEnchantFixture.DealToOwnHero(game, 3);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			IPlayable guardCard = CardPlayTestHelper.Hand(game, "SW_317");
			PlayerTask play = game.CurrentPlayer.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(option.Source, guardCard) &&
				ReferenceEquals(option.Target, target));
			Assert.NotNull(play);
			Assert.True(game.Process(play));
			Minion guard = Assert.IsType<Minion>(guardCard);

			Assert.Equal(1, target.Damage);
			Assert.True(guard.HasLifeSteal);
			Assert.Equal(2, game.Player1.Hero.Damage);
		}

		[Fact]
		public void SW_320_RatsOfExtraordinarySize_SummonsSevenOneOneRats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);

			CardPlayTestHelper.PlayFromHand(game, "SW_320");

			Assert.Equal(7, CardPlayTestHelper.Count(game.Player1.BoardZone, "SW_455t"));
			Assert.All(game.Player1.BoardZone, rat =>
			{
				Assert.Equal("SW_455t", rat.Card.Id);
				Assert.Equal(1, rat.AttackDamage);
				Assert.Equal(1, rat.Health);
			});
		}

		[Fact]
		public void SW_443_ElekkMount_GivesExactStatsAndTaunt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SW_443", target);

			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(12, target.Health);
			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void SW_458_RammingMount_GivesExactPlusTwoPlusTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "SW_458", target);

			Assert.Equal(6, target.AttackDamage);
			Assert.Equal(7, target.Health);
			Assert.False(target.IsImmune);
			Assert.Equal(1, target[GameTag.IMMUNE_WHILE_ATTACKING]);
		}

		[Fact]
		public void SW_001_CelestialInkSet_SpendsFiveSpellManaAndBreaksOnce()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "SW_001");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable target = CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);

			Assert.Equal(0, target.Cost);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void SW_003_RunedMithrilRod_FourDrawsDiscountAllHandCardsAndLoseDurability()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "SW_003");
			IPlayable target = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			Assert.Equal(3, target.Cost);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void SW_036_TwoFacedInvestor_SeedZeroReducesTheOnlyHandCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, seed: 0);
			IPlayable target = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "SW_036");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(3, target.Cost);
		}

		[Fact]
		public void SW_048_PrismaticJewelKit_BuffsHandMinionsWhenShieldIsLost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Weapon kit = (Weapon)CardPlayTestHelper.PlayFromHand(game, "SW_048");
			Minion shielded = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion inHand = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			shielded.HasDivineShield = true;

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", shielded);

			Assert.False(shielded.HasDivineShield);
			Assert.Equal(5, inHand.AttackDamage);
			Assert.Equal(6, inHand.Health);
			Assert.Equal(2, kit.Durability);
		}

		[Fact]
		public void SW_049_BlessedGoods_OffersOnlySecretsWeaponsOrDivineShieldMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);

			CardPlayTestHelper.PlayFromHand(game, "SW_049");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);

			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.True(
				card.IsSecret || card.Type == CardType.WEAPON ||
				(card.Type == CardType.MINION && card[GameTag.DIVINE_SHIELD] > 0), card.Id));
			Card chosen = offers[0];
			CardPlayTestHelper.Pick(game, 0);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == chosen.Id);
		}

		[Fact]
		public void SW_059_DeeprunEngineer_OffersMechanicalMinionsAndReducesPickedCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);

			CardPlayTestHelper.PlayFromHand(game, "SW_059");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);

			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.True(
				card.Type == CardType.MINION && card.IsRace(Race.MECHANICAL), card.Id));
			IPlayable picked = CardPlayTestHelper.Pick(game, 0);

			Assert.Equal(Math.Max(0, picked.Card.Cost - 1), picked.Cost);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		[Fact]
		public void SW_060_Florist_ReducesTheNatureSpellAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable nature = CardPlayTestHelper.Hand(game, "CFM_696");
			int printedCost = nature.Card.Cost;
			CardPlayTestHelper.PlayFromHand(game, "SW_060");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(printedCost - 1, nature.Cost);
		}

		[Fact]
		public void SW_069_EnthusiasticBanker_ReturnsTheStoredEntityAfterDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable stored = CardPlayTestHelper.Deck(game.Player1, "CS2_182").Single();
			Minion banker = FixtureGameBuilder.PlayMinion(game, "SW_069");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Assert.Contains(stored, game.Player1.SetasideZone);
			FixtureGameBuilder.Kill(game, banker);

			Assert.Contains(stored, game.Player1.HandZone);
			Assert.DoesNotContain(stored, game.Player1.SetasideZone);
		}

		[Fact]
		public void SW_078_LadyPrestor_TransformsDeckMinionsToDragonsKeepingStatsAndCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable original = CardPlayTestHelper.Deck(game.Player1, "CS2_182").Single();

			FixtureGameBuilder.PlayMinion(game, "SW_078");

			IPlayable transformed = game.IdEntityDic[original.Id];
			Assert.True(transformed.Card.IsRace(Race.DRAGON));
			Minion dragon = Assert.IsType<Minion>(transformed);
			Assert.Equal(4, dragon.AttackDamage);
			Assert.Equal(5, dragon.Health);
			Assert.Equal(4, dragon.Cost);
		}

		[Fact]
		public void SW_081_Varian_DrawsEachKeywordMinionAndGainsAllThreeKeywords()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "BT_123", "EX1_405", "EX1_008");

			Minion varian = FixtureGameBuilder.PlayMinion(game, "SW_081");

			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "BT_123");
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "EX1_405");
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "EX1_008");
			Assert.True(varian.IsRush);
			Assert.True(varian.HasTaunt);
			Assert.True(varian.HasDivineShield);
		}

		[Fact]
		public void SW_400_EntrappedSorceress_OffersSpellsWhenAQuestIsControlled()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "SW_091");

			CardPlayTestHelper.PlayFromHand(game, "SW_400");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);

			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.Equal(CardType.SPELL, card.Type));
		}

		[Fact]
		public void SW_400_EntrappedSorceress_DoesNotDiscoverWithoutAQuest()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);

			CardPlayTestHelper.PlayFromHand(game, "SW_400");

			Assert.Null(game.Player1.Choice);
		}
	}
}
