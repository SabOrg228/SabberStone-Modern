// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class OutlandATest
	{
		[Fact]
		public void WarmaulChallenger_BattlesTheChosenEnemyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable challenger = CardPlayTestHelper.Hand(game, "BT_120");

			Assert.Equal(3, challenger.Cost);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, challenger, enemy));
			Assert.Null(CardPlayTestHelper.PlayOption(game, challenger, friendly));
			CardPlayTestHelper.Play(game, challenger, enemy);

			var result = Assert.IsType<Minion>(challenger);
			Assert.Equal(12, result.Damage);
			Assert.Equal(3, enemy.Damage);
			Assert.Contains(result, game.Player1.GraveyardZone);
			Assert.Contains(enemy, game.Player2.BoardZone);
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Theory]
		[InlineData("BT_120")]
		[InlineData("CORE_BT_120")]
		public void WarmaulChallenger_CanBePlayedWithoutAnEnemyMinion(string cardId)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable challenger = CardPlayTestHelper.PlayFromHand(game, cardId);

			Assert.Equal((1, 10), (((Minion)challenger).AttackDamage, ((Minion)challenger).Health));
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Fact]
		public void MarshHydra_AfterAttackingAddsAWildEightCostMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion hydra = FixtureGameBuilder.PlayMinion(game, "BT_133");

			Assert.Equal((7, 7, true), (hydra.AttackDamage, hydra.Health, hydra.IsRush));
			CardPlayTestHelper.Attack(game, hydra, enemy);

			IPlayable generated = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, generated.Card.Type);
			Assert.Equal(8, generated.Cost);
			Assert.Contains(generated.Card, Cards.FormatTypeCards(game.FormatType));
			Assert.True(generated.Card.Collectible);
			Assert.True(generated.Card[GameTag.COST_BLOOD] + generated.Card[GameTag.COST_FROST]
				+ generated.Card[GameTag.COST_UNHOLY] < 3);
		}

		[Fact]
		public void MarshHydra_DoesNotAddACardToAFullHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion hydra = FixtureGameBuilder.PlayMinion(game, "BT_133");
			for (int i = 0; i < 10; i++)
				CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.Attack(game, hydra, enemy);

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card => Assert.Equal("CS2_182", card.Card.Id));
		}

		[Fact]
		public void GlowflySwarm_SummonsForEachSpellInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Hand(game, "CS2_023");
			CardPlayTestHelper.Hand(game, "CS2_089");
			CardPlayTestHelper.Hand(game, "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "BT_135");

			Minion[] glowflies = game.Player1.BoardZone.Where(minion => minion.Card.Id == "BT_135t").ToArray();
			Assert.Equal(2, glowflies.Length);
			Assert.All(glowflies, glowfly =>
			{
				Assert.Equal((2, 2), (glowfly.AttackDamage, glowfly.Health));
				Assert.True(glowfly.Card.IsRace(Race.BEAST));
			});
			Assert.Equal(5, game.Player1.RemainingMana);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void GlowflySwarm_SummonsOnlyIntoOpenBoardSlots()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.PlayFromHand(game, "BT_135");

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "BT_135t");
		}

		[Fact]
		public void BloodboilBrute_CostCountsDamagedMinionsAndUpdatesWhenOneIsHealed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			friendly.Damage = 1;
			enemy.Damage = 1;
			game.Player1.Hero.Damage = 3;
			game.Player2.Hero.Damage = 3;
			IPlayable brute = CardPlayTestHelper.Hand(game, "BT_138");

			Assert.Equal(5, brute.Cost);
			CardPlayTestHelper.UseHeroPower(game, friendly);
			Assert.Equal(6, brute.Cost);
			CardPlayTestHelper.Play(game, brute);

			Minion played = Assert.IsType<Minion>(brute);
			Assert.Equal((6, 8, true), (played.AttackDamage, played.Health, played.IsRush));
			Assert.Equal(2, game.Player1.RemainingMana);
		}

		[Fact]
		public void BloodboilBrute_CostStopsAtZeroAfterSevenDamagedMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			for (int i = 0; i < 4; i++)
			{
				Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
				minion.Damage = 1;
			}
			for (int i = 0; i < 3; i++)
			{
				Minion minion = CardPlayTestHelper.Board(game.Player2, "CS2_182");
				minion.Damage = 1;
			}

			IPlayable brute = CardPlayTestHelper.Hand(game, "BT_138");

			Assert.Equal(0, brute.Cost);
		}

		[Fact]
		public void BloodboilBrute_AdaptiveCostAndDamageStayIsolatedAcrossClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			friendly.Damage = 1;
			IPlayable brute = CardPlayTestHelper.Hand(game, "BT_138");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneFriendly = (Minion)clone.IdEntityDic[friendly.Id];
			IPlayable cloneBrute = (IPlayable)clone.IdEntityDic[brute.Id];

			Assert.Equal(6, brute.Cost);
			Assert.Equal(6, cloneBrute.Cost);
			CardPlayTestHelper.UseHeroPower(clone, cloneFriendly);

			Assert.Equal(7, cloneBrute.Cost);
			Assert.Equal(6, brute.Cost);
			Assert.Equal(1, friendly.Damage);
		}

		[Fact]
		public void NagrandSlam_SummonsFourClefthoofsAndTheyAttackTheOnlyEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);

			CardPlayTestHelper.PlayFromHand(game, "BT_163");

			Minion[] clefthoofs = game.Player1.BoardZone.Where(minion => minion.Card.Id == "BT_163t").ToArray();
			Assert.Equal(4, clefthoofs.Length);
			Assert.All(clefthoofs, clefthoof => Assert.Equal((3, 5), (clefthoof.AttackDamage, clefthoof.Health)));
			Assert.Equal(18, game.Player2.Hero.Health);
			Assert.Equal(0, game.Player1.RemainingMana);
		}

		[Fact]
		public void NagrandSlam_SummonsAndAttacksOnlyIntoOpenBoardSlots()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231");

			CardPlayTestHelper.PlayFromHand(game, "BT_163");

			Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "BT_163t");
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void Hanar_DiscoversThreeGeneratableSecretsFromOtherClassesAfterSecretPlay()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			FixtureGameBuilder.PlayMinion(game, "BT_188");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Null(game.Player1.Choice);

			CardPlayTestHelper.PlayFromHand(game, "EX1_287");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card =>
			{
				Assert.Equal(CardType.SPELL, card.Type);
				Assert.True(card.IsSecret);
				Assert.False(Cards.IsClassCard(card, CardClass.MAGE));
				Assert.Contains(card, Cards.FormatTypeCards(game.FormatType));
			});
			Assert.Single(choices, card => Cards.IsClassCard(card, CardClass.HUNTER));
			Assert.Single(choices, card => Cards.IsClassCard(card, CardClass.PALADIN));
			Assert.Single(choices, card => Cards.IsClassCard(card, CardClass.ROGUE));

			IPlayable chosen = CardPlayTestHelper.Pick(game);
			Assert.True(chosen.Card.IsSecret);
			Assert.Contains(chosen, game.Player1.HandZone);
		}

		[Fact]
		public void Replicatron_TransformsItsNeighborAtItsOwnersTurnEndAndSurvivesClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion neighbor = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion replicatron = FixtureGameBuilder.PlayMinion(game, "BT_190");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneEnemy = (Minion)clone.IdEntityDic[enemy.Id];
			Minion cloneReplicatron = (Minion)clone.IdEntityDic[replicatron.Id];

			CardPlayTestHelper.EndTurn(clone);

			Minion cloneNeighbor = Assert.Single(clone.Player1.BoardZone, minion => minion != cloneReplicatron);
			Assert.Equal(("BT_190", 3, 3),
				(cloneNeighbor.Card.Id, cloneNeighbor.AttackDamage, cloneNeighbor.Health));
			Assert.True(cloneNeighbor.Card.IsRace(Race.MECHANICAL));
			Assert.Equal("CS2_182", neighbor.Card.Id);
			Assert.Equal("CS2_182", cloneEnemy.Card.Id);
			CardPlayTestHelper.EndTurn(game);
			Minion originalNeighborCopy = Assert.Single(game.Player1.BoardZone, minion => minion != replicatron);
			Assert.Equal("BT_190", originalNeighborCopy.Card.Id);
			Assert.Equal((3, 3), (replicatron.AttackDamage, replicatron.Health));
		}

		[Fact]
		public void Replicatron_CopiesItsOwnEnchantmentAndDropsTheNeighborsEnchantment()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion neighbor = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion replicatron = FixtureGameBuilder.PlayMinion(game, "BT_190");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_004"), neighbor);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_257"), replicatron);

			Assert.Equal((4, 7), (neighbor.AttackDamage, neighbor.Health));
			Assert.Equal((5, 6, true), (replicatron.AttackDamage, replicatron.Health, replicatron.HasLifeSteal));
			CardPlayTestHelper.EndTurn(game);

			Minion copy = Assert.Single(game.Player1.BoardZone, minion => minion != replicatron);
			Assert.Equal(("BT_190", 5, 6, true),
				(copy.Card.Id, copy.AttackDamage, copy.Health, copy.HasLifeSteal));
			Assert.DoesNotContain(neighbor, game.Player1.BoardZone);
		}

		[Fact]
		public void Replicatron_ReplacedNeighbourDoesNotExecuteItsQueuedTrigger()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion first = FixtureGameBuilder.PlayMinion(game, "BT_190");
			Minion second = FixtureGameBuilder.PlayMinion(game, "BT_190");
			CardPlayTestHelper.PlayFromHand(game, "CS2_004", first);

			CardPlayTestHelper.EndTurn(game);

			Assert.Contains(first, game.Player1.BoardZone);
			Assert.DoesNotContain(second, game.Player1.BoardZone);
			Assert.All(game.Player1.BoardZone, minion =>
				Assert.Equal(("BT_190", 3, 5), (minion.Card.Id, minion.AttackDamage, minion.Health)));
		}

		[Fact]
		public void UnstableFelbolt_DamagesTheTargetAndTheOnlyFriendlyMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "BT_199", enemy);

			Assert.Equal(3, friendly.Damage);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(9, game.Player1.RemainingMana);
		}

		[Fact]
		public void UnstableFelbolt_DamagesTheEnemyEvenWhenNoFriendlyMinionCanBeHit()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "BT_199", enemy);

			Assert.Equal(3, enemy.Damage);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void ScrapShot_DamagesTheTargetAndBuffsABeastInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion beast = (Minion)CardPlayTestHelper.Hand(game, "CS2_120");
			Minion nonBeast = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(game, "BT_205");

			Assert.Equal(4, spell.Cost);
			CardPlayTestHelper.Play(game, spell, enemy);

			Assert.Equal(3, enemy.Damage);
			Assert.Equal((5, 6), (beast.AttackDamage, beast.Health));
			Assert.Equal((4, 5), (nonBeast.AttackDamage, nonBeast.Health));
			Assert.Equal(6, game.Player1.RemainingMana);
		}

		[Fact]
		public void ScavengersIngenuity_DrawsAndBuffsABeastWithoutChangingOtherDeckCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "BT_213");

			Minion drawn = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal("CS2_120", drawn.Card.Id);
			Assert.Equal((5, 6), (drawn.AttackDamage, drawn.Health));
			Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
			Assert.Equal(8, game.Player1.RemainingMana);
		}

		[Fact]
		public void DragonmawOverseer_BuffsAnotherFriendlyMinionAtTurnEndInAnIsolatedClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion overseer = FixtureGameBuilder.PlayMinion(game, "BT_256");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneAlly = (Minion)clone.IdEntityDic[ally.Id];
			Minion cloneOverseer = (Minion)clone.IdEntityDic[overseer.Id];
			Minion cloneEnemy = (Minion)clone.IdEntityDic[enemy.Id];

			CardPlayTestHelper.EndTurn(clone);

			Assert.Equal((6, 7), (cloneAlly.AttackDamage, cloneAlly.Health));
			Assert.Equal((2, 2), (cloneOverseer.AttackDamage, cloneOverseer.Health));
			Assert.Equal((4, 5), (cloneEnemy.AttackDamage, cloneEnemy.Health));
			Assert.Equal((4, 5), (ally.AttackDamage, ally.Health));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal((6, 7), (ally.AttackDamage, ally.Health));
		}

		[Fact]
		public void Apotheosis_BuffsWithLifestealAndTheEnchantSurvivesClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			game.Player1.Hero.Damage = 5;
			IPlayable spell = CardPlayTestHelper.Hand(game, "BT_257");

			Assert.Equal(3, spell.Cost);
			CardPlayTestHelper.Play(game, spell, target);
			Assert.Equal((4, 6, true), (target.AttackDamage, target.Health, target.HasLifeSteal));
			Assert.Equal(7, game.Player1.RemainingMana);

			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneTarget = (Minion)clone.IdEntityDic[target.Id];
			Minion cloneEnemy = (Minion)clone.IdEntityDic[enemy.Id];
			CardPlayTestHelper.Attack(clone, cloneTarget, cloneEnemy);

			Assert.Equal(29, clone.Player1.Hero.Health);
			Assert.Contains(cloneEnemy, clone.Player2.GraveyardZone);
			Assert.Equal(25, game.Player1.Hero.Health);
			Assert.Contains(enemy, game.Player2.BoardZone);
			CardPlayTestHelper.Attack(game, target, enemy);
			Assert.Equal(29, game.Player1.Hero.Health);
		}

		[Theory]
		[InlineData(false, 1, false)]
		[InlineData(true, 2, true)]
		public void DragonmawSentinel_GainsAttackAndLifestealOnlyWithDragonInHand(bool holdingDragon,
			int attack, bool lifesteal)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			if (holdingDragon)
				CardPlayTestHelper.Hand(game, "EX1_284");

			Minion sentinel = FixtureGameBuilder.PlayMinion(game, "BT_262");

			Assert.Equal((attack, 4, lifesteal), (sentinel.AttackDamage, sentinel.Health, sentinel.HasLifeSteal));
			Assert.Equal(8, game.Player1.RemainingMana);
		}
	}
}
