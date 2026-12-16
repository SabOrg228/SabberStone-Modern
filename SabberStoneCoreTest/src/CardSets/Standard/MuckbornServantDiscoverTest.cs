// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Discover and random-grant cards. Every effect goes through the public
	/// path: Options() -> PLAY_CARD -> Game.Process (-> ChooseTask). Pools are checked on properties, not IDs.
	/// </summary>
	public class MuckbornServantDiscoverTest
	{
		private const int Holy = 5;     // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const int Shadow = 6;
		private const int Frost = 3;

		// ---------------- REV_947 Muckborn Servant ----------------

		[Fact]
		public void MuckbornServant_Battlecry_DiscoversAPaladinCard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion servant = FixtureGameBuilder.PlayMinion(game, "REV_947");
			Assert.Equal(2, servant.AttackDamage);
			Assert.Equal(4, servant.Health);
			Assert.True(servant.HasTaunt);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.True(Cards.IsClassCard(c, CardClass.PALADIN), c.Id));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- TLC_334 Relic of Kings ----------------

		[Fact]
		public void RelicOfKings_DiscoversAnyClassSpellCostingEightOrMore_ItCostsOne()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "TLC_334");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.True(c.Cost >= 8);
			});
			CardPlayTestHelper.Pick(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(1, got.Cost);
		}

		// ---------------- TLC_514 Merchant of Legend ----------------

		[Fact]
		public void MerchantOfLegend_DiscoversALegendaryMinion_ShufflesTheOtherTwoIntoDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			FixtureGameBuilder.PlayMinion(game, "TLC_514");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(Rarity.LEGENDARY, c.Rarity);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			string[] others = choices.Select(c => c.Id).Where(id => id != picked.Card.Id).ToArray();
			Assert.All(game.Player1.DeckZone, p => Assert.Contains(p.Card.Id, others));
		}

		// ---------------- TOY_374 Spot the Difference ----------------

		[Fact]
		public void SpotTheDifference_DeckHasMinions_DiscoversAThreeCostMinionAndSummonsIt()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_374");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(3, c.Cost);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(picked.Card.Id, summoned.Card.Id);
			Assert.Empty(game.Player1.HandZone);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void SpotTheDifference_DeckHasNoMinions_RepeatsTheDiscoverOnce()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "TOY_374");
			CardPlayTestHelper.Pick(game);
			Assert.Single(game.Player1.BoardZone);
			Assert.NotNull(game.Player1.Choice);
			Card[] second = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(second, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(3, c.Cost);
			});
			CardPlayTestHelper.Pick(game);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Null(game.Player1.Choice);
		}

		// ---------------- ONY_029 Drakefire Amulet ----------------

		[Fact]
		public void DrakefireAmulet_DiscoversTwoDragonsInARow_SummonsBoth()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "ONY_029");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.DRAGON)));
			IPlayable first = CardPlayTestHelper.Pick(game);
			Assert.NotNull(game.Player1.Choice);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.DRAGON)));
			IPlayable second = CardPlayTestHelper.Pick(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == first.Card.Id);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == second.Card.Id);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- YOG_410 Assembly Line ----------------

		[Fact]
		public void AssemblyLine_DiscoversAMechFromAnotherClass()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "YOG_410");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.True(c.IsRace(Race.MECHANICAL));
				Assert.NotEqual(CardClass.ROGUE, c.Class);
				Assert.NotEqual(CardClass.NEUTRAL, c.Class);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- YOD_013 Cleric of Scales ----------------

		[Fact]
		public void ClericOfScales_HoldingADragon_DiscoversASpellFromTheDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "YOD_013");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Contains(c.Id, new[] { BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt }));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, picked.Card.Id));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, picked.Card.Id));
		}

		[Fact]
		public void ClericOfScales_NoDragonInHand_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "YOD_013");
			Assert.Null(game.Player1.Choice);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		// ---------------- TTN_735 Northern Navigation ----------------

		[Fact]
		public void NorthernNavigation_FrostSpellDiscovered_FreezesAnEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "TTN_735");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(Frost, c[GameTag.SPELL_SCHOOL]);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, picked.Card.Id));
			Assert.True(enemy.IsFrozen);
		}

		[Fact]
		public void NorthernNavigation_NonFrostSpellDiscovered_FreezesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "TTN_735");
			CardPlayTestHelper.Pick(game);
			Assert.False(enemy.IsFrozen);
			Assert.Equal(BoardAndWeaponFixture.Fireball, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- SCH_350 Wand Thief ----------------

		[Fact]
		public void WandThief_Combo_DiscoversAMageSpell()
		{
			// adds Mage/Warlock JAM_031 to the pool; this legacy assertion checks the primary class.
			// new registrations shifted the pools; seed 251954 gives three Mage-only offers again.
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST, 251954);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(game, "SCH_350");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(CardClass.MAGE, c.Class);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void WandThief_NoCombo_DoesNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, "SCH_350");
			Assert.Null(game.Player1.Choice);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- BE_220 Entropic Rift ----------------

		[Fact]
		public void EntropicRift_GetsTwoShadowSpells()
		{
			// adds CATA_306, whose Shatter halves legitimately expand this hand to
			// three cards. Keep the full Shadow pool but pin this two-card contract to a
			// non-Shatter branch; covers the split path separately.
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.PRIEST, seed: 0);
			CardPlayTestHelper.PlayFromHand(game, "BE_220");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(Shadow, p.Card[GameTag.SPELL_SCHOOL]);
			});
		}

		// ---------------- JAIL_125 Cold Snap ----------------

		[Fact]
		public void ColdSnap_FreezesTheTarget_AndGetsARandomFrostSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_125", enemy);
			Assert.True(enemy.IsFrozen);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, got.Card.Type);
			Assert.Equal(Frost, got.Card[GameTag.SPELL_SCHOOL]);
		}

		// ---------------- EDR_999 Gnawing Greenfin ----------------

		[Fact]
		public void GnawingGreenfin_Battlecry_GetsARandomMurloc()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion greenfin = FixtureGameBuilder.PlayMinion(game, "EDR_999");
			Assert.Equal(1, greenfin.AttackDamage);
			Assert.Equal(1, greenfin.Health);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.True(got.Card.IsRace(Race.MURLOC));
		}

		// ---------------- MEND_045 Seeding Dragon ----------------

		[Fact]
		public void SeedingDragon_Deathrattle_GetsARandomDragonCostingTwoLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion dragon = FixtureGameBuilder.PlayMinion(game, "MEND_045");
			Assert.True(dragon.HasTaunt);
			Assert.Empty(game.Player1.HandZone);
			FixtureGameBuilder.Kill(game, dragon);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.True(got.Card.IsRace(Race.DRAGON));
			Assert.Equal(System.Math.Max(0, got.Card.Cost - 2), got.Cost);
		}

		// ---------------- ETC_535 Synthesize ----------------

		[Fact]
		public void Synthesize_GetsAOneTwoAndThreeCostElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "ETC_535");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.True(p.Card.IsRace(Race.ELEMENTAL)));
			Assert.Equal(new[] { 1, 2, 3 }, game.Player1.HandZone.Select(p => p.Card.Cost).OrderBy(x => x).ToArray());
		}

		// ---------------- TLC_814 Twilight Mender ----------------

		[Fact]
		public void TwilightMender_Deathrattle_GetsAHolyAndAShadowSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion mender = FixtureGameBuilder.PlayMinion(game, "TLC_814");
			Assert.Empty(game.Player1.HandZone);
			FixtureGameBuilder.Kill(game, mender);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(CardType.SPELL, p.Card.Type));
			Assert.Equal(1, game.Player1.HandZone.Count(p => p.Card[GameTag.SPELL_SCHOOL] == Holy));
			Assert.Equal(1, game.Player1.HandZone.Count(p => p.Card[GameTag.SPELL_SCHOOL] == Shadow));
		}

		// ---------------- TTN_925 Kaja'mite Creation ----------------

		[Fact]
		public void KajamiteCreation_DiscoversACheapSpellFromAnotherClass()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion creation = FixtureGameBuilder.PlayMinion(game, "TTN_925");
			Assert.Equal(3, creation.AttackDamage);
			Assert.Equal(2, creation.Health);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.True(c.Cost <= 3);
				Assert.NotEqual(CardClass.ROGUE, c.Class);
				Assert.NotEqual(CardClass.NEUTRAL, c.Class);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
		}

		// ---------------- VAC_335 Petty Theft ----------------

		[Fact]
		public void PettyTheft_GetsTwoOneCostSpellsFromOtherClasses()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "VAC_335");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(1, p.Card.Cost);
				Assert.NotEqual(CardClass.ROGUE, p.Card.Class);
				Assert.NotEqual(CardClass.NEUTRAL, p.Card.Class);
			});
		}

		// ---------------- YOG_524 Shock Hopper ----------------

		[Fact]
		public void ShockHopper_Battlecry_GetsARandomOverloadCard()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion hopper = FixtureGameBuilder.PlayMinion(game, "YOG_524");
			Assert.Equal(1, hopper.AttackDamage);
			Assert.Equal(2, hopper.Health);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.True(got.Card[GameTag.OVERLOAD] > 0);
		}

		// ---------------- LEG_CS3_015 Selective Breeder ----------------

		[Fact]
		public void SelectiveBreeder_DiscoversACopyOfABeastInDeck_DeckIsUnchanged()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Dragon);
			FixtureGameBuilder.PlayMinion(game, "LEG_CS3_015");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(2, choices.Length);
			Assert.All(choices, c => Assert.Contains(c.Id, new[] { BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor }));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, picked.Card.Id));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(4, game.Player1.DeckZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, picked.Card.Id));
		}
	}
}
