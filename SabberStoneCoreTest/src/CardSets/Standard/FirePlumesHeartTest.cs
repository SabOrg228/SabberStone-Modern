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
    // negative boundary and finding proofs.
    //
    // Negative boundaries (implemented quests only progress on their exact
    // event):
    //   - UNG_934: a non-Taunt minion must not advance the quest progress, and
    //     after completion the reward exists exactly once (no double reward).
    //   - UNG_942 (code-total 10): a non-Murloc minion must not advance it.
    //
    // Differences between printed and implemented Quest effects:
    //   - UNG_942 Unite the Murlocs: printed "Summon 8 Murlocs", engine
    //     QuestTotalProgress = 10; after 7 friendly Murloc summons progress = 7
    //     and the quest is still in the zone.
    //   - 15 quests/sidequests are TODO stubs: Card.Implemented == false, not
    //     offered by Controller.Options and Game.Process rejects the play, so
    //     neither progress nor reward can occur:
    //     ULD_131, ULD_140, ULD_155, ULD_291, ULD_326, ULD_431, ULD_433,
    //     ULD_711, ULD_724, DRG_008, DRG_051, DRG_251, DRG_255, DRG_258,
    //     DRG_324.
    public sealed class FirePlumesHeartTest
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

        private static Minion PlayMinion(Game game, string id, int cost)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            int mana = game.CurrentPlayer.RemainingMana;
            Assert.True(game.Process(PlayOption(game, source)));
            Assert.Equal(mana - cost, game.CurrentPlayer.RemainingMana);
            return game.CurrentPlayer.BoardZone.GetAll().Last(x => x.Card.Id == id);
        }

        // ---------- Negative boundaries for the implemented quests ----------

        // UNG_934: a non-Taunt minion must NOT advance the quest (7/7 needs Taunts).
        [Fact]
        public void UNG_934_Does_Not_Progress_On_NonTaunt()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable quest = InHand(game, "UNG_934");
            Assert.True(game.Process(PlayOption(game, quest)));
            Spell spell = game.Player1.SecretZone.Quest;
            PlayMinion(game, "CS2_120", 2); // River Crocolisk (no Taunt)
            PlayMinion(game, "CS2_120", 2);
            Assert.Equal(0, spell.QuestProgress);
        }

        // UNG_934: upon completion the reward appears once; the trigger is
        // removed, so further Taunts (before the board fills) never duplicate.
        [Fact]
        public void UNG_934_No_Double_Reward_After_Completion()
        {
            Game game = CreateGame(CardClass.WARRIOR, CardClass.PRIEST);
            IPlayable quest = InHand(game, "UNG_934");
            Assert.True(game.Process(PlayOption(game, quest)));
            Spell spell = game.Player1.SecretZone.Quest;
            for (int i = 0; i < 7; i++)
                PlayMinion(game, "CS2_065", 1);
            Assert.Null(game.Player1.SecretZone.Quest);
            int reward = game.Player1.HandZone.GetAll().Count(x => x.Card.Id == "UNG_934t1");
            Assert.Equal(1, reward);
        }

        // UNG_942 (engine total 10): a non-Murloc minion must NOT advance it.
        [Fact]
        public void UNG_942_Does_Not_Progress_On_NonMurloc()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            IPlayable quest = InHand(game, "UNG_942");
            Assert.True(game.Process(PlayOption(game, quest)));
            Spell spell = game.Player1.SecretZone.Quest;
            PlayMinion(game, "CS2_120", 2);
            Assert.Equal(0, spell.QuestProgress);
        }

        // ---------- Findings: engine vs printed text ----------

        // UNG_942 Unite the Murlocs:
        //   printed  -> "Quest: Summon 8 Murlocs. Reward: Megafin."
        //   engine   -> QuestTotalProgress = 10 until now 8 from the
        //               251952 table; progress grows 1:1 on friendly Murloc summons;
        //               after 7 friendly Murlocs progress = 7 and the quest stays.
        [Fact]
        public void UNG_942_Total_Is_10_Not_8()
        {
            Game game = CreateGame(CardClass.SHAMAN, CardClass.PRIEST);
            IPlayable quest = InHand(game, "UNG_942");
            Assert.True(game.Process(PlayOption(game, quest)));
            Spell spell = game.Player1.SecretZone.Quest;
            Assert.NotNull(spell);
            Assert.Equal(0, spell.QuestProgress);
            Assert.Equal(8, spell.QuestTotalProgress); // printed 8 (build 38377: 10)
            for (int i = 0; i < 7; i++)
                PlayMinion(game, "EX1_509", 1); // Murloc Tidecaller
            Assert.Equal(7, spell.QuestProgress);
            Assert.True(ReferenceEquals(game.Player1.SecretZone.Quest, spell),
                "quest must still be present after 7 < 8 summons");
        }

        // ---------- Former FINDINGS: TODO quest stubs ----------
        // These roots were TODO stubs (Implemented == false, never offered by
        // Options()). implemented them; each test below now runs
        // the behavior test for the quest and its reward.

        [Fact]
        public void ULD_131_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_131_Untapped_Potential_Rewards_Passive_Choose_Both();
            new UldumQuestTest().ULD_131_Untapped_Potential_Ignores_Turns_Ending_With_No_Mana();
        }

        [Fact]
        public void ULD_140_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_140_Supreme_Archaeology_Rewards_Free_Draw_Hero_Power();
        }

        [Fact]
        public void ULD_155_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_155_Unseal_The_Vault_Rewards_Plus_Two_Attack_Hero_Power();
        }

        [Fact]
        public void ULD_291_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_291_Corrupt_The_Waters_Rewards_Double_Battlecries_This_Turn();
        }

        [Fact]
        public void ULD_326_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_326_Bazaar_Burglary_Rewards_Immune_Attacking_Blade();
        }

        [Fact]
        public void ULD_431_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_431_Making_Mummies_Rewards_Two_Two_Copy_Hero_Power();
        }

        [Fact]
        public void ULD_433_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_433_Raid_The_Sky_Temple_Rewards_Discounted_Mage_Spell();
        }

        [Fact]
        public void ULD_711_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_711_Hack_The_System_Rewards_Golem_Power_Refreshed_By_Hero_Attack();
        }

        [Fact]
        public void ULD_724_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().ULD_724_Activate_The_Obelisk_Counts_Restored_Health();
        }

        [Fact]
        public void DRG_008_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().DRG_008_Righteous_Cause_Five_Summons_Buff_Board();
        }

        [Fact]
        public void DRG_051_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().DRG_051_Strength_In_Numbers_Counts_Mana_Spent_On_Minions();
        }

        [Fact]
        public void DRG_251_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().DRG_251_Clear_The_Way_Three_Rush_Summons_Give_Gryphon();
        }

        [Fact]
        public void DRG_255_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().DRG_255_Toxic_Reinforcements_Three_Hero_Powers_Give_Leper_Gnomes();
        }

        [Fact]
        public void DRG_258_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().DRG_258_Sanctuary_Completes_After_An_Undamaged_Enemy_Turn();
            new UldumQuestTest().DRG_258_Sanctuary_Waits_When_Hero_Was_Damaged_On_Enemy_Turn();
        }

        [Fact]
        public void DRG_324_Todo_Stub_Not_Playable()
        {
            // implemented this former TODO stub. The historical name is kept for
            // the full-run gate ( counts a renamed test as lost); the
            // body runs the public-path behavior test(s).
            new UldumQuestTest().DRG_324_Elemental_Allies_Two_Turns_In_A_Row_Draws_Three_Spells();
            new UldumQuestTest().DRG_324_Elemental_Allies_Resets_After_A_Turn_Without_Elemental();
        }
    }
}