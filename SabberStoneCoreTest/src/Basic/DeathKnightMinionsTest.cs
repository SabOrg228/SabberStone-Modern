// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	/// <summary>
	/// Public-path checks for every executable Death Knight minion in.
	/// The tests use the normal draw/options/process path so an unregistered or
	/// non-implemented card fails before its effect assertion.
	/// </summary>
	public class DeathKnightMinionsTest
	{
		[Fact]
		public void BodyBaggerBattlecryGainsCorpse()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Assert.Equal(0, game.Player1.Corpses);
			DeathKnightTestHelper.Play(game, "RLK_503");
			Assert.Equal(1, game.Player1.Corpses);
		}

		[Fact]
		public void BattlefieldNecromancerRaisesFootmanAtTurnEndAndSpendsCorpse()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(1);
			DeathKnightTestHelper.Play(game, "RLK_061");
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(0, game.Player1.Corpses);
			Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "RLK_061t");
		}

		[Theory]
		[InlineData("RLK_062")]
		[InlineData("CORE_RLK_062")]
		public void NerubianSwarmguardSummonsTwoCopies(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion source = (Minion)Generic.DrawCard(game.Player1, Cards.FromId(cardId));
			source.AttackDamage = 4;
			Assert.True(game.Process(PlayCardTask.Minion(game.Player1, source)));
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player1.BoardZone.Count(minion => minion.Card.Name == "Nerubian Swarmguard"));
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal(cardId, minion.Card.Id));
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal(4, minion.AttackDamage));
		}

		[Theory]
		[InlineData("RLK_083")]
		[InlineData("CORE_RLK_083")]
		public void DeathchillerDealsTwoDamageAfterFriendlySpell(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_741");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_741");
			DeathKnightTestHelper.Play(game, cardId);
			DeathKnightTestHelper.Play(game, "CS2_029", first);
			// Fireball contributes six; Deathchiller contributes the remaining two.
			Assert.Equal(8, game.Player2.Hero.Damage + first.Damage + second.Damage);
		}

		[Fact]
		public void YmirjarFrostbreakerCountsFrostSpellSchoolInHand()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Assert.Equal(0, Cards.FromId("CS2_024")[GameTag.COST_FROST]);
			Assert.Equal(3, Cards.FromId("CS2_024")[GameTag.SPELL_SCHOOL]);
			Generic.DrawCard(game.Player1, Cards.FromId("CS2_024"));
			IPlayable source = DeathKnightTestHelper.Play(game, "RLK_110");
			Assert.Equal(2, ((Minion)source).AttackDamage);
		}

		[Fact]
		public void MeatGrinderShredsDeckMinionAndGainsFourCorpses()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			int deckBefore = game.Player1.DeckZone.Count;
			DeathKnightTestHelper.Play(game, "RLK_120");
			Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count);
			Assert.Equal(4, game.Player1.Corpses);
		}

		[Theory]
		[InlineData("RLK_121")]
		[InlineData("CORE_RLK_121")]
		public void AcolyteOfDeathDrawsAfterFriendlyUndeadDies(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, cardId);
			Minion undead = DeathKnightTestHelper.AddMinion(game.Player1, "RLK_503");
			int handBeforeDeath = game.Player1.HandZone.Count;
			undead.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(handBeforeDeath + 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void ThassarianDealsBattlecryAndDeathrattleDamage()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "RLK_223");
			Assert.Equal(28, game.Player2.Hero.Health);
			Minion thassarian = game.Player1.BoardZone.Single(minion => minion.Card.Id == "RLK_223");
			thassarian.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Fact]
		public void BlightfangAttachesStackingDeathrattlesThatSurviveSilence()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			Minion first = (Minion)DeathKnightTestHelper.Play(game, "RLK_225");
			Minion second = (Minion)DeathKnightTestHelper.Play(game, "RLK_225");
			first.Silence();
			second.Silence();
			Assert.Equal(2, enemy.AppliedEnchantments.Count(enchantment => enchantment.Card.Id == "RLK_225e"));
			enemy.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion.Card.Id == "RLK_118t3"));
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void CorpseBrideCreatesScaledRisenGroom()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(3);
			DeathKnightTestHelper.Play(game, "RLK_504");
			Minion groom = game.Player1.BoardZone.Single(minion => minion.Card.Id == "RLK_506t");
			Assert.Equal(3, groom.AttackDamage);
			Assert.Equal(3, groom.Health);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Theory]
		[InlineData("RLK_505")]
		[InlineData("CORE_RLK_505")]
		public void MarrowManipulatorDealsPerSpentCorpse(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(2);
			DeathKnightTestHelper.Play(game, cardId);
			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void MarrowManipulatorSignalsEachRandomTargetSelection()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "CS2_231");
			first.BaseHealth = second.BaseHealth = 10;
			first.Health = second.Health = 10;
			first.AttackDamage = second.AttackDamage = 0;
			game.Player1.GainCorpses(1);
			bool randomSignaled = false;
			game.RandomHappenedEvent += (_, happened) => randomSignaled |= happened;

			DeathKnightTestHelper.Play(game, "RLK_505");

			Assert.True(randomSignaled);
			Assert.Equal(2, game.Player2.Hero.Damage + first.Damage + second.Damage);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Theory]
		[InlineData("RLK_506")]
		[InlineData("CORE_RLK_506")]
		public void BoneguardCommanderRaisesOnlyAvailableBoardSlots(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(6);
			for (int i = 0; i < 5; i++)
				DeathKnightTestHelper.AddMinion(game.Player1, "RLK_503");
			DeathKnightTestHelper.Play(game, cardId);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(1, game.Player1.BoardZone.Count(minion => minion.Card.Id == "RLK_061t"));
			Assert.Equal(5, game.Player1.Corpses);
		}

		[Fact]
		public void HarbingerOfWinterDrawsFrostSpellBySchoolFromDeck()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Assert.Equal(0, Cards.FromId("CS2_024")[GameTag.COST_FROST]);
			Assert.Equal(3, Cards.FromId("CS2_024")[GameTag.SPELL_SCHOOL]);
			Spell frostSpell = (Spell)Entity.FromCard(game.Player1, Cards.FromId("CS2_024"));
			game.Player1.DeckZone.Add(frostSpell);
			DeathKnightTestHelper.Play(game, "RLK_511");
			Minion harbinger = game.Player1.BoardZone.Single(minion => minion.Card.Id == "RLK_511");
			harbinger.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_024");
		}

		[Theory]
		[InlineData("RLK_706")]
		[InlineData("CORE_RLK_706")]
		public void MograineDealsThreeAtTheEndOfEachOwnedTurn(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion mograine = (Minion)DeathKnightTestHelper.Play(game, cardId);
			Assert.Contains(game.Player1.Hero.AppliedEnchantments, enchantment => enchantment.Card.Id == "RLK_706e3");
			mograine.Silence();
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void ChillfallenBaronDrawsOnPlayAndDeath()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			int before = game.Player1.HandZone.Count;
			DeathKnightTestHelper.Play(game, "RLK_708");
			Assert.Equal(before + 1, game.Player1.HandZone.Count);
			Minion baron = game.Player1.BoardZone.Single(minion => minion.Card.Id == "RLK_708");
			baron.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(before + 2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void ViciousBloodwormBuffsTheChosenMinionInHandByItsAttack()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			IPlayable target = Generic.DrawCard(game.Player1, Cards.FromId("RLK_503"));
			IPlayable other = Generic.DrawCard(game.Player1, Cards.FromId("RLK_503"));
			int targetBefore = ((Minion)target).AttackDamage;
			int otherBefore = ((Minion)other).AttackDamage;
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("RLK_711"));
			((Minion)source).AttackDamage = 7;
			PlayerTask play = game.Player1.Options().First(option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.Source?.Id == source.Id);
			Assert.True(game.Process(play));
			Assert.Contains(game.Player1.Options(), option => ((ChooseTask)option).Choices.Single() == target.Id);
			Assert.True(game.Process(ChooseTask.Pick(game.Player1, target.Id)));
			Assert.Equal(targetBefore + 7, ((Minion)target).AttackDamage);
			Assert.Equal(otherBefore, ((Minion)other).AttackDamage);
		}

		[Fact]
		public void ViciousBloodwormOptionsExposeOnlyFriendlyMinionsInHand()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			IPlayable target = Generic.DrawCard(game.Player1, Cards.FromId("RLK_503"));
			IPlayable other = Generic.DrawCard(game.Player1, Cards.FromId("RLK_503"));
			IPlayable spell = Generic.DrawCard(game.Player1, Cards.FromId("CS2_008"));
			Minion enemy = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			Minion friendly = DeathKnightTestHelper.AddMinion(game.Player1, "RLK_503");
			int targetBefore = ((Minion)target).AttackDamage;
			int otherBefore = ((Minion)other).AttackDamage;
			IPlayable source = Generic.DrawCard(game.Player1, Cards.FromId("RLK_711"));
			int[] expectedHandMinions = game.Player1.HandZone
				.OfType<Minion>()
				.Where(minion => minion.Id != source.Id)
				.Select(minion => minion.Id)
				.OrderBy(id => id)
				.ToArray();

			PlayerTask play = game.Player1.Options().First(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source?.Id == source.Id && task.Target == null);
			Assert.True(game.Process(play));
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(ChoiceType.GENERAL, game.Player1.Choice.ChoiceType);
			Assert.Equal(expectedHandMinions, game.Player1.Choice.Choices.OrderBy(id => id));
			Assert.DoesNotContain(spell.Id, game.Player1.Choice.Choices);
			Assert.DoesNotContain(enemy.Id, game.Player1.Choice.Choices);
			Assert.DoesNotContain(friendly.Id, game.Player1.Choice.Choices);

			var choices = game.Player1.Options();
			Assert.Equal(expectedHandMinions.Length, choices.Count);
			Assert.All(choices, option => Assert.Equal(PlayerTaskType.CHOOSE, option.PlayerTaskType));
			Assert.Contains(choices, option => ((ChooseTask)option).Choices.Single() == target.Id);
			Assert.Contains(choices, option => ((ChooseTask)option).Choices.Single() == other.Id);

			Assert.True(game.Process(ChooseTask.Pick(game.Player1, target.Id)));
			Assert.Null(game.Player1.Choice);
			Assert.Equal(targetBefore + 3, ((Minion)target).AttackDamage);
			Assert.Equal(otherBefore, ((Minion)other).AttackDamage);
		}

		[Fact]
		public void LadyDeathwhisperCopiesAllFrostSpellsBySchoolInHand()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Assert.Equal(0, Cards.FromId("CS2_024")[GameTag.COST_FROST]);
			Assert.Equal(3, Cards.FromId("CS2_024")[GameTag.SPELL_SCHOOL]);
			Generic.DrawCard(game.Player1, Cards.FromId("CS2_024"));
			Generic.DrawCard(game.Player1, Cards.FromId("CS2_024"));
			int before = game.Player1.HandZone.Count(card => card.Card.Id == "CS2_024");
			DeathKnightTestHelper.Play(game, "RLK_713");
			Minion lady = game.Player1.BoardZone.Single(minion => minion.Card.Id == "RLK_713");
			lady.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(before * 2, game.Player1.HandZone.Count(card => card.Card.Id == "CS2_024"));
		}

		[Fact]
		public void GnomeMuncherAttacksLowestHealthEnemyAtTurnEnd()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion low = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			Minion high = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_741");
			DeathKnightTestHelper.Play(game, "RLK_720");
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.True(low.ToBeDestroyed);
			Assert.False(high.ToBeDestroyed);
		}

		[Fact]
		public void GnomeMuncherChoosesSeededRandomTargetAmongLowestHealthEnemies()
		{
			Game game = DeathKnightTestHelper.CreateGame(seed: 251952);
			Minion first = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			Minion second = DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			first.BaseHealth = second.BaseHealth = 10;
			first.Health = second.Health = 10;
			first.AttackDamage = second.AttackDamage = 0;
			Minion muncher = (Minion)DeathKnightTestHelper.Play(game, "RLK_720");
			Game randomOracle = game.Clone(resetRandomSeed: false);
			int expectedIndex = randomOracle.Random.Next(2);
			Assert.Equal(1, expectedIndex);

			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(muncher.AttackDamage, expectedIndex == 0 ? first.Damage : second.Damage);
			Assert.Equal(0, expectedIndex == 0 ? second.Damage : first.Damage);
		}

		[Fact]
		public void DarkfallenNeophyteSpendsTwoCorpsesToBuffMinionsInHand()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(2);
			IPlayable handMinion = game.Player1.HandZone.First(card => card is Minion);
			int before = ((Minion)handMinion).AttackDamage;
			DeathKnightTestHelper.Play(game, "RLK_731");
			Assert.Equal(before + 2, ((Minion)handMinion).AttackDamage);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void SoulstealerDestroysOtherMinionsAndGainsEnemyCountCorpses()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			DeathKnightTestHelper.AddMinion(game.Player2, "RLK_503");
			DeathKnightTestHelper.Play(game, "RLK_741");
			Assert.Empty(game.Player2.BoardZone);
			Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "RLK_741");
			Assert.Equal(2, game.Player1.Corpses);
		}

		[Theory]
		[InlineData("RLK_745")]
		[InlineData("CORE_RLK_745")]
		public void MalignantHorrorSpendsFourCorpsesToSummonCopy(string cardId)
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(4);
			Minion source = (Minion)DeathKnightTestHelper.Play(game, cardId);
			source.AttackDamage = 9;
			source.Damage = 2;
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Minion copy = game.Player1.BoardZone.Single(minion => minion.Id != source.Id);
			Assert.Equal(cardId, copy.Card.Id);
			Assert.Equal(9, copy.AttackDamage);
			Assert.Equal(2, copy.Damage);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void SkeletalSidekickBuffsFriendlyUndeadTarget()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			Minion undead = DeathKnightTestHelper.AddMinion(game.Player1, "RLK_503");
			int before = undead.AttackDamage;
			DeathKnightTestHelper.Play(game, "RLK_958", undead);
			Assert.Equal(before + 2, undead.AttackDamage);
		}

		[Fact]
		public void CorpseSpendersDoNothingWhenPoolIsEmpty()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "RLK_504");
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "RLK_506t");
			Game manipulatorGame = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(manipulatorGame, "RLK_505");
			Assert.Equal(0, manipulatorGame.Player2.Hero.Damage);
			Game commanderGame = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(commanderGame, "RLK_506");
			Assert.DoesNotContain(commanderGame.Player1.BoardZone, minion => minion.Card.Id == "RLK_061t");
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "RLK_061t");
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void AcolyteIgnoresFriendlyNonUndeadDeaths()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			DeathKnightTestHelper.Play(game, "RLK_121");
			// Chillwind Yeti; Wisp (the former fixture) is Undead in snapshot 255130.
			Minion nonUndead = DeathKnightTestHelper.AddMinion(game.Player1, "CS2_182");
			Assert.False(nonUndead.Card.IsRace(Race.UNDEAD));
			int handBeforeDeath = game.Player1.HandZone.Count;
			nonUndead.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(handBeforeDeath, game.Player1.HandZone.Count);
		}

		[Fact]
		public void SilencingBattlefieldNecromancerDisarmsItsTurnEndTrigger()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(1);
			DeathKnightTestHelper.Play(game, "RLK_061");
			Minion necromancer = game.Player1.BoardZone.Single(minion => minion.Card.Id == "RLK_061");
			necromancer.Silence();
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.Equal(1, game.Player1.Corpses);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "RLK_061t");
		}

		[Fact]
		public void ClonedBattlefieldNecromancerKeepsIndependentCorpseAndBoardState()
		{
			Game game = DeathKnightTestHelper.CreateGame();
			game.Player1.GainCorpses(1);
			DeathKnightTestHelper.Play(game, "RLK_061");
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.True(clone.Process(EndTurnTask.Any(clone.CurrentPlayer)));
			Assert.Equal(0, clone.Player1.Corpses);
			Assert.Contains(clone.Player1.BoardZone, minion => minion.Card.Id == "RLK_061t");
			Assert.Equal(1, game.Player1.Corpses);
			Assert.DoesNotContain(game.Player1.BoardZone, minion => minion.Card.Id == "RLK_061t");
		}
	}
}
