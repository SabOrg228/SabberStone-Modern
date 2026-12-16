// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Deck, draw and hand-cost cards. Every check goes through Options() -> Game.Process().</summary>
	public class AzsharanSentinelTest
	{
		[Fact]
		public void AzsharanSentinel_DeathrattlePutsASunkenSentinelOnTheBottomOfTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			Minion sentinel = FixtureGameBuilder.PlayMinion(g, "TSC_919");
			FixtureGameBuilder.Kill(g, sentinel);
			Assert.Equal(3, g.Player1.DeckZone.Count);
			Assert.Equal(BoardAndWeaponFixture.Croc, g.Player1.DeckZone.TopCard.Card.Id);
			Assert.Equal("TSC_919t", g.Player1.DeckZone.First().Card.Id);
		}

		[Fact]
		public void OrderInTheCourt_PutsTheHighestCostOnTopThenDrawsIt()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(g, "MAW_016");
			Assert.Equal(new[] { BoardAndWeaponFixture.Fireball }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			Assert.Equal(BoardAndWeaponFixture.Frostbolt, g.Player1.DeckZone.TopCard.Card.Id);
			Assert.Equal(BoardAndWeaponFixture.Moonfire, g.Player1.DeckZone.First().Card.Id);
		}

		[Fact]
		public void MidaPureLight_DeathrattleShufflesAFragmentThatResummonsMidaWhenDrawn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(g.Player1);
			Minion mida = FixtureGameBuilder.PlayMinion(g, "ONY_028");
			Assert.True(mida.HasDivineShield);
			Assert.True(mida.HasLifeSteal);
			FixtureGameBuilder.Kill(g, mida);
			Assert.Equal("ONY_028t", Assert.Single(g.Player1.DeckZone).Card.Id);
			CardPlayTestHelper.PassRound(g);
			Assert.Empty(g.Player1.DeckZone);
			Assert.Empty(g.Player1.HandZone);
			Minion back = Assert.Single(g.Player1.BoardZone);
			Assert.Equal("ONY_028", back.Card.Id);
		}

		[Fact]
		public void Rivendare_DeathrattleShufflesTheOtherThreeHorsemen()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.ClearDeck(g.Player1);
			Minion rivendare = FixtureGameBuilder.PlayMinion(g, "NX2_034");
			FixtureGameBuilder.Kill(g, rivendare);
			Assert.Equal(new[] { "NX2_034t", "NX2_034t1", "NX2_034t2" },
				g.Player1.DeckZone.Select(p => p.Card.Id).OrderBy(i => i).ToArray());
		}

		[Fact]
		public void Horsemen_LastOfTheFourDyingDestroysTheEnemyHero()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			foreach (string id in new[] { "NX2_034", "NX2_034t", "NX2_034t1" })
				FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, id));
			Assert.False(g.Player2.Hero.ToBeDestroyed);
			Assert.True(g.Player2.Hero.Health > 0);
			FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "NX2_034t2"));
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void Horsemen_ThreeDeadIsNotEnough()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			foreach (string id in new[] { "NX2_034t", "NX2_034t1", "NX2_034t2" })
				FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, id));
			Assert.NotEqual(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void LorthemarTheron_DoublesTheStatsOfMinionsInTheDeckOnly()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			var deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "RLK_593");
			var yeti = (Minion)deck[1];
			Assert.Equal(8, yeti.AttackDamage);
			Assert.Equal(10, yeti.Health);
			Assert.Equal(BoardAndWeaponFixture.Fireball, deck[0].Card.Id);
		}

		[Fact]
		public void TearReality_AddsTwoMageSpellsFromThePastCostingTwoLess()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(g, "NX2_001");
			var hand = g.Player1.HandZone.ToArray();
			Assert.Equal(2, hand.Length);
			Assert.All(hand, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				// multi-class Mage spells (Protoss SC_750/SC_753) joined the pool; the card's pool is Cards.IsClassCard.
				Assert.True(SabberStoneCore.Model.Cards.IsClassCard(p.Card, CardClass.MAGE), p.Card.Id);
				Assert.DoesNotContain(p.Card, SabberStoneCore.Model.Cards.AllStandard);
				Assert.Equal(System.Math.Max(0, p.Card.Cost - 2), p.Cost);
			});
		}

		[Fact]
		public void WarpDrive_DrawsTwoAndDiscountsThemOnlyWhileBuildingAStarship()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "GDB_474");
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(4, p.Cost));

			Game g2 = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(g2.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.Kill(g2, CardPlayTestHelper.Board(g2.Player1, "GDB_101"));
			Assert.NotNull(SabberStoneCore.Actions.StarshipMechanics.Construction(g2.Player1));
			CardPlayTestHelper.PlayFromHand(g2, "GDB_474");
			Assert.Equal(2, g2.Player1.HandZone.Count);
			Assert.All(g2.Player1.HandZone, p => Assert.Equal(2, p.Cost));
		}

		[Fact]
		public void SoulboundSpire_DeathrattleSummonsAMinionCostingItsAttack()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion spire = CardPlayTestHelper.Board(g.Player1, "GDB_112");
			FixtureGameBuilder.Kill(g, spire);
			// the dying piece also starts the (dormant) Starship, which is not the summoned minion
			Minion summoned = Assert.Single(g.Player1.BoardZone, m => !m.Card.Id.StartsWith("GDB_100"));
			Assert.Equal(2, summoned.Card.Cost);
		}

		[Fact]
		public void Circadiamancer_AddsAnEightCostMinionThatGetsCheaperEveryTurnStart()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "TIME_102");
			IPlayable added = Assert.Single(g.Player1.HandZone);
			Assert.Equal(CardType.MINION, added.Card.Type);
			Assert.Equal(8, added.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(7, added.Cost);
		}

		[Fact]
		public void DangerousVariant_TransformsAtTheStartOfYourTurnIntoAFiveCostMinion()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion variant = FixtureGameBuilder.PlayMinion(g, "TIME_049");
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal("TIME_049", Assert.Single(g.Player1.BoardZone).Card.Id);
			CardPlayTestHelper.EndTurn(g);
			Minion now = Assert.Single(g.Player1.BoardZone);
			Assert.NotEqual("TIME_049", now.Card.Id);
			Assert.Equal(5, now.Card.Cost);
			Assert.Equal(CardType.MINION, now.Card.Type);
		}

		[Fact]
		public void WatcherOfTheSun_GetsARandomHolySpell_ForgedAlsoRestoresSix()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(g, "TTN_039");
			IPlayable spell = Assert.Single(g.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.Equal(5, spell.Card[GameTag.SPELL_SCHOOL]);

			Game g2 = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			g2.Player1.Hero.Damage = 10;
			FixtureGameBuilder.PlayMinion(g2, "TTN_039t");
			Assert.Equal(26, g2.Player1.Hero.Health);
			Assert.Equal(5, Assert.Single(g2.Player1.HandZone).Card[GameTag.SPELL_SCHOOL]);
		}

		[Fact]
		public void ChaosSupplicant_CastsARandomSameCostSpellOfAnotherClassAfterYourSpell()
		{
			// Use a roll whose spell does not create additional spell entities.
			Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST, 251956);
			FixtureGameBuilder.PlayMinion(g, "CATA_786");
			int lastId = g.IdEntityDic.Values.OfType<IPlayable>().Max(p => p.Id);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Frostbolt, g.Player2.Hero);
			var cast = FixtureGameBuilder.CreatedAfter(g, lastId, g.Player1).OfType<Spell>().Where(sp => sp.Card.Id != BoardAndWeaponFixture.Frostbolt).ToList();
			Spell random = Assert.Single(cast);
			Assert.Equal(2, random.Card.Cost);
			Assert.NotEqual(CardClass.ROGUE, random.Card.Class);
			Assert.NotEqual(CardClass.NEUTRAL, random.Card.Class);
		}

		[Fact]
		public void Glaciate_DiscoversAnEightCostMinionSummonsItFrozen()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			g.SetRandomSeed(1);
			CardPlayTestHelper.PlayFromHand(g, "CORE_AV_107");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, o => Assert.True(o.Type == CardType.MINION && o.Cost == 8));
			CardPlayTestHelper.Pick(g);
			Minion summoned = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(offers[0].Id, summoned.Card.Id);
			Assert.True(summoned.IsFrozen);
		}

		[Fact]
		public void Techysaurus_CostsOneLessPerCardPlayedThatDidNotStartInTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable techy = CardPlayTestHelper.Hand(g, "DINO_409");
			Assert.Equal(7, techy.Cost);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Elemental);
			Assert.Equal(6, techy.Cost);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Elemental);
			Assert.Equal(5, techy.Cost);
		}
	}
}
