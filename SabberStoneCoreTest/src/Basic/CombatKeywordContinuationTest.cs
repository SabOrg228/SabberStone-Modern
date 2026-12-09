// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	/// <summary>
	/// public-path acceptance tests.  The card definitions are supplied by
	/// AdditionalKeywordMetadata; this file deliberately keeps every assertion at the public
	/// Game/PlayerTask boundary so that metadata alone cannot make a root pass.
	/// </summary>
	public sealed class CombatKeywordContinuationTest
	{
		private static readonly string[] NativeRoots =
		{
			"BT_423", "BT_921", "CORE_BT_921", "CORE_DRG_079", "DMF_190",
			"END_031", "ETC_357", "LEG_CS3_037", "VAN_NEW1_010"
		};

		// Complete pinned CardDefs-251952 IMP pool for REV_835.  The runtime has
		// only the subset that resolves through CardDefs.xml or loaded metadata;
		// keeping the whole native pool here makes that distinction testable.
		private static readonly HashSet<string> PinnedRev835ImpIds = new HashSet<string>(StringComparer.Ordinal)
		{
			"AT_021", "AV_309", "AV_309t", "AV_316t", "BAR_914t3", "BG21_006",
			"BG21_006_G", "BG21_029", "BG21_029_G", "BG29_140", "BG29_140_G", "BG33_152",
			"BG33_152_G", "BG34_Giant_010", "BG34_Giant_010_G", "BG34_Giant_674", "BG34_Giant_674_G", "BGS_044",
			"BG_AV_309", "BG_AV_309_G", "BG_AV_309_Gt", "BG_AV_309t", "BG_BRM_006", "BG_BRM_006t",
			"BG_BT_258", "BG_BT_258_G", "BG_DMF_533t", "BOT_224", "BRM_006", "BRM_006t",
			"BT_008t", "BT_160t", "BT_258", "BT_305", "CAP_400t2t", "CATA_612",
			"CFM_039", "CFM_900", "CORE_AT_021", "CORE_BRM_006", "CORE_EX1_319", "CORE_FIX_SW_084",
			"CORE_GIL_191t", "CORE_LOOT_013", "CORE_MAW_000", "CORE_REV_244", "CS2_059", "Core_SW_084",
			"DALA_Warlock_HP2t", "DAL_561", "DAL_751t", "DMF_533", "DMF_533t", "DRG_238t12t2",
			"ETC_034", "ETC_068", "ETC_070t", "EX1_317t", "EX1_319", "EX1_598",
			"GIL_191t", "GIL_608", "GVG_045t", "JAIL_007", "JAIL_398", "JAIL_399",
			"JAIL_399t1", "JAM_032", "KARA_09_03a", "KARA_09_03a_heroic", "KAR_089", "LETL_823H3",
			"LETL_823H3_02", "LETL_823H3_03", "LETL_823H3_04", "LETL_823H3_05", "LOOT_013", "LOOT_136",
			"LT24_016m1_01", "LT24_016m1_02", "LT24_016m1_03", "LT24_016m1_04", "LT24_016m1_05", "LT24_016m_01",
			"LT24_016m_02", "LT24_016m_03", "LT24_016m_04", "LT24_016m_05", "LT24_821H4", "MAW_000",
			"NX2_016t", "PVPDR_022", "PVPDR_SCH_Warlockt2", "PVPDR_SCH_Warlockt5", "REV_244", "REV_244t",
			"RLK_Prologue_EX1_319", "RLK_Prologue_LOOT_013", "SCH_145", "SW_084", "SW_085t", "Story_09_FlameImp",
			"Story_09_Imp", "Story_09_JumboImpPuzzle", "Story_09_WorthlessImpPuzzle", "TB_BaconUps_030", "TB_BaconUps_030t", "TB_BaconUps_116",
			"TB_BaconUps_309t", "TOY_914", "TTN_960t6", "ULD_324t", "UNG_829t3", "VAC_943",
			"VAC_943t", "VAN_CS2_059", "VAN_EX1_319", "VAN_EX1_598", "WON_099", "WON_365",
			"WORK_009", "YOP_004"
		};

		private static readonly string[] AdaptRoots =
		{
			"UNG_001", "UNG_002", "UNG_047", "UNG_075", "UNG_100",
			"UNG_103", "UNG_834", "UNG_915", "UNG_961"
		};

		private static readonly string[] RecruitRoots =
		{
			"LOOT_184", "LOOT_314", "LOOT_370", "LOOT_511", "LOOT_521", "LOOT_540"
		};

		public static IEnumerable<object[]> OverloadRoots()
		{
			yield return new object[] { "CORE_AT_052", 1 };
			yield return new object[] { "CORE_EX1_250", 2 };
			yield return new object[] { "CS3_007", 1 };
			yield return new object[] { "END_028", 2 };
			yield return new object[] { "ETC_362", 2 };
			yield return new object[] { "JAM_013", 1 };
			yield return new object[] { "MIS_306", 4 };
			yield return new object[] { "RLK_909", 1 };
			yield return new object[] { "SCH_427", 2 };
			yield return new object[] { "SCH_615", 1 };
			yield return new object[] { "TID_005", 1 };
			yield return new object[] { "TLC_227", 1 };
			yield return new object[] { "TTN_722", 1 };
			yield return new object[] { "VAN_EX1_243", 2 };
			yield return new object[] { "VAN_EX1_247", 1 };
			yield return new object[] { "VAN_EX1_248", 2 };
			yield return new object[] { "VAN_EX1_250", 3 };
			yield return new object[] { "VAN_EX1_259", 2 };
			yield return new object[] { "VAN_EX1_567", 2 };
			yield return new object[] { "YOD_041", 3 };
			yield return new object[] { "YOP_022", 1 };
			yield return new object[] { "SW_033", 1 };
			yield return new object[] { "SW_095", 0 };
			yield return new object[] { "SW_026", 0 };
			yield return new object[] { "TTN_833", 0 };
			yield return new object[] { "REV_517", 2 };
			yield return new object[] { "ONY_011", 1 };
			yield return new object[] { "TOY_500", 1 };
			yield return new object[] { "WW_382", 2 };
		}

		public static IEnumerable<object[]> TradeRoots()
		{
			string[] ids =
			{
				"CORE_EX1_002", "CORE_EX1_005", "CORE_SW_066", "CORE_SW_072", "CORE_SW_429",
				"SW_055", "SW_061", "SW_066", "SW_072", "SW_086", "SW_094", "SW_107",
				"SW_307", "SW_412", "SW_429", "SW_441", "SW_463", "CATA_203", "ONY_025", "ONY_027"
			};
			return ids.Select(id => new object[] { id });
		}

		private static Game Create(int seed = 251952)
		{
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				Shuffle = false,
				RandomSeed = seed
			};
			var game = new Game(config);
			game.StartGame();
			ClearHand(game.Player1);
			ClearHand(game.Player2);
			game.CurrentPlayer.BaseMana = 10;
			game.CurrentPlayer.UsedMana = 0;
			return game;
		}

		private static void ClearHand(Controller controller)
		{
			foreach (var entity in controller.HandZone.GetAll().ToList())
				controller.HandZone.Remove(entity);
		}

		private static void ClearDeck(Controller controller)
		{
			foreach (var entity in controller.DeckZone.GetAll().ToList())
				controller.DeckZone.Remove(entity);
		}

		private static void ClearBoard(Controller controller)
		{
			foreach (var minion in controller.BoardZone.ToList())
				controller.BoardZone.Remove(minion);
		}

		private static IPlayable PutInHand(Game game, string id)
		{
			return Generic.DrawCard(game.CurrentPlayer, Cards.FromId(id));
		}

		private static IPlayable PutOnBoard(Game game, string id, bool currentPlayer = true)
		{
			var controller = currentPlayer ? game.CurrentPlayer : game.CurrentOpponent;
			var entity = (Minion)Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone);
			return entity;
		}

		private static IPlayable PutInDeck(Game game, string id, bool currentPlayer = true)
		{
			var controller = currentPlayer ? game.CurrentPlayer : game.CurrentOpponent;
			var entity = Entity.FromCard(controller, Cards.FromId(id), zone: controller.DeckZone);
			return entity;
		}

		private static PlayerTask FindPlay(Game game, IPlayable source, ICharacter target = null)
		{
			var options = game.CurrentPlayer.Options().Where(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, source)).ToArray();
			if (target != null)
				return options.FirstOrDefault(o => ReferenceEquals(o.Target, target));
			return options.FirstOrDefault(o => o.Target == null) ?? options.FirstOrDefault();
		}

		private static PlayerTask FindTrade(Game game, IPlayable source)
		{
			return game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, source));
		}

		private static void Play(Game game, IPlayable source, ICharacter target = null)
		{
			var task = FindPlay(game, source, target);
			Assert.NotNull(task);
			Assert.True(game.Process(task));
		}

		private static void End(Game game)
		{
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
		}

		private static List<string> ResolveChoices(Game game)
		{
			var chosenIds = new List<string>();
			while (game.CurrentPlayer.Choice != null)
			{
				var choice = game.CurrentPlayer.Choice.Choices.First();
				chosenIds.Add(game.IdEntityDic[choice].Card.Id);
				Assert.True(game.Process(ChooseTask.Pick(game.CurrentPlayer, choice)));
			}
			return chosenIds;
		}

		private static void AddCombatFixtures(Game game)
		{
			PutOnBoard(game, "CS2_172", currentPlayer: true);
			PutOnBoard(game, "CS2_172", currentPlayer: false);
		}

		[Theory]
		[MemberData(nameof(OverloadRoots))]
		public void Overload_PublicPlay_DebtAndNextTurn(string id, int expectedDebt)
		{
			var game = Create();
			AddCombatFixtures(game);
			var source = PutInHand(game, id);
			Play(game, source);
			Assert.Equal(expectedDebt, game.CurrentPlayer.OverloadOwed);
			if (expectedDebt == 0)
				return;

			End(game);
			End(game);
			Assert.Equal(expectedDebt, game.CurrentPlayer.OverloadLocked);
			End(game);
			Assert.Equal(0, game.CurrentPlayer.OverloadLocked);
		}

		[Theory]
		[MemberData(nameof(OverloadRoots))]
		public void Overload_ConcreteEffects(string id, int expectedDebt)
		{
			var game = Create();
			AddCombatFixtures(game);
			Minion spellPowerSource = null;
			Minion highHealthEnemy = null;
			var initialSpellPower = 0;
			if (id == "ONY_011" || id == "TOY_500" || id == "VAN_EX1_259" || id == "TLC_227")
			{
				ClearBoard(game.CurrentPlayer);
				ClearBoard(game.CurrentOpponent);
				if (id == "TOY_500")
				{
					spellPowerSource = (Minion)PutOnBoard(game, "CS3_007", currentPlayer: true);
					spellPowerSource.BaseHealth = 1;
					spellPowerSource.Damage = 0;
					highHealthEnemy = (Minion)PutOnBoard(game, "CS2_200", currentPlayer: false);
					highHealthEnemy.BaseHealth = 50;
					highHealthEnemy.Damage = 0;
					initialSpellPower = game.CurrentPlayer.CurrentSpellPower;
				}
				else
				{
					PutOnBoard(game, "EX1_572", currentPlayer: false);
					if (id == "ONY_011")
					{
						PutOnBoard(game, "EX1_572", currentPlayer: false);
						PutOnBoard(game, "EX1_572", currentPlayer: false);
					}
				}
			}
			if (id == "SW_095")
			{
				ClearDeck(game.CurrentPlayer);
				PutInDeck(game, "CORE_AT_052");
			}
			if (id == "END_028")
			{
				PutOnBoard(game, "CS2_172", currentPlayer: false);
				PutOnBoard(game, "CS2_200", currentPlayer: false);
			}
			if (id == "JAM_013")
				PutOnBoard(game, "CS2_200", currentPlayer: true);
			if (id == "SCH_427")
				game.CurrentPlayer.UsedMana = 5;
			Minion megaTarget = null;
			if (id == "WW_382")
			{
				ClearBoard(game.CurrentOpponent);
				megaTarget = (Minion)PutOnBoard(game, "CS2_200", currentPlayer: false);
				megaTarget.AttackDamage = 0;
				megaTarget.Health = 30;
				game.CurrentPlayer.Hero.Damage = 20;
			}
			ICharacter playTarget = null;
			if (id == "ETC_362" || id == "JAM_013" || id == "RLK_909" || id == "YOP_022" || id == "REV_517")
				playTarget = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == "CS2_172");
			var source = PutInHand(game, id);
			Play(game, source, playTarget);
			Assert.Equal(expectedDebt, game.CurrentPlayer.OverloadOwed);
			ResolveChoices(game);

			switch (id)
			{
				case "CORE_AT_052":
					var totemGolem = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(3, totemGolem.AttackDamage);
					Assert.Equal(4, totemGolem.Health);
					break;
				case "CORE_EX1_250":
					var earthElemental = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(7, earthElemental.AttackDamage);
					Assert.Equal(9, earthElemental.Health);
					Assert.True(earthElemental.HasTaunt);
					break;
				case "CS3_007":
					var zapper = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(3, zapper.AttackDamage);
					Assert.Equal(2, zapper.Health);
					Assert.Equal(1, zapper.SpellPower);
					break;
				case "END_028":
					Assert.DoesNotContain(game.CurrentOpponent.BoardZone, m => m.Card.Id == "CS2_172");
					Assert.Contains(game.CurrentOpponent.BoardZone, m => m.Card.Id == "CS2_200");
					break;
				case "ETC_362":
					Assert.Single(game.Player1.BoardZone.Concat(game.Player2.BoardZone), m => m.Card.Id == "EX1_298");
					break;
				case "JAM_013":
					var jamTarget = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_172");
					var jamOther = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_200");
					Assert.Equal(jamTarget.Card.ATK + 3, jamTarget.AttackDamage);
					Assert.Equal(jamTarget.Card.Health + 3, jamTarget.Health);
					Assert.Equal(jamOther.Card.Health - 1, jamOther.Health);
					break;
				case "MIS_306":
					var hopper = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(10, hopper.AttackDamage);
					Assert.Equal(10, hopper.Health);
					Assert.True(hopper.IsRush);
					break;
				case "RLK_909":
					var deathrattleTarget = game.Player1.BoardZone.Concat(game.Player2.BoardZone)
						.FirstOrDefault(m => m.HasDeathrattle);
					Assert.NotNull(deathrattleTarget);
					deathrattleTarget.Destroy();
					game.DeathProcessingAndAuraUpdate();
					Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "RLK_909t") +
						game.Player2.BoardZone.Count(m => m.Card.Id == "RLK_909t"));
					break;
				case "SCH_427":
					Assert.Equal(3, game.CurrentPlayer.UsedMana);
					break;
				case "SCH_615":
					var totemSource = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					totemSource.Destroy();
					game.DeathProcessingAndAuraUpdate();
					foreach (var tokenId in new[] { "CS2_050", "CS2_051", "CS2_052", "NEW1_009" })
						Assert.Contains(game.CurrentPlayer.BoardZone, m => m.Card.Id == tokenId);
					break;
				case "TID_005":
					Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "TID_005t"));
					Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "TID_005t"), m => Assert.True(m.IsRush));
					break;
				case "TLC_227":
					Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
					Assert.Equal(6, game.CurrentOpponent.BoardZone.Single(m => m.Card.Id == "EX1_572").Damage);
					break;
				case "TTN_722":
					Assert.Equal(3, game.CurrentPlayer.Hero.AttackDamage);
					var wavelings = game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "TTN_833t").ToArray();
					Assert.Single(wavelings);
					Assert.Equal(3, wavelings[0].AttackDamage);
					Assert.Equal(3, wavelings[0].Health);
					Assert.True(wavelings[0].IsRush);
					break;
				case "VAN_EX1_243":
					var dustDevil = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(3, dustDevil.AttackDamage);
					Assert.Equal(1, dustDevil.Health);
					Assert.True(dustDevil.HasWindfury);
					break;
				case "VAN_EX1_247":
					Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.AttackDamage);
					Assert.Equal(3, game.CurrentPlayer.Hero.Weapon.Durability);
					break;
				case "VAN_EX1_248":
					Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "EX1_tk11"));
					Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "EX1_tk11"), m => Assert.True(m.HasTaunt));
					break;
				case "VAN_EX1_250":
					var vanillaEarth = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(7, vanillaEarth.AttackDamage);
					Assert.Equal(8, vanillaEarth.Health);
					Assert.True(vanillaEarth.HasTaunt);
					break;
				case "VAN_EX1_567":
					Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.AttackDamage);
					Assert.Equal(8, game.CurrentPlayer.Hero.Weapon.Durability);
					Assert.True(game.CurrentPlayer.Hero.HasWindfury);
					break;
				case "VAN_EX1_259":
					Assert.InRange(game.CurrentOpponent.BoardZone.Single(m => m.Card.Id == "EX1_572").Damage, 2, 3);
					break;
				case "YOD_041":
					Assert.Equal(3, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "YOD_041t"));
					Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "YOD_041t"), m =>
					{
						Assert.Equal(5, m.AttackDamage);
						Assert.Equal(6, m.Health);
						Assert.True(m.HasTaunt);
					});
					break;
				case "YOP_022":
					var blessed = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_172");
					Assert.Equal(blessed.Card.ATK + 3, blessed.AttackDamage);
					Assert.Equal(blessed.Card.Health + 3, blessed.Health);
					break;
				case "SW_033":
					var slogger = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(6, slogger.AttackDamage);
					Assert.Equal(4, slogger.Health);
					Assert.True(slogger.HasLifeSteal && slogger.IsRush);
					break;
				case "SW_095":
					Assert.Contains(game.CurrentPlayer.HandZone, c => c.Card.Id == "CORE_AT_052");
					break;
				case "SW_026":
					var wolvesBefore = game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "EX1_tk11");
					var overload = PutInHand(game, "CORE_AT_052");
					Play(game, overload);
					Assert.Equal(wolvesBefore + 1, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "EX1_tk11"));
					break;
				case "TTN_833":
					var reduced = PutInHand(game, "CORE_AT_052");
					var costBefore = reduced.Cost;
					End(game);
					Assert.Equal(costBefore - 1, reduced.Cost);
					break;
				case "WW_382":
					var mountain = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(4, mountain.AttackDamage);
					Assert.Equal(16, mountain.Health);
					Assert.True(mountain.IsRush && mountain.HasLifeSteal);
					var healthBeforeMountain = game.CurrentPlayer.Hero.Health;
					for (var attack = 0; attack < 4; attack++)
					{
						AttackMinion(game, mountain, megaTarget);
						Assert.Equal(healthBeforeMountain + (attack + 1) * mountain.AttackDamage,
							game.CurrentPlayer.Hero.Health);
					}
					Assert.Equal(16, megaTarget.Damage);
					Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
						o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, mountain));
					// Reset the fixture mana before the silence interaction.  The
					// eight/ten mana start is spent by the native nine-cost minion;
					// this keeps the post-silence assertion on the public play path.
					game.CurrentPlayer.UsedMana = 0;
					var silence = PutInHand(game, "SW_066");
					Play(game, silence, mountain);
					Assert.True(mountain.IsSilenced);
					Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
						o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, mountain));
					break;
				case "REV_517":
					Assert.Equal(4, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_172"));
					break;
				case "ONY_011":
					Assert.Equal(10, game.CurrentOpponent.BoardZone.Sum(m => m.Damage));
					break;
				case "TOY_500":
					Assert.Equal(10 + initialSpellPower, spellPowerSource.Damage + highHealthEnemy.Damage);
					break;
				default:
					Assert.Fail($"Missing concrete Overload oracle for {id}");
					break;
			}
		}

		[Fact]
		public void Overload_TriggersAndClone()
		{
			var game = Create();
			var overload = PutInHand(game, "CORE_AT_052");
			Play(game, overload);
			var reducing = PutInHand(game, "TTN_833");
			Play(game, reducing);
			var cloned = game.Clone();
			Assert.NotNull(cloned);
			Assert.Equal(game.CurrentPlayer.OverloadOwed, cloned.CurrentPlayer.OverloadOwed);
			End(cloned);
			End(cloned);
			Assert.Equal(1, cloned.CurrentPlayer.OverloadLocked);
			End(cloned);
			Assert.Equal(0, cloned.CurrentPlayer.OverloadLocked);
		}

		[Theory]
		[MemberData(nameof(TradeRoots))]
		public void Tradeable_PublicTrade_AndConcreteEffects(string id)
		{
			var game = Create();
			PutInDeck(game, "CS2_172");
			var source = PutInHand(game, id);
			var trade = FindTrade(game, source);
			Assert.NotNull(trade);
			Assert.True(game.Process(trade));
			Assert.True(game.CurrentPlayer.RemainingMana <= 9);
			Assert.Contains(game.CurrentPlayer.DeckZone, c => c.Card.Id == id);

			var effectGame = Create();
			AddCombatFixtures(effectGame);
			if (id == "SW_107")
			{
				ClearBoard(effectGame.CurrentPlayer);
				ClearBoard(effectGame.CurrentOpponent);
				PutOnBoard(effectGame, "CS2_200", currentPlayer: true);
				PutOnBoard(effectGame, "CS2_200", currentPlayer: false);
			}
			if (id == "SW_412")
			{
				ClearBoard(effectGame.CurrentPlayer);
				ClearBoard(effectGame.CurrentOpponent);
			}
			if (id == "CORE_SW_066" || id == "SW_066")
			{
				ClearBoard(effectGame.CurrentPlayer);
				ClearBoard(effectGame.CurrentOpponent);
			}
			if (id == "CORE_EX1_002")
				PutOnBoard(effectGame, "CS2_162", currentPlayer: false);
			if (id == "CORE_EX1_005")
				PutOnBoard(effectGame, "AT_009", currentPlayer: false);
			if (id == "CATA_203")
				PutOnBoard(effectGame, "EX1_016", currentPlayer: false);
			if (id == "CORE_SW_066" || id == "SW_066" || id == "SW_441")
				PutOnBoard(effectGame, "CS2_162", currentPlayer: false);
			if (id == "SW_086")
				PutOnBoard(effectGame, "EX1_319", currentPlayer: true);
			if (id == "SW_307")
				PutOnBoard(effectGame, "CS2_168", currentPlayer: true);
			if (id == "ONY_027")
				PutOnBoard(effectGame, "CS2_200", currentPlayer: false);
			if (id == "SW_072" || id == "CORE_SW_072")
				effectGame.CurrentOpponent.Hero.AddWeapon((Weapon)Entity.FromCard(effectGame.CurrentOpponent, Cards.FromId("CS2_106")));
			ICharacter effectTarget = null;
			if (id == "CORE_EX1_002")
				effectTarget = effectGame.CurrentOpponent.BoardZone.First(m => m.Card.Id == "CS2_162");
			else if (id == "CORE_EX1_005")
				effectTarget = effectGame.CurrentOpponent.BoardZone.First(m => m.Card.Id == "AT_009");
			else if (id == "CATA_203")
				effectTarget = effectGame.CurrentOpponent.BoardZone.First(m => m.Card.Id == "EX1_016");
			else if (id == "CORE_SW_066" || id == "SW_066")
				effectTarget = effectGame.CurrentOpponent.BoardZone.First(m => m.Card.Id == "CS2_162");
			else if (id == "SW_412")
				effectTarget = effectGame.CurrentOpponent.Hero;
			else if (id == "ONY_025" || id == "ONY_027")
				effectTarget = effectGame.CurrentPlayer.BoardZone.First(m => m.Card.Id == "CS2_172");
			var effect = PutInHand(effectGame, id);
			Play(effectGame, effect, effectTarget);
			ResolveChoices(effectGame);

			switch (id)
			{
				case "CORE_EX1_002":
					Assert.DoesNotContain(effectGame.CurrentOpponent.BoardZone, m => m.Card.Id == "CS2_162");
					break;
				case "CORE_EX1_005":
					Assert.DoesNotContain(effectGame.CurrentOpponent.BoardZone, m => m.Card.Id == "AT_009");
					break;
				case "CATA_203":
					Assert.DoesNotContain(effectGame.CurrentOpponent.BoardZone, m => m.Card.Id == "EX1_016");
					break;
				case "CORE_SW_066":
				case "SW_066":
					var silencedTaunter = effectGame.CurrentOpponent.BoardZone.Single(m => m.Card.Id == "CS2_162");
					Assert.True(silencedTaunter.IsSilenced);
					Assert.False(silencedTaunter.HasTaunt);
					break;
				case "CORE_SW_072":
				case "SW_072":
					Assert.Null(effectGame.CurrentOpponent.Hero.Weapon);
					break;
				case "SW_055":
					var rushMinion = effectGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(3, rushMinion.AttackDamage);
					Assert.Equal(3, rushMinion.Health);
					Assert.True(rushMinion.IsRush);
					break;
				case "SW_061":
					Assert.Equal(2, effectGame.CurrentPlayer.CurrentSpellPower);
					break;
				case "SW_086":
					var demon = effectGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "EX1_319");
					Assert.Equal(demon.Card.ATK + 2, demon.AttackDamage);
					Assert.Equal(demon.Card.Health + 2, demon.Health);
					break;
				case "SW_094":
					Assert.Equal(8, effectGame.CurrentPlayer.Hero.Armor);
					break;
				case "SW_107":
					Assert.Equal(3, effectGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_200").Damage);
					Assert.Equal(3, effectGame.CurrentOpponent.BoardZone.Single(m => m.Card.Id == "CS2_200").Damage);
					break;
				case "SW_307":
					var scaling = effectGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
					Assert.Equal(scaling.Card.ATK + 2, scaling.AttackDamage);
					Assert.Equal(scaling.Card.Health + 2, scaling.Health);
					break;
				case "SW_412":
					Assert.Equal(3, effectGame.Player1.Hero.Damage + effectGame.Player2.Hero.Damage);
					break;
				case "SW_429":
				case "CORE_SW_429":
					Assert.Equal(2, effectGame.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "SW_429t"));
					Assert.All(effectGame.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "SW_429t"), m =>
					{
						Assert.Equal(2, m.AttackDamage);
						Assert.Equal(7, m.Health);
						Assert.True(m.HasTaunt);
					});
					break;
				case "SW_441":
					Assert.All(effectGame.CurrentOpponent.BoardZone, m =>
					{
						Assert.True(m.IsSilenced);
						Assert.False(m.HasTaunt);
					});
					break;
				case "SW_463":
					var tarantula = effectGame.CurrentPlayer.BoardZone.First(m => m.Card.Id == id);
					tarantula.Destroy();
					effectGame.DeathProcessingAndAuraUpdate();
					Assert.Equal(2, effectGame.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "SW_463t"));
					break;
				case "ONY_025":
					var rushed = effectGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_172");
					Assert.Equal(rushed.Card.ATK + 2, rushed.AttackDamage);
					Assert.Equal(rushed.Card.Health + 1, rushed.Health);
					Assert.True(rushed.IsRush);
					break;
				case "ONY_027":
					var enemyCountBuff = effectGame.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_172");
					Assert.Equal(enemyCountBuff.Card.ATK + 3, enemyCountBuff.AttackDamage);
					Assert.Equal(enemyCountBuff.Card.Health + 3, enemyCountBuff.Health);
					break;
				default:
					Assert.True(effectGame.CurrentPlayer.BoardZone.Any(m => m.Card.Id == id));
					break;
			}
		}

		[Theory]
		[InlineData("BT_423")]
		[InlineData("BT_921")]
		[InlineData("CORE_BT_921")]
		[InlineData("CORE_DRG_079")]
		[InlineData("DMF_190")]
		[InlineData("END_031")]
		[InlineData("ETC_357")]
		[InlineData("LEG_CS3_037")]
		[InlineData("VAN_NEW1_010")]
		public void NativeKeywords_PublicPlayAndCombat(string id)
		{
			Assert.Contains(id, NativeRoots);
			var game = Create();
			var enemyId = id == "BT_423" || id == "DMF_190" || id == "ETC_357" || id == "VAN_NEW1_010" ? "CS2_200" : "CS2_172";
			var enemy = (Minion)PutOnBoard(game, enemyId, currentPlayer: false);
			var source = PutInHand(game, id);
			Play(game, source);
			var minion = game.CurrentPlayer.BoardZone.FirstOrDefault(m => m.Card.Id == id);

			switch (id)
			{
				case "BT_423":
					Assert.NotNull(minion);
					Assert.True(minion.HasTaunt && minion.HasLifeSteal);
					End(game);
					End(game);
					game.CurrentPlayer.Hero.Damage = 5;
					var beforeHealth = game.CurrentPlayer.Hero.Health;
					AttackMinion(game, minion, enemy);
					Assert.Equal(beforeHealth + minion.AttackDamage, game.CurrentPlayer.Hero.Health);
					break;
				case "BT_921":
				case "CORE_BT_921":
					Assert.True(game.CurrentPlayer.Hero.HasLifeSteal);
					enemy.AttackDamage = 0;
					game.CurrentPlayer.Hero.Damage = 5;
					beforeHealth = game.CurrentPlayer.Hero.Health;
					AttackWithHero(game, enemy);
					Assert.Equal(beforeHealth + game.CurrentPlayer.Hero.AttackDamage, game.CurrentPlayer.Hero.Health);
					break;
				case "CORE_DRG_079":
					Assert.True(minion.HasDivineShield && minion.IsRush && minion.CantBeTargetedBySpells);
					AttackMinion(game, minion, enemy);
					Assert.False(minion.HasDivineShield);
					break;
				case "DMF_190":
					Assert.True(minion.HasWindfury);
					enemy.AttackDamage = 0;
					enemy.Health = 30;
					End(game);
					End(game);
					AttackMinion(game, minion, enemy);
					AttackMinion(game, minion, enemy);
					Assert.Equal(6, enemy.Damage);
					Assert.True(enemy.Health > 0);
					Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, minion));
					break;
				case "END_031":
					Assert.True(minion.HasStealth && minion.SpellPower > 0);
					End(game);
					End(game);
					AttackMinion(game, minion, enemy);
					Assert.False(minion.HasStealth);
					break;
				case "ETC_357":
					Assert.True(minion.HasDivineShield && minion.IsRush && minion.HasWindfury && minion.HasTaunt);
					AttackMinion(game, minion, enemy);
					AttackMinion(game, minion, enemy);
					break;
				case "LEG_CS3_037":
					Assert.True(minion.IsRush);
					AttackMinion(game, minion, enemy);
					break;
				case "VAN_NEW1_010":
					Assert.True(minion.HasCharge && minion.HasDivineShield && minion.HasTaunt && minion.HasWindfury);
					AttackMinion(game, minion, enemy);
					AttackMinion(game, minion, enemy);
					break;
			}
		}

		[Fact]
		public void Magnetic_TTN730t_AttachesToMechanicalAndCopiesCombinedHostAtTurnEnd()
		{
			var game = Create();
			var host = (Minion)PutOnBoard(game, "EX1_556");
			Assert.True(host.Card.IsRace(Race.MECHANICAL));

			var magnetic = PutInHand(game, "TTN_730");
			var forge = game.CurrentPlayer.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.FORGE && ReferenceEquals(option.Source, magnetic));
			Assert.True(game.Process(forge));
			Assert.Equal("TTN_730t", magnetic.Card.Id);

			var hostAttackBefore = host.AttackDamage;
			var hostHealthBefore = host.Health;
			var magneticPlay = game.CurrentPlayer.Options().OfType<PlayCardTask>().Single(option =>
				ReferenceEquals(option.Source, magnetic) && option.Target == null &&
				option.ZonePosition == host.ZonePosition);
			Assert.True(game.Process(magneticPlay));
			Assert.Single(game.CurrentPlayer.BoardZone);
			Assert.Equal(hostAttackBefore + magnetic.Card.ATK, host.AttackDamage);
			Assert.Equal(hostHealthBefore + magnetic.Card.Health, host.Health);
			Assert.NotNull(host.ActivatedTrigger);
			Assert.Equal(TriggerType.TURN_END, host.ActivatedTrigger.Type);

			End(game);
			var copies = game.Player1.BoardZone.Where(minion => !ReferenceEquals(minion, host)).ToArray();
			Assert.Single(copies);
			var copy = copies[0];
			Assert.Equal(host.Card.Id, copy.Card.Id);
			Assert.Equal(host.AttackDamage, copy.AttackDamage);
			Assert.Equal(host.Health, copy.Health);
		}

		[Fact]
		public void Rev835_ImpClassification_UsesCompletePinnedPool()
		{
			var existingPinned = Cards.All.Where(card => PinnedRev835ImpIds.Contains(card.Id)).ToArray();
			// registers CATA_612 (Bloodmage Herod, an Imp), which was
			// already pinned here but previously had no card definition at all.
			// registers ETC_034 (Opera Soloist, a Warlock Demon), which
			// was likewise already pinned but had no card definition until now.
			// registers BT_160t (Rusted Devil, Rustsworn Cultist's token), also pinned here.
			// registers SW_085t (Fiend, the Dark Alley Pact token), also pinned here.
			// registers WORK_009 (Imployee of the Month, an Imp), also pinned here.
			// registers JAIL_398 (IMPFERNAL!, an Imp), also pinned here.
			// registers JAM_032 (Fiddlefire Imp, an Imp), also pinned here.
			// registers JAIL_399 (Imp Gang Stooge) and its token JAIL_399t1 (Grandmother Imp), both pinned here.
			// registers VAC_943 (Sacrificial Imp) and its token VAC_943t (Monstrous Imp), both pinned here.
			// registers the already pinned Imp ETC_068 (Furnace Fuelbot).
			// registers the already pinned CAP_400t2t (Imp-formant), the 58th pinned Imp.
			// registers the already pinned Imp SW_084 (Bloodbound Imp), the 59th pinned Imp.
			// registers the already pinned Imp MAW_000 (Imp-oster, quarantine of lifted), the 60th.
			// The Wicked Shipment Imp token is also in the pinned Imp pool.
			// ETC_070t (Orchestral Imp) is now registered and was already in the pinned pool.
			// Envoy Rustwix is also in the pinned Imp pool.
			// Neeru's Imp Familiar (BAR_914t3) was already pinned and is now loaded.
			// The Dread Imp from Seeds of Destruction (AV_316t) is also in the pinned Imp pool.
			// Imploc (NX2_016t) is in the pinned pool.
			Assert.Equal(66, existingPinned.Length);
			Assert.All(existingPinned, card => Assert.Equal(CardType.MINION, card.Type));
			Assert.All(existingPinned, card => Assert.True(card[(GameTag)1965] > 0));
			var existingPinnedIds = existingPinned.Select(card => card.Id).OrderBy(id => id).ToArray();

			var runtimeImpIds = Cards.All
				.Where(card => card[(GameTag)1965] > 0)
				.Select(card => card.Id)
				.OrderBy(id => id)
			.ToArray();
			Assert.All(runtimeImpIds, id => Assert.Contains(id, PinnedRev835ImpIds));
			Assert.Equal(existingPinnedIds, runtimeImpIds);
		}

		private static void AttackMinion(Game game, Minion attacker, Minion target)
		{
			var task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, attacker) && ReferenceEquals(o.Target, target));
			Assert.NotNull(task);
			Assert.True(game.Process(task));
		}

		private static void AttackHero(Game game, Minion attacker)
		{
			var task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(o.Source, attacker) &&
				ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
			Assert.NotNull(task);
			Assert.True(game.Process(task));
		}

		private static void AttackWithHero(Game game, Minion target)
		{
			var task = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && ReferenceEquals(o.Target, target));
			Assert.NotNull(task);
			Assert.True(game.Process(task));
		}

		[Fact]
		public void Adapt_PublicPath_AllTenChoices()
		{
			var seen = new HashSet<string>();
			for (var seed = 1; seed <= 512 && seen.Count < 10; seed++)
			{
				var game = Create(seed);
				var source = PutInHand(game, "UNG_001");
				Play(game, source);
				Assert.NotNull(game.CurrentPlayer.Choice);
				var choices = game.CurrentPlayer.Choice.Choices.ToArray();
				Assert.Equal(3, choices.Length);
				var chosenId = choices[0];
				var id = game.IdEntityDic[chosenId].Card.Id;
				seen.Add(id);
				Assert.True(game.Process(ChooseTask.Pick(game.CurrentPlayer, chosenId)));
				var adapted = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == "UNG_001");
				AssertAdaptResult(game, adapted, id);
			}

			Assert.Equal(new HashSet<string>
			{
				"UNG_999t2", "UNG_999t3", "UNG_999t4", "UNG_999t5", "UNG_999t6",
				"UNG_999t7", "UNG_999t8", "UNG_999t10", "UNG_999t13", "UNG_999t14"
			}, seen);
		}

		private static void AssertAdaptResult(Game game, Minion target, string id)
		{
			switch (id)
			{
				case "UNG_999t2":
					target.Destroy();
					game.DeathProcessingAndAuraUpdate();
					Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "UNG_999t2t1"));
					break;
				case "UNG_999t3":
					Assert.Equal(target.Card.ATK + 3, target.AttackDamage);
					break;
				case "UNG_999t4":
					Assert.Equal(target.Card.Health + 3, target.Health);
					break;
				case "UNG_999t14":
					Assert.Equal(target.Card.ATK + 1, target.AttackDamage);
					Assert.Equal(target.Card.Health + 1, target.Health);
					break;
				case "UNG_999t5": Assert.True(target.CantBeTargetedBySpells); break;
				case "UNG_999t6": Assert.True(target.HasTaunt); break;
				case "UNG_999t7": Assert.True(target.HasWindfury); break;
				case "UNG_999t8": Assert.True(target.HasDivineShield); break;
				case "UNG_999t10": Assert.True(target.HasStealth); break;
				case "UNG_999t13": Assert.True(target.Poisonous); break;
				default: Assert.Fail($"Unexpected Adapt outcome {id}"); break;
			}
		}

		private static void AssertAdaptTokenResult(Minion target, string id)
		{
			switch (id)
			{
				case "UNG_999t2":
					Assert.True(target.HasDeathrattle);
					break;
				case "UNG_999t3":
					Assert.Equal(target.Card.ATK + 3, target.AttackDamage);
					break;
				case "UNG_999t4":
					Assert.Equal(target.Card.Health + 3, target.Health);
					break;
				case "UNG_999t14":
					Assert.Equal(target.Card.ATK + 1, target.AttackDamage);
					Assert.Equal(target.Card.Health + 1, target.Health);
					break;
				case "UNG_999t5": Assert.True(target.CantBeTargetedBySpells); break;
				case "UNG_999t6": Assert.True(target.HasTaunt); break;
				case "UNG_999t7": Assert.True(target.HasWindfury); break;
				case "UNG_999t8": Assert.True(target.HasDivineShield); break;
				case "UNG_999t10": Assert.True(target.HasStealth); break;
				case "UNG_999t13": Assert.True(target.Poisonous); break;
				default: Assert.Fail($"Unexpected shared Adapt outcome {id}"); break;
			}
		}

		[Theory]
		[InlineData("UNG_001")]
		[InlineData("UNG_002")]
		[InlineData("UNG_047")]
		[InlineData("UNG_075")]
		[InlineData("UNG_100")]
		[InlineData("UNG_103")]
		[InlineData("UNG_834")]
		[InlineData("UNG_915")]
		[InlineData("UNG_961")]
		public void Adapt_RemainingRoots_ConcreteEffects(string id)
		{
			Assert.Contains(id, AdaptRoots);
			var game = Create(251952);
			Minion first = null;
			Minion second = null;
			List<string> choices;
			switch (id)
			{
				case "UNG_001":
				case "UNG_100":
					var source = PutInHand(game, id);
					Play(game, source);
					first = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == id);
					choices = ResolveChoices(game);
					Assert.Single(choices);
					AssertAdaptResult(game, first, choices[0]);
					break;
				case "UNG_002":
					source = PutInHand(game, id);
					Play(game, source);
					first = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == id);
					choices = ResolveChoices(game);
					Assert.Equal(2, choices.Count);
					Assert.NotNull(first.AppliedEnchantments);
					Assert.True(first.AppliedEnchantments.Count >= 2);
					break;
				case "UNG_047":
					first = (Minion)PutOnBoard(game, "CS2_172");
					second = (Minion)PutOnBoard(game, "CS2_168");
					source = PutInHand(game, id);
					Play(game, source, first);
					choices = ResolveChoices(game);
					Assert.Equal(2, choices.Count);
					Assert.True(first.ToBeDestroyed || !game.CurrentPlayer.BoardZone.Contains(first));
					Assert.False(second.ToBeDestroyed && first.ToBeDestroyed);
					Assert.True(game.CurrentPlayer.BoardZone.Any(m => m.Card.Id == id));
					break;
				case "UNG_075":
					source = PutInHand(game, id);
					Play(game, source);
					first = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == id);
					first.IsExhausted = false;
					AttackHero(game, first);
					choices = ResolveChoices(game);
					Assert.Single(choices);
					AssertAdaptResult(game, first, choices[0]);
					break;
				case "UNG_103":
					first = (Minion)PutOnBoard(game, "CS2_172");
					second = (Minion)PutOnBoard(game, "CS2_168");
					source = PutInHand(game, id);
					Play(game, source);
					choices = ResolveChoices(game);
					Assert.Single(choices);
					AssertAdaptResult(game, first, choices[0]);
					Assert.NotNull(first.AppliedEnchantments);
					Assert.NotNull(second.AppliedEnchantments);
					Assert.True(first.AppliedEnchantments.Count >= 1);
					Assert.True(second.AppliedEnchantments.Count >= 1);
					Assert.Equal(first.AppliedEnchantments.Count, second.AppliedEnchantments.Count);
					break;
				case "UNG_834":
					var enemy = (Minion)PutOnBoard(game, "CS2_172", currentPlayer: false);
					source = PutInHand(game, id);
					Play(game, source, enemy);
					Assert.Equal(3, enemy.Damage);
					var tokens = game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "UNG_834t1").ToArray();
					Assert.Equal(3, tokens.Length);
					choices = ResolveChoices(game);
					Assert.Single(choices);
					Assert.All(tokens, m => AssertAdaptTokenResult(m, choices[0]));
					if (choices[0] == "UNG_999t2")
					{
						foreach (var token in tokens)
						{
							token.Destroy();
							game.DeathProcessingAndAuraUpdate();
						}
						Assert.Equal(6, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "UNG_999t2t1"));
					}
					break;
				case "UNG_915":
					first = (Minion)PutOnBoard(game, "CS2_172");
					source = PutInHand(game, id);
					Play(game, source, first);
					choices = ResolveChoices(game);
					Assert.Single(choices);
					AssertAdaptResult(game, first, choices[0]);
					break;
				case "UNG_961":
					first = (Minion)PutOnBoard(game, "CS2_172");
					source = PutInHand(game, id);
					Play(game, source, first);
					choices = ResolveChoices(game);
					Assert.Single(choices);
					AssertAdaptResult(game, first, choices[0]);
					break;
				default:
					Assert.Fail($"Unexpected Adapt root {id}");
					break;
			}
		}

		[Theory]
		[InlineData("LOOT_184", "CS2_232")]
		[InlineData("LOOT_314", "CS2_171")]
		[InlineData("LOOT_370", "CS2_171")]
		[InlineData("LOOT_511", "CS2_172")]
		[InlineData("LOOT_521", "CS2_172")]
		[InlineData("LOOT_540", "EX1_284")]
		public void Recruit_PublicPath_ConcreteDeckFixtures(string id, string fixture)
		{
			Assert.Contains(id, RecruitRoots);
			var game = Create();
			ClearDeck(game.CurrentPlayer);
			if (id == "LOOT_184")
			{
				PutInDeck(game, fixture);
				PutInDeck(game, "EX1_572");
			}
			else if (id == "LOOT_314")
			{
				PutInDeck(game, "CS2_171");
				PutInDeck(game, "CS2_168");
				PutInDeck(game, "CS2_200");
			}
			else if (id == "LOOT_370")
			{
				PutInDeck(game, fixture);
			}
			else if (id == "LOOT_511")
			{
				PutInDeck(game, fixture);
				PutInDeck(game, fixture);
				PutInDeck(game, "CS2_168");
			}
			else if (id == "LOOT_521")
			{
				PutInDeck(game, "CS2_171");
				PutInDeck(game, "CS2_168");
				PutInDeck(game, fixture);
			}
			else
				PutInDeck(game, fixture);
			var owner = game.CurrentPlayer;
			var source = PutInHand(game, id);
			Play(game, source);
			if (id == "LOOT_184" || id == "LOOT_314" || id == "LOOT_511")
			{
				var recruited = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == id);
				recruited.Destroy();
				game.DeathProcessingAndAuraUpdate();
			}
			if (id == "LOOT_521" || id == "LOOT_540")
				End(game);

			Assert.Contains(owner.BoardZone, m => m.Card.Id == fixture);
		if (id == "LOOT_184")
		{
				Assert.DoesNotContain(owner.BoardZone, m => m.Card.Id == "EX1_572");
		}
			if (id == "LOOT_314")
			{
				Assert.Contains(owner.BoardZone, m => m.Card.Id == "CS2_168");
				Assert.DoesNotContain(owner.BoardZone, m => m.Card.Id == "CS2_200");
			}
		if (id == "LOOT_511")
		{
				Assert.Equal(2, owner.BoardZone.Count(m => m.Card.Id == fixture));
				Assert.DoesNotContain(owner.BoardZone, m => m.Card.Id == "CS2_168");
		}
			if (id == "LOOT_521")
			{
				Assert.Contains(owner.BoardZone, m => m.Card.Id == "CS2_171");
				Assert.Contains(owner.BoardZone, m => m.Card.Id == "CS2_168");
			}
		}

		[Fact]
		public void Combat_CloneCapsAndNegativeTargets()
		{
			var game = Create();
			var root = PutInHand(game, "CORE_EX1_002");
			var clone = game.Clone();
			Assert.NotNull(clone);
			Play(clone, clone.CurrentPlayer.HandZone.First(c => c.Card.Id == "CORE_EX1_002"));
			Assert.DoesNotContain(game.CurrentPlayer.BoardZone, m => m.Card.Id == "CORE_EX1_002");

			var noDeck = Create();
			ClearDeck(noDeck.CurrentPlayer);
			var trade = PutInHand(noDeck, "CORE_EX1_002");
			Assert.DoesNotContain(noDeck.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, trade));

			var capped = Create();
			for (var i = capped.CurrentPlayer.BoardZone.Count; i < 7; i++)
				PutOnBoard(capped, "CS2_171");
			var tokenCard = PutInHand(capped, "YOD_041");
			Play(capped, tokenCard);
			ResolveChoices(capped);
			Assert.InRange(capped.CurrentPlayer.BoardZone.Count, 0, 7);
		}
	}
}
