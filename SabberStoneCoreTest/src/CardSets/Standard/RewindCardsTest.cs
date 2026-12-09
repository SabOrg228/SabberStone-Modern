// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Actions;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// the Rewind cards on top of the mechanism (<see cref="RewindTest"/>). A card says what it
	/// does once; here each one is played from hand through Options() -> Game.Process, is checked to offer Keep / Rewind
	/// and to leave the state its text promises.
	/// </summary>
	public class RewindCardsTest
	{
		private const string WarGolem = "CS2_186";   // 7/7
		private const string LeperGnome = "EX1_029"; // 2/1, Deathrattle: 2 damage to the enemy hero
		private const int HolySchool = 5, NatureSchool = 4;
		private const GameTag GiftSlot = (GameTag)90064;

		private static readonly string[] Timelines = { RewindMechanics.KeepId, RewindMechanics.RewindId };

		private const int WormholeSeed = 251953;   // the pool shift made seed 251952 pick Gorishi Tunneler (double damage to heroes)

		private static Game NewGame(CardClass p1 = CardClass.MAGE) => FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);

		private static void AssertTimelineChoice(Game game) =>
			Assert.Equal(Timelines, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray());

		private static void Keep(Game game) => Assert.Equal(RewindMechanics.KeepId, CardPlayTestHelper.Pick(game, 0).Card.Id);

		private static void Rewind(Game game) => Assert.Equal(RewindMechanics.RewindId, CardPlayTestHelper.Pick(game, 1).Card.Id);

		/// <summary>Plays <paramref name="id"/> from hand and checks that Keep / Rewind is offered.</summary>
		private static IPlayable PlayRewind(Game game, string id)
		{
			IPlayable card = CardPlayTestHelper.PlayFromHand(game, id);
			AssertTimelineChoice(game);
			return card;
		}

		private static int Damage(params ICharacter[] targets) => targets.Sum(t => t.Damage);

		private static Minion[] MinionsMadeBy(Game game, IPlayable source) =>
			game.Player1.BoardZone.Where(m => m[GameTag.DISPLAYED_CREATOR] == source.Id).ToArray();

		// ---------------- TIME_001 Chrono Daggers ----------------

		[Fact]
		public void ChronoDaggers_ThreeKnivesOfTwo_AtRandomEnemies()
		{
			Game game = NewGame(CardClass.ROGUE);
			Minion golem = CardPlayTestHelper.Board(game.Player2, WarGolem);
			IPlayable daggers = CardPlayTestHelper.Hand(game, "TIME_001");
			Assert.Equal(3, daggers.Cost);
			CardPlayTestHelper.Play(game, daggers);
			AssertTimelineChoice(game);
			Assert.Equal(6, Damage(game.Player2.Hero, golem));
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void ChronoDaggers_OnlyTheHeroBehind_TakesAllThreeKnives()
		{
			Game game = NewGame(CardClass.ROGUE);
			PlayRewind(game, "TIME_001");
			Assert.Equal(6, game.Player2.Hero.Damage);
		}

		[Fact]
		public void ChronoDaggers_Rewind_ReplaysTheKnivesInsteadOfAddingThem()
		{
			Game game = NewGame(CardClass.ROGUE);
			Minion golem = CardPlayTestHelper.Board(game.Player2, WarGolem);
			PlayRewind(game, "TIME_001");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Minion again = Assert.Single(game.Player2.BoardZone);
			Assert.Equal(6, Damage(game.Player2.Hero, again));
			Assert.Equal(3, game.Player1.UsedMana);
		}

		// ---------------- TIME_002 Aeon Wizard ----------------

		[Fact]
		public void AeonWizard_GetsTwoSpellsOfYourClass()
		{
			Game game = NewGame(CardClass.PRIEST);
			IPlayable wizard = CardPlayTestHelper.Hand(game, "TIME_002");
			CardPlayTestHelper.Play(game, wizard);
			AssertTimelineChoice(game);
			var body = Assert.IsType<Minion>(wizard);
			Assert.Equal(3, body.AttackDamage);
			Assert.Equal(5, body.Health);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(CardClass.PRIEST, p.Card.Class);
			});
			Assert.Equal(5, game.Player1.UsedMana);
		}

		[Fact]
		public void AeonWizard_Rewind_StillTwoSpells()
		{
			Game game = NewGame(CardClass.PRIEST);
			PlayRewind(game, "TIME_002");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal(CardClass.PRIEST, p.Card.Class));
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- TIME_003 Portal Vanguard ----------------

		[Fact]
		public void PortalVanguard_DrawsAMinionFromTheDeck_GivesItTwoTwo()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", MinionPlayFixture.Yeti, "CS2_029");   // Fireball, Yeti, Fireball
			PlayRewind(game, "TIME_003");
			var drawn = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal(MinionPlayFixture.Yeti, drawn.Card.Id);
			Assert.Equal(6, drawn.AttackDamage);
			Assert.Equal(7, drawn.Health);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(drawn, "TIME_003e"));
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void PortalVanguard_NoMinionInTheDeck_DrawsNothing()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029");
			PlayRewind(game, "TIME_003");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void PortalVanguard_Rewind_DrawsOnlyOnce()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, "CS2_120", "CS2_182");
			PlayRewind(game, "TIME_003");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			var drawn = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal(drawn.Card[GameTag.ATK] + 2, drawn.AttackDamage);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TIME_004 Conflux Crasher ----------------

		[Fact]
		public void ConfluxCrasher_DealsSevenToARandomEnemy()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			Minion golem = CardPlayTestHelper.Board(game.Player2, WarGolem);
			IPlayable crasher = CardPlayTestHelper.Hand(game, "TIME_004");
			Assert.Equal(7, crasher.Cost);
			CardPlayTestHelper.Play(game, crasher);
			AssertTimelineChoice(game);
			Assert.Equal(7, Damage(game.Player2.Hero, golem));
			Assert.Equal(7, game.Player1.UsedMana);
		}

		[Fact]
		public void ConfluxCrasher_Rewind_DoesNotDealTheDamageTwice()
		{
			Game game = NewGame(CardClass.DEMONHUNTER);
			PlayRewind(game, "TIME_004");
			Assert.Equal(7, game.Player2.Hero.Damage);
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(7, game.Player2.Hero.Damage);
			Assert.Equal(7, game.Player1.UsedMana);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- TIME_008 Bygone Doomspeaker ----------------

		[Fact]
		public void BygoneDoomspeaker_BothPlayersDiscardARandomCard()
		{
			Game game = NewGame(CardClass.WARLOCK);
			IPlayable mine = CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			IPlayable theirs = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti, game.Player2);
			PlayRewind(game, "TIME_008");
			Assert.True(DiscardFixture.Discarded(mine));
			Assert.True(DiscardFixture.Discarded(theirs));
			Assert.Empty(game.Player1.HandZone);
			Assert.Empty(game.Player2.HandZone);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void BygoneDoomspeaker_OnlyOneCardPerHand()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Croc);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti, game.Player2);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Raider, game.Player2);
			PlayRewind(game, "TIME_008");
			Assert.Equal(1, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player2.HandZone.Count);
		}

		[Fact]
		public void BygoneDoomspeaker_EmptyHands_DiscardsNothing()
		{
			Game game = NewGame(CardClass.WARLOCK);
			PlayRewind(game, "TIME_008");
			Assert.Empty(game.Player1.HandZone);
			Assert.Empty(game.Player2.HandZone);
		}

		[Fact]
		public void BygoneDoomspeaker_Discarded_TriggersHandOfGuldan_Once()
		{
			Game game = NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Hand(game, "BT_300");   // Hand of Gul'dan: when discarded, draw 3
			PlayRewind(game, "TIME_008");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		// ---------------- TIME_014 Instant Multiverse ----------------

		[Fact]
		public void InstantMultiverse_SummonsTwelveManaOfMinions_Overloads()
		{
			Game game = NewGame(CardClass.SHAMAN);
			IPlayable spell = CardPlayTestHelper.Hand(game, "TIME_014");
			Assert.Equal(6, spell.Cost);
			CardPlayTestHelper.Play(game, spell);
			AssertTimelineChoice(game);
			Minion[] summoned = MinionsMadeBy(game, spell);
			Assert.NotEmpty(summoned);
			// shifts the pool: a Colossal (TSC_962) is rolled, and its appendage is summoned by the Colossal,
			// not by the spell.
			int appendages = summoned.Sum(m => m.Card.ColossalAppendages.Count);
			Assert.Equal(System.Math.Min(7, summoned.Length + appendages), game.Player1.BoardZone.Count);
			int total = summoned.Sum(m => m.Card.Cost);
			Assert.True(total <= 12);
			if (!game.Player1.BoardZone.IsFull)
				Assert.Equal(12, total);
			Assert.Equal(3, game.Player1.OverloadOwed);
			Assert.Equal(6, game.Player1.UsedMana);
		}

		[Fact]
		public void InstantMultiverse_Rewind_SummonsOneSetOnly_OverloadsOnce()
		{
			Game game = NewGame(CardClass.SHAMAN);
			IPlayable spell = PlayRewind(game, "TIME_014");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			IPlayable replayed = game.IdEntityDic[spell.Id];
			Minion[] summoned = MinionsMadeBy(game, replayed);
			Assert.NotEmpty(summoned);
			Assert.Equal(summoned.Length, game.Player1.BoardZone.Count);
			Assert.True(summoned.Sum(m => m.Card.Cost) <= 12);
			Assert.Equal(3, game.Player1.OverloadOwed);
		}

		// ---------------- TIME_018 Mend the Timeline ----------------

		[Fact]
		public void MendTheTimeline_GetsTwoHolySpells_HealsTheirCosts()
		{
			Game game = NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 25;
			CardPlayTestHelper.PlayFromHand(game, "TIME_018");
			AssertTimelineChoice(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.Equal(HolySchool, p.Card[GameTag.SPELL_SCHOOL]);
			});
			int costs = game.Player1.HandZone.Sum(p => p.Cost);
			Assert.Equal(25 - costs, game.Player1.Hero.Damage);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void MendTheTimeline_Rewind_HealsOnlyTheNewSpells()
		{
			Game game = NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 25;
			PlayRewind(game, "TIME_018");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			// pool shift: a Shatter spell is shown as two halves in hand ;
			// it is still one of the two rewound spells.
			int halves = game.Player1.HandZone.Count(p => p.Card[GameTag.SHATTERED] == 1);
			Assert.True(game.Player1.HandZone.Count - halves / 2 == 2,
				string.Join(",", game.Player1.HandZone.Select(p => p.Card.Id)));
			// Both Shatter halves carry the full Cost of the original spell; the heal
			// counted the spell once, so drop one half per pair.
			int costs = game.Player1.HandZone.Sum(p => p.Cost)
				- game.Player1.HandZone.Where(p => p.Card[GameTag.SHATTERED] == 1).Sum(p => p.Cost) / 2;
			Assert.Equal(25 - costs, game.Player1.Hero.Damage);
		}

		// ---------------- TIME_033 Druid of Regrowth ----------------

		[Fact]
		public void DruidOfRegrowth_CastsTwoNatureSpells()
		{
			Assert.Equal(NatureSchool, Cards.FromId("CS2_013")[GameTag.SPELL_SCHOOL]);   // Wild Growth
			// Keep the full Wild Nature pool. This seed selects a predictable branch for
			// this exact-body contract; random-pool coverage remains in the follow-up tests.
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST, seed: 3);
			IPlayable druid = CardPlayTestHelper.Hand(game, "TIME_033");
			Assert.Equal(6, druid.Cost);
			CardPlayTestHelper.Play(game, druid);
			AssertTimelineChoice(game);
			// BoardAndWeaponFixture: TIME_218 joined the Nature pool and the seed now casts TTN_954 Cultivation (+2/+2 to your minions).
			int cultivations = game.IdEntityDic.Values.OfType<Spell>().Count(s => s.Controller == game.Player1 && s.Card.Id == "TTN_954");
			Assert.Equal(3 + 2 * cultivations, ((Minion)druid).AttackDamage);
			// Max Health: a random Nature spell may damage the Druid itself (TIME_702 Ebb and Flow joined the pool).
			Assert.Equal(5 + 2 * cultivations, ((Minion)druid).BaseHealth);
			Assert.True(CastNatureSpells(game) >= 2);
			Assert.Equal(6, game.Player1.UsedMana);
		}

		[Fact]
		public void DruidOfRegrowth_Rewind_CastsThemAgainFromTheSnapshot()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST, 251954);
			IPlayable druid = PlayRewind(game, "TIME_033");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Assert.True(CastNatureSpells(game) >= 2);
			// The snapshot's Druid was played again (a cast spell may add Druids of its own); a random spell may
			// destroy it (shifted the Nature pool: LOOT_064 copied it, AT_044 Mulch destroyed it), so it is
			// on the board or in the graveyard, never back in hand.
			IZone zone = game.IdEntityDic[druid.Id].Zone;
			Assert.True(zone == game.Player1.BoardZone || zone == game.Player1.GraveyardZone, zone?.ToString());
		}

		private static int CastNatureSpells(Game game) =>
			game.IdEntityDic.Values.OfType<Spell>()
				.Count(s => s.Controller == game.Player1 && s.Card[GameTag.SPELL_SCHOOL] == NatureSchool);

		// ---------------- TIME_034 Stadium Announcer ----------------

		[Fact]
		public void StadiumAnnouncer_BothEquipAWeapon_YoursGetsOneOne()
		{
			// the weapon pool gained SW_454, whose Attack is dynamic (Card[ATK] 0); seed 251953 equips static weapons.
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST, 251953);
			IPlayable announcer = CardPlayTestHelper.Hand(game, "TIME_034");
			Assert.Equal(4, announcer.Cost);
			CardPlayTestHelper.Play(game, announcer);
			AssertTimelineChoice(game);
			Weapon mine = Assert.IsType<Weapon>(game.Player1.Hero.Weapon);
			Weapon theirs = Assert.IsType<Weapon>(game.Player2.Hero.Weapon);
			Assert.Equal(mine.Card[GameTag.ATK] + 1, mine.AttackDamage);
			Assert.Equal(mine.Card[GameTag.DURABILITY] + 1, mine.Durability);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(mine, "TIME_034e"));
			Assert.Equal(theirs.Card[GameTag.ATK], theirs.AttackDamage);
			Assert.Equal(theirs.Card[GameTag.DURABILITY], theirs.Durability);
			Assert.False(LocationAndEnchantFixture.HasEnchantment(theirs, "TIME_034e"));
			Assert.Equal(4, game.Player1.UsedMana);
		}

		[Fact]
		public void StadiumAnnouncer_Rewind_EquipsOneWeaponEach_NotTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST, 251952);
			PlayRewind(game, "TIME_034");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Weapon mine = Assert.IsType<Weapon>(game.Player1.Hero.Weapon);
			Assert.NotNull(game.Player2.Hero.Weapon);
			Assert.Equal(mine.Card[GameTag.ATK] + 1, mine.AttackDamage);
			Assert.Equal(mine.Card[GameTag.DURABILITY] + 1, mine.Durability);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "TIME_034");
		}

		// ---------------- TIME_035 Time Machine ----------------

		[Fact]
		public void TimeMachine_IsAPlainSixSixTaunt_NotARewindCard()
		{
			Game game = NewGame(CardClass.MAGE);
			Minion machine = FixtureGameBuilder.PlayMinion(game, "TIME_035");
			Assert.Null(game.Player1.Choice);
			Assert.Equal(0, machine.Card[GameTag.REWIND]);
			Assert.True(machine.HasTaunt);
			Assert.Equal(6, machine.AttackDamage);
			Assert.Equal(6, machine.Health);
		}

		[Fact]
		public void TimeMachine_Deathrattle_GetsARandomRewindCard()
		{
			Game game = NewGame(CardClass.MAGE);
			Minion machine = FixtureGameBuilder.PlayMinion(game, "TIME_035");
			FixtureGameBuilder.Kill(game, machine);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.NotEqual(0, got.Card[GameTag.REWIND]);
		}

		// ---------------- TIME_433 Cease to Exist ----------------

		[Fact]
		public void CeaseToExist_SilencesThenDestroys_NoDeathrattle()
		{
			Game game = NewGame(CardClass.PRIEST);
			Minion gnome = CardPlayTestHelper.Board(game.Player2, LeperGnome);
			IPlayable spell = CardPlayTestHelper.Hand(game, "TIME_433");
			Assert.Equal(3, spell.Cost);
			CardPlayTestHelper.Play(game, spell);
			AssertTimelineChoice(game);
			Assert.True(gnome.Zone is GraveyardZone);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void CeaseToExist_DestroysExactlyOneOfTwoEnemyMinions()
		{
			Game game = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player2, WarGolem);
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			PlayRewind(game, "TIME_433");
			Assert.Single(game.Player2.BoardZone);
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void CeaseToExist_Rewind_StillDestroysOnlyOne()
		{
			Game game = NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player2, WarGolem);
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Croc);
			PlayRewind(game, "TIME_433");
			Assert.Equal(2, game.Player2.BoardZone.Count);
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(2, game.Player2.BoardZone.Count);
		}

		[Fact]
		public void CeaseToExist_NoEnemyMinion_DoesNothing()
		{
			Game game = NewGame(CardClass.PRIEST);
			PlayRewind(game, "TIME_433");
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		// ---------------- TIME_602 Wormhole ----------------

		[Fact]
		public void Wormhole_SummonsAThreeCostBeast_ItAttacksTheEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST, WormholeSeed);
			IPlayable spell = CardPlayTestHelper.Hand(game, "TIME_602");
			Assert.Equal(3, spell.Cost);
			CardPlayTestHelper.Play(game, spell);
			AssertTimelineChoice(game);
			Minion beast = Assert.Single(MinionsMadeBy(game, spell));
			Assert.Equal(3, beast.Card.Cost);
			Assert.True(beast.Card.IsRace(Race.BEAST));
			Assert.Equal(1, beast.NumAttacksThisTurn);
			Assert.Equal(beast.AttackDamage, game.Player2.Hero.Damage);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void Wormhole_WithAnEnemyMinion_AttacksOneOfTheTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST, WormholeSeed);
			Minion golem = CardPlayTestHelper.Board(game.Player2, WarGolem);
			IPlayable spell = PlayRewind(game, "TIME_602");
			Minion beast = game.IdEntityDic.Values.OfType<Minion>().Single(m => m[GameTag.DISPLAYED_CREATOR] == spell.Id);   // it may die in the attack
			Assert.Equal(1, beast.NumAttacksThisTurn);
			Assert.Equal(beast.AttackDamage, Damage(game.Player2.Hero, golem));
		}

		[Fact]
		public void Wormhole_Rewind_SummonsAndAttacksOnce()
		{
			Game game = NewGame(CardClass.HUNTER);
			PlayRewind(game, "TIME_602");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Minion beast = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(1, beast.NumAttacksThisTurn);
			Assert.Equal(beast.AttackDamage, game.Player2.Hero.Damage);
		}

		// ---------------- TIME_610 Shadows of Yesterday ----------------

		private static int BonusEffects(Minion m) =>
			new[]
			{
				m.HasDivineShield, m.HasTaunt, m.IsRush, m.HasWindfury, m.CantBeTargetedBySpells, m.Poisonous,
				m.HasLifeSteal, m[GameTag.REBORN] > 0
			}.Count(b => b);

		[Fact]
		public void ShadowsOfYesterday_SummonsFourShades_EachWithTwoBonusEffects()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			IPlayable spell = CardPlayTestHelper.Hand(game, "TIME_610");
			Assert.Equal(6, spell.Card.Cost);
			CardPlayTestHelper.Play(game, spell);
			AssertTimelineChoice(game);
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("TIME_610t2", m.Card.Id);
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(2, m.Health);
				Assert.Equal(2, BonusEffects(m));
			});
		}

		[Fact]
		public void ShadowsOfYesterday_Rewind_FourShadesNotEight()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			PlayRewind(game, "TIME_610");
			Rewind(game);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(2, BonusEffects(m)));
		}

		[Fact]
		public void ShadowsOfYesterday_SmallBoard_FillsWhatFits()
		{
			Game game = NewGame(CardClass.DEATHKNIGHT);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			PlayRewind(game, "TIME_610");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "TIME_610t2"));
		}

		// ---------------- CORE_EDR_004 / CORE_EDR_004_2026 Raptor Herald ----------------

		private static void AssertBeastDiscover(Game game)
		{
			Controller c = game.Player1;
			Assert.Equal(3, c.Choice.Choices.Count);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.True(card.IsRace(Race.BEAST));
			});
			Assert.All(c.Choice.Choices, id => Assert.InRange(game.IdEntityDic[id][GiftSlot], 1, 10));
		}

		[Theory]
		[InlineData("CORE_EDR_004")]
		[InlineData("CORE_EDR_004_2026")]
		public void RaptorHerald_DiscoversABeastWithADarkGift_ThenOffersKeepOrRewind(string id)
		{
			Game game = NewGame(CardClass.HUNTER);
			IPlayable herald = CardPlayTestHelper.Hand(game, id);
			Assert.Equal(3, herald.Cost);
			CardPlayTestHelper.Play(game, herald);
			Assert.Equal(4, ((Minion)herald).AttackDamage);
			Assert.Equal(2, ((Minion)herald).Health);
			AssertBeastDiscover(game);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Same(picked, Assert.Single(game.Player1.HandZone));
			Assert.Equal(1, picked[GameTag.HAS_DARK_GIFT]);
			AssertTimelineChoice(game);
			Assert.Equal(3, game.Player1.UsedMana);
		}

		[Fact]
		public void RaptorHerald_Rewind_UndoesThePickAndDiscoversAgainOnce()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EDR_004");
			CardPlayTestHelper.Pick(game);
			Assert.Single(game.Player1.HandZone);
			AssertTimelineChoice(game);
			Rewind(game);
			Assert.Empty(game.Player1.HandZone);
			AssertBeastDiscover(game);
			CardPlayTestHelper.Pick(game);
			Assert.Null(game.Player1.Choice);
			Assert.Single(game.Player1.HandZone);
			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void RaptorHerald_Kindred_TheBeastCostsOneLess()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Croc);   // Beast last turn
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EDR_004");
			ForceGift(game, "EDR_100t3");   // Bundled Up: +4 Health and Taunt, no cost change
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 1), picked.Cost);
		}

		[Fact]
		public void RaptorHerald_WithoutKindred_TheBeastCostsFull()
		{
			Game game = NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EDR_004");
			ForceGift(game, "EDR_100t3");
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.Cost, picked.Cost);
		}

		private static void ForceGift(Game game, string gift)
		{
			string[] gifts =
			{
				"EDR_100t", "EDR_100t1", "EDR_100t2", "EDR_100t3", "EDR_100t5",
				"EDR_100t6", "EDR_100t7", "EDR_100t8", "EDR_100t9", "EDR_100t13"
			};
			game.IdEntityDic[game.Player1.Choice.Choices[0]][GiftSlot] = System.Array.IndexOf(gifts, gift) + 1;
		}
	}
}
