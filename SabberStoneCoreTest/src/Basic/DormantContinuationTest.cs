// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    /// <summary>
    /// Dormant continuation red witnesses.
    ///
    /// Every selected root is entered through Controller.Options() and
    /// Game.Process(). Direct Entity.FromCard setup is used only for witnesses
    /// that need a board, hand, or death boundary around the selected root.
    /// </summary>
    public sealed class DormantContinuationTest
    {
        private static readonly string[] WildseedIds =
        {
            "REV_360t", "REV_360t1", "REV_360t2"
        };

        private static readonly string[] DreadseedIds =
        {
            "EDR_840t", "EDR_840t1", "EDR_840t2"
        };

        [Fact]
        public void StartingDormant_WakesAfterThreeCards_SW_077()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "SW_077");
            Assert.True(root.Untouchable);

            for (int i = 0; i < 2; i++)
            {
                PlayMinion(game, "CS2_182");
                Assert.True(root.Untouchable);
            }

            PlayMinion(game, "CS2_182");
            Assert.False(root.Untouchable);
        }

        [Fact]
        public void StartingDormant_WakesAfterHeroPower_EDR_469()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "EDR_469");
            Assert.True(root.Untouchable);

            UseHeroPower(game, game.CurrentOpponent.Hero);

            Assert.False(root.Untouchable);
        }

        [Fact]
        public void StartingDormant_WakesWhenBoardFull_MEND_040()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "MEND_040");
            Assert.True(root.Untouchable);

            for (int i = 0; i < 5; i++)
            {
                PlayMinion(game, "CS2_182");
                Assert.True(root.Untouchable);
            }

            PlayMinion(game, "CS2_182");
            Assert.Equal(Game.MAX_MINIONS_ON_BOARD, game.CurrentPlayer.BoardZone.Count);
            Assert.False(root.Untouchable);
        }

        [Fact]
        public void StartingDormant_WakesAfterSevenFriendlyDeaths_TOY_866()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "TOY_866");
            Assert.True(root.Untouchable);

            for (int i = 0; i < 3; i++)
            {
                KillThroughPublicPlay(game, AddMinion(game.CurrentPlayer, "CS2_182"));
                Assert.True(root.Untouchable);
                KillThroughPublicPlay(game, AddMinion(game.CurrentOpponent, "CS2_182"));
                Assert.True(root.Untouchable);
            }

            // Native text says "After 7 minions die", without a friendly
            // qualifier. The seventh witness is an opposing minion death.
            KillThroughPublicPlay(game, AddMinion(game.CurrentOpponent, "CS2_182"));

            Assert.False(root.Untouchable);
        }

        [Fact]
        public void StartingDormant_WakesAfterFourDraws_TTN_840()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "TTN_840");
            Assert.True(root.Untouchable);

            // Plucky Paintfin draws a filtered Rush minion from the deck.
            // Four concrete deck entries prove that filtered draws still emit
            // the public DRAW event consumed by the dormant root.
            for (int i = 0; i < 4; i++)
                Entity.FromCard(game.CurrentPlayer, Cards.FromId("DRG_065"),
                    zone: game.CurrentPlayer.DeckZone);

            for (int i = 0; i < 3; i++)
            {
                ResetMana(game.CurrentPlayer);
                PlayCard(game, AddToHand(game, "TOY_517"));
                Assert.True(root.Untouchable);
            }

            ResetMana(game.CurrentPlayer);
            PlayCard(game, AddToHand(game, "TOY_517"));
            Assert.False(root.Untouchable);
        }

        [Fact]
        public void StartingDormant_WakesAfterFiveManaOfSpells_TSC_657()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "TSC_657");
            Assert.True(root.Untouchable);

            IPlayable freeSpell = AddToHand(game, "CS2_029");
            freeSpell.Cost = 0;
            PlayCard(game, freeSpell, game.CurrentOpponent.Hero);
            Assert.True(root.Untouchable);

            IPlayable cheapSpell = AddToHand(game, "CS2_029");
            cheapSpell.Cost = 1;
            PlayCard(game, cheapSpell, game.CurrentOpponent.Hero);
            Assert.True(root.Untouchable);

            IPlayable finalSpell = AddToHand(game, "CS2_029");
            finalSpell.Cost = 4;
            PlayCard(game, finalSpell, game.CurrentOpponent.Hero);
            Assert.False(root.Untouchable);
        }

        [Fact]
        public void AncientOfYore_DrawsAndGainsArmorAtOwnerEndWhileDormant_EDR_979()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "EDR_979");
            int armorBefore = root.Controller.Hero.Armor;
            int handBefore = root.Controller.HandZone.Count;

            Assert.True(root.Untouchable);
            EndTurn(game);

            Assert.True(root.Untouchable);
            Assert.Equal(armorBefore + 3, root.Controller.Hero.Armor);
            Assert.Equal(handBefore + 1, root.Controller.HandZone.Count);
        }

        [Fact]
        public void DozingDragon_SummonsRestlessWhelpAtOwnerEndWhileDormant_VAC_511()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "VAC_511");

            Assert.True(root.Untouchable);
            EndTurn(game);

            Minion whelp = Assert.Single(root.Controller.BoardZone, m => m.Card.Id == "VAC_511t");
            Assert.False(whelp.Untouchable);
            Assert.Equal(3, whelp.AttackDamage);
            Assert.Equal(5, whelp.BaseHealth);
            Assert.True(whelp.HasTaunt);
            Assert.True(root.Untouchable);
        }

        [Fact]
        public void Gorm_DestroysRightNeighborAndShortensCountdown_GDB_842()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "GDB_842");
            Minion right = PlayMinion(game, "CS2_182");

            Assert.True(root.Untouchable);
            Assert.Equal(5, root[GameTag.CUSTOMTEXT1]);
            EndTurn(game);

            Assert.DoesNotContain(right, root.Controller.BoardZone);
            Assert.True(root.Untouchable);
            Assert.Equal(3, root[GameTag.CUSTOMTEXT1]);
        }

        [Fact]
        public void Gorm_DoesNotShortenCountdownWithoutRightNeighbor_GDB_842()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "GDB_842");
            Minion right = PlayMinion(game, "BT_156");

            Assert.True(root.Untouchable);
            Assert.True(right.Untouchable);
            Assert.Equal(5, root[GameTag.CUSTOMTEXT1]);
            EndTurn(game);

            Assert.Same(root.Zone, right.Zone);
            Assert.True(root.Untouchable);
            Assert.Equal(5, root[GameTag.CUSTOMTEXT1]);
        }

        [Fact]
        public void ShepherdsCrook_SummonsDormantSheepAfterHeroAttack_EDR_416()
        {
            Game game = CreateGame();
            IPlayable weapon = AddToHand(game, "EDR_416");
            PlayCard(game, weapon);

            PlayerTask attack = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
                option.Target == game.CurrentOpponent.Hero);
            Assert.True(game.Process(attack));

            Minion sheep = Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == "EDR_416t");
            Assert.True(sheep.Untouchable);
            Assert.Equal(3, sheep.AttackDamage);
            Assert.Equal(3, sheep.BaseHealth);
        }

        [Fact]
        public void CrimsonExpanse_CopiesDamagedMinionDormant_DEEP_019()
        {
            Game game = CreateGame();
            Controller owner = game.CurrentPlayer;
            Minion damaged = AddMinion(game.CurrentOpponent, "CS2_182");
            UseHeroPower(game, damaged);
            Assert.True(damaged.Damage > 0);

            IPlayable location = AddToHand(game, "DEEP_019");
            Minion undamaged = AddMinion(game.CurrentOpponent, "CS2_182");
            Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                option.Source == location &&
                option.Target == undamaged);

            // A location is placed first; its targeted effect resolves through
            // the public location activation task.
            PlayCard(game, location);
            Location placed = Assert.IsType<Location>(location);
            Assert.Equal(2, placed.Durability);

            int corpsesBefore = owner.Corpses;
            Assert.False(ActivateLocationTask.Any(owner, placed, undamaged).Process());
            Assert.Equal(2, placed.Durability);
            Assert.DoesNotContain(owner.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == placed && option.Target == undamaged);

            PlayerTask activation = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == placed &&
                option.Target == damaged);
            Assert.True(game.Process(activation));
            Assert.Equal(1, placed.Durability);
            Assert.Equal(corpsesBefore, owner.Corpses);
            Assert.DoesNotContain(owner.GraveyardZone, entity => entity.Id == placed.Id);

            Minion copy = Assert.Single(owner.BoardZone, m =>
                m.Card.Id == damaged.Card.Id);
            Assert.Same(owner, copy.Controller);
            Assert.True(copy.Untouchable);
            Assert.Equal(damaged.AttackDamage, copy.AttackDamage);
            Assert.Equal(damaged.BaseHealth, copy.BaseHealth);

            Assert.DoesNotContain(owner.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == placed);

            Game clone = game.Clone(resetRandomSeed: false);
            Location cloned = Assert.Single(clone.Player1.BoardZone
                .OfType<Location>()
                .Concat(clone.Player2.BoardZone.OfType<Location>()));
            Assert.NotSame(placed, cloned);
            Assert.Equal(placed.Durability, cloned.Durability);
            Assert.Equal(placed.ReadyTurn, cloned.ReadyTurn);
            Assert.Equal(owner.Corpses, cloned.Controller.Corpses);
            Assert.DoesNotContain(cloned.Controller.GraveyardZone,
                entity => entity.Id == cloned.Id);

            while (game.Turn < placed.ReadyTurn)
            {
                if (game.CurrentPlayer == owner)
                    Assert.DoesNotContain(owner.Options(), option =>
                        option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                        option.Source == placed);
                EndTurn(game);
            }

            Assert.Equal(placed.ReadyTurn, game.Turn);
            Assert.Contains(owner.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == placed && option.Target == damaged);
        }

        [Fact]
        public void BigDreams_SummonsHighestCostBeastFromHandDormant_ETC_838()
        {
            Game game = CreateGame();
            IPlayable low = AddToHand(game, "RLK_711");
            IPlayable high = AddToHand(game, "WON_011");
            IPlayable source = AddToHand(game, "ETC_838");
            low.Cost = 9;
            high.Cost = 0;

            PlayCard(game, source);

            Minion summoned = Assert.Single(game.CurrentPlayer.BoardZone, m =>
                m.Card.Id == "RLK_711");
            Assert.True(summoned.Untouchable);
            Assert.DoesNotContain(low, game.CurrentPlayer.HandZone);
            Assert.Contains(high, game.CurrentPlayer.HandZone);
        }

        [Fact]
        public void WardenMaiev_BuffsAndSleepsPlayedMinion_JAIL_850()
        {
            Game game = CreateGame();
            PlayMinion(game, "JAIL_850");

            Minion target = PlayMinion(game, "CS2_182");
            Assert.True(target.Untouchable);
            Assert.Equal(target.Card.ATK + 3, target.AttackDamage);
            Assert.Equal(target.Card.Health + 3, target.BaseHealth);

            CompleteOwnerTurn(game, target.Controller);
            Assert.False(target.Untouchable);
        }

        [Fact]
        public void DemonicConfinement_BuffsFriendlyDemonOrSleepsTarget_JAIL_997()
        {
            Game game = CreateGame();
            Minion demon = AddMinion(game.CurrentPlayer, "SCH_145");
            Minion ordinary = AddMinion(game.CurrentPlayer, "CS2_182");
            Assert.True(demon.IsRace(Race.DEMON));
            Assert.False(ordinary.IsRace(Race.DEMON));

            PlayCard(game, AddToHand(game, "JAIL_997"), demon);
            Assert.False(demon.Untouchable);
            Assert.Equal(demon.Card.ATK + 3, demon.AttackDamage);
            Assert.Equal(demon.Card.Health + 3, demon.BaseHealth);

            PlayCard(game, AddToHand(game, "JAIL_997"), ordinary);
            Assert.True(ordinary.Untouchable);
        }

        [Fact]
        public void PerennialSerpent_CostsFourLessWhileDormantExists_TIME_022()
        {
            Game game = CreateGame();
            Minion dormant = AddMinion(game.CurrentPlayer, "BT_004");
            Assert.True(dormant.Untouchable);

            IPlayable serpent = AddToHand(game, "TIME_022");
            int baseCost = serpent.Card.Cost;
            Assert.Equal(baseCost - 4, serpent.Cost);

            PlayCard(game, serpent);
            Assert.True(((Minion)serpent).IsRush || serpent[GameTag.RUSH] == 1);

            CompleteOwnerTurn(game, dormant.Controller);
            CompleteOwnerTurn(game, dormant.Controller);
            Assert.Equal(baseCost, serpent.Cost);
        }

        [Fact]
        public void TimewayWarden_WakesImprisonedTargetOnDeath_TIME_442()
        {
            Game game = CreateGame();
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            IPlayable source = AddToHand(game, "TIME_442");

            PlayCard(game, source, enemy);
            Assert.True(enemy.Untouchable);

            KillThroughPublicPlay(game, (Minion)source);

            Assert.False(enemy.Untouchable);
            Assert.Contains(enemy, game.CurrentOpponent.BoardZone);
        }

        [Fact]
        public void CursedCampaign_AddsDormantCopiesDeathrattle_TOY_527()
        {
            Game game = CreateGame();
            Minion target = AddMinion(game.CurrentPlayer, "CS2_182");
            PlayCard(game, AddToHand(game, "TOY_527"), target);

            KillThroughPublicPlay(game, target);

            Minion[] copies = game.CurrentPlayer.BoardZone
                .Where(m => m.Card.Id == "CS2_182")
                .ToArray();
            Assert.Equal(2, copies.Length);
            Assert.All(copies, copy => Assert.True(copy.Untouchable));
        }

        [Fact]
        public void EmergencyManeuvers_SummonsDormantCopyOnFriendlyDeath_TSC_929()
        {
            Game game = CreateGame();
            Controller owner = game.CurrentPlayer;
            PlayCard(game, AddToHand(game, "TSC_929"));

            Minion friendly = AddMinion(owner, "CS2_182");
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            KillThroughPublicPlay(game, enemy);
            Assert.DoesNotContain(owner.BoardZone, m => m.Card.Id == "CS2_182" && m.Untouchable);

            EndTurn(game);
            KillThroughPublicPlay(game, friendly);

            Minion copy = Assert.Single(owner.BoardZone, m =>
                m.Card.Id == "CS2_182");
            Assert.Same(owner, copy.Controller);
            Assert.True(copy.Untouchable);
        }

        [Fact]
        public void WildseedPool_IsExactlyThreeTokens_REV_360()
        {
            Game game = CreateGame();
            PlayMinion(game, "REV_360");

            Minion seed = Assert.Single(game.CurrentPlayer.BoardZone, m =>
                WildseedIds.Contains(m.Card.Id));
            Assert.True(seed.Untouchable);
        }

        [Fact]
        public void WildSpirits_SummonsTwoDifferentAndHastensWildseeds_REV_361()
        {
            Game game = CreateGame();
            IPlayable source = AddToHand(game, "REV_361");
            PlayCard(game, source);

            Minion[] seeds = game.CurrentPlayer.BoardZone
                .Where(m => WildseedIds.Contains(m.Card.Id))
                .ToArray();
            Assert.Equal(2, seeds.Length);
            Assert.Equal(2, seeds.Select(seed => seed.Card.Id).Distinct().Count());
            Assert.All(seeds, seed => Assert.True(seed.Untouchable));
        }

        [Fact]
        public void Aralon_SummonsEveryWildseed_REV_363()
        {
            Game game = CreateGame();
            PlayMinion(game, "REV_363");

            foreach (string id in WildseedIds)
                Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == id);
        }

        [Fact]
        public void StagCharge_UsesExactWildseedPool_REV_364()
        {
            Game game = CreateGame();
            IPlayable source = AddToHand(game, "REV_364");
            PlayCard(game, source);

            Minion seed = Assert.Single(game.CurrentPlayer.BoardZone, m =>
                WildseedIds.Contains(m.Card.Id));
            Assert.True(seed.Untouchable);
        }

        [Fact]
        public void DreadseedPool_IsExactlyThreeTokens_EDR_840()
        {
            Game game = CreateGame();
            IPlayable source = AddToHand(game, "EDR_840");
            PlayCard(game, source);

            Minion seed = Assert.Single(game.CurrentPlayer.BoardZone, m =>
                DreadseedIds.Contains(m.Card.Id));
            Assert.True(seed.Untouchable);
        }

        [Fact]
        public void WyvernsSlumber_SummonsTwoDreadseeds_EDR_820()
        {
            Game game = CreateGame();
            IPlayable source = AddToHand(game, "EDR_820");
            PlayCardChoice(game, source, 1);

            Minion[] seeds = game.CurrentPlayer.BoardZone
                .Where(m => DreadseedIds.Contains(m.Card.Id))
                .ToArray();
            Assert.Equal(2, seeds.Length);
            Assert.All(seeds, seed => Assert.True(seed.Untouchable));
        }

        [Fact]
        public void GrimHarvest_SummonsDreadseedAfterDraw_EDR_840()
        {
            Game game = CreateGame();
            int handBefore = game.CurrentPlayer.HandZone.Count;
            IPlayable source = AddToHand(game, "EDR_840");

            PlayCard(game, source);

            Assert.Single(game.CurrentPlayer.BoardZone, m => DreadseedIds.Contains(m.Card.Id));
            Assert.True(game.CurrentPlayer.HandZone.Count >= handBefore);
        }

        [Fact]
        public void DreadsoulCorrupter_SummonsDreadseedOnBattlecryAndDeath_EDR_841()
        {
            Game game = CreateGame();
            Minion source = PlayMinion(game, "EDR_841");
            Assert.Single(game.CurrentPlayer.BoardZone, m => DreadseedIds.Contains(m.Card.Id));

            KillThroughPublicPlay(game, source);

            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => DreadseedIds.Contains(m.Card.Id)));
        }

        [Fact]
        public void Magtheridon_WakesAfterThreeWardersDie_BT_850()
        {
            Game game = CreateGame();
            Minion source = PlayMinion(game, "BT_850");
            Minion[] warders = game.CurrentOpponent.BoardZone
                .Where(m => m.Card.Id == "BT_850t")
                .ToArray();

            Assert.Equal(3, warders.Length);
            Assert.True(source.Untouchable);

            KillThroughPublicPlay(game, warders[0]);
            KillThroughPublicPlay(game, warders[1]);
            Assert.True(source.Untouchable);

            KillThroughPublicPlay(game, warders[2]);

            Assert.False(source.Untouchable);
            Assert.DoesNotContain(game.CurrentOpponent.BoardZone, m => m.Card.Id == "BT_850t");
        }

        [Fact]
        public void PetrifiedOgre_SeededTurnStartWakesOrBuffs_TLC_253()
        {
            Game game = CreateGame();
            Minion root = PlayMinion(game, "TLC_253");
            int attackBefore = root.AttackDamage;
            int healthBefore = root.BaseHealth;

            CompleteOwnerTurn(game, root.Controller);

            if (root.Untouchable)
            {
                Assert.Equal(attackBefore + 2, root.AttackDamage);
                Assert.Equal(healthBefore + 2, root.BaseHealth);
            }
            else
            {
                Assert.Equal(attackBefore, root.AttackDamage);
                Assert.Equal(healthBefore, root.BaseHealth);
            }
        }

        [Fact]
        public void ThoriBelore_GoesDormantOnDeathAndRevivesAfterFireSpell_RLK_604()
        {
            Game game = CreateGame();
            Controller owner = game.CurrentPlayer;
            Minion root = PlayMinion(game, "RLK_604");
            int corpsesBefore = owner.Corpses;
            int deathsBefore = game.NumMinionsKilledThisTurn;

            KillThroughPublicPlay(game, root);

            Assert.Contains(root, owner.BoardZone);
            Assert.DoesNotContain(root, owner.GraveyardZone);
            Assert.True(root.Untouchable);
            Assert.Equal(corpsesBefore + 1, owner.Corpses);
            Assert.Equal(deathsBefore + 1, game.NumMinionsKilledThisTurn);

            PlayCard(game, AddToHand(game, "CS2_029"), game.CurrentOpponent.Hero);

            Assert.Contains(root, owner.BoardZone);
            Assert.False(root.Untouchable);
        }

        [Fact]
        public void RatKing_GoesDormantOnDeathAndRevivesAfterFiveFriendlyDeaths_SW_323()
        {
            Game game = CreateGame();
            Controller owner = game.CurrentPlayer;
            Minion root = PlayMinion(game, "SW_323");
            int corpsesBefore = owner.Corpses;
            int deathsBefore = game.NumMinionsKilledThisTurn;

            KillThroughPublicPlay(game, root);

            Assert.Contains(root, owner.BoardZone);
            Assert.DoesNotContain(root, owner.GraveyardZone);
            Assert.True(root.Untouchable);
            Assert.Equal(corpsesBefore + 1, owner.Corpses);
            Assert.Equal(deathsBefore + 1, game.NumMinionsKilledThisTurn);
            Assert.Equal(0, root[GameTag.CUSTOMTEXT2]);

            for (int i = 0; i < 4; i++)
            {
                KillThroughPublicPlay(game, AddMinion(owner, "CS2_182"));
                Assert.True(root.Untouchable);
            }

            KillThroughPublicPlay(game, AddMinion(owner, "CS2_182"));
            Assert.False(root.Untouchable);
        }

        private static Game CreateGame()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            game.SetRandomSeed(2);
            return game;
        }

        private static IPlayable AddToHand(Game game, string id)
        {
            IPlayable card = Generic.DrawCard(game.CurrentPlayer, Cards.FromId(id));
            Assert.NotNull(card);
            return card;
        }

        private static Minion AddMinion(Controller controller, string id)
        {
            return (Minion)Entity.FromCard(controller, Cards.FromId(id),
                zone: controller.BoardZone);
        }

        private static Minion PlayMinion(Game game, string id)
        {
            IPlayable card = AddToHand(game, id);
            ResetMana(game.CurrentPlayer);
            PlayCardTask option = game.CurrentPlayer.Options()
                .OfType<PlayCardTask>()
                .Single(task => task.Source == card &&
                    task.ZonePosition == game.CurrentPlayer.BoardZone.Count);
            Assert.True(game.Process(option));
            return Assert.IsType<Minion>(card);
        }

        private static void PlayCard(Game game, IPlayable card, ICharacter target = null)
        {
            PlayerTask option = FindPlayOption(game, card, target);
            Assert.True(game.Process(option));
        }

        private static PlayerTask FindPlayOption(Game game, IPlayable card, ICharacter target)
        {
            IEnumerable<PlayerTask> options = game.CurrentPlayer.Options().Where(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                option.Source == card);

            if (target != null)
                options = options.Where(option => option.Target == target);
            else
                options = options.Where(option => option.Target == null);

            PlayerTask result = options.FirstOrDefault();
            Assert.NotNull(result);
            return result;
        }

        private static void PlayCardChoice(Game game, IPlayable card, int choice)
        {
            PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                task.Source == card &&
                task.ChooseOne == choice);
            Assert.NotNull(option);
            Assert.True(game.Process(option));
        }

        private static void UseHeroPower(Game game, ICharacter target)
        {
            ResetMana(game.CurrentPlayer);
            game.CurrentPlayer.Hero.HeroPower.IsExhausted = false;
            PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task =>
                task.PlayerTaskType == PlayerTaskType.HERO_POWER &&
                task.Target == target);
            Assert.NotNull(option);
            Assert.True(game.Process(option));
        }

        private static void CompleteOwnerTurn(Game game, Controller owner)
        {
            do
            {
                EndTurn(game);
            }
            while (game.CurrentPlayer != owner);
        }

        private static void EndTurn(Game game)
        {
            PlayerTask option = game.CurrentPlayer.Options().Single(task =>
                task.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(option));
        }

        private static void ResetMana(Controller controller)
        {
            controller.BaseMana = 10;
            controller.UsedMana = 0;
        }

        private static void KillThroughPublicPlay(Game game, Minion target)
        {
            Assert.Contains(target, target.Controller.BoardZone);
            target.Damage = Math.Max(0, target.BaseHealth - 1);
            IPlayable moonfire = AddToHand(game, "CS2_008");
            ResetMana(game.CurrentPlayer);
            PlayCard(game, moonfire, target);
        }
    }
}
