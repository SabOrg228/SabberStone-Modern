// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class OutlandBTest
	{
		[Fact]
		public void Flamereaper_DamagesTheTargetAndItsAdjacentEnemyMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			int mana = game.Player1.RemainingMana;

			Weapon weapon = Assert.IsType<Weapon>(CardPlayTestHelper.PlayFromHand(game, "BT_271"));

			Assert.Equal(mana - 7, game.Player1.RemainingMana);
			Assert.Equal((5, 3), (weapon.AttackDamage, weapon.Durability));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);

			Assert.Equal((5, 5, 5), (left.Damage, target.Damage, right.Damage));
			Assert.Equal(2, weapon.Durability);
		}

		[Fact]
		public void Flamereaper_DoesNotRequireAdjacentEnemyMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			CardPlayTestHelper.PlayFromHand(game, "BT_271");

			CardPlayTestHelper.Attack(game, game.Player1.Hero, target);

			Assert.Equal(5, target.Damage);
			Assert.DoesNotContain(game.Player2.BoardZone, m => m != target);
		}

		[Fact]
		public void ShadowCouncil_ReplacesTheWholeHandWithBuffedDemonMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Hand(game, "CS2_023");
			CardPlayTestHelper.Hand(game, "CS2_024");
			int mana = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "BT_306");

			Assert.Equal(mana - 1, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card =>
			{
				Minion minion = Assert.IsType<Minion>(card);
				Assert.True(minion.Card.IsRace(Race.DEMON));
				Assert.Equal(minion.Card[GameTag.ATK] + 2, minion.AttackDamage);
				Assert.Equal(minion.Card[GameTag.HEALTH] + 2, minion.Health);
			});
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "CS2_023" || card.Card.Id == "CS2_024");
		}

		[Fact]
		public void ShadowCouncil_WithNoOtherCardsLeavesTheHandEmpty()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);

			CardPlayTestHelper.PlayFromHand(game, "BT_306");

			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void BladeDance_DealsHeroAttackDamageThreeTimesToRandomEnemyMinions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			Minion[] enemies = Enumerable.Range(0, 3)
				.Select(_ => CardPlayTestHelper.Board(game.Player2, "CS2_186"))
				.ToArray();
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
			int mana = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "BT_354");

			Assert.Equal(mana - 2, game.Player1.RemainingMana);
			Assert.Equal(3, enemies.Sum(m => m.Damage));
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void BladeDance_WithNoEnemyMinionsDoesNotDamageEitherHero()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.UseHeroPower(game);
			int mana = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "BT_354");

			Assert.Equal(mana - 2, game.Player1.RemainingMana);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData(false, 1)]
		[InlineData(true, 2)]
		public void BladeDance_AddsSpellDamageToEachOfTheThreeHits(bool useHeroPower, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_142");
			Minion[] enemies = Enumerable.Range(0, 3)
				.Select(_ => CardPlayTestHelper.Board(game.Player2, "CS2_182"))
				.ToArray();
			if (useHeroPower)
				CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.PlayFromHand(game, "BT_354");
			Assert.All(enemies, minion => Assert.Equal(expectedDamage, minion.Damage));
		}

		[Fact]
		public void WrathscaleNaga_TriggersOnlyForFriendlyMinionDeaths_AndClonesIndependently()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.PlayFromHand(game, "BT_355");
			Assert.Equal(mana - 3, game.Player1.RemainingMana);
			Minion recruit = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneRecruit = (Minion)clone.IdEntityDic[recruit.Id];

			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", clone.Player1.Hero);
			Assert.Equal(1, clone.Player1.Hero.Damage);
			Assert.Equal(0, clone.Player2.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", cloneRecruit);

			Assert.Equal(3, clone.Player2.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			Assert.Contains(recruit, game.Player1.BoardZone);
			Assert.Contains(cloneRecruit, clone.Player1.GraveyardZone);
		}

		[Fact]
		public void Metamorphosis_ChangesPowerForTwoUsesThenRestoresTheOriginalPower()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			HeroPower originalPower = game.Player1.Hero.HeroPower;
			int mana = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "BT_429");

			Assert.Equal(mana - 4, game.Player1.RemainingMana);
			Assert.Equal("BT_429p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(5, game.Player2.Hero.Damage);
			Assert.Equal("BT_429p2", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
			CardPlayTestHelper.PassRound(game);

			Game clone = game.Clone(resetRandomSeed: false);
			HeroPower secondPower = game.Player1.Hero.HeroPower;
			Assert.NotSame(secondPower, clone.Player1.Hero.HeroPower);
			CardPlayTestHelper.UseHeroPower(clone, clone.Player2.Hero);
			Assert.Same(secondPower, game.Player1.Hero.HeroPower);
			Assert.Equal(10, clone.Player2.Hero.Damage);
			Assert.Equal("BT_429p2", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal(originalPower.Card.Id, clone.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Same(originalPower, game.Player1.Hero.HeroPower);
			Assert.Equal(10, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Metamorphosis_RestoresAnOriginalPowerUsedOnAnEarlierTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			HeroPower original = game.Player1.Hero.HeroPower;
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.PlayFromHand(game, "BT_429");
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Same(original, game.Player1.Hero.HeroPower);
			Assert.Equal(10, game.Player2.Hero.Damage);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void AshtongueSlayer_RequiresStealthAndGrantsAttackAndTemporaryImmunity()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			Minion visible = CardPlayTestHelper.Board(game.Player1, "CS2_186");
			Minion stealth = CardPlayTestHelper.Board(game.Player1, "EX1_010");
			IPlayable slayer = CardPlayTestHelper.Hand(game, "BT_702");
			int mana = game.Player1.RemainingMana;

			Assert.Null(CardPlayTestHelper.PlayOption(game, slayer, visible));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, slayer, stealth));
			CardPlayTestHelper.Play(game, slayer, stealth);

			Assert.Equal(mana - 2, game.Player1.RemainingMana);
			Assert.Equal(5, stealth.AttackDamage);
			Assert.True(stealth.IsImmune);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, stealth.AttackDamage);
			Assert.False(stealth.IsImmune);
		}

		[Fact]
		public void GreyheartSage_DrawsTwoOnlyForAFriendlyStealthedMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player1, "EX1_010");
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_186");
			int mana = game.Player1.RemainingMana;

			CardPlayTestHelper.PlayFromHand(game, "BT_710");

			Assert.Equal(mana - 3, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(new[] { "CS2_120", "CS2_186" }, game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id));
		}

		[Fact]
		public void GreyheartSage_DoesNotCountAnEnemyStealthedMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(game.Player2, "EX1_010");
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_186");

			CardPlayTestHelper.PlayFromHand(game, "BT_710");

			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Theory]
		[InlineData("BT_715", 2, 3, 2)]
		[InlineData("BT_716", 4, 10, 7)]
		public void BonechewerMinions_GainTwoAttackPerDamageAndCloneIndependently(string id, int attack, int health, int cost)
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			int mana = game.Player1.RemainingMana;
			Minion brawler = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(mana - cost, game.Player1.RemainingMana);
			Minion[] attackers =
			{
				CardPlayTestHelper.Board(game.Player2, "CS2_101t"),
				CardPlayTestHelper.Board(game.Player2, "CS2_101t")
			};
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneBrawler = (Minion)clone.IdEntityDic[brawler.Id];
			Minion cloneAttacker = (Minion)clone.IdEntityDic[attackers[0].Id];

			CardPlayTestHelper.EndTurn(clone);
			CardPlayTestHelper.Attack(clone, cloneAttacker, cloneBrawler);

			Assert.Equal(attack + 2, cloneBrawler.AttackDamage);
			Assert.Equal(attack, brawler.AttackDamage);
			Assert.Contains(attackers[0], game.Player2.BoardZone);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attackers[0], brawler);
			CardPlayTestHelper.Attack(game, attackers[1], brawler);

			Assert.Equal(attack + 4, brawler.AttackDamage);
			Assert.Equal(2, brawler.Damage);
			Assert.Equal(health - 2, brawler.Health);
		}

		[Fact]
		public void BlisteringRot_SummonsACopyOfItsBuffedStatsAtTurnEnd()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			int mana = game.Player1.RemainingMana;
			Minion rot = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_721");
			Assert.Equal(mana - 3, game.Player1.RemainingMana);
			int manaAfterRot = game.Player1.RemainingMana;
			CardPlayTestHelper.PlayFromHand(game, "CS2_009", rot);
			Assert.Equal(manaAfterRot - 2, game.Player1.RemainingMana);

			CardPlayTestHelper.EndTurn(game);

			Minion summoned = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BT_721t");
			Assert.Equal((3, 5), (summoned.AttackDamage, summoned.Health));
		}

		[Fact]
		public void BlisteringRot_DoesNotSummonWhenTheBoardIsFull()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_101t");
			CardPlayTestHelper.PlayFromHand(game, "BT_721");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "BT_721t");
		}

		[Fact]
		public void RocketAugmerchant_DamagesAndGrantsRushWithoutAllowingHeroAttacks()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion target = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_186");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_101t");
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.PlayFromHand(game, "BT_723", target);

			Assert.Equal(mana - 1, game.Player1.RemainingMana);
			Assert.Equal(1, target.Damage);
			Assert.True(target.IsRush);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(option.Source, target) && ReferenceEquals(option.Target, game.Player2.Hero));
			CardPlayTestHelper.Attack(game, target, enemy);
			Assert.Contains(enemy, game.Player2.GraveyardZone);
		}

		[Fact]
		public void RocketAugmerchant_GrantsRushEvenWhenDivineShieldAbsorbsItsDamage()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player1, "EX1_008");

			CardPlayTestHelper.PlayFromHand(game, "BT_723", target);

			Assert.False(target.HasDivineShield);
			Assert.Equal(0, target.Damage);
			Assert.True(target.IsRush);
		}

		[Fact]
		public void OverconfidentOrc_LosesItsAttackBonusWhenDamagedAndRegainsItAtFullHealth()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			int mana = game.Player1.RemainingMana;
			Minion orc = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_730");
			Assert.Equal(mana - 3, game.Player1.RemainingMana);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_101t");

			Assert.Equal(3, orc.AttackDamage);
			Assert.True(orc.HasTaunt);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, orc);
			Assert.Equal(1, orc.AttackDamage);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", orc);

			Assert.Equal(0, orc.Damage);
			Assert.Equal(3, orc.AttackDamage);
		}

		[Fact]
		public void SupremeAbyssal_CantAttackHeroesUntilSilenced_AndCloneKeepsRestriction()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			int mana = game.Player1.RemainingMana;
			Minion abyssal = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_734");
			Assert.Equal(mana - 8, game.Player1.RemainingMana);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_101t");
			Assert.True(abyssal.CantAttackHeroes);
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneAbyssal = (Minion)clone.IdEntityDic[abyssal.Id];
			Minion cloneEnemy = (Minion)clone.IdEntityDic[enemy.Id];
			Assert.True(cloneAbyssal.CantAttackHeroes);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(clone);

			PlayerTask[] attacks = game.Player1.Options()
				.Where(option => option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, abyssal))
				.ToArray();
			Assert.Contains(attacks, option => ReferenceEquals(option.Target, enemy));
			Assert.DoesNotContain(attacks, option => ReferenceEquals(option.Target, game.Player2.Hero));
			PlayerTask[] cloneAttacks = clone.Player1.Options()
				.Where(option => option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, cloneAbyssal))
				.ToArray();
			Assert.Contains(cloneAttacks, option => ReferenceEquals(option.Target, cloneEnemy));
			Assert.True(cloneAbyssal.CantAttackHeroes);
			Assert.DoesNotContain(cloneAttacks, option => ReferenceEquals(option.Target, clone.Player2.Hero));
			CardPlayTestHelper.Attack(clone, cloneAbyssal, cloneEnemy);
			Assert.Contains(cloneEnemy, clone.Player2.GraveyardZone);

			CardPlayTestHelper.Hand(game, "EX1_332");
			int manaBeforeSilence = game.Player1.RemainingMana;
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", abyssal);
			Assert.Equal(manaBeforeSilence, game.Player1.RemainingMana);
			Assert.False(abyssal.CantAttackHeroes);
			PlayerTask[] silencedAttacks = game.Player1.Options()
				.Where(option => option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, abyssal))
				.ToArray();
			Assert.Contains(silencedAttacks, option => ReferenceEquals(option.Target, game.Player2.Hero));
			CardPlayTestHelper.Attack(game, abyssal, game.Player2.Hero);
			Assert.Equal(12, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Blur_PreventsDamageThisTurnAndExpiresBeforeTheOpponentsTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_101t");
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.PlayFromHand(game, "BT_752");
			Assert.Equal(mana, game.Player1.RemainingMana);
			Hero hero = game.Player1.Hero;

			Assert.True(hero.IsImmune);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", hero);
			Assert.Equal(0, hero.Damage);
			CardPlayTestHelper.EndTurn(game);

			Assert.False(hero.IsImmune);
			CardPlayTestHelper.Attack(game, attacker, hero);
			Assert.Equal(1, hero.Damage);
		}
	}
}
