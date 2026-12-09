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
    // Checks existing cost and discount effects through legal game actions.
    // Hand and adaptive auras recompute during AuraUpdate after draws and state changes.
    //
    // Cards covered by the behavior tests (16):
    //   AT_120   Frost Giant         Costs (1) less for each time you used your hero power
    //   BRM_025  Volcanic Drake      Costs (1) less for each minion that died this turn
    //   DAL_726  Scargil             Your Murlocs cost (1)
    //   EX1_620  Molten Giant        Costs (1) less for each damage your hero has taken
    //   GIL_203  Rebuke              Enemy spells cost (5) more next turn
    //   GIL_518  Wing Blast          Costs (1) while you have a damaged enemy minion
    //   GVG_003  Unstable Portal     Random minion costs (3) less
    //   GVG_006  Mechwarper          Your Mechs cost (1) less
    //   GVG_121  Clockwork Giant     Costs (1) more for each card in your opponent's hand
    //   KAR_711  Arcane Giant        Costs (1) less for each spell you've cast this game
    //   OG_028   Thing from Below    Costs (1) less for each Totem you've summoned this game
    //   OG_322   Blackwater Pirate   Your weapons cost (2) less
    //   TRL_313  Scorch              Costs (1) if you played an Elemental last turn
    //   TRL_515  Rabble Bouncer      Costs (1) less for each enemy minion
    //   UNG_034  Radiant Elemental   Your spells cost (1) less
    //   UNG_085  Emerald Hive Queen  Your minions cost (2) more
    //
    //
    public sealed class CostTest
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

        private static IPlayable InHand(Game game, string id, int printedCost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(printedCost, card.Cost);
            IPlayable p = Generic.DrawCard(game.CurrentPlayer, card);
            Assert.NotNull(p);
            game.AuraUpdate();
            return p;
        }

        private static Minion PlayMinion(Game game, string id, int printedCost)
        {
            IPlayable p = InHand(game, id, printedCost);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.Minion(game.Player1, p)), $"minion {id} should be playable");
            return (Minion)p;
        }

        private static Minion PlayMinionAsCurrent(Game game, string id, int printedCost)
        {
            IPlayable p = InHand(game, id, printedCost);
            game.CurrentPlayer.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.Minion(game.CurrentPlayer, p)), $"minion {id} should be playable");
            return (Minion)p;
        }

        private static Minion PutEnemyOnBoard(Game game, string id)
        {
            Minion m = (Minion)Entity.FromCard(game.Player2, Cards.FromId(id), zone: game.Player2.BoardZone);
            Assert.NotNull(m);
            return m;
        }

        // AT_120 Frost Giant: hero power uses reduce cost; two separate turns.
        [Fact]
        public void AT_120_Cost_Reduces_Per_Hero_Power_Use()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.WARRIOR);
            IPlayable giant = InHand(game, "AT_120", 10);
            Assert.Equal(10, giant.Cost);
            Assert.True(game.Process(game.CurrentPlayer.Options()
                .Single(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER)));
            game.AuraUpdate();
            Assert.Equal(9, giant.Cost);
            EndTurn(game);
            EndTurn(game);
            Assert.True(game.Process(game.CurrentPlayer.Options()
                .Single(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER)));
            game.AuraUpdate();
            Assert.Equal(8, giant.Cost);
        }

        // BRM_025 Volcanic Drake: costs less for each minion that died this turn.
        [Fact]
        public void BRM_025_Cost_Reduces_Per_Death_This_Turn()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable drake = InHand(game, "BRM_025", 6);
            Assert.Equal(6, drake.Cost);
            Minion enemy = PutEnemyOnBoard(game, "CS2_120"); // River Crocolisk 2/3
            enemy.Damage = enemy.Health;
            game.DeathProcessingAndAuraUpdate();
            game.AuraUpdate();
            Assert.Equal(5, drake.Cost);
        }

        // DAL_726 Scargil: your Murlocs cost (1).
        [Fact]
        public void DAL_726_Murlocs_Cost_One()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.SHAMAN);
            PlayMinion(game, "DAL_726", 5); // 251952 cost 5 (build 38377: 4)
            IPlayable raider = InHand(game, "CS2_168", 1); // Murloc Raider
            Assert.Equal(1, raider.Cost);
            IPlayable hunter = InHand(game, "UNG_073", 2); // Rockpool Hunter (murloc)
            Assert.Equal(1, hunter.Cost);
            IPlayable croc = InHand(game, "CS2_120", 2); // River Crocolisk (beast)
            Assert.Equal(2, croc.Cost);
        }

        // EX1_620 Molten Giant: costs less for each damage the hero has taken.
        [Fact]
        public void EX1_620_Cost_Reduces_For_Hero_Damage()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable giant = InHand(game, "EX1_620", 20); // Molten Giant (runtime cost 20)
            Assert.Equal(20, giant.Cost);
            game.Player1.Hero.Damage = 10;
            game.AuraUpdate();
            Assert.Equal(10, giant.Cost);
            game.Player1.Hero.Damage = 15;
            game.AuraUpdate();
            Assert.Equal(5, giant.Cost);
        }

        // GIL_203 Rebuke: enemy spells cost (5) more next turn; expires after.
        [Fact]
        public void GIL_203_Enemy_Spells_Cost_More_Next_Turn()
        {
            Game game = CreateGame(CardClass.PALADIN, CardClass.WARRIOR);
            IPlayable rebuke = InHand(game, "GIL_203", 2);
            Assert.True(game.Process(PlayCardTask.Spell(game.Player1, rebuke)));
            game.AuraUpdate();
            // Rebuke readies on the OPPONENT's next turn:
            EndTurn(game);
            game.AuraUpdate();
            IPlayable mortal = InHand(game, "EX1_408", 4); // Mortal Strike (warrior spell)
            Assert.Equal(9, mortal.Cost); // 4 + 5
            // expires when the opponent turn ends:
            EndTurn(game);
            game.AuraUpdate();
            IPlayable mortal2 = InHand(game, "EX1_408", 4);
            Assert.Equal(4, mortal2.Cost);
        }

        // GIL_518 Wing Blast: "If a minion died this turn, this costs (1)."
        [Fact]
        public void GIL_518_Cost_One_After_Death_This_Turn()
        {
            Game game = CreateGame(CardClass.HUNTER, CardClass.PRIEST);
            IPlayable wing = InHand(game, "GIL_518", 4);
            Assert.Equal(4, wing.Cost);
            Minion enemy = PutEnemyOnBoard(game, "CS2_120");
            enemy.Damage = 1;
            game.AuraUpdate();
            Assert.Equal(4, wing.Cost); // damaged alone is not enough
            enemy.ToBeDestroyed = true;
            game.DeathProcessingAndAuraUpdate();
            Assert.Equal(1, wing.Cost); // a minion died this turn => costs (1)
        }

        // GVG_003 Unstable Portal: random minion costs (3) less (invariant check).
        [Fact]
        public void GVG_003_Portal_Minion_Costs_Three_Less()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            game.SetRandomSeed(251952);
            // Play enough portals to observe a >=3 cost minion at least once.
            System.Collections.Generic.HashSet<Card> portalResults = new System.Collections.Generic.HashSet<Card>();
            for (int i = 0; i < 6; i++)
            {
                IPlayable portal = InHand(game, "GVG_003", 2);
                game.Player1.UsedMana = 0;
                Assert.True(game.Process(PlayCardTask.Spell(game.Player1, portal)), "portal playable");
                game.AuraUpdate();
                IPlayable added = game.Player1.HandZone[game.Player1.HandZone.Count - 1];
                Assert.Equal(CardType.MINION, added.Card.Type);
                Assert.Equal(System.Math.Max(0, added.Card.Cost - 3), added.Cost);
                portalResults.Add(added.Card);
            }
            Assert.True(portalResults.Count >= 3, "portal produced random minions");
        }

        // GVG_006 Mechwarper: your Mechs cost (1) less.
        [Fact]
        public void GVG_006_Mechs_Cost_Less()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.WARRIOR);
            PlayMinion(game, "GVG_006", 4); // 251952 4-cost 4/4 (build 38377: 2-cost 2/3)
            IPlayable golem = InHand(game, "EX1_556", 3); // Harvest Golem (mech)
            Assert.Equal(2, golem.Cost);
            IPlayable croc = InHand(game, "CS2_120", 2); // non-mech
            Assert.Equal(2, croc.Cost);
        }

        // GVG_121 Clockwork Giant: costs (1) more for each card in opponent hand.
        [Fact]
        public void GVG_121_Cost_More_For_Opponent_Hand()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable giant = InHand(game, "GVG_121", 12);
            Assert.Equal(12 - game.Player2.HandZone.Count, giant.Cost);
        }

        // KAR_711 Arcane Giant: costs less for each spell cast.
        [Fact]
        public void KAR_711_Cost_Reduces_Per_Spell_Cast()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            IPlayable giant = InHand(game, "KAR_711", 12);
            Assert.Equal(12, giant.Cost);
            IPlayable frostbolt = InHand(game, "CS2_024", 2); // Frostbolt (castable, target = hero)
            game.Player1.UsedMana = 0;
            PlayerTask task = game.CurrentPlayer.Options()
                .FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, frostbolt));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            game.AuraUpdate();
            Assert.Equal(11, giant.Cost);
        }

        // OG_028 Thing from Below: costs less for each totem summoned.
        [Fact]
        public void OG_028_Cost_Reduces_Per_Totem()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.SHAMAN);
            IPlayable thing = InHand(game, "OG_028", 6);
            Assert.Equal(6, thing.Cost);
            Assert.True(game.Process(game.CurrentPlayer.Options()
                .Single(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER)));
            game.AuraUpdate();
            Assert.Equal(5, thing.Cost);
            EndTurn(game);
            EndTurn(game);
            Assert.True(game.Process(game.CurrentPlayer.Options()
                .Single(o => o.PlayerTaskType == PlayerTaskType.HERO_POWER)));
            game.AuraUpdate();
            Assert.Equal(4, thing.Cost);
        }

        // OG_322 Blackwater Pirate: your weapons cost (2) less.
        [Fact]
        public void OG_322_Weapons_Cost_Less()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.WARRIOR);
            PlayMinion(game, "OG_322", 4);
            IPlayable axe = InHand(game, "CS2_106", 2); // Fiery War Axe, 251952 cost 2 (build 38377: 3)
            Assert.Equal(0, axe.Cost);
            IPlayable upgrade = InHand(game, "EX1_409", 1); // Upgrade! (spell)
            Assert.Equal(1, upgrade.Cost);
        }

        // TRL_313 Scorch: costs (1) if you played an Elemental last turn.
        [Fact]
        public void TRL_313_Costs_One_After_Elemental()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            // Play Fire Fly (elemental) this turn, keep Scorch in hand before
            // the next TURN_START so the adaptive aura sees ElementalPlayedLastTurn.
            IPlayable firefly = InHand(game, "UNG_809", 1);
            game.Player1.UsedMana = 0;
            Assert.True(game.Process(PlayCardTask.Minion(game.Player1, firefly)));
            IPlayable scorch = InHand(game, "TRL_313", 4);
            Assert.Equal(4, scorch.Cost); // not applied yet
            EndTurn(game);
            EndTurn(game); // back on our turn: TURN_START fires, aura applies
            game.AuraUpdate();
            Assert.Equal(1, scorch.Cost);
        }

        // TRL_313 control: no elemental -> printed cost.
        [Fact]
        public void TRL_313_No_Elemental_Keeps_Four()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.PRIEST);
            IPlayable scorch = InHand(game, "TRL_313", 4);
            EndTurn(game);
            EndTurn(game);
            game.AuraUpdate();
            Assert.Equal(4, scorch.Cost);
        }

        // TRL_515 Rabble Bouncer: costs (1) less for each enemy minion.
        [Fact]
        public void TRL_515_Cost_Reduces_Per_Enemy_Minion()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable bouncer = InHand(game, "TRL_515", 7);
            Assert.Equal(7, bouncer.Cost);
            PutEnemyOnBoard(game, "CS2_120");
            PutEnemyOnBoard(game, "CS2_120");
            game.AuraUpdate();
            Assert.Equal(5, bouncer.Cost);
        }

        // UNG_034 Radiant Elemental: your spells cost (1) less, with a minimum of 1.
        [Fact]
        public void UNG_034_Spells_Cost_Less()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            PlayMinion(game, "UNG_034", 2);
            IPlayable frostbolt = InHand(game, "CS2_024", 2);
            Assert.Equal(1, frostbolt.Cost);
            IPlayable shield = InHand(game, "CS2_004", 1); // Power Word: Shield
            Assert.Equal(1, shield.Cost);
            IPlayable minion = InHand(game, "CS2_120", 2);
            Assert.Equal(2, minion.Cost); // minions unaffected
        }

        // UNG_085 Emerald Hive Queen: your minions cost (2) more.
        [Fact]
        public void UNG_085_Minions_Cost_More()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            PlayMinion(game, "UNG_085", 1);
            IPlayable croc = InHand(game, "CS2_120", 2);
            Assert.Equal(4, croc.Cost); // 2 + 2
            IPlayable spell = InHand(game, "CS2_004", 1);
            Assert.Equal(1, spell.Cost); // spells unaffected
        }
    }
}
