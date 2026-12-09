// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// follow-up: public dormant transitions and no-target casts.
    /// The action under test always goes through Controller.Options() -> Game.Process().
    /// </summary>
    public class DormantFollowupTest
    {
        [Fact]
        public void Maiev_WithNoAvailableMinionTarget_StaysOnBoardWithoutThrowing()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);

            Minion played = (Minion)CardPlayTestHelper.PlayFromHand(game, "BT_737");

            Assert.Contains(played, game.Player1.BoardZone);
            Assert.DoesNotContain(played, game.Player1.GraveyardZone);
        }

        [Fact]
        public void RedCard_WithNoAvailableMinionTarget_IsDiscardedWithoutThrowing()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);

            Spell played = (Spell)CardPlayTestHelper.PlayFromHand(game, "TOY_644");

            Assert.Contains(played, game.Player1.GraveyardZone);
        }

        [Fact]
        public void ThoriBelore_DeathDormantTransitionKeepsBoardCountConsistent()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion thori = CardPlayTestHelper.Board(game.Player1, "RLK_604");
            thori.Damage = thori.BaseHealth - 1;

            Spell fireball = (Spell)CardPlayTestHelper.Hand(game, "CS2_008");
            CardPlayTestHelper.Play(game, fireball, thori);

            Assert.Contains(thori, game.Player1.BoardZone);
            Assert.True(thori.Untouchable);
            Assert.Equal(0, game.Player1.BoardZone.CountExceptUntouchables);
            Assert.Empty(game.Player1.BoardZone.GetAll());
        }

        [Fact]
        public void DormantMindbreakerCopy_DoesNotActivateControllerAura()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion celestia = (Minion)CardPlayTestHelper.PlayFromHand(game, "BOT_555");

            // This is the metadata carried by the copied dormant entity in the
            // clone repro.  The transition itself is still a public play action.
            IPlayable dormantMindbreaker = CardPlayTestHelper.Hand(game, "ICC_902", game.Player2);
            dormantMindbreaker[GameTag.DORMANT] = 1;

            CardPlayTestHelper.EndTurn(game);
            PlayerTask play = game.CurrentPlayer.Options().Single(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(task.Source, dormantMindbreaker));
            Assert.True(game.Process(play));

            Assert.Equal("ICC_902", celestia.Card.Id);
            Assert.True(celestia.Untouchable);
            Assert.Null(celestia.OngoingEffect);
            Assert.DoesNotContain(game.Auras, aura => aura.Owner?.Id == celestia.Id);
        }

        [Fact]
        public void FloopyTransformIntoLocation_KeepsUntouchableCountSynchronized()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            game.Player1.BaseMana = 30;

            // Floopy's board copy is transformed twice by public card plays:
            // Blood-Queen -> Dr. Morrigan -> Shrine of Twilight.  The last
            // card carries the static UNTOUCHABLE tag while it occupies the
            // same board slot, which is the sequence that used to leave the
            // BoardZone counter stale before Fel Cannon enumerated minions.
            CardPlayTestHelper.Board(game.Player1, "GVG_020");
            CardPlayTestHelper.Hand(game, "BOT_434");
            CardPlayTestHelper.PlayFromHand(game, "ICC_841");
            IPlayable floopyCopy = game.Player1.HandZone.Single(entity => entity.Card.Id == "ICC_841");
            CardPlayTestHelper.Play(game, floopyCopy);
            CardPlayTestHelper.PlayFromHand(game, "BOT_433");
            CardPlayTestHelper.PlayFromHand(game, "CATA_492");

            Assert.Contains(game.Player1.BoardZone,
                entity => entity.Card.Id == "CATA_492" && entity.Card.Untouchable);
            Assert.Equal(game.Player1.BoardZone.Count(entity => !entity.Untouchable),
                game.Player1.BoardZone.CountExceptUntouchables);

            // Fel Cannon's TURN_END IncludeTask uses BoardZone.CopyTo.  This
            // is the public action that previously threw after the transform.
            CardPlayTestHelper.EndTurn(game);
        }

    }
}
