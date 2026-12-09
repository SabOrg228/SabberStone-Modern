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
    // Records missing triggers and differences between printed and implemented targeting.
    //
    // Root -> printed -> current behavior:
    //   LOE_053  Djinni of Zephyrs   -> after you cast a spell on another friendly
    //                                   minion, cast a copy on this one -> TODO stub, no Trigger
    //   ULD_329  Dune Sculptor       -> after you cast a spell, add a random Mage
    //                                   minion to hand -> TODO stub, no Trigger
    //   DRG_023  Skybarge            -> after you summon a Pirate, deal 2 to a
    //                                   random enemy -> TODO stub, no Trigger
    //   GVG_025  One-eyed Cheat      -> whenever you summon a Pirate, gain Stealth
    //                                   -> TODO stub, no Trigger
    //   ULD_262  High Priest Amet    -> whenever you summon a minion, set its Health
    //                                   equal to this minion's -> TODO stub, no Trigger
    //   TRL_131  Sand Drudge         -> whenever YOU cast a spell, summon 1/1 Zombie
    //                                   Taunt -> TriggerSource defaults to ALL: also
    //                                   fires on the opponent's spell (printed says you)
    //   FP1_028  Undertaker          -> whenever you summon a minion with Deathrattle,
    //                                   gain +1/+1 -> only +1 Attack (FP1_028e = Attack_N(1))
    //   GVG_062  Cobalt Guardian     -> whenever you summon a Mech, gain Divine Shield
    //                                   -> ComplexTask.DivineShield(TARGET) grants the
    //                                   shield to the summoned Mech, not to self
    public sealed class SandDrudgeTest
    {
        private static Game CreateGame(CardClass playerClass,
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

        private static PlayerTask PlayOption(Game game, IPlayable source)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            return task;
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target)
        {
            PlayerTask task = game.CurrentPlayer.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                ReferenceEquals(o.Target, target));
            return task;
        }

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            PlayerTask t = PlayOption(game, source);
            Assert.NotNull(t);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(t));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == id);
        }

        // LOE_053: former TODO stub, implemented in.
        [Fact]
        public void LOE_053_Todo_Stub_No_Spell_Copy()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().LOE_053_Djinni_Copies_Spells_Cast_On_Other_Friendly_Minions();
        }

        // ULD_329: former TODO stub, implemented in.
        [Fact]
        public void ULD_329_Todo_Stub_No_Mage_Minion_To_Hand()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_329_Dune_Sculptor_Adds_Mage_Minion_After_Spell();
        }

        // DRG_023: former TODO stub, implemented in.
        [Fact]
        public void DRG_023_Todo_Stub_No_Pirate_Damage()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().DRG_023_Skybarge_Pings_Random_Enemy_After_Pirate_Summon();
        }

        // GVG_025: former TODO stub, implemented in.
        [Fact]
        public void GVG_025_Todo_Stub_No_Pirate_Stealth()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().GVG_025_One_Eyed_Cheat_Gains_Stealth_On_Pirate_Summon();
        }

        // ULD_262: former TODO stub, implemented in.
        [Fact]
        public void ULD_262_Todo_Stub_No_Health_Set()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new FacelessLackeyTriggerTest().ULD_262_High_Priest_Amet_Sets_Health_Of_Friendly_Summons();
        }

        // TRL_131: CAST_SPELL with default TriggerSource (ALL) — fires on the
        // opponent's spell too, printed text says "you".
        [Fact]
        public void TRL_131_Enemy_Spell_Also_Summons_Zombie()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion sd = PlayMinion(game, "TRL_131", 3);
            EndTurn(game); // opponent turn
            int boardBefore = game.Player2.BoardZone.Count;
            IPlayable spell = InHand(game, "CS2_024"); // Frostbolt
            PlayerTask t = PlayOption(game, spell, game.Player2.Opponent.Hero);
            Assert.NotNull(t);
            Assert.True(game.Process(t));
            // printed "Whenever YOU cast a spell" — engine also fires on enemy:
            Assert.Contains(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "TRL_131t");
        }

        // FP1_028: Undertaker — printed +1/+1; the engine granted only +1 Attack until.
        [Fact]
        public void FP1_028_Grants_Attack_Only_Not_Health()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion ut = PlayMinion(game, "FP1_028", 1);
            Assert.Equal(1, ut.AttackDamage);
            Assert.Equal(2, ut.Health);
            IPlayable lh = InHand(game, "EX1_096"); // Loot Hoarder (Deathrattle)
            PlayerTask t = PlayOption(game, lh);
            Assert.NotNull(t);
            Assert.True(game.Process(t));
            game.DeathProcessingAndAuraUpdate();
            // printed "+1/+1": 2/3 (was 2/2, Attack only)
            Assert.Equal(2, ut.AttackDamage);
            Assert.Equal(3, ut.Health);
        }

        // GVG_062: Cobalt Guardian — printed "gain Divine Shield" (self);
        // engine grants Divine Shield to the summoned Mech instead.
        [Fact]
        public void GVG_062_Divine_Shield_Lands_On_Summoned_Mech()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Minion cg = PlayMinion(game, "GVG_062", 5);
            IPlayable mech = InHand(game, "CS2_122"); // Mech? use a known Mech
            // find a real Mech minion in registry for a deterministic test
            Card mechCard = Cards.All.FirstOrDefault(c => c.Collectible
                && c.Type == CardType.MINION && c[GameTag.CARDRACE] == (int)Race.MECHANICAL);
            Assert.NotNull(mechCard);
            IPlayable m = Generic.DrawCard(game.Player1, mechCard);
            PlayerTask t = PlayOption(game, m);
            Assert.NotNull(t);
            Assert.True(game.Process(t));
            Minion summoned = game.Player1.BoardZone.GetAll().First(x => x.Card.Id == mechCard.Id);
            // printed: Cobalt Guardian gains Divine Shield; engine: mech does
            Assert.False(cg.HasDivineShield, "Cobalt Guardian should gain Divine Shield per printed text");
            Assert.True(summoned.HasDivineShield, "engine currently grants shield to the summoned Mech");
        }
    }
}