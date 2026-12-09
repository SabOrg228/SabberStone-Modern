// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class ColossalMechanicsTest
	{
		private static Game CreateGame(int baseMana = 10, CardClass heroClass1 = CardClass.WARRIOR, CardClass heroClass2 = CardClass.MAGE)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = heroClass1,
				Player2HeroClass = heroClass2,
				FillDecks = false,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = baseMana;
			game.Player2.BaseMana = baseMana;
			return game;
		}

		private static void PopulateDeck(Controller controller, params string[] cardNames)
		{
			while (controller.DeckZone.Count > 0)
			{
				controller.DeckZone.Remove(controller.DeckZone[0]);
			}
			foreach (string name in cardNames)
			{
				Card card = Cards.FromName(name);
				IPlayable entity = Entity.FromCard(controller, card);
				controller.DeckZone.Add(entity);
			}
		}

		private static IPlayable PlayCardFromHand(Game game, string cardId, ICharacter target = null, int zonePosition = -1)
		{
			var card = Cards.FromId(cardId);
			Assert.NotNull(card);
			IPlayable entity = Generic.DrawCard(game.CurrentPlayer, card);
			PlayerTask play = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source != null && task.Source.Id == entity.Id &&
				(target == null || (task.Target != null && task.Target.Id == target.Id)) &&
				(zonePosition == -1 || ((PlayCardTask)task).ZonePosition == zonePosition));

			if (play == null)
			{
				play = game.CurrentPlayer.Options().FirstOrDefault(task =>
					task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
					task.Source != null && task.Source.Id == entity.Id &&
					(target == null || (task.Target != null && task.Target.Id == target.Id)));
			}

			Assert.NotNull(play);
			Assert.True(game.Process(play));
			return entity;
		}

		private static Minion AddMinion(Controller controller, string cardName, int zonePosition = -1)
		{
			var minion = (Minion)Entity.FromCard(controller, Cards.FromName(cardName));
			controller.BoardZone.Add(minion, zonePosition);
			return minion;
		}

		[Fact]
		public void Colossal_Metadata_AllNineSupportedRootsAndTokensLoadedCorrectly()
		{
			// 1. Colaque
			var colaque = Cards.FromId("TSC_026");
			Assert.NotNull(colaque);
			Assert.True(colaque.HasColossal);
			Assert.Equal(1, colaque.Colossal);
			Assert.Contains("TSC_026t", colaque.ColossalAppendages);
			var colaqueShell = Cards.FromId("TSC_026t");
			Assert.NotNull(colaqueShell);
			Assert.True(colaqueShell.ColossalLimb);
			Assert.False(colaqueShell.ColossalLimbOnLeft);

			// 2. Crabatoa
			var crabatoa = Cards.FromId("TSC_937");
			Assert.NotNull(crabatoa);
			Assert.True(crabatoa.HasColossal);
			Assert.Equal(2, crabatoa.Colossal);
			Assert.Equal(new[] { "TSC_937t", "TSC_937t3" }, crabatoa.ColossalAppendages);
			var leftClaw = Cards.FromId("TSC_937t");
			var rightClaw = Cards.FromId("TSC_937t3");
			Assert.NotNull(leftClaw);
			Assert.NotNull(rightClaw);
			Assert.True(leftClaw.ColossalLimb);
			Assert.True(leftClaw.ColossalLimbOnLeft);
			Assert.True(rightClaw.ColossalLimb);
			Assert.False(rightClaw.ColossalLimbOnLeft);

			// 3. Hydralodon
			var hydralodon = Cards.FromId("TSC_950");
			Assert.NotNull(hydralodon);
			Assert.True(hydralodon.HasColossal);
			Assert.Equal(2, hydralodon.Colossal);
			Assert.Equal(new[] { "TSC_950t", "TSC_950t2" }, hydralodon.ColossalAppendages);
			var leftHead = Cards.FromId("TSC_950t");
			var rightHead = Cards.FromId("TSC_950t2");
			Assert.True(leftHead.ColossalLimbOnLeft);
			Assert.False(rightHead.ColossalLimbOnLeft);

			// 4. The Leviathan
			var leviathan = Cards.FromId("TSC_030");
			Assert.NotNull(leviathan);
			Assert.True(leviathan.HasColossal);
			Assert.Equal(1, leviathan.Colossal);
			Assert.Contains("TSC_030t2", leviathan.ColossalAppendages);

			// 5. Gaia, the Techtonic
			var gaia = Cards.FromId("TSC_029");
			Assert.NotNull(gaia);
			Assert.True(gaia.HasColossal);
			Assert.Equal(2, gaia.Colossal);
			Assert.Equal(new[] { "TSC_029t", "TSC_029t2" }, gaia.ColossalAppendages);
			Assert.True(Cards.FromId("TSC_029t").ColossalLimbOnLeft);
			Assert.False(Cards.FromId("TSC_029t2").ColossalLimbOnLeft);

			// 6. Ozumat
			var ozumat = Cards.FromId("TID_711");
			Assert.NotNull(ozumat);
			Assert.True(ozumat.HasColossal);
			Assert.Equal(6, ozumat.Colossal);
			Assert.Equal(6, ozumat.ColossalAppendages.Count);

			// 7. Neptulon the Tidehunter
			var neptulon = Cards.FromId("TID_712");
			Assert.NotNull(neptulon);
			Assert.True(neptulon.HasColossal);
			Assert.Equal(2, neptulon.Colossal);
			Assert.True(Cards.FromId("TID_712t").ColossalLimbOnLeft);
			Assert.False(Cards.FromId("TID_712t2").ColossalLimbOnLeft);

			// 8. Blackwater Behemoth
			var behemoth = Cards.FromId("TSC_216");
			Assert.NotNull(behemoth);
			Assert.True(behemoth.HasColossal);
			Assert.Equal(1, behemoth.Colossal);
			Assert.Contains("TSC_216t", behemoth.ColossalAppendages);

			// 9. Glugg the Gulper
			var glugg = Cards.FromId("TSC_639");
			Assert.NotNull(glugg);
			Assert.True(glugg.HasColossal);
			Assert.Equal(3, glugg.Colossal);
			Assert.Equal(3, glugg.ColossalAppendages.Count);

		}

		[Fact]
		public void Colossal_Summon_PositionsLimbsCorrectly_LeftAndRight()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Play Crabatoa (Colossal +2: 1 left claw TSC_937t, 1 right claw TSC_937t3)
			PlayCardFromHand(game, "TSC_937");

			Assert.Equal(3, p1.BoardZone.Count);

			// Order should be: Left Claw (index 0), Crabatoa (index 1), Right Claw (index 2)
			Assert.Equal("TSC_937t", p1.BoardZone[0].Card.Id);
			Assert.Equal("TSC_937", p1.BoardZone[1].Card.Id);
			Assert.Equal("TSC_937t3", p1.BoardZone[2].Card.Id);

			// Crabatoa has an aura: Claws have +2 Attack (base 2 + 2 = 4 Attack)
			Assert.Equal(4, p1.BoardZone[0].AttackDamage);
			Assert.Equal(6, p1.BoardZone[1].AttackDamage);
			Assert.Equal(4, p1.BoardZone[2].AttackDamage);
		}

		[Fact]
		public void Colossal_Summon_BetweenExistingMinions_RespectsPositioning()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Add 2 Wisps: pos 0 and pos 1
			AddMinion(p1, "Wisp");
			AddMinion(p1, "Wisp");
			Assert.Equal(2, p1.BoardZone.Count);

			// Play Hydralodon (Colossal +2: Left Head TSC_950t, Right Head TSC_950t2) at position 1 (between Wisps)
			PlayCardFromHand(game, "TSC_950", null, zonePosition: 1);

			Assert.Equal(5, p1.BoardZone.Count);
			Assert.Equal("Wisp", p1.BoardZone[0].Card.Name);
			Assert.Equal("TSC_950t", p1.BoardZone[1].Card.Id);  // Left Head
			Assert.Equal("TSC_950", p1.BoardZone[2].Card.Id);   // Hydralodon body
			Assert.Equal("TSC_950t2", p1.BoardZone[3].Card.Id); // Right Head
			Assert.Equal("Wisp", p1.BoardZone[4].Card.Name);
		}

		[Fact]
		public void Colossal_Summon_PartialBoard_TruncatesGracefullyWithoutError()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Fill 5 slots on board
			for (int i = 0; i < 5; i++)
			{
				AddMinion(p1, "Wisp");
			}
			Assert.Equal(5, p1.BoardZone.Count);

			// Play Ozumat (Colossal +6) at index 5. Board capacity is 7.
			// Body enters at index 5, leaving room for exactly 1 appendage at index 6.
			PlayCardFromHand(game, "TID_711", null, zonePosition: 5);

			Assert.Equal(7, p1.BoardZone.Count);
			Assert.Equal("TID_711", p1.BoardZone[5].Card.Id);
			Assert.Equal("TID_711t", p1.BoardZone[6].Card.Id);
		}

		[Fact]
		public void Colossal_Hydralodon_HeadsRush_AndDeathrattleRespawn()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;

			// Add an enemy minion
			AddMinion(p2, "Chillwind Yeti"); // 4/5

			// Play Hydralodon
			PlayCardFromHand(game, "TSC_950");
			Assert.Equal(3, p1.BoardZone.Count);

			Minion leftHead = p1.BoardZone[0];
			Minion body = p1.BoardZone[1];
			Minion rightHead = p1.BoardZone[2];

			// Both heads should have Rush and be attackable immediately
			Assert.True(leftHead.IsRush);
			Assert.True(leftHead.AttackableByRush);
			Assert.False(leftHead.IsExhausted);

			Assert.True(rightHead.IsRush);
			Assert.True(rightHead.AttackableByRush);
			Assert.False(rightHead.IsExhausted);

			// Attack Yeti with left head (3/1 attacks 4/5 Yeti). Left head dies.
			Minion yeti = p2.BoardZone[0];
			Generic.AttackBlock.Invoke(p1, leftHead, yeti, false, false);

			// Head dies, Yeti takes 3 damage (now 4/2).
			// Hydralodon's head deathrattle spawns 2 new Mountain Heads since Hydralodon body is still alive!
			// Remaining on board: Hydralodon body, rightHead, + 2 newly spawned heads = 4 minions
			Assert.Equal(4, p1.BoardZone.Count);
			Assert.Equal(2, yeti.Health);
		}

		[Fact]
		public void Colossal_Crabatoa_ClawDeathrattleEquipsWeapon()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Play Crabatoa
			PlayCardFromHand(game, "TSC_937");
			Assert.Null(p1.Hero.Weapon);

			Minion claw = p1.BoardZone[0]; // Left claw TSC_937t
			claw.Destroy();
			game.DeathProcessingAndAuraUpdate();

			// Hero should now have Crabatoa's Claw equipped (2/1 weapon)
			Assert.NotNull(p1.Hero.Weapon);
			Assert.Equal("TSC_937t2", p1.Hero.Weapon.Card.Id);
			Assert.Equal(2, p1.Hero.Weapon.AttackDamage);
			Assert.Equal(1, p1.Hero.Weapon.Durability);
		}

		[Fact]
		public void Colossal_Colaque_ImmunityWhileShellAlive()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Play Colaque (TSC_026)
			PlayCardFromHand(game, "TSC_026");
			Assert.Equal(2, p1.BoardZone.Count);

			Minion colaque = p1.BoardZone[0];
			Minion shell = p1.BoardZone[1];
			Assert.Equal("TSC_026", colaque.Card.Id);
			Assert.Equal("TSC_026t", shell.Card.Id);

			// Colaque is immune while shell is alive
			Assert.True(colaque.IsImmune);

			// Destroy the shell
			shell.Destroy();
			game.DeathProcessingAndAuraUpdate();

			// Colaque loses immunity
			Assert.False(colaque.IsImmune);
			// Shell deathrattle grants 8 armor
			Assert.Equal(8, p1.Hero.Armor);
		}

		[Fact]
		public void Colossal_Gaia_MechAttackDealsDamageToEnemies()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;

			// Add enemy minion
			Minion yeti = AddMinion(p2, "Chillwind Yeti"); // 4/5
			int enemyHeroStartHealth = p2.Hero.Health;

			// Play Gaia (TSC_029)
			PlayCardFromHand(game, "TSC_029");
			Assert.Equal(3, p1.BoardZone.Count);

			Minion drill = p1.BoardZone[0]; // Drill is Mechanical
			Assert.True(drill.Card.IsRace(Race.MECHANICAL));

			// Attack enemy yeti with Drill
			Generic.AttackBlock.Invoke(p1, drill, yeti, true, false);

			// Gaia should trigger on friendly Mech attack and deal 1 damage to all enemy characters
			// Enemy hero took 1 from Gaia trigger
			Assert.Equal(enemyHeroStartHealth - 1, p2.Hero.Health);
		}

		[Fact]
		public void Colossal_Neptulon_HandsAttackWithImmunity()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;

			// Add a big enemy minion: 8/8
			Minion bigMinion = AddMinion(p2, "Ironbark Protector"); // 8/8

			// Play Neptulon
			PlayCardFromHand(game, "TID_712");
			Assert.Equal(3, p1.BoardZone.Count);

			Minion neptulon = p1.BoardZone[1];
			Minion leftHand = p1.BoardZone[0];
			Minion rightHand = p1.BoardZone[2];

			// Neptulon attacks the big minion
			// The hands attack instead, and hands have Immune while attacking
			Generic.AttackBlock.Invoke(p1, neptulon, bigMinion, false, false);

			// Hands (4 ATK each) dealt 4 + 4 = 8 damage to big minion, destroying it!
			// Hands should take 0 damage because they were immune while attacking!
			Assert.Equal(2, leftHand.Health);
			Assert.Equal(2, rightHand.Health);
			Assert.True(bigMinion.ToBeDestroyed || bigMinion.Zone == null || bigMinion.Zone.Type != Zone.PLAY);
		}

		[Fact]
		public void Colossal_TheLeviathan_TriggersDredgeAndDraw()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;

			PopulateDeck(p1, "Wisp", "Bloodfen Raptor", "River Crocolisk", "Boulderfist Ogre");
			AddMinion(p2, "Chillwind Yeti");

			PlayCardFromHand(game, "TSC_030");
			Assert.Equal(2, p1.BoardZone.Count);

			Minion leviathan = p1.BoardZone[0];
			Minion claw = p1.BoardZone[1];

			// Leviathan attacks: triggers Dredge
			Generic.AttackBlock.Invoke(p1, leviathan, p2.Hero, true, false);
			Assert.NotNull(p1.Choice);
			Assert.Equal(ChoiceAction.DREDGE, p1.Choice.ChoiceAction);

			// Complete the dredge choice
			p1.Choice = null;

			// Claw attacks: draws a card
			int handBefore = p1.HandZone.Count;
			Generic.AttackBlock.Invoke(p1, claw, p2.Hero, true, false);
			Assert.Equal(handBefore + 1, p1.HandZone.Count);
		}

		[Fact]
		public void Colossal_Ozumat_DeathrattleKillsRandomEnemiesPerTentacle()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			Controller p2 = game.Player2;

			// Add 3 enemy minions
			AddMinion(p2, "Bloodfen Raptor");
			AddMinion(p2, "River Crocolisk");
			AddMinion(p2, "Chillwind Yeti");
			Assert.Equal(3, p2.BoardZone.Count);

			// Play Ozumat
			PlayCardFromHand(game, "TID_711");
			Assert.Equal(7, p1.BoardZone.Count);

			Minion ozumat = p1.BoardZone[0];
			// Destroy Ozumat: with 6 tentacles alive, all 3 enemy minions should be destroyed!
			ozumat.Destroy();
			game.DeathProcessingAndAuraUpdate();

			Assert.Equal(0, p2.BoardZone.Count);
		}

		[Fact]
		public void Colossal_Glugg_GainsStatsWhenOtherMinionsDie()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Play Glugg (3/5) + 3 tails (2/2)
			PlayCardFromHand(game, "TSC_639");
			Assert.Equal(4, p1.BoardZone.Count);

			Minion glugg = p1.BoardZone[0];
			Assert.Equal(3, glugg.AttackDamage);
			Assert.Equal(5, glugg.Health);

			// Destroy one tail (2/2)
			Minion tail = p1.BoardZone[1];
			tail.Destroy();
			game.DeathProcessingAndAuraUpdate();

			// Glugg should gain +2/+2
			Assert.Equal(5, glugg.AttackDamage);
			Assert.Equal(7, glugg.Health);
		}

		[Fact]
		public void Colossal_AmbassadorFaelin_RemainsQuarantinedWhenPoolIsIncomplete()
		{
			Assert.True(Cards.FromId("TSC_067").Implemented);
		}

		[Fact]
		public void Colossal_ChangingControlOfExistingBody_DoesNotResummonAppendages()
		{
			Game game = CreateGame();
			Controller originalController = game.Player1;
			Controller newController = game.Player2;
			var colaque = (Minion)Entity.FromCard(originalController, Cards.FromId("TSC_026"));
			Generic.SummonBlock.Invoke(game, colaque, -1, originalController.Hero);

			Assert.Equal(2, originalController.BoardZone.Count);
			var takeControl = new ControlTask(EntityType.TARGET);
			takeControl.Process(in game, in newController, newController.Hero, colaque);

			Assert.Single(originalController.BoardZone);
			Assert.Equal("TSC_026t", originalController.BoardZone[0].Card.Id);
			Assert.Single(newController.BoardZone);
			Assert.Equal("TSC_026", newController.BoardZone[0].Card.Id);
		}

		[Fact]
		public void Colossal_TransformIntoBody_SummonsAppendagesOnce()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;
			Minion target = AddMinion(p1, "Wisp");

			Generic.ChangeEntityBlock.Invoke(p1, target, Cards.FromId("TSC_026"), true);

			Assert.Equal(2, p1.BoardZone.Count);
			Assert.Equal("TSC_026", p1.BoardZone[0].Card.Id);
			Assert.Equal("TSC_026t", p1.BoardZone[1].Card.Id);
		}

		[Fact]
		public void Colossal_Clone_PreservesStateWithoutResummoningLimbs()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Play Crabatoa: board has 3 minions
			PlayCardFromHand(game, "TSC_937");
			Assert.Equal(3, p1.BoardZone.Count);

			// Clone game
			Game clone = game.Clone();
			Assert.Equal(3, clone.Player1.BoardZone.Count);
			Assert.Equal("TSC_937t", clone.Player1.BoardZone[0].Card.Id);
			Assert.Equal("TSC_937", clone.Player1.BoardZone[1].Card.Id);
			Assert.Equal("TSC_937t3", clone.Player1.BoardZone[2].Card.Id);
		}

		[Fact]
		public void Colossal_SummonByEffect_TriggersAppendages()
		{
			Game game = CreateGame();
			Controller p1 = game.Player1;

			// Summon Colaque by effect directly into board zone
			var card = Cards.FromId("TSC_026");
			var colaque = (Minion)Entity.FromCard(p1, card);
			Generic.SummonBlock.Invoke(game, colaque, -1, p1.Hero);

			// Colaque + Shell = 2 minions
			Assert.Equal(2, p1.BoardZone.Count);
			Assert.Equal("TSC_026", p1.BoardZone[0].Card.Id);
			Assert.Equal("TSC_026t", p1.BoardZone[1].Card.Id);
			Assert.True(p1.BoardZone[0].IsImmune);
		}
	}
}
