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
    // Tests for the DEATHRATTLE family —
    // summon of minions/tokens after death, including random and conditional
    // pools, "resummon" and giving a Deathrattle to another minion
    // (29 roots with defined effects).
    //
    // The base loader supplies these Deathrattles or the enchantments that grant them.
    //
    // Death is produced through the public damage path (TakeDamage -> lethal)
    // followed by DeathProcessingAndAuraUpdate, which runs GraveYard and the
    // queued deathrattle tasks.
    public sealed class MechanicalWhelpTest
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
            game.Player1.BaseMana = 14;
            game.Player2.BaseMana = 14;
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
            Minion m = game.CurrentPlayer.BoardZone.GetAll().Last(x => x.Card.Id == id);
            Assert.Equal(atk, m.AttackDamage);
            Assert.Equal(health, m.Health);
            return m;
        }

        private static void Kill(Game game, Minion m)
        {
            // public lethal damage path: TakeDamage -> DeathProcessingAndAuraUpdate
            IPlayable source = Entity.FromCard(game.Player2, Cards.FromId("CS2_120")); // River Crocolisk
            m.TakeDamage(source, 999);
            game.DeathProcessingAndAuraUpdate();
            Assert.False(game.CurrentPlayer.BoardZone.GetAll().Contains(m),
                $"{m.Card.Id} must be dead");
        }

        private static void RemoveHandMinions(Game game)
        {
            foreach (IPlayable p in game.CurrentPlayer.HandZone.GetAll().Where(p => p is Minion).ToList())
                game.CurrentPlayer.HandZone.Remove(p);
        }

        private static void KillEnemyMinion(Game game, Minion m)
        {
            IPlayable source = Entity.FromCard(game.Player1, Cards.FromId("CS2_120"));
            m.TakeDamage(source, 999);
            game.DeathProcessingAndAuraUpdate();
        }

        // ---------------- simple fixed tokens ----------------

        // BOT_066 Mechanical Whelp: Deathrattle: Summon a 7/7 Mechanical Dragon.
        [Fact]
        public void BOT_066_Mechanical_Whelp_Summons_77_Dragon()
        {
            Game game = CreateGame();
            Minion whelp = PlayMinion(game, "BOT_066", 6, 2, 2);
            Kill(game, whelp);
            Minion dragon = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_066t");
            Assert.Equal(7, dragon.AttackDamage);
            Assert.Equal(7, dragon.Health);
        }

        // BOT_445 Mecharoo: Deathrattle: Summon a 1/1 Jo-E Bot.
        [Fact]
        public void BOT_445_Mecharoo_Summons_JoE_Bot()
        {
            Game game = CreateGame();
            Minion mecharoo = PlayMinion(game, "BOT_445", 1, 1, 1);
            Kill(game, mecharoo);
            Minion bot = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_445t");
            Assert.Equal(1, bot.AttackDamage);
            Assert.Equal(1, bot.Health);
        }

        // BOT_312 Replicating Menace: Magnetic. Deathrattle: Summon three 1/1 Microbots.
        [Fact]
        public void BOT_312_Replicating_Menace_Summons_3_Microbots()
        {
            Game game = CreateGame();
            // 251952: BOT_312 is a 4-mana 3/2 Magnetic minion (build 38377: 3/1)
            Minion menace = PlayMinion(game, "BOT_312", 4, 3, 2);
            Kill(game, menace);
            Assert.Equal(3, game.CurrentPlayer.BoardZone.GetAll().Count(x => x.Card.Id == "BOT_312t"));
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(x => x.Card.Id == "BOT_312t"),
                m => { Assert.Equal(1, m.AttackDamage); Assert.Equal(1, m.Health); });
        }

        // BOT_700 SN1P-SN4P: Magnetic, Echo. Deathrattle: Summon two 1/1 Microbots.
        [Fact]
        public void BOT_700_SN1P_SN4P_Summons_2_Microbots()
        {
            Game game = CreateGame();
            Minion snip = PlayMinion(game, "BOT_700", 3, 2, 3);
            Kill(game, snip);
            Assert.Equal(2, game.CurrentPlayer.BoardZone.GetAll().Count(x => x.Card.Id == "BOT_312t"));
        }

        // FP1_002 Haunted Creeper: Deathrattle: Summon two 1/1 Spectral Spiders.
        [Fact]
        public void FP1_002_Haunted_Creeper_Summons_2_Spiders()
        {
            Game game = CreateGame();
            Minion creeper = PlayMinion(game, "FP1_002", 2, 1, 2);
            Kill(game, creeper);
            Assert.Equal(2, game.CurrentPlayer.BoardZone.GetAll().Count(x => x.Card.Id == "FP1_002t"));
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(x => x.Card.Id == "FP1_002t"),
                m => { Assert.Equal(1, m.AttackDamage); Assert.Equal(1, m.Health); });
        }

        // FP1_007 Nerubian Egg: Deathrattle: Summon a 4/4 Nerubian.
        [Fact]
        public void FP1_007_Nerubian_Egg_Summons_44_Nerubian()
        {
            Game game = CreateGame();
            Minion egg = PlayMinion(game, "FP1_007", 2, 0, 2);
            Kill(game, egg);
            Minion nerubian = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "FP1_007t");
            Assert.Equal(4, nerubian.AttackDamage);
            Assert.Equal(4, nerubian.Health);
        }

        // UNG_083 Devilsaur Egg: Deathrattle: Summon a 5/5 Devilsaur.
        [Fact]
        public void UNG_083_Devilsaur_Egg_Summons_Devilsaur()
        {
            Game game = CreateGame();
            Minion egg = PlayMinion(game, "UNG_083", 3, 0, 3);
            Kill(game, egg);
            Minion devilsaur = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "UNG_083t1");
            Assert.Equal(5, devilsaur.AttackDamage);
            Assert.Equal(5, devilsaur.Health);
        }

        // OG_249 Infested Tauren: Taunt. Deathrattle: Summon a 2/2 Slime.
        [Fact]
        public void OG_249_Infested_Tauren_Summons_Slime()
        {
            Game game = CreateGame();
            Minion tauren = PlayMinion(game, "OG_249", 4, 2, 3);
            Kill(game, tauren);
            Minion slime = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "OG_249a");
            Assert.Equal(2, slime.AttackDamage);
            Assert.Equal(2, slime.Health);
        }

        // DAL_743 Hench-Clan Hogsteed: Rush. Deathrattle: Summon a 1/1 Murloc.
        [Fact]
        public void DAL_743_Hogsteed_Summons_Murloc()
        {
            Game game = CreateGame();
            Minion hogsteed = PlayMinion(game, "DAL_743", 2, 2, 1);
            Kill(game, hogsteed);
            Minion murloc = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "DAL_743t");
            Assert.Equal(1, murloc.AttackDamage);
            Assert.Equal(1, murloc.Health);
            Assert.True(murloc.Card.IsRace(Race.MURLOC));
        }

        // TRL_531 Rumbletusk Shaker: Deathrattle: Summon a 3/2 Rumbletusk Breaker.
        [Fact]
        public void TRL_531_Rumbletusk_Shaker_Summons_Breaker()
        {
            Game game = CreateGame();
            Minion shaker = PlayMinion(game, "TRL_531", 4, 3, 2);
            Kill(game, shaker);
            Minion breaker = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "TRL_531t");
            Assert.Equal(3, breaker.AttackDamage);
            Assert.Equal(2, breaker.Health);
        }

        // DAL_566 Eccentric Scribe: Deathrattle: Summon four 1/1 Vengeful Scrolls.
        [Fact]
        public void DAL_566_Eccentric_Scribe_Summons_4_Scrolls()
        {
            Game game = CreateGame();
            Minion scribe = PlayMinion(game, "DAL_566", 6, 6, 4);
            Kill(game, scribe);
            Assert.Equal(4, game.CurrentPlayer.BoardZone.GetAll().Count(x => x.Card.Id == "DAL_566t"));
        }

        // LOOT_153 Violet Wurm: Deathrattle: Summon seven 1/1 Grubs.
        [Fact]
        public void LOOT_153_Violet_Wurm_Summons_7_Grubs()
        {
            Game game = CreateGame();
            Minion wurm = PlayMinion(game, "LOOT_153", 8, 7, 7);
            Kill(game, wurm);
            Assert.Equal(7, game.CurrentPlayer.BoardZone.GetAll().Count(x => x.Card.Id == "LOOT_153t1"));
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(x => x.Card.Id == "LOOT_153t1"),
                m => { Assert.Equal(1, m.AttackDamage); Assert.Equal(1, m.Health); });
        }

        // SCH_615 Totem Goliath: Deathrattle: Summon all four basic Totems.
        [Fact]
        public void SCH_615_Totem_Goliath_Summons_4_Totems()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion goliath = PlayMinion(game, "SCH_615", 5, 5, 5);
            Kill(game, goliath);
            string[] totems = { "CS2_050", "CS2_051", "CS2_052", "NEW1_009" };
            var board = game.CurrentPlayer.BoardZone.GetAll().Select(x => x.Card.Id).ToList();
            foreach (string t in totems)
                Assert.Contains(t, board);
            Assert.Equal(4, game.CurrentPlayer.BoardZone.Count);
        }

        // ---------------- conditional summon ----------------

        // DAL_749 Recurring Villain: Deathrattle: If this minion has 4 or more
        // Attack, resummon it.
        [Fact]
        public void DAL_749_Recurring_Villain_Resummons_At_4_Attack()
        {
            Game game = CreateGame();
            Minion villain = PlayMinion(game, "DAL_749", 5, 3, 6);
            // buff attack to 6 with Blessing of Might (+3, Paladin spell)
            IPlayable buff = InHand(game, "CS2_087");
            Assert.True(game.Process(PlayOption(game, buff, villain)));
            Assert.Equal(6, villain.AttackDamage);
            int boardBefore = game.CurrentPlayer.BoardZone.Count;
            Kill(game, villain);
            Assert.Equal(boardBefore, game.CurrentPlayer.BoardZone.Count);
            Minion revived = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "DAL_749");
            Assert.Equal(3, revived.AttackDamage);
            Assert.Equal(6, revived.Health);
        }

        // BOT_258 Zerek, Master Cloner: Deathrattle: If you've cast any spells
        // on this minion, resummon it.
        [Fact]
        public void BOT_258_Zerek_Resummons_After_Spell_Cast()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion zerek = PlayMinion(game, "BOT_258", 6, 5, 5);
            // cast Power Word: Shield (CS2_004, +2 Health) on Zerek
            IPlayable shield = InHand(game, "CS2_004");
            Assert.True(game.Process(PlayOption(game, shield, zerek)));
            Assert.Equal(7, zerek.Health);
            int boardBefore = game.CurrentPlayer.BoardZone.Count;
            Kill(game, zerek);
            Assert.Equal(boardBefore, game.CurrentPlayer.BoardZone.Count);
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_258");
        }

        // ---------------- give Deathrattle to another minion ----------------

        // CS2_038 Ancestral Spirit: Give a minion "Deathrattle: Resummon this minion."
        [Fact]
        public void CS2_038_Ancestral_Spirit_Resummons_Bearer()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion target = PlayMinion(game, "CS2_200", 6, 6, 7); // Boulderfist Ogre
            IPlayable spell = InHand(game, "CS2_038");
            Assert.True(game.Process(PlayOption(game, spell, target)));
            int boardBefore = game.CurrentPlayer.BoardZone.Count;
            Kill(game, target);
            Assert.Equal(boardBefore, game.CurrentPlayer.BoardZone.Count);
            Minion revived = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "CS2_200");
            Assert.Equal(6, revived.AttackDamage);
            Assert.Equal(7, revived.Health);
        }

        // ICC_257 Corpse Raiser: Battlecry: Give a friendly minion "Deathrattle:
        // Resummon this minion."
        [Fact]
        public void ICC_257_Corpse_Raiser_Gives_Resummon_Deathrattle()
        {
            Game game = CreateGame();
            Minion target = PlayMinion(game, "CS2_200", 6, 6, 7);
            int manaBefore = game.CurrentPlayer.RemainingMana;
            IPlayable raiser = InHand(game, "ICC_257");
            Assert.True(game.Process(PlayOption(game, raiser, target)));
            Assert.Equal(manaBefore - 5, game.CurrentPlayer.RemainingMana);
            int boardBefore = game.CurrentPlayer.BoardZone.Count;
            Kill(game, target);
            Assert.Equal(boardBefore, game.CurrentPlayer.BoardZone.Count);
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "CS2_200");
        }

        // RLK_909 Deathweaver Aura: Give a minion "Deathrattle: Summon two 3/2
        // Zombies." Overload: (1)
        [Fact]
        public void RLK_909_Deathweaver_Aura_Summons_2_Zombies()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion target = PlayMinion(game, "CS2_200", 6, 6, 7);
            IPlayable aura = InHand(game, "RLK_909");
            Assert.True(game.Process(PlayOption(game, aura, target)));
            Kill(game, target);
            Assert.Equal(2, game.CurrentPlayer.BoardZone.GetAll().Count(x => x.Card.Id == "RLK_909t"));
            Assert.All(game.CurrentPlayer.BoardZone.GetAll().Where(x => x.Card.Id == "RLK_909t"),
                m => { Assert.Equal(3, m.AttackDamage); Assert.Equal(2, m.Health); });
        }

        // TRL_082 Big Bad Voodoo: Give a friendly minion "Deathrattle: Summon a
        // random minion that costs (1) more."
        [Fact]
        public void TRL_082_Big_Bad_Voodoo_Summons_Cost_Plus_One()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion target = PlayMinion(game, "CS2_200", 6, 6, 7); // cost 6
            IPlayable voodoo = InHand(game, "TRL_082");
            Assert.True(game.Process(PlayOption(game, voodoo, target)));
            Kill(game, target);
            Minion summoned = Assert.Single(game.CurrentPlayer.BoardZone.GetAll());
            Assert.Equal(7, summoned.Card.Cost);
        }

        // ---------------- summon from hand ----------------

        // GIL_805 Coffin Crasher: Deathrattle: Summon a Deathrattle minion from
        // your hand.
        [Fact]
        public void GIL_805_Coffin_Crasher_Summons_Deathrattle_From_Hand()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion crasher = PlayMinion(game, "GIL_805", 6, 6, 5);
            // Fixture the shifted DeckZone.Fill put another Deathrattle
            // minion in the opening hand; keep BOT_445 the only hand minion, as in UNG_086.
            RemoveHandMinions(game);
            IPlayable drMinion = InHand(game, "BOT_445"); // Mecharoo has Deathrattle
            Assert.True(drMinion.Card.Power?.DeathrattleTask != null || drMinion.Card[GameTag.DEATHRATTLE] == 1,
                "BOT_445 must be a Deathrattle minion");
            int handBefore = game.CurrentPlayer.HandZone.Count;
            Kill(game, crasher);
            Assert.Equal(handBefore - 1, game.CurrentPlayer.HandZone.Count);
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_445");
        }

        // UNG_086 Giant Anaconda: Taunt. Deathrattle: Summon a minion from your
        // hand with 5 or more Attack.
        [Fact]
        public void UNG_086_Giant_Anaconda_Summons_5_Attack_From_Hand()
        {
            Game game = CreateGame(CardClass.DRUID);
            Minion anaconda = PlayMinion(game, "UNG_086", 7, 5, 3);
            // Fixture new registrations shift DeckZone.Fill, so the
            // opening hand may already hold another minion the random pick could take.
            // Keep CS2_200 the only hand minion; the assertions are unchanged.
            RemoveHandMinions(game);
            IPlayable bigMinion = InHand(game, "CS2_200"); // 6/7 -> 6 Attack
            Assert.True(bigMinion.Card[GameTag.ATK] >= 5);
            int handBefore = game.CurrentPlayer.HandZone.Count;
            Kill(game, anaconda);
            Assert.Equal(handBefore - 1, game.CurrentPlayer.HandZone.Count);
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "CS2_200");
        }

        // LOOT_412 Kobold Illusionist: Deathrattle: Summon a 1/1 copy of a
        // minion from your hand.
        [Fact]
        public void LOOT_412_Kobold_Illusionist_Summons_11_Copy()
        {
            Game game = CreateGame(CardClass.ROGUE);
            Minion illusionist = PlayMinion(game, "LOOT_412", 5, 3, 3); // 251952 cost 5 (build 38377: 4)
            // Fixture new registrations shift DeckZone.Fill, so the
            // opening hand may already hold another minion the random pick could take.
            // Keep CS2_200 the only hand minion; the assertions are unchanged.
            RemoveHandMinions(game);
            IPlayable handMinion = InHand(game, "CS2_200"); // 6/7
            int handBefore = game.CurrentPlayer.HandZone.Count;
            Kill(game, illusionist);
            Assert.Equal(handBefore, game.CurrentPlayer.HandZone.Count); // original stays
            Minion copy = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "CS2_200");
            Assert.Equal(1, copy.AttackDamage);
            Assert.Equal(1, copy.Health);
        }

        // DAL_376 Oblivitron: Deathrattle: Summon a Mech from your hand and
        // trigger its Deathrattle.
        [Fact]
        public void DAL_376_Oblivitron_Summons_Mech_And_Triggers_Deathrattle()
        {
            Game game = CreateGame(CardClass.HUNTER);
            // the predictable fill puts whatever sits at the table indices into the hand; only the Whelp may be a Mech here.
            while (game.CurrentPlayer.HandZone.Count > 0)
                game.CurrentPlayer.HandZone.Remove(game.CurrentPlayer.HandZone[0]);
            Minion oblivitron = PlayMinion(game, "DAL_376", 6, 3, 4);
            IPlayable mech = InHand(game, "BOT_066"); // Mechanical Whelp: Mech + Deathrattle 7/7
            Assert.True(mech.Card.IsRace(Race.MECHANICAL));
            int handBefore = game.CurrentPlayer.HandZone.Count;
            Kill(game, oblivitron);
            Assert.Equal(handBefore - 1, game.CurrentPlayer.HandZone.Count);
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_066");
            // its Deathrattle triggered too: 7/7 Mechanical Dragon also on board
            Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "BOT_066t");
        }

        // ---------------- random pools ----------------

        // GVG_096 Piloted Shredder: Deathrattle: Summon a random 2-Cost minion.
        [Fact]
        public void GVG_096_Piloted_Shredder_Summons_2Cost()
        {
            Game game = CreateGame();
            Minion shredder = PlayMinion(game, "GVG_096", 4, 4, 3);
            Kill(game, shredder);
            Minion summoned = Assert.Single(game.CurrentPlayer.BoardZone.GetAll());
            Assert.Equal(2, summoned.Card.Cost);
            Assert.Equal(CardType.MINION, summoned.Card.Type);
        }

        // GVG_105 Piloted Sky Golem: Deathrattle: Summon a random 4-Cost minion.
        [Fact]
        public void GVG_105_Piloted_Sky_Golem_Summons_4Cost()
        {
            Game game = CreateGame();
            Minion golem = PlayMinion(game, "GVG_105", 6, 6, 4);
            Kill(game, golem);
            Minion summoned = Assert.Single(game.CurrentPlayer.BoardZone.GetAll());
            Assert.Equal(4, summoned.Card.Cost);
            Assert.Equal(CardType.MINION, summoned.Card.Type);
        }

        // ---------------- conditional opponent-turn summon ----------------

        // ICC_034 Arrogant Crusader: Deathrattle: If it's your opponent's turn,
        // summon a 2/2 Ghoul.
        [Fact]
        public void ICC_034_Arrogant_Crusader_Summons_On_Opponent_Turn()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Minion crusader = PlayMinion(game, "ICC_034", 4, 5, 2);
            // move to opponent turn; opponent hero power / no action ends turn back.
            EndTurn(game);
            // on OPPONENT turn, kill crusader with enemy damage source
            KillEnemyMinion(game, crusader);
            // Ghoul is summoned to the controller of the dead minion (Player1),
            // because "If it's your opponent's turn" refers to MY opponent.
            Minion ghoul = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "ICC_900t");
            Assert.Equal(2, ghoul.AttackDamage);
            Assert.Equal(2, ghoul.Health);
        }

        // ICC_067 Vryghoul: Deathrattle: If it's your opponent's turn, summon a
        // 2/2 Ghoul.
        [Fact]
        public void ICC_067_Vryghoul_Summons_On_Opponent_Turn()
        {
            Game game = CreateGame();
            Minion vryghoul = PlayMinion(game, "ICC_067", 3, 3, 1);
            EndTurn(game);
            KillEnemyMinion(game, vryghoul);
            // Ghoul goes to the controller of the dead minion (Player1).
            Minion ghoul = Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "ICC_900t");
            Assert.Equal(2, ghoul.AttackDamage);
            Assert.Equal(2, ghoul.Health);
        }

        // ICC_025 Rattling Rascal: Battlecry: Summon a 5/5 Skeleton. Deathrattle:
        // Summon one for your opponent.
        [Fact]
        public void ICC_025_Rattling_Rascal_Deathrattle_Summons_For_Opponent()
        {
            Game game = CreateGame();
            Minion rascal = PlayMinion(game, "ICC_025", 4, 2, 2);
            // Battlecry: own 5/5 Skeleton
            Minion skeleton = Assert.Single(game.CurrentPlayer.BoardZone.GetAll(), x => x.Card.Id == "ICC_025t");
            Assert.Equal(5, skeleton.AttackDamage);
            Assert.Equal(5, skeleton.Health);
            Kill(game, rascal);
            // opponent gets a 5/5 Skeleton
            Minion opSkeleton = Assert.Single(game.Player2.BoardZone.GetAll(), x => x.Card.Id == "ICC_025t");
            Assert.Equal(5, opSkeleton.AttackDamage);
            Assert.Equal(5, opSkeleton.Health);
        }

        // ---------------- resummon-self at end of turn ----------------

        // AT_019 Dreadsteed: Deathrattle: At the end of the turn, summon a
        // Dreadsteed.
        [Fact]
        public void AT_019_Dreadsteed_EndOfTurn_Summons()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            Minion steed = PlayMinion(game, "AT_019", 4, 1, 1);
            Kill(game, steed);
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "AT_019");
            EndTurn(game);
            // after Player1's turn ended, the Dreadsteed is summoned to Player1
            Assert.Single(game.Player1.BoardZone.GetAll(), x => x.Card.Id == "AT_019");
        }
    }
}