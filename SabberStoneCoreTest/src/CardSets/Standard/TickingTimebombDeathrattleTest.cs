// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>deathrattles and weapons. Fixture: BoardAndWeaponFixture (Wild, explicit decks, 10 mana).</summary>
	public class TickingTimebombDeathrattleTest
	{
		[Fact]
		public void TickingTimebomb_Deathrattle_DestroysARandomEnemyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion bomb = CardPlayTestHelper.Board(game.Player1, "TIME_603");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			FixtureGameBuilder.Kill(game, bomb);
			Assert.True(enemy.Zone is GraveyardZone);
		}

		[Fact]
		public void Meadowstrider_Deathrattle_PutsACopyOnTheBottomOfMyDeckForOne()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			Minion m = CardPlayTestHelper.Board(game.Player1, "EDR_978");
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(4, game.Player1.DeckZone.Count);
			IPlayable bottom = game.Player1.DeckZone.First();
			Assert.Equal("EDR_978", bottom.Card.Id);
			Assert.Equal(1, bottom.Cost);
		}

		[Fact]
		public void EverburningPhoenix_CostsLessPerCardPlayedThisTurn_AndReturnsAtTheEndOfTheTurnItDied()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			IPlayable phoenix = CardPlayTestHelper.Hand(game, "FIR_919");
			Assert.Equal(4, phoenix.Cost);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Wisp);
			Assert.Equal(2, phoenix.Cost);
			CardPlayTestHelper.Play(game, phoenix);
			Minion board = game.Player1.BoardZone.Single(m => m.Card.Id == "FIR_919");
			FixtureGameBuilder.Kill(game, board);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "FIR_919"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "FIR_919"));
		}

		[Fact]
		public void Stegodon_Deathrattle_DealsSixToThreeRandomEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion bone = CardPlayTestHelper.Board(game.Player1, "TLC_401");
			Minion[] enemies = { CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti), CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti),
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti) };
			FixtureGameBuilder.Kill(game, bone);
			int hit = enemies.Count(e => e.Zone is GraveyardZone) + (game.Player2.Hero.Damage == 6 ? 1 : 0);
			Assert.Equal(3, hit);
		}

		[Fact]
		public void Greybough_Deathrattle_GivesARandomFriendlyMinionADeathrattleSummoningGreybough()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion greybough = CardPlayTestHelper.Board(game.Player1, "DMF_734");
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, greybough);
			FixtureGameBuilder.Kill(game, croc);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DMF_734"));
		}

		[Fact]
		public void Tyrannogill_Deathrattle_SummonsThreeTwoOneMurlocs()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion m = CardPlayTestHelper.Board(game.Player1, "TLC_240");
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, b =>
			{
				Assert.Equal(2, b.Card.ATK);
				Assert.Equal(1, b.Card.Health);
			});
		}

		[Fact]
		public void Ysondre_Deathrattle_SummonsADragonForEachTimeItDied()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion m = CardPlayTestHelper.Board(game.Player1, "EDR_465");
			FixtureGameBuilder.Kill(game, m);
			// One Dragon for one death; a Colossal one (CATA_154 Sinestra) brings its non-collectible appendages.
			Minion dragon = Assert.Single(game.Player1.BoardZone, x => x.Card.Collectible);
			Assert.True(dragon.Card.IsRace(Race.DRAGON));
			Assert.All(game.Player1.BoardZone, x => Assert.True(x == dragon || x.Card.Id.StartsWith(dragon.Card.Id + "t"), x.Card.Id));
		}

		[Fact]
		public void Therazane_Deathrattle_DoublesElementalsInHandAndDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			Minion m = CardPlayTestHelper.Board(game.Player1, "DEEP_036");
			var hand = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			var deck = (Minion)CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Elemental, BoardAndWeaponFixture.Yeti)[0];
			var other = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(18, hand.AttackDamage);
			Assert.Equal(10, hand.Health);
			Assert.Equal(4, deck.AttackDamage);
			Assert.Equal(6, deck.Health);
			Assert.Equal(4, other.AttackDamage);
		}

		[Fact]
		public void Ankylodon_Deathrattle_SummonsTwoThreeCostBeastsThatAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion m = CardPlayTestHelper.Board(game.Player1, "DINO_422");
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, b => Assert.True(b.Card.Cost == 3 && b.Card.IsRace(Race.BEAST)));
			Assert.True(game.Player2.Hero.Damage > 0);   // no enemy minions: both beasts attack the hero
		}

		[Fact]
		public void DeathrotMaw_Deathrattle_SummonsAFelBeast()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion m = CardPlayTestHelper.Board(game.Player1, "TLC_479");
			FixtureGameBuilder.Kill(game, m);
			Minion beast = Assert.Single(game.Player1.BoardZone);
			Assert.StartsWith("TLC_446t", beast.Card.Id);   // replay: the Fel Beast tokens are TLC_446t*
		}

		[Fact]
		public void MaskedReveler_Deathrattle_SummonsATwoTwoCopyOfAMinionInMyDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion m = CardPlayTestHelper.Board(game.Player1, "REV_015");
			FixtureGameBuilder.Kill(game, m);
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
			Assert.Equal(2, copy.AttackDamage);
			Assert.Equal(2, copy.Health);
		}

		[Fact]
		public void Chromie_Deathrattle_DrawsCopiesOfCardsPlayedThisGame()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Yeti);
			Minion m = CardPlayTestHelper.Board(game.Player1, "TIME_103");
			FixtureGameBuilder.Kill(game, m);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Wisp));
		}

		[Fact]
		public void Atlasaurus_Deathrattle_SummonsATauntMinionCostingFiveOrMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion m = CardPlayTestHelper.Board(game.Player1, "DINO_431");
			FixtureGameBuilder.Kill(game, m);
			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.True(summoned.Card.Cost >= 5);
			Assert.True(summoned.HasTaunt);
		}

		[Fact]
		public void RavenousFelhunter_Deathrattle_ResurrectsADeathrattleMinionCostingFourOrLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "EX1_556");   // Harvest Golem
			FixtureGameBuilder.Kill(game, golem);
			Minion felhunter = CardPlayTestHelper.Board(game.Player1, "EDR_891");
			int before = CardPlayTestHelper.Count(game.Player1.BoardZone, "EX1_556");
			FixtureGameBuilder.Kill(game, felhunter);
			Assert.Equal(before + 1, CardPlayTestHelper.Count(game.Player1.BoardZone, "EX1_556"));
		}

		[Fact]
		public void FerociousFelbat_Deathrattle_ResurrectsADifferentDeathrattleMinionCostingFiveOrMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion cairne = CardPlayTestHelper.Board(game.Player1, "EX1_110");  // Cairne Bloodhoof, 6 mana
			FixtureGameBuilder.Kill(game, cairne);
			Minion felbat = CardPlayTestHelper.Board(game.Player1, "EDR_892");
			FixtureGameBuilder.Kill(game, felbat);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "EX1_110"));
		}

		[Fact]
		public void RinOrchestratorOfDoom_Deathrattle_BothPlayersDrawTwoDiscardTwoAndLoseTheTopTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(game.Player2, Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 10).ToArray());
			Minion rin = CardPlayTestHelper.Board(game.Player1, "ETC_071");
			rin.Destroy();   // FixtureGameBuilder.Kill gives the opponent 2 cards (Naturalize)
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(6, game.Player1.DeckZone.Count);
			Assert.Equal(6, game.Player2.DeckZone.Count);
			Assert.Empty(game.Player1.HandZone);
			Assert.Empty(game.Player2.HandZone);
		}

		// ---------------- weapons ----------------

		[Fact]
		public void UrsineMaul_DrawsACardAfterMyHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "EDR_253");
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void CommandClaw_GivesARandomFriendlyMinionTwoAttackAfterMyHeroAttacks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion m = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CATA_467");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(4, m.AttackDamage);
		}

		[Fact]
		public void JazzBass_Deathrattle_MakesMyNextSpellCostOneLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "ETC_813");
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			game.Player1.Hero.Weapon.Destroy();
			game.DeathProcessingAndAuraUpdate();
			Assert.Equal(3, fireball.Cost);
		}
	}
}
