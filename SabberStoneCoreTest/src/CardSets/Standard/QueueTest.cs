// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class QueueTest
	{
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void MarkOfTheSpikeshell_BuffsTargetAndCopiesTauntMinionToHand(bool taunt)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player1, taunt ? "CS2_179" : "CS2_120");
			var before = (target.AttackDamage, target.Health);

			CardPlayTestHelper.PlayFromHand(game, "BAR_549", target);

			Assert.Equal((before.AttackDamage + 2, before.Health + 2), (target.AttackDamage, target.Health));
			if (taunt)
			{
				IPlayable copy = Assert.Single(game.Player1.HandZone);
				Assert.Equal(target.Card.Id, copy.Card.Id);
				CardPlayTestHelper.Play(game, copy);
				var played = Assert.IsType<Minion>(copy);
				Assert.Equal(before, (played.AttackDamage, played.Health));
			}
			else
				Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void MarkOfTheSpikeshell_RecognizesTauntGrantedOnTheBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_009", target);
			CardPlayTestHelper.PlayFromHand(game, "BAR_549", target);

			Assert.True(target.HasTaunt);
			var copy = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.Equal((2, 3, false), (copy.AttackDamage, copy.Health, copy.HasTaunt));
		}

		[Fact]
		public void Guff_OnlyNatureSpellBuffsAnotherMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion foe = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion guff = FixtureGameBuilder.PlayMinion(game, "BAR_720");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal((2, 3), (ally.AttackDamage, ally.Health));

			CardPlayTestHelper.PlayFromHand(game, "CS2_009", foe);

			Assert.Equal((4, 5), (ally.AttackDamage, ally.Health));
			Assert.Equal((2, 4), (guff.AttackDamage, guff.Health));
		}

		[Theory]
		[InlineData("CS2_009", 4)]
		[InlineData("CS2_023", 2)]
		public void Toad_OnlyNatureSpellInHandBoostsHealth(string spell, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Hand(game, spell);
			Minion toad = FixtureGameBuilder.PlayMinion(game, "BAR_743");
			Assert.Equal((2, health), (toad.AttackDamage, toad.Health));
			Assert.True(toad.HasTaunt);
		}

		[Fact]
		public void SpiritHealer_CanBuffItselfAfterHolySpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion healer = FixtureGameBuilder.PlayMinion(game, "BAR_744");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(6, healer.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_089");
			Assert.Equal(8, healer.Health);
		}

		[Fact]
		public void Rancor_OnlyGrantsArmorForMinionsKilledByItsDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var foe = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			var survivor = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var shield = CardPlayTestHelper.Board(game.Player2, "EX1_008");

			CardPlayTestHelper.PlayFromHand(game, "BAR_845");

			Assert.Contains(friendly, game.Player1.GraveyardZone);
			Assert.Contains(foe, game.Player2.GraveyardZone);
			Assert.Equal(2, survivor.Damage);
			Assert.False(shield.HasDivineShield);
			Assert.Equal(0, shield.Damage);
			Assert.Equal(4, game.Player1.Hero.Armor);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void LilypadLurker_TransformsEnemyOnlyAfterAnElementalTurn(bool elemental)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			var ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			var foe = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, elemental ? "UNG_809" : "CS2_120");
			CardPlayTestHelper.PassRound(game);
			IPlayable lurker = CardPlayTestHelper.Hand(game, "BAR_848");
			Assert.Null(CardPlayTestHelper.PlayOption(game, lurker, ally));
			if (elemental)
				CardPlayTestHelper.Play(game, lurker, foe);
			else
			{
				Assert.Null(CardPlayTestHelper.PlayOption(game, lurker, foe));
				CardPlayTestHelper.Play(game, lurker);
			}

			Minion result = Assert.Single(game.Player2.BoardZone);
			Assert.Equal(elemental ? (0, 1, true) : (4, 5, false),
				(result.AttackDamage, result.Health, result.HasTaunt));
		}

		[Fact]
		public void Flurgl_TriggersOnAnotherMurlocPlayedAndHitsAllEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			var foe = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion flurgl = FixtureGameBuilder.PlayMinion(game, "BAR_860");
			FixtureGameBuilder.PlayMinion(game, "CS2_120");
			Assert.Equal(0, foe.Damage);

			FixtureGameBuilder.PlayMinion(game, "EX1_506");

			Assert.Equal(1, foe.Damage);
			Assert.Equal(1, game.Player2.Hero.Damage);
			Assert.Equal(0, flurgl.Damage);
		}

		[Fact]
		public void SoldiersCaravan_SummonsExactlyTwoRecruitsOnOwnersTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "BAR_871");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_101t"));
		}

		[Fact]
		public void Warmedic_SummonsOneLifestealMedicAfterHolySpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(game, "BAR_878");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_089");
			Minion medic = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_878t");
			Assert.Equal((2, 2, true), (medic.AttackDamage, medic.Health, medic.HasLifeSteal));
		}

		[Fact]
		public void Smythe_EachSoldierRestoresItsOwnSecretWhenItDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "EX1_130");
			CardPlayTestHelper.PlayFromHand(game, "EX1_132");
			FixtureGameBuilder.PlayMinion(game, "BAR_879");
			Assert.Empty(game.Player1.SecretZone);
			Minion[] soldiers = game.Player1.BoardZone.Where(m => m.Card.Id == "BAR_879t").ToArray();
			Assert.Equal(2, soldiers.Length);
			Assert.All(soldiers, m => Assert.Equal((3, 3), (m.AttackDamage, m.Health)));

			Game clone = game.Clone(resetRandomSeed: false);
			FixtureGameBuilder.Kill(clone, (Minion)clone.IdEntityDic[soldiers[0].Id]);
			Assert.Equal("EX1_130", Assert.Single(clone.Player1.SecretZone).Card.Id);
			Assert.Empty(game.Player1.SecretZone);

			FixtureGameBuilder.Kill(game, soldiers[1]);
			Assert.Equal("EX1_132", Assert.Single(game.Player1.SecretZone).Card.Id);
			FixtureGameBuilder.Kill(game, soldiers[0]);
			Assert.Equal(new[] { "EX1_130", "EX1_132" },
				game.Player1.SecretZone.Select(s => s.Card.Id).OrderBy(id => id).ToArray());

			CardPlayTestHelper.EndTurn(game);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal("EX1_132", Assert.Single(game.Player1.SecretZone).Card.Id);
		}

		[Fact]
		public void Smythe_SecretRestoredDuringOpponentTurnCanTriggerImmediately()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "EX1_130");
			FixtureGameBuilder.PlayMinion(game, "BAR_879");
			Minion soldier = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_879t");
			CardPlayTestHelper.EndTurn(game);
			Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", soldier);
			CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);

			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Empty(game.Player1.SecretZone);
			Assert.Equal(2, attacker.Damage);
		}

		[Fact]
		public void Sermon_BuffsFriendlyMinionsAcrossThreeZones()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var board = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			var foe = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			var hand = (Minion)CardPlayTestHelper.Hand(game, "CS2_120");
			var deck = (Minion)CardPlayTestHelper.Deck(game.Player1, "CS2_120").Single();

			CardPlayTestHelper.PlayFromHand(game, "BAR_881");

			Assert.All(new[] { board, hand, deck }, m => Assert.Equal((3, 4), (m.AttackDamage, m.Health)));
			Assert.Equal((2, 3), (foe.AttackDamage, foe.Health));
		}

		[Fact]
		public void Rimetongue_ItsFrostedElementalFreezesByDealingCombatDamage()
		{
			Game game = FixtureGameBuilder.NewGame();
			var foe = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "BAR_888");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Minion token = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "BAR_888t");
			Assert.Equal((1, 1), (token.AttackDamage, token.Health));
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Attack(game, token, foe);

			Assert.Equal(1, foe.Damage);
			Assert.True(foe.IsFrozen);
		}

		[Fact]
		public void CarielRoame_OnlyReducesHolySpellCostsWhenAttacking()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var foe = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable holy = CardPlayTestHelper.Hand(game, "CS2_089");
			IPlayable arcane = CardPlayTestHelper.Hand(game, "CS2_023");
			Minion cariel = FixtureGameBuilder.PlayMinion(game, "BAR_902");
			Assert.Equal(2, holy.Cost);

			CardPlayTestHelper.Attack(game, cariel, foe);

			Assert.Equal(1, holy.Cost);
			Assert.Equal(3, arcane.Cost);
			Assert.Equal(0, cariel.Damage);
			Assert.False(cariel.HasDivineShield);
		}

		[Fact]
		public void ApothecarysCaravan_SummonsAOneCostMinionFromDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182", "CS2_023");
			FixtureGameBuilder.PlayMinion(game, "BAR_912");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(deck[0], game.Player1.BoardZone);
			Assert.DoesNotContain(deck[0], game.Player1.DeckZone);
			Assert.Contains(deck[1], game.Player1.DeckZone);
		}

		[Theory]
		[InlineData(4, 1)]
		[InlineData(5, 2)]
		[InlineData(10, 3)]
		public void ImpSwarm_UsesManaCrystalThresholds(int mana, int count)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			game.Player1.BaseMana = mana;
			CardPlayTestHelper.PlayFromHand(game, "BAR_914");
			Assert.Equal(count, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(("BAR_914t3", 3, 2),
				(m.Card.Id, m.AttackDamage, m.Health)));
		}

		[Theory]
		[InlineData(9, 6)]
		[InlineData(10, 10)]
		public void BrassknuckleBrawler_RequiresTenArmor(int armor, int stat)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = armor;
			Minion brawler = FixtureGameBuilder.PlayMinion(game, "BE_560");
			Assert.Equal((stat, stat), (brawler.AttackDamage, brawler.Health));
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 7)]
		public void TerrorOfTheWastes_AttacksOnlyIfFriendDiedThisTurn(bool killed, int damage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			if (killed)
				FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_231"));
			FixtureGameBuilder.PlayMinion(game, "BE_564");
			Assert.Equal(damage, game.Player2.Hero.Damage);
		}

		[Fact]
		public void UldirQuarantine_OnlyActivatesAfterPlayingAllThreeRuneTypes()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "RLK_025", target);
			var location = Assert.IsType<Location>(CardPlayTestHelper.PlayFromHand(game, "BE_780"));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION);
			CardPlayTestHelper.PlayFromHand(game, "RLK_711");
			CardPlayTestHelper.PlayFromHand(game, "CORE_RLK_116");
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION);
			Minion secondTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "RLK_025", secondTarget);

			var activate = Assert.Single(game.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && o.Source == location);
			Assert.True(game.Process(activate));
			Assert.Single(game.Player1.BoardZone, m => m.Card.Type == CardType.MINION && m.Card.Cost == 5);
			Assert.Equal(2, location.Durability);
		}

		[Fact]
		public void UldirQuarantine_ASecondCopyUnlocksOnlyTheFirst()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			var first = Assert.IsType<Location>(CardPlayTestHelper.PlayFromHand(game, "BE_780"));
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PlayFromHand(game, "BE_780");

			Assert.Equal(first.Id, Assert.Single(game.CurrentPlayer.Options(),
				o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION).Source.Id);
			Assert.DoesNotContain(clone.CurrentPlayer.Options(),
				o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION);
		}

		[Fact]
		public void FelfinNavigator_BuffsOnlyOtherFriendlyMurlocs()
		{
			Game game = FixtureGameBuilder.NewGame();
			var ally = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			var outsider = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			Minion navigator = FixtureGameBuilder.PlayMinion(game, "BT_010");
			Assert.Equal((3, 2), (ally.AttackDamage, ally.Health));
			Assert.Equal((2, 3), (outsider.AttackDamage, outsider.Health));
			Assert.Equal((2, 1), (enemy.AttackDamage, enemy.Health));
			Assert.Equal((4, 4), (navigator.AttackDamage, navigator.Health));
		}

		[Fact]
		public void AnglingRod_AddsMurlocsOnBothAttacksIncludingBreakingTheWeapon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "BT_018");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			var firstMurloc = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.True(firstMurloc.IsRace(Race.MURLOC));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			var secondMurloc = Assert.IsType<Minion>(Assert.Single(game.Player1.HandZone));
			Assert.True(secondMurloc.IsRace(Race.MURLOC));
			Assert.Null(game.Player1.Hero.Weapon);
		}

		[Fact]
		public void ApexisSmuggler_DiscoversASpellOnlyWhenPlayingASecret()
		{
			Game game = FixtureGameBuilder.NewGame();
			FixtureGameBuilder.PlayMinion(game, "BT_022");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Null(game.Player1.Choice);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			Assert.Equal(3, game.Player1.Choice.Choices.Count);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(CardType.SPELL, picked.Card.Type);
			Assert.Contains(picked, game.Player1.HandZone);
		}
	}
}
