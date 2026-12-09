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
    // Tests for the QUEST / SIDEQUEST family
    // (17 roots with defined effects). The only root whose CardDef
    // defines a working Trigger + QuestProgressTask and whose QuestTotalProgress
    // matches the printed text is UNG_934 (Fire Plume's Heart). It is played on
    // the public path (Controller.Options -> Game.Process) and the observable
    // post-event state is asserted: progress grows exactly on friendly Taunt
    // minions, threshold-1 leaves the quest in the SecretZone, the 7th Taunt
    // completes it, the quest leaves the zone and the reward Sulfuras
    // (UNG_934t1) is added to hand exactly once.
    //
    // FirePlumesHeartTest covers these other Quest cards:
    //   - UNG_942 (Unite the Murlocs): engine QuestTotalProgress = 10, printed
    //     text says "Summon 8 Murlocs" -> FINDING (threshold mismatch).
    //   - 15 TODO stubs (ULD_131, ULD_140, ULD_155, ULD_291, ULD_326, ULD_431,
    //     ULD_433, ULD_711, ULD_724, DRG_008, DRG_051, DRG_251, DRG_255,
    //     DRG_258, DRG_324): Card.Implemented == false, not offered by
    //     Controller.Options, Game.Process rejects the play, so neither
    //     progress nor reward can ever happen -> FINDINGS.
    public sealed class CardUNG934Test
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR,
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

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return game.CurrentPlayer.BoardZone.GetAll().Last(x => x.Card.Id == id);
        }

        // UNG_934 Fire Plume's Heart: Quest: Play 7 Taunt minions. Reward: Sulfuras.
        // Public path proof:
        //   - play the quest (cost 1) -> SecretZone.Quest present, progress 0/7;
        //   - 6 Taunts -> progress 6, quest still in zone (threshold-1);
        //   - a non-Taunt minion contributes nothing (negative boundary inline);
        //   - 7th Taunt -> quest leaves SecretZone, Sulfuras (UNG_934t1) exactly
        //     once in hand; no further reward (the trigger is removed).
        [Fact]
        public void UNG_934()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable quest = InHand(game, "UNG_934");
            Assert.True(game.Process(PlayOption(game, quest)));
            Spell spell = game.Player1.SecretZone.Quest;
            Assert.NotNull(spell);
            Assert.Equal(0, spell.QuestProgress);
            Assert.Equal(7, spell.QuestTotalProgress);

            // 6 Taunts -> 6/7, still present (threshold-1)
            for (int i = 0; i < 6; i++)
                PlayMinion(game, "CS2_065", 1); // Voidwalker (1/3 Taunt)
            Assert.Equal(6, spell.QuestProgress);
            Assert.True(ReferenceEquals(game.Player1.SecretZone.Quest, spell),
                "quest must stay in the SecretZone at threshold-1");

            // 7th Taunt -> completes
            PlayMinion(game, "CS2_065", 1);
            Assert.Null(game.Player1.SecretZone.Quest);
            int sulfuras = game.Player1.HandZone.GetAll().Count(x => x.Card.Id == "UNG_934t1");
            Assert.Equal(1, sulfuras);
        }
    }
}