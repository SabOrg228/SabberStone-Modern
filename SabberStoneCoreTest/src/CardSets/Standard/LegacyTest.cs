// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class LegacyTest
	{
		[Fact]
		public void Aegwynn_PassesSpellDamageAndTheDeathrattleThroughTwoMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_231", "JAM_009", "CS2_029");
			Minion guardian = FixtureGameBuilder.PlayMinion(game, "LEG_CS3_001");
			Assert.Equal(2, guardian.SpellPower);
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", guardian);
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Contains(deck[2], game.Player1.HandZone);
			Assert.Contains(deck[3], game.Player1.HandZone);
			CardPlayTestHelper.PassRound(game);
			Minion wisp = (Minion)deck[1];
			CardPlayTestHelper.Play(game, wisp);
			Assert.Equal(2, game.Player1.CurrentSpellPower);
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_008", (Minion)clone.IdEntityDic[wisp.Id]);
			CardPlayTestHelper.PassRound(clone);
			var yeti = (Minion)clone.IdEntityDic[deck[0].Id];
			CardPlayTestHelper.Play(clone, yeti);
			Assert.Equal(2, clone.Player1.CurrentSpellPower);
			Assert.Same(wisp, Assert.Single(game.Player1.BoardZone));
			Assert.Same(deck[0], game.Player1.DeckZone.TopCard);
		}

		[Fact]
		public void Deathwing_DestroysBothSidesAndDiscardsOncePerOtherMinion()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_008");
			CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Hand(game, "CS2_023");
			Minion deathwing = FixtureGameBuilder.PlayMinion(game, "LEG_CS3_036");
			Assert.Same(deathwing, Assert.Single(game.Player1.BoardZone));
			Assert.Empty(game.Player2.BoardZone);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void Possessifier_SummonsTwoRushRebornFighters()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "LEG_RLK_077");
			Minion[] fighters = game.Player1.BoardZone.Where(m => m.Card.Id == "RLK_077t").ToArray();
			Assert.Equal(2, fighters.Length);
			Assert.All(fighters, m =>
			{
				Assert.Equal((1, 1), (m.AttackDamage, m.Health));
				Assert.True(m.IsRush);
				Assert.Equal(1, m[GameTag.REBORN]);
			});
			CardPlayTestHelper.Attack(game, fighters[0], enemy);
			Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "RLK_077t" && m[GameTag.HAS_BEEN_REBORN] == 1);
		}

		[Fact]
		public void NoxiousCadaver_CanTargetTheEnemyHeroAndDamagesItsOwnHero()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			IPlayable cadaver = CardPlayTestHelper.Hand(game, "LEG_RLK_079");
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Assert.Null(CardPlayTestHelper.PlayOption(game, cadaver, ally));
			CardPlayTestHelper.Play(game, cadaver, game.Player2.Hero);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void LordMarrowgar_SpendsEveryCorpseAndBuffsTheGolemForOverflow()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1[GameTag.CORPSES] = 4;
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "LEG_RLK_085");
			Minion golem = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "RLK_085t");
			Assert.Equal((7, 7), (golem.AttackDamage, golem.Health));
			Assert.Equal(0, game.Player1[GameTag.CORPSES]);
			Assert.Equal(4, game.Player1[GameTag.CORPSES_SPENT_THIS_GAME]);
			CardPlayTestHelper.Attack(game, golem, enemy);
			FixtureGameBuilder.Kill(game, golem);
			Assert.Equal(0, game.Player1[GameTag.CORPSES]);
		}

		[Theory]
		[InlineData(1, 1, 1)]
		[InlineData(2, 0, 2)]
		public void Defrost_DrawsTheSecondCardOnlyWhenTwoCorpsesAreAvailable(int corpses, int left, int drawn)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1[GameTag.CORPSES] = corpses;
			CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "LEG_RLK_101");
			Assert.Equal(left, game.Player1[GameTag.CORPSES]);
			Assert.Equal(drawn, game.Player1.HandZone.Count);
			Assert.Equal(2 - drawn, game.Player1.DeckZone.Count);
		}

		[Theory]
		[InlineData("CS2_026", 2)]
		[InlineData("CS2_029", 0)]
		public void OverseerFrigidara_DamagesAllEnemiesOnlyForTwoFrostSpells(string secondSpell, int expectedDamage)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_024", secondSpell, "CS2_182");
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "LEG_RLK_224");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(deck.Take(2), card => Assert.Contains(card, game.Player1.HandZone));
			Assert.Same(deck[2], game.Player1.DeckZone.TopCard);
			Assert.Equal(30 - expectedDamage, game.Player2.Hero.Health);
			Assert.Equal(expectedDamage, enemy.Damage);
			Assert.Equal(0, ally.Damage);
		}

		[Theory]
		[InlineData(1, 2, false)]
		[InlineData(2, 0, true)]
		public void YmirjarDeathbringer_CanSpendItsOwnCorpse(int corpses, int left, bool raised)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			game.Player1[GameTag.CORPSES] = corpses;
			Minion deathbringer = FixtureGameBuilder.PlayMinion(game, "LEG_RLK_226");
			FixtureGameBuilder.Kill(game, deathbringer);
			Assert.Equal(left, game.Player1[GameTag.CORPSES]);
			if (raised)
			{
				Minion ymirjar = Assert.Single(game.Player1.BoardZone);
				Assert.Equal("RLK_226t", ymirjar.Card.Id);
				Assert.True(ymirjar.HasTaunt);
				Assert.Equal((3, 3), (ymirjar.AttackDamage, ymirjar.Health));
				FixtureGameBuilder.Kill(game, ymirjar);
				Assert.Equal(0, game.Player1[GameTag.CORPSES]);
			}
			else
				Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void GraveyardShift_SummonsTwoOneOneRebornZombies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "LEG_RLK_705");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, zombie =>
			{
				Assert.Equal("RLK_705t", zombie.Card.Id);
				Assert.Equal(1, zombie[GameTag.REBORN]);
				Assert.Equal((1, 1), (zombie.AttackDamage, zombie.Health));
			});
		}

		[Fact]
		public void RimeSculptor_SummonsTwoElementalsWhoseDeathsDealTwoDamageEach()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			FixtureGameBuilder.PlayMinion(game, "LEG_RLK_752");
			Minion[] elementals = game.Player1.BoardZone.Where(m => m.Card.Id == "RLK_907t").ToArray();
			Assert.Equal(2, elementals.Length);
			foreach (Minion elemental in elementals)
			{
				Assert.Equal((2, 1), (elemental.AttackDamage, elemental.Health));
				FixtureGameBuilder.Kill(game, elemental);
			}
			Assert.Equal(26, game.Player2.Hero.Health);
		}
	}
}
