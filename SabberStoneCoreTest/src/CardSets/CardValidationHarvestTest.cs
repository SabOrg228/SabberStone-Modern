// SPDX-License-Identifier: AGPL-3.0-or-later

using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.CardSets
{
	public class CardValidationHarvestTest
	{
		private static Game CreateGame()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;
			game.CurrentOpponent.BaseMana = 10;
			return game;
		}

		private static IPlayable PutInHand(Controller controller, string cardId)
		{
			return Entity.FromCard(controller, Cards.FromId(cardId), zone: controller.HandZone);
		}

		private static Minion PutOnBoard(Controller controller, string cardId, int damage = 0)
		{
			var minion = (Minion)Entity.FromCard(controller, Cards.FromId(cardId), zone: controller.BoardZone);
			minion.Damage = damage;
			return minion;
		}

		private static bool PlayMinion(Game game, IPlayable source, ICharacter target = null)
		{
			return target == null
				? game.Process(PlayCardTask.Minion(game.CurrentPlayer, source))
				: game.Process(PlayCardTask.MinionTarget(game.CurrentPlayer, source, target));
		}

		[Fact]
		public void GVG_008_Lightbomb_DamagesEachMinionEqualToItsAttack()
		{
			var game = CreateGame();
			Minion friendly = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemy = PutOnBoard(game.CurrentOpponent, "CS2_200");
			IPlayable lightbomb = PutInHand(game.CurrentPlayer, "GVG_008");

			Assert.True(game.Process(PlayCardTask.Spell(game.CurrentPlayer, lightbomb)));

			Assert.Equal(4, friendly.Damage);
			Assert.Equal(6, enemy.Damage);
			Assert.Contains(friendly, game.CurrentPlayer.BoardZone);
			Assert.Contains(enemy, game.CurrentOpponent.BoardZone);
		}

		[Fact]
		public void GVG_048_MetaltoothLeaper_BuffsOtherFriendlyMechsOnly()
		{
			var game = CreateGame();
			Minion friendlyMech = PutOnBoard(game.CurrentPlayer, "GVG_058");
			Minion friendlyNonMech = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemyMech = PutOnBoard(game.CurrentOpponent, "GVG_058");
			IPlayable leaper = PutInHand(game.CurrentPlayer, "GVG_048");

			Assert.True(PlayMinion(game, leaper));

			Minion source = (Minion)leaper;
			Assert.Equal(4, friendlyMech.AttackDamage);
			Assert.Equal(4, friendlyNonMech.AttackDamage);
			Assert.Equal(2, enemyMech.AttackDamage);
			Assert.Equal(3, source.AttackDamage);
		}

		[Fact]
		public void GVG_052_Crush_DestroysTargetAndReducesCostForDamagedFriendlyMinion()
		{
			var game = CreateGame();
			Minion friendly = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemy = PutOnBoard(game.CurrentOpponent, "CS2_182");
			Spell crush = (Spell)PutInHand(game.CurrentPlayer, "GVG_052");
			Assert.Equal(7, crush.Cost);

			friendly.Damage = 1;
			game.AuraUpdate();
			Assert.Equal(3, crush.Cost);
			friendly.Damage = 0;
			game.AuraUpdate();
			Assert.Equal(7, crush.Cost);
			friendly.Damage = 1;
			game.AuraUpdate();
			Assert.Equal(3, crush.Cost);

			Assert.True(game.Process(PlayCardTask.SpellTarget(game.CurrentPlayer, crush, enemy)));
			Assert.True(enemy.IsDead);
		}

		[Fact]
		public void GVG_055_ScrewjankClunker_BuffsChosenFriendlyMech()
		{
			var game = CreateGame();
			Minion friendlyMech = PutOnBoard(game.CurrentPlayer, "GVG_058");
			Minion friendlyNonMech = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemyMech = PutOnBoard(game.CurrentOpponent, "GVG_058");
			IPlayable clunker = PutInHand(game.CurrentPlayer, "GVG_055");

			Assert.False(PlayMinion(game, clunker, friendlyNonMech));
			Assert.False(PlayMinion(game, clunker, enemyMech));
			Assert.Equal(2, friendlyMech.AttackDamage);
			Assert.Equal(2, friendlyMech.Health);
			Assert.Equal(4, friendlyNonMech.AttackDamage);
			Assert.Equal(2, enemyMech.AttackDamage);

			Assert.True(PlayMinion(game, clunker, friendlyMech));
			Assert.Equal(4, friendlyMech.AttackDamage);
			Assert.Equal(4, friendlyMech.Health);
		}

		[Fact]
		public void GVG_057_SealOfLight_HealsHeroAndGrantsAttackThisTurn()
		{
			var game = CreateGame();
			game.CurrentPlayer.Hero.Damage = 10;
			IPlayable seal = PutInHand(game.CurrentPlayer, "GVG_057");

			Assert.True(game.Process(PlayCardTask.Spell(game.CurrentPlayer, seal)));

			Assert.Equal(6, game.CurrentPlayer.Hero.Damage);
			Assert.Equal(2, game.CurrentPlayer.Hero.AttackDamage);
			game.EndTurn();
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void GVG_060_Quartermaster_BuffsSilverHandRecruitsOnly()
		{
			var game = CreateGame();
			Minion friendlyRecruit = PutOnBoard(game.CurrentPlayer, "CS2_101t");
			Minion friendlyOther = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemyRecruit = PutOnBoard(game.CurrentOpponent, "CS2_101t");
			IPlayable quartermaster = PutInHand(game.CurrentPlayer, "GVG_060");

			Assert.True(PlayMinion(game, quartermaster));

			Assert.Equal(3, friendlyRecruit.AttackDamage);
			Assert.Equal(3, friendlyRecruit.Health);
			Assert.Equal(4, friendlyOther.AttackDamage);
			Assert.Equal(5, friendlyOther.Health);
			Assert.Equal(1, enemyRecruit.AttackDamage);
			Assert.Equal(1, enemyRecruit.Health);
		}

		[Fact]
		public void GVG_069_AntiqueHealbot_HealsItsControllerHero()
		{
			var game = CreateGame();
			game.CurrentPlayer.Hero.Damage = 10;
			game.CurrentOpponent.Hero.Damage = 10;
			IPlayable healbot = PutInHand(game.CurrentPlayer, "GVG_069");

			Assert.True(PlayMinion(game, healbot));

			Assert.Equal(2, game.CurrentPlayer.Hero.Damage);
			Assert.Equal(10, game.CurrentOpponent.Hero.Damage);
		}

		[Fact]
		public void GVG_083_UpgradedRepairBot_GrantsHealthToFriendlyMech()
		{
			var game = CreateGame();
			Minion friendlyMech = PutOnBoard(game.CurrentPlayer, "GVG_058");
			Minion friendlyNonMech = PutOnBoard(game.CurrentPlayer, "CS2_182");
			IPlayable repairBot = PutInHand(game.CurrentPlayer, "GVG_083");

			Assert.False(PlayMinion(game, repairBot, friendlyNonMech));
			Assert.Equal(2, friendlyMech.Health);
			Assert.True(PlayMinion(game, repairBot, friendlyMech));

			Assert.Equal(2, friendlyMech.AttackDamage);
			Assert.Equal(6, friendlyMech.Health);
			Assert.Equal(5, friendlyNonMech.Health);
		}

		[Fact]
		public void CS2_181_InjuredBlademaster_TakesFourBattlecryDamage()
		{
			var game = CreateGame();
			IPlayable blademaster = PutInHand(game.CurrentPlayer, "CS2_181");

			Assert.True(PlayMinion(game, blademaster));

			Minion source = (Minion)blademaster;
			Assert.Equal(4, source.Damage);
			Assert.Equal(3, source.Health);
			Assert.Contains(source, game.CurrentPlayer.BoardZone);
		}

		[Fact]
		public void CS2_203_IronbeakOwl_SilencesSelectedMinion()
		{
			var game = CreateGame();
			Minion target = PutOnBoard(game.CurrentOpponent, "CS2_179");
			IPlayable owl = PutInHand(game.CurrentPlayer, "CS2_203");
			Assert.True(target.HasTaunt);

			Assert.True(PlayMinion(game, owl, target));

			Assert.False(target.HasTaunt);
			Assert.False(target.HasDeathrattle);
			Assert.Equal(target.Card.ATK, target.AttackDamage);
		}

		[Fact]
		public void EX1_043_TwilightDrake_GainsHealthPerRemainingHandCard()
		{
			var game = CreateGame();
			PutInHand(game.CurrentPlayer, "CS2_182");
			PutInHand(game.CurrentPlayer, "CS2_200");
			PutInHand(game.CurrentPlayer, "CS2_182");
			IPlayable drake = PutInHand(game.CurrentPlayer, "EX1_043");

			Assert.True(PlayMinion(game, drake));

			Minion source = (Minion)drake;
			Assert.Equal(game.CurrentPlayer.HandZone.Count, source.BaseHealth - source.Card.Health);
			Assert.Equal(game.CurrentPlayer.HandZone.Count, source.Health - source.Card.Health);
		}

		[Fact]
		public void EX1_046_DarkIronDwarf_GivesTargetAttackUntilTurnEnds()
		{
			var game = CreateGame();
			Minion target = PutOnBoard(game.CurrentPlayer, "CS2_182");
			IPlayable dwarf = PutInHand(game.CurrentPlayer, "EX1_046");
			Assert.Equal(4, target.AttackDamage);

			Assert.True(PlayMinion(game, dwarf, target));
			Assert.Equal(6, target.AttackDamage);
			game.EndTurn();
			Assert.Equal(4, target.AttackDamage);
		}

		[Fact]
		public void EX1_091_CabalShadowPriest_TakesControlAtAttackThreshold()
		{
			var game = CreateGame();
			Minion validTarget = PutOnBoard(game.CurrentOpponent, "CS2_168");
			Minion invalidTarget = PutOnBoard(game.CurrentOpponent, "CS2_182");
			IPlayable priest = PutInHand(game.CurrentPlayer, "EX1_091");

			Assert.False(priest.IsValidPlayTarget(invalidTarget));
			Assert.True(priest.IsValidPlayTarget(validTarget));
			Assert.True(PlayMinion(game, priest, validTarget));

			Assert.Same(game.CurrentPlayer, validTarget.Controller);
			Assert.Contains(validTarget, game.CurrentPlayer.BoardZone);
			Assert.DoesNotContain(validTarget, game.CurrentOpponent.BoardZone);
			Assert.Same(game.CurrentOpponent, invalidTarget.Controller);
		}

		[Fact]
		public void EX1_103_ColdlightSeer_BuffsOtherFriendlyMurlocsOnly()
		{
			var game = CreateGame();
			Minion friendlyMurloc = PutOnBoard(game.CurrentPlayer, "CS2_168");
			Minion friendlyNonMurloc = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemyMurloc = PutOnBoard(game.CurrentOpponent, "CS2_168");
			IPlayable seer = PutInHand(game.CurrentPlayer, "EX1_103");

			Assert.True(PlayMinion(game, seer));

			Minion source = (Minion)seer;
			Assert.Equal(3, friendlyMurloc.Health);
			Assert.Equal(5, friendlyNonMurloc.Health);
			Assert.Equal(1, enemyMurloc.Health);
			Assert.Equal(source.Card.Health, source.Health);
		}

		[Fact]
		public void EX1_183_GiftOfTheWild_BuffsAndTauntsFriendlyMinions()
		{
			var game = CreateGame();
			Minion friendly = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion enemy = PutOnBoard(game.CurrentOpponent, "CS2_200");
			IPlayable gift = PutInHand(game.CurrentPlayer, "EX1_183");

			Assert.True(game.Process(PlayCardTask.Spell(game.CurrentPlayer, gift)));

			Assert.Equal(6, friendly.AttackDamage);
			Assert.Equal(7, friendly.Health);
			Assert.True(friendly.HasTaunt);
			Assert.Equal(6, enemy.AttackDamage);
			Assert.Equal(7, enemy.Health);
			Assert.False(enemy.HasTaunt);
		}

		[Fact]
		public void EX1_245_EarthShock_SilencesBeforeDamage()
		{
			var game = CreateGame();
			Minion target = PutOnBoard(game.CurrentOpponent, "EX1_029");
			IPlayable earthShock = PutInHand(game.CurrentPlayer, "EX1_245");
			int handCountBefore = game.CurrentPlayer.HandZone.Count;
			int heroDamageBefore = game.CurrentOpponent.Hero.Damage;
			Assert.True(target.HasDeathrattle);

			Assert.True(game.Process(PlayCardTask.SpellTarget(game.CurrentPlayer, earthShock, target)));

			Assert.True(target.IsDead);
			Assert.DoesNotContain(target, game.CurrentOpponent.BoardZone);
			Assert.Equal(heroDamageBefore, game.CurrentOpponent.Hero.Damage);
			Assert.Equal(handCountBefore - 1, game.CurrentPlayer.HandZone.Count);
		}

		[Fact]
		public void EX1_283_FrostElemental_FreezesSelectedCharacter()
		{
			var game = CreateGame();
			Minion target = PutOnBoard(game.CurrentOpponent, "CS2_182");
			IPlayable frostElemental = PutInHand(game.CurrentPlayer, "EX1_283");

			Assert.True(PlayMinion(game, frostElemental, target));

			Assert.True(target.IsFrozen);
		}

		[Fact]
		public void EX1_313_PitLord_DamagesItsControllerHero()
		{
			var game = CreateGame();
			game.CurrentPlayer.Hero.Damage = 2;
			IPlayable pitLord = PutInHand(game.CurrentPlayer, "EX1_313");

			Assert.True(PlayMinion(game, pitLord));

			Assert.Equal(7, game.CurrentPlayer.Hero.Damage);
			Assert.Equal(0, game.CurrentOpponent.Hero.Damage);
		}

		[Fact]
		public void EX1_583_PriestessOfElune_HealsItsControllerHero()
		{
			var game = CreateGame();
			game.CurrentPlayer.Hero.Damage = 10;
			IPlayable priestess = PutInHand(game.CurrentPlayer, "EX1_583");

			Assert.True(PlayMinion(game, priestess));

			Assert.Equal(6, game.CurrentPlayer.Hero.Damage);
		}

		[Fact]
		public void EX1_619_Equality_SetsAllMinionsHealthToOne()
		{
			var game = CreateGame();
			Minion friendly = PutOnBoard(game.CurrentPlayer, "CS2_182");
			Minion damagedEnemy = PutOnBoard(game.CurrentOpponent, "CS2_182", damage: 4);
			IPlayable equality = PutInHand(game.CurrentPlayer, "EX1_619");
			Assert.True(equality.Card.Implemented, "Equality must resolve to its active PowerTask definition.");
			Assert.True(equality.IsPlayableByPlayer, "Equality must be payable by the current player.");
			Assert.True(equality.IsPlayableByCardReq, "Equality must satisfy its card play requirements.");
			Assert.True(equality.IsValidPlayTarget(null), "Equality must be playable without a target.");

			Assert.True(game.Process(PlayCardTask.Spell(game.CurrentPlayer, equality)));

			Assert.Equal(1, friendly.Health);
			Assert.Equal(1, friendly.BaseHealth);
			Assert.False(damagedEnemy.IsDead);
			Assert.Contains(damagedEnemy, game.CurrentOpponent.BoardZone);
			Assert.Equal(1, damagedEnemy.Health);
			Assert.Equal(1, damagedEnemy.BaseHealth);
			Assert.Equal(0, damagedEnemy.Damage);
		}
	}
}
