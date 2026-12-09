// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class WealthRedistributorTest
	{
		[Fact]
		public void WealthRedistributor_SwapsTheHighestAndLowestAttackMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			Minion lowest = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			lowest.AttackDamage = 1;
			Minion highest = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			highest.AttackDamage = 7;

			CardPlayTestHelper.PlayFromHand(game, "DED_500");

			Assert.Equal(7, lowest.AttackDamage);
			Assert.Equal(1, highest.AttackDamage);
		}

		[Fact]
		public void NeedForGreed_DrawsThreeCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029");

			CardPlayTestHelper.PlayFromHand(game, "DED_506");

			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card => Assert.Equal(CardType.SPELL, card.Card.Type));
			Assert.All(game.Player1.HandZone, card => Assert.Equal(card.Card.Cost, card.Cost));
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void NeedForGreed_DrawnThisTurnCostsThreeUntilTurnEnds()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "DED_506");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			IPlayable need = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "DED_506");
			Assert.Equal(3, need.Cost);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(5, need.Cost);
		}

		[Fact]
		public void Suckerhook_TransformsTheWeaponIntoOneCostingOneMoreAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			Weapon original = (Weapon)Entity.FromCard(game.Player1, Cards.FromId("CS2_106"));
			game.Player1.Hero.AddWeapon(original);
			int originalCost = original.Card.Cost;

			CardPlayTestHelper.PlayFromHand(game, "DED_511");
			CardPlayTestHelper.EndTurn(game);

			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.NotEqual("CS2_106", game.Player1.Hero.Weapon.Card.Id);
			Assert.Equal(originalCost + 1, game.Player1.Hero.Weapon.Card.Cost);
		}

		[Fact]
		public void DeepwaterEvoker_DrawsASpellAndGainsItsCostAsArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "DED_516");

			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_029");
			Assert.Single(game.Player1.DeckZone, card => card.Card.Id == "CS2_182");
		}

		[Fact]
		public void ArcaneOverflow_SummonsAnExcessDamageRemnant()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			target.Health = 3;

			CardPlayTestHelper.PlayFromHand(game, "DED_517", target);

			Assert.DoesNotContain(target, game.Player2.BoardZone);
			Minion remnant = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "DED_517t");
			Assert.Equal(5, remnant.AttackDamage);
			Assert.Equal(5, remnant.Health);
		}

		[Fact]
        public void ArcaneOverflow_AppliesSpellPowerAndSplitsBeforeDivineShield()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			game.Player1.Hero[GameTag.SPELLPOWER] = 3;
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			target.Health = 20;

			CardPlayTestHelper.PlayFromHand(game, "DED_517", target);

			Assert.Equal(11, target.Damage);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "DED_517t");

			Game prevented = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion shielded = CardPlayTestHelper.Board(prevented.Player2, "CS2_168");
			shielded.HasDivineShield = true;

			CardPlayTestHelper.PlayFromHand(prevented, "DED_517", shielded);

			Assert.Equal(0, shielded.Damage);
			Minion remnant = Assert.Single(prevented.Player1.BoardZone, minion => minion.Card.Id == "DED_517t");
			Assert.Equal(8 - shielded.Health, remnant.AttackDamage);
			Assert.Equal(8 - shielded.Health, remnant.Health);
		}

		[Fact]
		public void DefiasCannoneer_DealsFourDamageAfterTheHeroAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "DED_519");
			Weapon weapon = (Weapon)Entity.FromCard(game.Player1, Cards.FromId("CS2_106"));
			game.Player1.Hero.AddWeapon(weapon);
			int attack = weapon.AttackDamage;
			int damageBefore = game.Player2.Hero.Damage;

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Equal(attack + 4, game.Player2.Hero.Damage - damageBefore);
		}

		[Fact]
		public void CookieTheCook_DeathrattleEquipsALifestealStirringRod()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			Minion cookie = (Minion)CardPlayTestHelper.PlayFromHand(game, "DED_522");
			Assert.True(cookie.HasLifeSteal);

			FixtureGameBuilder.Kill(game, cookie);

			Weapon rod = game.Player1.Hero.Weapon;
			Assert.NotNull(rod);
			Assert.Equal("DED_522t", rod.Card.Id);
			Assert.Equal(2, rod.AttackDamage);
			Assert.Equal(3, rod.Durability);
			Assert.True(rod.HasLifeSteal);
		}

		[Fact]
		public void NeedForGreed_TradeOptionPutsTheCardBackIntoTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			IPlayable need = CardPlayTestHelper.Hand(game, "DED_506");
			PlayerTask trade = game.CurrentPlayer.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(option.Source, need));

			Assert.NotNull(trade);
			Assert.True(game.Process(trade));
			Assert.Contains(game.Player1.DeckZone, card => card.Card.Id == "DED_506");
		}

		[Fact]
		public void ElementalCompanion_SummonsOneOfTheThreeCompanions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);

			CardPlayTestHelper.PlayFromHand(game, "DEEP_002");

			Minion companion = Assert.Single(game.Player1.BoardZone);
			Assert.Contains(companion.Card.Id, new[] { "DEEP_002t", "DEEP_002t2", "DEEP_002t3" });
			switch (companion.Card.Id)
			{
				case "DEEP_002t":
					Assert.Equal(2, companion.AttackDamage);
					Assert.Equal(3, companion.Health);
					break;
				case "DEEP_002t2":
					Assert.Equal(4, companion.AttackDamage);
					Assert.Equal(2, companion.Health);
					Assert.Equal(2, companion.SpellPower);
					break;
				default:
					Assert.Equal(4, companion.AttackDamage);
					Assert.Equal(4, companion.Health);
					Assert.Equal(1, companion[GameTag.ELUSIVE]);
					break;
			}
		}

		[Fact]
		public void SirFinley_TransformsEnemyMinionsAfterTwoExcavates()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			IPlayable producer = CardPlayTestHelper.Hand(game, "WW_001");
			ExcavateMechanics.Excavate(game.Player1, producer);
			ExcavateMechanics.Excavate(game.Player1, producer);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_168");

			CardPlayTestHelper.PlayFromHand(game, "DEEP_007");

			Assert.Equal(2, game.Player2.BoardZone.Count);
			Assert.All(game.Player2.BoardZone, minion =>
			{
				Assert.Equal(1, minion.AttackDamage);
				Assert.Equal(1, minion.Health);
				Assert.True(minion.IsRace(Race.MURLOC));
			});
		}

		[Fact]
		public void ShadestoneSkulker_BorrowsWeaponStatsAndReturnsTheWeaponOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			Weapon original = (Weapon)Entity.FromCard(game.Player1, Cards.FromId("CS2_106"));
			original.AttackDamage += 2;
			game.Player1.Hero.AddWeapon(original);
			int weaponAttack = original.AttackDamage;
			int weaponDurability = original.Durability;

			Minion skulker = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_012");

			Assert.True(skulker.IsRush);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(skulker.Card.ATK + weaponAttack, skulker.AttackDamage);
			Assert.Equal(skulker.Card.Health + weaponDurability, skulker.Health);

			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneSkulker = (Minion)clone.IdEntityDic[skulker.Id];
			FixtureGameBuilder.Kill(clone, cloneSkulker);
			Weapon cloneWeapon = (Weapon)clone.IdEntityDic[original.Id];
            Assert.NotEqual(original.Id, clone.Player1.Hero.Weapon.Id);
            Assert.Equal(weaponAttack, clone.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(weaponDurability, clone.Player1.Hero.Weapon.Durability);

			FixtureGameBuilder.Kill(game, skulker);

			Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.NotSame(original, game.Player1.Hero.Weapon);
			Assert.Equal("CS2_106", game.Player1.Hero.Weapon.Card.Id);
			Assert.Equal(weaponAttack, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(weaponDurability, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void FoolsGold_AddsOneGoldenPirateAndOneGoldenElementalFromOtherClasses()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);

			CardPlayTestHelper.PlayFromHand(game, "DEEP_022");

			IPlayable[] generated = game.Player1.HandZone.ToArray();
			Assert.Equal(2, generated.Length);
			Assert.Contains(generated, card => card.Card.IsRace(Race.PIRATE));
			Assert.Contains(generated, card => card.Card.IsRace(Race.ELEMENTAL));
			Assert.All(generated, card =>
			{
				Assert.Equal(CardType.MINION, card.Card.Type);
				Assert.Equal(1, card[GameTag.PREMIUM]);
				Assert.NotEqual(CardClass.ROGUE, card.Card.Class);
			});
		}

        [Fact]
        public void ShadestoneSkulker_CopiedCarrierReturnsIndependentBuffedWeapons()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Weapon original = (Weapon)Entity.FromCard(game.Player1, Cards.FromId("CS2_106"));
            game.Player1.Hero.AddWeapon(original);
            CardPlayTestHelper.PlayFromHand(game, "EX1_409");
            int attack = original.AttackDamage;
            int durability = original.Durability;
            Minion skulker = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_012");
            Minion copied = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_564", skulker);
            FixtureGameBuilder.Kill(game, skulker);
            Weapon first = game.Player1.Hero.Weapon;
            Assert.NotNull(first);
            Assert.NotEqual(original.Id, first.Id);
            Assert.Equal(attack, first.AttackDamage);
            Assert.Equal(durability, first.Durability);
            FixtureGameBuilder.Kill(game, copied);
            Weapon second = game.Player1.Hero.Weapon;
            Assert.NotNull(second);
            Assert.NotEqual(first.Id, second.Id);
            Assert.NotEqual(original.Id, second.Id);
            Assert.Equal(attack, second.AttackDamage);
            Assert.Equal(durability, second.Durability);
        }

        [Fact]
        public void ArcaneOverflow_SplitsBeforeTargetSideDamageMultipliers()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player1, "BT_733");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            target.Health = 3;
            CardPlayTestHelper.PlayFromHand(game, "DED_517", target);
            Assert.Equal(6, target.Damage);
            Minion remnant = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "DED_517t");
            Assert.Equal(5, remnant.AttackDamage);
            Assert.Equal(5, remnant.Health);
        }

		[Fact]
		public void ChaosCreation_DamagesTheEnemySummonsASixCostMinionAndBurnsTheBottomSixCards()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182",
				"CS2_182", "CS2_182", "CS2_182", "CS2_182");
			int damageBefore = game.Player2.Hero.Damage;

			CardPlayTestHelper.PlayFromHand(game, "DEEP_031", game.Player2.Hero);

			Assert.Equal(6, game.Player2.Hero.Damage - damageBefore);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(6, summoned.Card.Cost);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void FossilizedKaleidosaur_GainsTwoBonusEffectsAndExcavates()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);

			Minion kaleidosaur = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_033");

			Assert.Equal(2, C65Bonus.Effects(kaleidosaur).Count);
			Assert.Equal(1, ExcavateMechanics.Total(game.Player1));
			Assert.Equal(1, ExcavateMechanics.Progress(game.Player1));
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void DevilsaurMask_SetsStatsToEightAndGrantsCharge()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			target.AttackDamage = 1;
			target.Health = 2;

			CardPlayTestHelper.PlayFromHand(game, "DINO_403", target);

			Assert.Equal(8, target.AttackDamage);
			Assert.Equal(8, target.Health);
			Assert.Equal(1, target[GameTag.CHARGE]);
		}

		[Fact]
		public void CostumeMerchant_ComboReducesTheRandomOtherClassMaskByTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");

			CardPlayTestHelper.PlayFromHand(game, "DINO_427");

			IPlayable mask = Assert.Single(game.Player1.HandZone);
			Assert.Contains(mask.Card.Id, new[] { "DINO_402", "DINO_403", "DINO_428", "DINO_429", "DINO_432" });
			Assert.NotEqual(CardClass.ROGUE, mask.Card.Class);
			Assert.Equal(Math.Max(0, mask.Card.Cost - 2), mask.Cost);
		}

		[Fact]
		public void BeastSpeakerTaka_GainsTheDiscoveredLegendaryBeastsStatsAndSummonsItOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion taka = (Minion)CardPlayTestHelper.PlayFromHand(game, "DINO_430");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(Rarity.LEGENDARY, card.Rarity);
				Assert.True(card.IsRace(Race.BEAST));
			});

			IPlayable picked = CardPlayTestHelper.Pick(game, 0);
			Card chosen = picked.Card;
			Assert.Equal(taka.Card.ATK + chosen.ATK, taka.AttackDamage);
			Assert.Equal(taka.Card.Health + chosen.Health, taka.Health);

			FixtureGameBuilder.Kill(game, taka);

			Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == chosen.Id);
		}

		[Fact]
        public void Luekk_IncreasesFireballDamageAndSilenceRemovesTheBonus()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion luekk = (Minion)CardPlayTestHelper.PlayFromHand(game, "DEEP_002t2");
			Assert.Equal(2, game.Player1.CurrentSpellPower);

			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_029");
			int damageBefore = game.Player2.Hero.Damage;
			CardPlayTestHelper.Play(game, first, game.Player2.Hero);
            Assert.Equal(8, game.Player2.Hero.Damage - damageBefore);

            CardPlayTestHelper.PlayFromHand(game, "EX1_332", luekk);
			CardPlayTestHelper.PassRound(game);
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_029");
			damageBefore = game.Player2.Hero.Damage;
			CardPlayTestHelper.Play(game, second, game.Player2.Hero);
            Assert.Equal(6, game.Player2.Hero.Damage - damageBefore);
		}

		[Fact]
		public void NZoth_ResurrectsOneFriendlyMinionOfEachType()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_168"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_172"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_065"));
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.PlayFromHand(game, "DMF_002");

			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_168"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_172"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_065"));
		}

        [Fact]
        public void NZoth_DifferentDeathsOfTheSameAmalgamCanFillDifferentTypes()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "GIL_681"));
            FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "GIL_681"));
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "DMF_002");
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "GIL_681"));
        }

        [Fact]
        public void BeastSpeakerTaka_ChoiceKeepsTheBeastOutOfAFullHandAndTheGraveyard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion taka = (Minion)CardPlayTestHelper.PlayFromHand(game, "DINO_430");
            for (int i = 0; i < 10; i++) CardPlayTestHelper.Hand(game, "CS2_231");
            Card chosen = CardPlayTestHelper.ChoiceCards(game)[0];
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Pick(clone);
            Minion clonedTaka = (Minion)clone.IdEntityDic[taka.Id];
            Assert.Equal(taka.Card.ATK + chosen.ATK, clonedTaka.AttackDamage);
            Assert.Equal(taka.Card.Health + chosen.Health, clonedTaka.Health);
            Assert.Equal(10, clone.Player1.HandZone.Count);
            Assert.DoesNotContain(clone.Player1.GraveyardZone, p => p.Card.Id == chosen.Id);
            Assert.NotNull(game.Player1.Choice);
            Assert.Equal(taka.Card.ATK, taka.AttackDamage);
            CardPlayTestHelper.Pick(game);
            Assert.Equal(taka.Card.ATK + chosen.ATK, taka.AttackDamage);
            Assert.Equal(10, game.Player1.HandZone.Count);
            Assert.DoesNotContain(game.Player1.GraveyardZone, p => p.Card.Id == chosen.Id);
        }
	}
}
