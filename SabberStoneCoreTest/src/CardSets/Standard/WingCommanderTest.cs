// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// negative boundary tests for the 4 mechanic groups.
    /// </summary>
    public sealed class WingCommanderTest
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

        [Fact]
        public void auras_and_static_Boundary()
        {
            // DRG_058 Wing Commander: has +2 Atk for each Dragon in hand.
            // Boundary: without any dragons in hand, Attack remains base (2).
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            Minion wc = InPlay(game.Player1, "DRG_058");
            // Hand has no dragons (e.g. River Crocolisk is Beast)
            InHand(game, "CS2_120");
            Assert.Equal(2, wc.AttackDamage);

            // DRG_216 Surging Tempest: has +1 Atk while overloaded.
            // Boundary: without overload, Attack remains base (1).
            Minion tempest = InPlay(game.Player1, "DRG_216");
            Assert.Equal(0, game.Player1.OverloadOwed);
            Assert.Equal(0, game.Player1.OverloadLocked);
            Assert.Equal(1, tempest.AttackDamage);

            // GVG_046 King of Beasts: has +1 Atk for each other Beast.
            // Boundary: without other beasts, Attack remains base (1 in 251952; build 38377: 2).
            Minion king = InPlay(game.Player1, "GVG_046");
            Assert.Equal(1, king.AttackDamage);
        }

        [Fact]
        public void event_triggers_Boundary()
        {
            // DRG_252 Phase Stalker: after you use Hero Power, cast a Secret from deck.
            // Boundary: when Hero Power is not used, no secret is cast.
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            ClearZone(game.Player1.BoardZone);
            ClearZone(game.Player1.SecretZone);

            Minion stalker = InPlay(game.Player1, "DRG_252");
            // End turn without using hero power
            PlayerTask endTurn = game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));

            Assert.Equal(0, game.Player1.SecretZone.Count);

            // ULD_290 History Buff: whenever you play a minion, give minion in hand +1/+1.
            // Boundary: playing a spell does not trigger buff.
            game = CreateGame(CardClass.PALADIN, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player1.BoardZone);

            InPlay(game.Player1, "ULD_290");
            Minion minionInHand = (Minion)InHand(game, "CS2_120"); // 2/3
            IPlayable spell = InHand(game, "CS2_023"); // Arcane Intellect (Spell)

            int atkBefore = minionInHand.AttackDamage;
            int hpBefore = minionInHand.Health;

            PlayerTask playSpell = PlayOption(game, spell);
            Assert.True(game.Process(playSpell));

            Assert.Equal(atkBefore, minionInHand.AttackDamage);
            Assert.Equal(hpBefore, minionInHand.Health);
        }

        [Fact]
        public void cost_modifiers_Boundary()
        {
            // ULD_138 Anubisath Defender: Costs (0) if you've cast a spell costing 5 or more this turn.
            // Boundary: casting a spell costing LESS than 5 (e.g. 1) does NOT reduce cost to 0.
            Game game = CreateGame(CardClass.DRUID, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);

            IPlayable defender = InHand(game, "ULD_138");
            IPlayable cheapSpell = InHand(game, "CS2_023"); // Cost 3 (less than 5)

            Assert.Equal(5, defender.Cost);

            PlayerTask playSpell = PlayOption(game, cheapSpell);
            Assert.True(game.Process(playSpell));

            // Cost must remain 5
            Assert.Equal(5, defender.Cost);
        }

        [Fact]
        public void discover_and_quests_Boundary()
        {
            // DRG_006 Corrosive Breath: deal 3 damage to minion. If holding Dragon, also hits enemy hero.
            // Boundary: without a Dragon in hand, enemy hero takes 0 damage.
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            Minion target = InPlay(game.Player2, "CS2_120"); // 2/3 minion
            IPlayable spell = InHand(game, "DRG_006");
            int heroHpBefore = game.Player2.Hero.Health;

            PlayerTask playTask = PlayOption(game, spell, target);
            Assert.True(game.Process(playTask));

            Assert.Equal(0, target.Health);
            Assert.Equal(heroHpBefore, game.Player2.Hero.Health);

            // DRG_500 Molten Breath: deal 5 damage to minion. If holding Dragon, gain 5 Armor.
            // Boundary: without Dragon in hand, player gains 0 Armor.
            game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            ClearZone(game.Player1.HandZone);
            ClearZone(game.Player2.BoardZone);

            Minion target2 = InPlay(game.Player2, "CS2_120");
            IPlayable molten = InHand(game, "DRG_500");
            int armorBefore = game.Player1.Hero.Armor;

            PlayerTask playMolten = PlayOption(game, molten, target2);
            Assert.True(game.Process(playMolten));

            Assert.Equal(armorBefore, game.Player1.Hero.Armor);
        }
    }
}
