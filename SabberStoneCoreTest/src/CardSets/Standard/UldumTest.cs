// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.CardSets.Undefined
{
	/// <summary>
	/// Per-root behavioral acceptance tests for the frozen Uldum pilot.
	/// Every test enters through the public play/death/turn path and observes
	/// state changes that are independent of the implementation expression.
	/// </summary>
	public sealed class UldumTest
	{
		[Fact]
		public void SandstormElemental_ULD_158()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion firstEnemy = AddBoardMinion(controller.Opponent, "CS2_182");
			Minion secondEnemy = AddBoardMinion(controller.Opponent, "CS2_200");
			int firstHealth = firstEnemy.Health;
			int secondHealth = secondEnemy.Health;

			Minion elemental = PlayRoot(game, "ULD_158");

			Assert.Equal(firstHealth - 1, firstEnemy.Health);
			Assert.Equal(secondHealth - 1, secondEnemy.Health);
			Assert.Equal(1, controller.OverloadOwed);
			Assert.Equal(2, elemental.Health);
		}

		[Fact]
		public void SerpentEgg_ULD_174()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion egg = PlayRoot(game, "ULD_174");

			egg.Kill();

			Minion serpent = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "ULD_174t");
			Assert.Equal(3, serpent.AttackDamage);
			Assert.Equal(4, serpent.Health);
		}

		[Fact]
		public void AnubisathWarbringer_ULD_183()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion handMinion = (Minion)Generic.DrawCard(controller, Cards.FromName("Murloc Raider"));
			int attackBefore = handMinion.AttackDamage;
			int healthBefore = handMinion.Health;
			Minion warbringer = PlayRoot(game, "ULD_183");

			warbringer.Kill();

			Assert.Equal(attackBefore + 3, handMinion.AttackDamage);
			Assert.Equal(healthBefore + 3, handMinion.Health);
		}

		[Fact]
		public void KoboldSandtrooper_ULD_184()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");
			int enemyHealth = enemy.Health;
			int heroHealth = controller.Opponent.Hero.Health;
			Minion sandtrooper = PlayRoot(game, "ULD_184");

			sandtrooper.Kill();

			Assert.Equal(heroHealth - 3, controller.Opponent.Hero.Health);
			Assert.Equal(enemyHealth, enemy.Health);
		}

		[Fact]
		public void TempleBerserker_ULD_185()
		{
			Game game = CreateGame();
			Minion berserker = PlayRoot(game, "ULD_185");

			berserker.Damage = 1;
			game.AuraUpdate();
			Assert.Equal(3, berserker.AttackDamage);

			berserker.Damage = 0;
			game.AuraUpdate();
			Assert.Equal(1, berserker.AttackDamage);

			berserker.Damage = berserker.Health;
			game.DeathProcessingAndAuraUpdate();
			Minion reborn = Assert.Single(game.CurrentPlayer.BoardZone);
			Assert.Equal("ULD_185", reborn.Card.Id);
			Assert.Equal(1, reborn.Health);
		}

		[Fact]
		public void FacelessLurker_ULD_189()
		{
			Game game = CreateGame();
			Minion lurker = PlayRoot(game, "ULD_189");

			Assert.True(lurker.HasTaunt);
			Assert.Equal(6, lurker.Health);
		}

		[Fact]
		public void PitCrocolisk_ULD_190()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion target = AddBoardMinion(controller.Opponent, "CS2_182");
			int healthBefore = target.Health;

			PlayRoot(game, "ULD_190", target);

			Assert.Equal(healthBefore - 5, target.Health);
		}

		[Fact]
		public void BeamingSidekick_ULD_191()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion target = AddBoardMinion(controller, "CS2_182");
			int healthBefore = target.Health;
			int attackBefore = target.AttackDamage;

			PlayRoot(game, "ULD_191", target);

			Assert.Equal(healthBefore + 2, target.Health);
			Assert.Equal(attackBefore, target.AttackDamage);
		}

		[Fact]
		public void NefersetRitualist_ULD_196()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion left = AddBoardMinion(controller, "CS2_182");
			Minion right = AddBoardMinion(controller, "CS2_182");
			left.Damage = 1;
			right.Damage = 1;
			int leftFullHealth = left.Card.Health;
			int rightFullHealth = right.Card.Health;
			game.AuraUpdate();

			Minion ritualist = PlayRoot(game, "ULD_196", zonePosition: 1);

			Assert.Equal(leftFullHealth, left.Health);
			Assert.Equal(rightFullHealth, right.Health);
			Assert.Equal(ritualist.Card.Health, ritualist.Health);
		}

		[Fact]
		public void QuicksandElemental_ULD_197()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion firstEnemy = AddBoardMinion(controller.Opponent, "CS2_182");
			Minion secondEnemy = AddBoardMinion(controller.Opponent, "CS2_200");
			int firstAttack = firstEnemy.AttackDamage;
			int secondAttack = secondEnemy.AttackDamage;

			PlayRoot(game, "ULD_197");

			Assert.Equal(firstAttack - 2, firstEnemy.AttackDamage);
			Assert.Equal(secondAttack - 2, secondEnemy.AttackDamage);
			game.EndTurn();
			Assert.Equal(firstAttack, firstEnemy.AttackDamage);
			Assert.Equal(secondAttack, secondEnemy.AttackDamage);
		}

		[Fact]
		public void KhartutDefender_ULD_208()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			controller.Hero.Damage = 10;
			Minion defender = PlayRoot(game, "ULD_208");
			int firstDeathHealth = controller.Hero.Health;

			defender.Kill();

			Assert.Equal(firstDeathHealth + 3, controller.Hero.Health);
			Minion reborn = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "ULD_208");
			Assert.Equal(1, reborn.Health);

			reborn.Kill();

			Assert.Equal(firstDeathHealth + 6, controller.Hero.Health);
			Assert.Empty(controller.BoardZone);
		}

		[Fact]
		public void WrappedGolem_ULD_215()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			PlayRoot(game, "ULD_215");

			game.EndTurn();

			Minion scarab = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "ULD_215t");
			Assert.Equal(1, scarab.AttackDamage);
			Assert.Equal(1, scarab.Health);
			Assert.True(scarab.HasTaunt);
		}

		[Fact]
		public void InfestedGoblin_ULD_250()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			int handBefore = controller.HandZone.Count;
			Minion goblin = PlayRoot(game, "ULD_250");

			goblin.Kill();

			Assert.Equal(handBefore + 2, controller.HandZone.Count);
			Assert.Equal(2, controller.HandZone.Count(card => card.Card.Id == "ULD_215t"));
		}

		[Fact]
		public void TombWarden_ULD_253()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayRoot(game, "ULD_253");

			Minion[] wardens = controller.BoardZone.Where(minion => minion.Card.Id == "ULD_253").ToArray();
			Assert.Equal(2, wardens.Length);
			Assert.All(wardens, minion => Assert.True(minion.HasTaunt));
		}

		[Fact]
		public void InjuredTolvir_ULD_271()
		{
			Game game = CreateGame();

			Minion tolvir = PlayRoot(game, "ULD_271");

			Assert.True(tolvir.HasTaunt);
			Assert.Equal(3, tolvir.Health);
		}

		[Fact]
		public void SalhetsPride_ULD_438()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			ReplaceDeck(controller, "CS2_168", "CS2_029", "CS2_168");
			int minionsInHandBefore = controller.HandZone.Count(card => card.Card.Id == "CS2_168");
			Minion pride = PlayRoot(game, "ULD_438");

			pride.Kill();

			Assert.Equal(minionsInHandBefore + 2, controller.HandZone.Count(card => card.Card.Id == "CS2_168"));
			Assert.Contains(controller.DeckZone, card => card.Card.Id == "CS2_029");
		}

		[Fact]
		public void SandwaspQueen_ULD_439()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			int waspsBefore = controller.HandZone.Count(card => card.Card.Id == "ULD_439t");

			PlayRoot(game, "ULD_439");

			Assert.Equal(waspsBefore + 2, controller.HandZone.Count(card => card.Card.Id == "ULD_439t"));
		}

		[Fact]
		public void BugCollector_ULD_712()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayRoot(game, "ULD_712");

			Minion locust = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "ULD_430t");
			Assert.Equal(1, locust.AttackDamage);
			Assert.Equal(1, locust.Health);
			Assert.True(locust.IsRush);
		}

		[Fact]
		public void DesertHare_ULD_719()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			Minion source = PlayRoot(game, "ULD_719");

			Minion[] hares = controller.BoardZone
				.Where(minion => minion.Card.Id == "ULD_719" && minion != source)
				.ToArray();
			Assert.Equal(2, hares.Length);
			Assert.Contains(source, controller.BoardZone);
			Assert.All(hares, hare =>
			{
				Assert.Equal(1, hare.AttackDamage);
				Assert.Equal(1, hare.Health);
			});
		}

		[Fact]
		public void BloodswornMercenary_ULD_720()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion damaged = AddBoardMinion(controller, "CS2_182");
			Minion undamaged = AddBoardMinion(controller, "CS2_182");
			damaged.Damage = 1;
			game.AuraUpdate();

			IPlayable mercenary = Generic.DrawCard(controller, Cards.FromId("ULD_720"));
			mercenary.Cost = 0;
			var options = controller.Options()
				.OfType<PlayCardTask>()
				.Where(option => option.Source != null && option.Source.Id == mercenary.Id)
				.ToArray();

			Assert.Contains(options, option => option.Target == damaged);
			Assert.DoesNotContain(options, option => option.Target == undamaged);
			Assert.True(game.Process(PlayCardTask.MinionTarget(controller, mercenary, damaged)));
			Assert.Equal(3, controller.BoardZone.Count(minion => minion.Card.Id == "CS2_182"));
			Assert.Equal(1, damaged.Damage);
		}

		[Fact]
		public void UnimplementedUldumRoot_IsNotExposedAsLegalOption()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			// Keep checking fail-closed option enumeration with an unimplemented minion token.
			IPlayable unimplemented = Generic.DrawCard(controller, Cards.FromId("BAR_060t"));
			unimplemented.Cost = 0;

			Assert.False(unimplemented.Card.Implemented);
			Assert.DoesNotContain(
				controller.Options(),
				option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				          option.Source != null &&
				          option.Source.Id == unimplemented.Id);
		}

		[Fact]
		public void PharaohsBlessing_ULD_143()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion target = AddBoardMinion(controller, "CS2_182");
			int attackBefore = target.AttackDamage;
			int healthBefore = target.Health;

			PlayCard(game, "ULD_143", target);

			Assert.Equal(attackBefore + 4, target.AttackDamage);
			Assert.Equal(healthBefore + 4, target.Health);
			Assert.True(target.HasDivineShield);
			Assert.True(target.HasTaunt);
		}

		[Fact]
		public void NefersetThrasher_ULD_161()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion thrasher = PlayRoot(game, "ULD_161");
			int heroHealthBefore = controller.Hero.Health;
			game.EndTurn();
			game.EndTurn();

			Assert.True(game.Process(MinionAttackTask.Any(controller, thrasher, controller.Opponent.Hero)));

			Assert.Equal(heroHealthBefore - 3, controller.Hero.Health);
		}

		[Fact]
		public void TotemicSurge_ULD_171()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion totem = AddBoardMinion(controller, "CS2_050");
			Minion nonTotem = AddBoardMinion(controller, "CS2_182");
			int totemAttackBefore = totem.AttackDamage;
			int nonTotemAttackBefore = nonTotem.AttackDamage;
			game.AuraUpdate();

			PlayCard(game, "ULD_171");

			Assert.Equal(totemAttackBefore + 2, totem.AttackDamage);
			Assert.Equal(nonTotemAttackBefore, nonTotem.AttackDamage);
		}

		[Fact]
		public void Octosari_ULD_177()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			while (controller.HandZone.Count > 0)
				controller.HandZone.Remove(0);
			ReplaceDeck(controller, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			Minion octosari = PlayRoot(game, "ULD_177");

			octosari.Kill();

			Assert.Equal(8, controller.HandZone.Count);
			Assert.Empty(controller.DeckZone);
		}

		[Fact]
		public void PhalanxCommander_ULD_179()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion firstTaunt = AddBoardMinion(controller, "CS2_179");
			int firstAttackBefore = firstTaunt.AttackDamage;
			game.AuraUpdate();

			PlayRoot(game, "ULD_179");

			Assert.Equal(firstAttackBefore + 2, firstTaunt.AttackDamage);

			Minion secondTaunt = AddBoardMinion(controller, "CS2_179");
			int secondAttackBefore = secondTaunt.AttackDamage;
			game.AuraUpdate();

			Assert.Equal(secondAttackBefore + 2, secondTaunt.AttackDamage);
		}

		[Fact]
		public void Earthquake_ULD_181()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			AddBoardMinion(controller, "CS2_200");
			AddBoardMinion(controller.Opponent, "CS2_200");
			game.AuraUpdate();

			PlayCard(game, "ULD_181");

			Assert.Empty(controller.BoardZone);
			Assert.Empty(controller.Opponent.BoardZone);
		}

		[Fact]
		public void ArcaneFlakmage_ULD_240()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");
			int enemyHealthBefore = enemy.Health;
			PlayRoot(game, "ULD_240");

			PlayCard(game, "EX1_289");

			Assert.Equal(enemyHealthBefore - 2, enemy.Health);
			Assert.Single(controller.SecretZone);
		}

		[Fact]
		public void IntoTheFray_ULD_256()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion taunt = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_179"));
			Minion nonTaunt = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_182"));
			int tauntAttackBefore = taunt.AttackDamage;
			int tauntHealthBefore = taunt.Health;
			int nonTauntAttackBefore = nonTaunt.AttackDamage;
			int nonTauntHealthBefore = nonTaunt.Health;

			PlayCard(game, "ULD_256");

			Assert.Equal(tauntAttackBefore + 2, taunt.AttackDamage);
			Assert.Equal(tauntHealthBefore + 2, taunt.Health);
			Assert.Equal(nonTauntAttackBefore, nonTaunt.AttackDamage);
			Assert.Equal(nonTauntHealthBefore, nonTaunt.Health);
		}

		[Fact]
		public void SandhoofWaterbearer_ULD_270()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion damaged = AddBoardMinion(controller, "CS2_182");
			damaged.Damage = 1;
			int fullHealth = damaged.Card.Health;
			game.AuraUpdate();
			PlayRoot(game, "ULD_270");

			game.EndTurn();

			Assert.Equal(fullHealth, damaged.Health);
		}

		[Fact]
		public void HolyRipple_ULD_272()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion friendly = AddBoardMinion(controller, "CS2_182");
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");
			friendly.Damage = 2;
			controller.Hero.Damage = 2;
			controller.Opponent.Hero.Damage = 2;
			int friendlyHealthBefore = friendly.Health;
			int enemyHealthBefore = enemy.Health;
			int heroHealthBefore = controller.Hero.Health;
			int enemyHeroHealthBefore = controller.Opponent.Hero.Health;
			game.AuraUpdate();

			PlayCard(game, "ULD_272");

			Assert.Equal(friendlyHealthBefore + 1, friendly.Health);
			Assert.Equal(enemyHealthBefore - 1, enemy.Health);
			Assert.Equal(heroHealthBefore + 1, controller.Hero.Health);
			Assert.Equal(enemyHeroHealthBefore - 1, controller.Opponent.Hero.Health);
		}

		[Fact]
		public void Overflow_ULD_273()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			while (controller.HandZone.Count > 0)
				controller.HandZone.Remove(0);
			ReplaceDeck(controller, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			Minion friendly = AddBoardMinion(controller, "CS2_182");
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");
			friendly.Damage = 2;
			enemy.Damage = 2;
			controller.Hero.Damage = 2;
			controller.Opponent.Hero.Damage = 2;
			game.AuraUpdate();

			PlayCard(game, "ULD_273");

			Assert.Equal(friendly.Card.Health, friendly.Health);
			Assert.Equal(enemy.Card.Health, enemy.Health);
			Assert.Equal(controller.Hero.Card.Health, controller.Hero.Health);
			Assert.Equal(controller.Opponent.Hero.Card.Health, controller.Opponent.Hero.Health);
			Assert.Equal(5, controller.HandZone.Count);
			Assert.Empty(controller.DeckZone);
		}

		[Fact]
		public void HookedScimitar_ULD_285()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayCard(game, "CS2_182");
			PlayCard(game, "ULD_285");

			Assert.NotNull(controller.Hero.Weapon);
			Assert.Equal(4, controller.Hero.Weapon.AttackDamage);
		}

		[Fact]
		public void CloudPrince_ULD_293()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_200");
			int enemyHealthBefore = enemy.Health;

			PlayCard(game, "EX1_289");
			PlayRoot(game, "ULD_293", enemy);

			Assert.Equal(enemyHealthBefore - 6, enemy.Health);
		}

		[Fact]
		public void NagaSandWitch_ULD_435()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			IPlayable frostbolt = Generic.DrawCard(controller, Cards.FromId("CS2_024"));
			IPlayable arcaneIntellect = Generic.DrawCard(controller, Cards.FromId("CS2_023"));
			Minion nonSpell = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_182"));
			int nonSpellCost = nonSpell.Cost;

			PlayRoot(game, "ULD_435");

			Assert.Equal(5, frostbolt.Cost);
			Assert.Equal(5, arcaneIntellect.Cost);
			Assert.Equal(nonSpellCost, nonSpell.Cost);
		}

		[Fact]
		public void PlagueOfWrath_ULD_707()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion damagedFriendly = AddBoardMinion(controller, "CS2_182");
			Minion undamagedFriendly = AddBoardMinion(controller, "CS2_200");
			Minion damagedEnemy = AddBoardMinion(controller.Opponent, "CS2_182");
			Minion undamagedEnemy = AddBoardMinion(controller.Opponent, "CS2_200");
			damagedFriendly.Damage = 1;
			damagedEnemy.Damage = 1;
			game.AuraUpdate();

			PlayCard(game, "ULD_707");

			Assert.DoesNotContain(damagedFriendly, controller.BoardZone);
			Assert.DoesNotContain(damagedEnemy, controller.Opponent.BoardZone);
			Assert.Contains(undamagedFriendly, controller.BoardZone);
			Assert.Contains(undamagedEnemy, controller.Opponent.BoardZone);
		}

		[Fact]
		public void Penance_ULD_714()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_200");
			controller.Hero.Damage = 10;
			int enemyHealthBefore = enemy.Health;
			int heroHealthBefore = controller.Hero.Health;
			game.AuraUpdate();

			PlayCard(game, "ULD_714", enemy);

			Assert.Equal(enemyHealthBefore - 3, enemy.Health);
			Assert.Equal(heroHealthBefore + 3, controller.Hero.Health);
		}

		[Fact]
		public void PlagueOfDeath_ULD_718()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			AddBoardMinion(controller, "ULD_174");
			AddBoardMinion(controller.Opponent, "CS2_182");
			game.AuraUpdate();

			PlayCard(game, "ULD_718");

			Assert.Empty(controller.BoardZone);
			Assert.Empty(controller.Opponent.BoardZone);
			Assert.DoesNotContain(controller.BoardZone, minion => minion.Card.Id == "ULD_174t");
		}

		[Fact]
		public void Subdue_ULD_728()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion target = AddBoardMinion(controller.Opponent, "CS2_200");

			PlayCard(game, "ULD_728", target);

			Assert.Equal(1, target.AttackDamage);
			Assert.Equal(1, target.Health);
		}

		[Fact]
		public void BrazenZealot_ULD_145()
		{
			Game game = CreateGame();
			Minion zealot = PlayRoot(game, "ULD_145");
			int attackBefore = zealot.AttackDamage;

			PlayCard(game, "CS2_172");

			Assert.Equal(attackBefore + 1, zealot.AttackDamage);
		}

		[Fact]
		public void HyenaAlpha_ULD_154()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayCard(game, "EX1_289");
			PlayRoot(game, "ULD_154");

			Assert.Equal(2, controller.BoardZone.Count(minion => minion.Card.Id == "ULD_154t"));
		}

		[Fact]
		public void EvilRecruiter_ULD_162()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion lackey = AddBoardMinion(controller, "DAL_613");

			PlayRoot(game, "ULD_162", lackey);

			Assert.DoesNotContain(lackey, controller.BoardZone);
			Minion demon = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "ULD_162t");
			Assert.Equal(5, demon.AttackDamage);
			Assert.Equal(5, demon.Health);
		}

		[Fact]
		public void WeaponizedWasp_ULD_170()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			AddBoardMinion(controller, "DAL_613");
			int heroHealthBefore = controller.Opponent.Hero.Health;

			SabberStoneCoreTest.CardSets.Standard.CardPlayTestHelper.PlayFromHand(game, "ULD_170", controller.Opponent.Hero);

			Assert.Equal(heroHealthBefore - 3, controller.Opponent.Hero.Health);
		}

		[Fact]
		public void FlameWard_ULD_239()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayCard(game, "ULD_239");
			game.EndTurn();
			Minion attacker = AddBoardMinion(controller.Opponent, "CS2_182");
			Minion secondEnemy = AddBoardMinion(controller.Opponent, "CS2_200");
			int attackerHealthBefore = attacker.Health;
			int secondHealthBefore = secondEnemy.Health;

			Assert.True(game.Process(MinionAttackTask.Any(
				controller.Opponent, attacker, controller.Hero, true)));

			Assert.Equal(attackerHealthBefore - 3, attacker.Health);
			Assert.Equal(secondHealthBefore - 3, secondEnemy.Health);
			Assert.Empty(controller.SecretZone);
		}

		[Fact]
		public void Armagedillo_ULD_258()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion taunt = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_179"));
			Minion nonTaunt = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_182"));
			int tauntAttackBefore = taunt.AttackDamage;
			int tauntHealthBefore = taunt.Health;
			int nonTauntAttackBefore = nonTaunt.AttackDamage;
			int nonTauntHealthBefore = nonTaunt.Health;

			PlayRoot(game, "ULD_258");
			game.EndTurn();

			Assert.Equal(tauntAttackBefore + 2, taunt.AttackDamage);
			Assert.Equal(tauntHealthBefore + 2, taunt.Health);
			Assert.Equal(nonTauntAttackBefore, nonTaunt.AttackDamage);
			Assert.Equal(nonTauntHealthBefore, nonTaunt.Health);
		}

		[Fact]
		public void ScarletWebweaver_ULD_410()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			foreach (IPlayable initialCard in controller.HandZone.ToList())
				Generic.DiscardBlock(controller, initialCard);

			Minion beast = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_172"));
			Minion nonBeast = (Minion)Generic.DrawCard(controller, Cards.FromId("CS2_182"));
			int nonBeastCost = nonBeast.Cost;

			PlayRoot(game, "ULD_410");

			Assert.Equal(0, beast.Cost);
			Assert.Equal(nonBeastCost, nonBeast.Cost);
		}

		[Fact]
		public void SplittingAxe_ULD_413()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			AddBoardMinion(controller, "CS2_050");
			AddBoardMinion(controller, "CS2_182");

			PlayCard(game, "ULD_413");

			Assert.Equal(2, controller.BoardZone.Count(minion => minion.Card.Id == "CS2_050"));
			Assert.Single(controller.BoardZone, minion => minion.Card.Id == "CS2_182");
		}

		[Fact]
		public void DesertSpear_ULD_430()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayCard(game, "ULD_430");
			Assert.True(game.Process(HeroAttackTask.Any(
				controller, controller.Opponent.Hero, true)));

			Minion locust = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "ULD_430t");
			Assert.True(locust.IsRush);
		}

		[Fact]
		public void ArmoredGoon_ULD_709()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayRoot(game, "ULD_709");
			PlayCard(game, "CS2_106");
			Assert.True(game.Process(HeroAttackTask.Any(
				controller, controller.Opponent.Hero, true)));

			Assert.Equal(5, controller.Hero.Armor);
		}

		[Fact]
		public void SwarmOfLocusts_ULD_713()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;

			PlayCard(game, "ULD_713");

			Assert.Equal(7, controller.BoardZone.Count(minion => minion.Card.Id == "ULD_430t"));
			Assert.All(
				controller.BoardZone.Where(minion => minion.Card.Id == "ULD_430t"),
				locust => Assert.True(locust.IsRush));
		}

		[Fact]
		public void TipTheScales_ULD_716()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			ReplaceDeck(controller, "CS2_168", "CS2_182", "CS2_168", "CS2_168", "CS2_168", "CS2_168", "CS2_168", "CS2_168");

			PlayCard(game, "ULD_716");

			Assert.Equal(7, controller.BoardZone.Count(minion => minion.Card.Id == "CS2_168"));
			Assert.Single(controller.DeckZone);
			Assert.Equal("CS2_182", controller.DeckZone[0].Card.Id);
		}

		[Fact]
		public void AncientMysteries_ULD_726()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			ReplaceDeck(controller, "CS2_182", "EX1_289");

			PlayCard(game, "ULD_726");

			IPlayable secret = Assert.Single(controller.HandZone, card => card.Card.Id == "EX1_289");
			Assert.Equal(0, secret.Cost);
			Assert.DoesNotContain(controller.DeckZone, card => card.Card.Id == "EX1_289");
		}

		private static Minion PlayRoot(Game game, string cardId, IPlayable target = null, int zonePosition = -1)
		{
			return Assert.IsType<Minion>(PlayCard(game, cardId, target, zonePosition));
		}

		private static IPlayable PlayCard(Game game, string cardId, IPlayable target = null, int zonePosition = -1)
		{
			Controller controller = game.CurrentPlayer;
			IPlayable entity = Generic.DrawCard(controller, Cards.FromId(cardId));
			entity.Cost = 0;
			ICharacter character = target as ICharacter;

			Assert.Contains(
				controller.Options(),
				option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				          option.Source != null &&
				          option.Source.Id == entity.Id &&
				          (character == null || option.Target == character));
			Assert.True(game.Process(PlayCardTask.Any(controller, entity, character, zonePosition)));
			return entity;
		}

		private static Minion AddBoardMinion(Controller controller, string cardId)
		{
			Minion minion = (Minion)Entity.FromCard(controller, Cards.FromId(cardId));
			controller.BoardZone.Add(minion);
			return minion;
		}

		private static void ReplaceDeck(Controller controller, params string[] cardIds)
		{
			while (controller.DeckZone.Count > 0)
				controller.DeckZone.Remove(0);

			foreach (string cardId in cardIds)
				controller.DeckZone.Add(Entity.FromCard(controller, Cards.FromId(cardId)));
		}

		private static Game CreateGame()
		{
			Game game = new Game(new GameConfig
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
			return game;
		}
	}
}
