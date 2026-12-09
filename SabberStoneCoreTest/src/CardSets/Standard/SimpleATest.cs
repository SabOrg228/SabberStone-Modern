// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// family 1 (part A): simple compositions of the BE set. Every effect goes through the public path:
	/// Options() -> PLAY_CARD / attack -> Game.Process, assertions on the resulting state.
	/// </summary>
	public class SimpleATest
	{
		private const string Senjin = "CS2_179";     // 3/5 Taunt
		private const string Naturalize = "EX1_161";

		private static Minion[] Row(Controller c) => c.BoardZone.OfType<Minion>().ToArray();

		private static Game New(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) => BoardAndWeaponFixture.NewGame(p1, p2);

		// ---------------- BE_207 Unstable Prototype ----------------

		[Fact]
		public void UnstablePrototype_Deathrattle_BuffsMinionsInHandAndRebornsAgain()
		{
			Game game = New();
			Minion prototype = FixtureGameBuilder.PlayMinion(game, "BE_207");
			var yeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.Kill(game, prototype);

			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(6, yeti.Health);
			Assert.Equal(4, spell.Cost);
			Minion reborn = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BE_207", reborn.Card.Id);
			Assert.Equal(1, reborn.Health);

			FixtureGameBuilder.Kill(game, reborn);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- BE_228 Servant of Zuramat ----------------

		[Fact]
		public void ServantOfZuramat_Battlecry_SilencesTheTargetMinion()
		{
			Game game = New();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Senjin);
			Assert.True(enemy.HasTaunt);
			var servant = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_228", enemy);
			Assert.False(enemy.HasTaunt);
			Assert.True(enemy.IsSilenced);
			Assert.Equal(1, servant.AttackDamage);
			Assert.Equal(2, servant.Health);
		}

		[Fact]
		public void ServantOfZuramat_CanTargetFriendlyMinionsAndPlaysWithoutTargets()
		{
			Game game = New();
			Minion friend = CardPlayTestHelper.Board(game.Player1, Senjin);
			IPlayable servant = CardPlayTestHelper.Hand(game, "BE_228");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, servant, friend));
			Game empty = New();
			Minion alone = FixtureGameBuilder.PlayMinion(empty, "BE_228");
			Assert.Same(alone, Assert.Single(empty.Player1.BoardZone));
		}

		// ---------------- BE_572 Tol'vir Vanguard ----------------

		[Fact]
		public void TolvirVanguard_GainsThreeArmorOnBattlecryAndOnDeathrattle()
		{
			Game game = New(CardClass.WARRIOR);
			Minion vanguard = FixtureGameBuilder.PlayMinion(game, "BE_572");
			Assert.Equal(3, game.Player1.Hero.Armor);
			Assert.True(vanguard.HasTaunt);
			Assert.Equal(1, vanguard.AttackDamage);
			Assert.Equal(4, vanguard.Health);
			FixtureGameBuilder.Kill(game, vanguard);
			Assert.Equal(6, game.Player1.Hero.Armor);
		}

		// ---------------- BE_153 Sun's Reckoning / BE_153t Final Reckoning ----------------

		[Fact]
		public void SunsReckoning_DamagesEnemyMinionsAndShufflesFinalReckoningIntoTheDeck()
		{
			Game game = New(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_153");
			Assert.Equal(1, enemyA.Damage);
			Assert.Equal(1, enemyB.Damage);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "BE_153t"));
		}

		[Fact]
		public void FinalReckoning_LifestealsThreeDamageToEachEnemyMinion()
		{
			Game game = New(CardClass.PALADIN);
			Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			game.Player1.Hero.Damage = 20;
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_153t");
			Assert.Equal(2, spell.Cost);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(3, enemyA.Damage);
			Assert.Equal(3, enemyB.Damage);
			Assert.Equal(30 - 20 + 6, game.Player1.Hero.Health);
		}

		// ---------------- BE_183 Halls of Origination ----------------

		[Fact]
		public void HallsOfOrigination_DealsEightSplitAmongEnemiesLifestealsAndSummonsAnEightCostMinion()
		{
			Game game = New(CardClass.PALADIN);
			game.Player1.Hero.Damage = 20;
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_183");
			Assert.Equal(8, spell.Cost);
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(22, game.Player2.Hero.Health);
			Assert.Equal(30 - 20 + 8, game.Player1.Hero.Health);
            RandomCostSummonAssertions.AssertRandomCostMinions(
                game.Player1.BoardZone.ToArray(), expectedCount: 1, cost: 8, "Halls of Origination");
		}

		[Fact]
		public void HallsOfOrigination_SplitsEightDamageAcrossEnemyMinionsAndHero()
		{
			Game game = New(CardClass.PALADIN);
			Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemyA.Health = 40;
			enemyB.Health = 40;
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_183");
			int dealt = enemyA.Damage + enemyB.Damage + (30 - game.Player2.Hero.Health);
			Assert.Equal(8, dealt);
			Assert.Equal(0, friend.Damage);
			Assert.True(enemyA.Damage + enemyB.Damage > 0);
		}

		[Fact]
		public void HallsOfOrigination_DealsDamageBeforeSummoning()
		{
			Game game = New(CardClass.PALADIN);
			var events = new List<string>();
			game.TriggerManager.DamageTrigger += sender => events.Add("damage");
			game.TriggerManager.SummonTrigger += sender => events.Add("summon");

			CardPlayTestHelper.PlayFromHand(game, "BE_183");

			int damage = events.IndexOf("damage");
			int summon = events.IndexOf("summon");
			Assert.True(damage >= 0, "the spell must deal damage");
			Assert.True(summon >= 0, "the spell must summon an 8-Cost minion");
			Assert.True(damage < summon, string.Join(",", events));
		}

		// ---------------- BE_749 Xel'noth Behemoth ----------------

		[Fact]
		public void XelnothBehemoth_Deathrattle_SummonsTwoOneCostMinionsAndGivesMinionsThreeAttack()
		{
			// The two 1-Cost minions are random; the seed picks a roll without a Murloc next to Grimscale Oracle
			// (the Oracle's own +1 Attack to Murlocs would move the expected value).
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST, 251954);
			Minion behemoth = CardPlayTestHelper.Board(game.Player1, "BE_749");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, behemoth);

			Minion[] row = Row(game.Player1);
			Assert.Equal(3, row.Length);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			foreach (Minion summoned in row.Where(m => m != yeti))
			{
				Assert.Equal(1, summoned.Card.Cost);
				Assert.Equal(summoned.Card.ATK + 3, summoned.AttackDamage);
			}
		}

		// ---------------- BE_994 Stone Trogg ----------------

		[Fact]
		public void StoneTrogg_Battlecry_KillsAWeakTargetWithoutGrowing()
		{
			Game game = New();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion trogg = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_994", enemy);
			Assert.True(enemy.Zone is GraveyardZone);
			Assert.Equal(8, trogg.Health);
			Assert.False(trogg.HasTaunt);
		}

		[Fact]
		public void StoneTrogg_Battlecry_GainsSixHealthAndTauntIfTheTargetSurvives()
		{
			Game game = New();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Health = 12;
			Minion trogg = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_994", enemy);
			Assert.Equal(6, enemy.Damage);
			Assert.Equal(14, trogg.Health);
			Assert.Equal(8, trogg.AttackDamage);
			Assert.True(trogg.HasTaunt);
		}

		// ---------------- BE_842 Unnatural Cold ----------------

		[Fact]
		public void UnnaturalCold_FreezesAnEnemyGainsArmorAndDraws()
		{
			Game game = New(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_842");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, friend));
			CardPlayTestHelper.Play(game, spell, enemy);
			Assert.True(enemy.IsFrozen);
			Assert.Equal(3, game.Player1.Hero.Armor);
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Croc, drawn.Card.Id);
		}

		[Fact]
		public void UnnaturalCold_CanFreezeTheEnemyHero()
		{
			Game game = New(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_842");
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);
			Assert.True(game.Player2.Hero.IsFrozen);
			Assert.Equal(3, game.Player1.Hero.Armor);
		}

		// ---------------- BE_600 Animator of Iron ----------------

		[Fact]
		public void AnimatorOfIron_DrawsAfterYouGainArmor()
		{
			Game game = New(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_600");
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void AnimatorOfIron_DrawsFromBattlecryArmorToo()
		{
			Game game = New(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_600");
			FixtureGameBuilder.PlayMinion(game, "BE_572");
			Assert.Equal(3, game.Player1.Hero.Armor);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- BE_142 March to War ----------------

		[Theory]
		[InlineData(10, 10)]
		[InlineData(5, 5)]
		public void MarchToWar_CostsAllRemainingManaAndSummonsASoldierWithThatManyStats(int mana, int stats)
		{
			Game game = New(CardClass.PALADIN);
			game.Player1.BaseMana = mana;
			IPlayable march = CardPlayTestHelper.Hand(game, "BE_142");
			Assert.Equal(mana, march.Cost);
			CardPlayTestHelper.Play(game, march);
			Assert.Equal(0, game.Player1.RemainingMana);
			Minion soldier = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BE_142t", soldier.Card.Id);
			Assert.Equal(stats, soldier.AttackDamage);
			Assert.Equal(stats, soldier.Health);
			Assert.True(soldier.HasDivineShield);
		}

		[Fact]
		public void MarchToWar_UsesManaBeforePaymentForStatsWhenDiscounted()
		{
			Game game = New(CardClass.PALADIN);
			IPlayable march = CardPlayTestHelper.Hand(game, "BE_142");
			Assert.Equal(10, march.Cost);
			Generic.AddEnchantmentBlock(game, Cards.FromId("BE_555e"), march, march, 2); // a real two-mana discount
			Assert.Equal(8, march.Cost);

			CardPlayTestHelper.Play(game, march);

			Assert.Equal(2, game.Player1.RemainingMana);
			Minion soldier = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(10, soldier.AttackDamage);
			Assert.Equal(10, soldier.Health);
			Assert.True(soldier.HasDivineShield);
		}

		// ---------------- BE_193 Bloatray ----------------

		[Fact]
		public void Bloatray_IsPoisonous()
		{
			Game game = New();
			Minion ray = FixtureGameBuilder.PlayMinion(game, "BE_193");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Assert.Equal(1, ray.AttackDamage);
			Assert.Equal(2, ray.Health);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, ray, enemy);
			Assert.True(enemy.Zone is GraveyardZone);
		}

		// ---------------- BE_208 Titan Sized ----------------

		[Fact]
		public void TitanSized_DrawsAMinionAndBuffsBeastsInHand()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Croc);
			var raptor = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Raptor);
			var yeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_208");
			var croc = (Minion)Assert.Single(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Croc);
			Assert.Equal(5, raptor.AttackDamage);
			Assert.Equal(4, raptor.Health);
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(5, croc.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, BoardAndWeaponFixture.Fireball));
		}

		// ---------------- BE_854 Aetherial Kindling ----------------

		[Fact]
		public void AetherialKindling_DealsThreeAndSummonsAThreeCostMinion()
		{
			Game game = New(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_854", enemy);
			Assert.Equal(3, enemy.Damage);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(3, summoned.Card.Cost);
			Assert.Equal(CardType.MINION, summoned.Card.Type);
		}

		[Fact]
		public void AetherialKindling_CanHitAHero()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "BE_854", game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		// ---------------- BE_855 Primordial Bear ----------------

		[Fact]
		public void PrimordialBear_GivesTheHeroItsAttackThisTurn()
		{
			Game game = New(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "BE_855");
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void PrimordialBear_UsesItsCurrentAttack()
		{
			Game game = New(CardClass.DRUID);
			IPlayable bear = CardPlayTestHelper.Hand(game, "BE_855");
			((Minion)bear).AttackDamage = 5;
			CardPlayTestHelper.Play(game, bear);
			Assert.Equal(5, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void PrimordialBear_CloneKeepsTheHeroAttackAndExpiresTheSameWay()
		{
			Game game = New(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "BE_855");
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(2, clone.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PassRound(clone);
			Assert.Equal(0, clone.Player1.Hero.AttackDamage);
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
		}

		// ---------------- BE_856 Freya, Emerald Architect ----------------

		[Fact]
		public void Freya_DoublesTheStatsOfBeastsInHandAndDeck()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Yeti);
			var croc = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			var yeti = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_856");
			Assert.Equal(4, croc.AttackDamage);
			Assert.Equal(6, croc.Health);
			Assert.Equal(4, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
			var raptor = (Minion)game.Player1.DeckZone.First(p => p.Card.Id == BoardAndWeaponFixture.Raptor);
			Assert.Equal(6, raptor.AttackDamage);
			Assert.Equal(4, raptor.Health);
			var deckYeti = (Minion)game.Player1.DeckZone.First(p => p.Card.Id == BoardAndWeaponFixture.Yeti);
			Assert.Equal(4, deckYeti.AttackDamage);
		}

		// ---------------- BE_859 Foraging Slyvern ----------------

		[Fact]
		public void ForagingSlyvern_Deathrattle_DrawsCardsEqualToItsAttack()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion slyvern = FixtureGameBuilder.PlayMinion(game, "BE_859");
			FixtureGameBuilder.Kill(game, slyvern);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(4, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void ForagingSlyvern_Deathrattle_UsesTheBuffedAttack()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion slyvern = FixtureGameBuilder.PlayMinion(game, "BE_859");
			IPlayable mark = CardPlayTestHelper.Hand(game, "CS2_009");
			CardPlayTestHelper.Play(game, mark, slyvern);
			Assert.Equal(4, slyvern.AttackDamage);
			FixtureGameBuilder.Kill(game, slyvern);
			Assert.Equal(4, game.Player1.HandZone.Count);
		}

		// ---------------- BE_733 Titanic Thrasher ----------------

		[Theory]
		[InlineData(0, 8)]
		[InlineData(3, 5)]
		[InlineData(7, 1)]
		public void TitanicThrasher_CostsOneLessForEachEnemyMinion(int enemies, int cost)
		{
			Game game = New();
			for (int i = 0; i < enemies; i++)
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable thrasher = CardPlayTestHelper.Hand(game, "BE_733");
			Assert.Equal(cost, thrasher.Cost);
			var minion = (Minion)thrasher;
			Assert.True(minion.IsRush);
			Assert.True(minion.HasWindfury);
		}

		[Fact]
		public void TitanicThrasher_DoesNotCountAnEnemyLocation()
		{
			Game game = New();
			CardPlayTestHelper.Board(game.Player2, "NX2_036");
			IPlayable thrasher = CardPlayTestHelper.Hand(game, "BE_733");

			Assert.Equal(8, thrasher.Cost);
		}

		// ---------------- BE_998 Seeker of Prey ----------------

		[Fact]
		public void SeekerOfPrey_AfterTakingDamageDestroysARandomEnemyMinion()
		{
			Game game = New();
			Minion seeker = CardPlayTestHelper.Board(game.Player1, "BE_998");
			CardPlayTestHelper.EndTurn(game);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion bystander = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.Attack(game, attacker, seeker);
			Assert.Equal(4, seeker.Damage);
			Assert.Single(game.Player2.BoardZone);
		}

		[Fact]
		public void SeekerOfPrey_CannotBeTargetedBySpells()
		{
			Game game = New();
			Minion seeker = CardPlayTestHelper.Board(game.Player2, "BE_998");
			IPlayable bolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Assert.Null(CardPlayTestHelper.PlayOption(game, bolt, seeker));
		}

		// ---------------- BE_999 Power Tiger ----------------

		[Fact]
		public void PowerTiger_AttacksAtTheStartOfEveryPlayersTurn()
		{
			Game game = New();
			CardPlayTestHelper.Board(game.Player1, "BE_999");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(24, game.Player2.Hero.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(18, game.Player2.Hero.Health);
		}

		[Fact]
		public void PowerTiger_AttacksARandomEnemyIncludingTheHero()
		{
			int heroHits = 0, minionHits = 0;
			for (int seed = 1; seed <= 24; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				CardPlayTestHelper.Board(game.Player1, "BE_999");
				Minion victim = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
				CardPlayTestHelper.EndTurn(game);
				bool heroHit = game.Player2.Hero.Health == 24;
				bool minionHit = victim.Damage == 6 || victim.Zone is GraveyardZone;
				Assert.True(heroHit ^ minionHit, $"seed {seed}");
				if (heroHit) heroHits++; else minionHits++;
			}
			Assert.True(heroHits > 0);
			Assert.True(minionHits > 0);
		}

		// ---------------- BE_701 OC91 Chariot ----------------

		[Fact]
		public void Chariot_DrawsAfterYouPlayAMinionButNotForItselfOrSpells()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_701");
			Assert.Empty(game.Player1.HandZone);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Croc);
			Assert.Single(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- BE_008 Mogu Warmaster ----------------

		[Fact]
		public void MoguWarmaster_AfterANeutralCardYourNextSpellCostsOneLess()
		{
			Game game = New();
			FixtureGameBuilder.PlayMinion(game, "BE_008");
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			Assert.Equal(4, fireball.Cost);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(3, fireball.Cost);
			IPlayable second = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(4, second.Cost);
		}

		[Fact]
		public void MoguWarmaster_ClassCardsDoNotTriggerAndTheDiscountEndsWithTheTurn()
		{
			Game game = New();
			FixtureGameBuilder.PlayMinion(game, "BE_008");
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.Equal(4, fireball.Cost);
			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
			Assert.Equal(3, fireball.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, fireball.Cost);
		}

		[Fact]
		public void MoguWarmaster_CloneKeepsItsIndependentTrigger()
		{
			Game game = New();
			FixtureGameBuilder.PlayMinion(game, "BE_008");
			IPlayable originalSpell = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable cloneSpell = clone.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Fireball);

			FixtureGameBuilder.PlayMinion(clone, BoardAndWeaponFixture.Yeti);

			Assert.Equal(3, cloneSpell.Cost);
			Assert.Equal(4, originalSpell.Cost);
		}

		// ---------------- BE_801 Efflorescence ----------------

		private const string Innervate = "EX1_169"; // Nature spell, Gain 1 temporary Mana Crystal

		[Fact]
		public void Efflorescence_DrawsADifferentSpellAndANatureSpellCastsTwice()
		{
			Game game = New(CardClass.DRUID);
			game.Player1.BaseMana = 4;
			CardPlayTestHelper.Deck(game.Player1, Innervate, "BE_801");
			Assert.Equal(4, Cards.FromId(Innervate)[GameTag.SPELL_SCHOOL]);
			CardPlayTestHelper.PlayFromHand(game, "BE_801");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(Innervate, drawn.Card.Id);
			Assert.Equal(2, game.Player1.RemainingMana);
			CardPlayTestHelper.Play(game, drawn);
			Assert.Equal(2 + 1 + 1, game.Player1.RemainingMana);
		}

		[Fact]
		public void Efflorescence_ANonNatureSpellCastsOnce()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "BE_801");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Fireball, drawn.Card.Id);
			CardPlayTestHelper.Play(game, drawn, game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void Efflorescence_DrawsADifferentSpellOnlyAndKeepsTheDoubleCastForLater()
		{
			Game game = New(CardClass.DRUID);
			game.Player1.BaseMana = 4;
			CardPlayTestHelper.Deck(game.Player1, Innervate, "BE_801", BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_801");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal(Innervate, drawn.Card.Id);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, BoardAndWeaponFixture.Yeti) + CardPlayTestHelper.Count(game.Player1.DeckZone, "BE_801"));
			CardPlayTestHelper.PassRound(game);
			game.Player1.BaseMana = 4;
			int before = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, drawn);
			Assert.Equal(before + 2, game.Player1.RemainingMana);
		}

		// ---------------- BE_802 Deathblossom ----------------

		[Fact]
		public void Deathblossom_GivesTwoPlantsThatLeaveABugWhenTheyDie()
		{
			Game game = New(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "BE_802");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "BE_802t"));
			IPlayable plant = game.Player1.HandZone.First(p => p.Card.Id == "BE_802t");
			Assert.Equal(2, plant.Cost);
			CardPlayTestHelper.Play(game, plant);
			Minion plantMinion = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, plantMinion.AttackDamage);
			Assert.Equal(1, plantMinion.Health);
			FixtureGameBuilder.Kill(game, plantMinion);
			Minion bug = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BE_002", bug.Card.Id);
			Assert.Equal(5, bug.AttackDamage);
			Assert.Equal(5, bug.Health);
			Assert.True(bug.HasTaunt);
		}

		// ---------------- BE_541 Agent of N'Zoth ----------------

		[Fact]
		public void AgentOfNZoth_Deathrattle_CopiesADifferentDeathrattleMinionFromHand()
		{
			Game game = New(CardClass.ROGUE);
			Minion agent = FixtureGameBuilder.PlayMinion(game, "BE_541");
			CardPlayTestHelper.Hand(game, "BE_207");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, "BE_541");
			FixtureGameBuilder.Kill(game, agent);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "BE_207"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "BE_541"));
			Assert.Equal(4, game.Player1.HandZone.Count);
		}

		[Fact]
		public void AgentOfNZoth_Deathrattle_WithoutOtherDeathrattleMinionsGetsNothing()
		{
			Game game = New(CardClass.ROGUE);
			Minion agent = FixtureGameBuilder.PlayMinion(game, "BE_541");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, "BE_541");
			FixtureGameBuilder.Kill(game, agent);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- BE_900 Mechacycle ----------------

		[Fact]
		public void Mechacycle_Deathrattle_SummonsFourManaWorthOfRandomMechs()
		{
			Game game = New(CardClass.HUNTER);
			Minion cycle = CardPlayTestHelper.Board(game.Player1, "BE_900");
			Assert.True(cycle.HasTaunt);
			FixtureGameBuilder.Kill(game, cycle);
			Minion[] row = Row(game.Player1);
			Assert.NotEmpty(row);
			Assert.All(row, m => Assert.True(m.IsRace(Race.MECHANICAL)));
			int cost = row.Sum(m => m.Card.Cost);
			Assert.True(cost == 4 || row.Length == 7, $"cost {cost}, minions {row.Length}");
			Assert.True(cost <= 4 || row.Length == 7);
		}

		// ---------------- BE_552 Flamespitter + BE_553t Overdrive ----------------

		[Fact]
		public void Flamespitter_AfterYourHeroAttacksGetsAnOverdrive()
		{
			Game game = New(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "BE_552");
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "BE_553t"));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "BE_553t"));
		}

		[Fact]
		public void Overdrive_GivesAFriendlyMechPlusTwoAttackAndRushAndItDiesAtTheEndOfTurn()
		{
			Game game = New(CardClass.HUNTER);
			Minion mech = CardPlayTestHelper.Board(game.Player1, "BE_207");
			Minion beast = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			IPlayable overdrive = CardPlayTestHelper.Hand(game, "BE_553t");
			Assert.Null(CardPlayTestHelper.PlayOption(game, overdrive, beast));
			CardPlayTestHelper.Play(game, overdrive, mech);
			Assert.Equal(2, mech.AttackDamage);
			Assert.True(mech.IsRush);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(mech.Zone is GraveyardZone);
		}

		// ---------------- BE_554 Bombardment ----------------

		[Fact]
		public void Bombardment_WithoutAMechDestroysOneEnemyMinionAndHitsTheHeroOnce()
		{
			Game game = New(CardClass.HUNTER);
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_554");
			Assert.Equal(2, game.Player2.BoardZone.Count);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void Bombardment_WithAMechDoesItAgain()
		{
			Game game = New(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "BE_207");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_554");
			Assert.Single(game.Player2.BoardZone);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		// ---------------- BE_550 Tank Regiment ----------------

		[Fact]
		public void TankRegiment_SummonsTwoCopiesAndItsDeathrattleHitsARandomEnemy()
		{
			Game game = New(CardClass.HUNTER);
			Minion tank = FixtureGameBuilder.PlayMinion(game, "BE_550");
			Minion[] row = Row(game.Player1);
			Assert.Equal(3, row.Length);
			Assert.All(row, m => Assert.Equal("BE_550", m.Card.Id));
			Assert.Equal(30, game.Player2.Hero.Health);
			FixtureGameBuilder.Kill(game, tank);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(2, Row(game.Player1).Length);
		}

		// ---------------- BE_730 Clockwork Boars ----------------

		[Fact]
		public void ClockworkBoars_SummonsTwoChargeMechBeasts()
		{
			Game game = New(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "BE_730");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("BE_730t", m.Card.Id);
				Assert.Equal(1, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.HasCharge);
				Assert.True(m.IsRace(Race.MECHANICAL));
				Assert.True(m.IsRace(Race.BEAST));
			});
		}

		// ---------------- BE_873 Sigil of Hatching ----------------

		[Fact]
		public void SigilOfHatching_SummonsThreeShredclawsAtTheStartOfYourNextTurn()
		{
			Game game = New(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "BE_873");
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("BE_873t", m.Card.Id);
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.IsRush);
			});
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void SigilOfHatching_CloneKeepsThePendingStartOfTurnTrigger()
		{
			Game game = New(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "BE_873");
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PassRound(clone);

			Assert.Equal(3, clone.Player1.BoardZone.Count);
			Assert.All(clone.Player1.BoardZone, m => Assert.Equal("BE_873t", m.Card.Id));
			Assert.Empty(game.Player1.BoardZone);
		}
	}
}
