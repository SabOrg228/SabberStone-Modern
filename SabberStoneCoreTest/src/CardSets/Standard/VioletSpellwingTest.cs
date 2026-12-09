// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// SUMMON, DEATHRATTLE, COPY, TRANSFORM, DESTROY family — 22 cards.
    /// One acceptance test per root, played through the public path
    /// (Controller.Options -> Game.Process) and asserted on observable state.
    /// </summary>
    public sealed class VioletSpellwingTest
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

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Entity.FromCard(game.Player1, card);
            game.Player1.HandZone.Add(entity);
            return entity;
        }

        private static IPlayable InOpHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Entity.FromCard(game.Player2, card);
            game.Player2.HandZone.Add(entity);
            return entity;
        }

        private static Minion InPlay(Controller controller, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Minion entity = (Minion)Entity.FromCard(controller, card);
            controller.BoardZone.Add(entity);
            return entity;
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null, int chooseOne = 0)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)) &&
                (chooseOne == 0 || o.ChooseOne == chooseOne));
            Assert.NotNull(task);
            return task;
        }

        private static PlayerTask PlayOpOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.Player2.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static void ClearZone<T>(LimitedZone<T> zone) where T : IPlayable
        {
            while (zone.Count > 0)
                zone.Remove(0);
        }

        private static void PickFirstChoice(Game game)
        {
            Assert.NotNull(game.Player1.Choice);
            int picked = game.Player1.Choice.Choices[0];
            Assert.True(game.Process(ChooseTask.Pick(game.Player1, picked)));
        }

        // =====================================================================
        // deathrattle-effects (9 roots)
        // =====================================================================

        [Fact]
        public void DAL_377_Nine_Lives()
        {
            // Discover a friendly Deathrattle minion that died this game. Also trigger its Deathrattle.
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            // Have Violet Spellwing (DRG_107, Deathrattle: add Arcane Missiles to hand) die
            Minion spellwing = InPlay(game.Player1, "DRG_107");
            spellwing.Destroy();
            game.DeathProcessingAndAuraUpdate();

            ClearZone(game.Player1.HandZone);

            IPlayable nineLives = InHand(game, "DAL_377");
            PlayerTask playTask = PlayOption(game, nineLives);
            Assert.True(game.Process(playTask));

            // Discover UI is active
            PickFirstChoice(game);

            // Added discovered minion to hand AND triggered its Deathrattle (adding Arcane Missiles EX1_277 to hand)
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "DRG_107");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "EX1_277");
        }

        [Fact]
        public void DRG_049_Tasty_Flyfish()
        {
            // Deathrattle: Give a Dragon in your hand +2/+2.
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            Minion fish = InPlay(game.Player1, "DRG_049");
            IPlayable dragonInHand = InHand(game, "DRG_304"); // Chronobreaker (4/5 Dragon)
            Assert.Equal(4, ((Minion)dragonInHand).AttackDamage);
            Assert.Equal(5, ((Minion)dragonInHand).Health);

            fish.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(6, ((Minion)dragonInHand).AttackDamage);
            Assert.Equal(7, ((Minion)dragonInHand).Health);
        }

        [Fact]
        public void DRG_107_Violet_Spellwing()
        {
            // Deathrattle: Add an 'Arcane Missiles' spell to your hand.
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            Minion spellwing = InPlay(game.Player1, "DRG_107");
            spellwing.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "EX1_277");
        }

        [Fact]
        public void DRG_235_Dragonrider_Talritha()
        {
            // Deathrattle: Give a Dragon in your hand +3/+3 and this Deathrattle.
            Game game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            Minion talritha = InPlay(game.Player1, "DRG_235");
            IPlayable dragon1 = InHand(game, "DRG_304"); // 4/5 Dragon

            talritha.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(7, ((Minion)dragon1).AttackDamage);
            Assert.Equal(8, ((Minion)dragon1).Health);
            Assert.True(((Minion)dragon1).HasDeathrattle);
        }

        [Fact]
        public void DRG_304_Chronobreaker()
        {
            // [x]Deathrattle: If you're holding a Dragon, deal 3 damage to all enemy minions.
            Game game = CreateGame(CardClass.PRIEST, CardClass.WARLOCK);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion chrono = InPlay(game.Player1, "DRG_304");
            Minion friendly = InPlay(game.Player1, "CS2_120");
            Minion enemy = InPlay(game.Player2, "CS2_120");
            Minion enemySecond = InPlay(game.Player2, "CS2_120");
            foreach (Minion target in new[] { enemy, enemySecond })
            {
                target.BaseHealth = 20;
                target.Health = 20;
            }
            InHand(game, "CORE_NEW1_023"); // Faerie Dragon

            FixtureGameBuilder.Kill(game, chrono);

            Assert.Equal(3, enemy.Damage);
            Assert.Equal(3, enemySecond.Damage);
            Assert.Equal(0, friendly.Damage);
        }

        [Fact]
        public void LOE_061_Anubisath_Sentinel()
        {
            // Deathrattle: Give a random friendly minion +3/+3.
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            Minion sentinel = InPlay(game.Player1, "LOE_061");
            Minion friendly = InPlay(game.Player1, "CS2_120"); // 2/3 Crocolisk

            sentinel.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(5, friendly.AttackDamage);
            Assert.Equal(6, friendly.Health);
        }

        [Fact]
        public void ULD_266_Grandmummy()
        {
            // [x]Reborn Deathrattle: Give a random friendly minion +1/+1.
            Game game = CreateGame(CardClass.PRIEST, CardClass.WARRIOR);
            ClearZone(game.Player1.BoardZone);

            Minion mummy = InPlay(game.Player1, "ULD_266");
            Minion friendly = InPlay(game.Player1, "CS2_120"); // 2/3

            mummy.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(3, friendly.AttackDamage);
            Assert.Equal(4, friendly.Health);
        }

        [Fact]
        public void ULD_280_Sahket_Sapper()
        {
            // Deathrattle: Return a random enemy minion to your opponent's hand.
            Game game = CreateGame(CardClass.ROGUE, CardClass.MAGE);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);
            ClearZone(game.Player2.HandZone);

            Minion sapper = InPlay(game.Player1, "ULD_280");
            Minion enemy = InPlay(game.Player2, "CS2_120");

            sapper.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.DoesNotContain(enemy, game.Player2.BoardZone);
            Assert.Contains(enemy, game.Player2.HandZone);
        }

        [Fact]
        public void ULD_282_Jar_Dealer()
        {
            // [x]Deathrattle: Add a random 1-Cost minion to your hand.
            Game game = CreateGame(CardClass.WARLOCK, CardClass.MAGE);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            Minion dealer = InPlay(game.Player1, "ULD_282");
            dealer.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.Single(game.Player1.HandZone);
            Assert.Equal(1, game.Player1.HandZone[0].Card.Cost);
            Assert.Equal(CardType.MINION, game.Player1.HandZone[0].Card.Type);
        }

        // =====================================================================
        // summon-and-copy (8 roots)
        // =====================================================================

        [Fact]
        public void DRG_056_Parachute_Brigand()
        {
            // [x]After you play a Pirate, summon this minion from your hand.
            Game game = CreateGame(CardClass.ROGUE, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            IPlayable brigand = InHand(game, "DRG_056");
            IPlayable pirate = InHand(game, "NEW1_027"); // Southsea Deckhand (Pirate)

            PlayerTask playPirate = PlayOption(game, pirate);
            Assert.True(game.Process(playPirate));

            Assert.Contains(brigand, game.Player1.BoardZone);
            Assert.DoesNotContain(brigand, game.Player1.HandZone);
        }

        [Fact]
        public void DRG_096_Bandersmosh()
        {
            // [x]Each turn this is in your hand, transform it into a 5/5 copy of a random Legendary minion.
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.DeckZone);

            IPlayable bandersmosh = InHand(game, "DRG_096");

            // Turn change
            PlayerTask endTurn1 = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            game.Process(endTurn1);
            PlayerTask endTurn2 = game.Player2.Options().First(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            game.Process(endTurn2);

            // Now back to player 1 turn
            Assert.Single(game.Player1.HandZone);
            IPlayable transformed = game.Player1.HandZone[0];
            Assert.Equal(5, ((Minion)transformed).AttackDamage);
            Assert.Equal(5, ((Minion)transformed).Health);
            Assert.Equal(Rarity.LEGENDARY, transformed.Card.Rarity);
        }

        [Fact]
        public void DRG_104_Chenvaala()
        {
            // After you cast three spells in a turn, summon a 5/5 Elemental.
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            Minion chenvaala = InPlay(game.Player1, "DRG_104");
            IPlayable s1 = InHand(game, "EX1_277"); // Arcane Missiles
            IPlayable s2 = InHand(game, "EX1_277");
            IPlayable s3 = InHand(game, "EX1_277");

            Assert.True(game.Process(PlayOption(game, s1)));
            Assert.True(game.Process(PlayOption(game, s2)));
            Assert.True(game.Process(PlayOption(game, s3)));

            Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "DRG_104t2");
        }

        [Fact]
        public void DRG_217_Dragon_s_Pack()
        {
            // Summon two 2/3 Spirit Wolves with Taunt. If you've Invoked twice, give them +3/+3.
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);
            game.Player1[GameTag.INVOKE_COUNTER] = 2;

            IPlayable pack = InHand(game, "DRG_217");
            Assert.True(game.Process(PlayOption(game, pack)));

            Assert.Equal(2, game.Player1.BoardZone.Count);
            foreach (Minion m in game.Player1.BoardZone.OfType<Minion>())
            {
                Assert.Equal(5, m.AttackDamage);
                Assert.Equal(6, m.Health);
                Assert.True(m.HasTaunt);
            }
        }

        [Fact]
        public void DRG_311_Treenforcements()
        {
            // [x]Choose One - Give a minion +2 Health and Taunt; or Summon a 2/2 Treant.
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            IPlayable card = InHand(game, "DRG_311");
            PlayerTask playTask = PlayOption(game, card, chooseOne: 1); // summon 2/2 Treant
            Assert.True(game.Process(playTask));

            Assert.Single(game.Player1.BoardZone);
            Minion treant = game.Player1.BoardZone[0];
            Assert.Equal("DRG_311t", treant.Card.Id);
            Assert.Equal(2, treant.AttackDamage);
            Assert.Equal(2, treant.Health);
        }

        [Fact]
        public void ULD_134_BEEEES()
        {
            // [x]Choose a minion. Summon four 1/1 Bees that attack it.
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion target = InPlay(game.Player2, "CS2_120"); // 2/3
            IPlayable beees = InHand(game, "ULD_134");

            PlayerTask playTask = PlayOption(game, beees, target);
            Assert.True(game.Process(playTask));

            // Bees attacked the 2/3 minion. Minion takes up to 4 damage and dies.
            Assert.True(target.ToBeDestroyed || target.Health <= 0 || target.Zone?.Type != Zone.PLAY);
        }

        [Fact]
        public void ULD_135_Hidden_Oasis()
        {
            // Choose One - Summon a 6/6 Ancient with Taunt; or Restore #12 Health.
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            IPlayable oasis = InHand(game, "ULD_135");
            PlayerTask playTask = PlayOption(game, oasis, chooseOne: 1); // summon 6/6 Ancient with Taunt
            Assert.True(game.Process(playTask));

            Assert.Single(game.Player1.BoardZone);
            Minion ancient = game.Player1.BoardZone[0];
            Assert.Equal("ULD_135at", ancient.Card.Id);
            Assert.Equal(6, ancient.AttackDamage);
            Assert.Equal(6, ancient.Health);
            Assert.True(ancient.HasTaunt);
        }

        [Fact]
        public void ULD_292_Oasis_Surger()
        {
            // Rush Choose One - Gain +2/+2; or Summon a copy of this minion.
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            IPlayable surger = InHand(game, "ULD_292");
            PlayerTask playTask = PlayOption(game, surger, chooseOne: 2); // summon copy of this minion
            Assert.True(game.Process(playTask));

            Assert.Equal(2, game.Player1.BoardZone.Count);
            foreach (Minion m in game.Player1.BoardZone.OfType<Minion>())
            {
                Assert.Equal("ULD_292", m.Card.Id);
                Assert.Equal(3, m.AttackDamage);
                Assert.Equal(3, m.Health);
                Assert.True(m.IsRush);
            }
        }

        // =====================================================================
        // destroy-transform-and-shuffle (5 roots)
        // =====================================================================

        [Fact]
        public void DRG_246_Time_Rip()
        {
            // Destroy a minion. Invoke Galakrond.
            Game game = CreateGame(CardClass.PRIEST, CardClass.WARLOCK);
            ClearZone(game.Player2.BoardZone);

            Minion enemy = InPlay(game.Player2, "CS2_120");
            IPlayable rip = InHand(game, "DRG_246");

            PlayerTask playTask = PlayOption(game, rip, enemy);
            Assert.True(game.Process(playTask));

            Assert.True(enemy.ToBeDestroyed || enemy.Zone?.Type != Zone.PLAY);
            Assert.Equal(1, game.Player1[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void GVG_077_Anima_Golem()
        {
            // At the end of each turn, destroy this minion if it's your only one.
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            Minion golem = InPlay(game.Player1, "GVG_077");

            PlayerTask endTurn = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));

            Assert.True(golem.ToBeDestroyed || golem.Zone?.Type != Zone.PLAY);
        }

        [Fact]
        public void ULD_152_Pressure_Plate()
        {
            // Secret: After your opponent casts a spell, destroy a random enemy minion.
            Game game = CreateGame(CardClass.HUNTER, CardClass.MAGE);
            ClearZone(game.Player2.BoardZone);
            ClearZone(game.Player2.HandZone);

            IPlayable secret = InHand(game, "ULD_152");
            Assert.True(game.Process(PlayOption(game, secret)));
            Assert.Single(game.Player1.SecretZone);

            // End player 1 turn
            game.Process(game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.END_TURN));

            // Opponent turn: has minion and casts spell
            Minion opMinion = InPlay(game.Player2, "CS2_120");
            IPlayable spell = InOpHand(game, "EX1_277"); // Arcane Missiles

            Assert.True(game.Process(PlayOpOption(game, spell)));

            Assert.Empty(game.Player1.SecretZone);
            Assert.True(opMinion.ToBeDestroyed || opMinion.Zone?.Type != Zone.PLAY);
        }

        [Fact]
        public void ULD_172_Plague_of_Murlocs()
        {
            // Transform all minions into random Murlocs.
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            InPlay(game.Player1, "CS2_120"); // Beast
            InPlay(game.Player2, "GVG_077"); // Mech

            IPlayable plague = InHand(game, "ULD_172");
            Assert.True(game.Process(PlayOption(game, plague)));

            foreach (Minion m in game.Player1.BoardZone.Concat(game.Player2.BoardZone).OfType<Minion>())
            {
                Assert.True(m.IsRace(Race.MURLOC));
            }
        }

        [Fact]
        public void ULD_717_Plague_of_Flames()
        {
            // [x]Destroy all your minions. For each one, destroy a random enemy minion.
            Game game = CreateGame(CardClass.WARLOCK, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion m1 = InPlay(game.Player1, "CS2_120");
            Minion m2 = InPlay(game.Player1, "CS2_120");
            Minion e1 = InPlay(game.Player2, "CS2_120");
            Minion e2 = InPlay(game.Player2, "CS2_120");

            IPlayable plague = InHand(game, "ULD_717");
            Assert.True(game.Process(PlayOption(game, plague)));

            Assert.Empty(game.Player1.BoardZone);
            Assert.Empty(game.Player2.BoardZone);
        }
    }
}
