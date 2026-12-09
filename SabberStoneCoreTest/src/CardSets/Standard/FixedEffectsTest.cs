#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
#endregion
using System.Collections.Generic;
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
	public sealed class FixedEffectsTest
	{
		private static Game CreateGame(int p1Health = 30, int p2Health = 30)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.PRIEST,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			game.Player1.Hero.Damage = 30 - p1Health;
			game.Player2.Hero.Damage = 30 - p2Health;
			return game;
		}

		private static IPlayable PutInHand(Game game, string cardId)
		{
			return Generic.DrawCard(game.CurrentPlayer, Cards.FromId(cardId));
		}

		private static Minion PutOnBoard(Game game, string cardId, bool currentPlayer = true, int damage = 0)
		{
			var controller = currentPlayer ? game.CurrentPlayer : game.CurrentOpponent;
			var minion = (Minion)Entity.FromCard(controller, Cards.FromId(cardId), zone: controller.BoardZone);
			minion.Damage = damage;
			return minion;
		}

		private static PlayerTask FindPlay(Game game, IPlayable source, ICharacter target = null)
		{
			var options = game.CurrentPlayer.Options().Where(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, source)).ToArray();
			if (target != null)
				return options.FirstOrDefault(o => ReferenceEquals(o.Target, target));
			return options.FirstOrDefault(o => o.Target == null);
		}

		private static void Play(Game game, IPlayable source, ICharacter target = null)
		{
			var task = FindPlay(game, source, target);
			Assert.NotNull(task);
			Assert.True(game.Process(task));
		}

		[Fact]
		public void BAR_309()
		{
			Game game = CreateGame(p1Health: 20, p2Health: 27);
			Minion friendly = PutOnBoard(game, "CS2_182", currentPlayer: true, damage: 2);
			IPlayable spell = PutInHand(game, "BAR_309");

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell);

			Assert.Equal(25, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(3, friendly.Health);
			Assert.Equal(manaBefore, game.CurrentPlayer.RemainingMana);

			IPlayable spell2 = PutInHand(game, "BAR_309");
			Play(game, spell2);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void BT_233()
		{
			Game game = CreateGame();
			Minion enemy = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "BT_233");

			Assert.False(spell.IsValidPlayTarget(game.CurrentOpponent.Hero));
			Assert.Null(FindPlay(game, spell, game.CurrentOpponent.Hero));

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Assert.Equal(0, game.CurrentPlayer.Hero.Armor);

			Play(game, spell, enemy);

			Assert.Equal(2, enemy.Damage);
			Assert.Equal(2, game.CurrentPlayer.Hero.Armor);
			Assert.Equal(manaBefore - 1, game.CurrentPlayer.RemainingMana);
		}

		[Fact]
		public void BT_235()
		{
			Game game = CreateGame();
			Minion friendly = PutOnBoard(game, "CS2_200", currentPlayer: true);
			Minion enemy = PutOnBoard(game, "CS2_200", currentPlayer: false);
			IPlayable spell = PutInHand(game, "BT_235");

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell);

			Assert.Equal(4, friendly.Damage);
			Assert.Equal(4, enemy.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(manaBefore - 5, game.CurrentPlayer.RemainingMana);

			Game emptyGame = CreateGame();
			IPlayable emptySpell = PutInHand(emptyGame, "BT_235");
			Play(emptyGame, emptySpell);
			Assert.Equal(30, emptyGame.Player1.Hero.Health);
			Assert.Equal(30, emptyGame.Player2.Hero.Health);
		}

		[Fact]
		public void BT_514()
		{
			Game game = CreateGame();
			Minion friendly1Hp = PutOnBoard(game, "CS2_231", currentPlayer: true);
			Minion friendlyYeti = PutOnBoard(game, "CS2_182", currentPlayer: true);
			Minion enemyYeti = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "BT_514");

			Play(game, spell);

			Assert.True(friendly1Hp.IsDead || !game.Player1.BoardZone.Contains(friendly1Hp));
			Assert.Equal(2, friendlyYeti.Damage);
			Assert.Equal(2, enemyYeti.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void DRG_206()
		{
			Game game = CreateGame();
			Minion friendly = PutOnBoard(game, "CS2_182", currentPlayer: true);
			Minion enemy = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "DRG_206");

			Play(game, spell);

			Assert.Equal(1, friendly.Damage);
			Assert.Equal(1, enemy.Damage);
			Assert.Equal(29, game.Player1.Hero.Health);
			Assert.Equal(29, game.Player2.Hero.Health);

			Game emptyGame = CreateGame();
			IPlayable emptySpell = PutInHand(emptyGame, "DRG_206");
			Play(emptyGame, emptySpell);
			Assert.Equal(29, emptyGame.Player1.Hero.Health);
			Assert.Equal(29, emptyGame.Player2.Hero.Health);
		}

		[Fact]
		public void EDR_476()
		{
			Game game = CreateGame(p1Health: 24, p2Health: 30);
			Minion friendlyDamaged = PutOnBoard(game, "CS2_182", currentPlayer: true, damage: 3);
			Minion friendlyFull = PutOnBoard(game, "CS2_200", currentPlayer: true);
			Minion enemyDamaged = PutOnBoard(game, "CS2_200", currentPlayer: false, damage: 1);
			IPlayable spell = PutInHand(game, "EDR_476");

			Play(game, spell);

			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(5, enemyDamaged.Damage);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(0, friendlyDamaged.Damage);
			Assert.Equal(0, friendlyFull.Damage);
		}

		[Fact]
		public void GIL_600()
		{
			Game game = CreateGame();
			Minion enemy = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "GIL_600");

			Assert.False(spell.IsValidPlayTarget(game.CurrentOpponent.Hero));
			Assert.Null(FindPlay(game, spell, game.CurrentOpponent.Hero));

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell, enemy);

			Assert.Equal(2, enemy.Damage);
			Assert.Equal(1, game.CurrentPlayer.OverloadOwed);
			Assert.Equal(manaBefore, game.CurrentPlayer.RemainingMana);
		}

		[Fact]
		public void GVG_033()
		{
			Game game = CreateGame(p1Health: 15, p2Health: 20);
			Minion friendlyDamaged = PutOnBoard(game, "CS2_182", currentPlayer: true, damage: 3);
			Minion friendlyFull = PutOnBoard(game, "CS2_200", currentPlayer: true);
			Minion enemyDamaged = PutOnBoard(game, "CS2_200", currentPlayer: false, damage: 4);
			IPlayable spell = PutInHand(game, "GVG_033");

			Play(game, spell);

			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(0, friendlyDamaged.Damage);
			Assert.Equal(0, friendlyFull.Damage);
			Assert.Equal(0, enemyDamaged.Damage);
		}

		[Fact]
		public void TID_001()
		{
			Game game = CreateGame();
			Minion friendly = PutOnBoard(game, "CS2_182", currentPlayer: true);
			Minion enemyYeti = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "TID_001");

			Assert.False(spell.IsValidPlayTarget(friendly));
			Assert.False(spell.IsValidPlayTarget(game.Player1.Hero));
			Assert.Null(FindPlay(game, spell, friendly));

			Play(game, spell, enemyYeti);
			Assert.Equal(2, enemyYeti.Damage);

			IPlayable heroSpell = PutInHand(game, "TID_001");
			Play(game, heroSpell, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);

			Minion enemy1Hp = PutOnBoard(game, "CS2_231", currentPlayer: false);
			IPlayable deathSpell = PutInHand(game, "TID_001");
			Play(game, deathSpell, enemy1Hp);
			Assert.True(enemy1Hp.IsDead || !game.Player2.BoardZone.Contains(enemy1Hp));
		}

		[Fact]
		public void TRL_128()
		{
			Game game = CreateGame(p1Health: 25, p2Health: 29);
			Minion enemyDamaged = PutOnBoard(game, "CS2_182", currentPlayer: false, damage: 2);
			IPlayable spell = PutInHand(game, "TRL_128");

			Play(game, spell, game.Player1.Hero);
			Assert.Equal(28, game.Player1.Hero.Health);

			IPlayable oppSpell = PutInHand(game, "TRL_128");
			Play(game, oppSpell, game.Player2.Hero);
			Assert.Equal(30, game.Player2.Hero.Health);

			IPlayable minionSpell = PutInHand(game, "TRL_128");
			Play(game, minionSpell, enemyDamaged);
			Assert.Equal(0, enemyDamaged.Damage);
		}

		[Fact]
		public void TRL_321()
		{
			Game game = CreateGame();
			Minion undamagedMinion = PutOnBoard(game, "CS2_182", currentPlayer: false);
			Minion damagedMinion = PutOnBoard(game, "CS2_200", currentPlayer: false, damage: 1);
			IPlayable spell = PutInHand(game, "TRL_321");

			Assert.False(spell.IsValidPlayTarget(undamagedMinion));
			Assert.False(spell.IsValidPlayTarget(game.Player1.Hero));
			Assert.False(spell.IsValidPlayTarget(game.Player2.Hero));
			Assert.Null(FindPlay(game, spell, undamagedMinion));

			Assert.True(spell.IsValidPlayTarget(damagedMinion));
			Play(game, spell, damagedMinion);
			Assert.Equal(5, damagedMinion.Damage);
		}

		[Fact]
		public void UNG_030()
		{
			Game game = CreateGame(p1Health: 20, p2Health: 20);
			Minion minion = PutOnBoard(game, "CS2_182", currentPlayer: true, damage: 3);
			IPlayable spell = PutInHand(game, "UNG_030");

			Assert.False(spell.IsValidPlayTarget(game.Player1.Hero));
			Assert.False(spell.IsValidPlayTarget(game.Player2.Hero));
			Assert.Null(FindPlay(game, spell, game.Player1.Hero));

			Play(game, spell, minion);

			Assert.Equal(0, minion.Damage);
			Assert.Equal(25, game.Player1.Hero.Health);
			Assert.Equal(20, game.Player2.Hero.Health);
		}

		[Fact]
		public void UNG_817()
		{
			Game game = CreateGame(p1Health: 22, p2Health: 30);
			Minion enemy = PutOnBoard(game, "CS2_200", currentPlayer: false);
			IPlayable spell = PutInHand(game, "UNG_817");

			Assert.False(spell.IsValidPlayTarget(game.Player2.Hero));
			Assert.Null(FindPlay(game, spell, game.Player2.Hero));

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell, enemy);

			Assert.Equal(5, enemy.Damage);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(manaBefore - 3, game.CurrentPlayer.RemainingMana);

			IPlayable spell2 = PutInHand(game, "UNG_817");
			Minion enemy2 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Play(game, spell2, enemy2);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void UNG_955()
		{
			Game game = CreateGame();
			Minion m0 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Minion m1 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Minion m2 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Minion m3 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			IPlayable spell = PutInHand(game, "UNG_955");

			Play(game, spell, m1);

			Assert.Equal(15, m1.Damage);
			Assert.Equal(4, m0.Damage);
			Assert.Equal(4, m2.Damage);
			Assert.Equal(0, m3.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void VAN_CS1_112()
		{
			Game game = CreateGame(p1Health: 26, p2Health: 30);
			Minion friendly = PutOnBoard(game, "CS2_182", currentPlayer: true, damage: 3);
			Minion enemy = PutOnBoard(game, "CS2_182", currentPlayer: false, damage: 1);
			IPlayable spell = PutInHand(game, "VAN_CS1_112");

			Play(game, spell);

			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(1, friendly.Damage);

			Game emptyGame = CreateGame(p1Health: 25, p2Health: 30);
			IPlayable emptySpell = PutInHand(emptyGame, "VAN_CS1_112");
			Play(emptyGame, emptySpell);
			Assert.Equal(28, emptyGame.Player2.Hero.Health);
			Assert.Equal(27, emptyGame.Player1.Hero.Health);
		}

		[Fact]
		public void VAN_CS1_130()
		{
			Game game = CreateGame();
			Minion enemy = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "VAN_CS1_130");

			Assert.Null(FindPlay(game, spell));

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell, enemy);

			Assert.Equal(2, enemy.Damage);
			Assert.Equal(manaBefore - 1, game.CurrentPlayer.RemainingMana);

			IPlayable heroSpell = PutInHand(game, "VAN_CS1_130");
			Play(game, heroSpell, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void VAN_CS2_032()
		{
			Game game = CreateGame();
			Minion friendly = PutOnBoard(game, "CS2_182", currentPlayer: true);
			Minion enemy = PutOnBoard(game, "CS2_182", currentPlayer: false);
			IPlayable spell = PutInHand(game, "VAN_CS2_032");

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell);

			Assert.Equal(4, enemy.Damage);
			Assert.Equal(0, friendly.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(manaBefore - 7, game.CurrentPlayer.RemainingMana);
		}

		[Fact]
		public void VAN_CS2_089()
		{
			Game game = CreateGame(p1Health: 20, p2Health: 30);
			Minion friendly = PutOnBoard(game, "CS2_182", currentPlayer: true, damage: 3);
			IPlayable spell = PutInHand(game, "VAN_CS2_089");

			Assert.Null(FindPlay(game, spell));

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell, game.Player1.Hero);

			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(manaBefore - 2, game.CurrentPlayer.RemainingMana);

			IPlayable spell2 = PutInHand(game, "VAN_CS2_089");
			Play(game, spell2, friendly);
			Assert.Equal(0, friendly.Damage);
		}

		[Fact]
		public void YOP_027()
		{
			Game game = CreateGame();
			Minion m0 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Minion m1 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Minion m2 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			Minion m3 = PutOnBoard(game, "CS2_200", currentPlayer: false);
			IPlayable spell = PutInHand(game, "YOP_027");

			Assert.False(spell.IsValidPlayTarget(game.Player2.Hero));
			Assert.Null(FindPlay(game, spell, game.Player2.Hero));

			int manaBefore = game.CurrentPlayer.RemainingMana;
			Play(game, spell, m1);

			Assert.Equal(1, m1.Damage);
			Assert.Equal(2, m0.Damage);
			Assert.Equal(2, m2.Damage);
			Assert.Equal(0, m3.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(manaBefore - 2, game.CurrentPlayer.RemainingMana);
		}
	}
}
