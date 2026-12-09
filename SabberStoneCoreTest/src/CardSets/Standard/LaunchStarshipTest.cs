// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Fixture for the Starship cards: building a ship out of pieces, launching it, the launch discount.</summary>
	internal static class C65Ship
	{
		internal const string Scv = "SC_401", Capacitor = "SC_405", Pod = "SC_409", Barrage = "GDB_845",
			Shells = "SC_411", Starport = "SC_403";
		internal const string Viking = "SC_403a", Liberator = "SC_403b", Raven = "SC_403c", Banshee = "SC_403d",
			Medivac = "SC_403f";
		internal static readonly string[] Pieces = { Viking, Liberator, Raven, Banshee, Medivac };

		internal static Game NewGame() => MinionPlayFixture.NewGame(CardClass.MAGE);

		internal static Minion Pending(Game game) => StarshipMechanics.Construction(game.Player1);

		internal static int Discount(Controller c) => c[GameTag.STARSHIP_LAUNCH_COST_DISCOUNT];

		/// <summary>Puts the pieces on the board and kills them with Naturalize: the ship is under construction.</summary>
		internal static Minion Build(Game game, params string[] pieces)
		{
			foreach (string id in pieces)
			{
				Minion piece = CardPlayTestHelper.Board(game.Player1, id);
				game.Player1.UsedMana = 0;
				FixtureGameBuilder.Kill(game, piece);
			}
			game.Player1.UsedMana = 0;
			Minion ship = Pending(game);
			Assert.NotNull(ship);
			return ship;
		}

		internal static PlayerTask LaunchOption(Game game) =>
			game.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP);

		/// <summary>Launches through the public path with <paramref name="usedMana"/> already spent this turn.</summary>
		internal static Minion Launch(Game game, int usedMana = 0)
		{
			game.Player1.UsedMana = usedMana;
			PlayerTask launch = LaunchOption(game);
			Assert.True(launch != null, "no LAUNCH_STARSHIP option");
			var before = game.Player1.BoardZone.GetAll().ToList();
			Assert.True(game.Process(launch));
			return game.Player1.BoardZone.GetAll().Single(m => m.Card[GameTag.STARSHIP] > 0 && !before.Contains(m));
		}

		internal static Minion[] Enemies(Game game, int n)
		{
			var list = new List<Minion>();
			for (int i = 0; i < n; i++)
				list.Add(CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti));
			return list.ToArray();
		}
	}

	/// <summary>
	/// Starship. The launch discount (player tag STARSHIP_LAUNCH_COST_DISCOUNT) piles up and is spent by
	/// the next launch; a piece's launch effect lives on the ship as the piece's enchantment and fires when the ship is
	/// launched, not when the piece dies. Every effect goes through Options() -> Game.Process().
	/// </summary>
	public class LaunchStarshipTest
	{
		// ---------------- launch discount ----------------

		[Fact]
		public void Launch_NoDiscount_CostsFive()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			C65Ship.Launch(game);
			Assert.Equal(5, game.Player1.UsedMana);
			Assert.Equal(0, C65Ship.Discount(game.Player1));
		}

		[Fact]
		public void Scv_Stats()
		{
			Game game = C65Ship.NewGame();
			Minion scv = FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			Assert.Equal(1, scv.AttackDamage);
			Assert.Equal(3, scv.Health);
			Assert.Equal(1, scv.Card.Cost);
			Assert.True(scv.IsRace(Race.MECHANICAL));
		}

		[Fact]
		public void Scv_Battlecry_NextLaunchCostsTwoLess()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			Assert.Equal(2, C65Ship.Discount(game.Player1));
			C65Ship.Launch(game, usedMana: 7); // 3 mana left: enough only with the discount
			Assert.Equal(10, game.Player1.UsedMana);
		}

		[Fact]
		public void Discount_IsSpentByTheNextLaunchOnly()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			C65Ship.Launch(game, usedMana: 7);
			Assert.Equal(0, C65Ship.Discount(game.Player1));
			C65Ship.Build(game, C65Ship.Capacitor);
			game.Player1.UsedMana = 6; // 4 left: a full-price launch is out of reach
			Assert.Null(C65Ship.LaunchOption(game));
			C65Ship.Launch(game, usedMana: 5);
			Assert.Equal(10, game.Player1.UsedMana);
		}

		[Fact]
		public void Discount_NotEnoughManaForTheDiscountedCost_NoLaunchOption()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			game.Player1.UsedMana = 8; // 2 left, the launch costs 3
			Assert.Null(C65Ship.LaunchOption(game));
			Assert.Equal(2, C65Ship.Discount(game.Player1));
		}

		[Fact]
		public void Discount_Accumulates_TwoScvsMakeTheLaunchCostOne()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			Assert.Equal(4, C65Ship.Discount(game.Player1));
			game.Player1.UsedMana = 9;
			Assert.NotNull(C65Ship.LaunchOption(game));
			C65Ship.Launch(game, usedMana: 9);
			Assert.Equal(10, game.Player1.UsedMana);
			Assert.Equal(0, C65Ship.Discount(game.Player1));
		}

		[Fact]
		public void Discount_FloorsAtZero_LaunchWithoutMana()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			for (int i = 0; i < 3; i++)
				FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			Assert.Equal(6, C65Ship.Discount(game.Player1));
			C65Ship.Launch(game, usedMana: 10); // no mana left
			Assert.Equal(10, game.Player1.UsedMana);
			Assert.Equal(0, C65Ship.Discount(game.Player1));
		}

		[Fact]
		public void Discount_SurvivesTurns_AndBelongsToItsPlayer()
		{
			Game game = C65Ship.NewGame();
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, C65Ship.Discount(game.Player1));
			Assert.Equal(0, C65Ship.Discount(game.Player2));
		}

		[Fact]
		public void Discount_IsCopiedByClone()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(2, C65Ship.Discount(clone.Player1));
			clone.Player1.UsedMana = 7;
			Assert.True(clone.Process(C65Ship.LaunchOption(clone)));
			Assert.Equal(10, clone.Player1.UsedMana);
			Assert.Equal(0, C65Ship.Discount(clone.Player1));
			Assert.Equal(2, C65Ship.Discount(game.Player1));
		}

		// ---------------- SC_411 Concussive Shells ----------------

		[Fact]
		public void ConcussiveShells_DamagesAMinion_GainsArmor_AndDiscountsTheLaunch()
		{
			Game game = C65Ship.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable shells = CardPlayTestHelper.PlayFromHand(game, C65Ship.Shells, yeti);
			Assert.Equal(1, shells.Card.Cost);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(2, C65Ship.Discount(game.Player1));
		}

		[Fact]
		public void ConcussiveShells_CanHitAHero()
		{
			Game game = C65Ship.NewGame();
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Shells, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(2, game.Player1.Hero.Armor);
		}

		[Fact]
		public void ConcussiveShells_StacksWithScv()
		{
			Game game = C65Ship.NewGame();
			FixtureGameBuilder.PlayMinion(game, C65Ship.Scv);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Shells, game.Player2.Hero);
			Assert.Equal(4, C65Ship.Discount(game.Player1));
		}

		[Fact]
		public void ConcussiveShells_IsASpell_SpellDamageAdds()
		{
			Game game = C65Ship.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_142"); // Kobold Geomancer, Spell Damage +1
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Shells, yeti);
			Assert.Equal(3, yeti.Damage);
		}

		[Fact]
		public void ConcussiveShells_KillsASmallMinion()
		{
			Game game = C65Ship.NewGame();
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Shells, raider);
			Assert.True(raider.Zone is GraveyardZone);
			Assert.Equal(2, C65Ship.Discount(game.Player1));
		}

		// ---------------- SC_405 Ultra-Capacitor ----------------

		[Fact]
		public void UltraCapacitor_IsAStarshipPiece_Stats()
		{
			Game game = C65Ship.NewGame();
			Minion cap = FixtureGameBuilder.PlayMinion(game, C65Ship.Capacitor);
			Assert.Equal(1, cap.Card[GameTag.STARSHIP_PIECE]);
			Assert.Equal(2, cap.Card.Cost);
			Assert.Equal(1, cap.AttackDamage);
			Assert.Equal(1, cap.Health);
		}

		[Fact]
		public void UltraCapacitor_Battlecry_PlusOnePerOtherFriendlyMinion()
		{
			Game game = C65Ship.NewGame();
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			C65Ship.Enemies(game, 2);
			Minion cap = FixtureGameBuilder.PlayMinion(game, C65Ship.Capacitor);
			Assert.Equal(4, cap.AttackDamage);
			Assert.Equal(4, cap.Health);
		}

		[Fact]
		public void UltraCapacitor_Battlecry_AloneGainsNothing()
		{
			Game game = C65Ship.NewGame();
			Minion cap = FixtureGameBuilder.PlayMinion(game, C65Ship.Capacitor);
			Assert.Equal(1, cap.AttackDamage);
			Assert.Equal(1, cap.Health);
		}

		[Fact]
		public void UltraCapacitor_Piece_ShipCarriesTheLaunchEnchantment_OnlyBaseStats()
		{
			Game game = C65Ship.NewGame();
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion cap = FixtureGameBuilder.PlayMinion(game, C65Ship.Capacitor); // 4/4 with its battlecry
			FixtureGameBuilder.Kill(game, cap);
			Minion ship = C65Ship.Pending(game);
			Assert.Equal(1, ship.AttackDamage);
			Assert.Equal(1, ship.BaseHealth);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(ship, "SC_405te"));
			Assert.False(LocationAndEnchantFixture.HasEnchantment(ship, "SC_405e"));
		}

		[Fact]
		public void UltraCapacitor_Launch_PlusOnePerOtherFriendlyMinion()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			Minion ship = C65Ship.Launch(game);
			Assert.Equal(3, ship.AttackDamage);
			Assert.Equal(3, ship.Health);
		}

		[Fact]
		public void UltraCapacitor_Launch_CountsAtLaunch_NotAtDeath()
		{
			Game game = C65Ship.NewGame();
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			C65Ship.Build(game, C65Ship.Capacitor); // one other minion when the piece dies
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			Minion ship = C65Ship.Launch(game);
			Assert.Equal(4, ship.AttackDamage); // 1 + three other minions
			Assert.Equal(4, ship.Health);
		}

		[Fact]
		public void UltraCapacitor_Launch_TheShipItselfIsNotCounted()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor);
			Minion ship = C65Ship.Launch(game);
			Assert.Equal(1, ship.AttackDamage);
			Assert.Equal(1, ship.Health);
		}

		[Fact]
		public void UltraCapacitor_TwoPieces_EachTriggersOnLaunch()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Capacitor, C65Ship.Capacitor);
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion ship = C65Ship.Launch(game);
			Assert.Equal(4, ship.AttackDamage); // 2 + 1 + 1
			Assert.Equal(4, ship.Health);
		}

		// ---------------- SC_409 Missile Pod ----------------

		[Fact]
		public void MissilePod_IsAStarshipPiece_Stats()
		{
			Game game = C65Ship.NewGame();
			Minion pod = FixtureGameBuilder.PlayMinion(game, C65Ship.Pod);
			Assert.Equal(1, pod.Card[GameTag.STARSHIP_PIECE]);
			Assert.Equal(2, pod.Card.Cost);
			Assert.Equal(1, pod.AttackDamage);
			Assert.Equal(3, pod.Health);
		}

		[Fact]
		public void MissilePod_Battlecry_OneDamageToAllEnemies()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 2);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, C65Ship.Pod);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.All(enemies, e => Assert.Equal(1, e.Damage));
			Assert.Equal(0, friend.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void MissilePod_Piece_ShipCarriesTheEnchantment_NothingOnDeath()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 1);
			Minion pod = CardPlayTestHelper.Board(game.Player1, C65Ship.Pod);
			FixtureGameBuilder.Kill(game, pod);
			Minion ship = C65Ship.Pending(game);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(ship, "SC_409e"));
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(0, enemies[0].Damage);
		}

		[Fact]
		public void MissilePod_Launch_OneDamageToAllEnemies()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 2);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			C65Ship.Build(game, C65Ship.Pod);
			C65Ship.Launch(game);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.All(enemies, e => Assert.Equal(1, e.Damage));
			Assert.Equal(0, friend.Damage);
		}

		[Fact]
		public void MissilePod_Launch_KillsAOneHealthEnemy()
		{
			Game game = C65Ship.NewGame();
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			C65Ship.Build(game, C65Ship.Pod);
			C65Ship.Launch(game);
			Assert.True(raider.Zone is GraveyardZone);
		}

		[Fact]
		public void MissilePod_TwoPods_LaunchDealsTwo()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 1);
			C65Ship.Build(game, C65Ship.Pod, C65Ship.Pod);
			C65Ship.Launch(game);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(2, enemies[0].Damage);
		}

		// ---------------- GDB_845 Laser Barrage ----------------

		[Fact]
		public void LaserBarrage_Stats_TargetsMinionsOnly()
		{
			Game game = C65Ship.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable barrage = CardPlayTestHelper.Hand(game, C65Ship.Barrage);
			Assert.Equal(2, barrage.Card.Cost);
			Assert.Contains(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(o.Source, barrage) && ReferenceEquals(o.Target, yeti));
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				ReferenceEquals(o.Source, barrage) && ReferenceEquals(o.Target, game.Player2.Hero));
		}

		[Fact]
		public void LaserBarrage_NoShip_ThreeDamageToTheTargetOnly()
		{
			Game game = C65Ship.NewGame();
			Minion[] row = C65Ship.Enemies(game, 3);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Barrage, row[1]);
			Assert.Equal(3, row[1].Damage);
			Assert.Equal(0, row[0].Damage);
			Assert.Equal(0, row[2].Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void LaserBarrage_BuildingAShip_AlsoDamagesBothNeighbors()
		{
			Game game = C65Ship.NewGame();
			Minion[] row = C65Ship.Enemies(game, 3);
			C65Ship.Build(game, C65Ship.Capacitor);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Barrage, row[1]);
			Assert.All(row, m => Assert.Equal(3, m.Damage));
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void LaserBarrage_BuildingAShip_TargetAtTheEdge_OneNeighbor()
		{
			Game game = C65Ship.NewGame();
			Minion[] row = C65Ship.Enemies(game, 3);
			C65Ship.Build(game, C65Ship.Capacitor);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Barrage, row[0]);
			Assert.Equal(3, row[0].Damage);
			Assert.Equal(3, row[1].Damage);
			Assert.Equal(0, row[2].Damage);
		}

		[Fact]
		public void LaserBarrage_BuildingAShip_SpellDamageAddsToEveryone()
		{
			Game game = C65Ship.NewGame();
			Minion[] row = C65Ship.Enemies(game, 3);
			C65Ship.Build(game, C65Ship.Capacitor);
			CardPlayTestHelper.Board(game.Player1, "CS2_142");
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Barrage, row[1]);
			Assert.All(row, m => Assert.Equal(4, m.Damage));
		}

		[Fact]
		public void LaserBarrage_TheOpponentBuildingAShip_DoesNotCount()
		{
			Game game = C65Ship.NewGame();
			Minion[] row = C65Ship.Enemies(game, 3);
			Minion piece = CardPlayTestHelper.Board(game.Player2, C65Ship.Capacitor);
			FixtureGameBuilder.Kill(game, piece);
			Assert.NotNull(StarshipMechanics.Construction(game.Player2));
			Assert.Null(C65Ship.Pending(game));
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Barrage, row[1]);
			Assert.Equal(3, row[1].Damage);
			Assert.Equal(0, row[0].Damage);
			Assert.Equal(0, row[2].Damage);
		}

		[Fact]
		public void LaserBarrage_NeighborShip_DormantShipIsNotAffected()
		{
			Game game = C65Ship.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion ship = C65Ship.Build(game, C65Ship.Capacitor);
			Assert.Equal(1, ship.ZonePosition);
			CardPlayTestHelper.PlayFromHand(game, C65Ship.Barrage, mine);
			Assert.Equal(3, mine.Damage);
			Assert.Equal(0, ship.Damage);
			Assert.Same(ship, C65Ship.Pending(game));
		}

		// ---------------- SC_403 Starport ----------------

		[Fact]
		public void Starport_IsALocation_CostTwo_TwoCharges()
		{
			Game game = C65Ship.NewGame();
			Location port = LocationAndEnchantFixture.PlayLocation(game, C65Ship.Starport);
			Assert.Equal(2, port.Card.Cost);
			Assert.Equal(2, port.Durability);
		}

		[Fact]
		public void Starport_Activation_SummonsATwoOneStarshipPiece()
		{
			Game game = C65Ship.NewGame();
			Location port = LocationAndEnchantFixture.PlayLocation(game, C65Ship.Starport);
			LocationAndEnchantFixture.Activate(game, port);
			Minion piece = game.Player1.BoardZone.OfType<Minion>().Single(m => m.Card.Type == CardType.MINION);
			Assert.Contains(piece.Card.Id, C65Ship.Pieces);
			Assert.Equal(1, piece.Card[GameTag.STARSHIP_PIECE]);
			Assert.Equal(2, piece.AttackDamage);
			Assert.Equal(1, piece.Health);
			Assert.Equal(1, port.Durability);
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION);
		}

		[Fact]
		public void Starport_Activation_ReachesEveryPiece()
		{
			Game game = C65Ship.NewGame();
			var seen = new HashSet<string>();
			for (int i = 0; i < 60 && seen.Count < C65Ship.Pieces.Length; i++)
			{
				game.Player1.UsedMana = 0;
				Location port = LocationAndEnchantFixture.PlayLocation(game, C65Ship.Starport);
				LocationAndEnchantFixture.Activate(game, port);
				Minion piece = game.Player1.BoardZone.OfType<Minion>().Single(m => m.Card.Type == CardType.MINION);
				Assert.Contains(piece.Card.Id, C65Ship.Pieces);
				seen.Add(piece.Card.Id);
				CardPlayTestHelper.Clear(game.Player1.BoardZone);
			}
			Assert.Equal(C65Ship.Pieces.OrderBy(s => s), seen.OrderBy(s => s));
		}

		[Fact]
		public void Starport_FullBoard_SummonsNothing()
		{
			Game game = C65Ship.NewGame();
			Location port = LocationAndEnchantFixture.PlayLocation(game, C65Ship.Starport);
			while (game.Player1.BoardZone.Count < 7)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			LocationAndEnchantFixture.Activate(game, port);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(1, port.Durability);
		}

		[Theory]
		[InlineData("SC_403a")]
		[InlineData("SC_403b")]
		[InlineData("SC_403c")]
		[InlineData("SC_403d")]
		[InlineData("SC_403f")]
		public void StarportPieces_AreTwoOneStarshipPieces_WithALaunchEnchantment(string id)
		{
			Game game = C65Ship.NewGame();
			Minion piece = FixtureGameBuilder.PlayMinion(game, id);
			Assert.Equal(2, piece.AttackDamage);
			Assert.Equal(1, piece.Health);
			Assert.Equal(1, piece.Card[GameTag.STARSHIP_PIECE]);
			Assert.True(Cards.FromId(id + "e").Implemented);
			Minion ship = C65Ship.Build(game, id);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(ship, id + "e"));
		}

		[Fact]
		public void Viking_Launch_GainsFiveArmor_NotOnDeath()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Viking);
			Assert.Equal(0, game.Player1.Hero.Armor);
			C65Ship.Launch(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void Viking_TwoOfThem_TenArmor()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Viking, C65Ship.Viking);
			C65Ship.Launch(game);
			Assert.Equal(10, game.Player1.Hero.Armor);
		}

		[Fact]
		public void Viking_CloneLaunchesTheSame_OriginalUntouched()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Viking);
			Game clone = game.Clone(resetRandomSeed: false);
			C65Ship.Launch(clone);
			Assert.Equal(5, clone.Player1.Hero.Armor);
			Assert.Equal(0, game.Player1.Hero.Armor);
			C65Ship.Launch(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}

		[Fact]
		public void Liberator_Launch_TwoDamageToAllEnemyMinions()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 2);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			C65Ship.Build(game, C65Ship.Liberator);
			Assert.All(enemies, e => Assert.Equal(0, e.Damage));
			C65Ship.Launch(game);
			Assert.All(enemies, e => Assert.Equal(2, e.Damage));
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(0, friend.Damage);
		}

		[Fact]
		public void Raven_Launch_TwoDifferentRandomBonusEffects()
		{
			Game game = C65Ship.NewGame();
			Minion ship = C65Ship.Build(game, C65Ship.Raven);
			Assert.Empty(C65Bonus.Effects(ship));
			Minion launched = C65Ship.Launch(game);
			Assert.Equal(2, C65Bonus.Effects(launched).Count);
		}

		[Fact]
		public void Banshee_Launch_ThreeDamageToOneRandomEnemy()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 2);
			C65Ship.Build(game, C65Ship.Banshee);
			C65Ship.Launch(game);
			int total = (30 - game.Player2.Hero.Health) + enemies.Sum(e => e.Damage);
			Assert.Equal(3, total);
			Assert.Equal(1, new[] { 30 - game.Player2.Hero.Health }.Concat(enemies.Select(e => e.Damage)).Count(d => d == 3));
		}

		[Fact]
		public void Banshee_Launch_OnlyEnemyHero_HitsTheHero()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Banshee);
			C65Ship.Launch(game);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void Medivac_Launch_SummonsTwoTauntMarines()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Medivac);
			Minion ship = C65Ship.Launch(game);
			Minion[] marines = game.Player1.BoardZone.Where(m => m.Card.Id == "SC_403t").ToArray();
			Assert.Equal(2, marines.Length);
			Assert.All(marines, m =>
			{
				Assert.Equal(2, m.AttackDamage);
				Assert.Equal(2, m.Health);
				Assert.True(m.HasTaunt);
			});
		}

		[Fact]
		public void Medivac_Launch_FullBoard_SummonsOnlyWhatFits()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Medivac);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			Assert.Equal(6, game.Player1.BoardZone.Count); // five minions and the pending ship
			C65Ship.Launch(game);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "SC_403t"));
		}

		[Fact]
		public void MixedPieces_AllLaunchEffectsFire_Once()
		{
			Game game = C65Ship.NewGame();
			Minion[] enemies = C65Ship.Enemies(game, 1);
			C65Ship.Build(game, C65Ship.Viking, C65Ship.Pod, C65Ship.Liberator);
			C65Ship.Launch(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
			Assert.Equal(29, game.Player2.Hero.Health);
			Assert.Equal(3, enemies[0].Damage); // 1 from the Pod, 2 from the Liberator
		}

		[Fact]
		public void LaunchedShip_DoesNotRepeatItsEffects_WhenAnotherShipIsBuilt()
		{
			Game game = C65Ship.NewGame();
			C65Ship.Build(game, C65Ship.Viking);
			C65Ship.Launch(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
			C65Ship.Build(game, C65Ship.Capacitor);
			C65Ship.Launch(game);
			Assert.Equal(5, game.Player1.Hero.Armor);
		}
	}
}
