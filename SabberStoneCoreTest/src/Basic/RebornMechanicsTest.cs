// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.Basic
{
    /// <summary>
    /// Tests the Reborn mechanic and its limits.
    /// Every root is admitted and played through the public game path before
    /// the authoritative death-processing path is exercised.
    /// </summary>
    public sealed class RebornMechanicsTest
    {
        [Theory]
        [InlineData("ULD_205")]
        [InlineData("ULD_206")]
        [InlineData("ULD_207")]
        [InlineData("ULD_274")]
        [InlineData("ULD_275")]
        [InlineData("ULD_721")]
        [InlineData("ULD_723")]
        public void Reborn_SelectedRootsRestoreAtOneHealthAfterLethal(string cardId)
        {
            Game game = CreateGame();
            Minion original = PlayRoot(game, cardId);

            AssertRootKeywords(cardId, original);
            Assert.Equal(0, original[GameTag.HAS_BEEN_REBORN]);

            original.Kill();

            Assert.Single(game.CurrentPlayer.BoardZone);
            Minion restored = game.CurrentPlayer.BoardZone.Single();
            Assert.NotSame(original, restored);
            Assert.Equal(cardId, restored.Card.Id);
            Assert.Equal(original.Controller.PlayerId, restored.Controller.PlayerId);
            Assert.Equal(1, restored.Health);
            Assert.Equal(1, restored[GameTag.REBORN]);
            Assert.Equal(1, restored[GameTag.HAS_BEEN_REBORN]);
            AssertRootKeywords(cardId, restored);
            Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == cardId);
            Assert.Contains(original, game.CurrentPlayer.GraveyardZone);
        }

        [Fact]
        public void Reborn_DoesNotRepeatAfterReturnedMinionDies()
        {
            Game game = CreateGame();
            Minion original = PlayRoot(game, "ULD_205");

            original.Kill();
            Minion restored = game.CurrentPlayer.BoardZone.Single();
            Assert.Equal(1, restored[GameTag.HAS_BEEN_REBORN]);

            restored.Kill();

            Assert.Empty(game.CurrentPlayer.BoardZone);
            Assert.Contains(original, game.CurrentPlayer.GraveyardZone);
            Assert.Contains(restored, game.CurrentPlayer.GraveyardZone);
        }

        [Fact]
        public void Reborn_RespectsFullBoardCapacity()
        {
            Game game = CreateGame();
            PlayRoot(game, "ULD_205");
            for (int i = 0; i < Game.MAX_MINIONS_ON_BOARD - 1; i++)
                game.ProcessCard<Minion>("Murloc Raider", asZeroCost: true);

            Assert.True(game.CurrentPlayer.BoardZone.IsFull);

            IPlayable candidate = Generic.DrawCard(game.CurrentPlayer, Cards.FromId("ULD_723"));
            candidate.Cost = 0;

            Assert.DoesNotContain(
                game.CurrentPlayer.Options(),
                option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                          option.Source != null &&
                          option.Source.Id == candidate.Id);
        }

        [Fact]
        public void Reborn_PreservesDeathOrderAndLastBoardPosition()
        {
            Game game = CreateGame();
            PlayFiller(game, 0);
            Minion first = PlayRoot(game, "ULD_205", 1);
            PlayFiller(game, 2);
            Minion second = PlayRoot(game, "ULD_723", 3);
            PlayFiller(game, 4);

            first.ToBeDestroyed = true;
            second.ToBeDestroyed = true;
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(1, first.LastBoardPosition);
            Assert.Equal(3, second.LastBoardPosition);
            Assert.Equal(
                new[] { "CS2_168", "ULD_205", "CS2_168", "ULD_723", "CS2_168" },
                game.CurrentPlayer.BoardZone.Select(minion => minion.Card.Id));
            Assert.Equal(1, game.CurrentPlayer.BoardZone[1].Health);
            Assert.Equal(1, game.CurrentPlayer.BoardZone[3].Health);
            Assert.Contains(first, game.CurrentPlayer.GraveyardZone);
            Assert.Contains(second, game.CurrentPlayer.GraveyardZone);
        }

        [Fact]
        public void Reborn_CloneKeepsSourceIsolated()
        {
            Game source = CreateGame();
            Minion sourceMinion = PlayRoot(source, "ULD_205");
            Game clone = source.Clone(resetRandomSeed: false);
            Minion cloneMinion = clone.CurrentPlayer.BoardZone.Single();

            Assert.NotSame(sourceMinion, cloneMinion);
            sourceMinion.Kill();
            cloneMinion.Kill();

            Minion sourceRestored = source.CurrentPlayer.BoardZone.Single();
            Minion cloneRestored = clone.CurrentPlayer.BoardZone.Single();
            Assert.NotSame(sourceRestored, cloneRestored);
            Assert.Equal(1, sourceRestored.Health);
            Assert.Equal(1, cloneRestored.Health);

            sourceRestored.Health = 2;

            Assert.Equal(2, sourceRestored.Health);
            Assert.Equal(1, cloneRestored.Health);
            Assert.Equal(1, cloneRestored[GameTag.HAS_BEEN_REBORN]);
        }

        private static Minion PlayRoot(Game game, string cardId, int zonePosition = -1)
        {
            Card card = Cards.FromId(cardId);
            Assert.NotNull(card);
            Assert.Equal(cardId, card.Id);
            Assert.Equal(CardType.MINION, card.Type);
            Assert.True(card.Implemented);
            Assert.Equal(1, card[GameTag.REBORN]);

            IPlayable entity = Generic.DrawCard(game.CurrentPlayer, card);
            entity.Cost = 0;

            Assert.Contains(
                game.CurrentPlayer.Options(),
                option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                          option.Source != null &&
                          option.Source.Id == entity.Id);
            Assert.True(game.Process(PlayCardTask.Any(game.CurrentPlayer, entity, zonePosition: zonePosition)));

            Minion minion = Assert.IsType<Minion>(entity);
            Assert.Equal(cardId, minion.Card.Id);
            Assert.Equal(game.CurrentPlayer.PlayerId, minion.Controller.PlayerId);
            Assert.Equal(1, minion[GameTag.REBORN]);
            Assert.Contains(minion, game.CurrentPlayer.BoardZone);
            return minion;
        }

        private static void PlayFiller(Game game, int zonePosition)
        {
            game.ProcessCard<Minion>("Murloc Raider", asZeroCost: true, zonePosition: zonePosition);
        }

        private static void AssertRootKeywords(string cardId, Minion minion)
        {
            Assert.Equal(cardId == "ULD_206", minion.IsRush);
            Assert.Equal(cardId == "ULD_207", minion.HasLifeSteal);
            Assert.Equal(cardId == "ULD_274", minion.HasStealth);
            Assert.Equal(cardId == "ULD_275", minion.HasTaunt);
            Assert.Equal(cardId == "ULD_721", minion.HasDivineShield);
        }

        private static Game CreateGame()
        {
            Game game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.MAGE,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.CurrentPlayer.BaseMana = 10;
            return game;
        }
    }
}
