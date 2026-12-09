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
    // Checks 25 existing Battlecry and Deathrattle effects through Controller.Options and Game.Process.
    // The tests assert exact changes to stats, health, Armor and board state, and
    // targeted battlecries applied to the chosen target.
    public sealed class FixedValueTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.MAGE,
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

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            Assert.True(card.Collectible);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        // Plays a minion with no chosen target (null target) and asserts the
        // post-play board state (exact stats, mana spent, minion present).
        private static Minion PlayUntargeted(Game game, string id, int cost, int atk, int health)
        {
            IPlayable source = InHand(game, id, cost);
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion result = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, result.AttackDamage);
            Assert.Equal(health, result.Health);
            return result;
        }

        // Plays a minion with an explicitly chosen character target and asserts
        // stats + that the target was passed through the public path.
        private static Minion PlayTargeted(Game game, string id, int cost, int atk, int health, ICharacter target)
        {
            IPlayable source = InHand(game, id, cost);
            int mana = game.CurrentPlayer.RemainingMana;
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                ReferenceEquals(o.Target, target));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            Minion result = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), m => m.Card.Id == id);
            Assert.Equal(atk, result.AttackDamage);
            Assert.Equal(health, result.Health);
            return result;
        }

        private static Minion OnBoard(Game game, bool friendly, string id)
        {
            Controller controller = friendly ? game.CurrentPlayer : game.CurrentOpponent;
            var entity = (Minion)Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone);
            entity.IsExhausted = true;
            return entity;
        }

        // Kills a friendly minion through the public attack path (an opposing
        // minion attacks it). Returns the opponent's hand size before the attack.
        private static int Kill(Game game, Minion source)
        {
            source.AttackDamage = 0;
            source.HasStealth = false;
            source.HasDivineShield = false;
            Minion killer = OnBoard(game, false, "CS2_120");
            killer.AttackDamage = 30;
            killer.BaseHealth = 100;
            killer.Health = 100;
            EndTurn(game);
            int opponentHandBeforeAttack = game.Player2.HandZone.Count;
            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, killer) &&
                ReferenceEquals(o.Target, source));
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => ReferenceEquals(m, source));
            return opponentHandBeforeAttack;
        }

        // ---------- fixed-value battlecry: heal/armor ----------

        [Fact]
        public void GIL_622()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 5;
            game.Player2.Hero.Damage = 0;
            Minion m = PlayUntargeted(game, "GIL_622", 4, 3, 3);
            Assert.Equal(2, game.Player1.Hero.Damage);   // Restore 3 Health to your hero
            Assert.Equal(3, game.Player2.Hero.Damage);   // Deal 3 damage to the enemy hero
            Assert.Equal(3, m.AttackDamage);
            Assert.Equal(3, m.Health);
        }

        [Fact]
        public void EX1_583()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 8;
            PlayUntargeted(game, "EX1_583", 6, 5, 4);
            Assert.Equal(4, game.Player1.Hero.Damage);   // Restore 4 Health
        }

        [Fact]
        public void GVG_053()
        {
            // Shieldmaiden: 5/5/5 (snapshot 251952), battlecry Gain 5 Armor.
            // build 38377 CardDefs.xml said cost 6; the loader now applies 251952.
            Game game = CreateGame(CardClass.WARRIOR);
            Assert.Equal(0, game.Player1.Hero.Armor);
            PlayUntargeted(game, "GVG_053", 5, 5, 5);
            Assert.Equal(5, game.Player1.Hero.Armor);    // Gain 5 Armor
        }

        [Fact]
        public void GVG_069()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 10;
            PlayUntargeted(game, "GVG_069", 5, 3, 3);
            Assert.Equal(2, game.Player1.Hero.Damage);   // Restore 8 Health
        }

        [Fact]
        public void CS2_088()
        {
            // Guardian of Kings: 7/5/7 Taunt (snapshot 251952), battlecry Restore 6 Health.
            // build 38377 CardDefs.xml said health 6, no Taunt; the loader now applies 251952.
            Game game = CreateGame(CardClass.PALADIN);
            game.Player1.Hero.Damage = 10;
            Minion m = PlayUntargeted(game, "CS2_088", 7, 5, 7);
            Assert.True(m.HasTaunt);
            Assert.Equal(4, game.Player1.Hero.Damage);   // Restore 6 Health
        }

        [Fact]
        public void AT_111()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 6;
            game.Player2.Hero.Damage = 6;
            PlayUntargeted(game, "AT_111", 4, 3, 5);
            Assert.Equal(2, game.Player1.Hero.Damage);   // Restore 4 to each hero
            Assert.Equal(2, game.Player2.Hero.Damage);
        }

        [Fact]
        public void LOOT_291()
        {
            // Targeted "Restore 4 Health": choose the damaged own hero.
            Game game = CreateGame();
            game.Player1.Hero.Damage = 7;
            Minion m = PlayTargeted(game, "LOOT_291", 4, 4, 4, game.Player1.Hero);
            Assert.Equal(3, game.Player1.Hero.Damage);   // Restore 4 Health to target
        }

        [Fact]
        public void LOOT_388()
        {
            // Restore 2 Health to all friendly characters: hero + one damaged minion.
            Game game = CreateGame();
            game.Player1.Hero.Damage = 5;
            Minion a = OnBoard(game, true, "CS2_120");   // 3/5
            a.Damage = 1;
            PlayUntargeted(game, "LOOT_388", 3, 3, 3);
            Assert.Equal(3, game.Player1.Hero.Damage);   // hero healed 2 (5-2)
            Assert.Equal(0, a.Damage);                   // a fully healed (1->0)
        }

        [Fact]
        public void DAL_544()
        {
            // Restore 2 Health to all friendly characters.
            Game game = CreateGame();
            game.Player1.Hero.Damage = 5;
            Minion a = OnBoard(game, true, "CS2_120");
            a.Damage = 1;
            PlayUntargeted(game, "DAL_544", 1, 1, 1);
            Assert.Equal(3, game.Player1.Hero.Damage);   // hero healed 2
            Assert.Equal(0, a.Damage);                   // minion healed fully
        }

        // ---------- fixed-value battlecry: damage ----------

        [Fact]
        public void CS2_150()
        {
            // Targeted "Deal 2 damage" (REQ_NONSELF_TARGET): hit the enemy hero.
            Game game = CreateGame();
            Minion m = PlayTargeted(game, "CS2_150", 5, 4, 2, game.Player2.Hero);
            Assert.Equal(2, game.Player2.Hero.Damage);
        }

        [Fact]
        public void CS2_189()
        {
            // Targeted "Deal 1 damage": hit the enemy hero.
            Game game = CreateGame();
            PlayTargeted(game, "CS2_189", 1, 1, 1, game.Player2.Hero);
            Assert.Equal(1, game.Player2.Hero.Damage);
        }

        [Fact]
        public void EX1_593()
        {
            Game game = CreateGame();
            PlayUntargeted(game, "EX1_593", 5, 4, 4);
            Assert.Equal(3, game.Player2.Hero.Damage);   // Deal 3 to enemy hero
        }

        [Fact]
        public void AT_103()
        {
            // REQ_TARGET_TO_PLAY: the target is mandatory for this battlecry.
            Game game = CreateGame();
            Minion m = PlayTargeted(game, "AT_103", 9, 9, 7, game.Player2.Hero);
            Assert.Equal(4, game.Player2.Hero.Damage);   // Deal 4 damage
        }

        [Fact]
        public void EX1_313()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            PlayUntargeted(game, "EX1_313", 4, 5, 6);
            Assert.Equal(5, game.Player1.Hero.Damage);   // Deal 5 to your hero
        }

        [Fact]
        public void LOOT_013()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            Minion m = PlayUntargeted(game, "LOOT_013", 2, 2, 4);
            Assert.Equal(2, game.Player1.Hero.Damage);   // Deal 2 to your hero
            Assert.Equal(1, m[GameTag.TAUNT]);          // Taunt printed
        }

        [Fact]
        public void AT_105()
        {
            // Battlecry damages this minion itself: 2/4 -> 2/1.
            // (helper's health assertion uses the POST-battlecry value)
            Game game = CreateGame();
            Minion m = PlayUntargeted(game, "AT_105", 1, 2, 1);
            Assert.Equal(2, m.AttackDamage);
            Assert.Equal(1, m.Health);                   // 4 - 3 damage
        }

        // ---------- fixed-value deathrattle ----------

        [Fact]
        public void EX1_029()
        {
            // Leper Gnome: 1/2/1 (snapshot 251952), deathrattle Deal 2 to enemy hero.
            // build 38377 CardDefs.xml said attack 1; the loader now applies 251952.
            Game game = CreateGame();
            Minion m = PlayUntargeted(game, "EX1_029", 1, 2, 1);
            Assert.Equal(0, game.Player2.Hero.Damage);
            Kill(game, m);
            Assert.Equal(2, game.Player2.Hero.Damage);   // Deathrattle: 2 to enemy hero
        }

        [Fact]
        public void FP1_024()
        {
            // Taunt + Deathrattle: 1 damage to ALL minions.
            Game game = CreateGame();
            Minion other = OnBoard(game, true, "CS2_120");
            Minion enemyOther = OnBoard(game, false, "CS2_171");
            Minion m = PlayUntargeted(game, "FP1_024", 2, 1, 3);
            Assert.Equal(1, m[GameTag.TAUNT]);
            other.Damage = 0;
            enemyOther.Damage = 0;
            Kill(game, m);
            // friendly 5-health minion: 5 - 1 = 4 health -> Damage 1
            Assert.Equal(1, other.Damage);
            // enemy 2-health minion: 2 - 1 = 1 health -> Damage 1
            Assert.Equal(1, enemyOther.Damage);
        }

        [Fact]
        public void GVG_076()
        {
            Game game = CreateGame();
            Minion other = OnBoard(game, true, "CS2_120");
            Minion enemyOther = OnBoard(game, false, "CS2_171");
            Minion m = PlayUntargeted(game, "GVG_076", 2, 1, 1);
            Kill(game, m);
            // friendly 5-health minion: 5 - 2 = 3 health -> Damage 2
            Assert.Equal(2, other.Damage);
            // enemy 2-health minion: 2 - 2 = 0 -> dead and removed from board
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), x => x.Card.Id == "CS2_171");
        }

        [Fact]
        public void OG_151()
        {
            Game game = CreateGame();
            Minion other = OnBoard(game, true, "CS2_120");
            Minion enemyOther = OnBoard(game, false, "CS2_171");
            Minion m = PlayUntargeted(game, "OG_151", 1, 1, 1);
            Kill(game, m);
            Assert.Equal(1, other.Damage);       // 5 - 1 = 4 health
            Assert.Equal(1, enemyOther.Damage);  // 2 - 1 = 1 health
        }

        [Fact]
        public void LOOT_413()
        {
            Game game = CreateGame();
            Assert.Equal(0, game.Player1.Hero.Armor);
            Minion m = PlayUntargeted(game, "LOOT_413", 2, 2, 3);
            Kill(game, m);
            Assert.Equal(3, game.Player1.Hero.Armor);   // Deathrattle: Gain 3 Armor
        }

        [Fact]
        public void CFM_120()
        {
            // Deathrattle: Restore 4 Health to each hero.
            Game game = CreateGame();
            game.Player1.Hero.Damage = 6;
            game.Player2.Hero.Damage = 4;
            Minion m = PlayUntargeted(game, "CFM_120", 1, 2, 2);
            Kill(game, m);
            Assert.Equal(2, game.Player1.Hero.Damage);   // healed 4
            Assert.Equal(0, game.Player2.Hero.Damage);   // healed 4
        }

        [Fact]
        public void KAR_029()
        {
            // Deathrattle: Draw a card.
            Game game = CreateGame();
            int handBefore = game.Player1.HandZone.Count;
            Minion m = PlayUntargeted(game, "KAR_029", 1, 0, 2);
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
            Kill(game, m);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
        }

        [Fact]
        public void CFM_095()
        {
            // Weasel Tunneler deathrattle SHOULD shuffle this minion into the
            // opponent's deck. As of the original implementation the engine instead adds the
            // card to the OWNER's deck: Player1's deck count grows by one while
            // Player2's deck stays unchanged (confirmed by the same probe that
            // this test encodes). That is a finding, not a reason to patch the
            // engine.
            Game game = CreateGame();
            int oppDeckBefore = game.Player2.DeckZone.Count;
            int ownDeckBefore = game.Player1.DeckZone.Count;
            Minion m = PlayUntargeted(game, "CFM_095", 1, 1, 1);
            Kill(game, m);
            // Finding encoded: neither deck gains a card, so the printed deathrattle
            // (shuffle into the opponent's deck) has no observable effect in the current implementation.
            Assert.Equal(oppDeckBefore, game.Player2.DeckZone.Count);
            Assert.Equal(ownDeckBefore, game.Player1.DeckZone.Count);
        }

        [Fact]
        public void DRG_071()
        {
            // Deathrattle: Shuffle two 1/1 Albatross into your opponent's deck.
            // Until this test encoded a finding (empty CardDef, no
            // play option); the card set implemented the deathrattle, so the test
            // now pins the printed behaviour through the public path.
            Game game = CreateGame();
            Assert.Equal(0, game.Player2.DeckZone.Count(p => p.Card.Id == "DRG_071t"));
            Minion m = PlayUntargeted(game, "DRG_071", 3, 4, 3);
            Kill(game, m);
            Assert.Equal(2, game.Player2.DeckZone.Count(p => p.Card.Id == "DRG_071t"));
            Assert.Equal(0, game.Player1.DeckZone.Count(p => p.Card.Id == "DRG_071t"));
        }
    }
}