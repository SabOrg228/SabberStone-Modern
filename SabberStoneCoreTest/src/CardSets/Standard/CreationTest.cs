// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class CreationTest
	{
		private static readonly HashSet<string> Dragons = new HashSet<string>
		{
			"END_022", "CORE_NEW1_023", "EDR_571", "TTN_924", "TIME_056", "TIME_045", "CATA_305",
			"CATA_898", "DRG_211", "CORE_EX1_043", "TIME_856", "TRL_526", "TIME_720", "TIME_051",
			"BOT_066", "DEEP_006", "BRM_025", "CATA_723", "SCH_711"
		};

		private static readonly HashSet<string> Undead = new HashSet<string>
		{
			"RLK_503", "RLK_538", "RLK_958", "CORE_EX1_012", "CORE_WON_096", "RLK_511", "JAM_021",
			"ICC_913", "ULD_185", "CORE_NEW1_020", "ULD_205", "ICC_700", "CORE_OG_149", "END_031",
			"ULD_275", "ICC_820", "TIME_617", "JAM_007", "CATA_898", "DINO_435"
		};

		private static void Trade(Game game, IPlayable source)
		{
			PlayerTask task = game.CurrentPlayer.Options().Single(o =>
				o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, source));
			Assert.True(game.Process(task));
		}

		[Fact]
		public void WickedShipment_SummonsTwoAndTradeUpgradesTheNextCopyByTwo()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "DED_504");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CORE_GIL_191t"));

			IPlayable traded = CardPlayTestHelper.Hand(game, "DED_504");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			Trade(game, traded);

			// Trade upgrades the entity that was traded; an unrelated replacement card stays base.
			Assert.Contains(traded, game.Player1.DeckZone);
			Assert.Equal(4, traded[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			CardPlayTestHelper.PassRound(game);
			IPlayable replacement = game.Player1.HandZone.Single(p => p.Card.Id == "DED_504");
			Assert.Same(traded, replacement);
			Assert.Equal(4, replacement[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			CardPlayTestHelper.Play(game, replacement);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "CORE_GIL_191t"));
		}

		[Fact]
		public void WickedShipment_TradeCountCapsAtSeven_AndSurvivesClone()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			IPlayable shipment = CardPlayTestHelper.Hand(game, "DED_504");

			for (int trade = 0; trade < 3; trade++)
			{
				CardPlayTestHelper.Deck(game.Player1, "CS2_182");
				Trade(game, shipment);
				CardPlayTestHelper.Clear(game.Player1.HandZone);
				if (trade < 2)
				{
					CardPlayTestHelper.PassRound(game);
					shipment = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "DED_504");
				}
			}

			Assert.Equal(7, shipment[GameTag.TAG_SCRIPT_DATA_NUM_1]);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(7, Assert.Single(clone.Player1.DeckZone, p => p.Card.Id == "DED_504")[GameTag.TAG_SCRIPT_DATA_NUM_1]);
		}

		[Fact]
		public void VictorNefarius_OffersThreeDragonsThenThreeUndead_AndUsesDragonDiscount()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "DRG_211");
			IPlayable nefarius = CardPlayTestHelper.Hand(game, "CATA_470");

			CardPlayTestHelper.Play(game, nefarius);
			Card[] dragonOffers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, dragonOffers.Length);
			Assert.All(dragonOffers, card => Assert.Contains(card.Id, Dragons));
			Card first = CardPlayTestHelper.Pick(game, 0).Card;

			Card[] undeadOffers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, undeadOffers.Length);
			Assert.All(undeadOffers, card => Assert.Contains(card.Id, Undead));
			Card second = CardPlayTestHelper.Pick(game, 0).Card;

			Minion creation = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CATA_470t1"));
			Assert.Equal(first.ATK + second.ATK, creation.AttackDamage);
			Assert.Equal(first.Health + second.Health, creation.Health);
			Assert.Equal(Math.Max(0, first.Cost + second.Cost - 3), creation.Cost);
			Assert.True(creation.Card.IsRace(Race.DRAGON));
			Assert.True(creation.Card.IsRace(Race.UNDEAD));
			Assert.Equal(Cards.FromId("CATA_470t1").AssetId, creation.Card[GameTag.OVERRIDECARDNAME]);
		}

		[Fact]
		public void VictorNefarius_WithoutDragonInHand_DoesNotDiscountCreation()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			IPlayable nefarius = CardPlayTestHelper.Hand(game, "CATA_470");
			CardPlayTestHelper.Play(game, nefarius);
			Card first = CardPlayTestHelper.Pick(game, 0).Card;
			Card second = CardPlayTestHelper.Pick(game, 0).Card;

			IPlayable creation = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CATA_470t1");
			Assert.Equal(first.Cost + second.Cost, creation.Cost);
		}

		[Fact]
		public void VictorNefarius_CloneKeepsThePendingTwoStageChoice()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "CATA_470");
			CardPlayTestHelper.PlayFromHand(game, "CATA_470");
			string[] originalOffers = CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id).ToArray();

			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(originalOffers, CardPlayTestHelper.ChoiceCards(clone).Select(card => card.Id));
			CardPlayTestHelper.Pick(clone, 0);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(clone).Length);
			CardPlayTestHelper.Pick(clone, 0);

			Assert.Single(clone.Player1.HandZone, playable => playable.Card.Id == "CATA_470t1");
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(originalOffers, CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id));
		}

		[Fact]
		public void VictorNefarius_ComposesBothFullPowersAndTheirKeywords()
		{
			Game game = null;
			for (int seed = 1; seed <= 500 && game == null; seed++)
			{
				Game candidate = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST, seed: seed);
				CardPlayTestHelper.PlayFromHand(candidate, "CATA_470");
				int dragon = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), card => card.Id == "TIME_720");
				if (dragon < 0)
					continue;
				CardPlayTestHelper.Pick(candidate, dragon);
				int undead = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), card => card.Id == "JAM_021");
				if (undead < 0)
					continue;
				CardPlayTestHelper.Pick(candidate, undead);
				game = candidate;
			}

			Assert.NotNull(game);
			IPlayable creation = Assert.Single(game.Player1.HandZone, playable => playable.Card.Id == "CATA_470t1");
			Assert.Contains("Double this minion's Health", creation.Card.Text);
			Assert.Contains("Poisonous", creation.Card.Text);

			// Start a fresh turn, then play a zero-cost Wisp before the generated minion
			// so the public Combo path is active without relying on the initial turn's
			// remaining-mana bookkeeping.
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			CardPlayTestHelper.Play(game, creation);

			Minion played = Assert.IsType<Minion>(Assert.Single(game.Player1.BoardZone,
				playable => playable.Card.Id == "CATA_470t1"));
			Assert.Equal(7, played.AttackDamage);
			Assert.Equal(8, played.Health);
			Assert.True(played.HasTaunt);
			Assert.True(played.IsRush);
			Assert.True(played.Poisonous);
		}

		[Fact]
		public void VictorNefarius_MergesOptionalTargetRequirementsForBothBattlecries()
		{
			Game game = null;
			for (int seed = 1; seed <= 500 && game == null; seed++)
			{
				Game candidate = CardPlayTestHelper.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST, seed: seed);
				CardPlayTestHelper.PlayFromHand(candidate, "CATA_470");
				int dragon = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), card => card.Id == "TIME_720");
				if (dragon < 0)
					continue;
				CardPlayTestHelper.Pick(candidate, dragon);
				int undead = Array.FindIndex(CardPlayTestHelper.ChoiceCards(candidate), card => card.Id == "RLK_958");
				if (undead < 0)
					continue;
				CardPlayTestHelper.Pick(candidate, undead);
				game = candidate;
			}

			Assert.NotNull(game);
			Minion target = CardPlayTestHelper.Board(game.Player1, "RLK_503");
			IPlayable creation = Assert.Single(game.Player1.HandZone, playable => playable.Card.Id == "CATA_470t1");
			CardPlayTestHelper.Play(game, creation, target);

			Minion played = Assert.IsType<Minion>(Assert.Single(game.Player1.BoardZone,
				playable => playable.Card.Id == "CATA_470t1"));
			Assert.Equal(6, played.AttackDamage);
			Assert.Equal(10, played.Health);
			Assert.Equal(3, target.AttackDamage);
		}

		[Fact]
		public void FuturisticForefather_UsesOneOpponentHandCardAndTwoDeckCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_168", "EX1_405");

			Minion forefather = (Minion)CardPlayTestHelper.PlayFromHand(game, "TIME_041");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.Contains(offers, card => card.Id == "CS2_182");
			Assert.Equal(2, offers.Count(card => new[] { "CS2_029", "CS2_168", "EX1_405" }.Contains(card.Id)));

			int handChoice = Array.FindIndex(offers, card => card.Id == "CS2_182");
			Assert.InRange(handChoice, 0, 2);
			CardPlayTestHelper.Pick(game, handChoice);
			Assert.Equal(8, forefather.Health);
			Assert.Equal(4, forefather.AttackDamage);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void FuturisticForefather_WrongGuessDoesNotGrantHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			CardPlayTestHelper.Deck(game.Player2, "CS2_029", "CS2_168", "EX1_405");
			Minion forefather = (Minion)CardPlayTestHelper.PlayFromHand(game, "TIME_041");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			int wrongChoice = Array.FindIndex(offers, card => card.Id != "CS2_182");
			Assert.InRange(wrongChoice, 0, 2);

			CardPlayTestHelper.Pick(game, wrongChoice);
			Assert.Equal(4, forefather.Health);
		}
	}
}
