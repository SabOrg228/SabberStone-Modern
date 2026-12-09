// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class CthunIntegrationTest
	{
		private static void Use(Game game, Minion source, int ability, ICharacter target = null)
		{
			PlayerTask task = game.CurrentPlayer.Options().First(option =>
				option.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY && option.Source == source &&
				option.ChooseOne == ability && (target == null || option.Target == target));
			Assert.True(game.Process(task));
		}

		private static void End(Game game) => Assert.True(game.Process(Assert.Single(
			game.CurrentPlayer.Options(), option => option.PlayerTaskType == PlayerTaskType.END_TURN)));
		private static void Round(Game game) { End(game); End(game); }
		private static bool CanAttack(Game game, Minion source) => game.CurrentPlayer.Options().Any(option =>
			option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == source);

		[Fact]
		public void Cthun_PlayAtRealCost_AbilitiesDoNotCastSpellsOrAllowAttacks()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion cthun = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_013");
			Assert.Equal(10, game.Player1.UsedMana);
			Assert.False(CanAttack(game, cthun));
			int spells = game.Player1.NumSpellsPlayedThisGame;
			Use(game, cthun, 4);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "BE_013t5"));
			Assert.Equal(spells, game.Player1.NumSpellsPlayedThisGame);
			Assert.Equal(10, game.Player1.UsedMana);
			Assert.False(CanAttack(game, cthun));
		}

		[Fact]
		public void Windfury_AllowsThreeAbilities_LastAbilityThenTwoAttacksNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame();
			game.Player2.Hero.Armor = 60;
			Minion cthun = CardPlayTestHelper.Board(game.Player1, "BE_013");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_561"); // 8 Health: Glare cannot kill it.
			CardPlayTestHelper.PlayFromHand(game, "CS2_039", cthun);
			Use(game, cthun, 4);
			Use(game, cthun, 2);
			Use(game, cthun, 3, enemy);
			Assert.DoesNotContain(game.Player1.Options(), o => o.Source == cthun &&
				o.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY);
			Round(game);
			Use(game, cthun, 1);
			CardPlayTestHelper.Attack(game, cthun, game.Player2.Hero);
			CardPlayTestHelper.Attack(game, cthun, game.Player2.Hero);
			Assert.False(CanAttack(game, cthun));
		}

		[Fact]
		public void Clone_ChoiceOfSecondAbilityDoesNotMutateOriginal()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion cthun = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_013");
			Use(game, cthun, 4);
			string originalHash = game.Hash();
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(originalHash, clone.Hash());
			Assert.Equal(1, clone.IdEntityDic[cthun.Id][GameTag.ACTIVATABLE_MINION_ABILITY_USED_4]);
			Assert.DoesNotContain(clone.Player1.Options(), o => o.Source?.Id == cthun.Id &&
				o.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY && o.ChooseOne == 4);
			Use(clone, (Minion)clone.IdEntityDic[cthun.Id], 2);
			Assert.Equal(originalHash, game.Hash());
			Assert.Equal(0, cthun[GameTag.ACTIVATABLE_MINION_ABILITY_USED_2]);
			Assert.Equal(1, clone.IdEntityDic[cthun.Id][GameTag.ACTIVATABLE_MINION_ABILITY_USED_2]);
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == "BE_013t5"),
				m => Assert.Equal(2, m.AttackDamage));
		}

		[Fact]
		public void Silence_RemovesAbilities_AndDoesNotGrantAttackOnPlayTurn()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion cthun = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_013");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", cthun);
			Assert.DoesNotContain(game.Player1.Options(), o => o.Source == cthun &&
				o.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY);
			Assert.False(CanAttack(game, cthun));
			Round(game);
			CardPlayTestHelper.Attack(game, cthun, game.Player2.Hero);
			Assert.False(CanAttack(game, cthun));
		}

		[Fact]
		public void FrozenAfterOneAbility_ThawsWhenUnusedActionIsLost()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion cthun = CardPlayTestHelper.Board(game.Player1, "BE_013");
			Use(game, cthun, 4);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", cthun);
			Assert.True(cthun.IsFrozen);
			End(game);
			Assert.False(cthun.IsFrozen);
			End(game);
			Use(game, cthun, 2);
		}

		[Fact]
		public void GenericGenerationPools_ExcludeOldGods()
		{
			Assert.DoesNotContain(Cards.AllWild, c => c[GameTag.OLD_GOD] > 0);
			Assert.DoesNotContain(Cards.AllStandard, c => c[GameTag.OLD_GOD] > 0);
			Assert.Equal(4, Cards.All.Count(c => c.Implemented && c.Collectible && c[GameTag.OLD_GOD] > 0));
		}

		[Fact]
		public void Yshaarj_RequiresThirtyEarlierMana_ImmuneLastsUntilOwnersNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion latest = null;
			for (int i = 0; i < 4; i++)
			{
				if (i > 0) Round(game);
				latest = (Minion)CardPlayTestHelper.PlayFromHand(game, "BE_784");
				Assert.Equal(10, game.Player1.UsedMana);
				Assert.Equal(i == 3, latest.IsImmune);
			}
			End(game);
			Assert.True(latest.IsImmune);
			End(game);
			Assert.False(latest.IsImmune);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void CthunGlare_HealsExactlyOnce_EvenWithLifestealOnTheMinion(bool lifesteal)
		{
			Game game = FixtureGameBuilder.NewGame();
			game.Player1.Hero.Damage = 20;
			Minion cthun = CardPlayTestHelper.Board(game.Player1, "BE_013");
			cthun.HasLifeSteal = lifesteal;
			Minion target = CardPlayTestHelper.Board(game.Player2, "EX1_561");
			Use(game, cthun, 3, target);
			Assert.Equal(3, target.Health);
			Assert.Equal(15, game.Player1.Hero.Damage);
		}

		[Fact]
		public void FacelessCopy_OfAllUsedOldGod_GetsOneImmediateAttackWithoutTransientBonus()
		{
			Game game = FixtureGameBuilder.NewGame();
			game.Player2.Hero.Armor = 100;
			Minion cthun = CardPlayTestHelper.Board(game.Player1, "BE_013");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_561");
			Use(game, cthun, 1);
			Use(game, cthun, 3, enemy);
			Round(game);
			Use(game, cthun, 2);
			Use(game, cthun, 4);
			CardPlayTestHelper.PlayFromHand(game, "EX1_564", cthun);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BE_013" && m != cthun);
			Assert.Equal(1, copy[GameTag.ACTIVATABLE_MINION_ABILITY_USED_1]);
			Assert.Equal(1, copy[GameTag.ACTIVATABLE_MINION_ABILITY_USED_2]);
			Assert.Equal(1, copy[GameTag.ACTIVATABLE_MINION_ABILITY_USED_3]);
			Assert.Equal(1, copy[GameTag.ACTIVATABLE_MINION_ABILITY_USED_4]);
			CardPlayTestHelper.Attack(game, copy, game.Player2.Hero);
			Assert.False(CanAttack(game, copy));
		}

		[Fact]
		public void StartingDeck_RejectsTwoOldGods()
		{
			var deck = TestUtils.VanillaDeck();
			deck[0] = Cards.FromId("BE_013");
			deck[1] = Cards.FromId("BE_017");
			Assert.Throws<InvalidOperationException>(() =>
			{
				var game = new Game(new GameConfig { Player1Deck = deck, Player2Deck = TestUtils.VanillaDeck(),
					FillDecks = false, Shuffle = false, StartPlayer = 1, RandomSeed = 72, Logging = false });
				game.StartGame();
			});
		}

		[Fact]
		public void Bandersmosh_RandomLegendaryTransformationCannotGenerateAnOldGod()
		{
			// Find a deterministic repro against the full, unmodified legacy pool.
			// The corrected generator must exclude Old Gods even at this seed.
			Card[] legacyPool = Cards.All.Where(card => card.Type == CardType.MINION &&
				card.Rarity == Rarity.LEGENDARY && card.Collectible && card.Implemented).ToArray();
			int seed = Enumerable.Range(0, 100000).First(candidate =>
				legacyPool[new Util.DeepCloneableRandom(candidate).Next(legacyPool.Length)][GameTag.OLD_GOD] > 0);
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Hand(game, "DRG_096");
			End(game);
			game.Random.SetSeed(seed);
			End(game);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card[GameTag.OLD_GOD] > 0);
		}
	}
}
