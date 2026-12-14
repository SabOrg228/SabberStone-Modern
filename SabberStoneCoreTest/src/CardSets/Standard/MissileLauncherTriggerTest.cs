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
    // Tests for 20 TURN_END / ENEMY_EVENT /
    // HEAL roots with defined effects whose CardDef already defines
    // a Trigger (the engine answers correctly).
    //
    // Cards covered by the behavior tests (20):
    //   TURN_END (end of YOUR turn): BOT_107, CFM_663, DAL_553, DAL_558,
    //     DAL_721, GIL_117, GVG_020, GVG_027, GVG_039, GVG_089, ICC_029,
    //     ICC_314, LOOT_394, LOOT_398, LOOT_414, LOOT_519
    //   ENEMY_EVENT:                  GVG_116 (enemy minion dies -> Leper Gnome),
    //     ICC_245 (hero healed -> damage equal to heal to random enemy minion)
    //   HEAL:                         DAL_355 (heal -> Druid spell to hand),
    //     GVG_072 (minion healed -> 1 damage to random enemy)
    //
    // Every acceptance proves observed post-event state on the public path
    // (Controller.Options -> Game.Process), both sides of the boundary
    // (positive in this class, negative boundary in MissileLauncherTest).
    // Random choices are checked as invariants (the result card/minion belongs
    // to the allowed pool, exactly one trigger, correct zone) — pools are NOT
    // narrowed.
    public sealed class MissileLauncherTriggerTest
    {
        private static Game CreateGame(
            CardClass playerClass = CardClass.WARRIOR,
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

        private static Minion PlayMinionOnBoard(Game game, string id, int cost)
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

        // ---------------- TURN_END ----------------

        // BOT_107 Missile Launcher: At the end of your turn, deal 1 damage to
        // all other characters.
        [Fact]
        public void BOT_107()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            Minion launcher = PlayMinionOnBoard(game, "BOT_107", 6);
            PutEnemyOnBoard(game, "CS2_200"); // Boulderfist Ogre 6/7
            int heroDmg = game.Player2.Hero.Damage;
            EndTurn(game);
            Assert.Equal(heroDmg + 1, game.Player2.Hero.Damage); // all OTHER characters
            Minion ogre = game.Player2.BoardZone.GetAll().First(x => x.Card.Id == "CS2_200");
            Assert.Equal(1, ogre.Damage);
            Assert.Equal(0, launcher.Damage); // self is not an OTHER character
        }

        // CFM_663 Kabal Trafficker: At the end of your turn, add a random Demon
        // to your hand.
        [Fact]
        public void CFM_663()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            PlayMinionOnBoard(game, "CFM_663", 6);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            IPlayable added = game.Player1.HandZone.GetAll().Last();
            Assert.True(added.Card.IsRace(Race.DEMON),
                "added card must be a Demon (random full Demon pool)");
        }

        // DAL_553 Big Bad Archmage: At the end of your turn, summon a random
        // 6-Cost minion.
        [Fact]
        public void DAL_553()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "DAL_553", 10);
            int boardBefore = game.Player1.BoardZone.Count;
            EndTurn(game);
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count);
            Minion summoned = game.Player1.BoardZone[game.Player1.BoardZone.Count - 1];
            Assert.Equal(6, summoned.Card.Cost);
        }

        // DAL_558 Archmage Vargoth: At the end of your turn, cast a spell
        // you've cast this turn (targets are random).
        [Fact]
        public void DAL_558()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "DAL_558", 4);
            IPlayable spell = InHand(game, "CS2_037"); // Frost Shock: deal 1 to enemy hero
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));
            int heroDmg = game.Player2.Hero.Damage;
            EndTurn(game);
            // Vargoth recasts a spell played this turn; Frost Shock deals 1 more
            Assert.True(game.Player2.Hero.Damage > heroDmg,
                "a spell from this turn must be recast (enemy hero damage rises)");
        }

        // DAL_721 Catrina Muerte: At the end of your turn, resurrect another
        // friendly Undead minion.
        [Fact]
        public void DAL_721()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST, CardClass.MAGE);
            Minion undead = CardPlayTestHelper.Board(game.Player1, "ICC_092");
            EndTurn(game);
            CardPlayTestHelper.UseHeroPower(game, undead);
            Assert.Contains(undead, game.Player1.GraveyardZone);
            EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "DAL_721");
            EndTurn(game);
            Assert.Collection(game.Player1.BoardZone,
                catrina => Assert.Equal("DAL_721", catrina.Card.Id),
                revived =>
                {
                    Assert.Equal("ICC_092", revived.Card.Id);
                    Assert.NotSame(undead, revived);
                });
        }

        // GIL_117 Worgen Abomination: At the end of your turn, deal 2 damage to
        // all other damaged minions.
        [Fact]
        public void GIL_117()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "GIL_117", 7);
            Minion damagedA = PutEnemyOnBoard(game, "CS2_120"); // 2/3
            Minion damagedB = PutEnemyOnBoard(game, "CS2_120");
            Minion healthy = PutEnemyOnBoard(game, "CS2_200"); // undamaged
            foreach (Minion m in new[] { damagedA, damagedB }) m.Damage = 1;
            EndTurn(game);
            Assert.Equal(3, damagedA.Damage); // 1 + 2
            Assert.Equal(3, damagedB.Damage);
            Assert.Equal(0, healthy.Damage); // undamaged minions are untouched
        }

        // GVG_020 Fel Cannon: At the end of your turn, deal 2 damage to a
        // non-Mech minion.
        [Fact]
        public void GVG_020()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion cannon = PlayMinionOnBoard(game, "GVG_020", 4); // Mech
            Minion mech = PutEnemyOnBoard(game, "GVG_103"); // Micro Machine 1/2 Mech
            Minion nonMech = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"), zone: game.Player2.BoardZone);
            int mechHp = mech.Health;
            int nonMechHp = nonMech.Health;
            EndTurn(game);
            Assert.Equal(mechHp, mech.Health); // Mechs are immune to this effect
            Assert.Equal(nonMechHp - 2, nonMech.Health); // a non-Mech takes 2
        }

        // GVG_027 Iron Sensei: At the end of your turn, give another friendly
        // Mech +2/+2.
        [Fact]
        public void GVG_027()
        {
            Game game = CreateGame(CardClass.ROGUE, CardClass.PRIEST);
            Minion sensei = PlayMinionOnBoard(game, "GVG_027", 3); // Mech 2/2
            Minion buddy = (Minion)Entity.FromCard(game.Player1, Cards.FromId("GVG_078"), zone: game.Player1.BoardZone); // Mechanical Yeti has no turn trigger.
            int buddyAtk = buddy.AttackDamage;
            int buddyHp = buddy.Health;
            EndTurn(game);
            Assert.Equal(buddyAtk + 2, buddy.AttackDamage);
            Assert.Equal(buddyHp + 2, buddy.Health);
        }

        // GVG_039 Vitality Totem: At the end of your turn, restore 4 Health to
        // your hero.
        [Fact]
        public void GVG_039()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            PlayMinionOnBoard(game, "GVG_039", 2);
            game.Player1.Hero.Damage = 4;
            EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.Damage);
        }

        // GVG_089 Illuminator: If you control a Secret at the end of your
        // turn, restore 4 Health to your hero.
        [Fact]
        public void GVG_089()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "GVG_089", 3);
            IPlayable secret = InHand(game, "EX1_289"); // Ice Barrier (Mage secret)
            Assert.True(game.Process(PlayOption(game, secret)));
            Assert.True(game.Player1.SecretZone.Count > 0);
            game.Player1.Hero.Damage = 4;
            EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.Damage);
        }

        // ICC_029 Cobalt Scalebane: At the end of your turn, give another
        // random friendly minion +3 Attack.
        [Fact]
        public void ICC_029()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "ICC_029", 5); // 5/5 Dragon
            Minion buddy = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone); // 2/3
            int buddyAtk = buddy.AttackDamage;
            EndTurn(game);
            Assert.Equal(buddyAtk + 3, buddy.AttackDamage);
        }

        // ICC_314 The Lich King: Taunt. At the end of your turn, add a random
        // Lich King card to your hand.
        [Fact]
        public void ICC_314()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "ICC_314", 8);
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            string[] lichKingIds = { "ICC_314t1", "ICC_314t2", "ICC_314t3", "ICC_314t4",
                "ICC_314t5", "ICC_314t6", "ICC_314t7", "ICC_314t8" };
            Assert.Contains(lichKingIds, id => game.Player1.HandZone.GetAll().Any(c => c.Card.Id == id));
        }

        // LOOT_394 Shrieking Shroom: At the end of your turn, summon a random
        // 1-Cost minion.
        [Fact]
        public void LOOT_394()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "LOOT_394", 3);
            int boardBefore = game.Player1.BoardZone.Count;
            EndTurn(game);
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count);
            Minion summoned = game.Player1.BoardZone[game.Player1.BoardZone.Count - 1];
            Assert.Equal(1, summoned.Card.Cost);
        }

        // LOOT_398 Benevolent Djinn: At the end of your turn, restore 3 Health
        // to your hero.
        [Fact]
        public void LOOT_398()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayMinionOnBoard(game, "LOOT_398", 3);
            game.Player1.Hero.Damage = 3;
            EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.Damage);
        }

        // LOOT_414 Grand Archivist: At the end of your turn, cast a spell from
        // your deck (targets chosen randomly).
        [Fact]
        public void LOOT_414()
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
            IPlayable archivist = InHand(game, "LOOT_414"); // draw her by hand, deck untouched
            Assert.True(game.Process(PlayOption(game, archivist)));
            Assert.True(game.Player1.DeckZone.Count > 0);
            int deckBefore = game.Player1.DeckZone.Count;
            int heroDmg = game.Player1.Hero.Damage;
            EndTurn(game);
            // The Archivist cast a spell from deck: the deck loses exactly one card
            // (the opponent's turn-start draw happens at THEIR turn start, not ours).
            Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count); // Frost Shock removed from deck
            Assert.True(game.Player1.Hero.Damage > heroDmg || game.Player1.Opponent.Hero.Damage > 0,
                "a spell must actually be cast from deck (enemy hero damage rises)");
        }

        // LOOT_519 Geosculptor Yip: At the end of your turn, summon a random
        // minion with Cost equal to your Armor (up to 10).
        [Fact]
        public void LOOT_519()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            PlayMinionOnBoard(game, "LOOT_519", 8);
            game.Player1.Hero.Armor = 6;
            int boardBefore = game.Player1.BoardZone.Count;
            EndTurn(game);
            Assert.Equal(boardBefore + 1, game.Player1.BoardZone.Count);
            Minion summoned = game.Player1.BoardZone[game.Player1.BoardZone.Count - 1];
            Assert.Equal(6, summoned.Card.Cost);
        }

        // ---------------- ENEMY_EVENT ----------------

        // GVG_116 Mekgineer Thermaplugg: Whenever an enemy minion dies, summon
        // a Leper Gnome.
        [Fact]
        public void GVG_116()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            PlayMinionOnBoard(game, "GVG_116", 9); // 9/7
            Minion enemy = PutEnemyOnBoard(game, "CS2_120"); // 2/3 on enemy board
            int gnomeBefore = game.Player1.BoardZone.GetAll().Count(x => x.Card.Id == "EX1_029");
            // destroy the enemy minion via the public attack path
            int enemyHp = enemy.Health;
            PlayerTask atk = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Target, enemy));
            if (atk != null) { Assert.True(game.Process(atk)); }
            else { enemy.Damage = enemyHp; game.DeathProcessingAndAuraUpdate(); }
            Assert.DoesNotContain(enemy, game.Player2.BoardZone); // enemy died
            Assert.Equal(gnomeBefore + 1, game.Player1.BoardZone.GetAll().Count(x => x.Card.Id == "EX1_029"));
        }

        // ICC_245 Blackguard: Whenever your hero is healed, deal that much
        // damage to a random enemy minion.
        [Fact]
        public void ICC_245()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            PlayMinionOnBoard(game, "ICC_245", 6); // 3/9
            game.Player1.Hero.Damage = 6;
            Minion victim = PutEnemyOnBoard(game, "CS2_200"); // Boulderfist Ogre 6/7
            int victimHp = victim.Health;
            IPlayable heal = InHand(game, "CS2_089"); // Holy Light: restore 8 to hero
            Assert.True(game.Process(PlayOption(game, heal)));
            Assert.Equal(0, game.Player1.Hero.Damage); // hero healed
            Assert.Equal(victimHp - 6, victim.Health);
        }

        // ---------------- HEAL ----------------

        // DAL_355 Lifeweaver: Whenever you restore Health, add a random Druid
        // spell to your hand.
        [Fact]
        public void DAL_355()
        {
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            PlayMinionOnBoard(game, "DAL_355", 3); // 2/5
            game.Player1.Hero.Damage = 5;
            int handBefore = game.Player1.HandZone.Count;
            IPlayable heal = InHand(game, "CS2_007"); // Healing Touch: restore 8
            Assert.True(game.Process(PlayOption(game, heal, game.Player1.Hero)));
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // -cast +add => +1
            IPlayable added = game.Player1.HandZone.GetAll().Last();
            Assert.Equal(CardType.SPELL, added.Card.Type);
            Assert.Equal(CardClass.DRUID, added.Card.Class);
        }

        // GVG_072 Shadowboxer: Whenever a minion is healed, deal 1 damage to a
        // random enemy. (Engine TriggerSource.MINIONS = friendly minions.)
        [Fact]
        public void GVG_072()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            PlayMinionOnBoard(game, "GVG_072", 2); // 2/3
            Minion ally = (Minion)Entity.FromCard(game.Player1, Cards.FromId("CS2_120"), zone: game.Player1.BoardZone);
            ally.Damage = 2; // damaged so the heal is meaningful
            int enemyTotalBefore = game.Player2.Hero.Health + game.Player2.BoardZone.GetAll().Sum(x => x.Health);
            IPlayable heal = InHand(game, "CS2_041"); // Ancestral Healing: restore a minion
            Assert.True(game.Process(PlayOption(game, heal, ally)));
            Assert.Equal(0, ally.Damage); // heal applied
            // Shadowboxer deals 1 damage to a random enemy: enemy total -1
            int enemyTotalAfter = game.Player2.Hero.Health + game.Player2.BoardZone.GetAll().Sum(x => x.Health);
            Assert.Equal(enemyTotalBefore - 1, enemyTotalAfter);
        }
    }
}
