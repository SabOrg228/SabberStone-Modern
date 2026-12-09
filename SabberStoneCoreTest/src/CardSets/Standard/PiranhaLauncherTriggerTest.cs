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
    // Tests attack and kill triggers. SoldierOfFortuneTest covers cards that differ from printed text.
    //
    // Cards covered by the behavior tests (10):
    //   AFTER_ATTACK (hero, weapon): CFM_337 (summon a 1/1 Piranha),
    //                                DAL_063 (shuffle a Bomb into opponent
    //                                          deck),
    //                                GIL_596 (give your minions +1/+1),
    //                                UNG_950 (summon two Silver Hand Recruits)
    //   AFTER_ATTACK (self):         CFM_025 (attacks a minion and survives,
    //                                          draw a card),
    //                                UNG_079 (Freeze it)
    //   ATTACK-KILL (self):          DAL_592 (may attack again),
    //                                GIL_547 (gain +2/+2)
    //   ATTACK-KILL (hero):          TRL_223 (hero attacks and kills a minion,
    //                                          draw a card)
    //   HERO POWER kill:             TRL_315 (your Hero Power kills a minion,
    //                                          draw a card)
    //
    // Every acceptance proves observed post-event state on the public path
    // (Controller.Options -> Game.Process), both sides of the boundary
    // (positive in this class, negative boundary in PiranhaLauncherTest).
    public sealed class PiranhaLauncherTriggerTest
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

        private static Minion PlayMinion(Game game, string id, int cost, int atk, int health)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion m = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
            Assert.Equal(atk, m.AttackDamage);
            Assert.Equal(health, m.Health);
            return m;
        }

        private static Weapon PlayWeapon(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Weapon w = game.CurrentPlayer.Hero.Weapon;
            Assert.NotNull(w);
            Assert.Equal(id, w.Card.Id);
            return w;
        }

        // ---------------- AFTER_ATTACK (hero, weapon) ----------------

        // CFM_337 Piranha Launcher: After your hero attacks, summon a 1/1 Piranha.
        [Fact]
        public void CFM_337()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            PlayWeapon(game, "CFM_337", 5);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            int boardBefore = game.Player1.BoardZone.Count;
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Minion piranha = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "CFM_337t");
            Assert.Equal(1, piranha.AttackDamage);
            Assert.Equal(1, piranha.Health);
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count);
        }

        // DAL_063 Wrenchcalibur: After your hero attacks, shuffle a Bomb into
        // your opponent's deck.
        [Fact]
        public void DAL_063()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            PlayWeapon(game, "DAL_063", 4);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            int oppDeckBefore = game.Player2.DeckZone.Count;
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Assert.Equal(oppDeckBefore + 1, game.Player2.DeckZone.Count);
            Assert.Contains(game.Player2.DeckZone.GetAll(), c => c.Card.Id == "BOT_511t");
        }

        // GIL_596 Silver Sword: After your hero attacks, give your minions +1/+1.
        [Fact]
        public void GIL_596()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            PlayWeapon(game, "GIL_596", 8);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            Assert.Equal(2, ally.AttackDamage);
            Assert.Equal(3, ally.Health);
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Assert.Equal(3, ally.AttackDamage); // +1
            Assert.Equal(4, ally.Health);       // +1
        }

        // UNG_950 Vinecleaver: After your hero attacks, summon two Silver
        // Hand Recruits.
        [Fact]
        public void UNG_950()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayWeapon(game, "UNG_950", 6); // 251952 cost 6 (build 38377: 7)
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Assert.Equal(2, game.Player1.BoardZone.GetAll().Count(x => x.Card.Id == "CS2_101t"));
            Assert.All(game.Player1.BoardZone.GetAll().Where(x => x.Card.Id == "CS2_101t"), r =>
            {
                Assert.Equal(1, r.AttackDamage);
                Assert.Equal(1, r.Health);
            });
        }

        // ---------------- AFTER_ATTACK (self) ----------------

        // CFM_025 Wind-up Burglebot: Whenever this attacks a minion and
        // survives, draw a card.
        [Fact]
        public void CFM_025()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion bot = PlayMinion(game, "CFM_025", 6, 5, 5);
            EndTurn(game); EndTurn(game); // minion is exhausted the turn it is played
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone); // 2/3
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(AttackOption(game, bot, enemy)));
            Assert.Contains(bot, game.Player1.BoardZone); // survived
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // drew one
        }

        // UNG_079 Frozen Crusher: After this minion attacks, Freeze it.
        [Fact]
        public void UNG_079()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion crusher = PlayMinion(game, "UNG_079", 5, 8, 8); // 251952 cost 5 (build 38377: 6)
            EndTurn(game); EndTurn(game); // minion is exhausted the turn it is played
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            Assert.False(crusher.IsFrozen);
            Assert.True(game.Process(AttackOption(game, crusher, enemy)));
            Assert.True(crusher.IsFrozen); // frozen AFTER the attack
        }

        // ---------------- ATTACK-KILL (self) ----------------

        // DAL_592 Batterhead: Rush. After this attacks and kills a minion, it
        // may attack again.
        [Fact]
        public void DAL_592()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion batter = PlayMinion(game, "DAL_592", 8, 3, 12);
            Assert.True(batter.Card.Rush);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone); // 2/3 dies to 3 atk
            Assert.True(game.Process(AttackOption(game, batter, enemy)));
            Assert.DoesNotContain(enemy, game.Player2.BoardZone); // killed
            Assert.False(batter.IsExhausted); // may attack again
            Assert.True(batter.NumAttacksThisTurn >= 1);
            // it can actually attack again this turn
            Minion enemy2 = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            PlayerTask secondAttack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, batter) && ReferenceEquals(o.Target, enemy2));
            Assert.NotNull(secondAttack);
            Assert.True(game.Process(secondAttack));
            Assert.Equal(2, batter.NumAttacksThisTurn);
        }

        // GIL_547 Darius Crowley: Rush. After this attacks and kills a minion,
        // gain +2/+2.
        [Fact]
        public void GIL_547()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion darius = PlayMinion(game, "GIL_547", 5, 4, 5); // 251952 hp 5 (build 38377: 4)
            Assert.True(darius.Card.Rush);
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone); // 2/3
            Assert.True(game.Process(AttackOption(game, darius, enemy)));
            Assert.DoesNotContain(enemy, game.Player2.BoardZone); // killed
            Assert.Equal(6, darius.AttackDamage); // 4 + 2
            // base 5 + 2 buff - 2 damage taken from the 2/3 defender = 5
            Assert.Equal(5, darius.Health);
        }

        // ---------------- ATTACK-KILL (hero) ----------------

        // TRL_223 Spirit of the Raptor: Stealth for 1 turn. After your hero
        // attacks and kills a minion, draw a card.
        [Fact]
        public void TRL_223()
        {
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            Minion spirit = PlayMinion(game, "TRL_223", 1, 0, 3);
            Assert.True(spirit.HasStealth);
            PlayWeapon(game, "CS2_106", 2); // Fiery War Axe, 251952 cost 2 (build 38377: 3)
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone); // 2/3 dies to 3
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(AttackOption(game, game.Player1.Hero, enemy)));
            Assert.DoesNotContain(enemy, game.Player2.BoardZone); // killed
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // drew
        }

        // ---------------- HERO POWER kill ----------------

        // TRL_315 Pyromaniac: Whenever your Hero Power kills a minion, draw a
        // card.
        [Fact]
        public void TRL_315()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            Minion pyro = PlayMinion(game, "TRL_315", 3, 3, 4);
            // enemy 1-health minion; Mage fireblast deals 1
            Minion wounded = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            wounded.Damage = wounded.BaseHealth - 1;
            int handBefore = game.Player1.HandZone.Count;
            PlayerTask heroPower = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.HERO_POWER && ReferenceEquals(o.Target, wounded));
            Assert.NotNull(heroPower);
            Assert.True(game.Process(heroPower));
            Assert.DoesNotContain(wounded, game.Player2.BoardZone); // killed by hero power
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // drew
        }
    }
}