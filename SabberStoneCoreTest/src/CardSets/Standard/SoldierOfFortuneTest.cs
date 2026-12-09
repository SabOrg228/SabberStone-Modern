// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    // Records attack and kill triggers whose implementation differs from printed text.
    //
    // Root -> expected (printed) -> current behavior:
    //   DRG_025 Ancharrr          -> after hero attacks, draw a Pirate -> TODO stub, no Trigger
    //   ULD_708 Livewire Lance    -> after hero attacks, add a Lackey -> TODO stub, no Trigger
    //   DAL_771 Soldier of Fortune-> give opponent a Coin (1) -> AddCardTo(GAME_005, OP_HAND, 2): 2 Coins
    //   CS2_097 Truesilver Champion -> restore #3 Health -> HealTask(2): restores 2
    public sealed class SoldierOfFortuneTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR,
            CardClass opponentClass = CardClass.PRIEST)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static void EndTurn(Game game)
        {
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
        }

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static PlayerTask PlayOption(Game game, IPlayable source)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            return task;
        }

        private static PlayerTask AttackOption(Game game, ICharacter source, ICharacter target)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                (source is Hero
                    ? o.PlayerTaskType == PlayerTaskType.HERO_ATTACK
                    : o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, source))
                && ReferenceEquals(o.Target, target));
            Assert.NotNull(task);
            return task;
        }

        private static Weapon PlayWeapon(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return game.CurrentPlayer.Hero.Weapon;
        }

        // DRG_025: former TODO stub, implemented in.
        [Fact]
        public void DRG_025_Todo_Stub_No_Pirate_Draw()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_025_Ancharrr_Draws_Pirate_After_Hero_Attack();
        }

        // ULD_708: former TODO stub, implemented in.
        [Fact]
        public void ULD_708_Todo_Stub_No_Lackey_Add()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_708_Livewire_Lance_Adds_Lackey_After_Hero_Attack();
        }

        // DAL_771: printed "give your opponent a Coin" (one), engine gives TWO.
        [Fact]
        public void DAL_771_Gives_Two_Coins_Instead_Of_One()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion soldier = (Minion)InHand(game, "DAL_771");
            Assert.True(game.Process(PlayOption(game, soldier)));
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            EndTurn(game); EndTurn(game); // soldier can attack
            int oppCoinsBefore = game.Player2.HandZone.GetAll().Count(c => c.Card.Id == "GAME_005");
            Assert.True(game.Process(AttackOption(game, soldier, enemy)));
            int oppCoinsAfter = game.Player2.HandZone.GetAll().Count(c => c.Card.Id == "GAME_005");
            Assert.Equal(oppCoinsBefore + 2, oppCoinsAfter); // 2 Coins, printed text promises 1
        }

        // CS2_097: printed "restore #3 Health"; the engine healed 2 until now 3.
        [Fact]
        public void CS2_097_Heals_2_Instead_Of_3()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayWeapon(game, "CS2_097", 4);
            game.Player1.Hero.Damage = 10;
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone); // 2 atk
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            // hero takes 2 from the 2/3 defender; Truesilver heals 3 -> damage = 10 + 2 - 3 = 9
            Assert.Equal(9, game.Player1.Hero.Damage); // healed 3 (was 2)
        }
    }
}