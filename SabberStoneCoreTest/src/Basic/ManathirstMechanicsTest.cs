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
	public class ManathirstMechanicsTest
	{
		private static Game CreateGame(int baseMana = 10, CardClass heroClass1 = CardClass.MAGE, CardClass heroClass2 = CardClass.MAGE)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = heroClass1,
				Player2HeroClass = heroClass2,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = baseMana;
			game.Player2.BaseMana = baseMana;
			return game;
		}

		private static IPlayable PlayCardFromHand(Game game, string cardId, ICharacter target = null)
		{
			var card = Cards.FromId(cardId);
			Assert.NotNull(card);
			IPlayable entity = Generic.DrawCard(game.CurrentPlayer, card);
			PlayerTask play = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source != null && task.Source.Id == entity.Id &&
				(target == null || (task.Target != null && task.Target.Id == target.Id)));
			Assert.NotNull(play);
			Assert.True(game.Process(play));
			return entity;
		}

		private static Minion AddMinion(Controller controller, string cardName)
		{
			var minion = (Minion)Entity.FromCard(controller, Cards.FromName(cardName));
			controller.BoardZone.Add(minion);
			return minion;
		}

		[Fact]
		public void BaseManaCondition_ActivatesOnlyWhenBaseManaMeetsOrExceedsThreshold()
		{
			Game game = CreateGame(baseMana: 5);
			var condition = SelfCondition.Manathirst(6);
			Minion minion = AddMinion(game.Player1, "Wisp");

			// At 5 base mana, threshold 6 should be false
			Assert.False(condition.Eval(minion));

			// At 6 base mana, threshold 6 should be true
			game.Player1.BaseMana = 6;
			Assert.True(condition.Eval(minion));

			// At 8 base mana, threshold 6 should be true
			game.Player1.BaseMana = 8;
			Assert.True(condition.Eval(minion));
		}

		[Fact]
		public void TemporaryMana_DoesNotSatisfyManathirstThreshold()
		{
			// Official Hearthstone rule: temporary mana crystals from Coin/Innervate do not count for Manathirst
			Game game = CreateGame(baseMana: 5);
			game.Player1.TemporaryMana = 2; // Total remaining mana = 7, but permanent BaseMana = 5

			var condition = SelfCondition.Manathirst(6);
			Minion minion = AddMinion(game.Player1, "Wisp");

			Assert.Equal(5, game.Player1.BaseMana);
			Assert.Equal(2, game.Player1.TemporaryMana);
			Assert.Equal(7, game.Player1.RemainingMana);

			// Must be FALSE because permanent BaseMana is only 5 (< 6)
			Assert.False(condition.Eval(minion));
		}

		[Fact]
		public void Manathirst_DoesNotSpendAdditionalMana()
		{
			// Playing a 1-mana spell with Manathirst (8) at 8 mana spends only 1 mana, leaving 7
			Game game = CreateGame(baseMana: 8);
			Assert.Equal(8, game.Player1.RemainingMana);

			Minion dummyTarget = AddMinion(game.Player2, "River Crocolisk");
			PlayCardFromHand(game, "RLK_843", dummyTarget);

			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Fact]
		public void RLK_518_SilvermoonSentinel_GainsBuffAndDivineShield_OnlyAtEightMana()
		{
			// Under threshold (3 mana): 2/5 Taunt without Divine Shield
			Game gameUnder = CreateGame(baseMana: 3);
			var minionUnder = (Minion)PlayCardFromHand(gameUnder, "RLK_518");
			Assert.Equal(2, minionUnder.AttackDamage);
			Assert.Equal(5, minionUnder.Health);
			Assert.True(minionUnder.HasTaunt);
			Assert.False(minionUnder.HasDivineShield);

			// At/above threshold (8 mana): 4/7 Taunt with Divine Shield
			Game gameMet = CreateGame(baseMana: 8);
			var minionMet = (Minion)PlayCardFromHand(gameMet, "RLK_518");
			Assert.Equal(4, minionMet.AttackDamage);
			Assert.Equal(7, minionMet.Health);
			Assert.True(minionMet.HasTaunt);
			Assert.True(minionMet.HasDivineShield);
		}

		[Fact]
		public void RLK_843_ArcaneBolt_ScalesDamage_OnlyAtEightMana()
		{
			// Under threshold (2 mana): deals 2 damage
			Game gameUnder = CreateGame(baseMana: 2);
			Minion targetUnder = AddMinion(gameUnder.Player2, "River Crocolisk"); // 2/3
			PlayCardFromHand(gameUnder, "RLK_843", targetUnder);
			Assert.Equal(1, targetUnder.Health);

			// At threshold (8 mana): deals 3 damage instead
			Game gameMet = CreateGame(baseMana: 8);
			Minion targetMet = AddMinion(gameMet.Player2, "River Crocolisk"); // 2/3
			PlayCardFromHand(gameMet, "RLK_843", targetMet);
			Assert.Equal(0, targetMet.Health);
			Assert.True(targetMet.ToBeDestroyed);
		}

		[Fact]
		public void RLK_923_FeastAndFamine_GainsLifesteal_OnlyAtFourMana()
		{
			// Under threshold (1 mana): hero gets +3 Attack this turn, no Lifesteal
			Game gameUnder = CreateGame(baseMana: 1, heroClass1: CardClass.PALADIN);
			PlayCardFromHand(gameUnder, "RLK_923");
			Assert.Equal(3, gameUnder.Player1.Hero.AttackDamage);
			Assert.False(gameUnder.Player1.Hero[GameTag.LIFESTEAL] > 0);

			// At threshold (4 mana): hero gets +3 Attack this turn AND Lifesteal
			Game gameMet = CreateGame(baseMana: 4, heroClass1: CardClass.PALADIN);
			gameMet.Player1.Hero.Damage = 5;
			PlayCardFromHand(gameMet, "RLK_923");
			Assert.Equal(3, gameMet.Player1.Hero.AttackDamage);
			Assert.True(gameMet.Player1.Hero.HasLifeSteal);

			PlayerTask attack = gameMet.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
				task.Target?.Id == gameMet.Player2.Hero.Id);
			Assert.True(gameMet.Process(attack));
			Assert.Equal(2, gameMet.Player1.Hero.Damage);

			PlayerTask endTurn = gameMet.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(gameMet.Process(endTurn));
			Assert.Equal(0, gameMet.Player1.Hero.AttackDamage);
			Assert.False(gameMet.Player1.Hero.HasLifeSteal);
		}

		[Fact]
		public void RLK_951_Coroner_SilencesTargetFirst_OnlyAtSixMana()
		{
			// Under threshold (2 mana): Freezes enemy minion, does NOT silence (buffs preserved)
			Game gameUnder = CreateGame(baseMana: 2);
			Minion buffedUnder = AddMinion(gameUnder.Player2, "Wisp");
			buffedUnder.AttackDamage = 5;
			buffedUnder.HasTaunt = true;
			PlayCardFromHand(gameUnder, "RLK_951", buffedUnder);
			Assert.True(buffedUnder.IsFrozen);
			Assert.False(buffedUnder.IsSilenced);
			Assert.Equal(5, buffedUnder.AttackDamage);
			Assert.True(buffedUnder.HasTaunt);

			// At threshold (6 mana): Silences it first (buffs stripped), then Freezes
			Game gameMet = CreateGame(baseMana: 6);
			Minion buffedMet = AddMinion(gameMet.Player2, "Wisp");
			buffedMet.AttackDamage = 5;
			buffedMet.HasTaunt = true;
			PlayCardFromHand(gameMet, "RLK_951", buffedMet);
			Assert.True(buffedMet.IsSilenced);
			Assert.True(buffedMet.IsFrozen);
			Assert.Equal(1, buffedMet.AttackDamage);
			Assert.False(buffedMet.HasTaunt);
		}

		[Fact]
		public void RLK_219_SunfuryClergy_RestoresSixHealth_OnlyAtSixMana()
		{
			// Under threshold (3 mana): restores 3 Health
			Game gameUnder = CreateGame(baseMana: 3);
			gameUnder.Player1.Hero.Damage = 10; // 10 damage taken (Health 20)
			Minion woundedUnder = AddMinion(gameUnder.Player1, "River Crocolisk");
			woundedUnder.Damage = 2; // 2 damage taken (Health 1)
			PlayCardFromHand(gameUnder, "RLK_219");
			Assert.Equal(23, gameUnder.Player1.Hero.Health);
			Assert.Equal(3, woundedUnder.Health);

			// At threshold (6 mana): restores 6 Health instead
			Game gameMet = CreateGame(baseMana: 6);
			gameMet.Player1.Hero.Damage = 10; // 10 damage taken (Health 20)
			Minion woundedMet = AddMinion(gameMet.Player1, "River Crocolisk");
			woundedMet.Damage = 2; // 2 damage taken (Health 1)
			PlayCardFromHand(gameMet, "RLK_219");
			Assert.Equal(26, gameMet.Player1.Hero.Health);
			Assert.Equal(3, woundedMet.Health);
		}

		[Fact]
		public void NX2_051_DarkfallenShadow_GainsReborn_OnlyAtSixMana()
		{
			// Under threshold (3 mana): 3/3 Rush, does not gain Reborn
			Game gameUnder = CreateGame(baseMana: 3);
			var minionUnder = (Minion)PlayCardFromHand(gameUnder, "NX2_051");
			Assert.True(minionUnder.IsRush);
			Assert.False(minionUnder[GameTag.REBORN] > 0);

			// At threshold (6 mana): 3/3 Rush with Reborn
			Game gameMet = CreateGame(baseMana: 6);
			var minionMet = (Minion)PlayCardFromHand(gameMet, "NX2_051");
			Assert.True(minionMet.IsRush);
			Assert.True(minionMet[GameTag.REBORN] > 0);
		}

		[Fact]
		public void RLK_955_SilvermoonArmorer_GainsBuff_OnlyAtSevenMana()
		{
			// Under threshold (4 mana): 4/4 Rush
			Game gameUnder = CreateGame(baseMana: 4);
			var minionUnder = (Minion)PlayCardFromHand(gameUnder, "RLK_955");
			Assert.Equal(4, minionUnder.AttackDamage);
			Assert.Equal(4, minionUnder.Health);

			// At threshold (7 mana): 6/6 Rush (+2/+2)
			Game gameMet = CreateGame(baseMana: 7);
			var minionMet = (Minion)PlayCardFromHand(gameMet, "RLK_955");
			Assert.Equal(6, minionMet.AttackDamage);
			Assert.Equal(6, minionMet.Health);
		}

		[Fact]
		public void NX2_010_DeathBeetle_GainsBuffAndCharge_OnlyAtElevenMana()
		{
			// Under threshold (6 mana): 6/6 Taunt without Charge
			Game gameUnder = CreateGame(baseMana: 6, heroClass1: CardClass.DRUID);
			var minionUnder = (Minion)PlayCardFromHand(gameUnder, "NX2_010");
			Assert.Equal(6, minionUnder.AttackDamage);
			Assert.Equal(6, minionUnder.Health);
			Assert.True(minionUnder.HasTaunt);
			Assert.False(minionUnder.HasCharge);

			// At threshold (11 mana): 10/10 Taunt and Charge
			Game gameMet = CreateGame(baseMana: 11, heroClass1: CardClass.DRUID);
			var minionMet = (Minion)PlayCardFromHand(gameMet, "NX2_010");
			Assert.Equal(10, minionMet.AttackDamage);
			Assert.Equal(10, minionMet.Health);
			Assert.True(minionMet.HasTaunt);
			Assert.True(minionMet.HasCharge);
		}

		[Fact]
		public void NX2_021_KnightOfTheDead_HealsInsteadOfDamagingHero_OnlyAtSevenMana()
		{
			// Under threshold (3 mana): Deals 5 damage to own hero
			Game gameUnder = CreateGame(baseMana: 3, heroClass1: CardClass.PALADIN);
			Assert.Equal(30, gameUnder.Player1.Hero.Health);
			PlayCardFromHand(gameUnder, "NX2_021");
			Assert.Equal(25, gameUnder.Player1.Hero.Health);

			// At threshold (7 mana): Restores 5 Health to hero instead
			Game gameMet = CreateGame(baseMana: 7, heroClass1: CardClass.PALADIN);
			gameMet.Player1.Hero.Damage = 10; // 10 damage taken (Health 20)
			PlayCardFromHand(gameMet, "NX2_021");
			Assert.Equal(25, gameMet.Player1.Hero.Health);
		}

		[Fact]
		public void Cloning_GameClone_PreservesIndependentManathirstEvaluation()
		{
			Game original = CreateGame(baseMana: 8);
			Game clone = original.Clone(resetRandomSeed: false);

			// Mutate clone to lower mana
			clone.Player1.BaseMana = 2;
			Assert.Equal(8, original.Player1.BaseMana);
			Assert.Equal(2, clone.Player1.BaseMana);

			// Play on original: should activate Manathirst
			Minion origTarget = AddMinion(original.Player2, "River Crocolisk");
			PlayCardFromHand(original, "RLK_843", origTarget);
			Assert.Equal(0, origTarget.Health); // 3 damage dealt

			// Play on clone: should NOT activate Manathirst
			Minion cloneTarget = AddMinion(clone.Player2, "River Crocolisk");
			PlayCardFromHand(clone, "RLK_843", cloneTarget);
			Assert.Equal(1, cloneTarget.Health); // 2 damage dealt
		}

		[Fact]
		public void OffTurn_EvaluatesControllerBaseManaCorrectly()
		{
			Game game = CreateGame(baseMana: 5);
			game.Player2.BaseMana = 8;
			var condition = SelfCondition.Manathirst(8);

			Minion p1Minion = AddMinion(game.Player1, "Wisp");
			Minion p2Minion = AddMinion(game.Player2, "Wisp");

			// P1 has 5 mana -> false
			Assert.False(condition.Eval(p1Minion));
			// P2 has 8 mana -> true
			Assert.True(condition.Eval(p2Minion));
		}
	}
}
