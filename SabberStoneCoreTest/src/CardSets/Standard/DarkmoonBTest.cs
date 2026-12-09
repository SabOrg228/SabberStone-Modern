// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class DarkmoonBTest
	{
		[Fact]
		public void Ilgynoth_LifestealAttackDamagesTheEnemyHeroInsteadOfHealing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			game.Player1.Hero.Damage = 8;
			Minion ilgynoth = CardPlayTestHelper.Board(game.Player1, "DMF_230");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Attack(game, ilgynoth, enemy);

			Assert.Equal(8, game.Player1.Hero.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
			Assert.Equal(2, enemy.Damage);
		}

		[Fact]
		public void Ilgynoth_LifestealSpellRedirectsLethalDamageOnce()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			game.Player1.Hero.Damage = 8;
			CardPlayTestHelper.Board(game.Player1, "DMF_230");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_101t");

			CardPlayTestHelper.PlayFromHand(game, "ICC_055", enemy);

			Assert.Contains(enemy, game.Player2.GraveyardZone);
			Assert.Equal(8, game.Player1.Hero.Damage);
			Assert.Equal(3, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Ilgynoth_DoesNotRepeatLifestealWhenBolfInterceptsItsDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion bolf = CardPlayTestHelper.Board(game.Player2, "AT_124");
			Minion ilgynoth = FixtureGameBuilder.PlayMinion(game, "DMF_230");
			CardPlayTestHelper.PlayFromHand(game, "WORK_009", ilgynoth);
			Assert.True(ilgynoth.HasLifeSteal);

			CardPlayTestHelper.PlayFromHand(game, "BT_801", bolf);

			Assert.Equal(6, bolf.Damage);
			Assert.Equal(3, bolf.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void Ilgynoth_DoesNotRedirectLifestealWhenSilenced()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			game.Player1.Hero.Damage = 8;
			Minion ilgynoth = CardPlayTestHelper.Board(game.Player1, "DMF_230");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", ilgynoth);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "ICC_055", enemy);

			Assert.Equal(5, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			Assert.Equal(3, enemy.Damage);
		}

		[Fact]
		public void Ilgynoth_DoesNotRedirectAnOpponentsLifesteal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			game.Player1.Hero.Damage = 8;
			CardPlayTestHelper.Board(game.Player2, "DMF_230");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "ICC_055", enemy);

			Assert.Equal(5, game.Player1.Hero.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			Assert.Equal(3, enemy.Damage);
		}

		[Fact]
		public void BalloonMerchant_BuffsOnlySilverHandRecruits()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion recruit = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "DMF_235");

			Assert.Equal((2, 1, true), (recruit.AttackDamage, recruit.Health, recruit.HasDivineShield));
			Assert.Equal((4, 5, false), (yeti.AttackDamage, yeti.Health, yeti.HasDivineShield));
		}

		[Fact]
		public void CarnivalBarker_BuffsSummonedOneHealthMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "DMF_237");

			CardPlayTestHelper.UseHeroPower(game);

			Minion recruit = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_101t");
			Assert.Equal((2, 3), (recruit.AttackDamage, recruit.Health));
		}

		[Fact]
		public void GrandEmpressShekzara_DrawsEveryCopyOfTheDiscoveredDeckCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_182", "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "DMF_516");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.Equal(3, choices.Select(card => card.Id).Distinct().Count());
			Assert.Contains(choices, card => card.Id == "CS2_120");
			int yetiChoice = System.Array.FindIndex(choices, card => card.Id == "CS2_120");

			CardPlayTestHelper.Pick(game, yetiChoice);

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_120"));
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.DoesNotContain(game.Player1.DeckZone, card => card.Card.Id == "CS2_120");
		}

		[Fact]
		public void ParadeLeader_GivesSummonedRushMinionsTwoAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "DMF_520");

			CardPlayTestHelper.PlayFromHand(game, "BT_036");

			Minion[] illidari = game.Player1.BoardZone.Where(minion => minion.Card.Id == "BT_036t").ToArray();
			Assert.Equal(3, illidari.Length);
			Assert.All(illidari, minion => Assert.Equal((3, 1, true),
				(minion.AttackDamage, minion.Health, minion.IsRush)));
		}

		[Fact]
		public void ParadeLeader_SeesRushGainedFromTheSummonedMinionsBattlecry()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(game, "DMF_520");
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Minion felfin = FixtureGameBuilder.PlayMinion(game, "BT_496");

			Assert.Equal((6, 2, true), (felfin.AttackDamage, felfin.Health, felfin.IsRush));
		}

		[Fact]
		public void RingmastersBaton_BuffsOneMechDragonAndPirateAfterHeroAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable mech = CardPlayTestHelper.Hand(game, "GVG_006");
			IPlayable dragon = CardPlayTestHelper.Hand(game, "EX1_284");
			IPlayable pirate = CardPlayTestHelper.Hand(game, "CS2_146");
			IPlayable murloc = CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "DMF_524");
			Weapon baton = game.Player1.Hero.Weapon;
			baton.Durability = 1;

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal((5, 5), (((Minion)mech).AttackDamage, ((Minion)mech).Health));
			Assert.Equal((5, 6), (((Minion)dragon).AttackDamage, ((Minion)dragon).Health));
			Assert.Equal((3, 2), (((Minion)pirate).AttackDamage, ((Minion)pirate).Health));
			Assert.Equal((2, 1), (((Minion)murloc).AttackDamage, ((Minion)murloc).Health));
		}

		[Fact]
		public void RingmasterWhatley_DrawsAMechDragonAndPirateFromTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "GVG_006", "EX1_284", "CS2_146");

			FixtureGameBuilder.PlayMinion(game, "DMF_525");

			Assert.Equal(new[] { "CS2_146", "EX1_284", "GVG_006" },
				game.Player1.HandZone.Select(card => card.Card.Id).OrderBy(id => id).ToArray());
			Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void RingmasterWhatley_DrawsAvailableRacesWhenTheDeckHasNoMech()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "EX1_284", "CS2_146");

			FixtureGameBuilder.PlayMinion(game, "DMF_525");

			Assert.Equal(new[] { "CS2_146", "EX1_284" },
				game.Player1.HandZone.Select(card => card.Card.Id).OrderBy(id => id).ToArray());
			Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Fact]
		public void EtcGodOfMetal_DamagesEnemyHeroAfterAFriendlyRushMinionAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "DMF_529");
			Minion regular = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion rush = CardPlayTestHelper.Board(game.Player1, "BT_036t");
			Minion firstTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion secondTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.Attack(game, regular, firstTarget);
			Assert.Equal(0, game.Player2.Hero.Damage);
			CardPlayTestHelper.Attack(game, rush, secondTarget);

			Assert.Equal(2, game.Player2.Hero.Damage);
			Assert.Equal(4, firstTarget.Damage);
			Assert.Equal(1, secondTarget.Damage);
		}

		[Fact]
		public void StageHand_BuffsTheOnlyMinionInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_120");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");

			CardPlayTestHelper.PlayFromHand(game, "DMF_531");

			Assert.Equal((3, 4), (((Minion)minion).AttackDamage, ((Minion)minion).Health));
			Assert.Equal(3, spell.Cost);
		}

		[Fact]
		public void DeckOfChaos_SwapsCostAndAttackOfEachMinionInTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "EX1_284", "CS2_146");
			IPlayable dragon = deck[0];
			IPlayable pirate = deck[1];

			CardPlayTestHelper.PlayFromHand(game, "DMF_534");

			Assert.Equal((4, 5), (dragon.Cost, ((Minion)dragon).AttackDamage));
			Assert.Equal((2, 1), (pirate.Cost, ((Minion)pirate).AttackDamage));
		}

		[Fact]
		public void Stormstrike_DamagesAMinionAndGivesTheHeroThreeAttackThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "DMF_702", enemy);

			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void CagematchCustodian_DrawsAWeaponFromTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_106", "CS2_182");

			FixtureGameBuilder.PlayMinion(game, "DMF_704");

			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS2_106", drawn.Card.Id);
			Assert.Equal(CardType.WEAPON, drawn.Card.Type);
			Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		[Theory]
		[InlineData(false, 1)]
		[InlineData(true, 2)]
		public void DeathmatchPavilion_SummonsAnExtraDuelistAfterAHeroAttack(bool attacked, int count)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			if (attacked)
			{
				CardPlayTestHelper.PlayFromHand(game, "CS2_106");
				CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			}

			CardPlayTestHelper.PlayFromHand(game, "DMF_706");

			Minion[] duelists = game.Player1.BoardZone.Where(minion => minion.Card.Id == "DMF_706t").ToArray();
			Assert.Equal(count, duelists.Length);
			Assert.All(duelists, minion => Assert.Equal((3, 2), (minion.AttackDamage, minion.Health)));
		}

		[Fact]
		public void Magicfin_AddsALegendaryAfterAFriendlyMurlocDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "DMF_707");
			Minion murloc = CardPlayTestHelper.Board(game.Player1, "CS2_168");

			FixtureGameBuilder.Kill(game, murloc);

			IPlayable generated = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, generated.Card.Type);
			Assert.Equal(Rarity.LEGENDARY, generated.Card.Rarity);
		}

		[Fact]
		public void KiriChosenOfElune_AddsSolarAndLunarEclipse()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);

			FixtureGameBuilder.PlayMinion(game, "DMF_733");

			Assert.Equal(new[] { "DMF_057", "DMF_058" },
				game.Player1.HandZone.Select(card => card.Card.Id).OrderBy(id => id).ToArray());
		}
	}
}
