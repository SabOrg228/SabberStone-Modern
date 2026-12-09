#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
#endregion
using System;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class HonorableKillRemainingCardsTest
	{
		[Fact]
		public void AV_122_PublicAttack_GrantsDivineShieldToOtherFriendlyMinions()
		{
			Game game = CreateGame();
			Minion ally = AddMinion(game.Player1, "Wisp");
			Minion corporal = PlayMinion(game, "AV_122");
			Minion target = AddMinion(game.Player2, "Bloodfen Raptor", attack: 0, health: 2);
			Ready(corporal);

			AttackFromOptions(game, corporal, target);

			Assert.True(ally.HasDivineShield);
			Assert.False(corporal.HasDivineShield);

			Game underGame = CreateGame();
			Minion underAlly = AddMinion(underGame.Player1, "Wisp");
			Minion underCorporal = PlayMinion(underGame, "AV_122");
			Minion underTarget = AddMinion(underGame.Player2, "Bloodfen Raptor", attack: 0, health: 3);
			Ready(underCorporal);
			AttackFromOptions(underGame, underCorporal, underTarget);
			Assert.False(underAlly.HasDivineShield);
		}

		[Fact]
		public void AV_123_PublicAttack_MakesNextHeroPowerFree()
		{
			Game game = CreateGame();
			Minion scout = PlayMinion(game, "AV_123");
			Minion target = AddMinion(game.Player2, "River Crocolisk", attack: 0);
			Ready(scout);

			AttackFromOptions(game, scout, target);
			Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);

			EndTurnFromOptions(game);
			HeroPowerFromOptions(game, game.Player1.Hero);
			Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
			EndTurnFromOptions(game);
			HeroPowerFromOptions(game, game.Player2.Hero);
			Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);

			Game overGame = CreateGame();
			Minion overScout = PlayMinion(overGame, "AV_123");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			Ready(overScout);
			AttackFromOptions(overGame, overScout, overTarget);
			Assert.Equal(2, overGame.Player1.Hero.HeroPower.Cost);
		}

		[Fact]
		public void AV_124_PublicAttack_SummonsStealthedWolf()
		{
			Game game = CreateGame();
			Minion commander = PlayMinion(game, "AV_124");
			Minion target = AddMinion(game.Player2, "Bloodfen Raptor", attack: 0, health: 2);
			Ready(commander);

			AttackFromOptions(game, commander, target);

			Minion wolf = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "AV_211t");
			Assert.Equal(2, wolf.AttackDamage);
			Assert.Equal(2, wolf.Health);
			Assert.True(wolf.HasStealth);

			Game overGame = CreateGame();
			Minion overCommander = PlayMinion(overGame, "AV_124");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			Ready(overCommander);
			AttackFromOptions(overGame, overCommander, overTarget);
			Assert.DoesNotContain(overGame.Player1.BoardZone, m => m.Card.Id == "AV_211t");
		}

		[Fact]
		public void AV_131_PublicBattlecry_BuffsOnlyOnExactLethal()
		{
			Game exactGame = CreateGame();
			Minion exactTarget = AddMinion(exactGame.Player2, "River Crocolisk", attack: 0);
			Minion exactCaptain = PlayMinion(exactGame, "AV_131", exactTarget);
			Assert.Equal(6, exactCaptain.AttackDamage);
			Assert.Equal(6, exactCaptain.Health);

			Game underGame = CreateGame();
			Minion underTarget = AddMinion(underGame.Player2, "Chillwind Yeti", attack: 0);
			Minion underCaptain = PlayMinion(underGame, "AV_131", underTarget);
			Assert.Equal(3, underCaptain.AttackDamage);
			Assert.Equal(3, underCaptain.Health);
		}

		[Fact]
		public void AV_132_PublicAttack_DealsEightToEnemyHero()
		{
			Game game = CreateGame();
			Minion centurion = PlayMinion(game, "AV_132");
			Minion target = AddMinion(game.Player2, "Wisp", attack: 0, health: 8);
			Ready(centurion);
			int heroDamage = game.Player2.Hero.Damage;

			AttackFromOptions(game, centurion, target);

			Assert.Equal(heroDamage + 8, game.Player2.Hero.Damage);

			Game underGame = CreateGame();
			Minion underCenturion = PlayMinion(underGame, "AV_132");
			Minion underTarget = AddMinion(underGame.Player2, "Wisp", attack: 0, health: 9);
			Ready(underCenturion);
			AttackFromOptions(underGame, underCenturion, underTarget);
			Assert.Equal(0, underGame.Player2.Hero.Damage);
		}

		[Fact]
		public void AV_209_PublicHeroAttack_DealsHeroAttackToEnemyHero()
		{
			Game game = CreateGame();
			PlayCard(game, "AV_209");
			Minion target = AddMinion(game.Player2, "Wisp", attack: 0);
			int attack = game.Player1.Hero.AttackDamage;

			HeroAttackFromOptions(game, target);

			Assert.Equal(attack, game.Player2.Hero.Damage);

			Game underGame = CreateGame();
			PlayCard(underGame, "AV_209");
			Minion underTarget = AddMinion(underGame.Player2, "Wisp", attack: 0, health: 2);
			HeroAttackFromOptions(underGame, underTarget);
			Assert.Equal(0, underGame.Player2.Hero.Damage);
		}

		[Fact]
		public void AV_212_PublicSpell_ReducesSpellCostsInHandOnExactLethal()
		{
			Game game = CreateGame();
			IPlayable fireball = AddToHand(game.Player1, "Fireball");
			IPlayable frostbolt = AddToHand(game.Player1, "Frostbolt");
			int fireballCost = fireball.Cost;
			int frostboltCost = frostbolt.Cost;
			Minion target = AddMinion(game.Player2, "Wisp", attack: 0, health: 2);

			PlayCard(game, "AV_212", target);

			Assert.Equal(fireballCost - 1, fireball.Cost);
			Assert.Equal(frostboltCost - 1, frostbolt.Cost);

			Game overGame = CreateGame();
			IPlayable unchangedSpell = AddToHand(overGame.Player1, "Fireball");
			int unchangedCost = unchangedSpell.Cost;
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			PlayCard(overGame, "AV_212", overTarget);
			Assert.Equal(unchangedCost, unchangedSpell.Cost);
		}

		[Fact]
		public void AV_215_PublicAttack_GainsWindfury()
		{
			Game game = CreateGame();
			Minion hippogryph = PlayMinion(game, "AV_215");
			Minion target = AddMinion(game.Player2, "River Crocolisk", attack: 0);
			Ready(hippogryph);

			AttackFromOptions(game, hippogryph, target);

			Assert.True(hippogryph.HasWindfury);

			Game overGame = CreateGame();
			Minion overHippogryph = PlayMinion(overGame, "AV_215");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			Ready(overHippogryph);
			AttackFromOptions(overGame, overHippogryph, overTarget);
			Assert.False(overHippogryph.HasWindfury);
		}

		[Fact]
		public void AV_224_PublicSpell_CastsOneOrTwoSecrets()
		{
			Game exactGame = CreateGame();
			ReplaceDeck(exactGame.Player1, "Explosive Trap", "Freezing Trap");
			Minion exactTarget = AddMinion(exactGame.Player2, "River Crocolisk", attack: 0);
			PlayCard(exactGame, "AV_224", exactTarget);
			Assert.Equal(2, exactGame.Player1.SecretZone.Count);

			Game overGame = CreateGame();
			ReplaceDeck(overGame.Player1, "Explosive Trap", "Freezing Trap");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			PlayCard(overGame, "AV_224", overTarget);
			Assert.Single(overGame.Player1.SecretZone);
		}

		[Fact]
		public void AV_244_PublicHeroAttack_BuffsWeapon()
		{
			Game game = CreateGame();
			PlayCard(game, "AV_244");
			Minion target = AddMinion(game.Player2, "Bloodfen Raptor", attack: 0, health: 2);

			HeroAttackFromOptions(game, target);

			Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);

			Game overGame = CreateGame();
			PlayCard(overGame, "AV_244");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			HeroAttackFromOptions(overGame, overTarget);
			Assert.Equal(2, overGame.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(1, overGame.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void AV_259_PublicSpell_TaxesOpponentNextSpell()
		{
			Game game = CreateGame();
			IPlayable taxedSpell = AddToHand(game.Player2, "Fireball");
			IPlayable followingSpell = AddToHand(game.Player2, "Frostbolt");
			IPlayable unaffectedMinion = AddToHand(game.Player2, "Wisp");
			int spellCost = taxedSpell.Cost;
			int followingSpellCost = followingSpell.Cost;
			int minionCost = unaffectedMinion.Cost;
			Minion target = AddMinion(game.Player2, "River Crocolisk", attack: 0);

			PlayCard(game, "AV_259", target);

			Assert.Equal(spellCost + 2, taxedSpell.Cost);
			Assert.Equal(followingSpellCost + 2, followingSpell.Cost);
			Assert.Equal(minionCost, unaffectedMinion.Cost);
			PlayCard(game, "CS2_023");
			Assert.Equal(spellCost + 2, taxedSpell.Cost);
			EndTurnFromOptions(game);
			PlayExistingCard(game, taxedSpell, game.Player1.Hero);
			Assert.Equal(followingSpellCost, followingSpell.Cost);

			Game overGame = CreateGame();
			IPlayable unchangedSpell = AddToHand(overGame.Player2, "Fireball");
			int unchangedCost = unchangedSpell.Cost;
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			PlayCard(overGame, "AV_259", overTarget);
			Assert.Equal(unchangedCost, unchangedSpell.Cost);
		}

		[Fact]
		public void AV_313_PublicBattlecry_GainsKilledMinionAttack()
		{
			Game game = CreateGame();
			AddMinion(game.Player2, "Wisp", attack: 4);
			AddMinion(game.Player2, "River Crocolisk", attack: 0);

			Minion abomination = PlayMinion(game, "AV_313");

			Assert.Equal(6, abomination.AttackDamage);
			Assert.Single(game.Player2.BoardZone);
		}

		[Fact]
		public void AV_315_PublicSpell_SummonsNewThreeThreeCopy()
		{
			Game game = CreateGame();
			Minion target = AddMinion(game.Player2, "Chillwind Yeti", attack: 7);
			target.Damage = 2;

			PlayCard(game, "AV_315", target);

			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(target.Card.Id, copy.Card.Id);
			Assert.Equal(3, copy.AttackDamage);
			Assert.Equal(3, copy.Health);
			Assert.Equal(0, copy.Damage);

			Game overGame = CreateGame();
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			PlayCard(overGame, "AV_315", overTarget);
			Assert.Empty(overGame.Player1.BoardZone);
		}

		[Fact]
		public void AV_340_PublicEndTurn_DamagesEnemiesAndHealsPerKill()
		{
			Game game = CreateGame();
			PlayMinion(game, "AV_340");
			Hero hero = game.Player1.Hero;
			Hero enemyHero = game.Player2.Hero;
			hero.Damage = 8;
			AddMinion(game.Player2, "Bloodfen Raptor", attack: 0);
			Minion survivor = AddMinion(game.Player2, "Chillwind Yeti", attack: 0);

			EndTurnFromOptions(game);

			Assert.Equal(4, hero.Damage);
			Assert.Equal(2, enemyHero.Damage);
			Assert.Equal(2, survivor.Damage);
		}

		[Fact]
		public void AV_402_PublicHeroAttack_CopiesOpponentTopDeck()
		{
			Game game = CreateGame();
			ReplaceDeck(game.Player2, "Wisp", "Fireball");
			string topCardId = game.Player2.DeckZone.TopCard.Card.Id;
			int opponentDeckCount = game.Player2.DeckZone.Count;
			PlayCard(game, "AV_402");
			Minion target = AddMinion(game.Player2, "Bloodfen Raptor", attack: 0, health: 2);

			HeroAttackFromOptions(game, target);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == topCardId);
			Assert.Equal(opponentDeckCount, game.Player2.DeckZone.Count);
			Assert.Equal(topCardId, game.Player2.DeckZone.TopCard.Card.Id);

			Game overGame = CreateGame();
			ReplaceDeck(overGame.Player2, "Wisp", "Fireball");
			int handCount = overGame.Player1.HandZone.Count;
			PlayCard(overGame, "AV_402");
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			HeroAttackFromOptions(overGame, overTarget);
			Assert.Equal(handCount, overGame.Player1.HandZone.Count);
		}

		[Fact]
		public void AV_565_PublicAttack_DrawsWeapon()
		{
			Game game = CreateGame();
			ReplaceDeck(game.Player1, "Wisp", "Fiery War Axe");
			CardPlayTestHelper.Clear(game.Player1.HandZone);   // the random FillDecks hand may hold a weapon (pool shift of )
			Minion berserker = PlayMinion(game, "AV_565");
			Minion target = AddMinion(game.Player2, "River Crocolisk", attack: 0);
			Ready(berserker);

			AttackFromOptions(game, berserker, target);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Type == CardType.WEAPON);
			Assert.DoesNotContain(game.Player1.DeckZone, p => p.Card.Type == CardType.WEAPON);

			Game underGame = CreateGame();
			ReplaceDeck(underGame.Player1, "Wisp", "Fiery War Axe");
			CardPlayTestHelper.Clear(underGame.Player1.HandZone);
			Minion underBerserker = PlayMinion(underGame, "AV_565");
			Minion underTarget = AddMinion(underGame.Player2, "Chillwind Yeti", attack: 0);
			Ready(underBerserker);
			AttackFromOptions(underGame, underBerserker, underTarget);
			Assert.DoesNotContain(underGame.Player1.HandZone, p => p.Card.Type == CardType.WEAPON);
			Assert.Contains(underGame.Player1.DeckZone, p => p.Card.Type == CardType.WEAPON);
		}

		[Fact]
		public void ONY_003_PublicCombat_FrenzyAndHonorableKillEachDraw()
		{
			Game frenzyGame = CreateGame();
			Minion frenzyBonker = PlayMinion(frenzyGame, "ONY_003");
			int frenzyHand = frenzyGame.Player1.HandZone.Count;
			HeroPowerFromOptions(frenzyGame, frenzyBonker);
			Assert.Equal(frenzyHand + 1, frenzyGame.Player1.HandZone.Count);

			Game killGame = CreateGame();
			Minion killBonker = PlayMinion(killGame, "ONY_003");
			Minion target = AddMinion(killGame.Player2, "Wisp", attack: 0);
			Ready(killBonker);
			int killHand = killGame.Player1.HandZone.Count;
			AttackFromOptions(killGame, killBonker, target);
			Assert.Equal(killHand + 1, killGame.Player1.HandZone.Count);

			Game underGame = CreateGame();
			Minion underBonker = PlayMinion(underGame, "ONY_003");
			Minion underTarget = AddMinion(underGame.Player2, "Wisp", attack: 0, health: 2);
			Ready(underBonker);
			int underHand = underGame.Player1.HandZone.Count;
			AttackFromOptions(underGame, underBonker, underTarget);
			Assert.Equal(underHand, underGame.Player1.HandZone.Count);
		}

		[Fact]
		public void ONY_010_PublicSpell_AddsCopyOnExactLethal()
		{
			Game game = CreateGame();
			Minion target = AddMinion(game.Player2, "Wisp", attack: 0, health: 2);

			PlayCard(game, "ONY_010", target);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "ONY_010");

			Game overGame = CreateGame();
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			PlayCard(overGame, "ONY_010", overTarget);
			Assert.DoesNotContain(overGame.Player1.HandZone, p => p.Card.Id == "ONY_010");
		}

		[Fact]
		public void ONY_014_PublicSpell_GainsAttackPerHonorableKillThisTurn()
		{
			Game game = CreateGame();
			Hero hero = game.Player1.Hero;
			AddMinion(game.Player1, "Wisp", attack: 0);
			AddMinion(game.Player2, "Wisp", attack: 0);
			AddMinion(game.Player2, "Wisp", attack: 0);
			Minion survivor = AddMinion(game.Player2, "Bloodfen Raptor", attack: 0);

			PlayCard(game, "ONY_014");

			Assert.Equal(2, hero.AttackDamage);
			Assert.Equal(1, survivor.Damage);
			EndTurnFromOptions(game);
			Assert.Equal(0, hero.AttackDamage);
		}

		[Fact]
		public void ONY_032_PublicSpell_OffersOtherClassSpellDiscover()
		{
			Game game = CreateGame(CardClass.ROGUE, CardClass.MAGE);
			Minion target = AddMinion(game.Player2, "River Crocolisk", attack: 0);

			PlayCard(game, "ONY_032", target);

			Assert.NotNull(game.Player1.Choice);
			Card[] choices = game.Player1.Choice.Choices
				.Select(id => game.IdEntityDic[id].Card)
				.ToArray();
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.Equal(CardType.SPELL, card.Type));
			Assert.All(choices, card => Assert.NotEqual(CardClass.ROGUE, card.Class));

			Game overGame = CreateGame(CardClass.ROGUE, CardClass.MAGE);
			Minion overTarget = AddMinion(overGame.Player2, "Wisp", attack: 0);
			PlayCard(overGame, "ONY_032", overTarget);
			Assert.Null(overGame.Player1.Choice);
		}

		[Fact]
		public void WON_143_AllFiveKeywords_SummonOneCostMinion()
		{
			AssertInfiniteAmalgamTrigger(game =>
			{
				HeroPowerFromOptions(game, game.Player2.Hero);
			});

			AssertInfiniteAmalgamTrigger(game =>
			{
				Minion amalgam = game.Player1.BoardZone.Single(m => m.Card.Id == "WON_143");
				EndTurnFromOptions(game);
				HeroPowerFromOptions(game, amalgam);
			});

			AssertInfiniteAmalgamTrigger(game =>
			{
				PlayCard(game, "CS2_023");
			});

			AssertInfiniteAmalgamTrigger(game =>
			{
				Minion amalgam = game.Player1.BoardZone.Single(m => m.Card.Id == "WON_143");
				Minion target = AddMinion(game.Player2, "Bloodfen Raptor", attack: 0, health: 2);
				Ready(amalgam);
				AttackFromOptions(game, amalgam, target);
			});

			AssertInfiniteAmalgamTrigger(game =>
			{
				Minion amalgam = game.Player1.BoardZone.Single(m => m.Card.Id == "WON_143");
				Minion target = AddMinion(game.Player2, "Wisp", attack: 0);
				Ready(amalgam);
				AttackFromOptions(game, amalgam, target);
			});

			Game underGame = CreateGame();
			Minion underAmalgam = PlayMinion(underGame, "WON_143");
			Minion underTarget = AddMinion(underGame.Player2, "Bloodfen Raptor", attack: 0, health: 3);
			Ready(underAmalgam);
			AttackFromOptions(underGame, underAmalgam, underTarget);
			Assert.Single(underGame.Player1.BoardZone);
		}

		private static void AssertInfiniteAmalgamTrigger(Action<Game> trigger)
		{
			Game game = CreateGame();
			PlayMinion(game, "WON_143");
			trigger(game);
			Minion summoned = Assert.Single(game.Player1.BoardZone, m => m.Card.Id != "WON_143");
			Assert.Equal(1, summoned.Cost);
		}

		private static IPlayable PlayCard(Game game, string cardId, ICharacter target = null)
		{
			IPlayable entity = Generic.DrawCard(game.CurrentPlayer, Cards.FromId(cardId));
			PlayExistingCard(game, entity, target);
			return entity;
		}

		private static void PlayExistingCard(Game game, IPlayable entity, ICharacter target = null)
		{
			PlayerTask play = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				task.Source != null && task.Source.Id == entity.Id &&
				(target == null || task.Target?.Id == target.Id));
			Assert.NotNull(play);
			Assert.True(game.Process(play));
		}

		private static Minion PlayMinion(Game game, string cardId, ICharacter target = null)
		{
			return Assert.IsType<Minion>(PlayCard(game, cardId, target));
		}

		private static IPlayable AddToHand(Controller controller, string cardName)
		{
			return Generic.DrawCard(controller, Cards.FromName(cardName));
		}

		private static Minion AddMinion(Controller controller, string cardName, int? attack = null, int? health = null)
		{
			Minion minion = (Minion)Entity.FromCard(controller, Cards.FromName(cardName));
			if (attack.HasValue)
				minion[GameTag.ATK] = attack.Value;
			if (health.HasValue)
				minion[GameTag.HEALTH] = health.Value;
			controller.BoardZone.Add(minion);
			return minion;
		}

		private static void ReplaceDeck(Controller controller, params string[] cardNames)
		{
			while (controller.DeckZone.Count > 0)
				controller.DeckZone.Remove(0);
			foreach (string cardName in cardNames)
				controller.DeckZone.Add(Entity.FromCard(controller, Cards.FromName(cardName)));
		}

		private static void Ready(Minion minion)
		{
			minion.IsExhausted = false;
			minion.NumAttacksThisTurn = 0;
		}

		private static void AttackFromOptions(Game game, Minion source, ICharacter target)
		{
			PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				task.Source?.Id == source.Id &&
				task.Target?.Id == target.Id);
			Assert.NotNull(attack);
			Assert.True(game.Process(attack));
		}

		private static void HeroAttackFromOptions(Game game, ICharacter target)
		{
			PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
				task.Target?.Id == target.Id);
			Assert.NotNull(attack);
			Assert.True(game.Process(attack));
		}

		private static void HeroPowerFromOptions(Game game, ICharacter target)
		{
			PlayerTask power = game.CurrentPlayer.Options().FirstOrDefault(task =>
				task.PlayerTaskType == PlayerTaskType.HERO_POWER &&
				task.Target?.Id == target.Id);
			Assert.NotNull(power);
			Assert.True(game.Process(power));
		}

		private static void EndTurnFromOptions(Game game)
		{
			PlayerTask endTurn = game.CurrentPlayer.Options().Single(task =>
				task.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(endTurn));
		}

		private static Game CreateGame(CardClass player1Class = CardClass.MAGE, CardClass player2Class = CardClass.MAGE)
		{
			Game game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = player1Class,
				Player2HeroClass = player2Class,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			return game;
		}
	}
}
