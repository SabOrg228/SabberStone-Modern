// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BanelingBarrageSpaceTest
	{
		[Theory]
		[InlineData(false, 1)]
		[InlineData(true, 2)]
		public void BanelingBarrage_GetsAnotherBanelingOnlyWithAFriendlyZerg(bool controlZerg, int count)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion zerg = null;
			if (controlZerg)
				zerg = CardPlayTestHelper.Board(game.Player1, "SC_010");
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion taunt = CardPlayTestHelper.Board(game.Player2, "CS2_179");

			CardPlayTestHelper.PlayFromHand(game, "SC_001");

			IPlayable[] banelings = game.Player1.HandZone.Where(p => p.Card.Id == "SC_019t").ToArray();
			Assert.Equal(count, banelings.Length);
			Assert.All(banelings, baneling =>
			{
				Assert.Equal(1, baneling.Card.ATK);
				Assert.Equal(1, baneling.Card.Health);
			});
			Assert.Equal(1, game.Player1.UsedMana);

			Minion banelingInPlay = (Minion)banelings[0];
			CardPlayTestHelper.Play(game, banelingInPlay);
			Assert.Equal(2, game.Player1.UsedMana);
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", banelingInPlay);
			Assert.Equal(4, banelingInPlay.AttackDamage);
			FixtureGameBuilder.Kill(game, banelingInPlay);

			Assert.Equal(4, yeti.Damage);
			Assert.Equal(4, taunt.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
			if (zerg != null)
				Assert.Equal(0, zerg.Damage);
		}

		[Fact]
		public void CreepTumor_BuffsYourZergMinionsAndExpiresAfterThreeOwnerTurns()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion existingZerg = CardPlayTestHelper.Board(game.Player1, "SC_010");
			Minion neutral = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemyZerg = CardPlayTestHelper.Board(game.Player2, "SC_010");

			IPlayable objective = CardPlayTestHelper.PlayFromHand(game, "SC_011");
			Assert.Same(game.Player1.SecretZone, objective.Zone);
			Assert.Equal(0, objective[GameTag.QUEST_PROGRESS]);
			Assert.Equal(3, objective[GameTag.QUEST_PROGRESS_TOTAL]);

			Assert.Equal(2, existingZerg.AttackDamage);
			Assert.True(existingZerg.IsRush);
			Assert.Equal(4, neutral.AttackDamage);
			Assert.False(neutral.IsRush);
			Assert.Equal(1, enemyZerg.AttackDamage);
			Assert.False(enemyZerg.IsRush);

			Minion laterZerg = (Minion)CardPlayTestHelper.PlayFromHand(game, "SC_010");
			Assert.Equal(2, laterZerg.AttackDamage);
			Assert.True(laterZerg.IsRush);

			for (int turn = 0; turn < 2; turn++)
			{
				CardPlayTestHelper.EndTurn(game);
				CardPlayTestHelper.EndTurn(game);
				Assert.Same(game.Player1.SecretZone, objective.Zone);
				Assert.Equal(turn + 1, objective[GameTag.QUEST_PROGRESS]);
				Assert.Equal(2, existingZerg.AttackDamage);
				Assert.True(existingZerg.IsRush);
			}
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Same(game.Player1.GraveyardZone, objective.Zone);
			Assert.Equal(3, objective[GameTag.QUEST_PROGRESS]);

			Assert.Equal(1, existingZerg.AttackDamage);
			Assert.False(existingZerg.IsRush);
			Assert.Equal(1, laterZerg.AttackDamage);
			Assert.False(laterZerg.IsRush);
		}

		[Fact]
		public void Grunty_WithoutEnemyMinionsSummonsFourMurlocsWithoutShotChoices()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			int lastId = game.IdEntityDic.Values.Max(entity => entity.Id);

			Minion grunty = FixtureGameBuilder.PlayMinion(game, "SC_013");

			Assert.Equal(8, grunty.Card.Cost);
			Assert.Equal(3, grunty.AttackDamage);
			Assert.Equal(4, grunty.Health);
			Assert.True(grunty.IsRace(Race.MURLOC));
			Assert.Equal(8, game.Player1.UsedMana);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(4, game.IdEntityDic.Values.OfType<Minion>().Count(m =>
				m.Id > lastId && m.Controller == game.Player1 && m[GameTag.DISPLAYED_CREATOR] == grunty.Id && m.IsRace(Race.MURLOC)));
		}

		[Fact]
		public void Grunty_OffersEachEnemyMinionAsATargetIncludingPastTaunt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion taunt = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			Assert.True(taunt.HasTaunt);
			Minion[] ordinaryTargets = Enumerable.Range(0, 6)
				.Select(_ => CardPlayTestHelper.Board(game.Player2, "CS2_182"))
				.ToArray();
			int lastId = game.IdEntityDic.Values.Max(entity => entity.Id);
			Minion grunty = FixtureGameBuilder.PlayMinion(game, "SC_013");
			Assert.Equal(4, game.IdEntityDic.Values.OfType<Minion>().Count(m =>
				m.Controller == game.Player1 && m.Id > lastId && m[GameTag.DISPLAYED_CREATOR] == grunty.Id && m.IsRace(Race.MURLOC)));

			int shots = 0;
			while (game.Player1.Choice != null)
			{
				Assert.True(shots < 4, "Grunty offered more than four shots");
				Choice shot = game.Player1.Choice;
				Assert.Contains(taunt.Id, shot.Choices);
				Minion target = ordinaryTargets.First(m => m.Zone == game.Player2.BoardZone);
				Assert.Contains(target.Id, shot.Choices);
				Minion shooter = Assert.IsType<Minion>(game.IdEntityDic[shot.SourceId]);
				Assert.True(shooter.IsRace(Race.MURLOC));
				int beforeDamage = target.Damage;
				int expectedDamage = shooter.AttackDamage;
				ChooseTask pick = game.CurrentPlayer.Options().OfType<ChooseTask>()
					.Single(option => option.Choices.Single() == target.Id);

				Assert.True(game.Process(pick));

				Assert.Equal(beforeDamage + expectedDamage, target.Damage);
				Assert.Equal(0, taunt.Damage);
				shots++;
			}
			Assert.Equal(4, shots);
		}

		[Fact]
		public void Consume_HealsEightAndSpendsDurabilityOnlyFromTheFriendlyLocation()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			LocationAndEnchantFixture.DealToOwnHero(game, 8);
			Location friendly = LocationAndEnchantFixture.PlayLocation(game, "TLC_449");
			Location enemy = PutLocation(game.Player2, "TLC_449");
			IPlayable first = CardPlayTestHelper.Hand(game, "SC_020");
			IPlayable second = CardPlayTestHelper.Hand(game, "SC_020");

			Assert.Contains(game.CurrentPlayer.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, first) &&
				ReferenceEquals(option.Target, friendly));
			Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, first) &&
				ReferenceEquals(option.Target, enemy));

			CardPlayTestHelper.Play(game, first, friendly);

			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(1, friendly.Durability);
			Assert.Equal(2, enemy.Durability);
			CardPlayTestHelper.Play(game, second, friendly);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(0, friendly.Durability);
			Assert.DoesNotContain(friendly, game.Player1.BoardZone);
		}

		[Fact]
		public void Consume_CannotBePlayedWithoutAFriendlyLocation()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Location enemy = PutLocation(game.Player2, "TLC_449");
			IPlayable consume = CardPlayTestHelper.Hand(game, "SC_020");

			Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, consume));
			Assert.Equal(2, enemy.Durability);
		}

		[Fact]
		public void Consume_RecastByRommathSpendsTheRemainingDurability()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			Location location = LocationAndEnchantFixture.PlayLocation(game, "TLC_449");
			CardPlayTestHelper.PlayFromHand(game, "SC_020", location);
			Assert.Equal(1, location.Durability);
			CardPlayTestHelper.PassRound(game);
			game.Player1.Hero.Damage = 8;

			FixtureGameBuilder.PlayMinion(game, "RLK_803");

			Assert.Equal(0, location.Durability);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Same(game.Player1.GraveyardZone, location.Zone);
		}

		[Fact]
		public void EvolutionChamber_GivesAllFriendlyMinionsOneAttackAndZergAnotherOneOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion zerg = CardPlayTestHelper.Board(game.Player1, "SC_010");
			Minion neutral = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemyZerg = CardPlayTestHelper.Board(game.Player2, "SC_010");

			CardPlayTestHelper.PlayFromHand(game, "SC_021");

			Assert.Equal(3, zerg.AttackDamage);
			Assert.Equal(2, zerg.Health);
			Assert.Equal(5, neutral.AttackDamage);
			Assert.Equal(5, neutral.Health);
			Assert.Equal(1, enemyZerg.AttackDamage);
			Assert.Equal(1, enemyZerg.Health);
		}

		[Fact]
		public void SalvageTheBunker_SummonsTwoTauntMarinesAndDiscountsTheNextLaunch()
		{
			Game game = C65Ship.NewGame();

			CardPlayTestHelper.PlayFromHand(game, "SC_404");

			Minion[] marines = game.Player1.BoardZone.Where(m => m.Card.Id == "SC_403t").ToArray();
			Assert.Equal(2, marines.Length);
			Assert.All(marines, marine =>
			{
				Assert.Equal(2, marine.AttackDamage);
				Assert.Equal(2, marine.Health);
				Assert.True(marine.HasTaunt);
			});
			Assert.Equal(3, game.Player1.UsedMana);
			Assert.Equal(2, C65Ship.Discount(game.Player1));

			C65Ship.Build(game, C65Ship.Capacitor);
			C65Ship.Launch(game, usedMana: 7);

			Assert.Equal(10, game.Player1.UsedMana);
			Assert.Equal(0, C65Ship.Discount(game.Player1));
		}

		private static Location PutLocation(Controller controller, string id)
		{
			var location = (Location)Entity.FromCard(controller, Cards.FromId(id));
			controller.BoardZone.Add(location);
			return location;
		}
	}
}
