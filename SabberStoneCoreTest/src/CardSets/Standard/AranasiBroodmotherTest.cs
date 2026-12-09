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
    // Tests for the DECK family — reactions to
    // DRAW from own deck, SHUFFLE into own/opponent deck, and DISCARD from own
    // hand (17 roots with defined effects).
    //
    // Each root is already registered by the base loader with a CardDef Power.
    // These 14 cards have existing effects and can be exercised through legal game actions:
    //   DRAWS  : DAL_185 (when you draw THIS -> heal 4), GIL_620 (draw a minion
    //            -> summon 1/1 copy), GIL_691 (draw a minion -> add copy to
    //            hand), TRL_405 (draw a Beast -> +2/+2)
    //   SHUFFLE: BOT_087 (shuffle 10 class cards into deck, cost 1), DAL_719
    //            (when you shuffle a card -> add copy to hand), GVG_031 (shuffle
    //            an enemy minion into OPPONENT deck), LOOT_106 (shuffle 5
    //            Scrolls; scroll topdeck casts a random spell)
    //   DISCARD: AT_022 (play or discard -> 4 dmg random enemy), GIL_548 (draw 3,
    //            discard spells), ICC_841 (aura: +1 Attack per discarded card),
    //            TRL_245 (discard lowest-cost + deal 2 all minions), TRL_252
    //            (discard this -> add 2 copies), UNG_836 (discard this -> +2/+2
    //            return to hand)
    // Random choices are asserted as invariants on the full native pool; pools
    // are NOT narrowed. The three remaining roots are TODO stubs proven not
    // playable in TakNozwhiskerTest.
    public sealed class AranasiBroodmotherTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARLOCK,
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
            game.Player1.BaseMana = 14;
            game.Player2.BaseMana = 14;
            return game;
        }

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            return Generic.DrawCard(game.CurrentPlayer, card);
        }

        private static void ClearHand(Game game)
        {
            foreach (var p in game.Player1.HandZone.GetAll().ToList())
                game.Player1.HandZone.Remove(p);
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
            Assert.True(game.Process(PlayOption(game, source)));
            return game.CurrentPlayer.BoardZone.GetAll().Last(x => x.Card.Id == id);
        }

        private static void PutInDeck(Game game, string id)
        {
            var entity = Entity.FromCard(game.CurrentPlayer, Cards.FromId(id), zone: game.CurrentPlayer.DeckZone);
            Assert.NotNull(entity);
        }

        // ---------------- DRAWS ----------------

        // DAL_185 Aranasi Broodmother: Taunt. When you draw this, restore 4 Health to your hero.
        // Public path: draw the card FROM the deck (Generic.Draw uses DrawBlock which
        // fires the TopdeckTask); hero damage drops by 4. Opponent drawing their own
        // cards does not heal our hero (negative boundary in DollmasterDorianTest).
        [Fact]
        public void DAL_185()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 5;
            ClearHand(game);
            PutInDeck(game, "DAL_185");
            int dmgBefore = game.Player1.Hero.Damage;
            Generic.Draw(game.Player1);
            Assert.Equal(dmgBefore - 4, game.Player1.Hero.Damage);
        }

        // GIL_620 Dollmaster Dorian: Whenever you draw a minion, summon a 1/1 copy of it.
        // Copy goes to the board with the GIL_620e enchantment (1/1), the original stays in hand.
        [Fact]
        public void GIL_620()
        {
            Game game = CreateGame();
            Minion dorian = PlayMinion(game, "GIL_620", 5);
            ClearHand(game);
            int boardBefore = game.Player1.BoardZone.Count;
            var deckCard = Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.DeckZone); // Chillwind Yeti 4/5
            Generic.Draw(game.CurrentPlayer, deckCard);
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count); // copy summoned
            var copy = game.Player1.BoardZone.GetAll().Last(x => x.Card.Id == "CS2_182");
            Assert.Equal(1, copy.AttackDamage);
            Assert.Equal(1, copy.Health);
            Assert.Equal(1, game.CurrentPlayer.HandZone.GetAll().Count(x => x.Card.Id == "CS2_182")); // original in hand
        }

        // GIL_691 Archmage Arugal: Whenever you draw a minion, add a copy of it to your hand.
        [Fact]
        public void GIL_691()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinion(game, "GIL_691", 2);
            ClearHand(game);
            int handBefore = game.CurrentPlayer.HandZone.Count;
            var deckCard = Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_182"), zone: game.CurrentPlayer.DeckZone);
            Generic.Draw(game.CurrentPlayer, deckCard);
            Assert.Equal(handBefore + 2, game.CurrentPlayer.HandZone.Count); // original + copy
            Assert.Equal(2, game.CurrentPlayer.HandZone.GetAll().Count(x => x.Card.Id == "CS2_182"));
        }

        // TRL_405 Untamed Beastmaster: Whenever you draw a Beast, give it +2/+2.
        [Fact]
        public void TRL_405()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            PlayMinion(game, "TRL_405", 3);
            ClearHand(game);
            var deckCard = Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_172"), zone: game.CurrentPlayer.DeckZone); // Bloodfen Raptor 3/2 Beast
            Generic.Draw(game.CurrentPlayer, deckCard);
            var raptor = game.CurrentPlayer.HandZone.GetAll().Single(x => x.Card.Id == "CS2_172");
            // TRL_405e Warpaint +2/+2 applied to the drawn Beast in hand
            Assert.Equal(5, raptor[GameTag.ATK]);
            Assert.Equal(4, raptor[GameTag.HEALTH]);
        }

        // ---------------- SHUFFLE ----------------

        // BOT_087 Academic Espionage: Shuffle 10 cards from your opponent's class into your deck. They cost (1).
        // Random pool not narrowed: assert every added card is from the allowed set (opponent class or neutral)
        // and costs 1.
        [Fact]
        public void BOT_087()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.PRIEST);
            foreach (var p in game.Player1.DeckZone.GetAll().ToList())
                game.Player1.DeckZone.Remove(p);
            int deckBefore = game.Player1.DeckZone.Count;
            IPlayable espionage = InHand(game, "BOT_087");
            Assert.True(game.Process(PlayOption(game, espionage)));
            Assert.Equal(deckBefore + 10, game.Player1.DeckZone.Count);
            foreach (var c in game.Player1.DeckZone.GetAll())
            {
                Assert.True(c.Card.Class == CardClass.PRIEST || c.Card.Class == CardClass.NEUTRAL,
                    $"unexpected class {c.Card.Class} for {c.Card.Id}");
                Assert.Equal(1, c.Cost);
            }
        }

        // DAL_719 Tak Nozwhisker: Whenever you shuffle a card into your deck, add a copy to your hand.
        // Uses BOT_087 as the shuffle source (10 cards) -> Tak adds 10 copies to hand.
        [Fact]
        public void DAL_719()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.PRIEST);
            PlayMinion(game, "DAL_719", 7);
            ClearHand(game);
            int handBefore = game.Player1.HandZone.Count;
            IPlayable espionage = InHand(game, "BOT_087");
            Assert.True(game.Process(PlayOption(game, espionage)));
            Assert.Equal(handBefore + 10, game.Player1.HandZone.Count);
        }

        // GVG_031 Recycle: Shuffle an enemy minion into your opponent's deck.
        [Fact]
        public void GVG_031()
        {
            Game game = CreateGame();
            Minion enemyMinion = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_182"), zone: game.Player2.BoardZone);
            int oppDeckBefore = game.Player2.DeckZone.Count;
            IPlayable recycle = InHand(game, "GVG_031");
            Assert.True(game.Process(PlayOption(game, recycle, enemyMinion)));
            Assert.Contains(game.Player2.DeckZone.GetAll(), x => x.Card.Id == "CS2_182");
            Assert.Equal(oppDeckBefore + 1, game.Player2.DeckZone.Count);
            Assert.DoesNotContain(game.Player2.BoardZone, x => x.Id == enemyMinion.Id);
        }

        // LOOT_106 Deck of Wonders: Shuffle 5 Scrolls into your deck. When drawn, cast a random spell.
        // Proves the shuffle count (5 Scrolls). The drawn-scroll topdeck behaviour is
        // proven separately (LOOT_106t is consumed when drawn: it leaves the deck and
        // casts a random spell via the full native spell pool).
        [Fact]
        public void LOOT_106()
        {
            Game game = CreateGame();
            ClearHand(game);
            int deckBefore = game.Player1.DeckZone.Count;
            IPlayable deckOfWonders = InHand(game, "LOOT_106");
            Assert.True(game.Process(PlayOption(game, deckOfWonders)));
            Assert.Equal(deckBefore + 5, game.Player1.DeckZone.Count);
            Assert.Equal(5, game.Player1.DeckZone.GetAll().Count(x => x.Card.Id == "LOOT_106t"));
        }

        // ---------------- DISCARD ----------------

        // AT_022 Fist of Jaraxxus: When you play or discard this, deal 4 damage to a random enemy.
        // Plays the Fist directly -> 4 damage to a random enemy (single enemy hero here).
        [Fact]
        public void AT_022_Play()
        {
            Game game = CreateGame();
            int enemyDmgBefore = game.Player2.Hero.Damage;
            IPlayable fist = InHand(game, "AT_022");
            Assert.True(game.Process(PlayOption(game, fist)));
            Assert.Equal(4, game.Player2.Hero.Damage - enemyDmgBefore);
        }

        // GIL_548 Book of Specters: Draw 3 cards. Discard any spells drawn.
        [Fact]
        public void GIL_548()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            ClearHand(game);
            PutInDeck(game, "CS2_025"); // Arcane Explosion (spell) - drawn last
            PutInDeck(game, "CS2_029"); // Fireball (spell)
            PutInDeck(game, "CS2_182"); // Chillwind Yeti (minion) - drawn first
            int handBefore = game.Player1.HandZone.Count;
            IPlayable book = InHand(game, "GIL_548");
            Assert.True(game.Process(PlayOption(game, book)));
            // minion stays in hand; both spells were discarded
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, x => x.Card.Id == "CS2_182");
            Assert.DoesNotContain(game.Player1.HandZone, x => x.Card.Id == "CS2_025");
            Assert.DoesNotContain(game.Player1.HandZone, x => x.Card.Id == "CS2_029");
            Assert.Contains(game.Player1.GraveyardZone.GetAll(), x => x.Card.Id == "CS2_025");
            Assert.Contains(game.Player1.GraveyardZone.GetAll(), x => x.Card.Id == "CS2_029");
        }

        // ICC_841 Blood-Queen Lana'thel: Has +1 Attack for each card you've discarded this game.
        [Fact]
        public void ICC_841()
        {
            Game game = CreateGame();
            Minion lana = PlayMinion(game, "ICC_841", 5);
            Assert.Equal(1, lana.AttackDamage);
            // discard one card via Soulfire
            ClearHand(game);
            InHand(game, "EX1_308"); // Soulfire
            InHand(game, "CS2_172"); // Bloodfen Raptor -> discarded
            IPlayable soulfire = game.Player1.HandZone.GetAll().First(x => x.Card.Id == "EX1_308");
            Assert.True(game.Process(PlayOption(game, soulfire, game.Player2.Hero)));
            Assert.Equal(2, lana.AttackDamage);
        }

        // TRL_245 Shriek: Discard your lowest Cost card. Deal 2 damage to all minions.
        [Fact]
        public void TRL_245()
        {
            Game game = CreateGame();
            ClearHand(game);
            InHand(game, "CS2_182"); // Yeti cost 4
            InHand(game, "CS2_172"); // Raptor cost 2 (lowest remaining)
            IPlayable shriek = InHand(game, "TRL_245"); // cost 1 (played, not discarded)
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"), zone: game.Player2.BoardZone);
            Minion friendly = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_182"), zone: game.Player1.BoardZone);
            Assert.True(game.Process(PlayOption(game, shriek)));
            Assert.DoesNotContain(game.Player1.HandZone, x => x.Card.Id == "CS2_172");
            Assert.Contains(game.Player1.HandZone, x => x.Card.Id == "CS2_182");
            Assert.Equal(2, enemy.Damage);
            Assert.Equal(2, friendly.Damage);
        }

        // TRL_252 High Priestess Jeklik: When you discard this, add 2 copies of it to your hand.
        [Fact]
        public void TRL_252()
        {
            Game game = CreateGame();
            ClearHand(game);
            InHand(game, "TRL_252");
            InHand(game, "EX1_308"); // Soulfire
            int handBefore = game.Player1.HandZone.Count;
            IPlayable soulfire = game.Player1.HandZone.GetAll().First(x => x.Card.Id == "EX1_308");
            Assert.True(game.Process(PlayOption(game, soulfire, game.Player2.Hero)));
            Assert.Equal(2, game.Player1.HandZone.GetAll().Count(x => x.Card.Id == "TRL_252"));
            Assert.Equal(handBefore, game.Player1.HandZone.Count); // -1 soulfire -1 jeklik +2 copies
        }

        // UNG_836 Clutchmother Zavas: Whenever you discard this, give it +2/+2 and return it to your hand.
        [Fact]
        public void UNG_836()
        {
            Game game = CreateGame();
            ClearHand(game);
            InHand(game, "UNG_836");
            InHand(game, "EX1_308"); // Soulfire
            IPlayable soulfire = game.Player1.HandZone.GetAll().First(x => x.Card.Id == "EX1_308");
            Assert.True(game.Process(PlayOption(game, soulfire, game.Player2.Hero)));
            var zavas = game.Player1.HandZone.GetAll().Single(x => x.Card.Id == "UNG_836");
            Assert.Equal(4, zavas[GameTag.ATK]);
            Assert.Equal(4, zavas[GameTag.HEALTH]);
        }
    }
}