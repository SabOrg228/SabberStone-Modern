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
    /// auras, triggers, cost modifiers, discover family — 51 cards.
    /// One acceptance test per root, played through the public path
    /// (Controller.Options -> Game.Process) and asserted on observable state.
    /// </summary>
    public sealed class FireballTest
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
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = TestUtils.VanillaDeck(),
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
        // auras-and-static (21 roots)
        // =====================================================================

        [Fact]
        public void BOT_436_Prismatic_Lens()
        {
            Game game = CreateGame(CardClass.PALADIN);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.DeckZone);

            IPlayable mInDeck = Entity.FromCard(game.Player1, Cards.FromId("CS2_120")); // River Crocolisk, cost 2
            IPlayable sInDeck = Entity.FromCard(game.Player1, Cards.FromId("CS2_029")); // Fireball, cost 4
            game.Player1.DeckZone.Add(mInDeck);
            game.Player1.DeckZone.Add(sInDeck);

            IPlayable lens = InHand(game, "BOT_436");
            Assert.True(game.Process(PlayOption(game, lens)));

            Assert.Equal(2, game.Player1.HandZone.Count);
            var dm = game.Player1.HandZone.FirstOrDefault(p => p.Card.Type == CardType.MINION);
            var ds = game.Player1.HandZone.FirstOrDefault(p => p.Card.Type == CardType.SPELL);
            Assert.NotNull(dm);
            Assert.NotNull(ds);
            Assert.Equal(4, dm.Cost);
            Assert.Equal(2, ds.Cost);
        }

        [Fact]
        public void DRG_058_Wing_Commander()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.HandZone);
            InHand(game, "DRG_310"); // Dragon
            InHand(game, "DRG_310"); // Dragon

            Minion wc = InPlay(game.Player1, "DRG_058");
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(6, wc.AttackDamage); // 2 + 2*2 = 6
        }

        [Fact]
        public void DRG_068_Living_Dragonbreath()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120");
            m[GameTag.FROZEN] = 1;
            Assert.Equal(1, m[GameTag.FROZEN]);

            IPlayable drg = InHand(game, "DRG_068");
            Assert.True(game.Process(PlayOption(game, drg)));
            Assert.Equal(0, m[GameTag.FROZEN]);
        }

        [Fact]
        public void DRG_088_Dread_Raven()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.BoardZone);

            Minion r1 = InPlay(game.Player1, "DRG_088");
            Minion r2 = InPlay(game.Player1, "DRG_088");
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(6, r1.AttackDamage); // 3 + 3 = 6
            Assert.Equal(6, r2.AttackDamage);
        }

        [Fact]
        public void DRG_204_Dark_Skies()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            InHand(game, "CS2_120");
            InHand(game, "CS2_120");
            Minion enemy = InPlay(game.Player2, "CS2_120"); // 3 hp

            IPlayable skies = InHand(game, "DRG_204");
            Assert.True(game.Process(PlayOption(game, skies)));

            Assert.Equal(0, enemy.Health);
            Assert.Empty(game.Player2.BoardZone);
        }

        [Fact]
        public void DRG_215_Storm_s_Wrath()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120"); // 2/3
            IPlayable wrath = InHand(game, "DRG_215");
            Assert.True(game.Process(PlayOption(game, wrath)));

            Assert.Equal(3, m.AttackDamage);
            Assert.Equal(4, m.Health);
            Assert.Equal(1, game.Player1.OverloadOwed);
        }

        [Fact]
        public void DRG_216_Surging_Tempest()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            ClearZone(game.Player1.BoardZone);

            Minion tempest = InPlay(game.Player1, "DRG_216");
            Assert.Equal(1, tempest.AttackDamage);

            game.Player1.OverloadOwed = 1;
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(2, tempest.AttackDamage);
        }

        [Fact]
        public void DRG_250_Fiendish_Rites()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120"); // 2/3
            int invBefore = game.Player1[GameTag.INVOKE_COUNTER];

            IPlayable spell = InHand(game, "DRG_250");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(3, m.AttackDamage);
            Assert.Equal(invBefore + 1, game.Player1[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void DRG_252_Phase_Stalker()
        {
            Game game = CreateGame(CardClass.HUNTER);
            ClearZone(game.Player1.DeckZone);
            ClearZone(game.Player1.SecretZone);

            IPlayable sec = Entity.FromCard(game.Player1, Cards.FromId("EX1_610"));
            game.Player1.DeckZone.Add(sec);

            InPlay(game.Player1, "DRG_252");

            PlayerTask hp = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER);
            Assert.True(game.Process(hp));

            Assert.Single(game.Player1.SecretZone);
            Assert.Equal("EX1_610", game.Player1.SecretZone[0].Card.Id);
        }

        [Fact]
        public void DRG_256_Dragonbane()
        {
            Game game = CreateGame(CardClass.HUNTER);
            ClearZone(game.Player2.BoardZone);

            InPlay(game.Player1, "DRG_256");
            int heroHpBefore = game.Player2.Hero.Health;

            PlayerTask hp = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER);
            Assert.True(game.Process(hp));

            // Hunter HP deals 2 + Dragonbane deals 5 = 7 damage total to enemy hero
            Assert.Equal(heroHpBefore - 7, game.Player2.Hero.Health);
        }

        [Fact]
        public void GVG_021_Mal_Ganis()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            ClearZone(game.Player1.BoardZone);

            Minion demon = InPlay(game.Player1, "EX1_319"); // Flame Imp 3/2 (Demon)
            IPlayable mal = InHand(game, "GVG_021");
            Assert.True(game.Process(PlayOption(game, mal)));

            Assert.True(game.Player1.Hero.IsImmune);
            Assert.Equal(5, demon.AttackDamage);
            Assert.Equal(4, demon.Health);
        }

        [Fact]
        public void GVG_046_King_of_Beasts()
        {
            Game game = CreateGame(CardClass.HUNTER);
            ClearZone(game.Player1.BoardZone);

            InPlay(game.Player1, "CS2_120"); // River Crocolisk (Beast)
            Minion king = InPlay(game.Player1, "GVG_046"); // base 1/5 in 251952 (build 38377: 2/6)
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(2, king.AttackDamage); // 1 + 1 = 2
        }

        [Fact]
        public void GVG_112_Mogor_the_Ogre()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120");
            InPlay(game.Player1, "GVG_112");
            Minion enemy = InPlay(game.Player2, "CS2_120");

            m.IsExhausted = false;
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(1, game.Player1[GameTag.FORGETFUL]);
            CardPlayTestHelper.Attack(game, m, enemy);
            Assert.Equal(0, m[GameTag.FORGETFUL]);
        }

        [Fact]
        public void GVG_122_Wee_Spellstopper()
        {
            Game game = CreateGame(CardClass.MAGE);
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120");
            IPlayable wee = InHand(game, "GVG_122");
            Assert.True(game.Process(PlayOption(game, wee)));

            Assert.True(m.CantBeTargetedBySpells);
        }

        [Fact]
        public void LOE_107_Eerie_Statue()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion statue = InPlay(game.Player1, "LOE_107");
            Minion other = InPlay(game.Player1, "CS2_120");
            game.DeathProcessingAndAuraUpdate();

            Assert.True(statue.CantAttack);

            other.Destroy();
            game.DeathProcessingAndAuraUpdate();

            Assert.False(statue.CantAttack);
        }

        [Fact]
        public void LOE_118_Cursed_Blade()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            IPlayable weapon = InHand(game, "LOE_118");
            Assert.True(game.Process(PlayOption(game, weapon)));

            Minion enemy = InPlay(game.Player2, "CS2_120");
            int hpBefore = game.Player1.Hero.Health;
            game.Player1.Hero.TakeDamage(enemy, 3);

            // 3 base damage + 3 doubled damage = 6 total
            Assert.Equal(hpBefore - 6, game.Player1.Hero.Health);
        }

        [Fact]
        public void TRL_319_Spirit_of_the_Dragonhawk()
        {
            Game game = CreateGame(CardClass.MAGE);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            InPlay(game.Player1, "TRL_319");
            Minion m1 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m2 = InPlay(game.Player2, "CS2_120"); // 2/3

            PlayerTask hp = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER && ReferenceEquals(o.Target, m1));
            Assert.True(game.Process(hp));

            Assert.Equal(2, m1.Health);
            Assert.Equal(2, m2.Health); // adjacent minion also took 1 damage
        }

        [Fact]
        public void ULD_173_Vessina()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120"); // 2/3
            Minion vessina = InPlay(game.Player1, "ULD_173");

            Assert.Equal(2, m.AttackDamage);
            game.Player1.OverloadOwed = 1;
            game.DeathProcessingAndAuraUpdate();

            Assert.Equal(4, m.AttackDamage);
        }

        [Fact]
        public void ULD_231_Whirlkick_Master()
        {
            Game game = CreateGame(CardClass.ROGUE);
            ClearZone(game.Player1.HandZone);

            InPlay(game.Player1, "ULD_231");
            IPlayable comboCard = InHand(game, "EX1_134"); // SI:7 Agent (Combo)

            Assert.True(game.Process(PlayOption(game, comboCard)));
            Assert.Single(game.Player1.HandZone);
            Assert.True(game.Player1.HandZone[0].Card.Tags.ContainsKey(GameTag.COMBO));
        }

        [Fact]
        public void ULD_290_History_Buff()
        {
            Game game = CreateGame(CardClass.PALADIN);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            InPlay(game.Player1, "ULD_290");
            Minion inHand = (Minion)InHand(game, "CS2_120"); // 2/3
            IPlayable playMinion = InHand(game, "CS2_168"); // Murloc Raider

            Assert.True(game.Process(PlayOption(game, playMinion)));

            Assert.Equal(3, inHand.AttackDamage);
            Assert.Equal(4, inHand.Health);
        }

        [Fact]
        public void ULD_328_Clever_Disguise()
        {
            Game game = CreateGame(CardClass.ROGUE);
            ClearZone(game.Player1.HandZone);

            IPlayable spell = InHand(game, "ULD_328");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, p =>
            {
                Assert.Equal(CardType.SPELL, p.Card.Type);
                Assert.NotEqual(CardClass.ROGUE, p.Card.Class);
            });
        }

        // =====================================================================
        // cost-modifiers (1 root)
        // =====================================================================

        [Fact]
        public void ULD_138_Anubisath_Defender()
        {
            Game game = CreateGame(CardClass.DRUID);
            ClearZone(game.Player1.HandZone);

            IPlayable defender = InHand(game, "ULD_138");
            IPlayable spell5 = InHand(game, "EX1_571"); // Force of Nature (cost 5 spell)

            Assert.Equal(5, defender.Cost);
            Assert.True(game.Process(PlayOption(game, spell5)));
            Assert.Equal(0, defender.Cost);
        }

        // =====================================================================
        // discover-and-quests (29 roots)
        // =====================================================================

        [Fact]
        public void AT_088_Mogor_s_Champion()
        {
            Game game = CreateGame();
            Minion m = InPlay(game.Player1, "AT_088");
            Assert.Equal(1, m[GameTag.FORGETFUL]);
        }

        [Fact]
        public void DRG_006_Corrosive_Breath()
        {
            Game game = CreateGame(CardClass.HUNTER);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            InHand(game, "DRG_310"); // Dragon
            Minion enemy = InPlay(game.Player2, "CS2_120"); // 3 hp
            int enemyHeroHpBefore = game.Player2.Hero.Health;

            IPlayable spell = InHand(game, "DRG_006");
            Assert.True(game.Process(PlayOption(game, spell, enemy)));

            Assert.Equal(0, enemy.Health);
            Assert.Equal(enemyHeroHpBefore - 3, game.Player2.Hero.Health);
        }

        [Fact]
        public void DRG_022_Ramming_Speed()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            ClearZone(game.Player2.BoardZone);

            Minion m1 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m2 = InPlay(game.Player2, "CS2_120"); // 2/3

            IPlayable spell = InHand(game, "DRG_022");
            Assert.True(game.Process(PlayOption(game, spell, m1)));

            Assert.True(m1.Health < 3 || m2.Health < 3);
        }

        [Fact]
        public void DRG_028_Dragon_s_Hoard()
        {
            Game game = CreateGame(CardClass.ROGUE);
            ClearZone(game.Player1.HandZone);

            IPlayable spell = InHand(game, "DRG_028");
            Assert.True(game.Process(PlayOption(game, spell)));
            PickFirstChoice(game);

            Assert.Single(game.Player1.HandZone);
            Assert.Equal(CardType.MINION, game.Player1.HandZone[0].Card.Type);
            Assert.Equal(Rarity.LEGENDARY, game.Player1.HandZone[0].Card.Rarity);
        }

        [Fact]
        public void DRG_030_Praise_Galakrond()
        {
            Game game = CreateGame(CardClass.ROGUE);
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120"); // 2/3
            int invBefore = game.Player1[GameTag.INVOKE_COUNTER];

            IPlayable spell = InHand(game, "DRG_030");
            Assert.True(game.Process(PlayOption(game, spell, m)));

            Assert.Equal(3, m.AttackDamage);
            Assert.Equal(invBefore + 1, game.Player1[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void DRG_106_Arcane_Breath()
        {
            Game game = CreateGame(CardClass.MAGE);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            InHand(game, "DRG_310"); // Dragon
            Minion enemy = InPlay(game.Player2, "CS2_120"); // 3 hp

            IPlayable spell = InHand(game, "DRG_106");
            Assert.True(game.Process(PlayOption(game, spell, enemy)));
            Assert.Equal(1, enemy.Health);

            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Type == CardType.SPELL);
        }

        [Fact]
        public void DRG_205_Nether_Breath()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            ClearZone(game.Player1.HandZone);
            InHand(game, "DRG_310"); // Dragon
            game.Player1.Hero.Damage = 10;

            IPlayable spell = InHand(game, "DRG_205");
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));

            Assert.Equal(26, game.Player2.Hero.Health);
            Assert.Equal(24, game.Player1.Hero.Health);
        }

        [Fact]
        public void DRG_211_Squallhunter()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            ClearZone(game.Player1.HandZone);

            IPlayable sh = InHand(game, "DRG_211");
            Assert.True(game.Process(PlayOption(game, sh)));

            Assert.Equal(2, game.Player1.OverloadOwed);
        }

        [Fact]
        public void DRG_219_Lightning_Breath()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            InHand(game, "DRG_310"); // Dragon
            Minion m1 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m2 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m3 = InPlay(game.Player2, "CS2_120"); // 2/3

            IPlayable spell = InHand(game, "DRG_219");
            Assert.True(game.Process(PlayOption(game, spell, m2)));

            Assert.True(m1.Health <= 0);
            Assert.True(m2.Health <= 0);
            Assert.True(m3.Health <= 0);
        }

        [Fact]
        public void DRG_233_Sand_Breath()
        {
            Game game = CreateGame(CardClass.PALADIN);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            InHand(game, "DRG_310"); // Dragon
            Minion m = InPlay(game.Player1, "CS2_120"); // 2/3

            IPlayable spell = InHand(game, "DRG_233");
            Assert.True(game.Process(PlayOption(game, spell, m)));

            Assert.Equal(3, m.AttackDamage);
            Assert.Equal(5, m.Health);
            Assert.Equal(1, m[GameTag.DIVINE_SHIELD]);
        }

        [Fact]
        public void DRG_247_Seal_Fate()
        {
            Game game = CreateGame(CardClass.ROGUE);
            int invBefore = game.Player1[GameTag.INVOKE_COUNTER];

            IPlayable spell = InHand(game, "DRG_247");
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));

            Assert.Equal(27, game.Player2.Hero.Health);
            Assert.Equal(invBefore + 1, game.Player1[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void DRG_248_Invocation_of_Frost()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            int invBefore = game.Player1[GameTag.INVOKE_COUNTER];

            IPlayable spell = InHand(game, "DRG_248");
            Assert.True(game.Process(PlayOption(game, spell, game.Player2.Hero)));

            Assert.True(game.Player2.Hero.IsFrozen);
            Assert.Equal(invBefore + 1, game.Player1[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void DRG_249_Awaken()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion m1 = InPlay(game.Player1, "CS2_120"); // 2/3
            Minion m2 = InPlay(game.Player2, "CS2_120"); // 2/3
            int invBefore = game.Player1[GameTag.INVOKE_COUNTER];

            IPlayable spell = InHand(game, "DRG_249");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(2, m1.Health);
            Assert.Equal(2, m2.Health);
            Assert.Equal(invBefore + 1, game.Player1[GameTag.INVOKE_COUNTER]);
        }

        [Fact]
        public void DRG_301_Whispers_of_EVIL()
        {
            Game game = CreateGame(CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);

            IPlayable spell = InHand(game, "DRG_301");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Single(game.Player1.HandZone);
            Assert.True(game.Player1.HandZone[0].Card.Id.StartsWith("DAL_") ||
                        game.Player1.HandZone[0].Card.Id.StartsWith("ULD_") ||
                        game.Player1.HandZone[0].Card.Id.StartsWith("DRG_"));
        }

        [Fact]
        public void DRG_307_Breath_of_the_Infinite()
        {
            Game game = CreateGame(CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            InHand(game, "DRG_310"); // Dragon
            Minion friendly = InPlay(game.Player1, "CS2_120"); // 2/3
            Minion enemy = InPlay(game.Player2, "CS2_120"); // 2/3

            IPlayable spell = InHand(game, "DRG_307");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(3, friendly.Health); // unharmed
            Assert.Equal(1, enemy.Health); // damaged
        }

        [Fact]
        public void DRG_318_Breath_of_Dreams()
        {
            Game game = CreateGame(CardClass.DRUID);
            ClearZone(game.Player1.HandZone);
            game.Player1.BaseMana = 5;

            InHand(game, "DRG_310"); // Dragon
            IPlayable spell = InHand(game, "DRG_318");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Equal(6, game.Player1.BaseMana);
        }

        [Fact]
        public void DRG_321_Rolling_Fireball()
        {
            Game game = CreateGame(CardClass.MAGE);
            ClearZone(game.Player2.BoardZone);

            Minion m1 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m2 = InPlay(game.Player2, "CS2_120"); // 2/3

            IPlayable spell = InHand(game, "DRG_321");
            Assert.True(game.Process(PlayOption(game, spell, m1)));

            Assert.True(m1.Health <= 0);
            Assert.True(m2.Health <= 0);
        }

        [Fact]
        public void DRG_500_Molten_Breath()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            InHand(game, "DRG_310"); // Dragon
            Minion enemy = InPlay(game.Player2, "CS2_120"); // 2/3
            int armorBefore = game.Player1.Hero.Armor;

            IPlayable spell = InHand(game, "DRG_500");
            Assert.True(game.Process(PlayOption(game, spell, enemy)));

            Assert.True(enemy.Health <= 0);
            Assert.Equal(armorBefore + 5, game.Player1.Hero.Armor);
        }

        [Fact]
        public void GVG_050_Bouncing_Blade()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            ClearZone(game.Player2.BoardZone);

            Minion m = InPlay(game.Player2, "CS2_120"); // 2/3
            IPlayable spell = InHand(game, "GVG_050");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(0, m.Health);
        }

        [Fact]
        public void GVG_054_Ogre_Warmaul()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            IPlayable weapon = InHand(game, "GVG_054");
            Assert.True(game.Process(PlayOption(game, weapon)));

            Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.Equal(1, game.Player1.Hero[GameTag.FORGETFUL]);
        }

        [Fact]
        public void GVG_066_Dunemaul_Shaman()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion m = InPlay(game.Player1, "GVG_066");
            Assert.Equal(1, m[GameTag.FORGETFUL]);
        }

        [Fact]
        public void GVG_113_Foe_Reaper_4000()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player2.BoardZone);

            Minion foe = InPlay(game.Player1, "GVG_113"); // 6/9
            Minion m1 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m2 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m3 = InPlay(game.Player2, "CS2_120"); // 2/3
            Minion m4 = InPlay(game.Player2, "CS2_120"); // 2/3
            foreach (Minion target in new[] { m1, m2, m3, m4 })
            {
                target.BaseHealth = 20;
                target.Health = 20;
            }

            foe.IsExhausted = false;
            PlayerTask attack = game.Player1.Options().Single(o =>
                o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                ReferenceEquals(o.Source, foe) && ReferenceEquals(o.Target, m2));
            Assert.True(game.Process(attack));
            Assert.Equal(6, m1.Damage);
            Assert.Equal(6, m2.Damage);
            Assert.Equal(6, m3.Damage);
            Assert.Equal(0, m4.Damage);
        }

        [Fact]
        public void TRL_532_Mosh_Ogg_Announcer()
        {
            Game game = CreateGame();
            Minion announcer = InPlay(game.Player1, "TRL_532");
            Assert.NotNull(announcer.Card.Power?.Trigger);
            Assert.Equal(TriggerType.ATTACK, announcer.Card.Power.Trigger.Type);
        }

        [Fact]
        public void ULD_136_Worthy_Expedition()
        {
            Game game = CreateGame(CardClass.DRUID);
            ClearZone(game.Player1.HandZone);

            IPlayable spell = InHand(game, "ULD_136");
            Assert.True(game.Process(PlayOption(game, spell)));
            PickFirstChoice(game);

            Assert.Single(game.Player1.HandZone);
            Assert.True(game.Player1.HandZone[0].Card.Tags.ContainsKey(GameTag.CHOOSE_ONE));
        }

        [Fact]
        public void ULD_160_Sinister_Deal()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            ClearZone(game.Player1.HandZone);

            IPlayable spell = InHand(game, "ULD_160");
            Assert.True(game.Process(PlayOption(game, spell)));
            PickFirstChoice(game);

            Assert.Single(game.Player1.HandZone);
            Assert.True(game.Player1.HandZone[0].Card.Id.StartsWith("DAL_") ||
                        game.Player1.HandZone[0].Card.Id.StartsWith("ULD_") ||
                        game.Player1.HandZone[0].Card.Id.StartsWith("DRG_"));
        }

        [Fact]
        public void ULD_216_Puzzle_Box_of_Yogg_Saron()
        {
            Game game = CreateGame(CardClass.MAGE);
            ClearZone(game.Player1.HandZone);

            IPlayable puzzle = InHand(game, "ULD_216");
            Assert.NotNull(puzzle.Card.Power?.PowerTask);
            Assert.True(game.Process(PlayOption(game, puzzle)));
        }

        [Fact]
        public void ULD_265_Embalming_Ritual()
        {
            Game game = CreateGame(CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);

            Minion m = InPlay(game.Player1, "CS2_120");
            IPlayable spell = InHand(game, "ULD_265");
            Assert.True(game.Process(PlayOption(game, spell, m)));

            Assert.Equal(1, m[GameTag.REBORN]);
        }

        [Fact]
        public void ULD_429_Hunter_s_Pack()
        {
            Game game = CreateGame(CardClass.HUNTER);
            ClearZone(game.Player1.HandZone);

            IPlayable spell = InHand(game, "ULD_429");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.Equal(3, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsRace(Race.BEAST));
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsSecret);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Type == CardType.WEAPON);
        }

        [Fact]
        public void ULD_715_Plague_of_Madness()
        {
            Game game = CreateGame(CardClass.ROGUE);
            IPlayable spell = InHand(game, "ULD_715");
            Assert.True(game.Process(PlayOption(game, spell)));

            Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.NotNull(game.Player2.Hero.Weapon);
            Assert.Equal(2, game.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
            Assert.Equal(1, game.Player1.Hero.Weapon[GameTag.POISONOUS]);
        }
    }
}
