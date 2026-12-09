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
	/// Hard queue, family F: copies, guesses, deciphering, either-side play and two Lost City quests. Public path:
	/// Options() -> Game.Process(); explicit decks, empty hands, 10 mana, Wild format (shared NewGame fixture).
	/// </summary>
	public class SpecialTest
	{
		private const string Yeti = "CS2_182";
		private const string Wisp = "CS2_231";
		private const string Moonfire = "CS2_008";
		private const string Fireball = "CS2_029";
		private const string ArcaneIntellect = "CS2_023";
		private const string LeperGnome = "EX1_029";       // Deathrattle: deal 2 damage to the enemy hero
		private const string Deathwing = "NEW1_030";

		private static Game NewGame(CardClass p1)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 10).ToArray());
			return g;
		}

		private static bool Dead(IPlayable m) => m.Zone is GraveyardZone;

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		// ---------------- RLK_608 Asvedon, the Grandshield ----------------

		[Fact]
		public void Asvedon_CastsACopyOfTheOpponentsLastSpell()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(g, ArcaneIntellect);
			CardPlayTestHelper.EndTurn(g);
			int hand = g.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "RLK_608");
			Assert.Equal(hand + 2, g.Player1.HandZone.Count);
		}

		// ---------------- JAIL_461 Disguised Executioner ----------------

		private static void PlayOnSide(Game g, IPlayable card, bool enemySide)
		{
			PlayCardTask task = g.CurrentPlayer.Options().OfType<PlayCardTask>()
				.FirstOrDefault(o => ReferenceEquals(o.Source, card) && o.Disguised == enemySide);
			Assert.True(task != null, "no play option on the requested side");
			Assert.True(g.Process(task));
		}

		[Fact]
		public void DisguisedExecutioner_OnTheEnemySideDestroysAnAdjacentEnemyMinion()
		{
			Game g = NewGame(CardClass.ROGUE);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable exe = CardPlayTestHelper.Hand(g, "JAIL_461");
			PlayOnSide(g, exe, true);
			Assert.Same(g.Player2, exe.Controller);
			Assert.True(Dead(enemy));
			Assert.Contains(g.Player2.SetasideZone, p => p.Card.Id == "JAIL_461b");
		}

		[Fact]
		public void DisguisedExecutioner_OnTheFriendlySideDestroysAnAdjacentFriendlyMinion()
		{
			Game g = NewGame(CardClass.ROGUE);
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			IPlayable exe = CardPlayTestHelper.Hand(g, "JAIL_461");
			PlayOnSide(g, exe, false);
			Assert.True(Dead(own));
			Assert.False(Dead(enemy));
			Assert.Contains(g.Player1.SetasideZone, p => p.Card.Id == "JAIL_461a");
		}

		// ---------------- BT_212 Mok'Nathal Lion ----------------

		[Fact]
		public void MokNathalLion_GainsACopyOfTheChosenDeathrattle()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion gnome = CardPlayTestHelper.Board(g.Player1, LeperGnome);
			var lion = (Minion)CardPlayTestHelper.PlayFromHand(g, "BT_212", gnome);
			Assert.True(lion.HasDeathrattle);
			FixtureGameBuilder.Kill(g, lion);
			Assert.Equal(2, g.Player2.Hero.Damage);
		}

		// ---------------- BT_198 Soul Mirror ----------------

		[Fact]
		public void SoulMirror_CopiesAttackTheirOriginals()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			Minion wisp = CardPlayTestHelper.Board(g.Player2, Wisp);
			CardPlayTestHelper.PlayFromHand(g, "BT_198");
			Minion copy = g.Player1.BoardZone.Single();
			Assert.Equal(Yeti, copy.Card.Id);
			Assert.Equal(4, copy.Damage);
			Assert.Equal(4, yeti.Damage);
			Assert.True(Dead(wisp));
			Assert.Single(g.Player1.GraveyardZone, p => p.Card.Id == Wisp);
		}

		// ---------------- MIS_006 Toysnatching Geist ----------------

		[Fact]
		public void ToysnatchingGeist_DiscoversAnUndeadCheaperByItsAttack()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "MIS_006");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.All(offers, o => Assert.True(o.Type == CardType.MINION && o.IsRace(Race.UNDEAD), o.Id));
			IPlayable picked = CardPlayTestHelper.Pick(g);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 2), picked.Cost);
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "MIS_006t");
		}

		[Fact]
		public void ToysnatchingGeist_GiganticFormReducesByEight()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "MIS_006t");
			IPlayable picked = CardPlayTestHelper.Pick(g);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 8), picked.Cost);
		}

		// ---------------- BE_327 Tome Translator ----------------

		[Fact]
		public void TomeTranslator_DeciphersAfterTwoOfYourTurns()
		{
			Game g = NewGame(CardClass.MAGE);
			IPlayable tome = CardPlayTestHelper.Hand(g, "BE_327");
			CardPlayTestHelper.PassRound(g);
			IPlayable once = g.Player1.HandZone.Single(p => p.Card.Name == "Tome Translator");
			Assert.Equal("BE_327", once.Card.Id);
			CardPlayTestHelper.PassRound(g);
			IPlayable deciphered = g.Player1.HandZone.Single(p => p.Card.Name == "Tome Translator");
			Assert.Contains(deciphered.Card.Id, new[] { "BE_327t", "BE_327t1", "BE_327t2", "BE_327t3" });
		}

		[Fact]
		public void TomeTranslator_YoggScriptureNextSpellCostsFourLess()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "BE_327t1");
			IPlayable fireball = CardPlayTestHelper.Hand(g, Fireball);
			g.AuraUpdate();
			Assert.Equal(0, fireball.Cost);
			CardPlayTestHelper.Play(g, fireball, g.Player2.Hero);
			IPlayable second = CardPlayTestHelper.Hand(g, Fireball);
			g.AuraUpdate();
			Assert.Equal(4, second.Cost);
		}

		[Fact]
		public void TomeTranslator_SplitsSixDamageAmongOtherMinions()
		{
			Game g = NewGame(CardClass.MAGE);
			Minion wing = CardPlayTestHelper.Board(g.Player2, Deathwing);
			CardPlayTestHelper.PlayFromHand(g, "BE_327t2");
			Assert.Equal(6, wing.Damage);
			Assert.Equal(0, g.Player1.BoardZone.Single().Damage);
		}

		[Fact]
		public void TomeTranslator_GainsTheStatsOfAnAdjacentMinion()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, Yeti);
			var tome = (Minion)CardPlayTestHelper.PlayFromHand(g, "BE_327t3");
			Assert.Equal(9, tome.AttackDamage);
			Assert.Equal(9, tome.Health);
		}

		[Fact]
		public void TomeTranslator_SummonsTwoTwoCostDeathrattleMinions()
		{
			Game g = NewGame(CardClass.MAGE);
			var tome = (Minion)CardPlayTestHelper.PlayFromHand(g, "BE_327t");
			Minion[] summoned = g.Player1.BoardZone.Where(m => m != tome).ToArray();
			Assert.Equal(2, summoned.Length);
			Assert.All(summoned, m =>
			{
				Assert.Equal(2, m.Card.Cost);
				Assert.True(m.Card[GameTag.DEATHRATTLE] > 0, m.Card.Id);
			});
		}

		// ---------------- REV_000 Suspicious Alchemist ----------------

		[Fact]
		public void SuspiciousAlchemist_ARightGuessGivesTheOpponentACopy()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "REV_000");
			IPlayable picked = CardPlayTestHelper.Pick(g, 1);
			Assert.Contains(picked, g.Player1.HandZone);
			CardPlayTestHelper.EndTurn(g);
			Card[] guesses = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, guesses.Length);
			int right = System.Array.FindIndex(guesses, c => c.Id == picked.Card.Id);
			Assert.True(right >= 0);
			CardPlayTestHelper.Pick(g, right);
			Assert.Contains(g.Player2.HandZone, p => p.Card.Id == picked.Card.Id);
		}

		[Fact]
		public void SuspiciousAlchemist_AWrongGuessGivesNothing()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "REV_000");
			IPlayable picked = CardPlayTestHelper.Pick(g, 1);
			CardPlayTestHelper.EndTurn(g);
			Card[] guesses = CardPlayTestHelper.ChoiceCards(g);
			int wrong = System.Array.FindIndex(guesses, c => c.Id != picked.Card.Id);
			CardPlayTestHelper.Pick(g, wrong);
			Assert.DoesNotContain(g.Player2.HandZone, p => p.Card.Id == picked.Card.Id);
		}

		// ---------------- TLC_433 Reanimate the Terror ----------------

		[Fact]
		public void ReanimateTheTerror_SpendingFifteenCorpsesGivesTyrax()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "TLC_433");
			g.Player1.GainCorpses(20);
			for (int i = 0; i < 2; i++)
			{
				Refill(g);
				CardPlayTestHelper.PlayFromHand(g, "RLK_707");
			}
			Assert.Equal(10, ((Spell)g.Player1.SecretZone.Quest).QuestProgress);
			Assert.DoesNotContain(g.Player1.HandZone, p => p.Card.Id == "TLC_433t");
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "RLK_707");
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "TLC_433t");
		}

		[Fact]
		public void Tyrax_OpensTerrorsGraveWhichResummonsHim()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			Minion tyrax = CardPlayTestHelper.Board(g.Player1, "TLC_433t");
			FixtureGameBuilder.Kill(g, tyrax);
			var grave = (Location)g.Player1.BoardZone.Single();
			Assert.Equal("TLC_433t2", grave.Card.Id);
			for (int i = 0; i < 2; i++)
			{
				PlayerTask use = g.CurrentPlayer.Options().First(o =>
					o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(o.Source, grave) &&
					ReferenceEquals(o.Target, g.Player2.Hero));
				Assert.True(g.Process(use));
				if (i == 0)
					CardPlayTestHelper.PassRound(g);
			}
			Assert.Equal(8, g.Player2.Hero.Damage);
			Assert.Equal("TLC_433t", g.Player1.BoardZone.Single().Card.Id);
		}

		// ---------------- TLC_229 Spirit of the Mountain ----------------

		[Fact]
		public void SpiritOfTheMountain_SixMinionTypesGiveAshalon()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "TLC_229");
			string[] typed = { "CS2_168", "CS2_120", "CS2_120", "EX1_319", "GVG_006", "NEW1_023" };
			foreach (string id in typed)
			{
				Refill(g);
				CardPlayTestHelper.PlayFromHand(g, id);
			}
			Assert.Equal(5, ((Spell)g.Player1.SecretZone.Quest).QuestProgress);
			CardPlayTestHelper.Clear(g.Player1.BoardZone);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, "NEW1_018");
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "TLC_229t14");
		}

		[Fact]
		public void Ashalon_AdaptsTwiceAndLaterMinionsGetTheSameAdaptations()
		{
			Game g = NewGame(CardClass.SHAMAN);
			var ashalon = (Minion)CardPlayTestHelper.PlayFromHand(g, "TLC_229t14");
			CardPlayTestHelper.Pick(g);
			CardPlayTestHelper.Pick(g);
			string[] adapted = ashalon.AppliedEnchantments.Select(e => e.Card.Id)
				.Where(id => id.StartsWith("UNG_999t")).OrderBy(id => id).ToArray();
			Assert.Equal(2, adapted.Length);
			CardPlayTestHelper.PassRound(g);
			var wisp = (Minion)CardPlayTestHelper.PlayFromHand(g, Wisp);
			string[] copied = (wisp.AppliedEnchantments ?? new System.Collections.Generic.List<Enchantment>())
				.Select(e => e.Card.Id).Where(id => id.StartsWith("UNG_999t")).OrderBy(id => id).ToArray();
			Assert.Equal(adapted, copied);
		}
	}
}
