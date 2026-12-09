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
    // Tests for 12 TRIGGER_VISUAL
    // (permanent persistent trigger) roots with defined effects:
    // the engine CardDef already defines a Trigger, but the observed behavior
    // has never been verified through the public play path.
    //
    // Each card uses a registered trigger. Tests exercise it through Controller.Options and Game.Process.
    // The assertions below prove the OBSERVED post-event state (attack/health
    // deltas, summoned token, hero damage/heal, zone changes), not merely the
    // presence of the TRIGGER_VISUAL tag.
    //
    // Negative boundaries (the trigger does NOT fire on the neighboring event)
    // live in RiverCrocoliskTest.
    public sealed class TriggerTest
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

        private static IPlayable InHand(Game game, string id, CardClass cls = CardClass.INVALID)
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

        // ---------------- TURN_END ----------------

        // CFM_654 Friendly Bartender: At the end of your turn, restore 1 Health to your hero.
        [Fact]
        public void CFM_654()
        {
            Game game = CreateGame();
            game.Player1.Hero.Damage = 3;
            PlayMinion(game, "CFM_654", 2, 2, 3);
            Assert.Equal(3, game.Player1.Hero.Damage);
            EndTurn(game); // fires on OWN end turn
            Assert.Equal(2, game.Player1.Hero.Damage); // 1 restored
            EndTurn(game); // opponent end turn: our trigger doesn't fire on their turn
            Assert.Equal(2, game.Player1.Hero.Damage);
        }

        // TRL_057 Serpent Ward: At the end of your turn, deal 2 damage to the enemy hero.
        [Fact]
        public void TRL_057()
        {
            Game game = CreateGame();
            PlayMinion(game, "TRL_057", 2, 0, 2);
            Assert.Equal(0, game.Player2.Hero.Damage);
            EndTurn(game); // own turn end
            Assert.Equal(2, game.Player2.Hero.Damage); // 2 damage to enemy hero
            EndTurn(game); // opponent end turn: no extra damage
            Assert.Equal(2, game.Player2.Hero.Damage);
        }

        // UNG_201 Primalfin Totem: At the end of your turn, summon a 1/1 Murloc.
        [Fact]
        public void UNG_201()
        {
            Game game = CreateGame();
            PlayMinion(game, "UNG_201", 2, 0, 3);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            EndTurn(game); // own turn end
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Minion murloc = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "UNG_201t");
            Assert.Equal(1, murloc.AttackDamage);
            Assert.Equal(1, murloc.Health);
            EndTurn(game); // opponent end turn: no extra summon (eitherTurn not set)
            Assert.Equal(2, game.Player1.BoardZone.Count);
        }

        // ---------------- TURN_START ----------------

        // TRL_508 Regeneratin' Thug: At the start of your turn, restore 2 Health to this minion.
        [Fact]
        public void TRL_508()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "TRL_508", 4, 3, 5);
            m.Damage = 3;
            Assert.Equal(2, m.Health);
            EndTurn(game); // opponent turn
            EndTurn(game); // back to us: TURN_START fires on our turn start
            Assert.Equal(4, m.Health); // 2 restored on 3 damage -> 1 damage left
        }

        // LOOT_134 Toothy Chest: At the start of your turn, set this minion's Attack to 4.
        [Fact]
        public void LOOT_134()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "LOOT_134", 3, 0, 4);
            Assert.Equal(0, m.AttackDamage);
            EndTurn(game); // opponent turn
            EndTurn(game); // back to us: TURN_START fires
            Assert.Equal(4, m.AttackDamage); // set to 4
        }

        // ---------------- TAKE_DAMAGE (self) ----------------

        private static Minion DamageSelf(Game game, Minion m, int amount)
        {
            // public damage path: TakeDamage(source, amount) fires TAKE_DAMAGE triggers
            Minion source = (Minion)Entity.FromCard(game.Player2, Cards.FromId("CS2_120"));
            source.AttackDamage = amount;
            game.Player2.BoardZone.Add(source);
            m.TakeDamage(source, amount);
            return m;
        }

        // BRM_006 Imp Gang Boss: Whenever this minion takes damage, summon a 1/1 Imp.
        [Fact]
        public void BRM_006()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "BRM_006", 3, 2, 4);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            DamageSelf(game, m, 1);
            Assert.Equal(2, game.Player1.BoardZone.Count);
            Minion imp = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "BRM_006t");
            Assert.Equal(1, imp.AttackDamage);
            Assert.Equal(1, imp.Health);
        }

        // ICC_031 Night Howler: Whenever this minion takes damage, gain +2 Attack.
        [Fact]
        public void ICC_031()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "ICC_031", 4, 3, 4);
            Assert.Equal(3, m.AttackDamage);
            DamageSelf(game, m, 1);
            Assert.Equal(5, m.AttackDamage); // +2
            DamageSelf(game, m, 1);
            Assert.Equal(7, m.AttackDamage); // +2 again
        }

        // UNG_087 Bittertide Hydra: Whenever this minion takes damage, deal 3 damage to your hero.
        [Fact]
        public void UNG_087()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "UNG_087", 5, 8, 8);
            Assert.Equal(0, game.Player1.Hero.Damage);
            DamageSelf(game, m, 2);
            Assert.Equal(2, m.Damage);
            Assert.Equal(3, game.Player1.Hero.Damage); // 3 to own hero
        }

        // ---------------- CAST_SPELL ----------------

        // GVG_067 Stonesplinter Trogg: Whenever your opponent casts a spell, gain +1 Attack.
        [Fact]
        public void GVG_067()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            Minion m = PlayMinion(game, "GVG_067", 2, 2, 3);
            EndTurn(game); // opponent turn
            IPlayable spell = InHand(game, "CS2_029"); // Fireball: target enemy hero (us)
            Assert.True(game.Process(PlayOption(game, spell, game.Player1.Hero)));
            Assert.Equal(3, m.AttackDamage); // +1 from enemy spell
        }

        // CFM_060 Red Mana Wyrm: Whenever you cast a spell, gain +2 Attack.
        [Fact]
        public void CFM_060()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            Minion m = PlayMinion(game, "CFM_060", 5, 2, 6);
            IPlayable spell = InHand(game, "CS2_029"); // Fireball: target enemy hero
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));
            Assert.Equal(4, m.AttackDamage); // +2 from own spell
        }

        // ---------------- AFTER_SUMMON ----------------

        // OG_113 Darkshire Councilman: After you summon a minion, gain +1 Attack.
        [Fact]
        public void OG_113()
        {
            Game game = CreateGame();
            Minion m = PlayMinion(game, "OG_113", 3, 1, 5);
            Assert.Equal(1, m.AttackDamage);
            PlayMinion(game, "CS2_182", 4, 4, 5); // friendly 4/4/5
            Assert.Equal(2, m.AttackDamage); // +1 after friendly summon
        }

        // ---------------- AFTER_ATTACK (hero) ----------------

        // TRL_507 Sharkfin Fan: After your hero attacks, summon a 1/1 Pirate.
        [Fact]
        public void TRL_507()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            PlayMinion(game, "TRL_507", 2, 2, 2);
            Assert.Equal(1, game.Player1.BoardZone.Count);
            IPlayable wpn = InHand(game, "CS2_106"); // Fiery War Axe (3/2)
            Assert.True(game.Process(PlayOption(game, wpn)));
            PlayerTask heroAttack = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
                ReferenceEquals(o.Target, game.Player2.Hero));
            Assert.NotNull(heroAttack);
            Assert.True(game.Process(heroAttack));
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "TRL_507t"));
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "TRL_507"));
        }
    }
}