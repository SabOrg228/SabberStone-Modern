// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// Deterministic regressions for card transformations, summons and related interactions.
	/// </summary>
	public class HarbingerCelestiaFuzzTest
	{
		// ---------------- w2834: NullReferenceException@TransformCopyTask.Process ----------------

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void HarbingerCelestia_AfterTrapdoorSpiderAttackedThePlayedMinion_StillBecomesACopy(bool spiderFirst)
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion celestia, spider;
			if (spiderFirst)
			{
				spider = CardPlayTestHelper.Board(game.Player1, "WW_300");
				celestia = CardPlayTestHelper.Board(game.Player1, "BOT_555");
			}
			else
			{
				celestia = CardPlayTestHelper.Board(game.Player1, "BOT_555");
				spider = CardPlayTestHelper.Board(game.Player1, "WW_300");
			}
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_043");   // Twilight Drake

			Assert.Equal("CORE_EX1_043", game.Player1.BoardZone.GetAll().First(m => m.Id == celestia.Id).Card.Id);
		}

		// ---------------- w3123: NullReferenceException@EnqueuePendingTask.Process ----------------

		[Fact]
		public void Zentimo_KazakusPotionWithoutPower_IsNotRecast_AndDoesNotThrow()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion left = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, "TRL_085");
			// What the Kazakus battlecry creates (GeneratePotion): the 10-cost base with Heart of Fire's target.
			Card potionCard = Card.CreateKazakusPotion(Cards.FromId("CFM_621t13"), Cards.FromId("CFM_621t25"),
				Cards.FromId("CFM_621t30"), game.History);
			IPlayable potion = Entity.FromCard(game.Player1, potionCard);
			game.Player1.HandZone.Add(potion);

			CardPlayTestHelper.Play(game, potion, left);

			Assert.DoesNotContain(potion, game.Player1.HandZone);
		}

		// ---------------- w3477: ArgumentOutOfRangeException@LimitedZone.Remove ----------------

		[Fact]
		public void KezanMystic_EnemyHasOnlyAQuest_TakesNothing()
		{
			Game game = FixtureGameBuilder.NewGame();
			Spell quest = (Spell)CardPlayTestHelper.PlayFromHand(game, "ULD_140");   // Supreme Archaeology
			Assert.Same(quest, game.Player1.SecretZone.Quest);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "GVG_074");

			Assert.Same(quest, game.Player1.SecretZone.Quest);
			Assert.Equal(0, game.Player2.SecretZone.Count);
			Assert.Null(game.Player2.SecretZone.Quest);
		}

		[Fact]
		public void KezanMystic_EnemyHasAQuestAndASecret_TakesTheSecret()
		{
			Game game = FixtureGameBuilder.NewGame();
			Spell quest = (Spell)CardPlayTestHelper.PlayFromHand(game, "ULD_140");
			Spell secret = (Spell)CardPlayTestHelper.PlayFromHand(game, "EX1_287");   // Counterspell
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "GVG_074");

			Assert.Same(quest, game.Player1.SecretZone.Quest);
			Assert.Same(game.Player2.SecretZone, secret.Zone);
			Assert.Equal(0, game.Player1.SecretZone.Count);
		}

		// ---------------- w3840: ZoneException@SecretZone.Add ----------------

		[Fact]
		public void UnseenSaboteur_TheOpponentHoldsAQuestWhileOneIsActive_CastsNothing()
		{
			Game game = FixtureGameBuilder.NewGame();
			Spell active = (Spell)CardPlayTestHelper.PlayFromHand(game, "ULD_140");           // Supreme Archaeology, in play
			IPlayable second = CardPlayTestHelper.Hand(game, "UNG_829");                      // Lakkari Sacrifice, the only spell in hand
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "DAL_538");

			Assert.Same(active, game.Player1.SecretZone.Quest);
			Assert.Same(game.Player1.HandZone, second.Zone);
		}

		// ---------------- JAIL_444 Sawbones ----------------

		[Fact]
		public void Sawbones_ABuildingStarship_IsNotDestroyedOrCounted()
		{
			Game game = C65Ship.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion ship = C65Ship.Build(game, C65Ship.Capacitor);
			int hand = game.Player1.HandZone.Count;

			FixtureGameBuilder.PlayMinion(game, "JAIL_444");

			Assert.True(yeti.Zone is GraveyardZone);
			Assert.Same(ship, C65Ship.Pending(game));
			Assert.Same(game.Player1.BoardZone, ship.Zone);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
			Assert.Equal(10 - 5 + 1, game.Player1.RemainingMana);
		}

		// ---------------- Shatter: the card between the halves leaves the hand ----------------

		[Fact]
		public void Halves_WhenTheCardBetweenThemIsTraded_Combine()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Raider, MinionPlayFixture.Raider);
			CardPlayTestHelper.Hand(game, "CATA_479t");
			IPlayable middle = CardPlayTestHelper.Hand(game, "EX1_002");   // The Black Knight, Tradeable
			CardPlayTestHelper.Hand(game, "CATA_479t2");
			PlayerTask trade = game.Player1.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, middle));
			Assert.NotNull(trade);

			Assert.True(game.Process(trade));

			Assert.DoesNotContain(middle, game.Player1.HandZone);
			Assert.Equal(new[] { "CATA_479", MinionPlayFixture.Raider }, game.Player1.HandZone.Select(p => p.Card.Id).ToArray());
		}
	}
}
