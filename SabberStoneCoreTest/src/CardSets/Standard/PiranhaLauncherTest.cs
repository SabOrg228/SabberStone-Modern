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
    // Tests for cases where the effect should stay inactive for the 10 selected cards.
    // Each Fact proves the trigger does NOT fire on the neighboring event.
    public sealed class PiranhaLauncherTest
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

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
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

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
        }

        private static Weapon PlayWeapon(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return game.CurrentPlayer.Hero.Weapon;
        }

        // CFM_337: a MINION attack is not a hero attack -> no Piranha.
        [Fact]
        public void CFM_337_Does_Not_Summon_On_Minion_Attack()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            PlayWeapon(game, "CFM_337", 5);
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone); // 2/3
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            EndTurn(game); EndTurn(game); // ally can attack now
            int boardBefore = game.Player1.BoardZone.Count;
            Assert.True(game.Process(AttackOption(game, ally, enemy)));
            Assert.Equal(boardBefore, game.Player1.BoardZone.Count); // no Piranha
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "CFM_337t");
        }

        // DAL_063: a MINION attack is not a hero attack -> no Bomb shuffled.
        [Fact]
        public void DAL_063_Does_Not_Shuffle_On_Minion_Attack()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            PlayWeapon(game, "DAL_063", 4);
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            EndTurn(game); EndTurn(game);
            int oppDeckBefore = game.Player2.DeckZone.Count;
            Assert.True(game.Process(AttackOption(game, ally, enemy)));
            Assert.Equal(oppDeckBefore, game.Player2.DeckZone.Count);
            Assert.DoesNotContain(game.Player2.DeckZone.GetAll(), c => c.Card.Id == "BOT_511t");
        }

        // GIL_596: a MINION attack does not buff friendly minions.
        [Fact]
        public void GIL_596_Does_Not_Buff_On_Minion_Attack()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayWeapon(game, "GIL_596", 8);
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            EndTurn(game); EndTurn(game);
            Assert.True(game.Process(AttackOption(game, ally, enemy)));
            // took 2 damage from the 2/3 defender, no +1/+1 buff applied
            Assert.Equal(2, ally.AttackDamage); // unchanged
            Assert.Equal(1, ally.Health);       // 3 - 2, not buffed to 4
        }

        // UNG_950: a MINION attack does not summon Recruits.
        [Fact]
        public void UNG_950_Does_Not_Summon_On_Minion_Attack()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayWeapon(game, "UNG_950", 6); // 251952 cost 6 (build 38377: 7)
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            EndTurn(game); EndTurn(game);
            Assert.True(game.Process(AttackOption(game, ally, enemy)));
            Assert.Equal(0, game.Player1.BoardZone.GetAll().Count(x => x.Card.Id == "CS2_101t"));
        }

        // CFM_025: attacking the HERO does not draw (EventTarget is not a Minion).
        [Fact]
        public void CFM_025_Does_Not_Draw_On_Hero_Attack()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion bot = PlayMinion(game, "CFM_025", 6);
            EndTurn(game); EndTurn(game);
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(AttackOption(game, bot, game.Player2.Hero)));
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // no draw
            Assert.True(game.Player2.Hero.Damage > 0); // hero took damage
        }

        // CFM_025: attacking a minion and DYING does not draw (does not survive).
        [Fact]
        public void CFM_025_Does_Not_Draw_When_Dying()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion bot = PlayMinion(game, "CFM_025", 6);
            // opponent 6/7 Boulderfist Ogre kills 5/5 Burglebot
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"), zone: game.Player2.BoardZone);
            EndTurn(game); EndTurn(game);
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(AttackOption(game, bot, enemy)));
            Assert.DoesNotContain(bot, game.Player1.BoardZone); // died
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // no draw
        }

        // UNG_079: without attack the minion is not frozen.
        [Fact]
        public void UNG_079_Does_Not_Freeze_Without_Attack()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion crusher = PlayMinion(game, "UNG_079", 5); // 251952 cost 5 (build 38377: 6)
            Assert.False(crusher.IsFrozen);
            EndTurn(game);
            EndTurn(game);
            Assert.False(crusher.IsFrozen);
        }

        // DAL_592: attack WITHOUT kill -> stays exhausted, cannot attack again.
        [Fact]
        public void DAL_592_Does_Not_Reset_Without_Kill()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion batter = PlayMinion(game, "DAL_592", 8);
            // 6/7 Ogre won't die to 3 attack
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"), zone: game.Player2.BoardZone);
            int hp = enemy.Health;
            Assert.True(game.Process(AttackOption(game, batter, enemy)));
            Assert.Contains(enemy, game.Player2.BoardZone); // survived
            Assert.True(enemy.Health < hp); // took damage
            Assert.True(batter.IsExhausted); // can NOT attack again
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, batter));
        }

        // GIL_547: attack WITHOUT kill -> no +2/+2.
        [Fact]
        public void GIL_547_Does_Not_Buff_Without_Kill()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion darius = PlayMinion(game, "GIL_547", 5);
            // 6/7 Ogre won't die to 4 attack
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"), zone: game.Player2.BoardZone);
            Assert.True(game.Process(AttackOption(game, darius, enemy)));
            Assert.Contains(enemy, game.Player2.BoardZone); // survived
            Assert.Equal(4, darius.AttackDamage); // no +2 buff
        }

        // TRL_223: hero attack WITHOUT kill -> no draw.
        [Fact]
        public void TRL_223_Does_Not_Draw_Without_Kill()
        {
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            PlayMinion(game, "TRL_223", 1);
            PlayWeapon(game, "CS2_106", 2); // 251952 cost 2 (build 38377: 3)
            // 6/7 Ogre won't die to 3 attack
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"), zone: game.Player2.BoardZone);
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Assert.Contains(enemy, game.Player2.BoardZone); // survived
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // no draw
        }

        // TRL_315: a hero/minion ATTACK kill is not a Hero Power kill -> no draw.
        [Fact]
        public void TRL_315_Does_Not_Draw_On_Attack_Kill()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "TRL_315", 3);
            PlayWeapon(game, "CS2_106", 2); // Fiery War Axe, 251952 cost 2 (build 38377: 3)
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone); // 2/3 dies to 3
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Assert.DoesNotContain(enemy, game.Player2.BoardZone); // killed by attack
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // no draw from Hero Power trigger
        }
    }
}