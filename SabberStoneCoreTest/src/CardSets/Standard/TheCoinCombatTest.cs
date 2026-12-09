// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class TheCoinCombatTest
    {
        [Fact(Timeout = 5000)]
        public async System.Threading.Tasks.Task Warmaul_ZeroAttackCombatantsDoNotLoopForever()
        {
            Game game = BoardAndWeaponFixture.NewGame();
            CardPlayTestHelper.Deck(game.Player1, "GAME_005", "GAME_005", "GAME_005");
            Minion treant = FixtureGameBuilder.PlayMinion(game, "EDR_495");
            IPlayable challenger = CardPlayTestHelper.Hand(game, "CORE_BT_120");
            FixtureGameBuilder.Kill(game, treant);
            Assert.Equal(0, ((Minion)challenger).AttackDamage);
            Minion defender = CardPlayTestHelper.Board(game.Player2, "EX1_405");
            await System.Threading.Tasks.Task.Run(() => CardPlayTestHelper.Play(game, challenger, defender));
            Assert.Equal(10, ((Minion)challenger).Health);
            Assert.Equal(4, defender.Health);
            Assert.Contains(challenger, game.Player1.BoardZone);
            Assert.Contains(defender, game.Player2.BoardZone);
        }
    }
}
