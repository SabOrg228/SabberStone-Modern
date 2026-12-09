// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class RaptorFollowupTest
	{
		[Fact]
		public void Raptor_CopiedAstralMediatorDeathrattleResolvesAThreeCostSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion mediator = CardPlayTestHelper.Board(game.Player1, "BE_256");
			var raptor = (Minion)CardPlayTestHelper.PlayFromHand(game, "LOE_019", mediator);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			game.SetRandomSeed(251955);
			var resolved = new List<Spell>();
			game.TriggerManager.SpellCastResolvedTrigger += entity =>
			{
				if (entity is Spell spell && spell.Id != fireball.Id)
					resolved.Add(spell);
			};

			CardPlayTestHelper.Play(game, fireball, raptor);

			Assert.Contains(raptor, game.Player1.GraveyardZone);
			Assert.Equal(3, Assert.Single(resolved).Card.Cost);
		}

		[Fact]
		public void Raptor_GrantedDeathrattleKeepsItsCapturedCardPayload()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion body = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion cube = (Minion)CardPlayTestHelper.PlayFromHand(game, "LOOT_161", body);
			game.Player1.UsedMana = 0;
			Minion raptor = (Minion)CardPlayTestHelper.PlayFromHand(game, "LOE_019", cube);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", raptor);
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_182"));
			Assert.Same(game.Player1.BoardZone, cube.Zone);
		}

		[Fact]
		public void Raptor_CopiesNativeAndGrantedDeathrattles_AndKeepsBothAfterClone()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion creeper = CardPlayTestHelper.Board(game.Player1, "FP1_002");
			Minion vine = CardPlayTestHelper.Board(game.Player1, "TLC_465");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", vine);
			CardPlayTestHelper.EndTurn(game);
			Minion raptor = (Minion)CardPlayTestHelper.PlayFromHand(game, "LOE_019", creeper);
			Assert.Equal(2, raptor.AppliedEnchantments.Count(e => e.Card.Id == "LOE_019e"));
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_029", (Minion)clone.IdEntityDic[raptor.Id]);
			Assert.Equal(2, clone.Player1.BoardZone.Count(m => m.Card.Id == "FP1_002t"));
			Assert.Equal(2, clone.Player1.BoardZone.Sum(m => m.AppliedEnchantments?.Count(e => e.Card.Id == "TLC_465e") ?? 0));
			Assert.Same(game.Player1.BoardZone, raptor.Zone);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "FP1_002t");
		}
	}
}
