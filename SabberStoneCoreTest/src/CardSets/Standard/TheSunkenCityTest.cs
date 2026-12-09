// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class TheSunkenCityTest
	{
		[Fact]
		public void TSC_646_SeascoutOperator_WithAMech_SummonsTwoMechafish()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "GVG_006");
			CardPlayTestHelper.PlayFromHand(game, "TSC_646");

			Minion[] fish = game.Player1.BoardZone.Where(m => m.Card.Id == "TSC_646t").ToArray();
			Assert.Equal(2, fish.Length);
			Assert.All(fish, minion =>
			{
				Assert.Equal(2, minion.AttackDamage);
				Assert.Equal(1, minion.Health);
				Assert.True(minion.Card.IsRace(Race.MECHANICAL));
				Assert.True(minion.Card.IsRace(Race.BEAST));
			});
		}

		[Fact]
		public void TSC_646_SeascoutOperator_WithoutAMech_SummonsNothing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TSC_646");

			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "TSC_646t");
		}

		[Fact]
		public void TSC_648_CoralKeeper_SummonsOneElementalPerDistinctSpellSchool()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Moonfire, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "TSC_648");

			Minion[] elementals = game.Player1.BoardZone.Where(m => m.Card.Id == "TSC_648t").ToArray();
			Assert.Equal(2, elementals.Length);
			Assert.All(elementals, elemental =>
			{
				Assert.Equal(3, elemental.AttackDamage);
				Assert.Equal(3, elemental.Health);
				Assert.True(elemental.Card.IsRace(Race.ELEMENTAL));
			});
		}

		[Fact]
		public void TSC_648_CoralKeeper_TwoSpellsOfOneSchool_SummonsOneElemental()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "TSC_648");

			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "TSC_648t");
		}

		[Fact]
		public void TSC_659_Trenchstalker_AttacksThreeDifferentEnemyMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player2.Hero.IsImmune = true;
			Minion[] enemies =
			{
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti),
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti),
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti)
			};
			foreach (Minion enemy in enemies)
			{
				enemy.AttackDamage = 0;
				enemy.BaseHealth = 20;
				enemy.Health = 20;
			}

			CardPlayTestHelper.PlayFromHand(game, "TSC_659");

			Assert.All(enemies, enemy => Assert.Equal(8, enemy.Damage));
		}

		[Fact]
		public void TSC_829_NagaGiant_ReducesCostByManaSpentOnSpellsThisGame()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);

			IPlayable giant = CardPlayTestHelper.Hand(game, "TSC_829");
			Assert.Equal(10, giant.Cost);
			CardPlayTestHelper.Play(game, giant);

			Assert.Contains(giant, game.Player1.BoardZone);
		}

		[Fact]
		public void TSC_913_AzsharanTrident_DeathrattlePutsASunkenTridentOnTheBottom()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemy.BaseHealth = 20;
			enemy.Health = 20;

			CardPlayTestHelper.PlayFromHand(game, "TSC_913");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

			Assert.Equal("TSC_913t", game.Player1.DeckZone.First().Card.Id);
		}

		[Fact]
		public void TSC_933_BootstrapSunkeneer_ComboMovesTheTargetToTheBottom()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Yeti);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable sunkeneer = CardPlayTestHelper.Hand(game, "TSC_933");

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.Play(game, sunkeneer, target);

			Assert.DoesNotContain(target, game.Player2.BoardZone);
			Assert.Same(target, game.Player2.DeckZone.First());
		}

		[Fact]
		public void TTN_079_AlwaysABiggerJormungar_AddsAttackAndDealsExcessToTheEnemyHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion attacker = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion defender = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);

			CardPlayTestHelper.PlayFromHand(game, "TTN_079", attacker);
			Assert.Equal(6, attacker.AttackDamage);
			CardPlayTestHelper.Attack(game, attacker, defender);

			Assert.True(defender.IsDead);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void TTN_090_PrisonOfYoggSaron_ActivationCastsFourRandomSpellsAndUsesOneDurability()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed: 251965);
			Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			target.BaseHealth = 100;
			target.Health = 100;
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "TTN_090");
			int historyStart = game.PowerHistory.Full.Count;

			PlayerTask action = game.Player1.Options().Single(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				ReferenceEquals(o.Source, location) && ReferenceEquals(o.Target, target));
			Assert.True(game.Process(action));

			int directSpellCasts = 0;
			int depth = 0;
			foreach (IPowerHistoryEntry entry in game.PowerHistory.Full.Skip(historyStart))
			{
				if (entry is PowerHistoryBlockStart block)
				{
					if (depth == 1 && block.BlockType == BlockType.POWER &&
						game.IdEntityDic.TryGetValue(block.Source, out IPlayable source) &&
						source.Card.Type == CardType.SPELL)
						directSpellCasts++;
					depth++;
				}
				else if (entry is PowerHistoryBlockEnd)
					depth = System.Math.Max(0, depth - 1);
			}

			Assert.Equal(4, directSpellCasts);
			Assert.Equal(2, ((Location)location).Durability);
		}

		[Fact]
		public void TTN_455_TombTraitor_ConsumesAPlagueAndDealsThreeToAllEnemyMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Yeti, "TTN_450t");
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Senjin);

			CardPlayTestHelper.PlayFromHand(game, "TTN_455");

			Assert.Equal(3, first.Damage);
			Assert.Equal(3, second.Damage);
			Assert.DoesNotContain(game.Player2.DeckZone, p => p.Card.Id == "TTN_450t");
		}

		[Fact]
		public void TTN_455_TombTraitor_WithoutAPlagueDealsNoDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);

			CardPlayTestHelper.PlayFromHand(game, "TTN_455");

			Assert.Equal(0, enemy.Damage);
		}

		[Fact]
		public void TTN_470_TrialByFire_SummonsFiveRushValkyrAndDeathrattleBuffsTheOthers()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "TTN_470");

			Minion[] valkyr = game.Player1.BoardZone.Where(m => m.Card.Id == "TTN_470t").ToArray();
			Assert.Equal(5, valkyr.Length);
			Assert.All(valkyr, minion =>
			{
				Assert.Equal(1, minion.AttackDamage);
				Assert.Equal(1, minion.Health);
				Assert.True(minion.IsRush);
			});

			FixtureGameBuilder.Kill(game, valkyr[0]);
			Minion[] remaining = game.Player1.BoardZone.Where(m => m.Card.Id == "TTN_470t").ToArray();
			Assert.Equal(4, remaining.Length);
			Assert.All(remaining, minion =>
			{
				Assert.Equal(2, minion.AttackDamage);
				Assert.Equal(2, minion.Health);
			});
		}

		[Fact]
		public void TTN_485_TheStarsAlign_TransformsHandMinionsKeepingTheirPlayableCosts()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable crocolisk = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);

			CardPlayTestHelper.PlayFromHand(game, "TTN_485");

			Assert.Equal(CardType.MINION, yeti.Card.Type);
			Assert.Equal(CardType.MINION, crocolisk.Card.Type);
			Assert.Equal(7, yeti.Card.Cost);
			Assert.Equal(5, crocolisk.Card.Cost);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(2, crocolisk.Cost);
		}
	}
}
