// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Public-path RED contract for the Old Gods. The action type is matched
    /// by name until the owning integration adds PlayerTaskType.OLD_GOD_ABILITY.
    /// </summary>
    public sealed class OldGodTest
    {
        private static IOrderedEnumerable<PlayerTask> Abilities(Game game, Minion source) =>
            game.CurrentPlayer.Options()
                .Where(option => ReferenceEquals(option.Source, source) &&
                    option.PlayerTaskType.ToString() == "OLD_GOD_ABILITY")
                .OrderBy(option => option.ChooseOne);

        private static PlayerTask Ability(Game game, Minion source, int number, ICharacter target = null) =>
            Abilities(game, source).Single(option => option.ChooseOne == number &&
                (target == null || ReferenceEquals(option.Target, target)));

        [Fact]
        public void Cthun_OffersFourAbilities_AndConsumesAtMostTwoPerTurn()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_561");
            enemy.Health = 30;
            Minion cthun = CardPlayTestHelper.Board(game.Player1, "BE_013");

            Assert.Equal(new[] { 1, 2, 3, 4 },
                Abilities(game, cthun).Select(option => option.ChooseOne).Distinct().ToArray());
            Assert.True(game.Process(Ability(game, cthun, 1)));
            Assert.True(game.Process(Ability(game, cthun, 2)));
            Assert.Empty(Abilities(game, cthun));

            CardPlayTestHelper.PassRound(game);
            Assert.Contains(Abilities(game, cthun), option => option.ChooseOne == 3 &&
                ReferenceEquals(option.Target, enemy));
        }

        [Fact]
        public void Cthun_AfterAllFourAbilitiesThisGame_AnotherCthunIsTripled()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "EX1_561");
            enemy.Health = 60;
            Minion first = CardPlayTestHelper.Board(game.Player1, "BE_013");

            // Only two of four abilities triggered: Servants are the printed 2/3.
            Assert.True(game.Process(Ability(game, first, 1)));
            Assert.True(game.Process(Ability(game, first, 4)));
            Minion[] printed = game.Player1.BoardZone.Where(m => m.Card.Id == "BE_013t5").ToArray();
            Assert.Equal(2, printed.Length);
            Assert.All(printed, m => { Assert.Equal(2, m.AttackDamage); Assert.Equal(3, m.Health); });

            CardPlayTestHelper.PassRound(game);
            Assert.True(game.Process(Ability(game, first, 2)));
            Assert.True(game.Process(Ability(game, first, 3, enemy)));
            Assert.Empty(Abilities(game, first));

            CardPlayTestHelper.PassRound(game);
            Minion second = CardPlayTestHelper.Board(game.Player1, "BE_013");
            Assert.True(game.Process(Ability(game, second, 4)));
            Minion[] tripled = game.Player1.BoardZone.Where(m => m.Card.Id == "BE_013t5")
                .Except(printed).ToArray();
            Assert.Equal(2, tripled.Length);
            Assert.All(tripled, m => { Assert.Equal(6, m.AttackDamage); Assert.Equal(9, m.Health); });
        }

        [Fact]
        public void Nzoth_AbilityTwo_TriggersAnotherDeathrattleTwice()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion nzoth = CardPlayTestHelper.Board(game.Player1, "BE_017");
            Minion deathrattle = CardPlayTestHelper.Board(game.Player1, "EX1_029");
            int damageBefore = game.Player2.Hero.Damage;

            Assert.True(game.Process(Ability(game, nzoth, 2, deathrattle)));
            Assert.Equal(damageBefore + 4, game.Player2.Hero.Damage);
            Assert.DoesNotContain(Abilities(game, nzoth), option => option.ChooseOne == 2);
        }

        [Fact]
        public void Yshaarj_AbilityFour_DiscountsTheNextCardByFive()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion yshaarj = CardPlayTestHelper.Board(game.Player1, "BE_784");
            IPlayable nextCard = CardPlayTestHelper.Hand(game, "CS2_029");

            Assert.True(game.Process(Ability(game, yshaarj, 4)));
            Assert.Equal(0, nextCard.Cost);
            Assert.Contains(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, nextCard));
        }
    }
}
