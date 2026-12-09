// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class ComplexCTest
	{
		[Fact]
		public void StewardOfScrolls_DiscoversASpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "SCH_245");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.Equal(CardType.SPELL, card.Type));

			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(CardType.SPELL, picked.Card.Type);
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == picked.Card.Id);
		}

		[Fact]
		public void HighlordFordragon_LostShieldBuffsAHandMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion ford = CardPlayTestHelper.Board(game.Player1, "SW_047");
			Minion squire = CardPlayTestHelper.Board(game.Player1, "EX1_008");
			Minion inHand = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);

			Assert.True(ford.HasDivineShield);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, attacker, squire);

			Assert.False(squire.HasDivineShield);
			Assert.Equal(9, inHand.AttackDamage);
			Assert.Equal(10, inHand.Health);
		}

		[Fact]
		public void HighlordFordragon_DoesNotTriggerWhenTheHeroLosesDivineShield()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "SW_047");
			CardPlayTestHelper.PlayFromHand(game, "EDR_942");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Hand(game, "CS2_182");
			var held = game.Player1.HandZone.OfType<Minion>()
				.Select(minion => (Minion: minion, Attack: minion.AttackDamage, Health: minion.Health)).ToArray();
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);

			CardPlayTestHelper.PlayFromHand(game, "ETC_320", game.Player1.Hero);

			Assert.Equal(0, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.All(held, card => Assert.Equal((card.Attack, card.Health), (card.Minion.AttackDamage, card.Minion.Health)));
		}

		[Fact]
		public void FossilFanatic_HeroAttackDrawsAFelSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.FelSpell, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.Board(game.Player1, "TID_704");
			BoardAndWeaponFixture.PlayWeapon(game, BoardAndWeaponFixture.WarAxe);

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == BoardAndWeaponFixture.FelSpell);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == BoardAndWeaponFixture.Fireball);
			Assert.Single(game.Player1.DeckZone, card => card.Card.Id == BoardAndWeaponFixture.Fireball);
		}

		[Fact]
		public void Jackpot_AddsTwoExpensiveSpellsFromOtherClasses()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "TID_931");

			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card =>
			{
				Assert.Equal(CardType.SPELL, card.Card.Type);
				Assert.True(card.Card.Cost >= 5);
				Assert.False(Cards.IsClassOrNeutral(card.Card, CardClass.ROGUE));
			});
		}

		[Fact]
		public void AzsharanDefector_DeathrattlePutsASunkenDefectorOnTheDeckBottom()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion defector = FixtureGameBuilder.PlayMinion(game, "TSC_057");
			Minion killer = CardPlayTestHelper.Board(game.Player2, "CS2_186");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, killer, defector);

			Assert.Equal("TSC_057t", game.Player1.DeckZone[0].Card.Id);
			Assert.Equal(BoardAndWeaponFixture.Yeti, game.Player1.DeckZone[1].Card.Id);
		}

		[Fact]
		public void FlipperFriends_OrcaChoiceSummonsAnOrca()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "TSC_650", null, 1);

			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "TSC_650t");
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "TSC_650t4");
		}

		[Fact]
		public void WailingVapor_GainsAttackAfterYouPlayAnElemental()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion vapor = FixtureGameBuilder.PlayMinion(game, "WC_042");
			Assert.Equal(1, vapor.AttackDamage);

			FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Elemental);

			Assert.Equal(2, vapor.AttackDamage);
		}

		[Fact]
		public void SootSpewer_AnotherMechAddsARandomFireSpell()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "GVG_096");
			FixtureGameBuilder.PlayMinion(game, "WON_033");

			IPlayable generated = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, generated.Card.Type);
			Assert.Equal(BoardAndWeaponFixture.Fire, generated.Card[GameTag.SPELL_SCHOOL]);
		}

		[Fact]
		public void OgreGangRider_HasBothAttackOutcomesAcrossDeterministicRolls()
		{
			bool sawHeroBuff = false;
			bool sawNormalAttack = false;

			foreach (int seed in Enumerable.Range(0, 8))
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				Minion rider = FixtureGameBuilder.PlayMinion(game, "WW_419");
				Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
				var attack = game.CurrentPlayer.Options().First(option =>
					option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
					ReferenceEquals(option.Source, rider) && ReferenceEquals(option.Target, enemy));
				bool processed = game.Process(attack);

				if (game.Player1.Hero.AttackDamage == 3)
				{
					sawHeroBuff = true;
					Assert.False(processed);
					Assert.Equal(0, enemy.Damage);
					Assert.Equal(1, rider.NumAttacksThisTurn);
					Assert.True(rider.IsExhausted);
				}
				else
				{
					sawNormalAttack = true;
					Assert.True(processed);
					Assert.Equal(rider.AttackDamage, enemy.Damage);
				}
			}

			Assert.True(sawHeroBuff);
			Assert.True(sawNormalAttack);
		}

		[Fact]
		public void OgreGangAce_HasBothLifestealAndDivineShieldOutcomesAcrossDeterministicRolls()
		{
			bool sawLifesteal = false;
			bool sawDivineShield = false;

			foreach (int seed in Enumerable.Range(0, 8))
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				Minion ace = FixtureGameBuilder.PlayMinion(game, "WW_420");
				Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_341");
				CardPlayTestHelper.Attack(game, ace, enemy);

				Assert.True(ace.HasLifeSteal ^ ace.HasDivineShield);
				sawLifesteal |= ace.HasLifeSteal;
				sawDivineShield |= ace.HasDivineShield;
			}

			Assert.True(sawLifesteal);
			Assert.True(sawDivineShield);
		}

		[Fact]
		public void ArcaneAmplifier_HeroPowerDealsTwoAdditionalDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "YOD_008");

			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);

			Assert.Equal(27, game.Player2.Hero.Health);
		}
	}
}
