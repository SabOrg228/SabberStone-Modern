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
	internal static class LocationAndEnchantFixture
	{
		internal static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) =>
			FixtureGameBuilder.NewGame(p1, p2);

		internal static bool IsTemporary(IPlayable p) => p[GameTag.TEMPORARY] == 1;

		internal static bool HasEnchantment(IPlayable p, string id) =>
			p.AppliedEnchantments != null && p.AppliedEnchantments.Any(e => e.Card.Id == id);

		internal static void DealToOwnHero(Game game, int amount)
		{
			// Fireball (6) and Moonfire (1) through the public play path.
			while (amount >= 6)
			{
				CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.CurrentPlayer.Hero);
				amount -= 6;
			}
			for (; amount > 0; amount--)
				CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.CurrentPlayer.Hero);
		}

		internal static Location PlayLocation(Game game, string id)
		{
			var location = (Location)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.True(location.Zone is BoardZone);
			return location;
		}

		internal static void Activate(Game game, Location location, ICharacter target = null)
		{
			PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(o.Source, location) &&
				(target == null || ReferenceEquals(o.Target, target)));
			Assert.True(task != null, $"no ACTIVATE_LOCATION option for {location.Card.Id}");
			Assert.True(game.Process(task));
		}

		internal static List<IPlayable> Hand(Game game) => game.CurrentPlayer.HandZone.ToList();
	}

	/// <summary>
	/// Temporary. GBL_999e marks the card; at the end of its owner's turn the card is discarded
	/// (a real discard: "when discarded" effects fire). Playing the card removes the mark.
	/// </summary>
	public class TemporaryTest
	{
		// ---------------- subsystem ----------------

		[Fact]
		public void JainasGift_DiscoversClassicMageSpells_ThePickIsTemporary_AndDiscardedAtEndOfTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GIFT_02"));
			Assert.Equal(new[] { "CS2_023", "CS2_024", "CS2_029" }, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(i => i));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.True(picked.Zone is HandZone);
			Assert.True(LocationAndEnchantFixture.IsTemporary(picked));
			Assert.True(LocationAndEnchantFixture.HasEnchantment(picked, "GBL_999e"));

			CardPlayTestHelper.EndTurn(game);
			Assert.True(picked.Zone is GraveyardZone);
			Assert.False(LocationAndEnchantFixture.IsTemporary(picked));
		}

		[Fact]
		public void Temporary_PlayedCard_LosesTheMark_AndIsNotDiscarded()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GIFT_02"));
			int frostbolt = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == "CS2_024");
			IPlayable picked = CardPlayTestHelper.Pick(game, frostbolt);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, picked, enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.False(LocationAndEnchantFixture.IsTemporary(picked));
		}

		[Fact]
		public void Temporary_DiscardTriggersTheCardsOwnDiscardEffect()
		{
			// Hand of Gul'dan: "When you play or discard this, draw 3 cards."
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, "BT_300");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TLC_451"));
			int hog = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == "BT_300");
			CardPlayTestHelper.Pick(game, hog);
			IPlayable drawn = deck[4];
			Assert.True(drawn.Zone is HandZone);
			Assert.True(LocationAndEnchantFixture.IsTemporary(drawn));
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.EndTurn(game);
			Assert.True(drawn.Zone is GraveyardZone);
			Assert.Equal(hand - 1 + 3, game.Player1.HandZone.Count);
		}

		// ---------------- TLC_451 Cursed Catacombs ----------------

		[Fact]
		public void CursedCatacombs_DiscoversAnotherCardFromYourDeck_DrawingTheOriginal()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, MinionPlayFixture.Mech);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TLC_451"));
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(new[] { MinionPlayFixture.Croc, MinionPlayFixture.Yeti, MinionPlayFixture.Mech }.OrderBy(i => i), choices.Select(c => c.Id).OrderBy(i => i));
			int yeti = choices.ToList().FindIndex(c => c.Id == MinionPlayFixture.Yeti);
			CardPlayTestHelper.Pick(game, yeti);
			Assert.True(deck[0].Zone is HandZone);
			Assert.True(LocationAndEnchantFixture.IsTemporary(deck[0]));
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TOY_916 Sketch Artist ----------------

		[Fact]
		public void SketchArtist_DrawsAShadowSpell_AndGetsATemporaryCopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_234", MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "TOY_916");
			Assert.True(deck[0].Zone is HandZone);
			Assert.False(LocationAndEnchantFixture.IsTemporary(deck[0]));
			IPlayable copy = Assert.Single(game.Player1.HandZone, p => p != deck[0]);
			Assert.Equal("CS2_234", copy.Card.Id);
			Assert.True(LocationAndEnchantFixture.IsTemporary(copy));
		}

		// ---------------- GIFT_03/06/07/10/11 ----------------

		[Theory]
		[InlineData("GIFT_03", CardClass.HUNTER, "BRM_013", "EX1_617", "EX1_537")]
		[InlineData("GIFT_06", CardClass.SHAMAN, "EX1_259", "EX1_246", "CS2_046")]
		[InlineData("GIFT_07", CardClass.WARRIOR, "CS2_108", "EX1_606", "EX1_407")]
		[InlineData("GIFT_10", CardClass.DRUID, "OG_047", "CS2_013", "CS2_012")]
		[InlineData("GIFT_11", CardClass.WARLOCK, "EX1_302", "EX1_309", "EX1_312")]
		public void HeroGifts_DiscoverATemporaryClassicSpell(string id, CardClass cls, string a, string b, string c)
		{
			Game game = LocationAndEnchantFixture.NewGame(cls);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, id));
			Assert.Equal(new[] { a, b, c }.OrderBy(i => i), CardPlayTestHelper.ChoiceCards(game).Select(x => x.Id).OrderBy(i => i));
			IPlayable picked = CardPlayTestHelper.Pick(game, 2);
			Assert.True(LocationAndEnchantFixture.IsTemporary(picked));
		}

		// ---------------- TTN_742 Celestial Projectionist ----------------

		[Fact]
		public void CelestialProjectionist_AddsATemporaryCopyOfAFriendlyMinion()
		{
			Game game = LocationAndEnchantFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Croc);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TTN_742"), yeti);
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal(MinionPlayFixture.Yeti, copy.Card.Id);
			Assert.True(LocationAndEnchantFixture.IsTemporary(copy));
		}

		[Fact]
		public void CelestialProjectionist_CannotTargetEnemyMinions()
		{
			Game game = LocationAndEnchantFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Croc);
			IPlayable card = CardPlayTestHelper.Hand(game, "TTN_742");
			Assert.Null(CardPlayTestHelper.PlayOption(game, card, enemy));
		}

		// ---------------- TOY_307 Sweetened Snowflurry ----------------

		[Fact]
		public void SweetenedSnowflurry_GetsTwoTemporaryFrostSpells_AndItsMini()
		{
			Game game = LocationAndEnchantFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "TOY_307");
			List<IPlayable> spells = game.Player1.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToList();
			Assert.Equal(2, spells.Count);
			Assert.All(spells, s =>
			{
				Assert.Equal(3, s.Card[GameTag.SPELL_SCHOOL]);
				Assert.True(LocationAndEnchantFixture.IsTemporary(s));
			});
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "TOY_307t"));
		}

		[Fact]
		public void SweetenedSnowflurryMini_GetsTwoTemporaryFrostSpells()
		{
			Game game = LocationAndEnchantFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "TOY_307t");
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card[GameTag.SPELL_SCHOOL] == 3 && LocationAndEnchantFixture.IsTemporary(p)));
		}

		// ---------------- BT_006 Evocation ----------------

		[Fact]
		public void Evocation_FillsYourHandWithTemporaryMageSpells()
		{
			Game game = LocationAndEnchantFixture.NewGame();
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_006"));
			Assert.Equal(10, game.Player1.HandZone.Count);
			List<IPlayable> spells = game.Player1.HandZone.Where(p => p.Card.Id != MinionPlayFixture.Yeti).ToList();
			Assert.Equal(9, spells.Count);
			Assert.All(spells, s =>
			{
				Assert.Equal(CardType.SPELL, s.Card.Type);
				Assert.Equal(CardClass.MAGE, s.Card.Class);
				Assert.True(LocationAndEnchantFixture.IsTemporary(s));
			});
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		// ---------------- DMF_225 Throw Glaive ----------------

		[Fact]
		public void ThrowGlaive_KillingTheMinion_AddsATemporaryCopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DMF_225"), raider);
			Assert.True(raider.IsDead || raider.Zone is GraveyardZone);
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("DMF_225", copy.Card.Id);
			Assert.True(LocationAndEnchantFixture.IsTemporary(copy));
		}

		[Fact]
		public void ThrowGlaive_SurvivingMinion_NoCopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "DMF_225"), yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- MIS_104 Wilderness Pack ----------------

		[Fact]
		public void WildernessPack_AddsFiveTemporaryBeasts()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_104"));
			Assert.Equal(5, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.MINION, p.Card.Type);
				Assert.True(p.Card.IsRace(Race.BEAST));
				Assert.True(LocationAndEnchantFixture.IsTemporary(p));
			});
		}

		// ---------------- TID_707 Submerged Spacerock ----------------

		[Fact]
		public void SubmergedSpacerock_Deathrattle_AddsTwoTemporaryArcaneMageSpells()
		{
			Game game = LocationAndEnchantFixture.NewGame();
			Minion rock = CardPlayTestHelper.Board(game.Player1, "TID_707");
			FixtureGameBuilder.Kill(game, rock);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardClass.MAGE, p.Card.Class);
				Assert.Equal(1, p.Card[GameTag.SPELL_SCHOOL]);
				Assert.True(LocationAndEnchantFixture.IsTemporary(p));
			});
		}

		// ---------------- TLC_450 Spelunker ----------------

		[Fact]
		public void Spelunker_NextTemporaryCardCostsTwoLess_Once()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "TLC_450");
			Assert.Equal(4, fireball.Cost);

			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GIFT_02"));
			IPlayable first = CardPlayTestHelper.Pick(game, CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == "CS2_029"));
			Assert.Equal(2, first.Cost);
			CardPlayTestHelper.Play(game, first, game.Player2.Hero);

			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "GIFT_02"));
			IPlayable second = CardPlayTestHelper.Pick(game, CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == "CS2_029"));
			Assert.Equal(4, second.Cost);
		}

		// ---------------- WORK_007 Deadline ----------------

		[Fact]
		public void Deadline_DestroysAMinion()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WORK_007"), yeti);
			Assert.True(yeti.Zone is GraveyardZone);
		}

		[Fact]
		public void Deadline_IsTemporary_DrawnCopyIsDiscardedAtEndOfTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player2, MinionPlayFixture.Yeti, "WORK_007");
			CardPlayTestHelper.EndTurn(game);
			Assert.True(deck[1].Zone is HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(deck[1].Zone is GraveyardZone);
		}

		// ---------------- TLC_449 Bloodpetal Biome ----------------

		[Fact]
		public void BloodpetalBiome_DiscoversATemporaryOneCostMinion()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			Location biome = LocationAndEnchantFixture.PlayLocation(game, "TLC_449");
			LocationAndEnchantFixture.Activate(game, biome);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(1, c.Cost);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.True(LocationAndEnchantFixture.IsTemporary(picked));
			Assert.Equal(1, biome.Durability);
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION);
		}
	}
}
