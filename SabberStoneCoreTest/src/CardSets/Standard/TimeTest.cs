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
	/// <summary>
	/// Cards whose rules come from recorded games (Ursol, Geddon, Hand of Infinity, Fins Beyond Time,
	/// Husk, Runeblade, Lo'Gosh, Endmaw, Al'Akir). Fixture: BoardAndWeaponFixture (Wild, explicit decks, 10 mana).
	/// </summary>
	public class TimeTest
	{
		[Fact]
		public void Ursol_CastsTheHighestCostSpellInMyHandAsAnAura()
		{
			// replay: the spell goes to SETASIDE and the aura EDR_259e1 appears in the secret zone
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			FixtureGameBuilder.PlayMinion(game, "EDR_259");
			Assert.DoesNotContain(fireball, game.Player1.HandZone);
			Assert.Contains(frostbolt, game.Player1.HandZone);
		}

		[Fact]
		public void CommanderGeddon_ReplacesTheTurnDrawWithADiscoverFromMyDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			// ten different cards: the Discover offers three distinct cards of the deck
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Elemental,
				BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.WarAxe);
			FixtureGameBuilder.PlayMinion(game, "CATA_591");
			CardPlayTestHelper.PassRound(game);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game);
			IPlayable picked = Assert.Single(game.Player1.HandZone);   // the pick draws the original from the deck
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 3), picked.Cost);
			Assert.Equal(7, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void HandOfInfinity_SetsAttackToInfinityThisTurn_AndCannotAttackHeroes()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "END_012");
			Assert.True(game.Player1.Hero.AttackDamage > 1000000);
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
				ReferenceEquals(o.Target, game.Player2.Hero));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);
			Assert.True(enemy.Zone is GraveyardZone);
		}

		[Fact]
		public void HandOfInfinity_AttackReturnsToFourNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "END_012");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void GrotesqueRuneblade_UnholyLastCardGivesAttack_BloodGivesDurability()
		{
			Game plain = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(plain, "EDR_812");
			Assert.Equal(2, plain.Player1.Hero.AttackDamage);
			Assert.Equal(2, plain.Player1.Hero.Weapon.Durability);

			Game unholy = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(unholy, "RLK_116");
			CardPlayTestHelper.PlayFromHand(unholy, "EDR_812");
			Assert.Equal(3, unholy.Player1.Hero.AttackDamage);
			Assert.Equal(2, unholy.Player1.Hero.Weapon.Durability);

			Game blood = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(blood, "BE_285");
			CardPlayTestHelper.PlayFromHand(blood, "EDR_812");
			Assert.Equal(2, blood.Player1.Hero.AttackDamage);
			Assert.Equal(3, blood.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void LoGosh_Deathrattle_SummonsABloodFighterFromHandWithFivePlusFiveAndItAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			IPlayable broll = CardPlayTestHelper.Hand(game, "TIME_850t");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion logosh = CardPlayTestHelper.Board(game.Player1, "TIME_850");
			Assert.True(logosh[GameTag.RUSH] > 0);
			FixtureGameBuilder.Kill(game, logosh);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("TIME_850t", summoned.Card.Id);
			Assert.Equal(12, summoned.AttackDamage);
			Assert.Equal(12, summoned.Health + summoned.Damage);
			Assert.True(summoned.NumAttacksThisTurn > 0);
		}

		[Fact]
		public void BrutishEndmaw_DiscoversAOneCostMinionWithADarkGift()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(game, "END_013");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked, game.Player1.HandZone);
			Assert.True(picked.AppliedEnchantments.Count > 0);
		}

		[Fact]
		public void AlAkir_GetsTwoMinionsCostingItsAttackThatCostOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion alakir = FixtureGameBuilder.PlayMinion(game, "CATA_153");
			Assert.Equal(2, game.Player1.HandZone.Count);
			// the two Charged Hands stand next to Al'Akir and raise his Attack before the Battlecry (replay: ATK 4 -> 8 -> 12)
			int attack = alakir.AttackDamage;
			Assert.True(attack > 2);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(attack, p.Card.Cost);
				Assert.Equal(1, p.Cost);
			});
		}

		[Fact]
		public void Husk_GivesMyHeroADeathrattleThatSpendsCorpsesToResurrectWithThatMuchHealth()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(5);
			FixtureGameBuilder.PlayMinion(game, "TIME_618");
			game.Player1.Hero.Damage = 28;
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball, game.Player2), game.Player1.Hero);
			Assert.False(game.Player1.Hero.IsDead);
			Assert.Equal(5, game.Player1.Hero.Health);
			Assert.Equal(0, game.Player1.Corpses);
		}

		[Fact]
		public void FinsBeyondTime_ReplacesMyHandWithMyStartingHandAndSwapsBackAtTheEndOfTheTurn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN, CardClass.PRIEST, null, false);
			game.Player1.BaseMana = 10;
			var starting = game.Player1.HandZone.Select(p => p.Card.Id).ToArray();
			Assert.NotEmpty(starting);
			// the round-trip below needs the opening hand to be known; replace the hand and keep a marker card
			IPlayable marker = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt);
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			CardPlayTestHelper.PlayFromHand(game, "TIME_706");
			Assert.DoesNotContain(marker, game.Player1.HandZone);
			Assert.All(game.Player1.HandZone, p => Assert.Contains(p.Card.Id, starting));   // the starting hand comes back as cards
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(marker, game.Player1.HandZone);
		}
	}
}
