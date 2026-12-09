#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
#endregion
using System.Linq;
using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class CompatibilityKeywordsTest
	{
		[Fact]
		public void Unregistered_CATA_558_Elusive()
		{
			AssertElusive("CATA_558", CardClass.HUNTER);
		}

		[Fact]
		public void Unregistered_CORE_NEW1_023_Elusive()
		{
			AssertElusive("CORE_NEW1_023", CardClass.WARLOCK);
		}

		[Fact]
		public void Unregistered_EDR_598_Elusive()
		{
			AssertElusive("EDR_598", CardClass.WARLOCK);
		}

		[Fact]
		public void Unregistered_VAN_NEW1_023_Elusive()
		{
			AssertElusive("VAN_NEW1_023", CardClass.WARLOCK);
		}

		[Fact]
		public void Unregistered_CORE_LOOT_101_ImmuneToSpellpower()
		{
			Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
			IPlayable spellPower = Draw(game.CurrentPlayer, "SCH_310");
			PlayFromOptions(game, game.CurrentPlayer, spellPower);
			Assert.Equal(1, game.CurrentPlayer.CurrentSpellPower);

			IPlayable secret = Draw(game.CurrentPlayer, "CORE_LOOT_101");
			Assert.Equal(1, secret.Card[GameTag.ImmuneToSpellpower]);
			PlayFromOptions(game, game.CurrentPlayer, secret);

			EndTurn(game);
			IPlayable target = Draw(game.CurrentPlayer, "CS1_042");
			int beforeTargetHeroDamage = game.CurrentPlayer.Hero.Damage;
			PlayFromOptions(game, game.CurrentPlayer, target);

			Assert.Equal(4, game.CurrentPlayer.Hero.Damage - beforeTargetHeroDamage);
			Assert.Empty(game.CurrentPlayer.BoardZone);
		}

		[Fact]
		public void Unregistered_CORE_LOOT_373_ImmuneToSpellpower()
		{
			Game game = CreateGame(CardClass.SHAMAN, CardClass.SHAMAN);
			IPlayable spellPower = Draw(game.CurrentPlayer, "TSC_053");
			PlayFromOptions(game, game.CurrentPlayer, spellPower);
			IPlayable damagedMinionEntity = Draw(game.CurrentPlayer, "CS2_172");
			PlayFromOptions(game, game.CurrentPlayer, damagedMinionEntity);
			Minion damagedMinion = (Minion)game.CurrentPlayer.BoardZone.First(item => item.Id == damagedMinionEntity.Id);
			damagedMinion.Damage = 1;
			game.CurrentPlayer.Hero.Damage = 20;
			int beforeDamage = game.CurrentPlayer.Hero.Damage + damagedMinion.Damage;

			IPlayable healingRain = Draw(game.CurrentPlayer, "CORE_LOOT_373");
			Assert.Equal(1, healingRain.Card[GameTag.ImmuneToSpellpower]);
			PlayFromOptions(game, game.CurrentPlayer, healingRain);

			int afterDamage = game.CurrentPlayer.Hero.Damage + damagedMinion.Damage;
			Assert.Equal(12, beforeDamage - afterDamage);
		}

		[Fact]
		public void Unregistered_WON_097_ImmuneToSpellpower()
		{
			Game game = CreateGame(CardClass.WARLOCK, CardClass.WARLOCK);
			IPlayable spellPowerEntity = Draw(game.CurrentPlayer, "TSC_053");
			PlayFromOptions(game, game.CurrentPlayer, spellPowerEntity);
			Minion spellPower = (Minion)game.CurrentPlayer.BoardZone.First(item => item.Id == spellPowerEntity.Id);
			Assert.Equal(1, game.CurrentPlayer.CurrentSpellPower);

			IPlayable spreadingMadness = Draw(game.CurrentPlayer, "WON_097");
			Assert.Equal(1, spreadingMadness.Card[GameTag.ImmuneToSpellpower]);
			int beforeDamage = game.Player1.Hero.Damage + game.Player2.Hero.Damage + spellPower.Damage;
			PlayFromOptions(game, game.CurrentPlayer, spreadingMadness);

			int afterDamage = game.Player1.Hero.Damage + game.Player2.Hero.Damage + spellPower.Damage;
			Assert.Equal(13, afterDamage - beforeDamage);
		}

		[Fact]
		public void Unregistered_WON_098_InvisibleDeathrattle()
		{
			Game game = CreateGame(CardClass.WARLOCK, CardClass.WARLOCK);
			IPlayable golem = Draw(game.CurrentPlayer, "WON_098");
			Assert.Equal(1, golem.Card[GameTag.InvisibleDeathrattle]);
			Draw(game.CurrentPlayer, "EX1_308");

			Game clone = game.Clone(resetRandomSeed: false);
			DiscardThroughOptions(game, "WON_098");
			DiscardThroughOptions(clone, "WON_098");

			Assert.Single(game.CurrentPlayer.BoardZone);
			Assert.Equal("WON_098", game.CurrentPlayer.BoardZone[0].Card.Id);
			Assert.Single(clone.CurrentPlayer.BoardZone);
			Assert.Equal("WON_098", clone.CurrentPlayer.BoardZone[0].Card.Id);
		}

		private static void AssertElusive(string cardId, CardClass ownerClass)
		{
			Game playGame = CreateGame(ownerClass, CardClass.MAGE);
			IPlayable entity = Draw(playGame.CurrentPlayer, cardId);
			Assert.Equal(1, entity.Card[GameTag.CANT_BE_TARGETED_BY_SPELLS]);
			PlayFromOptions(playGame, playGame.CurrentPlayer, entity);
			Minion minion = (Minion)playGame.CurrentPlayer.BoardZone.First(item => item.Id == entity.Id);
			Assert.True(minion.CantBeTargetedBySpells);
			Assert.True(minion.CantBeTargetedByHeroPowers);

			Game targetedGame = CreateGame(ownerClass, CardClass.MAGE);
			IPlayable targetedEntity = Draw(targetedGame.CurrentPlayer, cardId);
			PlayFromOptions(targetedGame, targetedGame.CurrentPlayer, targetedEntity);
			Minion target = (Minion)targetedGame.CurrentPlayer.BoardZone.First(item => item.Id == targetedEntity.Id);
			EndTurn(targetedGame);
			IPlayable frostbolt = Draw(targetedGame.CurrentPlayer, "CS2_024");
			Assert.DoesNotContain(
				targetedGame.CurrentPlayer.Options(),
				task => task.PlayerTaskType == PlayerTaskType.PLAY_CARD
					&& task.Source != null
					&& task.Source.Id == frostbolt.Id
					&& task.Target != null
					&& task.Target.Id == target.Id);
			Assert.DoesNotContain(
				targetedGame.CurrentPlayer.Options(),
				task => task.PlayerTaskType == PlayerTaskType.HERO_POWER
					&& task.Target != null
					&& task.Target.Id == target.Id);

			Game areaGame = CreateGame(ownerClass, CardClass.WARLOCK);
			IPlayable areaEntity = Draw(areaGame.CurrentPlayer, cardId);
			PlayFromOptions(areaGame, areaGame.CurrentPlayer, areaEntity);
			Minion areaTarget = (Minion)areaGame.CurrentPlayer.BoardZone.First(item => item.Id == areaEntity.Id);
			EndTurn(areaGame);
			IPlayable hellfire = Draw(areaGame.CurrentPlayer, "CS2_062");
			int beforeAreaDamage = areaTarget.Damage;
			PlayFromOptions(areaGame, areaGame.CurrentPlayer, hellfire);
			Assert.True(areaTarget.Damage > beforeAreaDamage);

			Game attackGame = CreateGame(ownerClass, CardClass.MAGE);
			IPlayable attackEntity = Draw(attackGame.CurrentPlayer, cardId);
			PlayFromOptions(attackGame, attackGame.CurrentPlayer, attackEntity);
			Minion attackTarget = (Minion)attackGame.CurrentPlayer.BoardZone.First(item => item.Id == attackEntity.Id);
			EndTurn(attackGame);
			IPlayable boar = Generic.DrawCard(attackGame.CurrentPlayer, Cards.FromName("Stonetusk Boar"));
			PlayFromOptions(attackGame, attackGame.CurrentPlayer, boar);
			PlayerTask attack = attackGame.CurrentPlayer.Options().FirstOrDefault(
				task => task.PlayerTaskType == PlayerTaskType.MINION_ATTACK
					&& task.Target != null
					&& task.Target.Id == attackTarget.Id);
			Assert.NotNull(attack);
			int beforeAttackDamage = attackTarget.Damage;
			Assert.True(attackGame.Process(attack));
			Assert.True(attackTarget.Damage > beforeAttackDamage);
		}

		private static void DiscardThroughOptions(Game game, string cardId)
		{
			IPlayable source = game.CurrentPlayer.HandZone.First(item => item.Card.Id == "EX1_308");
			ICharacter target = game.CurrentOpponent.Hero;
			PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(
				task => task.PlayerTaskType == PlayerTaskType.PLAY_CARD
					&& task.Source != null
					&& task.Source.Id == source.Id
					&& task.Target != null
					&& task.Target.Id == target.Id);
			Assert.NotNull(option);
			Assert.True(game.Process(option));
			Assert.DoesNotContain(game.CurrentPlayer.HandZone, item => item.Card.Id == cardId);
		}

		private static IPlayable PlayFromOptions(Game game, Controller controller, IPlayable source)
		{
			PlayerTask option = controller.Options().FirstOrDefault(
				task => task.PlayerTaskType == PlayerTaskType.PLAY_CARD
					&& task.Source != null
					&& task.Source.Id == source.Id
					&& task.Target == null);
			Assert.NotNull(option);
			Assert.True(game.Process(option));
			return source;
		}

		private static void EndTurn(Game game)
		{
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
		}

		private static IPlayable Draw(Controller controller, string cardId)
		{
			Card card = Cards.All.FirstOrDefault(item => item.Id == cardId);
			Assert.NotNull(card);
			return Generic.DrawCard(controller, card);
		}

		private static Game CreateGame(CardClass player1Class, CardClass player2Class)
		{
			Game game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = player1Class,
				Player2HeroClass = player2Class,
				FillDecks = false,
				Shuffle = false,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}
	}
}
