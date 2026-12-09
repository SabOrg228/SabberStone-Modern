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
    // Tests for cases where the effect should stay inactive for the 20 selected cards.
    // A single EndTurn(Game) executes the WHOLE cascade: the owner's TURN_END
    // triggers, cleanup, the opponent's turn-start (draw + triggers), all in one
    // Process(). So the pattern here is:
    //   1st EndTurn  - the owner's end-of-turn effect fires (positive side, we do
    //                  not assert the absence of it),
    //   2nd EndTurn  - the opponent's end-of-turn step runs; the OWNER's effect
    //                  must NOT fire again (this is the negative boundary).
    // Where a 'conditional' (e.g. Illuminator with/without Secret) only needs one
    // EndTurn to prove the condition gate.
    public sealed class MissileLauncherTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR,
            CardClass opponentClass = CardClass.PRIEST,
            System.Collections.Generic.List<Card> playerDeck = null,
            System.Collections.Generic.List<Card> opponentDeck = null,
            bool fillDecks = true)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                Player1Deck = playerDeck,
                Player2Deck = opponentDeck,
                FillDecks = fillDecks,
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

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
        }

        private static Minion PutEnemyOnBoard(Game game, string id)
        {
            Minion m = (Minion)Entity.FromCard(game.Player2, Cards.FromId(id), zone: game.Player2.BoardZone);
            Assert.NotNull(m);
            return m;
        }

        // BOT_107: our Missile Launcher damages at the end of OUR turn; it must
        // NOT fire on the opponent's end of turn.
        [Fact]
        public void BOT_107_Does_Not_Damage_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "BOT_107", 6);
            EndTurn(game);                  // own end: 1 damage to all OTHER characters
            Assert.Equal(1, game.Player2.Hero.Damage); // enemy hero took 1 (positive fired)
            Assert.Equal(1, game.Player1.Hero.Damage); // our hero is "other" too
            int afterOwnP2 = game.Player2.Hero.Damage;
            int afterOwnP1 = game.Player1.Hero.Damage;
            EndTurn(game);                  // opponent end: no second firing
            Assert.Equal(afterOwnP2, game.Player2.Hero.Damage);
            Assert.Equal(afterOwnP1, game.Player1.Hero.Damage);
        }

        // CFM_663: a Demon is added at the end of OUR turn, not the opponent's.
        [Fact]
        public void CFM_663_Does_Not_Add_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            PlayMinion(game, "CFM_663", 6);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);                   // own end: +1 Demon
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            int afterOwn = game.Player1.HandZone.Count;
            EndTurn(game);                   // opponent end + our turn-start draw (+1)
            Assert.Equal(afterOwn + 1, game.Player1.HandZone.Count); // only the draw
        }

        // DAL_553: the 6-Cost summon fires at the end of OUR turn only.
        [Fact]
        public void DAL_553_Does_Not_Summon_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "DAL_553", 10);
            int boardBefore = game.Player1.BoardZone.Count;
            EndTurn(game);                   // own end: +1 summoned
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count);
            int afterOwn = game.Player1.BoardZone.Count;
            EndTurn(game);                   // opponent end: nothing more summoned
            Assert.Equal(afterOwn, game.Player1.BoardZone.Count);
        }

        // DAL_721: the end-of-turn resurrect only revisits the graveyard, never a
        // hand card. (A hand card is never resurrected either way.)
        [Fact]
        public void DAL_721_Does_Not_Resurrect_Own_Hand()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            IPlayable kept = InHand(game, "ICC_092");
            PlayMinion(game, "DAL_721", 7);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // nothing removed from hand
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "ICC_092"
                && !ReferenceEquals(x, kept));
        }

        // GVG_020: Mechs are never selected by the Fel Cannon.
        [Fact]
        public void GVG_020_Does_Not_Damage_Mech()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            PlayMinion(game, "GVG_020", 4);
            Minion mech = PutEnemyOnBoard(game, "GVG_103"); // Micro Machine (Mech)
            Minion other = PutEnemyOnBoard(game, "CS2_120"); // non-Mech target that can take it
            int mechHp = mech.Health;
            int otherHp = other.Health;
            EndTurn(game);
            Assert.Equal(mechHp, mech.Health);   // Mech untouched
            Assert.Equal(otherHp - 2, other.Health); // the non-Mech absorbed the hit
        }

        // GVG_027: Iron Sensei never buffs a non-Mech friendly minion.
        [Fact]
        public void GVG_027_Does_Not_Buff_Non_Mech()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.PRIEST);
            PlayMinion(game, "GVG_027", 3);
            Minion buddy = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            int atk = buddy.AttackDamage, hp = buddy.Health;
            EndTurn(game);
            Assert.Equal(atk, buddy.AttackDamage);
            Assert.Equal(hp, buddy.Health);
        }

        // GVG_039: Vitality Totem heals at the end of our turn; the opponent's
        // end-of-turn must not heal it again.
        [Fact]
        public void GVG_039_Does_Not_Heal_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            PlayMinion(game, "GVG_039", 2);
            game.Player1.Hero.Damage = 4;
            EndTurn(game);                   // own end: heal 4 -> 0
            Assert.Equal(0, game.Player1.Hero.Damage);
            game.Player1.Hero.Damage = 4;    // re-damage during opponent's turn
            EndTurn(game);                   // opponent end: no extra heal
            Assert.Equal(4, game.Player1.Hero.Damage);
        }

        // GVG_089: no own Secret -> no heal even at own end of turn.
        [Fact]
        public void GVG_089_Does_Not_Heal_Without_Secret()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "GVG_089", 3);
            game.Player1.Hero.Damage = 4;
            EndTurn(game);
            Assert.Equal(4, game.Player1.Hero.Damage);
        }

        // GVG_089: an OPPONENT's Secret does not satisfy our condition.
        [Fact]
        public void GVG_089_Does_Not_Heal_With_Opponent_Secret()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            PlayMinion(game, "GVG_089", 3);
            // opponent's turn: they play their own secret
            EndTurn(game);
            IPlayable secret = InHand(game, "EX1_289");
            Assert.True(game.Process(PlayOption(game, secret)));
            game.Player1.Hero.Damage = 4;
            EndTurn(game);                    // back to our turn end: still no own secret
            Assert.Equal(4, game.Player1.Hero.Damage);
        }

        // ICC_029: Cobalt Scalebane buffs at the end of OUR turn only.
        [Fact]
        public void ICC_029_Does_Not_Buff_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "ICC_029", 5);
            Minion buddy = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            int atk = buddy.AttackDamage;
            EndTurn(game);
            Assert.Equal(atk + 3, buddy.AttackDamage); // positive fired
            int afterOwn = buddy.AttackDamage;
            EndTurn(game);
            Assert.Equal(afterOwn, buddy.AttackDamage); // no second buff
        }

        // ICC_314: Lich King cards are added at the end of OUR turn only.
        [Fact]
        public void ICC_314_Does_Not_Add_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "ICC_314", 8);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);                    // own end: +1 Lich King card
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            int lichAfterOwn = game.Player1.HandZone.GetAll().Count(c => c.Card.Id.StartsWith("ICC_314t"));
            Assert.Equal(1, lichAfterOwn);
            EndTurn(game);                    // opponent end + our draw: still exactly 1 lich card
            Assert.Equal(1, game.Player1.HandZone.GetAll().Count(c => c.Card.Id.StartsWith("ICC_314t")));
        }

        // LOOT_394: the 1-Cost summon fires at the end of OUR turn only.
        [Fact]
        public void LOOT_394_Does_Not_Summon_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "LOOT_394", 3);
            int boardBefore = game.Player1.BoardZone.Count;
            EndTurn(game);
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count);
            int afterOwn = game.Player1.BoardZone.Count;
            EndTurn(game);
            Assert.Equal(afterOwn, game.Player1.BoardZone.Count);
        }

        // LOOT_414: the deck-cast fires at the end of OUR turn only.
        [Fact]
        public void LOOT_414_Does_Not_Cast_On_Opponent_Turn()
        {
            var deck = new System.Collections.Generic.List<Card>
            {
                Cards.FromId("CS2_037"), // Frost Shock x8 — the spell pool in deck
                Cards.FromId("CS2_037"),
                Cards.FromId("CS2_037"),
                Cards.FromId("CS2_037"),
                Cards.FromId("CS2_037"),
                Cards.FromId("CS2_037"),
                Cards.FromId("CS2_037"),
                Cards.FromId("CS2_037"),
            };
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST, playerDeck: deck, fillDecks: false);
            // With Shuffle=false the last deck card is drawn first: Grand Archivist
            // (we do not put her in the deck) — draw her by hand, deck untouched.
            IPlayable archivist = InHand(game, "LOOT_414");
            Assert.True(game.Process(PlayOption(game, archivist)));
            int deckBefore = game.Player1.DeckZone.Count;
            EndTurn(game);                    // own end: one spell cast from deck
            Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count);
            int afterOwn = game.Player1.DeckZone.Count;
            EndTurn(game);                    // opponent end + our own draw from deck
            Assert.Equal(afterOwn - 1, game.Player1.DeckZone.Count); // only our turn-start draw
        }

        // GVG_116: a FRIENDLY death must not summon a Leper Gnome.
        [Fact]
        public void GVG_116_Does_Not_Summon_On_Friendly_Death()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            Minion thermo = PlayMinion(game, "GVG_116", 9);
            Minion friendly = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            int gnomeBefore = game.Player1.BoardZone.GetAll().Count(x => x.Card.Id == "EX1_029");
            friendly.Damage = friendly.Health;
            game.DeathProcessingAndAuraUpdate();
            Assert.DoesNotContain(friendly, game.Player1.BoardZone);
            Assert.Equal(gnomeBefore, game.Player1.BoardZone.GetAll().Count(x => x.Card.Id == "EX1_029"));
        }

        // ICC_245: healing a MINION (not the hero) must not trigger Blackguard.
        [Fact]
        public void ICC_245_Does_Not_Damage_On_Minion_Heal()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayMinion(game, "ICC_245", 6);
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            ally.Damage = 1;
            Minion victim = PutEnemyOnBoard(game, "CS2_200");
            int victimHp = victim.Health;
            IPlayable heal = InHand(game, "CS2_041"); // Ancestral Healing (minion)
            Assert.True(game.Process(PlayOption(game, heal, ally)));
            Assert.Equal(victimHp, victim.Health); // no damage
        }

        // DAL_355: DAMAGE is not a heal -> no Druid spell added.
        [Fact]
        public void DAL_355_Does_Not_Add_On_Damage()
        {
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            PlayMinion(game, "DAL_355", 3);
            int handBefore = game.Player1.HandZone.Count;
            IPlayable dmg = InHand(game, "CS2_037"); // Frost Shock: deal 1 to enemy hero (damage, not heal)
            Assert.True(game.Process(PlayOption(game, dmg, game.Player2.Hero)));
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // the spell left the hand, nothing added
        }

        // GVG_072: healing the HERO does not trigger the minion-heal Shadowboxer.
        [Fact]
        public void GVG_072_Does_Not_Damage_On_Hero_Heal()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            PlayMinion(game, "GVG_072", 2);
            game.Player1.Hero.Damage = 6;
            int enemyTotalBefore = game.Player2.Hero.Health + game.Player2.BoardZone.GetAll().Sum(x => x.Health);
            IPlayable heal = InHand(game, "CS2_089"); // Holy Light: restore hero
            Assert.True(game.Process(PlayOption(game, heal)));
            int enemyTotalAfter = game.Player2.Hero.Health + game.Player2.BoardZone.GetAll().Sum(x => x.Health);
            Assert.Equal(enemyTotalBefore, enemyTotalAfter); // no damage
        }
    }
}
