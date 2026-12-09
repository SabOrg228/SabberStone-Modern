// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class CloneFollowupTest
	{
		[Fact]
		public void MalGanisDies_BothHeroesLoseImmunityAndTakeFatigueAgain()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion one = CardPlayTestHelper.Board(game.Player1, "GVG_021");
			Minion two = CardPlayTestHelper.Board(game.Player2, "GVG_021");
			game.DeathProcessingAndAuraUpdate();
			Assert.True(game.Player1.Hero.IsImmune);
			Assert.True(game.Player2.Hero.IsImmune);
			one.IsExhausted = false;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source == one && t.Target == two));
			Assert.False(game.Player1.Hero.IsImmune);
			Assert.False(game.Player2.Hero.IsImmune);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
			CardPlayTestHelper.Clear(game.Player2.DeckZone);
			int health = game.Player2.Hero.Health;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.END_TURN));
			Assert.Equal(health - 1, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void Transmogrifier_TransformedPortalStaysInHandAndClonesExactly(bool glinda)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			if (glinda) CardPlayTestHelper.PlayFromHand(game, "GIL_618");
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "DRG_092");
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.Clear(game.Player1.DeckZone);
			IPlayable portal = Entity.FromCard(game.Player1, Cards.FromId("DAL_582t"));
			game.Player1.DeckZone.Add(portal);
			CardPlayTestHelper.UseHeroPower(game);
			IPlayable transformed = game.IdEntityDic[portal.Id];
			Assert.Equal(CardType.MINION, transformed.Card.Type);
			Assert.Same(transformed, game.Player1.HandZone.Single(p => p.Id == portal.Id));
			Assert.Equal(Zone.HAND, transformed.Zone.Type);
			Assert.DoesNotContain(game.Player1.BoardZone, p => p.Card.Id == "DAL_582t2");
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(game.Hash(), clone.Hash());
			clone.Player1.HandZone.Remove(clone.IdEntityDic[portal.Id]);
			Assert.Contains(game.Player1.HandZone, p => p.Id == portal.Id);
		}

		[Fact]
		public void TwoMindbreakersDyingTogether_RemoveBothControllerAurasBeforeCloning()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion one = CardPlayTestHelper.Board(game.Player1, "ICC_902");
			Minion two = CardPlayTestHelper.Board(game.Player2, "ICC_902");
			game.DeathProcessingAndAuraUpdate();
			one.AttackDamage = 5;
			two.AttackDamage = 5;
			one.IsExhausted = false;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source == one && t.Target == two));
			Assert.Null(one.OngoingEffect);
			Assert.Null(two.OngoingEffect);
			Game clone = game.Clone(resetRandomSeed: false);
			Assert.Equal(game.Hash(), clone.Hash());
			Assert.DoesNotContain(game.Auras, a => a.Owner?.Card.Id == "ICC_902");
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void CelestiaCopyOfMindbreaker_DyingLeavesNoClonableAura(bool sleep)
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion celestia = (Minion)CardPlayTestHelper.PlayFromHand(game, "BOT_555");
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.END_TURN));
			game.Player2.BaseMana = 10;
			Minion mindbreaker = (Minion)CardPlayTestHelper.PlayFromHand(game, "ICC_902");
			Assert.Equal("ICC_902", celestia.Card.Id);
			if (sleep)
			{
				CardPlayTestHelper.PlayFromHand(game, "BT_737", celestia);
				CardPlayTestHelper.PassRound(game);
				CardPlayTestHelper.PassRound(game);
				Assert.False(celestia.Untouchable);
			}
			celestia.Damage = celestia.BaseHealth - 1;
			mindbreaker.Damage = mindbreaker.BaseHealth - 1;
			mindbreaker.IsExhausted = false;
			game.Process(game.CurrentPlayer.Options().Single(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source == mindbreaker && t.Target == celestia));
			Assert.DoesNotContain(game.Auras, a => a.Owner?.Card.Id == "ICC_902");
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}
	}
}
