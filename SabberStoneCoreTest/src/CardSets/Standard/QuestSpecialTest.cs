// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class QuestSpecialTest
	{
		[Fact]
		public void RestoreTheWild_CountsDistinctOwnTurnsAndRewardsAWeaponThatBuffsAfterAnAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			var quest = (Spell)CardPlayTestHelper.PlayFromHand(game, "TLC_239");
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_172");
			Assert.Equal(0, quest.QuestProgress);
			Minion seventh = FixtureGameBuilder.PlayMinion(game, "CS2_172");
			Assert.Equal(1, quest.QuestProgress);
			FixtureGameBuilder.Kill(game, seventh);
			FixtureGameBuilder.PlayMinion(game, "CS2_172");
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, quest.QuestProgress);
			Assert.Same(game.Player1.GraveyardZone, quest.Zone);

			IPlayable reward = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "TLC_239t");
			Assert.Equal(3, reward.Cost);
			CardPlayTestHelper.Play(game, reward);
			Weapon weapon = Assert.IsType<Weapon>(game.Player1.Hero.Weapon);
			Assert.Equal(2, weapon.AttackDamage);
			Assert.Equal(5, weapon.Durability);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(4, weapon.Durability);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone.ToArray(), minion =>
			{
				Assert.Equal(5, minion.AttackDamage);
				Assert.Equal(4, minion.Health);
			});
		}

		[Fact]
		public void EscapeTheUnderfel_RequiresSixTemporaryPlaysAndOffersOneSacrificePerTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			var quest = (Spell)CardPlayTestHelper.PlayFromHand(game, "TLC_446");
			CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Equal(0, quest.QuestProgress);
			for (int i = 0; i < 6; i++)
			{
				if (i == 3)
					CardPlayTestHelper.PassRound(game);
				CardPlayTestHelper.PlayFromHand(game, "GIFT_02");
				int frostbolt = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(card => card.Id == "CS2_024");
				IPlayable temporary = CardPlayTestHelper.Pick(game, frostbolt);
				Assert.True(LocationAndEnchantFixture.IsTemporary(temporary));
				CardPlayTestHelper.Play(game, temporary, game.Player2.Hero);
				Assert.Equal(i + 1, quest.QuestProgress);
			}
			Assert.Same(game.Player1.GraveyardZone, quest.Zone);
			IPlayable reward = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "TLC_446t");
			Assert.Equal(5, reward.Cost);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, reward);

			Minion rift = Assert.Single(game.IdEntityDic.Values.OfType<Minion>(),
				minion => minion.Card.Id == "TLC_446t1" && minion.Zone == game.Player1.BoardZone);
			Assert.True(rift.Untouchable);
			IPlayable sacrifice = CardPlayTestHelper.Hand(game, "BT_300");
			int deckSize = game.Player1.DeckZone.Count;
			var use = Assert.Single(game.Player1.Options().OfType<UseUnderfelRiftTask>(), option =>
				option.Source == rift && option.SacrificedCardId == sacrifice.Id);
			Game clone = game.Clone(resetRandomSeed: false);
			var cloneUse = Assert.Single(clone.Player1.Options().OfType<UseUnderfelRiftTask>(), option =>
				option.Source.Id == rift.Id && option.SacrificedCardId == sacrifice.Id);
			Assert.True(clone.Process(cloneUse));
			Assert.Same(clone.Player1.SetasideZone, clone.IdEntityDic[sacrifice.Id].Zone);
			Assert.Same(game.Player1.HandZone, sacrifice.Zone);
			Assert.True(game.Process(use));
			Assert.Same(game.Player1.SetasideZone, sacrifice.Zone);
			Assert.Equal(deckSize, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player1.BoardZone.Count(minion => minion != rift));
			Assert.All(game.Player1.BoardZone.Where(minion => minion != rift), beast =>
			{
				Assert.True(beast.IsRace(Race.BEAST));
				Assert.True(beast.IsRace(Race.DEMON));
			});
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == rift);
			CardPlayTestHelper.PassRound(game);
			Assert.Contains(game.Player1.Options(), option => option.Source == rift);
		}
	}
}
