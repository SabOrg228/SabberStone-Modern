// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// The rest of the subsystem tier. Every action goes through
	/// Options() -> Game.Process (CardPlayTestHelper/FixtureGameBuilder helpers); explicit decks and empty hands, 10 mana, Wild.
	/// </summary>
	public class SubsystemsTest
	{
		private const GameTag ExcavateTotal = (GameTag)90030;
		private const GameTag DarkGiftSlot = (GameTag)90064;

		private static int Damage(ICharacter c) => c[GameTag.DAMAGE];

		private static void Ability(Game g, Minion titan, int ability, ICharacter target = null)
		{
			PlayerTask option = g.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.TITAN_ABILITY &&
				o.Source == titan && o.ChooseOne == ability && (target == null || o.Target == target));
			Assert.NotNull(option);
			Assert.True(g.Process(option));
		}

		private static void KillWithFireball(Game g, Minion m)
		{
			IPlayable fireball = CardPlayTestHelper.Hand(g, "CS2_029", g.CurrentPlayer);
			CardPlayTestHelper.Play(g, fireball, m);
		}

		// ------------------------------------------------------------------
		// Excavate
		// ------------------------------------------------------------------

		[Fact]
		public void Shroomscavate_GivesDivineShield_AndExcavatesATreasure()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(g, "DEEP_018");
			Assert.Equal(2, spell.Cost);
			CardPlayTestHelper.Play(g, spell, yeti);

			Assert.True(yeti.HasDivineShield);
			Assert.Equal(1, g.Player1[ExcavateTotal]);
			Assert.Single(g.Player1.HandZone);
			Assert.Equal(2, g.Player1.UsedMana);
		}

		[Fact]
		public void BlastmageMiner_ExcavatesFirst_ThenOnePingPerCardInHand()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Hand(g, "CS2_182");
			CardPlayTestHelper.Hand(g, "CS2_182");
			FixtureGameBuilder.PlayMinion(g, "WW_426");

			// Two cards plus the treasure: three pings, the opponent has only the hero.
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.Equal(3, Damage(g.Player2.Hero));
			Assert.Equal(1, g.Player1[ExcavateTotal]);
		}

		[Fact]
		public void ReliquaryResearcher_CastsTwoMageSecrets_OnlyAfterTwoExcavates()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(g, "WW_432");
			Assert.Empty(g.Player1.SecretZone);

			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			FixtureGameBuilder.PlayMinion(g, "WW_432");

			Assert.Equal(2, g.Player1.SecretZone.Count);
			Assert.All(g.Player1.SecretZone, s => Assert.Equal(CardClass.MAGE, s.Card.Class));
			Assert.NotEqual(g.Player1.SecretZone[0].Card.Id, g.Player1.SecretZone[1].Card.Id);
		}

		[Fact]
		public void PileOfBones_ReturnsOnTheNextExcavate_Once()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion pile = FixtureGameBuilder.PlayMinion(g, "WW_324");
			KillWithFireball(g, pile);
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player1.BoardZone, "WW_324"));

			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "WW_324"));

			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "WW_324"));
		}

		[Fact]
		public void PileOfBones_ReturnsWithHistoryOff()
		{
			var g = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.DEATHKNIGHT, Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(), Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false, Shuffle = false, Logging = false, History = false
			});
			g.StartGame();
			g.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			Minion pile = FixtureGameBuilder.PlayMinion(g, "WW_324");
			KillWithFireball(g, pile);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "WW_324"));
		}

		[Fact]
		public void Slagmaw_SleepsSixTurns_EachExcavateTakesTwo()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion slag = FixtureGameBuilder.PlayMinion(g, "WW_375");
			Assert.Equal(1, slag[GameTag.DORMANT]);
			Assert.True(slag.Untouchable);

			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);   // 6 -> 4
			for (int round = 0; round < 3; round++)
			{
				CardPlayTestHelper.PassRound(g);
				Assert.Equal(1, slag[GameTag.DORMANT]);
			}
			CardPlayTestHelper.PassRound(g);                                // fourth own turn start
			Assert.Equal(0, slag[GameTag.DORMANT]);
			Assert.True(slag.HasTaunt);
			Assert.True(slag.IsRush);
			Assert.Equal(16, slag.AttackDamage);
		}

		[Fact]
		public void Slagmaw_ThreeExcavates_WakeItAtOnce()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion slag = FixtureGameBuilder.PlayMinion(g, "WW_375");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yeti);
			Assert.Equal(0, slag[GameTag.DORMANT]);
			Assert.False(slag.Untouchable);
		}

		// ------------------------------------------------------------------
		// Starship
		// ------------------------------------------------------------------

		[Fact]
		public void GuidingFigure_Spellburst_TriggersAFriendlyDeathrattle_Once()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182", "CS2_182");
			FixtureGameBuilder.PlayMinion(g, "GDB_106");
			CardPlayTestHelper.Board(g.Player1, "EX1_096");   // Loot Hoarder: Deathrattle draw a card
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "CS2_025"));   // Arcane Explosion
			Assert.Equal(2, g.Player1.DeckZone.Count);
			Assert.Equal(1, g.Player1.HandZone.Count);
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "CS2_025"));
			Assert.Equal(2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void SpecimenClaw_AttacksTheMinionTheOpponentPlays()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion claw = FixtureGameBuilder.PlayMinion(g, "GDB_107");
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = FixtureGameBuilder.PlayMinion(g, "CS2_182");
			Assert.Equal(2, Damage(yeti));
			Assert.Equal(4, Damage(claw));
			Assert.Equal(0, Damage(g.Player2.Hero));
		}

		/// <summary>A Specimen Claw dies: the Starship starts with it.</summary>
		private static Game WithShip(CardClass cls = CardClass.HUNTER)
		{
			Game g = FixtureGameBuilder.NewGame(cls);
			C65Ship.Build(g, "GDB_107");
			return g;
		}

		private static Minion Ship(Game g) => g.Player1.BoardZone.GetAll().Single(m => m.Card[GameTag.STARSHIP] > 0);

		[Fact]
		public void SpecimenClaw_LaunchedShip_AttacksTheOpponentsMinion()
		{
			Game g = WithShip();
			Minion ship = C65Ship.Launch(g);
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = FixtureGameBuilder.PlayMinion(g, "CS2_182");
			Assert.Equal(ship.AttackDamage, Damage(yeti));
			Assert.Equal(4, Damage(ship));
		}

		[Fact]
		public void Exodar_LaunchesForFree_ThenEmergencyRepairs_GivesTwiceTheHealthAsArmor()
		{
			Game g = WithShip();
			FixtureGameBuilder.PlayMinion(g, "GDB_120");
			Assert.Equal(3, g.Player1.RemainingMana);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(new[] { "GDB_100a", "GDB_100b", "GDB_100c" }, offered.Select(c => c.Id).ToArray());
			Minion ship = Ship(g);
			Assert.Equal(0, ship[GameTag.DORMANT]);
			Assert.Equal(6, ship.Health);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(12, g.Player1.Hero.Armor);
		}

		[Fact]
		public void Exodar_OffensiveFormation_SplitsTheShipsAttack()
		{
			Game g = WithShip();
			FixtureGameBuilder.PlayMinion(g, "GDB_120");
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(2, Damage(g.Player2.Hero));
		}

		[Fact]
		public void Exodar_CrewTransport_GivesOneCostCopiesOfThePieces()
		{
			Game g = WithShip();
			FixtureGameBuilder.PlayMinion(g, "GDB_120");
			CardPlayTestHelper.Pick(g, 2);
			IPlayable copy = Assert.Single(g.Player1.HandZone);
			Assert.Equal("GDB_107", copy.Card.Id);
			Assert.Equal(1, copy.Cost);
		}

		[Fact]
		public void Exodar_WithoutAStarship_DoesNothing()
		{
			Game g = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(g, "GDB_120");
			Assert.Null(g.Player1.Choice);
			Assert.Equal(1, g.Player1.BoardZone.Count);
		}

		// ------------------------------------------------------------------
		// Cards that change in hand
		// ------------------------------------------------------------------

		[Fact]
		public void Mirrex_InHand_BecomesA34CopyCosting3_OfEachMinionTheOpponentPlays()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable mirrex = CardPlayTestHelper.Hand(g, "DINO_407");
			CardPlayTestHelper.EndTurn(g);
			FixtureGameBuilder.PlayMinion(g, "CS2_182");
			IPlayable now = g.Player1.HandZone.Single();
			Assert.Equal("CS2_182", now.Card.Id);
			Assert.Equal(3, now.Cost);
			Assert.Equal(3, ((Minion)now).AttackDamage);
			Assert.Equal(4, ((Minion)now).Health);

			FixtureGameBuilder.PlayMinion(g, "CS2_172");   // Bloodfen Raptor
			now = g.Player1.HandZone.Single();
			Assert.Equal("CS2_172", now.Card.Id);
			Assert.Equal(3, now.Cost);
			Assert.Equal(4, ((Minion)now).Health);

			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.Play(g, now);
			var played = (Minion)now;
			Assert.Equal(3, g.Player1.UsedMana);
			Assert.Equal(3, played.AttackDamage);
			Assert.Equal(4, played.Health);
			CardPlayTestHelper.EndTurn(g);
			FixtureGameBuilder.PlayMinion(g, "CS2_182");
			Assert.Equal("CS2_172", played.Card.Id);
		}

		[Fact]
		public void Ebyssian_PlayingADragon_TurnsItInto12x12_AndItsBattlecryGivesDragonsRush()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable ebyssian = CardPlayTestHelper.Hand(g, "CATA_553");
			FixtureGameBuilder.PlayMinion(g, "EX1_284");   // Azure Drake
			IPlayable now = g.Player1.HandZone.Single(p => p.Card.Name == "Ebyssian");
			Assert.Equal("CATA_553t", now.Card.Id);
			Assert.Same(ebyssian, now);
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.Play(g, now);
			Assert.Equal(12, ((Minion)now).AttackDamage);
			Assert.Equal(12, ((Minion)now).Health);

			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Minion drake = FixtureGameBuilder.PlayMinion(g, "EX1_284");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Assert.True(drake.IsRush);
			Assert.False(yeti.IsRush);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.Attack(g, drake, enemy);
			Assert.Equal(4, Damage(enemy));
		}

		[Fact]
		public void Ebyssian_PlayedAsIs_StillGivesFutureDragonsRush()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.PlayMinion(g, "CATA_553");
			g.Player1.UsedMana = 0;
			Minion drake = FixtureGameBuilder.PlayMinion(g, "EX1_284");
			Assert.True(drake.IsRush);
		}

		[Fact]
		public void Genn_TransformsWhenTheRestOfTheHandIsAllEvenOrAllOdd()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(g, "CS2_182");                    // 4
			IPlayable wisp = CardPlayTestHelper.Hand(g, "CS2_231");   // 0
			CardPlayTestHelper.Hand(g, "CS2_172");                    // 2
			IPlayable odd = CardPlayTestHelper.Hand(g, "CS2_168");    // 1
			IPlayable genn = CardPlayTestHelper.Hand(g, "CATA_615");

			CardPlayTestHelper.Play(g, wisp);                         // the rest is 4, 2, 1: mixed
			Assert.Equal("CATA_615", genn.Card.Id);

			CardPlayTestHelper.Play(g, odd);                          // the rest is 4, 2: all even
			Assert.Equal("CATA_615t", genn.Card.Id);
			Assert.Equal(6, ((Minion)genn).AttackDamage);
			Assert.Equal(5, ((Minion)genn).Health);
		}

		[Fact]
		public void Genn_WorgenKing_UpgradesTheStartingHeroPower_ToCostOne()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(g, "CS2_182");
			IPlayable genn = CardPlayTestHelper.Hand(g, "CATA_615");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			IPlayable king = g.Player1.HandZone.Single(p => p.Card.Name.StartsWith("Genn"));
			Assert.Equal("CATA_615t", king.Card.Id);
			CardPlayTestHelper.Play(g, king);
			Assert.Equal("AT_132_MAGE", g.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(1, g.Player1.Hero.HeroPower.Cost);
			CardPlayTestHelper.UseHeroPower(g, g.Player2.Hero);
			Assert.Equal(2, Damage(g.Player2.Hero));
		}

		[Fact]
		public void Svalna_VisionOfDarkness_StaysInHand_AndDiscoversAShadowSpell()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(g, "RLK_816");
			IPlayable vision = Assert.Single(g.Player1.HandZone);
			Assert.Equal("RLK_816t3", vision.Card.Id);
			CardPlayTestHelper.Hand(g, "CS2_182");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			int hand = g.Player1.HandZone.Count;
			CardPlayTestHelper.Play(g, vision);
			Assert.Equal(3, g.Player1.UsedMana);
			Assert.Equal("RLK_816t3", g.Player1.HandZone[0].Card.Id);
			Assert.NotSame(vision, g.Player1.HandZone[0]);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.Equal(6, c[GameTag.SPELL_SCHOOL]));
			IPlayable picked = CardPlayTestHelper.Pick(g);
			Assert.Equal(hand + 1, g.Player1.HandZone.Count);
			Assert.Contains(picked, g.Player1.HandZone);
		}

		// ------------------------------------------------------------------
		// Dark Gifts, forced end of turn, three Battlecry choices
		// ------------------------------------------------------------------

		/// <summary>Creature of Madness: picks the first option whose gift is not Sweet Dreams (it leaves the hand).</summary>
		private static IPlayable DiscoverGifted(Game g)
		{
			FixtureGameBuilder.PlayMinion(g, "EDR_105");
			Controller c = g.Player1;
			int index = c.Choice.Choices.FindIndex(id => g.IdEntityDic[id][DarkGiftSlot] != 8);
			return CardPlayTestHelper.Pick(g, index);
		}

		[Fact]
		public void Wallow_InHandAndDeck_GainsACopyOfEveryDarkGift()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable inHand = CardPlayTestHelper.Hand(g, "EDR_487");
			IPlayable inDeck = CardPlayTestHelper.Deck(g.Player1, "EDR_487")[0];
			IPlayable gifted = DiscoverGifted(g);
			string gift = gifted.AppliedEnchantments.Single(e => e.Card.Id.StartsWith("EDR_100t")).Card.Id;
			Assert.Equal(1, inHand.AppliedEnchantments?.Count(e => e.Card.Id == gift) ?? 0);
			Assert.Equal(1, inDeck.AppliedEnchantments?.Count(e => e.Card.Id == gift) ?? 0);
			Assert.Equal(1, inHand[GameTag.HAS_DARK_GIFT]);
		}

		[Fact]
		public void OvergrownHorror_ReducesOnlyGiftedMinionsInHand()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable plain = CardPlayTestHelper.Hand(g, "CS2_182");
			IPlayable gifted = DiscoverGifted(g);
			int before = gifted.Cost;
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			FixtureGameBuilder.PlayMinion(g, "EDR_654");
			Assert.Equal(System.Math.Max(0, before - 2), gifted.Cost);
			Assert.Equal(4, plain.Cost);
		}

		[Fact]
		public void InspiringMaul_Deathrattle_RunsAFriendlyEndOfTurnEffect()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion impMaster = CardPlayTestHelper.Board(g.Player1, "EX1_597");   // end of turn: 1 damage to itself, summon a 1/1 Imp
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "CATA_472"));
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(1, Damage(impMaster));
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);   // the Maul breaks
			Assert.Null(g.Player1.Hero.Weapon);
			Assert.Equal(2, Damage(impMaster));
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, "EX1_598"));
		}

		[Fact]
		public void DreadLeviathan_StealsThreeHealthThreeTimes()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, "CS2_182");      // 4/5
			Minion ogre = CardPlayTestHelper.Board(g.Player2, "CS2_200");      // 6/7
			IPlayable leviathan = CardPlayTestHelper.Hand(g, "CATA_699");
			CardPlayTestHelper.Play(g, leviathan, yeti);
			Assert.NotNull(g.Player1.Choice);
			Assert.Equal(new[] { yeti.Id, ogre.Id }.OrderBy(i => i), g.Player1.Choice.Choices.OrderBy(i => i));
			int ogreIndex = g.Player1.Choice.Choices.IndexOf(ogre.Id);
			CardPlayTestHelper.Pick(g, ogreIndex);
			ogreIndex = g.Player1.Choice.Choices.IndexOf(ogre.Id);
			CardPlayTestHelper.Pick(g, ogreIndex);
			Assert.Null(g.Player1.Choice);

			Assert.Equal(2, yeti.Health);
			Assert.Equal(1, ogre.Health);
			Assert.Equal(17, ((Minion)leviathan).Health);
		}

		// ------------------------------------------------------------------
		// Titans
		// ------------------------------------------------------------------

		[Fact]
		public void Argus_LeftHaveRush_RightHaveLifesteal_FollowsTheBoard()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion argus = FixtureGameBuilder.PlayMinion(g, "TTN_862");
			Minion right = CardPlayTestHelper.Board(g.Player1, "CS2_182");   // appended to the right of Argus
			Minion left = FixtureGameBuilder.PlayMinion(g, "CS2_172");       // the first PLAY_CARD option is the leftmost slot
			Assert.True(left.ZonePosition < argus.ZonePosition && argus.ZonePosition < right.ZonePosition);
			Assert.True(left.IsRush);
			Assert.False(left.HasLifeSteal);
			Assert.True(right.HasLifeSteal);
			Assert.False(right.IsRush);
			Assert.False(argus.IsRush);
			Assert.False(argus.HasLifeSteal);

			// The raptor played this turn can attack a minion thanks to Rush from its side.
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Assert.Contains(g.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == left && o.Target == enemy);

			g.Player1.UsedMana = 0;
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "CS2_203"), argus);   // Ironbeak Owl: Silence
			Assert.False(left.IsRush);
			Assert.False(right.HasLifeSteal);
		}

		[Fact]
		public void SideAura_LeavesEveryMinion_WhenArgusDies()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion argus = FixtureGameBuilder.PlayMinion(g, "TTN_862");
			Minion right = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Minion left = FixtureGameBuilder.PlayMinion(g, "CS2_172");
			Assert.True(left.IsRush && right.HasLifeSteal);
			g.Player1.UsedMana = 0;
			FixtureGameBuilder.Kill(g, argus);   // Naturalize; asserts the graveyard
			Assert.False(left.IsRush);
			Assert.False(right.HasLifeSteal);
			Assert.DoesNotContain(g.Auras, a => a.ToString().Contains("SideAura"));
		}

		[Fact]
		public void Argus_ArguniteArmy_RightThenLeft_TakeTheirSidesKeyword()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion argus = FixtureGameBuilder.PlayMinion(g, "TTN_862");
			Ability(g, argus, 3);
			Minion[] row = g.Player1.BoardZone.GetAll();
			Assert.Equal(5, row.Length);
			Assert.Equal(2, argus.ZonePosition);
			Assert.All(row.Where(m => m != argus), m => Assert.Equal("TTN_862t4", m.Card.Id));
			Assert.True(row[0].IsRush && row[1].IsRush);
			Assert.True(row[3].HasLifeSteal && row[4].HasLifeSteal);
		}

		[Fact]
		public void Argus_ShowOfForce_AndCrystalCarving()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable yeti = CardPlayTestHelper.Hand(g, "CS2_182");
			IPlayable bolt = CardPlayTestHelper.Hand(g, "CS2_024");
			Minion argus = FixtureGameBuilder.PlayMinion(g, "TTN_862");
			Ability(g, argus, 2);
			Assert.Equal(2, yeti.Cost);
			Assert.Equal(bolt.Card.Cost, bolt.Cost);

			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Ability(g, argus, 1);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.All(offered, c => Assert.True(c.Type == CardType.MINION && c.Deathrattle));
			IPlayable picked = CardPlayTestHelper.Pick(g);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 3), picked.Cost);
		}

		[Fact]
		public void Primus_RunesOfBlood_DestroysAndGainsItsHealth_ThenDiscoversABloodCard()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Minion primus = FixtureGameBuilder.PlayMinion(g, "TTN_737");
			Ability(g, primus, 1, yeti);
			Assert.True(yeti.IsDead || yeti.Zone == g.Player2.GraveyardZone);
			Assert.Equal(14, primus.Health);
			Assert.Equal(35, g.Player1.Hero.Health);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.All(offered, c => Assert.True(c[GameTag.COST_BLOOD] > 0));
		}

		[Fact]
		public void Primus_RunesOfTheUnholy_SummonsTwoServants_ThenDiscoversAnUnholyCard()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion primus = FixtureGameBuilder.PlayMinion(g, "TTN_737");
			Ability(g, primus, 3);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, "TTN_737t2"));
			Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.True(c[GameTag.COST_UNHOLY] > 0));
		}

		[Fact]
		public void Primus_RunesOfFrost_NextSpellCostsThreeLess_WithSpellDamagePlusThree()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable fireball = CardPlayTestHelper.Hand(g, "CS2_029");
			IPlayable second = CardPlayTestHelper.Hand(g, "CS2_029");
			Minion primus = FixtureGameBuilder.PlayMinion(g, "TTN_737");
			Ability(g, primus, 2);
			Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.True(c[GameTag.COST_FROST] > 0));
			CardPlayTestHelper.Pick(g);
			Assert.Equal(1, fireball.Cost);
			int used = g.Player1.UsedMana;
			CardPlayTestHelper.Play(g, fireball, g.Player2.Hero);
			Assert.Equal(used + 1, g.Player1.UsedMana);
			Assert.Equal(9, Damage(g.Player2.Hero));
			Assert.Equal(4, second.Cost);
		}

		// ------------------------------------------------------------------
		// Standard Pack
		// ------------------------------------------------------------------

		[Fact]
		public void Avatar_OpensAPackOfFive_StandardNonCore_AtLeastOneRare_AndPlaysThem()
		{
			// Twelve consecutive seeds from firstSeed. A pack that holds Vanish returns the minions played before it
			// to the hand as new entities, which leaves four created cards; firstSeed starts a run of seeds
			// without that roll after each pool change.
			int firstSeed = 100;
			for (int seed = firstSeed; seed < firstSeed + 12; seed++)
			{
				Game g = FixtureGameBuilder.NewGame(seed: seed);
				int lastId = g.IdEntityDic.Values.Max(p => p.Id);
				Minion avatar = FixtureGameBuilder.PlayMinion(g, "CORE_WON_145");
				while (g.Player1.Choice != null)
					CardPlayTestHelper.Pick(g);
				List<IPlayable> pack = FixtureGameBuilder.CreatedAfter(g, lastId, g.Player1)
					.Where(p => p[GameTag.CREATOR] == avatar.Id && p.Card.Collectible).ToList();
				Assert.Equal(5, pack.Count);
				Assert.All(pack, p => Assert.Contains(p.Card.Set, new[] { CardSet.EMERALD_DREAM, CardSet.THE_LOST_CITY, CardSet.TIME_TRAVEL,
					CardSet.CATACLYSM, CardSet.ESCAPEFROM_VIOLET_HOLD, CardSet.BE }));
				Assert.All(pack, p => Assert.NotEqual(CardSet.CORE, p.Card.Set));
				Assert.Contains(pack, p => p.Card.Rarity != Rarity.COMMON);
				Assert.All(pack, p => Assert.False(p.Zone is SabberStoneCore.Model.Zones.HandZone));
			}
		}

		// ------------------------------------------------------------------
		// Clones
		// ------------------------------------------------------------------

		[Fact]
		public void Clone_KeepsSideAuraAndPendingPileOfBones_Independent()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(g, "TTN_862");
			Minion pile = FixtureGameBuilder.PlayMinion(g, "WW_324");
			g.Player1.UsedMana = 0;
			KillWithFireball(g, pile);
			Minion left = FixtureGameBuilder.PlayMinion(g, "CS2_172");   // leftmost slot

			Game clone = g.Clone(resetRandomSeed: false);
			Minion cloneLeft = (Minion)clone.IdEntityDic[left.Id];
			Assert.True(cloneLeft.IsRush);
			Minion yeti = CardPlayTestHelper.Board(clone.Player1, "CS2_182");
			CardPlayTestHelper.Play(clone, CardPlayTestHelper.Hand(clone, "DEEP_018", clone.Player1), yeti);
			Assert.Equal(1, CardPlayTestHelper.Count(clone.Player1.BoardZone, "WW_324"));
			Assert.Equal(0, CardPlayTestHelper.Count(g.Player1.BoardZone, "WW_324"));
			Minion yetiOriginal = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			CardPlayTestHelper.Play(g, CardPlayTestHelper.Hand(g, "DEEP_018"), yetiOriginal);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "WW_324"));
		}
	}
}
