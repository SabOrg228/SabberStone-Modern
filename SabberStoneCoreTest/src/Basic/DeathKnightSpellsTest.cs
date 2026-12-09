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
	public class DeathKnightSpellsTest
	{
		[Fact]
		public void IcyTouchIsPlayableThroughPublicEnemyTargetOption()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			var enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.BaseHealth = 4;
			game.Player1.BaseMana = 10;

			Card card = Cards.FromId("RLK_038");
			Assert.NotNull(card);
			var source = Generic.DrawCard(game.Player1, card);
			Assert.NotNull(source);
			PlayerTask option = game.Player1.Options().SingleOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == source.Id &&
				task.Target?.Id == enemy.Id);

			Assert.NotNull(option);
			Assert.True(game.Process(option));
			Assert.Equal(2, enemy.Health);
			Assert.True(enemy.IsFrozen);
		}

		[Fact]
		public void IcyTouchDoesNotOfferFriendlyTargets()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			var source = Generic.DrawCard(game.Player1, Cards.FromId("RLK_038"));

			Assert.DoesNotContain(game.Player1.Options(), task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == source.Id && task.Target?.Id == friendly.Id);
		}

		[Fact]
		public void ConsumptionDamagesTwoRandomEnemiesAndDrawsForDeaths()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			first.Health = 1;
			second.Health = 1;
			int deckBefore = game.Player1.DeckZone.Count;

			DeathKnightTestHelper.Play(game, "CORE_CATA_007");

			Assert.Empty(game.Player2.BoardZone.GetAll());
			Assert.Equal(deckBefore - 2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void PoisonBreathGivesFriendlyUndeadPoisonous()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion undead = DeathKnightTestHelper.AddMinion(game.Player1, "RLK_008t");
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("CORE_EDR_002"));

			PlayerTask option = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == source.Id && task.Target?.Id == undead.Id);
			Assert.True(game.Process(option));

			Assert.True(undead.Poisonous);
		}

		[Fact]
		public void HowlingBlastFreezesTargetAndDamagesOtherEnemies()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion target = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion other = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			target.BaseHealth = 10;
			other.BaseHealth = 10;
			int enemyHeroDamage = game.Player2.Hero.Damage;

			DeathKnightTestHelper.Play(game, "RLK_015", target);

			Assert.Equal(7, target.Health);
			Assert.True(target.IsFrozen);
			Assert.Equal(9, other.Health);
			Assert.Equal(enemyHeroDamage + 1, game.Player2.Hero.Damage);
		}

		[Fact]
		public void PlagueStrikeSummonsRushZombieWhenAnyMinionDies()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.Health = 3;

			DeathKnightTestHelper.Play(game, "RLK_018", enemy);

			Assert.Contains(game.Player1.BoardZone.GetAll(), minion =>
				minion.Card.Id == "RLK_018t" && minion.IsRush);
		}

		[Fact]
		public void DeathStrikeUsesLifestealForActualDamage()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.BaseHealth = 10;
			game.Player1.Hero.Damage = 8;

			DeathKnightTestHelper.Play(game, "RLK_024", enemy);

			Assert.Equal(4, enemy.Health);
			Assert.Equal(2, game.Player1.Hero.Damage);
		}

		[Fact]
		public void DeathStrikeAllowsFriendlyMinionTargets()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("RLK_024"));

			PlayerTask option = game.Player1.Options().SingleOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == source.Id && task.Target?.Id == friendly.Id);

			Assert.NotNull(option);
		}

		[Fact]
		public void PlagueStrikeAllowsFriendlyMinionTargets()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("RLK_018"));

			PlayerTask option = game.Player1.Options().SingleOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == source.Id && task.Target?.Id == friendly.Id);

			Assert.NotNull(option);
		}

		[Fact]
		public void AntiMagicShellBuffsStatsAndElusiveFlag()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			Minion undead = DeathKnightTestHelper.AddMinion(game.Player1, "RLK_008t");
			int attack = friendly.AttackDamage;
			int health = friendly.BaseHealth;

			DeathKnightTestHelper.Play(game, "RLK_048");

			Assert.Equal(attack + 1, friendly.AttackDamage);
			Assert.Equal(health + 1, friendly.BaseHealth);
			Assert.True(friendly.CantBeTargetedBySpells);
			Assert.True(friendly.CantBeTargetedByHeroPowers);
			Assert.False(friendly.CantBeTargetedByOpponents);

			Spell ownSpell = (Spell)Entity.FromCard(game.Player1, Cards.FromId("CORE_EDR_002"));
			Spell opponentSpell = (Spell)Entity.FromCard(game.Player2, Cards.FromId("RLK_038"));
			Assert.False(ownSpell.TargetingRequirements(undead));
			Assert.False(opponentSpell.TargetingRequirements(friendly));
		}

		[Fact]
		public void HornOfWinterRefreshesAtMostTwoSpentMana()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.UsedMana = 1;
			DeathKnightTestHelper.Play(game, "RLK_042");
			Assert.Equal(0, game.Player1.UsedMana);

			game = DeathKnightTestHelper.CreateGame();
			game.Player1.UsedMana = 7;
			DeathKnightTestHelper.Play(game, "RLK_042");
			Assert.Equal(5, game.Player1.UsedMana);
		}

		[Fact]
		public void ArmyOfTheDeadSpendsOnlySummonableCorpses()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			for (int i = 0; i < 6; i++)
				DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			game.Player1.GainCorpses(5);

			DeathKnightTestHelper.Play(game, "RLK_060");

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(4, game.Player1.Corpses);
			Assert.Single(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "RLK_008t");
		}

		[Fact]
		public void CorpseExplosionRunsDeathProcessingBetweenTicks()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			friendly.BaseHealth = 3;
			enemy.BaseHealth = 3;
			game.Player1.GainCorpses(2);

			DeathKnightTestHelper.Play(game, "RLK_035");

			Assert.Equal(1, friendly.Health);
			Assert.Equal(1, enemy.Health);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Theory]
		[InlineData("RLK_118")]
		[InlineData("CORE_RLK_118")]
		public void TombGuardiansSpendsFourCorpsesForReborn(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(4);

			DeathKnightTestHelper.Play(game, cardId);

			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone.GetAll(), minion =>
			{
				Assert.True(minion.HasTaunt);
				Assert.Equal(1, minion[GameTag.REBORN]);
			});
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Theory]
		[InlineData("RLK_087")]
		[InlineData("CORE_RLK_087")]
		public void AsphyxiateDestroysOneRandomHighestAttackMinion(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			first.AttackDamage = 4;
			second.AttackDamage = 4;

			DeathKnightTestHelper.Play(game, cardId);

			Assert.Single(game.Player2.BoardZone.GetAll());
			Assert.Contains(game.Player2.BoardZone.GetAll(), minion =>
				minion.Id == first.Id || minion.Id == second.Id);
		}

		[Theory]
		[InlineData("RLK_712")]
		[InlineData("CORE_RLK_712")]
		public void BloodTapBuffsMinionsInHandWithCorpseRider(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion handMinion = (Minion)Generic.DrawCard(game.Player1, Cards.FromId("CS2_231"));
			int attack = handMinion.AttackDamage;
			int health = handMinion.BaseHealth;
			game.Player1.GainCorpses(2);

			DeathKnightTestHelper.Play(game, cardId);

			Assert.Equal(attack + 2, handMinion.AttackDamage);
			Assert.Equal(health + 2, handMinion.BaseHealth);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void GlacialAdvanceReducesOnlyTheNextSpell()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "RLK_512");
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			var next = Generic.DrawCard(game.Player1, Cards.FromId("RLK_038"));
			game.AuraUpdate();
			Assert.Equal(0, next.Cost);

			PlayerTask option = game.Player1.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == next.Id && task.Target?.Id == enemy.Id);
			Assert.True(game.Process(option));
			var later = Generic.DrawCard(game.Player1, Cards.FromId("RLK_038"));
			Assert.Equal(1, later.Cost);
		}

		[Fact]
		public void GlacialAdvanceExpiresAtTurnEndIfNoSpellIsCast()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "RLK_512");
			var next = Generic.DrawCard(game.Player1, Cards.FromId("RLK_038"));
			game.AuraUpdate();
			Assert.Equal(0, next.Cost);

			Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
			Assert.Equal(1, next.Cost);
		}

		[Fact]
		public void VampiricBloodSpendsThreeCorpsesForExtraHealthAndDraw()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			int baseHealth = game.Player1.Hero.BaseHealth;
			int deckBefore = game.Player1.DeckZone.Count;
			game.Player1.GainCorpses(3);

			DeathKnightTestHelper.Play(game, "RLK_051");

			Assert.Equal(baseHealth + 10, game.Player1.Hero.BaseHealth);
			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void DarkTransformationTurnsFriendlyUndeadIntoRushMonstrosity()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.AddMinion(game.Player1, "RLK_008t");

			DeathKnightTestHelper.Play(game, "RLK_057", game.Player1.BoardZone.GetAll()[0]);

			Minion transformed = game.Player1.BoardZone.GetAll().Single();
			Assert.Equal("RLK_057t", transformed.Card.Id);
			Assert.Equal(4, transformed.AttackDamage);
			Assert.Equal(5, transformed.BaseHealth);
			Assert.True(transformed.IsRush);
		}

		[Fact]
		public void GraveStrengthSpendsFiveCorpsesForThreeAttack()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			int firstAttack = first.AttackDamage;
			int secondAttack = second.AttackDamage;
			game.Player1.GainCorpses(5);

			DeathKnightTestHelper.Play(game, "RLK_707");

			Assert.Equal(firstAttack + 3, first.AttackDamage);
			Assert.Equal(secondAttack + 3, second.AttackDamage);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void RemorselessWinterDamagesAllEnemiesAndDraws()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			first.BaseHealth = 10;
			second.BaseHealth = 10;
			int enemyHeroDamage = game.Player2.Hero.Damage;
			int deckBefore = game.Player1.DeckZone.Count;

			DeathKnightTestHelper.Play(game, "RLK_709");

			Assert.Equal(8, first.Health);
			Assert.Equal(8, second.Health);
			Assert.Equal(enemyHeroDamage + 2, game.Player2.Hero.Damage);
			Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void BloodBoilDelayedDamageUsesOriginalCasterLifesteal()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.BaseHealth = 5;
			game.Player1.Hero.Damage = 5;

			DeathKnightTestHelper.Play(game, "RLK_730");
			Assert.Equal(5, enemy.Health);

			game.EndTurn();

			Assert.Equal(3, enemy.Health);
			Assert.Equal(3, game.Player1.Hero.Damage);
		}

		[Fact]
		public void UnholyFrenzyResummonsDeadFriendlyAttackers()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion attacker = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_231");
			attacker.AttackDamage = 1;
			attacker.Health = 1;
			Minion defender = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			defender.AttackDamage = 2;
			defender.BaseHealth = 5;

			DeathKnightTestHelper.Play(game, "RLK_056", defender);

			Assert.Contains(game.Player1.BoardZone.GetAll(), minion => minion.Card.Id == attacker.Card.Id);
		}

		[Theory]
		[InlineData("RLK_063")]
		[InlineData("CORE_RLK_063")]
		public void FrostwyrmsFuryAndCoreAliasFreezeAndSummon(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");

			DeathKnightTestHelper.Play(game, cardId);

			Assert.True(enemy.IsFrozen);
			Assert.Contains(game.Player1.BoardZone.GetAll(), minion => minion.Card.Id == "RLK_063t");
		}

		[Theory]
		[InlineData("RLK_086")]
		[InlineData("CORE_RLK_086")]
		public void FrostmourneAndCoreAliasEquipWithRawDurability(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();

			DeathKnightTestHelper.Play(game, cardId);

			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal(4, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void SoulbreakerGainsCorpsesWhenHeroKillsMinion()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.Health = 1;
			enemy[GameTag.MINION_DOESNT_CREATE_CORPSE] = 1;
			DeathKnightTestHelper.Play(game, "RLK_012");
			game.Player1.Hero.IsExhausted = false;

			Assert.True(game.Process(HeroAttackTask.Any(game.Player1, enemy)));
			Assert.Equal(2, game.Player1.Corpses);
		}

		[Fact]
		public void BoneBreakerDamagesEnemyHeroAfterHeroAttacksMinion()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.BaseHealth = 10;
			enemy.AttackDamage = 0;
			DeathKnightTestHelper.Play(game, "RLK_516");
			game.Player1.Hero.IsExhausted = false;

			Assert.True(game.Process(HeroAttackTask.Any(game.Player1, enemy)));
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Fact]
		public void MightOfMenethilFreezesUpToCorpsesAvailable()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			game.Player1.GainCorpses(1);

			DeathKnightTestHelper.Play(game, "RLK_740");

			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(1, new[] {first, second}.Count(minion => minion.IsFrozen));
		}

		[Fact]
		public void MightOfMenethilChoosesTargetsThroughGameRandom()
		{
			Game game = null;
			int expectedIndex = 0;
			for (int seed = 251952; seed < 251962 && expectedIndex == 0; seed++)
			{
				game = DeathKnightTestHelper.CreateGame(seed: seed);
				expectedIndex = game.Clone(resetRandomSeed: false).Random.Next(3);
			}
			Assert.NotNull(game);
			Assert.NotEqual(0, expectedIndex);
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion third = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion[] targets = { first, second, third };
			game.Player1.GainCorpses(1);

			DeathKnightTestHelper.Play(game, "RLK_740");

			Assert.Equal(1, targets.Count(minion => minion.IsFrozen));
			Assert.True(targets[expectedIndex].IsFrozen);
		}

		[Theory]
		[InlineData("RLK_086")]
		[InlineData("CORE_RLK_086")]
		public void FrostmourneResummonsMinionsCapturedByItsDeathrattle(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, cardId);
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion third = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			first.Health = 1;
			second.Health = 1;
			third.Health = 1;

			foreach (Minion target in new[] { first, second, third })
			{
				game.Player1.Hero.IsExhausted = false;
				Assert.True(game.Process(HeroAttackTask.Any(game.Player1, target)));
			}

			Assert.Equal(3, game.Player1.BoardZone.GetAll().Count(minion => minion.Card.Id == "CS2_231"));
		}

		[Fact]
		public void CorruptedAshbringerLifestealHealsHeroFromWeaponDamage()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.Hero.Damage = 5;
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			enemy.BaseHealth = 10;
			enemy.AttackDamage = 0;

			DeathKnightTestHelper.Play(game, "RLK_067");
			game.Player1.Hero.IsExhausted = false;
			Assert.True(game.Process(HeroAttackTask.Any(game.Player1, enemy)));

			Assert.Equal(5, enemy.Health);
			Assert.Equal(0, game.Player1.Hero.Damage);
		}
	}
}
