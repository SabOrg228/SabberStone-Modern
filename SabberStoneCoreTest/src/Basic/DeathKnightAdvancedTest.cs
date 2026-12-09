// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class DeathKnightAdvancedTest
	{
		[Fact]
		public void SindragosaSummonsBothWingsAndDestroysFrozenEnemyMinion()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "NX2_037");
			Assert.Equal(new[] { "NX2_037t", "NX2_037", "NX2_037t2" }, game.Player1.BoardZone.Select(minion => minion.Card.Id));
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_182");
			DeathKnightTestHelper.Play(game, "CS2_024", enemy);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Contains(game.Player2.GraveyardZone, entity => entity.Id == enemy.Id);
		}

		[Fact]
		public void FalricDoublesBodyBaggersGain()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "CORE_EDR_003");
			DeathKnightTestHelper.Play(game, "RLK_503");
			Assert.Equal(2, game.Player1[GameTag.CORPSES]);
		}

		[Fact]
		public void DeathMetalKnightPaysHealthAfterHealingAndPreservesArmor()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.Hero.Damage = 5;
			game.Player1.Hero.Armor = 8;
			DeathKnightTestHelper.Play(game, "CS2_117", game.Player1.Hero);
			Assert.True(game.Player1.AmountHeroHealedThisTurn > 0);
			game.Player1.UsedMana = 10;
			int health = game.Player1.Hero.Health;
			DeathKnightTestHelper.Play(game, "CORE_ETC_523");
			Assert.Equal(health - 3, game.Player1.Hero.Health);
			Assert.Equal(8, game.Player1.Hero.Armor);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Fact]
		public void DeathMetalKnightUsesManaWithoutActualHealing()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "CORE_ETC_523");
			Assert.Equal(7, game.Player1.RemainingMana);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void FalricDrawsACorpseSpenderRatherThanACorpseGiver()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("RLK_503")));
			game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("RLK_051")));
			DeathKnightTestHelper.Play(game, "CORE_EDR_003");
			Assert.Contains(game.Player1.HandZone, entity => entity.Card.Id == "RLK_051");
			Assert.Contains(game.Player1.DeckZone, entity => entity.Card.Id == "RLK_503");
			Assert.Equal(0, game.Player1.Hero.Fatigue);
		}

		[Fact]
		public void FalricUsesNativeSpenderTagAndDoesNotTutorItselfOrAnEmptyPool()
		{
			Assert.Equal(1, Cards.FromId("RLK_051")[GameTag.CORPSE_SPENDER]);
			Assert.Equal(0, Cards.FromId("RLK_503")[GameTag.CORPSE_SPENDER]);
			Assert.Equal(0, Cards.FromId("CORE_EDR_003")[GameTag.CORPSE_SPENDER]);
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CORE_EDR_003")));
			int cardsInDeck = game.Player1.DeckZone.Count;
			DeathKnightTestHelper.Play(game, "CORE_EDR_003");
			Assert.Equal(cardsInDeck, game.Player1.DeckZone.Count);
			Assert.Equal(0, game.Player1.Hero.Fatigue);
		}

		[Fact]
		public void FalricsOwnDeathLeavesOneCorpseAndStopsMultiplying()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion falric = (Minion)DeathKnightTestHelper.Play(game, "CORE_EDR_003");
			falric.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(1, game.Player1.Corpses);
			game.Player1.GainCorpses(1);
			Assert.Equal(2, game.Player1.Corpses);
		}

		[Fact]
		public void RimescaleCountsOnlySpellsCastWhileHeldAndFreezesThreeDistinctMinions()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "CS2_008", game.Player2.Hero);
			Generic.DrawCard(game.Player1, Cards.FromId("NX2_035"));
			for (int i = 0; i < 3; i++)
				DeathKnightTestHelper.Play(game, "CS2_008", game.Player2.Hero);
			for (int i = 0; i < 5; i++)
				DeathKnightTestHelper.AddMinion(game.Player2, "CS2_182");
			Game clone = game.Clone(resetRandomSeed: false);
			PlayHeld(game, "NX2_035");
			PlayHeld(clone, "NX2_035");
			Assert.Equal(3, game.Player2.BoardZone.Count(minion => minion.IsFrozen));
			Assert.Equal(game.Player2.BoardZone.Select(minion => minion.IsFrozen), clone.Player2.BoardZone.Select(minion => minion.IsFrozen));
		}

		[Fact]
		public void RimescaleDoesNotCountSpellsCastBeforeItWasHeld()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			for (int i = 0; i < 3; i++)
				DeathKnightTestHelper.Play(game, "CS2_008", game.Player2.Hero);
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2);
			DeathKnightTestHelper.Play(game, "NX2_035");
			Assert.False(enemy.IsFrozen);
		}

		[Fact]
		public void DeathMetalCostUpdatesForACardAlreadyHeldAndResetsNextTurn()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Generic.DrawCard(game.Player1, Cards.FromId("CORE_ETC_523"));
			IPlayable knight = game.Player1.HandZone.Single(entity => entity.Card.Id == "CORE_ETC_523");
			Assert.False(knight.CostsHealth);
			game.Player1.Hero.Damage = 5;
			DeathKnightTestHelper.Play(game, "CS2_117", game.Player1.Hero);
			Assert.True(knight.CostsHealth);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.True(clone.Player1.HandZone.Single(entity => entity.Card.Id == "CORE_ETC_523").CostsHealth);
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.False(knight.CostsHealth);
		}

		[Fact]
		public void DeathMetalHealthPaymentBypassesImmunityWithoutDamageEvent()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.Hero.Damage = 5;
			DeathKnightTestHelper.Play(game, "CS2_117", game.Player1.Hero);
			game.Player1.Hero.IsImmune = true;
			int health = game.Player1.Hero.Health;
			int damageEvents = 0;
			game.TriggerManager.DamageTrigger += entity => damageEvents++;
			DeathKnightTestHelper.Play(game, "CORE_ETC_523");
			Assert.Equal(health - 3, game.Player1.Hero.Health);
			Assert.Equal(0, damageEvents);
		}

		[Fact]
		public void DeathMetalCannotPayMoreHealthThanTheHeroHas()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.Hero.Damage = 5;
			DeathKnightTestHelper.Play(game, "CS2_117", game.Player1.Hero);
			game.Player1.Hero.Damage = 28;
			IPlayable knight = Generic.DrawCard(game.Player1, Cards.FromId("CORE_ETC_523"));
			Assert.True(knight.CostsHealth);
			Assert.False(knight.IsPlayableByPlayer);
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source?.Id == knight.Id);
			Assert.False(game.Process(PlayCardTask.Any(game.Player1, knight)));
			Assert.Equal(2, game.Player1.Hero.Health);
			Assert.Contains(game.Player1.HandZone, entity => entity.Id == knight.Id);
		}

		private static void PlayHeld(Game game, string id)
		{
			IPlayable source = game.Player1.HandZone.Single(entity => entity.Card.Id == id);
			PlayerTask option = game.Player1.Options().First(task => task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source?.Id == source.Id);
			Assert.True(game.Process(option));
		}

		[Fact]
		public void SindragosasWingFreezesCombatVictimAndTheRootDestroysIt()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "NX2_037");
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_182");
			Minion wing = game.Player1.BoardZone.First(minion => minion.Card.Id == "NX2_037t");
			PlayerTask attack = game.Player1.Options().First(task => task.PlayerTaskType == PlayerTaskType.MINION_ATTACK && task.Source?.Id == wing.Id && task.Target?.Id == enemy.Id);
			Assert.True(game.Process(attack));
			Assert.Empty(game.Player2.BoardZone);
			Assert.Contains(game.Player1.GraveyardZone, entity => entity.Id == wing.Id);
			Assert.Equal(1, game.Player2.Corpses);
		}

		[Fact]
		public void SilencedSindragosaDoesNotDestroyFrozenMinions()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion root = (Minion)DeathKnightTestHelper.Play(game, "NX2_037");
			DeathKnightTestHelper.Play(game, "EX1_332", root);
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_182");
			DeathKnightTestHelper.Play(game, "CS2_024", enemy);
			Assert.True(enemy.IsFrozen);
			Assert.Contains(game.Player2.BoardZone, minion => minion.Id == enemy.Id);
		}

		[Fact]
		public void ClonedSindragosaKeepsItsFreezeTriggerWithoutChangingTheOriginal()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "NX2_037");
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_182");
			Game clone = game.Clone(resetRandomSeed: false);
			DeathKnightTestHelper.Play(clone, "CS2_024", (ICharacter)clone.IdEntityDic[enemy.Id]);
			Assert.Empty(clone.Player2.BoardZone);
			Assert.Single(game.Player2.BoardZone);
			Assert.False(enemy.IsFrozen);
			Assert.Equal(1, clone.Player2.Corpses);
			Assert.Equal(0, game.Player2.Corpses);
		}

		[Theory]
		[InlineData(5, 1)]
		[InlineData(6, 0)]
		public void SindragosaRespectsRemainingBoardSlots(int occupants, int wings)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			for (int i = 0; i < occupants; i++)
				DeathKnightTestHelper.AddMinion(game.Player1);
			DeathKnightTestHelper.Play(game, "NX2_037");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(wings, game.Player1.BoardZone.Count(minion => minion.Card.ColossalLimb));
		}

		[Fact]
		public void HealingAFullHealthHeroDoesNotEnableHealthPayment()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "CS2_117", game.Player1.Hero);
			Assert.Equal(0, game.Player1.AmountHeroHealedThisTurn);
			DeathKnightTestHelper.Play(game, "CORE_ETC_523");
			Assert.Equal(4, game.Player1.RemainingMana);
			Assert.Equal(30, game.Player1.Hero.Health);
		}
	}
}
