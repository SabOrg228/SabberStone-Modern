// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class UrsocTest
	{
		private const string Ursoc = "EDR_819";

		[Fact]
		public void Battlecry_AttacksBothBoards_AndDeathrattleResurrectsFreshBodies()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			Assert.Equal(9, ursoc.Card.Cost);
			Assert.Equal(6, ursoc.AttackDamage);
			Assert.Equal(8, ursoc.Health);
			Assert.Single(g.Player1.BoardZone);
			Assert.Empty(g.Player2.BoardZone);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal(new[] { BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti }.OrderBy(x => x),
				g.Player1.BoardZone.Select(x => x.Card.Id).OrderBy(x => x));
			Assert.Equal(3, g.Player1.BoardZone.Single(x => x.Card.Id == BoardAndWeaponFixture.Croc).Health);
			Assert.Equal(5, g.Player1.BoardZone.Single(x => x.Card.Id == BoardAndWeaponFixture.Yeti).Health);
		}

		[Fact]
		public void SimultaneousCombatDeath_RemembersTheVictimBeforeUrsocsDeathrattle()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.CoreHound);
			enemy.AttackDamage = 14;
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			Assert.IsType<GraveyardZone>(ursoc.Zone);
			Assert.IsType<GraveyardZone>(enemy.Zone);
			Minion revived = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(BoardAndWeaponFixture.CoreHound, revived.Card.Id);
			Assert.Equal(9, revived.AttackDamage);
			Assert.Equal(5, revived.Health);
		}

		[Fact]
		public void LaterNormalAttack_IsAlsoRemembered()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.PassRound(g);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(g, ursoc, enemy);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void KilledWhileDefending_IsAlsoRemembered()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.EndTurn(g);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(g, enemy, ursoc);
			CardPlayTestHelper.EndTurn(g);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void OtherSourcesKills_AreExcluded()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Health = 10;
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			Assert.Equal(4, enemy.Health);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, enemy);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Empty(g.Player1.BoardZone);
		}

		[Fact]
		public void DivineShieldPreventsKill_AndTheBattlecryIgnoresStealthAndTaunt()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion shield = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Wisp);
			shield.HasDivineShield = true;
			Minion hidden = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			hidden.HasStealth = true;
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Senjin);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			Assert.False(shield.HasDivineShield);
			Assert.Equal(1, shield.Health);
			Assert.Single(g.Player2.BoardZone);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.DoesNotContain(g.Player1.BoardZone, x => x.Card.Id == BoardAndWeaponFixture.Wisp);
		}

		[Fact]
		public void Clone_PreservesVictims_AndNewKillsRemainIsolated()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.PassRound(g);
			Game copy = g.Clone(resetRandomSeed: false);
			var cloneUrsoc = (Minion)copy.IdEntityDic[ursoc.Id];
			Minion enemy = CardPlayTestHelper.Board(copy.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(copy, cloneUrsoc, enemy);
			FixtureGameBuilder.Kill(copy, cloneUrsoc);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal(2, copy.Player1.BoardZone.Count);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void Silence_RemovesResurrection()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "CS2_203", ursoc);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal("CS2_203", Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void Battlecry_UsesRandomOrderAcrossBothBoards_AndStopsOnLethalDamage()
		{
			var outcomes = new System.Collections.Generic.HashSet<bool>();
			for (int seed = 0; seed < 16; seed++)
			{
				Game g = FixtureGameBuilder.NewGame(seed: seed);
				Minion lethal = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
				lethal.AttackDamage = 14;
				Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
				var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
				Assert.IsType<GraveyardZone>(ursoc.Zone);
				outcomes.Add(enemy.Zone is GraveyardZone);
				Assert.Equal(2, g.Player1.BoardZone.Single(m => m.Card.Id == BoardAndWeaponFixture.Croc).AttackDamage);
				Assert.Equal(enemy.Zone is GraveyardZone ? 2 : 1, g.Player1.BoardZone.Count);
			}
			Assert.Equal(2, outcomes.Count);
		}

		[Fact]
		public void Battlecry_WithZeroAttack_StillReceivesCombatDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			var ursoc = (Minion)CardPlayTestHelper.Hand(g, Ursoc);
			ursoc.AttackDamage = 0;
			CardPlayTestHelper.Play(g, ursoc);
			Assert.Equal(12, ursoc.Health);
			Assert.Equal(3, Assert.Single(g.Player2.BoardZone).Health);
		}

		[Fact]
		public void Battlecry_ResolvesVictimDeathrattlesAfterTheWholeAttackSequence()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player2, "EX1_556");
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			Assert.Equal(10, ursoc.Health);
			Minion token = Assert.Single(g.Player2.BoardZone);
			Assert.Equal("skele21", token.Card.Id);
			Assert.Equal(1, token.Health);
		}

		[Fact]
		public void PoisonousKill_IsRememberedOnce()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.PassRound(g);
			ursoc.Poisonous = true;
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Health = 20;
			CardPlayTestHelper.Attack(g, ursoc, enemy);
			FixtureGameBuilder.Kill(g, ursoc);
			Minion revived = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, revived.Card.Id);
			Assert.Equal(5, revived.Health);
		}

		[Fact]
		public void ReturningToHand_ClearsThePreviousVictimEnchantments()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "EX1_049", ursoc); // Youthful Brewmaster.
			Assert.IsType<HandZone>(ursoc.Zone);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Play(g, ursoc);
			Assert.IsType<GraveyardZone>(g.Player1.GraveyardZone.Single(m => m.Card.Id == "EX1_049").Zone);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal("EX1_049", Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void BoardCopy_InheritsVictims()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			var ursoc = (Minion)CardPlayTestHelper.PlayFromHand(g, Ursoc);
			CardPlayTestHelper.PassRound(g);
			var copy = (Minion)CardPlayTestHelper.PlayFromHand(g, "EX1_564", ursoc); // Faceless Manipulator.
			Minion copiedUrsoc = g.Player1.BoardZone.Single(m => m.Id != ursoc.Id);
			Assert.Equal(Ursoc, copiedUrsoc.Card.Id);
			FixtureGameBuilder.Kill(g, copiedUrsoc);
			FixtureGameBuilder.Kill(g, ursoc);
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti }, g.Player1.BoardZone.Select(m => m.Card.Id));
		}
	}
}
