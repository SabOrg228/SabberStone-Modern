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
	public class TreasuresTest
	{
		private const string Dragon = "DRG_019";
		private const string Blade = "ONY_005tc5";
		private const string Hilt = "ONY_005tc6";
		private const string QuelDelar = "ONY_005tc7";

		private static readonly HashSet<string> ActiveTreasures = new HashSet<string>
		{
			"ONY_005tc5", "ONY_005tc6", "ONY_005ta10", "ONY_005ta3", "ONY_005ta2",
			"ONY_005ta1", "ONY_005ta9", "ONY_005tb7", "ONY_005ta11", "ONY_005ta7",
			"ONY_005ta12", "ONY_005ta13", "ONY_005tb1", "ONY_005ta8", "ONY_005tb14",
			"ONY_005tb13", "ONY_005tb8", "ONY_005tb12", "ONY_005tb9", "ONY_005ta5",
			"ONY_005tb2", "ONY_005ta4", "ONY_005tb5", "ONY_005tb4", "ONY_005tc3",
			"ONY_005ta6", "ONY_005tc1", "ONY_005tc2"
		};

		private static Game NewGame(int seed = 251952)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat("CS2_182", 20).ToArray());
			CardPlayTestHelper.Deck(game.Player2, Enumerable.Repeat("CS2_182", 20).ToArray());
			return game;
		}

		private static Game ReadyKazakusan(int seed = 251952)
		{
			Game game = NewGame(seed);
			for (int i = 0; i < 4; i++)
			{
				IPlayable dragon = CardPlayTestHelper.Hand(game, Dragon);
				game.Player1.UsedMana = 0;
				CardPlayTestHelper.Play(game, dragon);
			}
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

		[Fact]
		public void Kazakusan_RequiresFourOtherPlayedDragons_AndDoesNotRemoveTheDeckEarly()
		{
			Game game = NewGame();
			int deckCount = game.Player1.DeckZone.Count;
			PlayTreasure(game, "ONY_005");
			Assert.Null(game.Player1.Choice);
			Assert.Equal(deckCount, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Kazakusan_ReplacesTheDeck_OffersFiveDistinctTreasures_AndAddsTwoCopies()
		{
			Game game = ReadyKazakusan();
			PlayTreasure(game, "ONY_005");
			Assert.Empty(game.Player1.DeckZone);

			var selected = new List<string>();
			for (int round = 0; round < 5; round++)
			{
				Card[] offers = CardPlayTestHelper.ChoiceCards(game);
				Assert.Equal(3, offers.Length);
				Assert.Equal(3, offers.Select(card => card.Id).Distinct().Count());
				Assert.All(offers, card => Assert.Contains(card.Id, ActiveTreasures));
				Assert.DoesNotContain(offers, card => selected.Contains(card.Id));
				selected.Add(CardPlayTestHelper.Pick(game, 0).Card.Id);
			}

			Assert.Equal(5, selected.Distinct().Count());
			Assert.Equal(10, game.Player1.DeckZone.Count);
			foreach (string id in selected)
				Assert.Equal(2, game.Player1.DeckZone.Count(card => card.Card.Id == id));
		}

		[Fact]
		public void Kazakusan_PendingChoiceClonesWithoutChangingTheRandomState()
		{
			Game game = ReadyKazakusan();
			PlayTreasure(game, "ONY_005");
			Game clone = game.Clone(resetRandomSeed: false, history: game.History);

			Assert.Equal(CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id), CardPlayTestHelper.ChoiceCards(clone).Select(card => card.Id));
			CardPlayTestHelper.Pick(game, 1);
			CardPlayTestHelper.Pick(clone, 1);
			Assert.Equal(game.Hash(), clone.Hash());
		}

		[Fact]
		public void Kazakusan_BladeAndHiltAssembleIntoTwoQuelDelars()
		{
			Game found = null;
			for (int seed = 1; seed <= 500 && found == null; seed++)
			{
				Game game = ReadyKazakusan(seed);
				PlayTreasure(game, "ONY_005");
				var selected = new HashSet<string>();
				for (int round = 0; round < 5; round++)
				{
					Card[] offers = CardPlayTestHelper.ChoiceCards(game);
					int index = Array.FindIndex(offers, card =>
						(card.Id == Blade || card.Id == Hilt) && !selected.Contains(card.Id));
					if (index < 0) index = 0;
					selected.Add(CardPlayTestHelper.Pick(game, index).Card.Id);
				}
				if (selected.Contains(Blade) && selected.Contains(Hilt)) found = game;
			}

			Assert.NotNull(found);
			Assert.Equal(8, found.Player1.DeckZone.Count);
			Assert.Equal(2, found.Player1.DeckZone.Count(card => card.Card.Id == QuelDelar));
			Assert.DoesNotContain(found.Player1.DeckZone, card => card.Card.Id == Blade || card.Card.Id == Hilt);
		}

		[Fact]
		public void NecroticPoison_DestroysATargetMinion()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "ONY_005ta1", target);
			Assert.IsType<GraveyardZone>(target.Zone);
		}

		[Fact]
		public void Spyglass_CopiesTheOnlyOpponentHandCardAndReducesItsCostByThree()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			PlayTreasure(game, "ONY_005ta10");
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_182", copy.Card.Id);
			Assert.Equal(1, copy.Cost);
		}

		[Fact]
		public void ClockworkAssistant_GainsOneOneForEachSpellCastThisGame()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			IPlayable inHand = CardPlayTestHelper.Hand(game, "ONY_005ta11");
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
		public void GrimmerPatron_SummonsACopyAtTheEndOfItsOwnersTurn()
		{
			Game game = ReadyKazakusan();
			Minion patron = (Minion)PlayTreasure(game, "ONY_005ta12");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == patron.Card.Id));
		}

		[Fact]
		public void PuzzleBox_TransformsEveryMinionIntoAThreeCostHigherMinion()
		{
			Game game = ReadyKazakusan();
			Minion own = game.Player1.BoardZone[0];
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int ownCost = own.Card.Cost;
			int enemyCost = enemy.Card.Cost;
			game.SetRandomSeed(1);
			PlayTreasure(game, "ONY_005ta13");
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.Single(game.Player2.BoardZone);
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal(ownCost + 3, minion.Card.Cost));
			Assert.All(game.Player2.BoardZone, minion => Assert.Equal(enemyCost + 3, minion.Card.Cost));
		}

		[Fact]
		public void MutatingInjection_GivesTheTargetFourFourAndTaunt()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "ONY_005ta2", target);
			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(9, target.Health);
			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void TheExorcisor_SilencesAMinionAttackedByItsWeapon()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_162");
			PlayTreasure(game, "ONY_005ta3");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);
			Assert.Contains(target, game.Player2.BoardZone);
			Assert.False(target.HasTaunt);
			Assert.False(target.HasDivineShield);
		}

		[Fact]
		public void PureCold_DamagesAndFreezesTheEnemyHero()
		{
			Game game = ReadyKazakusan();
			PlayTreasure(game, "ONY_005ta4");
			Assert.Equal(22, game.Player2.Hero.Health);
			Assert.True(game.Player2.Hero.IsFrozen);
		}

		[Fact]
		public void Bubba_SummonsRushBloodhoundsThatAttackTheChosenEnemy()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			PlayTreasure(game, "ONY_005ta5", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.True(game.Player1.BoardZone.All(minion => minion.Card.Id != "ONY_005ta5t" || minion.IsRush));
		}

		[Fact]
		public void HolyBook_SilencesAndDestroysTheTargetThenSummonsATenTenCopy()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "GVG_085");
			PlayTreasure(game, "ONY_005ta6", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Contains(game.Player1.BoardZone, minion =>
				minion.Card.Id == target.Card.Id && minion.AttackDamage == 10 && minion.Health == 10);
		}

		[Fact]
		public void CrustyTheCrustacean_GainsTheDestroyedMinionsStats()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion crusty = (Minion)PlayTreasure(game, "ONY_005ta7", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(7, crusty.AttackDamage);
			Assert.Equal(8, crusty.Health);
		}

		[Fact]
		public void LoomingPresence_DrawsTwoCardsAndGivesFourArmor()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_231");
			PlayTreasure(game, "ONY_005ta8");
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(new[] { "CS2_231", "CS2_182" }, game.Player1.HandZone.Select(card => card.Card.Id));
		}

		[Fact]
		public void BeastlyBeauty_TransformsIntoAnEightEightAfterSurvivingAnAttack()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion beauty = (Minion)PlayTreasure(game, "ONY_005ta9");
			CardPlayTestHelper.Attack(game, beauty, target);
			Minion transformed = game.Player1.BoardZone.Single(minion => minion.Card.Id == "ONY_005ta9t");
			Assert.Equal(8, transformed.AttackDamage);
			Assert.Equal(8, transformed.Health);
		}

		[Fact]
		public void Hyperblaster_IsPoisonousAndMakesTheHeroImmuneWhileAttacking()
		{
			Game game = ReadyKazakusan();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Weapon weapon = (Weapon)PlayTreasure(game, "ONY_005tb1");
			Assert.True(weapon.Poisonous);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.IsType<GraveyardZone>(target.Zone);
		}

		[Fact]
		public void Boombox_SummonsSevenBoomBotsWithRandomEnemyDeathrattles()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			int before = game.Player2.Hero.Damage;
			PlayTreasure(game, "ONY_005tb12");
			Minion[] bots = game.Player1.BoardZone.Where(minion => minion.Card.Id == "GVG_110t").ToArray();
			Assert.Equal(7, bots.Length);
			FixtureGameBuilder.Kill(game, bots[0]);
			Assert.InRange(game.Player2.Hero.Damage - before, 1, 4);
		}

		[Fact]
		public void WaxRager_ResummonsItselfAfterDeath()
		{
			Game game = ReadyKazakusan();
			Minion rager = (Minion)PlayTreasure(game, "ONY_005tb13");
			FixtureGameBuilder.Kill(game, rager);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "ONY_005tb13");
		}

		[Fact]
		public void VampiricFangs_HealsTheHeroByTheDestroyedMinionsHealth()
		{
			Game game = ReadyKazakusan();
			game.Player1.Hero.Damage = 10;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "ONY_005tb14", target);
			Assert.IsType<GraveyardZone>(target.Zone);
			Assert.Equal(25, game.Player1.Hero.Health);
		}

		[Fact]
		public void GnomishArmyKnife_GivesEveryPrintedKeywordToTheTarget()
		{
			Game game = ReadyKazakusan();
			Minion target = game.Player1.BoardZone[0];
			PlayTreasure(game, "ONY_005tb2", target);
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
			Game game = ReadyKazakusan();
			Minion first = CardPlayTestHelper.Board(game.Player2, "GVG_085");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			PlayTreasure(game, "ONY_005tb4");
			Assert.IsType<GraveyardZone>(first.Zone);
			Assert.IsType<GraveyardZone>(second.Zone);
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void StaffOfScales_SummonsThreeRushPoisonousRebornSnakes()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			PlayTreasure(game, "ONY_005tb5");
			Minion[] snakes = game.Player1.BoardZone.Where(minion => minion.Card.Id == "ONY_005tb5t").ToArray();
			Assert.Equal(3, snakes.Length);
			Assert.All(snakes, snake =>
			{
				Assert.True(snake.IsRush);
				Assert.True(snake.Poisonous);
				Assert.Equal(1, snake[GameTag.REBORN]);
			});
		}

		[Fact]
		public void CanopicJars_GivesMinionsLegendaryDeathrattles()
		{
			Game game = ReadyKazakusan();
			Minion target = game.Player1.BoardZone[0];
			PlayTreasure(game, "ONY_005tb7");
			Assert.All(game.Player1.BoardZone, minion => Assert.True(minion.HasDeathrattle));
			FixtureGameBuilder.Kill(game, target);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Rarity == Rarity.LEGENDARY);
		}

		[Fact]
		public void AncientReflections_FillsTheBoardWithOneOneCopiesOfTheChosenMinion()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			Minion source = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			PlayTreasure(game, "ONY_005tb8", source);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, game.Player1.BoardZone.Count(minion => minion.Card.Id == source.Card.Id &&
				minion.AttackDamage == 1 && minion.Health == 1));
		}

		[Fact]
		public void BananaSplit_BuffsTheTargetAndSummonsTwoBuffedCopies()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			Minion source = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			PlayTreasure(game, "ONY_005tb9", source);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(3, minion.AttackDamage);
				Assert.Equal(3, minion.Health);
			});
		}

		[Fact]
		public void EmbersOfRagnaros_FiresThreeEightDamageShotsAtRandomEnemies()
		{
			Game game = ReadyKazakusan();
			CardPlayTestHelper.Clear(game.Player2.BoardZone);
			for (int i = 0; i < 3; i++)
			{
				Minion minion = CardPlayTestHelper.Board(game.Player2, "CS2_182");
				minion.BaseHealth = 100;
				minion.Health = 100;
			}
			PlayTreasure(game, "ONY_005tc1");
			Assert.Equal(24, EnemyDamage(game));
		}

		[Fact]
		public void BookOfTheDead_CostsOneLessPerMinionThatDiedAndDamagesAllEnemies()
		{
			Game game = ReadyKazakusan();
			for (int i = 0; i < 4; i++)
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player2, "CS2_231"));
			CardPlayTestHelper.PassRound(game);
			IPlayable spell = CardPlayTestHelper.Hand(game, "ONY_005tc2");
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
				Game game = ReadyKazakusan(seed);
				CardPlayTestHelper.Clear(game.Player1.BoardZone);
				PlayTreasure(game, "ONY_005tc3");
				Assert.Equal(7, game.Player1.BoardZone.Count);
				foreach (Minion minion in game.Player1.BoardZone)
				{
					Assert.Contains(minion.Card.Name, expected);
					seen.Add(minion.Card.Name);
				}
				if (seen.SetEquals(expected)) break;
			}
			Assert.Equal(expected, seen);
		}

		[Fact]
		public void BladeOfQuelDelar_EquipsTheTwoAttackTwoDurabilityWeapon()
		{
			Game game = ReadyKazakusan();
			Weapon weapon = (Weapon)PlayTreasure(game, Blade);
			Assert.Equal(2, weapon.AttackDamage);
			Assert.Equal(2, weapon.Durability);
		}

		[Fact]
		public void HiltOfQuelDelar_GivesTheTargetThreeThree()
		{
			Game game = ReadyKazakusan();
			Minion target = game.Player1.BoardZone[0];
			PlayTreasure(game, Hilt, target);
			Assert.Equal(target.Card.ATK + 3, target.AttackDamage);
			Assert.Equal(target.Card.Health + 3, target.Health);
		}

		[Fact]
		public void QuelDelar_DealsFourToAllEnemiesAfterTheHeroAttacks()
		{
			Game game = ReadyKazakusan();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.BaseHealth = 100;
			enemy.Health = 100;
			PlayTreasure(game, QuelDelar);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);
			Assert.Equal(4, game.Player2.Hero.Damage);
			Assert.Equal(8, enemy.Damage);
		}
	}
}
