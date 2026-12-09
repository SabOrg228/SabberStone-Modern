// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildBTest
	{
		[Fact]
		public void Metrognome_DrawsTheMatchingCostAndThenIncreasesIt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_171", "CS2_127", "CS2_142");
			FixtureGameBuilder.PlayMinion(game, "ETC_422");

			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			Assert.Same(deck[2], Assert.Single(game.Player1.HandZone));
			Assert.Equal(2, deck[2].Cost);

			CardPlayTestHelper.Play(game, deck[2]);
			Assert.Same(deck[1], Assert.Single(game.Player1.HandZone));
			Assert.Equal(3, deck[1].Cost);

			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			Assert.Same(game.Player1.DeckZone, deck[0].Zone);
			Assert.Same(deck[1], Assert.Single(game.Player1.HandZone));
		}

		[Fact]
		public void Boneshredder_SpendsFiveCorpsesAndGainsTheTriggeredDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion leper = CardPlayTestHelper.Board(game.Player1, "EX1_029");
			FixtureGameBuilder.Kill(game, leper);
			Assert.Equal(28, game.Player2.Hero.Health);
			game.Player1.GainCorpses(4);
			Assert.Equal(5, game.Player1.Corpses);

			Minion boneshredder = FixtureGameBuilder.PlayMinion(game, "ETC_428");

			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.True(boneshredder.HasDeathrattle);
			FixtureGameBuilder.Kill(game, boneshredder);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void KodohideDrumkit_ArmorGainedWhileEquippedImprovesItsDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "ETC_520");

			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, game.Player1.Hero.Armor);
			Assert.Equal(0, friendly.Damage);
			Assert.Equal(0, enemy.Damage);

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(3, friendly.Damage);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(2, friendly.Health);
			Assert.Equal(2, enemy.Health);
		}

		[Fact]
		public void CosmicKeyboard_SummonsAnElementalWithTheSpellCostAndLosesDurability()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "ETC_521");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Empty(game.Player1.BoardZone);
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");

			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);

			Minion elemental = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "ETC_521t");
			Assert.Equal((4, 4), (elemental.AttackDamage, elemental.Health));
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void ScreamingBanshee_SummonsSoulsForHealthGainAndLifestealHealing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 4;
			Minion banshee = FixtureGameBuilder.PlayMinion(game, "ETC_522");
			Assert.True(banshee.HasLifeSteal);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "GDB_113");

			Minion[] souls = game.Player1.BoardZone.Where(m => m.Card.Id == "ETC_522t").ToArray();
			Assert.Equal(31, game.Player1.Hero.Health);
			Minion healthSoul = Assert.Single(souls);
			Assert.Equal((5, 5), (healthSoul.AttackDamage, healthSoul.Health));

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, banshee, game.Player2.Hero);

			souls = game.Player1.BoardZone.Where(m => m.Card.Id == "ETC_522t").ToArray();
			Assert.Equal(34, game.Player1.Hero.Health);
			Assert.Equal(2, souls.Length);
			Assert.Contains(souls, m => (m.AttackDamage, m.Health) == (5, 5));
			Assert.Contains(souls, m => (m.AttackDamage, m.Health) == (3, 3));
		}

		[Fact]
		public void MoshPit_SpendsThreeCorpsesAndGivesTheFriendlyMinionReborn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			game.Player1.GainCorpses(2);
			Location pit = (Location)CardPlayTestHelper.PlayFromHand(game, "ETC_533");
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == pit);
			game.Player1.GainCorpses(1);
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == pit && option.Target == enemy);

			PlayerTask activate = game.Player1.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				ReferenceEquals(option.Source, pit) && ReferenceEquals(option.Target, target));
			Assert.True(activate != null, "no legal Mosh Pit activation option");
			Assert.True(game.Process(activate));

			Assert.Equal(0, game.Player1.Corpses);
			Assert.Equal(1, target[GameTag.REBORN]);
			Assert.Equal(1, pit.Durability);
		}

		[Fact]
		public void JungleJammer_SpellsWhileEquippedImproveItsDeathrattlePool()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "ETC_832");
			IPlayable coin = CardPlayTestHelper.Hand(game, "GAME_005");
			CardPlayTestHelper.Play(game, coin);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.True(summoned.Card.IsRace(Race.BEAST));
			Assert.Equal(2, summoned.Card.Cost);
		}

		[Fact]
		public void Banjosaur_DrawsABeastAndGainsItsExactStatsAfterAttacking()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			IPlayable beast = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_171"));
			Assert.True(beast.Card.IsRace(Race.BEAST));
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion banjosaur = FixtureGameBuilder.PlayMinion(game, "ETC_840");

			CardPlayTestHelper.Attack(game, banjosaur, target);

			Assert.Same(game.Player1.HandZone, beast.Zone);
			Assert.Equal(6, banjosaur.AttackDamage);
			Assert.Equal(7, banjosaur.BaseHealth);
			Assert.Equal(4, banjosaur.Damage);
			Assert.Equal(3, banjosaur.Health);
			Assert.Same(game.Player2.GraveyardZone, target.Zone);
		}

		[Fact]
		public void ScarletSubjugator_ReducesEnemyAttackUntilItsOwnersNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "EX1_196", enemy);
			Assert.Equal(2, enemy.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, enemy.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, enemy.AttackDamage);
		}

		[Fact]
		public void FrostburnMatriarch_DoesNothingWithoutADarkGiftMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);

			FixtureGameBuilder.PlayMinion(game, "FIR_901");

			Assert.Single(game.Player1.BoardZone);
		}

		[Fact]
		public void FrostburnMatriarch_SummonsTwoTauntDragonsWhileHoldingADarkGiftMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "FIR_900");
			IPlayable gifted = CardPlayTestHelper.Pick(game);
			Assert.Equal(CardType.MINION, gifted.Card.Type);
			Minion matriarch = FixtureGameBuilder.PlayMinion(game, "FIR_901");

			Minion[] dragons = game.Player1.BoardZone.Where(m => m != matriarch && m.Card.IsRace(Race.DRAGON)).ToArray();
			Assert.Same(game.Player1.HandZone, gifted.Zone);
			Assert.Equal(2, dragons.Length);
			Assert.All(dragons, dragon =>
			{
				Assert.Equal((4, 4), (dragon.AttackDamage, dragon.Health));
				Assert.True(dragon.HasTaunt);
			});
		}

		[Fact]
		public void StarshipSchematic_OffersOnlyOtherClassPiecesAndDiscountsThePick()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "GDB_102");

			Card[] offered = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, card =>
			{
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(1, card[GameTag.STARSHIP_PIECE]);
				Assert.NotEqual(CardClass.ROGUE, card.Class);
				Assert.NotEqual(CardClass.NEUTRAL, card.Class);
			});

			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 1), picked.Cost);
		}

		[Fact]
		public void FelfusedBattery_BuffsOtherMinionsAfterAttackingAndBuildsItsStarship()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_171");
			Minion battery = FixtureGameBuilder.PlayMinion(game, "GDB_110");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Attack(game, battery, enemy);

			Assert.Equal(5, ally.AttackDamage);
			Assert.Equal(2, battery.AttackDamage);
			FixtureGameBuilder.Kill(game, battery);
			Minion ship = Assert.Single(game.Player1.BoardZone,
				m => m.Card[GameTag.STARSHIP] > 0 && m[GameTag.DORMANT] > 0);
			Assert.Equal((2, 3), (ship.AttackDamage, ship.BaseHealth));
		}

		[Fact]
		public void FelfusedBattery_CloneKeepsOneStarshipTriggerWhenAnEarlierAllyWasBuffed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion battery = FixtureGameBuilder.PlayMinion(game, "GDB_110");
			FixtureGameBuilder.Kill(game, battery);
			PlayerTask launch = Assert.Single(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP);
			Assert.True(game.Process(launch));
			Minion ship = Assert.Single(game.Player1.BoardZone, minion => minion != ally);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, ship, game.Player2.Hero);
			Assert.Equal(5, ally.AttackDamage);
			CardPlayTestHelper.PassRound(game);

			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Attack(clone, (Minion)clone.IdEntityDic[ship.Id], clone.Player2.Hero);

			Assert.Equal(6, ((Minion)clone.IdEntityDic[ally.Id]).AttackDamage);
			Assert.Equal(5, ally.AttackDamage);
		}

		[Fact]
		public void ForebodingFlame_DiscountsOnlyDemonsNotInTheStartingDeckForTheGame()
		{
			List<Card> startingDeck = Enumerable.Repeat(Cards.FromId("EX1_319"), 30).ToList();
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST, startingDeck);
			IPlayable startedInDeck = game.Player1.DeckZone.First(card => card.Card.Id == "EX1_319");
			game.Player1.DeckZone.Remove(startedInDeck);
			game.Player1.HandZone.Add(startedInDeck);
			IPlayable generatedDemon = CardPlayTestHelper.Hand(game, "EX1_319");
			Minion flame = FixtureGameBuilder.PlayMinion(game, "GDB_121");

			Assert.Equal(1, startedInDeck.Cost);
			Assert.Equal(0, generatedDemon.Cost);
			FixtureGameBuilder.Kill(game, flame);
			Assert.Equal(0, generatedDemon.Cost);
		}

		[Fact]
		public void InfernalStratagem_BuffsTheDemonAndDiscountsOnlyTheNextDemon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion target = CardPlayTestHelper.Board(game.Player1, "EX1_319");
			IPlayable firstDemon = CardPlayTestHelper.Hand(game, "EX1_319");
			IPlayable secondDemon = CardPlayTestHelper.Hand(game, "EX1_319");
			IPlayable nonDemon = CardPlayTestHelper.Hand(game, "CS2_171");

			CardPlayTestHelper.PlayFromHand(game, "GDB_122", target);
			Assert.Equal((6, 5), (target.AttackDamage, target.Health));
			Assert.Equal(0, firstDemon.Cost);

			CardPlayTestHelper.Play(game, nonDemon);
			Assert.Equal(0, firstDemon.Cost);
			CardPlayTestHelper.Play(game, firstDemon);
			Assert.Equal(1, secondDemon.Cost);
		}

		[Fact]
		public void BadOmen_SummonsImmediatelyWhileBuildingAStarship()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			BuildStarship(game);
			int lastEntityId = game.IdEntityDic.Values.Max(entity => entity.Id);

			CardPlayTestHelper.PlayFromHand(game, "GDB_124");

			Minion[] demons = game.Player1.BoardZone.Where(m => m.Id > lastEntityId && m.Card.IsRace(Race.DEMON)).ToArray();
			Assert.Equal(2, demons.Length);
			Assert.All(demons, demon =>
			{
				Assert.Equal((6, 6), (demon.AttackDamage, demon.Health));
				Assert.True(demon.HasTaunt);
			});
		}

		[Fact]
		public void BadOmen_TakesASecretSlotUntilTheSecondOwnTurnStart()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "GDB_124");
			Spell objective = Assert.IsType<Spell>(Assert.Single(game.Player1.SecretZone));
			Assert.Equal("GDB_124t", objective.Card.Id);
			Assert.Equal(0, objective.QuestProgress);
			Assert.Empty(game.Player1.BoardZone);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, objective.QuestProgress);
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.PassRound(game);
			Assert.Same(game.Player1.GraveyardZone, objective.Zone);
			Assert.Equal(2, objective.QuestProgress);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, demon => Assert.Equal(("GDB_124t2", 6, 6, true),
				(demon.Card.Id, demon.AttackDamage, demon.Health, demon.HasTaunt)));
		}

		[Fact]
		public void CrystalWelder_GainsStatsOnlyWhileBuildingAStarship()
		{
			Game withoutShip = FixtureGameBuilder.NewGame();
			Minion baseWelder = FixtureGameBuilder.PlayMinion(withoutShip, "GDB_130");
			Assert.Equal((2, 3), (baseWelder.AttackDamage, baseWelder.Health));
			Assert.True(baseWelder.HasTaunt);

			Game withShip = FixtureGameBuilder.NewGame();
			BuildStarship(withShip);
			Minion improvedWelder = FixtureGameBuilder.PlayMinion(withShip, "GDB_130");
			Assert.Equal((4, 5), (improvedWelder.AttackDamage, improvedWelder.Health));
			Assert.True(improvedWelder.HasTaunt);
		}

		private static Minion BuildStarship(Game game)
		{
			Minion piece = CardPlayTestHelper.Board(game.Player1, "GDB_101");
			FixtureGameBuilder.Kill(game, piece);
			return Assert.Single(game.Player1.BoardZone,
				m => m.Card[GameTag.STARSHIP] > 0 && m[GameTag.DORMANT] > 0);
		}
	}
}
