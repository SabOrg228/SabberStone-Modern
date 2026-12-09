// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WondersTest
	{
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ClericDiscoversAnActualSpellFromDeckAfterHealing(bool heal)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_024");
			if (heal)
			{
				game.Player1.Hero.Damage = 3;
				CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
			}
			FixtureGameBuilder.PlayMinion(game, "WC_803");
			if (heal)
			{
				Assert.Equal("CS2_024", Assert.Single(CardPlayTestHelper.ChoiceCards(game)).Id);
				Pick(game);
				Assert.Same(deck[1], Assert.Single(game.Player1.HandZone));
				Assert.Same(deck[0], Assert.Single(game.Player1.DeckZone));
			}
			else
			{
				Assert.Null(game.Player1.Choice);
				Assert.Equal(2, game.Player1.DeckZone.Count);
			}
		}

		[Fact]
		public void FloecasterCountsFrozenEnemyMinionsAndHero()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable floecaster = CardPlayTestHelper.Hand(game, "WC_806");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			friendly.IsFrozen = true;
			Assert.Equal(6, floecaster.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", enemy);
			Assert.Equal(4, floecaster.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			Assert.Equal(2, floecaster.Cost);
			CardPlayTestHelper.Play(game, floecaster);
			Assert.Equal(4, game.Player1.RemainingMana);
		}

		[Fact]
		public void CenarionHoldCombinesOneChooseOneCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "WON_015");
			Assert.True(game.Process(game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && o.Source == location)));
			CardPlayTestHelper.PlayFromHand(game, "EX1_169");
			CardPlayTestHelper.PlayFromHand(game, "EX1_154", enemy);
			Assert.Equal(4, enemy.Damage);
			Assert.Contains(deck[0], game.Player1.HandZone);
			IPlayable second = CardPlayTestHelper.Hand(game, "EX1_154");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, second, enemy, 1));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, second, enemy, 2));
		}

		[Fact]
		public void CenarionHoldExpiresAtTheEndOfItsTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "WON_015");
			Assert.True(game.Process(game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && o.Source == location)));
			CardPlayTestHelper.PassRound(game);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable wrath = CardPlayTestHelper.Hand(game, "EX1_154");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, wrath, enemy, 1));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, wrath, enemy, 2));
			CardPlayTestHelper.Play(game, wrath, enemy, 1);
			Assert.Equal(3, enemy.Damage);
		}

		[Fact]
		public void CenarionHoldDoesNotConsumeItsEffectOnAChooseOneHeroPower()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "ICC_832", chooseOne: 1);
			CardPlayTestHelper.PassRound(game);
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "WON_015");
			Assert.True(game.Process(game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && o.Source == location)));
			var powerOptions = CardPlayTestHelper.HeroPowerOptions(game);
			Assert.Equal(new[] { 1, 2 }, powerOptions.Select(o => o.ChooseOne).OrderBy(n => n));
			var armorPower = powerOptions.Single(o => o.ChooseOne == 1);
			Assert.True(game.Process(armorPower));
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "EX1_154", enemy);
			Assert.Equal(4, enemy.Damage);
		}

		[Theory]
		[InlineData("WON_026", 3, GameTag.POISONOUS)]
		[InlineData("WON_039", 2, GameTag.SPELLPOWER)]
		[InlineData("WON_077", 4, GameTag.STEALTH)]
		public void ImposterChangesOnSuccessiveTurnsAndKeepsItsBonus(string id, int cost, GameTag bonus)
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable initial = CardPlayTestHelper.Hand(game, id);
			int previousBonusId = 0;
			for (int i = 0; i < 2; i++)
			{
				CardPlayTestHelper.PassRound(game);
				var shifted = Assert.IsAssignableFrom<Minion>(game.IdEntityDic[initial.Id]);
				Assert.Same(game.Player1.HandZone, shifted.Zone);
				Assert.Equal(cost, shifted.Card.Cost);
				int value = bonus == GameTag.SPELLPOWER ? shifted.SpellPower :
					bonus == GameTag.POISONOUS ? (shifted.Poisonous ? 1 : 0) : (shifted.HasStealth ? 1 : 0);
				Assert.Equal(bonus == GameTag.SPELLPOWER ? shifted.Card.SpellPower + 1 : 1, value);
				Enchantment applied = Assert.Single(shifted.AppliedEnchantments, e => e.Card.Id == id + "e2");
				Assert.NotEqual(previousBonusId, applied.Id);
				previousBonusId = applied.Id;
			}
		}

		[Fact]
		public void ChromieCastsTheChosenEpochAndShufflesTheOtherThree()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "WON_041");
			string[] ids = { "WON_041t", "WON_041t2", "WON_041t3", "WON_041t4" };
			Assert.Equal(ids, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(id => id));
			Pick(game, "WON_041t4");
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
			Assert.Equal(4, game.Player1.DeckZone.Count);
			Assert.Equal(ids.Take(3), game.Player1.DeckZone.Select(c => c.Card.Id)
				.Where(id => ids.Contains(id)).OrderBy(id => id));
		}

		[Fact]
		public void TimelessBlessingUsesFourDifferentMinionsAndDescendingBonuses()
		{
			Game game = FixtureGameBuilder.NewGame();
			var hand = Enumerable.Range(0, 4).Select(_ => (Minion)CardPlayTestHelper.Hand(game, "CS2_182")).ToArray();
			IPlayable spell = CardPlayTestHelper.Hand(game, "WON_051");
			IPlayable unrelated = CardPlayTestHelper.Hand(game, "CS2_024");
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(new[] { 5, 6, 7, 8 }, hand.Select(m => m.AttackDamage).OrderBy(n => n));
			Assert.All(hand, m => Assert.Equal(m.AttackDamage + 1, m.Health));
			Assert.Equal(2, unrelated.Cost);
		}

		[Fact]
		public void JadeTelegramShufflesTheChosenEnemyCardAndSummonsAGolem()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			IPlayable kept = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable picked = CardPlayTestHelper.Hand(game, "CS2_024", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "WON_078");
			Assert.Equal(new[] { "CS2_024", "CS2_182" }, CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(id => id));
			Pick(game, "CS2_024");
			Assert.Same(kept, Assert.Single(game.Player2.HandZone));
			Assert.Contains(picked, game.Player2.DeckZone);
			Minion golem = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(1, golem.AttackDamage);
			Assert.Equal(1, golem.Health);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ScarabLordSummonsAnEnemyGongAndGainsRushOnlyWithCombo(bool combo)
		{
			Game game = FixtureGameBuilder.NewGame();
			if (combo) CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Minion lord = FixtureGameBuilder.PlayMinion(game, "WON_079");
			Assert.Equal(combo, lord.IsRush);
			Minion gong = Assert.Single(game.Player2.BoardZone);
			Assert.Equal("WON_079t", gong.Card.Id);
			Assert.Equal(0, gong.AttackDamage);
			Assert.Equal(1, gong.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", gong);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "WON_079t2"));
		}

		[Fact]
		public void TotallyTotemsSummonsAllFiveBasicTotemsAndOverloadsOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "WON_091");
			Assert.Equal(new[] { "CS2_050", "CS2_051", "CS2_052", "CS2_058", "NEW1_009" },
				game.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(id => id));
			Assert.Equal(1, game.Player1.OverloadOwed);
		}

		[Theory]
		[InlineData("WON_141", 1)]
		[InlineData("WON_142", 2)]
		public void MenagerieBuffsThreeDifferentTypes(string id, int buff)
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_171");
			Minion otherBeast = CardPlayTestHelper.Board(game.Player1, "CS2_171");
			Minion murloc = CardPlayTestHelper.Board(game.Player1, "CS2_168");
			Minion demon = CardPlayTestHelper.Board(game.Player1, "CS2_065");
			Minion vanilla = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, id);
			Assert.Equal(new[] { 0, buff }, new[] { beast.AttackDamage - beast.Card.ATK,
				otherBeast.AttackDamage - otherBeast.Card.ATK }.OrderBy(n => n));
			Assert.Equal(new[] { 0, buff }, new[] { beast.Health - beast.Card.Health,
				otherBeast.Health - otherBeast.Card.Health }.OrderBy(n => n));
			Assert.All(new[] { murloc, demon }, m =>
			{
				Assert.Equal(m.Card.ATK + buff, m.AttackDamage);
				Assert.Equal(m.Card.Health + buff, m.Health);
			});
			Assert.Equal(vanilla.Card.ATK, vanilla.AttackDamage);
		}

		[Fact]
		public void EyestalkKeepsRitualStatsWhileInTheDeck()
		{
			Game game = FixtureGameBuilder.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "WON_144");
			FixtureGameBuilder.PlayMinion(game, "OG_162");
			CardPlayTestHelper.PassRound(game);
			var eyestalk = (Minion)deck[0];
			Assert.Same(game.Player1.HandZone, eyestalk.Zone);
			Assert.Equal(3, eyestalk.AttackDamage);
			Assert.Equal(3, eyestalk.Health);
			CardPlayTestHelper.Play(game, eyestalk);
			Assert.True(eyestalk.HasTaunt);
			Assert.True(eyestalk.HasLifeSteal);
		}

		[Fact]
		public void EyestalkMirrorsTheSeparateAttackAndHealthGainsFromBladeOfCthun()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			var friendly = (Minion)CardPlayTestHelper.Hand(game, "WON_144");
			var enemy = (Minion)CardPlayTestHelper.Hand(game, "WON_144", game.Player2);
			Minion sacrificed = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "OG_282", sacrificed);

			Assert.Same(game.Player2.GraveyardZone, sacrificed.Zone);
			Assert.Equal(5, friendly.AttackDamage);
			Assert.Equal(6, friendly.Health);
			Assert.Equal(1, enemy.AttackDamage);
			Assert.Equal(1, enemy.Health);
		}

		private static void Pick(Game game, string id = null)
		{
			int index = id == null ? 0 : CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == id);
			Assert.True(game.Process(game.CurrentPlayer.Options()[index]));
		}
	}
}
