// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TitanAbilitiesTest
	{
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void Aggramar_EnchantsTheEquippedWeapon(int ability)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_092");
			CardPlayTestHelper.EndTurn(game);
			Minion defender = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Weapon axe = game.Player1.Hero.Weapon;

			UseAbility(game, titan, ability);

			Assert.Same(axe, game.Player1.Hero.Weapon);
			Assert.Equal(ability == 3 ? 5 : 3, axe.AttackDamage);
			int handCount = game.Player1.HandZone.Count;
			Assert.True(game.Process(game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.HERO_ATTACK && option.Target == defender)));
			Assert.Equal(handCount + (ability == 1 ? 1 : 0), game.Player1.HandZone.Count);
			Assert.Equal(ability == 2 ? 1 : 0, game.Player1.BoardZone.Count(m =>
				m.Card.Id == "TTN_092e2t" && m.AttackDamage == 3 && m.Health == 3 && m.HasTaunt));
			Assert.Equal(ability == 3 ? 30 : 26, game.Player1.Hero.Health);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void Aggramar_AttackEffectStaysWithTheStoredAndRestoredWeapon(int ability)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_092");
			UseAbility(game, titan, ability);
			Weapon original = game.Player1.Hero.Weapon;
			Minion carrier = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_012");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");

			int handCount = game.Player1.HandZone.Count;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(handCount, game.Player1.HandZone.Count);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "TTN_092e2t");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", carrier);
			Assert.Equal(original.Card.Id, game.Player1.Hero.Weapon.Card.Id);
			Assert.NotSame(original, game.Player1.Hero.Weapon);
			CardPlayTestHelper.EndTurn(game);

			Game clone = game.Clone(resetRandomSeed: false);
			AssertWeaponAttackBenefit(clone, ability);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "TTN_092e2t");
			AssertWeaponAttackBenefit(game, ability);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void Aggramar_AttackEffectFollowsWeaponAcrossHeroReplacement(int ability)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_092");
			UseAbility(game, titan, ability);
			Weapon original = game.Player1.Hero.Weapon;
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "ICC_827");

			Assert.Equal("ICC_827", game.Player1.Hero.Card.Id);
			Assert.Same(original, game.Player1.Hero.Weapon);
			AssertWeaponAttackBenefit(game, ability);
		}

		[Fact]
		public void AmanThul_VisionSummonsASixCostMinionBeforeLegendaryDiscover()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_429");

			UseAbility(game, titan, 3);

			Minion summoned = Assert.Single(game.Player1.BoardZone, minion => minion != titan);
			Assert.Equal(6, summoned.Card.Cost);
			Assert.True(summoned.HasTaunt);
			Assert.True(summoned.HasLifeSteal);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(Rarity.LEGENDARY, card.Rarity);
			});
		}

		[Fact]
		public void Norgannon_UsesTheMageSecretPoolAndQuadruplesTheLastAbility()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_075");

			UseAbility(game, titan, 3);

			var secret = Assert.Single(game.Player1.SecretZone);
			Assert.Equal(CardClass.MAGE, secret.Card.Class);
			Assert.True(secret.Card.IsSecret);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			UseAbility(game, titan, 2);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, CardPlayTestHelper.Hand(game, "GAME_005", game.Player2).Cost);
			CardPlayTestHelper.EndTurn(game);
			UseAbility(game, titan, 1, game.Player2.Hero);
			Assert.Equal(10, game.Player2.Hero.Health);
		}

		[Fact]
		public void Yogg_ReignOfChaosTransfersAnExistingBeastWithoutSummoningIt()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion beast = CardPlayTestHelper.Board(game.Player2, "EX1_577");
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOG_516");
			int summonedBeasts = game.Player1.NumBeastSummonedThisGame;

			UseAbility(game, titan, 1, beast);

			Assert.Equal(summonedBeasts, game.Player1.NumBeastSummonedThisGame);
			Assert.Same(game.Player1.BoardZone, beast.Zone);
			Assert.Equal(game.Player1.PlayerId, beast[GameTag.CONTROLLER]);
		}

		[Fact]
		public void Yogg_InduceInsanityResolvesCombatBetweenEnemyMinions()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOG_516");

			UseAbility(game, titan, 2);

			Assert.Same(game.Player2.GraveyardZone, first.Zone);
			Assert.Same(game.Player2.GraveyardZone, second.Zone);
		}

		[Fact]
		public void Yogg_TentacleSwarmLeavesHeldCardsAndFillsTheFreeSlots()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable held = CardPlayTestHelper.Hand(game, "CS2_182");
			Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOG_516");

			UseAbility(game, titan, 3);

			Assert.Same(game.Player1.HandZone, held.Zone);
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(9, game.Player1.HandZone.Count(card => card.Card.Id == "YOG_514"));
		}

		private static void UseAbility(Game game, Minion titan, int ability, ICharacter target = null)
		{
			Assert.True(game.Process(game.CurrentPlayer.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.TITAN_ABILITY && option.Source == titan &&
				option.ChooseOne == ability && option.Target == target)));
		}

		private static void AssertWeaponAttackBenefit(Game game, int ability)
		{
			int handCount = game.Player1.HandZone.Count;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(handCount + (ability == 1 ? 1 : 0), game.Player1.HandZone.Count);
			Assert.Equal(ability == 2 ? 1 : 0, game.Player1.BoardZone.Count(m => m.Card.Id == "TTN_092e2t"));
		}
	}
}
