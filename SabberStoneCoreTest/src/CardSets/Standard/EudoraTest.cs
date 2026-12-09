// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class EudoraTest
	{
		private static readonly HashSet<string> Loot = new HashSet<string>
		{
			"VAC_464t2", "VAC_464t3", "VAC_464t4", "VAC_464t5", "VAC_464t6",
			"VAC_464t7", "VAC_464t8", "VAC_464t9", "VAC_464t10", "VAC_464t11",
			"VAC_464t12", "VAC_464t14", "VAC_464t15", "VAC_464t16", "VAC_464t17",
			"VAC_464t18", "VAC_464t19", "VAC_464t20", "VAC_464t21", "VAC_464t22",
			"VAC_464t23", "VAC_464t24", "VAC_464t25", "VAC_464t26", "VAC_464t27",
			"VAC_464t28", "VAC_464t29", "VAC_464t30"
		};

		private static Game NewGame(int seed = 251952)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, seed: seed);
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			CardPlayTestHelper.Clear(game.Player2.BoardZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			game.Player1.UsedMana = 0;
			return game;
		}

		private static IPlayable PlayTreasure(Game game, string id, ICharacter target = null)
		{
			game.Player1.UsedMana = 0;
			return CardPlayTestHelper.PlayFromHand(game, id, target);
		}

		private static int EnemyDamage(Game game) => game.Player2.Hero.Damage +
			game.Player2.BoardZone.Sum(minion => minion.Damage);

		private static void PlayForeignCards(Game game)
		{
			// Hellfire has no target; pass the public no-target play option.
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", target);
		}

		private static void CompleteQuest(Game game)
		{
			CardPlayTestHelper.PlayFromHand(game, "VAC_464");
			Assert.Contains(game.Player1.SecretZone, card => card.Card.Id == "VAC_464t");
			PlayForeignCards(game);
		}

		[Fact]
		public void Eudora_CompletesSidequest_AndCreatesTwoSequentialDiscoverChoices()
		{
			Game game = NewGame();
			CompleteQuest(game);

			// The sidequest remains visible while its two reward choices resolve.
			Assert.NotNull(game.Player1.SecretZone.FirstOrDefault(card => card.Card.Id == "VAC_464t"));
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Contains(card.Id, Loot));
			Assert.DoesNotContain(CardPlayTestHelper.ChoiceCards(game), card => card.Id == "VAC_464t31");

			IPlayable first = CardPlayTestHelper.Pick(game, 0);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == first.Card.Id &&
				card[GameTag.DISPLAYED_CREATOR] > 0);
			Assert.NotNull(game.Player1.SecretZone.FirstOrDefault(card => card.Card.Id == "VAC_464t"));
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Contains(card.Id, Loot));

			CardPlayTestHelper.Pick(game, 0);
			Assert.Null(game.Player1.Choice);
			Assert.DoesNotContain(game.Player1.SecretZone, card => card.Card.Id == "VAC_464t");
			Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "VAC_464t");
		}

		[Fact]
		public void Eudora_SidequestCountsOnlyCardsFromOtherClasses()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "VAC_464");
			Spell quest = Assert.IsType<Spell>(game.Player1.SecretZone.Single(card => card.Card.Id == "VAC_464t"));

			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.Equal(0, quest.QuestProgress);
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			Assert.Equal(1, quest.QuestProgress);
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			Assert.Equal(2, quest.QuestProgress);
		}

		[Fact]
		public void Eudora_SidequestUsesEveryClassOfMulticlassCards()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "VAC_464");
			Spell quest = Assert.IsType<Spell>(game.Player1.SecretZone.Single(card => card.Card.Id == "VAC_464t"));
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "DEEP_012"); // Demon Hunter/Rogue belongs to this hero's class.
			Assert.Equal(0, quest.QuestProgress);
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "SCH_182"); // Druid/Shaman belongs to other classes.
			Assert.Equal(1, quest.QuestProgress);
		}

		[Fact]
		public void Eudora_DiscoverUsesTheFullNativePool_AndDoesNotOfferForgedQuelDelar()
		{
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 100 && seen.Count < Loot.Count; seed++)
			{
				Game game = NewGame(seed);
				CompleteQuest(game);
				foreach (Card card in CardPlayTestHelper.ChoiceCards(game))
				{
					Assert.Contains(card.Id, Loot);
					seen.Add(card.Id);
				}
				CardPlayTestHelper.Pick(game, 0);
				foreach (Card card in CardPlayTestHelper.ChoiceCards(game))
				{
					Assert.Contains(card.Id, Loot);
					seen.Add(card.Id);
				}
			}
			Assert.True(Loot.SetEquals(seen));
		}

		[Fact]
		public void QuelDelarPieces_InHandForgeIntoQuelDelar()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, "VAC_464t29");
			CardPlayTestHelper.Hand(game, "VAC_464t30");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_464t31"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_464t29"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "VAC_464t30"));
			Assert.Contains(game.Player1.SetasideZone, card => card.Card.Id == "VAC_464t29");
			Assert.Contains(game.Player1.SetasideZone, card => card.Card.Id == "VAC_464t30");
		}

		[Fact]
		public void NecroticPoison_DestroysTargetMinion()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "VAC_464t2", target);
			Assert.IsType<GraveyardZone>(target.Zone);
		}

		[Fact]
		public void MutatingInjection_GivesFourFourAndTaunt()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "VAC_464t3", target);
			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(9, target.Health);
			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void TheExorcisor_SilencesAMinionAttackedByItsWeapon()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_162");
			PlayTreasure(game, "VAC_464t4");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);
			Assert.Contains(target, game.Player2.BoardZone);
			Assert.False(target.HasTaunt);
			Assert.False(target.HasDivineShield);
		}

		[Fact]
		public void PureCold_DamagesAndFreezesEnemyHero()
		{
			Game game = NewGame();
			PlayTreasure(game, "VAC_464t5");
			Assert.Equal(22, game.Player2.Hero.Health);
			Assert.True(game.Player2.Hero.IsFrozen);
		}

		[Fact]
		public void Bubba_SummonsSixRushBloodhoundsThatAttackTarget()
		{
			Game game = NewGame();
			// Keep the target alive and harmless so the assertion observes all six
			// summoned hounds after their rush attacks.
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.AttackDamage = 0;
			target.BaseHealth = 100;
			target.Health = 100;
			PlayTreasure(game, "VAC_464t6", target);
			Assert.Same(game.Player2.BoardZone, target.Zone);
			Assert.Equal(6, target.Damage);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "ONY_005ta5t"));
			Assert.All(game.Player1.BoardZone.Where(minion => minion.Card.Id == "ONY_005ta5t"),
				minion => Assert.True(minion.IsRush));
		}

		[Fact]
		public void HolyBook_SilencesDestroysAndSummonsTenTenCopy()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "GVG_085");
			PlayTreasure(game, "VAC_464t7", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == target.Card.Id &&
				minion.AttackDamage == 10 && minion.Health == 10);
		}

		[Fact]
		public void Crusty_GainsDestroyedMinionsAttackAndHealth()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion crusty = (Minion)PlayTreasure(game, "VAC_464t8", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(7, crusty.AttackDamage);
			Assert.Equal(8, crusty.Health);
		}

		[Fact]
		public void LoomingPresence_DrawsTwoAndGainsFourArmor()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_231");
			PlayTreasure(game, "VAC_464t9");
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Spyglass_CopiesOpponentHandCardAtThreeLessCost()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			PlayTreasure(game, "VAC_464t10");
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_182", copy.Card.Id);
			Assert.Equal(1, copy.Cost);
		}

		[Fact]
		public void ClockworkAssistant_UsesSpellsCastBeforeAndAfterPlay()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			IPlayable inHand = CardPlayTestHelper.Hand(game, "VAC_464t11");
			Assert.Equal(3, ((Minion)inHand).AttackDamage);
			Assert.Equal(3, ((Minion)inHand).Health);
			CardPlayTestHelper.Play(game, inHand);
			Minion assistant = (Minion)inHand;
			Assert.Equal(3, assistant.AttackDamage);
			Assert.Equal(3, assistant.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(4, assistant.AttackDamage);
			Assert.Equal(4, assistant.Health);
		}

		[Fact]
		public void ClockworkAssistant_SummonedFromDeckUsesAllSpellsCastThisGame()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Deck(game.Player1, "VAC_464t11");
			CardPlayTestHelper.PlayFromHand(game, "DAL_173");
			Minion deckMinion = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("VAC_464t11", deckMinion.Card.Id);
			Assert.Equal(4, deckMinion.AttackDamage);
			Assert.Equal(4, deckMinion.Health);
		}

		[Fact]
		public void ClockworkAssistant_ClonePreservesAuraAndKeepsSpellCountsIsolated()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Minion original = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_464t11");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion copiedState = clone.Player1.BoardZone.Single(minion => minion.Id == original.Id);

			Assert.Equal((3, 3), (copiedState.AttackDamage, copiedState.Health));
			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", clone.Player2.Hero);
			Assert.Equal((4, 4), (copiedState.AttackDamage, copiedState.Health));
			Assert.Equal((3, 3), (original.AttackDamage, original.Health));
		}

		[Fact]
		public void ClockworkAssistant_PreservesDamageWhenItsAuraGrows()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Minion assistant = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_464t11");
			assistant.Damage = 1;
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(4, assistant.AttackDamage);
			Assert.Equal(4, assistant.BaseHealth);
			Assert.Equal(3, assistant.Health);
			Assert.Equal(1, assistant.Damage);
		}

		[Fact]
		public void ClockworkAssistant_SilenceRemovesStatsAndStopsFutureGrowth()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Minion assistant = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAC_464t11");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(4, assistant.AttackDamage);
			Assert.Equal(4, assistant.Health);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", assistant);
			Assert.True(assistant.IsSilenced);
			Assert.Equal(1, assistant.AttackDamage);
			Assert.Equal(1, assistant.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(1, assistant.AttackDamage);
			Assert.Equal(1, assistant.Health);
		}

		[Fact]
		public void AncientReflections_PreservesAppliedKeywordsOnCopies()
		{
			Game game = NewGame();
			Minion source = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "VAC_464t3", source);
			PlayTreasure(game, "VAC_464t19", source);
			Assert.Equal(6, game.Player1.BoardZone.Count(minion => minion.Card.Id == source.Card.Id && minion != source));
			Assert.All(game.Player1.BoardZone.Where(minion => minion != source), minion => Assert.True(minion.HasTaunt));
		}

		[Fact]
		public void PuzzleBox_TransformsEveryMinionIntoAThreeCostHigherMinion()
		{
			Game game = NewGame();
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			int ownCost = own.Card.Cost;
			int enemyCost = enemy.Card.Cost;
			PlayTreasure(game, "VAC_464t12");
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal(ownCost + 3, minion.Card.Cost));
			Assert.All(game.Player2.BoardZone, minion => Assert.Equal(enemyCost + 3, minion.Card.Cost));
		}

		[Fact]
		public void Hyperblaster_IsPoisonousAndMakesTheHeroImmuneWhileAttacking()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Weapon weapon = Assert.IsType<Weapon>(PlayTreasure(game, "VAC_464t14"));
			Assert.True(weapon.Poisonous);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.IsType<GraveyardZone>(target.Zone);
		}

		[Fact]
		public void GnomishArmyKnife_GivesAllSevenKeywords()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "VAC_464t15", target);
			Assert.True(target.IsRush);
			Assert.True(target.HasWindfury);
			Assert.True(target.HasDivineShield);
			Assert.True(target.HasLifeSteal);
			Assert.True(target.Poisonous);
			Assert.True(target.HasTaunt);
			Assert.True(target.HasStealth);
		}

		[Fact]
		public void WandOfDisintegration_SilencesAndDestroysAllEnemyMinions()
		{
			Game game = NewGame();
			Minion first = CardPlayTestHelper.Board(game.Player2, "GVG_085");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "VAC_464t16");
			Assert.IsType<GraveyardZone>(first.Zone);
			Assert.IsType<GraveyardZone>(second.Zone);
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void StaffOfScales_SummonsThreeRushPoisonousRebornSnakes()
		{
			Game game = NewGame();
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			PlayTreasure(game, "VAC_464t17");
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, snake =>
			{
				Assert.True(snake.IsRush);
				Assert.True(snake.Poisonous);
				Assert.Equal(1, snake[GameTag.REBORN]);
			});
		}

		[Fact]
		public void CanopicJars_GivesMinionsLegendaryDeathrattles()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "VAC_464t18");
			Assert.All(game.Player1.BoardZone, minion => Assert.True(minion.HasDeathrattle));
			FixtureGameBuilder.Kill(game, target);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Rarity == Rarity.LEGENDARY);
		}

		[Fact]
		public void AncientReflections_FillsTheBoardWithOneOneCopiesOfTheChosenMinion()
		{
			Game game = NewGame();
			Minion source = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "VAC_464t19", source);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, game.Player1.BoardZone.Count(minion => minion.Card.Id == source.Card.Id &&
				minion.AttackDamage == 1 && minion.Health == 1));
		}

		[Fact]
		public void BananaSplit_BuffsTargetAndSummonsTwoCopies()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			PlayTreasure(game, "VAC_464t20", target);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(3, minion.AttackDamage);
				Assert.Equal(3, minion.Health);
			});
		}

		[Fact]
		public void WaxRager_ResummonsItselfAfterDeath()
		{
			Game game = NewGame();
			Minion rager = (Minion)PlayTreasure(game, "VAC_464t22");
			FixtureGameBuilder.Kill(game, rager);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "VAC_464t22");
		}

		[Fact]
		public void Boombox_SummonsSevenBoomBots()
		{
			Game game = NewGame();
			PlayTreasure(game, "VAC_464t21");
			Assert.Equal(7, game.Player1.BoardZone.Count(minion => minion.Card.Id == "GVG_110t"));
		}

		[Fact]
		public void EmbersOfRagnaros_FiresThreeEightDamageShotsAtRandomEnemies()
		{
			Game game = NewGame();
			for (int i = 0; i < 3; i++)
			{
				Minion minion = CardPlayTestHelper.Board(game.Player2, "CS2_182");
				minion.BaseHealth = 100;
				minion.Health = 100;
			}
			PlayTreasure(game, "VAC_464t23");
			Assert.Equal(24, EnemyDamage(game));
		}

		[Fact]
		public void BookOfTheDead_CostsOneLessPerMinionThatDiedAndDamagesAllEnemies()
		{
			Game game = NewGame();
			for (int i = 0; i < 4; i++)
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player2, "CS2_231"));
			// The four Naturalize setup actions spend mana. Reset the turn before
			// exercising the ten-mana post-death cost through Options().
			CardPlayTestHelper.PassRound(game);
			IPlayable spell = CardPlayTestHelper.Hand(game, "VAC_464t24");
			game.AuraUpdate();
			Assert.Equal(10, spell.Cost);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(7, game.Player2.Hero.Damage);
		}

		[Fact]
		public void AnnoyOHorn_FillsTheBoardFromItsFiveMinionNativePool()
		{
			var expected = new HashSet<string>
			{
				"Annoying Fan", "Annoy-o-Tron", "Annoy-o-Module", "Psych-o-Tron", "Annoy-o-Troupe"
			};
			var seen = new HashSet<string>();
			for (int seed = 1; seed <= 200; seed++)
			{
				Game game = NewGame(seed);
				PlayTreasure(game, "VAC_464t25");
				Assert.Equal(7, game.Player1.BoardZone.Count);
				foreach (Minion minion in game.Player1.BoardZone)
				{
					Assert.Contains(minion.Card.Name, expected);
					seen.Add(minion.Card.Name);
				}
				if (seen.SetEquals(expected)) break;
			}
			Assert.True(expected.SetEquals(seen));
		}

		[Fact]
		public void GrimmerPatron_SummonsACopyAtTheEndOfItsOwnersTurn()
		{
			Game game = NewGame();
			Minion patron = (Minion)PlayTreasure(game, "VAC_464t26");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == patron.Card.Id));
		}

		[Fact]
		public void BeastlyBeauty_TransformsIntoAnEightEightAfterSurvivingAnAttack()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion beauty = (Minion)PlayTreasure(game, "VAC_464t27");
			CardPlayTestHelper.Attack(game, beauty, target);
			Minion transformed = game.Player1.BoardZone.Single(minion => minion.Card.Id == "VAC_464t27t");
			Assert.Equal(8, transformed.AttackDamage);
			Assert.Equal(8, transformed.Health);
		}

		[Fact]
		public void VampiricFangs_HealsTheHeroByTheDestroyedMinionsHealth()
		{
			Game game = NewGame();
			game.Player1.Hero.Damage = 10;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "VAC_464t28", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(25, game.Player1.Hero.Health);
		}

		[Fact]
		public void BladeOfQuelDelar_EquipsTheTwoAttackTwoDurabilityWeapon()
		{
			Game game = NewGame();
			Weapon weapon = Assert.IsType<Weapon>(PlayTreasure(game, "VAC_464t29"));
			Assert.Equal(2, weapon.AttackDamage);
			Assert.Equal(2, weapon.Durability);
		}

		[Fact]
		public void HiltOfQuelDelar_GivesTheTargetThreeThree()
		{
			Game game = NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "VAC_464t30", target);
			Assert.Equal(target.Card.ATK + 3, target.AttackDamage);
			Assert.Equal(target.Card.Health + 3, target.Health);
		}

		[Fact]
		public void QuelDelar_DamagesAllEnemiesAfterHeroAttacks()
		{
			Game game = NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.BaseHealth = 100;
			enemy.Health = 100;
			CardPlayTestHelper.Hand(game, "VAC_464t31");
			CardPlayTestHelper.Play(game, game.Player1.HandZone.Single(card => card.Card.Id == "VAC_464t31"));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);
			Assert.Equal(4, game.Player2.Hero.Damage);
			// The weapon deals its attack damage to the defender, then its trigger
			// deals four more to all enemies.
			Assert.Equal(8, enemy.Damage);
		}
	}
}
