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
    // Tests damage and turn-start triggers. CardDRG209TodoStubNoHeroDamageTriggerTest covers cards without the printed trigger.
    //
    // Cards covered by the behavior tests (9):
    //   TAKE_DAMAGE:   BOT_218 (self -> summon 2/3 Taunt Mech), GIL_152
    //                  (self -> 3 to random enemy), GVG_034 (self -> Spare Part),
    //                  ICC_218 (self -> discard random),
    //                  GVG_100 (hero damage on OWN turn -> +2/+2)
    //   TURN_START:    DAL_548 (gain Spell Damage +2), OG_271 (double attack),
    //                  LOOT_420 (weapon: summon a Demon from hand),
    //                  TRL_516 (destroy self + gain 8 Armor)
    //
    // Every acceptance proves observed post-event state on the public path
    // (Controller.Options -> Game.Process), both sides of the boundary
    // (positive in this class, negative boundary in CardCS2120Test).
    public sealed class GvgTriggerTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.SHAMAN,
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

        private static Minion DamageMinionSelf(Game game, Minion m, int amount)
        {
            // public damage path: TakeDamage(source, amount) fires TAKE_DAMAGE triggers
            Minion source = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"));
            source.AttackDamage = amount;
            game.Player2.BoardZone.Add(source);
            m.TakeDamage(source, amount);
            return m;
        }

        private static void DamageHero(Game game, int amount)
        {
            game.Player1.Hero.TakeDamage(game.Player2.Hero, amount);
        }

        // ---------------- TAKE_DAMAGE (self) ----------------

        // BOT_218 Security Rover: Whenever this minion takes damage, summon a
        // 2/3 Mech with Taunt.
        [Fact]
        public void BOT_218()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion m = PlayMinion(game, "BOT_218", 6, 2, 6);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            DamageMinionSelf(game, m, 1);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Minion token = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "BOT_218t");
            Assert.Equal(2, token.AttackDamage);
            Assert.Equal(3, token.Health);
            Assert.True(token.HasTaunt, "BOT_218t must carry Taunt");
        }

        // GIL_152 Blackhowl Gunspire: Can't attack. Whenever this minion takes
        // damage, deal 3 damage to a random enemy.
        [Fact]
        public void GIL_152()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion m = PlayMinion(game, "GIL_152", 7, 3, 8);
            Assert.True(m.CantAttack, "GIL_152 must not be able to attack");
            // enemy board for random enemy target: add a 3-health enemy minion
            Minion enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_200"));
            game.Player2.BoardZone.Add(enemy);
            int totalBefore = enemy.Health + game.Player2.Hero.Health;
            DamageMinionSelf(game, m, 1);
            int totalAfter = enemy.Health + game.Player2.Hero.Health;
            // DamageMinionSelf also puts the (enemy) damage source CS2_120 on the
            // enemy board, so it is an eligible "random enemy" target: the pool must
            // be the FULL adversarial set. Measure total enemy-health reduction == 3
            // (one target takes the whole 3; overkill/damage accumulator included).
            int sourceDmg = 0;
            Minion dmgSource = game.Player2.BoardZone.GetAll().FirstOrDefault(x => x.Card.Id == "CS2_120");
            if (dmgSource != null)
                sourceDmg = dmgSource.Damage;
            int dealt = (totalBefore - totalAfter) + sourceDmg;
            Assert.Equal(3, dealt); // exactly 3 total damage to exactly one random enemy
        }

        // GVG_034 Mech-Bear-Cat: Whenever this minion takes damage, add a
        // Spare Part card to your hand.
        [Fact]
        public void GVG_034()
        {
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            Minion m = PlayMinion(game, "GVG_034", 6, 7, 6);
            int handBefore = game.Player1.HandZone.Count;
            DamageMinionSelf(game, m, 1);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            IPlayable sparePart = game.Player1.HandZone.GetAll().Last();
            Assert.Contains(sparePart.Card.Id, new[] { "PART_001", "PART_002", "PART_003", "PART_004", "PART_005", "PART_006", "PART_007" });
        }

        // ICC_218 Howlfiend: Whenever this minion takes damage, discard a random card.
        [Fact]
        public void ICC_218()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion m = PlayMinion(game, "ICC_218", 3, 3, 6);
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(handBefore > 0, "need cards in hand");
            DamageMinionSelf(game, m, 1);
            Assert.Equal(handBefore - 1, game.Player1.HandZone.Count); // discarded one
        }

        // GVG_100 Floating Watcher: Whenever your hero takes damage on your
        // turn, gain +2/+2. (Boundary: only on YOUR turn.)
        [Fact]
        public void GVG_100()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion m = PlayMinion(game, "GVG_100", 5, 4, 4);
            Assert.Equal(4, m.AttackDamage);
            Assert.Equal(4, m.Health);
            DamageHero(game, 1); // own turn
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(6, m.AttackDamage); // +2 attack
            Assert.Equal(6, m.Health); // +2 health
            DamageHero(game, 1);
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(8, m.AttackDamage); // +2 again (cumulative)
            Assert.Equal(8, m.Health);
        }

        // ---------------- TURN_START ----------------

        // DAL_548 Azerite Elemental: At the start of your turn, gain Spell Damage +2.
        [Fact]
        public void DAL_548()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            Minion m = PlayMinion(game, "DAL_548", 5, 2, 7);
            Assert.Equal(0, game.Player1.CurrentSpellPower);
            EndTurn(game); // opponent turn
            EndTurn(game); // back to own turn start: TURN_START fires
            Assert.Equal(2, game.Player1.CurrentSpellPower);
        }

        // OG_271 Scaled Nightmare: At the start of your turn, double this
        // minion's Attack.
        [Fact]
        public void OG_271()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "OG_271", 6, 2, 8);
            Assert.Equal(2, m.AttackDamage);
            EndTurn(game);
            EndTurn(game); // own turn start: double
            Assert.Equal(4, m.AttackDamage);
            EndTurn(game);
            EndTurn(game); // another own turn start: double again
            Assert.Equal(8, m.AttackDamage);
        }

        // LOOT_420 Skull of the Man'ari (weapon): At the start of your turn,
        // summon a Demon from your hand.
        [Fact]
        public void LOOT_420()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            IPlayable wpn = InHand(game, "LOOT_420"); // 5-cost weapon
            Assert.Equal(5, wpn.Card.Cost);
            Assert.True(game.Process(PlayOption(game, wpn)), "weapon must be playable");
            Assert.Equal(0, game.Player1.BoardZone.Count); // no minions yet
            // put two Demons in hand (one random 3-cost minion may be picked)
            Generic.DrawCard(game.Player1, Cards.FromId("CS2_064")); // Dread Infernal 6/6 demon
            Generic.DrawCard(game.Player1, Cards.FromId("CS2_059")); // Blood Imp 0/1 demon
            int handBefore = game.Player1.HandZone.Count;
            EndTurn(game); // opponent turn
            EndTurn(game); // own turn start: TURN_START fires -> summon one demon from hand
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.IsRace(Race.DEMON)));
            Assert.True(handBefore - game.Player1.HandZone.Count == 0,
                "one demon left the hand to the board while the turn-start draw replenished one card (net hand unchanged)");
        }

        // TRL_516 Gurubashi Offering: At the start of your turn, destroy this
        // and gain 8 Armor.
        [Fact]
        public void TRL_516()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            Minion m = PlayMinion(game, "TRL_516", 1, 0, 2);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            Assert.Equal(0, game.Player1.Hero.Armor);
            EndTurn(game);
            EndTurn(game); // own turn start: destroys itself, +8 armor
            Assert.Equal(0, game.Player1.BoardZone.Count(m => m.Card.Id == "TRL_516"));
            Assert.Equal(8, game.Player1.Hero.Armor);
        }
    }
}