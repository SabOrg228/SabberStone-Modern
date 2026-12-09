// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>Public action-path contracts for the bounded Yogg approximation.</summary>
    public sealed class YoggTest
    {
        private static IEnumerable<PlayerTask> Abilities(Game game, Minion source) =>
            game.CurrentPlayer.Options().Where(option =>
                ReferenceEquals(option.Source, source) &&
                option.PlayerTaskType.ToString() == "OLD_GOD_ABILITY");

        private static PlayerTask Ability(Game game, Minion source, int number, ICharacter target = null) =>
            Abilities(game, source).Single(option => option.ChooseOne == number &&
                (target == null || ReferenceEquals(option.Target, target)));

        [Fact]
        public void Yogg_PlayingRootEndsCurrentTurnAndAutoplaysOneExtraTurn()
        {
            Game game = FixtureGameBuilder.NewGame();
            IPlayable yogg = CardPlayTestHelper.Hand(game, "BE_009");

            PlayerTask play = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, yogg));

            Assert.True(game.Process(play));
            Assert.Same(game.Player2, game.CurrentPlayer);
            Assert.Equal(3, game.Turn);
            Assert.Equal(0, game.Player1.NumTurnsLeft);
        }

        [Fact]
        public void Brain_UnusedEffectExpiresAtTurnEnd()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion yogg = CardPlayTestHelper.Board(game.Player1, "BE_009");
            Assert.True(game.Process(Ability(game, yogg, 1)));
            CardPlayTestHelper.PassRound(game);
            int health = game.Player2.Hero.Health;
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            Assert.Equal(health - 6, game.Player2.Hero.Health);
        }

        [Fact]
        public void Yogg_SecondBattlecryDoesNotEndTheTurnOrGrantAnotherExtraTurn()
        {
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(game, "BE_009");
            Assert.Same(game.Player2, game.CurrentPlayer);
            Assert.True(game.Process(game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            int turn = game.Turn;
            CardPlayTestHelper.PlayFromHand(game, "BE_009");
            Assert.Same(game.Player1, game.CurrentPlayer);
            Assert.Equal(turn, game.Turn);
            Assert.Equal(9, game.Player1.UsedMana);
        }

        [Fact]
        public void Yogg_OffersAllFourAbilities_AndConsumesAtMostTwoPerTurn()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion yogg = CardPlayTestHelper.Board(game.Player1, "BE_009");
            CardPlayTestHelper.Board(game.Player2, "EX1_561");
            CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029", "CS2_029");

            Assert.Equal(new[] { 1, 2, 3, 4 },
                Abilities(game, yogg).Select(option => option.ChooseOne).Distinct().OrderBy(number => number).ToArray());

            Assert.True(game.Process(Ability(game, yogg, 1)));
            Assert.True(game.Process(Ability(game, yogg, 2, game.Player2.Hero)));
            Assert.Empty(Abilities(game, yogg));

            CardPlayTestHelper.PassRound(game);
            Assert.Equal(new[] { 3, 4 },
                Abilities(game, yogg).Select(option => option.ChooseOne).Distinct().OrderBy(number => number).ToArray());
        }

        [Fact]
        public void Yogg_MadnessOffersLiveOwnAndEnemyCharacterTargets()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion yogg = CardPlayTestHelper.Board(game.Player1, "BE_009");
            Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_561");

            ICharacter[] targets = Abilities(game, yogg)
                .Where(option => option.ChooseOne == 2)
                .Select(option => option.Target)
                .ToArray();
            Assert.Contains(targets, target => ReferenceEquals(target, game.Player1.Hero));
            Assert.Contains(targets, target => ReferenceEquals(target, own));
            Assert.Contains(targets, target => ReferenceEquals(target, game.Player2.Hero));
            Assert.Contains(targets, target => ReferenceEquals(target, enemy));
        }

        [Fact]
        public void Yogg_AllFourAbilityEffectsFollowThePublicActionPath()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion yogg = CardPlayTestHelper.Board(game.Player1, "BE_009");

            // Brain: the next spell is cast twice on the same legal target.
            IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
            Assert.True(game.Process(Ability(game, yogg, 1)));
            Assert.True(game.Process(game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, fireball) &&
                ReferenceEquals(option.Target, game.Player2.Hero))));
            Assert.Equal(18, game.Player2.Hero.Health);

            // Madness: the XML row has no PlayReq, but the activatable ability
            // still exposes an explicit live character target.
            Assert.True(game.Process(Ability(game, yogg, 2, game.Player2.Hero)));
            Assert.Equal(8, game.Player2.Hero.Health);

            CardPlayTestHelper.PassRound(game);

            // Ascent: the held spell becomes a random native 7-cost spell but
            // retains its current 4-cost payment value.
            IPlayable heldSpell = CardPlayTestHelper.Hand(game, "CS2_029");
            Assert.Equal(4, heldSpell.Cost);
            Assert.True(game.Process(Ability(game, yogg, 3)));
            Assert.Equal(7, heldSpell.Card.Cost);
            Assert.Equal(4, heldSpell.Cost);

            // Domain: draw five spell entities from the current deck.
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_029", "CS2_029");
            Assert.True(game.Process(Ability(game, yogg, 4)));
            Assert.Equal(5, game.Player1.HandZone.Count(card => card.Card.Type == CardType.SPELL));
        }

        [Fact]
        public void Drestagath_DeathrattleDrawsAnOldGodFromDeck()
        {
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(game.Player1, "BE_013", "CS2_182");
            Minion drestagath = CardPlayTestHelper.Board(game.Player1, "BE_703");

            FixtureGameBuilder.Kill(game, drestagath);

            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "BE_013");
        }

        [Fact]
        public void Drestagath_EmptyDeckFallsBackToTheFullOldGodPool()
        {
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.ClearDeck(game.Player1);
            Minion drestagath = CardPlayTestHelper.Board(game.Player1, "BE_703");

            FixtureGameBuilder.Kill(game, drestagath);

            string[] oldGodIds = { "BE_009", "BE_013", "BE_017", "BE_784" };
            Assert.Contains(game.Player1.HandZone, card => oldGodIds.Contains(card.Card.Id));
        }
    }
}
