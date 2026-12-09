// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Deathrattle family of Ashes of Outland (given Deathrattles, Deathrattles that read the
	/// dying minion, Al'ar's delayed resurrection, Teron Gorefiend).
	/// </summary>
	public class DeathrattleTest
	{
		[Fact]
		public void Starscryer_BT_014_DrawsASpellNotTheTopMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_186", "CS2_186");
			Minion star = FixtureGameBuilder.PlayMinion(game, "BT_014");
			Assert.Equal(3, star.AttackDamage);
			Assert.Equal(1, star.Health);
			FixtureGameBuilder.Kill(game, star);

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_029");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_186"));
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void Starscryer_BT_014_NoSpellInDeck_DrawsNothing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_186", "CS2_186");
			Minion star = FixtureGameBuilder.PlayMinion(game, "BT_014");
			FixtureGameBuilder.Kill(game, star);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_186");
		}

		[Fact]
		public void LibramOfWisdom_BT_025_BuffsAndReturnsItselfOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "CS2_186");
			IPlayable libram = CardPlayTestHelper.Hand(game, "BT_025");
			Assert.Equal(2, libram.Cost);
			CardPlayTestHelper.Play(game, libram, golem);
			Assert.Equal(8, golem.AttackDamage);
			Assert.Equal(8, golem.Health);
			Assert.True(golem.HasDeathrattle);
			Assert.Empty(game.Player1.HandZone);

			FixtureGameBuilder.Kill(game, golem);
			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BT_025");
		}

		[Fact]
		public void VividSpores_BT_101_FriendlyMinionsResummonOnce()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "CS2_186");
			golem.Damage = 3;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			IPlayable spores = CardPlayTestHelper.Hand(game, "BT_101");
			Assert.Equal(4, spores.Cost);
			CardPlayTestHelper.Play(game, spores);
			Assert.True(golem.HasDeathrattle);
			Assert.False(enemy.HasDeathrattle);

			FixtureGameBuilder.Kill(game, golem);
			Minion again = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CS2_186", again.Card.Id);
			Assert.NotSame(golem, again);
			Assert.Equal(7, again.Health);
			Assert.False(again.HasDeathrattle);

			FixtureGameBuilder.Kill(game, again);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void RustswornCultist_BT_160_OtherFriendlyMinionsSummonADemon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "CS2_186");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion cultist = FixtureGameBuilder.PlayMinion(game, "BT_160");
			Assert.Equal(3, cultist.AttackDamage);
			Assert.True(golem.HasDeathrattle);
			Assert.False(cultist.HasDeathrattle);
			Assert.False(enemy.HasDeathrattle);

			FixtureGameBuilder.Kill(game, golem);
			Minion devil = Assert.Single(game.Player1.BoardZone, m => m != cultist);
			Assert.Equal("BT_160t", devil.Card.Id);
			Assert.Equal(1, devil.AttackDamage);
			Assert.Equal(1, devil.Health);
			Assert.True(devil.IsRace(Race.DEMON));
		}

		[Fact]
		public void AugmentedPorcupine_BT_201_SplitsItsCurrentAttackAmongEnemies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_186");
			Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_186");
			Minion porcupine = FixtureGameBuilder.PlayMinion(game, "BT_201");
			Assert.True(porcupine.IsRace(Race.BEAST));
			Assert.True(porcupine.IsRace(Race.MECHANICAL));
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", porcupine); // Blessing of Might: +3 Attack
			Assert.Equal(5, porcupine.AttackDamage);

			FixtureGameBuilder.Kill(game, porcupine);
			int dealt = (30 - game.Player2.Hero.Health) + enemy.Damage;
			Assert.Equal(5, dealt);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void Helboar_BT_202_BuffsOnlyABeastInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			IPlayable snapjaw = CardPlayTestHelper.Hand(game, "CS2_119"); // Oasis Snapjaw 2/7 Beast
			IPlayable golem = CardPlayTestHelper.Hand(game, "CS2_186");
			Minion boar = FixtureGameBuilder.PlayMinion(game, "BT_202");
			FixtureGameBuilder.Kill(game, boar);

			Assert.Equal(3, ((Minion)snapjaw).AttackDamage);
			Assert.Equal(8, ((Minion)snapjaw).Health);
			Assert.Equal(7, ((Minion)golem).AttackDamage);
			Assert.Equal(7, ((Minion)golem).Health);
		}

		[Fact]
		public void ScrapGolem_BT_249_GainsArmorEqualToItsAttackOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion scrap = FixtureGameBuilder.PlayMinion(game, "BT_249");
			Assert.True(scrap.HasTaunt);
			Assert.Equal(4, scrap.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", scrap);
			Assert.Equal(7, scrap.AttackDamage);
			FixtureGameBuilder.Kill(game, scrap);
			Assert.Equal(7, game.Player1.Hero.Armor);
		}

		[Fact]
		public void FelSummoner_BT_509_SummonsADemonFromHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
			IPlayable voidwalker = CardPlayTestHelper.Hand(game, "CS2_065");
			IPlayable golem = CardPlayTestHelper.Hand(game, "CS2_186");
			Minion summoner = FixtureGameBuilder.PlayMinion(game, "BT_509");
			Assert.Equal(8, summoner.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, summoner);

			Assert.Same(voidwalker, Assert.Single(game.Player1.BoardZone));
			Assert.Contains(golem, game.Player1.HandZone);
			Assert.DoesNotContain(voidwalker, game.Player1.HandZone);
		}

		[Fact]
		public void FelSummoner_BT_509_NoDemonInHand_SummonsNothing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "CS2_186");
			Minion summoner = FixtureGameBuilder.PlayMinion(game, "BT_509");
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, summoner);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void Alar_BT_735_AshesResurrectAlarAtStartOfOwnersNextTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion alar = FixtureGameBuilder.PlayMinion(game, "BT_735");
			Assert.Equal(7, alar.AttackDamage);
			Assert.True(alar.IsRace(Race.ELEMENTAL));
			Assert.True(alar.IsRace(Race.BEAST));
			FixtureGameBuilder.Kill(game, alar);

			Minion ashes = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BT_735t", ashes.Card.Id);
			Assert.Equal(0, ashes.AttackDamage);
			Assert.Equal(3, ashes.Health);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal("BT_735t", Assert.Single(game.Player1.BoardZone).Card.Id);
			CardPlayTestHelper.EndTurn(game);
			Minion reborn = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BT_735", reborn.Card.Id);
			Assert.Equal(7, reborn.AttackDamage);
			Assert.Equal(3, reborn.Health);
			Assert.True(reborn.HasDeathrattle);
		}

		[Fact]
		public void TeronGorefiend_BT_126_DestroysOtherFriendlyMinionsAndResummonsThemBuffed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_186"); // War Golem 7/7
			CardPlayTestHelper.Board(game.Player1, "CS2_168"); // Murloc Raider 2/1
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_186");

			Minion teron = FixtureGameBuilder.PlayMinion(game, "BT_126");
			Assert.Same(teron, Assert.Single(game.Player1.BoardZone));
			Assert.Single(game.Player2.BoardZone);
			Assert.Equal(7, enemy.Health);

			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.Kill(game, teron);
			List<Minion> back = game.Player1.BoardZone.ToList();
			Assert.Equal(new[] { "CS2_168", "CS2_186" }, back.Select(m => m.Card.Id).OrderBy(i => i));
			Minion golem = back.Single(m => m.Card.Id == "CS2_186");
			Minion raider = back.Single(m => m.Card.Id == "CS2_168");
			Assert.Equal(8, golem.AttackDamage);
			Assert.Equal(8, golem.Health);
			Assert.Equal(3, raider.AttackDamage);
			Assert.Equal(2, raider.Health);
		}

		[Fact]
		public void TeronGorefiend_BT_126_SilencedTeronResummonsNothing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_186");
			Minion teron = FixtureGameBuilder.PlayMinion(game, "BT_126");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_203", teron); // Ironbeak Owl: Silence
			FixtureGameBuilder.Kill(game, teron);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "CS2_186");
		}

		[Theory]
		[InlineData("BT_014", 2)]
		[InlineData("BT_025", 2)]
		[InlineData("BT_101", 4)]
		[InlineData("BT_126", 3)]
		[InlineData("BT_160", 4)]
		[InlineData("BT_201", 3)]
		[InlineData("BT_202", 1)]
		[InlineData("BT_249", 5)]
		[InlineData("BT_509", 6)]
		[InlineData("BT_735", 5)]
		public void Root_HasSnapshotCost_AndIsWildOnly(string id, int cost)
		{
			Card card = Cards.FromId(id);
			Assert.Equal(cost, card.Cost);
			Assert.True(card.Implemented, id);
			Assert.Contains(Cards.AllWild, c => c.Id == id);
			Assert.DoesNotContain(Cards.AllStandard, c => c.Id == id);
		}
	}
}
