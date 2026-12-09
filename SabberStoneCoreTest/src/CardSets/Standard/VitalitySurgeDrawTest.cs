// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Draw cards. Every effect goes through the public path:
	/// Options() -> PLAY_CARD -> Game.Process. The deck is explicit (CardPlayTestHelper.Deck: the last id is on top).
	/// </summary>
	public class VitalitySurgeDrawTest
	{
		private const int Frost = 3;    // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const int Nature = 4;
		private const int Holy = 5;
		private const int Shadow = 6;

		private const string Ogre = "CS2_200";          // Boulderfist Ogre 6/7, 6 mana
		private const string Infernal = "CS2_064";      // Dread Infernal 6/6, 6 mana, Demon
		private const string Annoyotron = "GVG_085";    // 1/2, 2 mana, Mech
		private const string Sheep = "GVG_076";         // Explosive Sheep 1/1, 2 mana, Mech + Beast
		private const string HolyLight = "CS2_089";     // Holy spell, 2 mana
		private const string ShadowPain = "CS2_234";    // Shadow spell, 2 mana
		private const string Wrath = "EX1_154";         // Nature spell, 2 mana

		private static bool InHand(Controller c, string id) => c.HandZone.Any(p => p.Card.Id == id);

		// ---------------- AV_213 Vitality Surge ----------------

		[Fact]
		public void VitalitySurge_DrawsAMinion_HealsTheHeroByItsCost()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "AV_213");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, drawn.Card.Id);
			Assert.Equal(24, game.Player1.Hero.Health);
		}

		[Fact]
		public void VitalitySurge_NoMinionInDeck_DrawsAndHealsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "AV_213");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(20, game.Player1.Hero.Health);
		}

		// ---------------- AV_328 Spirit Guide ----------------

		[Fact]
		public void SpiritGuide_Deathrattle_DrawsAHolySpellAndAShadowSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball, ShadowPain, HolyLight);
			Minion guide = CardPlayTestHelper.Board(game.Player1, "AV_328");
			FixtureGameBuilder.Kill(game, guide);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.True(InHand(game.Player1, HolyLight));
			Assert.True(InHand(game.Player1, ShadowPain));
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void SpiritGuide_Deathrattle_NoShadowSpell_DrawsOnlyTheHolyOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball, HolyLight);
			Minion guide = CardPlayTestHelper.Board(game.Player1, "AV_328");
			FixtureGameBuilder.Kill(game, guide);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(HolyLight, drawn.Card.Id);
		}

		// ---------------- CATA_570 Morchok ----------------

		[Fact]
		public void Morchok_DrawnCardCostsZero_ExcessReductionCarriesToTheNextDraws()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "CATA_570");
			// 10 off the first Yeti (4 -> 0, excess 6), 6 off the second (excess 2), 2 off the third (4 -> 2).
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(new[] { 0, 0, 2 }, game.Player1.HandZone.Select(p => p.Cost).OrderBy(x => x).ToArray());
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		// ---------------- DMF_113 Free Admission ----------------

		[Fact]
		public void FreeAdmission_BothDemons_CostTwoLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, Infernal, Infernal);
			CardPlayTestHelper.PlayFromHand(game, "DMF_113");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(4, p.Cost));
		}

		[Fact]
		public void FreeAdmission_OnlyOneDemon_NoReduction()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti, Infernal);
			CardPlayTestHelper.PlayFromHand(game, "DMF_113");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(6, game.Player1.HandZone.Single(p => p.Card.Id == Infernal).Cost);
			Assert.Equal(4, game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Yeti).Cost);
		}

		// ---------------- EDR_817 Sanguine Infestation ----------------

		[Fact]
		public void SanguineInfestation_DrawsTwo_SummonsTwoLeeches()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "EDR_817");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Contains("Leech", m.Card.Name);
				Assert.Equal(0, m.AttackDamage);
				Assert.Equal(2, m.Health);
			});
		}

		// ---------------- EDR_950 Sharp-Eyed Lookout ----------------

		[Fact]
		public void SharpEyedLookout_DrawnCardCostsOneLessThisTurnOnly()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "EDR_950");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, drawn.Card.Id);
			Assert.Equal(3, drawn.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, drawn.Cost);
		}

		// ---------------- ETC_384 Spread the Word ----------------

		[Fact]
		public void SpreadTheWord_NoHeroAttack_CostsFourAndDrawsTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.PlayFromHand(game, "ETC_384");
			Assert.Equal(mana - 4, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void SpreadTheWord_WeaponAttackInHand_CostsOneLessPerAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "ETC_384");
			Assert.Equal(4, spell.Cost);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.WarAxe);     // hero Attack 3
			Assert.Equal(1, spell.Cost);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(mana - 1, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- JAIL_377 Holy Bola! ----------------

		[Fact]
		public void HolyBola_FirstCardCostsTwoOrLess_DrawsAnother()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_377");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void HolyBola_FirstCardCostsMoreThanTwo_DrawsOnlyOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_377");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, drawn.Card.Id);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- JAIL_882 R4T-C4TCH3R ----------------

		[Fact]
		public void RatCatcher_Battlecry_CopiesEverySpellInTheDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "JAIL_882");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(5, game.Player1.DeckZone.Count);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, BoardAndWeaponFixture.Frostbolt));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, BoardAndWeaponFixture.Fireball));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, BoardAndWeaponFixture.Yeti));
		}

		[Fact]
		public void RatCatcher_Deathrattle_DrawsOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion catcher = CardPlayTestHelper.Board(game.Player1, "JAIL_882");
			FixtureGameBuilder.Kill(game, catcher);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		// ---------------- JAM_036 Magatha, Bane of Music ----------------

		[Fact]
		public void Magatha_DrawsFive_SpellsGoToTheOpponent()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "JAM_036");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(BoardAndWeaponFixture.Yeti, p.Card.Id));
			Assert.Equal(0, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player2.HandZone.Count);
			Assert.True(InHand(game.Player2, BoardAndWeaponFixture.Frostbolt));
			Assert.True(InHand(game.Player2, BoardAndWeaponFixture.Fireball));
		}

		/// <summary>
		/// Finding: the given-away spell left the hand without a zone, a hand aura kept its id,
		/// and the clone (which drops zoneless entities) threw KeyNotFoundException in Aura.ToString while hashing.
		/// </summary>
		[Fact]
		public void Magatha_SpellGivenAwayUnderAHandAura_ClonedGameHashesTheSame()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EX1_608"); // Sorcerer's Apprentice: your spells cost (1) less
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "JAM_036");
			Assert.True(InHand(game.Player2, BoardAndWeaponFixture.Frostbolt));
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}

		[Fact]
		public void Magatha_NoSpellsDrawn_OpponentGetsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "JAM_036");
			Assert.Equal(5, game.Player1.HandZone.Count);
			Assert.Empty(game.Player2.HandZone);
		}

		// ---------------- RLK_553 Prescience ----------------

		[Fact]
		public void Prescience_OneDrawnMinionCostsFiveOrMore_SummonsOneTauntSpirit()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.PlayFromHand(game, "RLK_553");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Minion spirit = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, spirit.AttackDamage);
			Assert.Equal(3, spirit.Health);
			Assert.True(spirit.HasTaunt);
		}

		[Fact]
		public void Prescience_BothDrawnMinionsCostFiveOrMore_SummonsTwoSpirits()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, Ogre, BoardAndWeaponFixture.Dragon);
			CardPlayTestHelper.PlayFromHand(game, "RLK_553");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.True(m.HasTaunt));
		}

		// ---------------- TIME_031 RAFAAM LADDER!! ----------------

		[Fact]
		public void RafaamLadder_DrawsThreeCardsOfDifferentCosts()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "TIME_031");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(3, game.Player1.HandZone.Select(p => p.Card.Cost).Distinct().Count());
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		// ---------------- TIME_037 Disciple of the Dove ----------------

		[Fact]
		public void DiscipleOfTheDove_DrawsAMinion_MinionsInHandGetTwoHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "TIME_037");
			Assert.Equal(3, game.Player1.HandZone.Count);
			var yeti = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Yeti);
			var croc = (Minion)game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Equal(7, yeti.Health);
			Assert.Equal(5, croc.Health);
			Assert.Equal(1, game.Player1.DeckZone.Count);
		}

		// ---------------- TLC_231 Story of Barnabus ----------------

		[Fact]
		public void StoryOfBarnabus_DrawnMinionHasFiveAttack_GetsHealthAndHeroGainsArmor()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, Ogre);
			CardPlayTestHelper.PlayFromHand(game, "TLC_231");
			var ogre = (Minion)Assert.Single(game.Player1.HandZone);
			Assert.Equal(12, ogre.Health);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void StoryOfBarnabus_DrawnMinionHasLessAttack_NoBonus()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_231");
			var yeti = (Minion)Assert.Single(game.Player1.HandZone);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		// ---------------- TSC_608 Abyssal Depths ----------------

		[Fact]
		public void AbyssalDepths_DrawsTheTwoLowestCostMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Senjin, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "TSC_608");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Wisp));
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Croc));
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		// ---------------- TSC_055 Seafloor Gateway ----------------

		[Fact]
		public void SeafloorGateway_DrawsAMech_MechsInHandCostOneLess()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Hand(game, Annoyotron);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, Sheep);
			CardPlayTestHelper.PlayFromHand(game, "TSC_055");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.True(InHand(game.Player1, Sheep));
			Assert.Equal(1, game.Player1.HandZone.Single(p => p.Card.Id == Annoyotron).Cost);
			Assert.Equal(1, game.Player1.HandZone.Single(p => p.Card.Id == Sheep).Cost);
			Assert.Equal(4, game.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Yeti).Cost);
		}

		// ---------------- VAC_513 Slippery Slope ----------------

		[Fact]
		public void SlipperySlope_FreezesTheTarget_DrawsForEachFrozenCharacter()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "VAC_513", yeti);
			Assert.True(yeti.IsFrozen);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void SlipperySlope_AlreadyFrozenCharacters_CountToo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion ours = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
			croc.IsFrozen = true;
			ours.IsFrozen = true;
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "VAC_513", yeti);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		// ---------------- WC_805 Frostweave Dungeoneer ----------------

		[Fact]
		public void FrostweaveDungeoneer_DrawsAFrostSpell_SummonsTwoFreezingElementals()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "WC_805");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(Frost, drawn.Card[GameTag.SPELL_SCHOOL]);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Minion[] elementals = game.Player1.BoardZone.Where(m => m.Card.Id != "WC_805").ToArray();
			Assert.Equal(2, elementals.Length);
			Assert.All(elementals, m =>
			{
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.Equal(1, m[GameTag.FREEZE]);
			});
		}

		[Fact]
		public void FrostweaveDungeoneer_DrawsANonFrostSpell_SummonsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.PlayMinion(game, "WC_805");
			Assert.Single(game.Player1.HandZone);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- WC_005 Primal Dungeoneer ----------------

		[Fact]
		public void PrimalDungeoneer_DrawsANatureSpell_AlsoDrawsAnElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Elemental, Wrath);
			FixtureGameBuilder.PlayMinion(game, "WC_005");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.True(InHand(game.Player1, Wrath));
			Assert.True(InHand(game.Player1, BoardAndWeaponFixture.Elemental));
			Assert.Equal(Nature, game.Player1.HandZone.Single(p => p.Card.Id == Wrath).Card[GameTag.SPELL_SCHOOL]);
		}

		[Fact]
		public void PrimalDungeoneer_DrawsANonNatureSpell_NoElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Elemental, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.PlayMinion(game, "WC_005");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Fireball, drawn.Card.Id);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- WW_344 Hi Ho Silverwing ----------------

		[Fact]
		public void HiHoSilverwing_Deathrattle_DrawsAHolySpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt, HolyLight);
			Minion silverwing = CardPlayTestHelper.Board(game.Player1, "WW_344");
			FixtureGameBuilder.Kill(game, silverwing);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(HolyLight, drawn.Card.Id);
			Assert.Equal(Holy, drawn.Card[GameTag.SPELL_SCHOOL]);
		}

		[Fact]
		public void HiHoSilverwing_Deathrattle_NoHolySpellInDeck_DrawsNothing()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			Minion silverwing = CardPlayTestHelper.Board(game.Player1, "WW_344");
			FixtureGameBuilder.Kill(game, silverwing);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- WW_027 Trusty Companion ----------------

		[Fact]
		public void TrustyCompanion_MinionWithAType_GetsStats_AndDrawsOneOfThatType()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Elemental);
			CardPlayTestHelper.PlayFromHand(game, "WW_027", croc);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(6, croc.Health);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Raptor, drawn.Card.Id);
		}

		[Fact]
		public void TrustyCompanion_MinionWithoutAType_OnlyGetsStats()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.PlayFromHand(game, "WW_027", yeti);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(8, yeti.Health);
			Assert.Empty(game.Player1.HandZone);
		}
	}
}
