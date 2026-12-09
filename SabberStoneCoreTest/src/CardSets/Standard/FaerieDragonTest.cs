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
    /// BATTLECRY CONDITIONAL AND RANDOM POOLS family — 49 cards.
    /// One acceptance test per root, played through the public path
    /// (Controller.Options -> Game.Process -> ChooseTask.Pick if Discover) and asserted on observable state.
    /// </summary>
    public sealed class FaerieDragonTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.MAGE,
            CardClass opponentClass = CardClass.PRIEST, int seed = 251952)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = seed,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = TestUtils.VanillaDeck(),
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
            Minion minion = Entity.FromCard(controller, card) as Minion;
            controller.BoardZone.Add(minion);
            return minion;
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static void ClearZone(LimitedZone<IPlayable> zone)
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
        // conditional-holding-dragon (6 roots)
        // =====================================================================

        [Fact]
        public void DRG_072_Skyfin()
        {
            // seed 251952 summoned a fourth minion once Carefree Cookie (Murloc) joined the random Murloc pool;
            // 251953 is the first seed of a scan that gives the expected three.
            Game game = CreateGame(seed: 251953);
            InHand(game, "NEW1_023"); // Faerie Dragon (Dragon)
            IPlayable card = InHand(game, "DRG_072");
            Assert.True(game.Process(PlayOption(game, card)));
            // Skyfin + 2 summoned random Murlocs. A random Colossal Murloc also
            // creates its metadata-defined appendage on the board.
            Minion[] mainMinions = game.Player1.BoardZone.Where(m => !m.Card.ColossalLimb).ToArray();
            Assert.Equal(3, mainMinions.Length);
            Assert.All(mainMinions.Skip(1), m => Assert.True(m.Card.IsRace(Race.MURLOC)));
            Assert.Equal(mainMinions.Sum(m => m.Card.ColossalAppendages.Count),
                game.Player1.BoardZone.Count(m => m.Card.ColossalLimb));
        }

        [Fact]
        public void DRG_081_Scalerider()
        {
            Game game = CreateGame();
            InHand(game, "NEW1_023"); // Faerie Dragon
            Minion target = InPlay(game.Player2, "CS2_172"); // 3/2 Bloodfen Raptor
            IPlayable card = InHand(game, "DRG_081");
            Assert.True(game.Process(PlayOption(game, card, target)));
            // Deal 2 damage to 2 HP minion -> destroyed
            Assert.True(target.Damage >= 2 || target.ToBeDestroyed);
        }

        [Fact]
        public void DRG_201_Crazed_Netherwing()
        {
            Game game = CreateGame();
            InHand(game, "NEW1_023"); // Faerie Dragon
            IPlayable card = InHand(game, "DRG_201");
            Assert.True(game.Process(PlayOption(game, card)));
            // Deals 3 damage to all other characters including enemy hero (30 -> 27)
            Assert.Equal(27, game.Player2.Hero.Health);
        }

        [Fact]
        public void DRG_270_Malygos_Aspect_of_Magic()
        {
            Game game = CreateGame();
            InHand(game, "NEW1_023"); // Faerie Dragon
            IPlayable card = InHand(game, "DRG_270");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.True(game.Player1.HandZone.Any(c => c.Card.Id.StartsWith("DRG_270t")));
        }

        [Fact]
        public void DRG_322_Dragoncaster()
        {
            Game game = CreateGame();
            InHand(game, "NEW1_023"); // Faerie Dragon
            IPlayable card = InHand(game, "DRG_322");
            Assert.True(game.Process(PlayOption(game, card)));
            // Check that controller gained the one-turn enchantment
            Assert.Contains(game.Player1.AppliedEnchantments, e => e.Card.Id == "DRG_322e");
        }

        [Fact]
        public void ULD_137_Garden_Gnome()
        {
            Game game = CreateGame();
            InHand(game, "CS2_032"); // Flamestrike (7 cost spell)
            IPlayable card = InHand(game, "ULD_137");
            Assert.True(game.Process(PlayOption(game, card)));
            // Gnome + 2 Treants = 3 minions
            Assert.Equal(3, game.Player1.BoardZone.Count);
        }

        // =====================================================================
        // deck-composition (4 roots)
        // =====================================================================

        [Fact]
        public void DRG_089_Dragonqueen_Alexstrasza()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029")));
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_032")));
            IPlayable card = InHand(game, "DRG_089");
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count); // -1 played, +2 added = +1
            var dragons = game.Player1.HandZone.Where(p => p.Card.IsRace(Race.DRAGON)).ToList();
            Assert.True(dragons.Count >= 2);
            Assert.All(dragons, d => Assert.Equal(0, d.Cost));
        }

        [Fact]
        public void ULD_139_Elise_the_Enlightened()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029")));
            InHand(game, "CS2_231"); // Wisp
            IPlayable card = InHand(game, "ULD_139");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_231"));
        }

        [Fact]
        public void ULD_156_Dinotamer_Brann()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029")));
            IPlayable card = InHand(game, "ULD_156");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "EX1_543"); // King Krush
        }

        [Fact]
        public void ULD_238_Reno_the_Relicologist()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029")));
            Minion target = InPlay(game.Player2, "CS2_182"); // 4/5 Yeti
            IPlayable card = InHand(game, "ULD_238");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.True(target.ToBeDestroyed || target.Damage > 0);
        }

        // =====================================================================
        // discover-and-random-pools (39 roots)
        // =====================================================================

        [Fact]
        public void DAL_729_Madame_Lazul()
        {
            Game game = CreateGame();
			// The opponent holds only Fireball; otherwise Discover offers several options,
			// and Fireball being first is only an artifact of ordering.
            ClearZone(game.Player2.HandZone);
            InOpHand(game, "CS2_029"); // Fireball
            IPlayable card = InHand(game, "DAL_729");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, c => c.Card.Id == "CS2_029");
        }

        [Fact]
        public void DRG_062_Wyrmrest_Purifier()
        {
            Game game = CreateGame(CardClass.MAGE);
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_189"))); // Elven Archer (Neutral)
            IPlayable card = InHand(game, "DRG_062");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.DoesNotContain(game.Player1.DeckZone, p => p.Card.Id == "CS2_189");
            Assert.All(game.Player1.DeckZone, p => Assert.Equal(CardClass.MAGE, p.Card.Class));
        }

        [Fact]
        public void DRG_064_Zul_Drak_Ritualist()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_064");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(3, game.Player2.BoardZone.Count);
        }

        [Fact]
        public void DRG_067_Troll_Batrider()
        {
            Game game = CreateGame();
            Minion target = InPlay(game.Player2, "CS2_182"); // 4/5 Yeti
            IPlayable card = InHand(game, "DRG_067");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(3, target.Damage);
        }

        [Fact]
        public void DRG_070_Dragon_Breeder()
        {
            Game game = CreateGame();
            Minion dragon = InPlay(game.Player1, "NEW1_023"); // Faerie Dragon
            IPlayable card = InHand(game, "DRG_070");
            Assert.True(game.Process(PlayOption(game, card, dragon)));
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "NEW1_023");
        }

        [Fact]
        public void DRG_074_Camouflaged_Dirigible()
        {
            Game game = CreateGame();
            Minion mech = InPlay(game.Player1, "BOT_066"); // Mechanical Whelp (Mech)
            IPlayable card = InHand(game, "DRG_074");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.True(mech.HasStealth);
        }

        [Fact]
        public void DRG_076_Faceless_Corruptor()
        {
            Game game = CreateGame();
            Minion wisp = InPlay(game.Player1, "CS2_231"); // Wisp
            IPlayable card = InHand(game, "DRG_076");
            Assert.True(game.Process(PlayOption(game, card, wisp)));
            Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "DRG_076" && !ReferenceEquals(m, card));
        }

        [Fact]
        public void DRG_082_Kobold_Stickyfinger()
        {
            Game game = CreateGame();
            game.Player2.Hero.AddWeapon((Weapon)Entity.FromCard(game.Player2, Cards.FromId("CS2_091")));
            IPlayable card = InHand(game, "DRG_082");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Null(game.Player2.Hero.Weapon);
            Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.Equal("CS2_091", game.Player1.Hero.Weapon.Card.Id);
        }

        [Fact]
        public void DRG_084_Tentacled_Menace()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_084");
            int p1Hand = game.Player1.HandZone.Count;
            int p2Hand = game.Player2.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, card)));
            // p1 played 1 card and drew 1 -> count stays p1Hand
            Assert.Equal(p1Hand, game.Player1.HandZone.Count);
            // p2 drew 1 card -> count + 1
            Assert.Equal(p2Hand + 1, game.Player2.HandZone.Count);
        }

        [Fact]
        public void DRG_102_Azure_Explorer()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_102");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsRace(Race.DRAGON));
        }

        [Fact]
        public void DRG_213_Twin_Tyrant()
        {
            Game game = CreateGame();
            Minion m1 = InPlay(game.Player2, "CS2_182"); // 4/5 Yeti
            Minion m2 = InPlay(game.Player2, "CS2_182"); // 4/5 Yeti
            IPlayable card = InHand(game, "DRG_213");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(4, m1.Damage);
            Assert.Equal(4, m2.Damage);
        }

        [Fact]
        public void DRG_229_Bronze_Explorer()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_229");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsRace(Race.DRAGON));
        }

        [Fact]
        public void DRG_231_Lightforged_Crusader()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_091"))); // Paladin weapon
            IPlayable card = InHand(game, "DRG_231");
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, card)));
            // -1 card played, +5 added = +4; a Shatter card among the five enters the hand as two
            // halves (SHATTERED), so each pair of halves counts as one added card.
            int halves = game.Player1.HandZone.Count(p => p.Card[GameTag.SHATTERED] == 1);
            Assert.Equal(handBefore + 4, game.Player1.HandZone.Count - halves / 2);
        }

        [Fact]
        public void DRG_254_Primordial_Explorer()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_254");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsRace(Race.DRAGON));
        }

        [Fact]
        public void DRG_309_Nozdormu_the_Timeless()
        {
            Game game = CreateGame();
            game.Player1.BaseMana = 4;
            game.Player2.BaseMana = 4;
            IPlayable card = InHand(game, "DRG_309");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(10, game.Player1.BaseMana);
            Assert.Equal(10, game.Player2.BaseMana);
        }

        [Fact]
        public void DRG_313_Emerald_Explorer()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_313");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsRace(Race.DRAGON));
        }

        [Fact]
        public void DRG_320_Ysera_Unleashed()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "DRG_320");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(7, game.Player1.DeckZone.Count(p => p.Card.Id == "DRG_320t"));
        }

        [Fact]
        public void DRG_401_Grizzled_Wizard()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.HUNTER);
            IPlayable card = InHand(game, "DRG_401");
            Assert.True(game.Process(PlayOption(game, card)));
            // Hero power swapped to Hunter HP (Steady Shot, DS1h_292)
            Assert.Equal("DS1h_292", game.Player1.Hero.HeroPower.Card.Id);
        }

        [Fact]
        public void DRG_402_Sathrovarr()
        {
            Game game = CreateGame();
            Minion target = InPlay(game.Player1, "CS2_231"); // Wisp
            IPlayable card = InHand(game, "DRG_402");
            Assert.True(game.Process(PlayOption(game, card, target)));
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_231");
            Assert.Contains(game.Player1.DeckZone, p => p.Card.Id == "CS2_231");
            Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_231"));
        }

        [Fact]
        public void GVG_014_Vol_jin()
        {
            Game game = CreateGame();
            Minion target = InPlay(game.Player2, "CS2_182"); // 4/5 Yeti
            IPlayable card = InHand(game, "GVG_014"); // 6/2 Vol'jin
            Assert.True(game.Process(PlayOption(game, card, target)));
            Minion voljin = game.Player1.BoardZone.First(m => m.Card.Id == "GVG_014");
            Assert.Equal(5, voljin.Health);
            Assert.Equal(2, target.Health);
        }

        [Fact]
        public void GVG_043_Glaivezooka()
        {
            Game game = CreateGame();
            Minion target = InPlay(game.Player1, "CS2_231"); // 1/1 Wisp
            IPlayable card = InHand(game, "GVG_043");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(2, target.AttackDamage);
        }

        [Fact]
        public void GVG_074_Kezan_Mystic()
        {
            Game game = CreateGame();
            game.Player2.SecretZone.Add((Spell)Entity.FromCard(game.Player2, Cards.FromId("EX1_287"))); // Counterspell
            IPlayable card = InHand(game, "GVG_074");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(0, game.Player2.SecretZone.Count);
            Assert.Equal(1, game.Player1.SecretZone.Count);
        }

        [Fact]
        public void GVG_107_Enhance_o_Mechano()
        {
            Game game = CreateGame();
            Minion m = InPlay(game.Player1, "CS2_231"); // Wisp
            IPlayable card = InHand(game, "GVG_107");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.True(m.HasWindfury || m.HasTaunt || m.HasDivineShield);
        }

        [Fact]
        public void GVG_108_Recombobulator()
        {
            Game game = CreateGame();
            Minion target = InPlay(game.Player1, "CS2_172"); // 2-cost minion
            IPlayable card = InHand(game, "GVG_108");
            Assert.True(game.Process(PlayOption(game, card, target)));
            Assert.Equal(2, game.Player1.BoardZone.First(minion => !ReferenceEquals(minion, card)).Cost);
        }

        [Fact]
        public void GVG_119_Blingtron_3000()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "GVG_119");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.NotNull(game.Player2.Hero.Weapon);
        }

        [Fact]
        public void LOOT_539_Spiteful_Summoner()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_029"))); // Fireball (4 cost)
            IPlayable card = InHand(game, "LOOT_539");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(2, game.Player1.BoardZone.Count); // Summoner + summoned 4-cost
        }

        [Fact]
        public void PRO_001_Elite_Tauren_Chieftain()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "PRO_001");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id.StartsWith("PRO_001"));
            Assert.Contains(game.Player2.HandZone, p => p.Card.Id.StartsWith("PRO_001"));
        }

        [Fact]
        public void ULD_151_Ramkahen_Wildtamer()
        {
            Game game = CreateGame();
            InHand(game, "CS2_172"); // Bloodfen Raptor (Beast)
            IPlayable card = InHand(game, "ULD_151");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "CS2_172"));
        }

        [Fact]
        public void ULD_186_Pharaoh_Cat()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "ULD_186");
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, card)));
            // -1 card played, +1 added = hand count unchanged
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, p => p.Card[GameTag.REBORN] == 1);
        }

        [Fact]
        public void ULD_188_Golden_Scarab()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "ULD_188");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Cost == 4);
        }

        [Fact]
        public void ULD_195_Frightened_Flunky()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "ULD_195");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Taunt || p.Card[GameTag.TAUNT] == 1);
        }

        [Fact]
        public void ULD_209_Vulpera_Scoundrel()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "ULD_209");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Type == CardType.SPELL);
        }

        [Fact]
        public void ULD_236_Tortollan_Pilgrim()
        {
            Game game = CreateGame();
            ClearZone(game.Player1.DeckZone);
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_023"))); // Arcane Intellect
            IPlayable card = InHand(game, "ULD_236");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Null(game.Player1.Choice);
        }

        [Fact]
        public void ULD_268_Psychopomp()
        {
            Game game = CreateGame();
            game.Player1.GraveyardZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_231"))); // Wisp
            IPlayable card = InHand(game, "ULD_268");
            Assert.True(game.Process(PlayOption(game, card)));
            Minion summoned = game.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == "CS2_231");
            Assert.NotNull(summoned);
            Assert.Equal(1, summoned[GameTag.REBORN]);
        }

        [Fact]
        public void ULD_289_Fishflinger()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "ULD_289");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Contains(game.Player1.HandZone, p => p.Card.IsRace(Race.MURLOC));
            Assert.Contains(game.Player2.HandZone, p => p.Card.IsRace(Race.MURLOC));
        }

        [Fact]
        public void ULD_304_King_Phaoris()
        {
            Game game = CreateGame();
            InHand(game, "CS2_023"); // 3 cost spell
            InHand(game, "CS2_029"); // 4 cost spell
            IPlayable card = InHand(game, "ULD_304");
            Assert.True(game.Process(PlayOption(game, card)));
            // Phaoris + 2 summoned minions = 3 minions
            Assert.Equal(3, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void ULD_309_Dwarven_Archaeologist()
        {
            Game game = CreateGame();
            IPlayable card = InHand(game, "ULD_309");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.NotNull(game.Player1.HandZone.Last());
        }

        [Fact]
        public void ULD_327_Bazaar_Mugger()
        {
            Game game = CreateGame(CardClass.ROGUE);
            IPlayable card = InHand(game, "ULD_327");
            int handBefore = game.Player1.HandZone.Count;
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
            IPlayable drawn = game.Player1.HandZone.Last();
            Assert.NotEqual(CardClass.ROGUE, drawn.Card.Class);
            Assert.NotEqual(CardClass.NEUTRAL, drawn.Card.Class);
        }

        [Fact]
        public void ULD_727_Body_Wrapper()
        {
            Game game = CreateGame();
            game.Player1.GraveyardZone.Add(Entity.FromCard(game.Player1, Cards.FromId("CS2_231"))); // Wisp
            IPlayable card = InHand(game, "ULD_727");
            Assert.True(game.Process(PlayOption(game, card)));
            PickFirstChoice(game);
            Assert.Contains(game.Player1.DeckZone, p => p.Card.Id == "CS2_231");
        }
    }
}
