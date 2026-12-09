// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    /// <summary>
    /// Checks keyword interactions through legal game actions.
    /// roots.  The fixtures deliberately use Options() and Game.Process(); no
    /// CardDef internals are called by these tests.
    /// </summary>
    public sealed class KeywordContinuationTest
    {
        private static readonly string[] DredgeRoots =
        {
            "TID_003", "TID_099", "TID_703", "TSC_070", "TSC_083", "TSC_086",
            "TSC_210", "TSC_642", "TSC_654", "TSC_753", "TSC_915", "TSC_925"
        };

        private static readonly string[] ManathirstRoots =
        {
            "NX2_005", "NX2_015", "RLK_209", "RLK_222", "RLK_601", "RLK_804", "RLK_960"
        };

        private static readonly string[] CorruptRoots =
        {
            "DMF_054", "DMF_061", "DMF_082", "DMF_090", "DMF_118", "DMF_163",
            "DMF_244", "DMF_248", "DMF_526", "DMF_703", "WON_064", "YOP_003",
            "YOP_011", "YOP_015"
        };

        private static readonly string[] InfuseRoots =
        {
            "MAW_003", "MAW_009", "MAW_033", "NX2_005", "REV_017", "REV_244",
            "REV_252", "REV_336", "REV_350", "REV_352", "REV_353", "REV_835",
            "REV_933", "REV_935", "REV_938", "REV_958"
        };

        private static readonly string[] FinaleRoots =
        {
            "DEEP_029", "ETC_205", "ETC_318", "ETC_338", "ETC_369", "ETC_376",
            "ETC_541", "ETC_542", "ETC_831"
        };

        private static readonly string[] ForgeRoots =
        {
            "DEEP_027", "TTN_430", "TTN_458", "TTN_490", "TTN_730", "TTN_801",
            "TTN_855t", "TTN_951"
        };

        private static readonly string[] QuickdrawRoots =
        {
            "WW_325", "WW_384", "WW_403", "WW_436", "WW_900"
        };

        private static readonly string[] FrenzyRoots = { "BAR_020", "BAR_031" };

        private static readonly string[] OverhealRoots = { "CS3_014" };

        [Fact]
        public void FrozenRoots_AreAddressableThroughThePublicCardCatalog()
        {
            foreach (string id in AllRoots())
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
            }
        }

        [Theory]
        [InlineData("TID_003")]
        [InlineData("TID_099")]
        [InlineData("TID_703")]
        [InlineData("TSC_070")]
        [InlineData("TSC_083")]
        [InlineData("TSC_086")]
        [InlineData("TSC_210")]
        [InlineData("TSC_642")]
        [InlineData("TSC_654")]
        [InlineData("TSC_753")]
        [InlineData("TSC_915")]
        [InlineData("TSC_925")]
        public void Dredge_RemainingRoots_OriginalAndConditionalBranches(string id)
        {
            foreach (bool matchingChoice in new[] { false, true })
            {
                Game game = CreateGame();
                PrepareDredgeDeck(game, id, matchingChoice);
                IPlayable card = AddToHand(game, id);
                if (id == "TSC_070")
                {
                    // TSC_070 is the weapon whose AFTER_ATTACK trigger dredges.
                    // Playing an unrelated spell leaves the weapon un-equipped and
                    // cannot exercise the native trigger.
                    PlayCard(game, card);
                    game.CurrentPlayer.Hero.AttackDamage = 1;
                    Assert.True(game.Process(game.CurrentPlayer.Options().Single(o =>
                        o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && o.Target == game.CurrentOpponent.Hero)));
                }
                else
                {
                    PlayCard(game, card);
                }

                Assert.NotNull(game.CurrentPlayer.Choice);
                Assert.Equal(ChoiceAction.DREDGE, game.CurrentPlayer.Choice.ChoiceAction);
                int selectedId = game.CurrentPlayer.Choice.Choices.First(entityId =>
                    game.IdEntityDic[entityId].Card.Id == DredgeChoiceId(id, matchingChoice));
                Assert.True(game.Process(ChooseTask.Pick(game.CurrentPlayer, selectedId)));
                AssertDredgeEffect(game, id, matchingChoice, selectedId);
            }
        }

        [Fact]
        public void Dredge_CloneAndEmptyDeckBoundaries()
        {
            Game game = CreateGame();
            ClearDeck(game.CurrentPlayer);
            IPlayable card = AddToHand(game, "TSC_915");
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.Null(game.CurrentPlayer.Choice);
            Assert.Empty(game.CurrentPlayer.DeckZone);

            PrepareDredgeDeck(game, "TSC_915", false);
            card = AddToHand(game, "TSC_915");
            Game clone = game.Clone(resetRandomSeed: false);
            Assert.True(game.Process(PlayOption(game, card)));
            Assert.NotNull(game.CurrentPlayer.Choice);
            Assert.Null(clone.CurrentPlayer.Choice);
            Assert.Equal(3, clone.CurrentPlayer.DeckZone.Count);
        }

        [Theory]
        [InlineData("NX2_005")]
        [InlineData("NX2_015")]
        [InlineData("RLK_209")]
        [InlineData("RLK_222")]
        [InlineData("RLK_601")]
        [InlineData("RLK_804")]
        [InlineData("RLK_960")]
        public void Manathirst_RemainingRoots_BaseAndActiveBranches(string id)
        {
            foreach (bool active in new[] { false, true })
            {
                int manathirst = ManathirstThreshold(id);
                Game game = CreateGame(active ? 10 : Math.Max(1, manathirst - 1));
                PrepareManathirstDeck(game, id);
                IPlayable card = AddToHand(game, id);
                // Several frozen roots cost exactly their Manathirst threshold.
                // A discounted card is the legal public-path way to exercise
                // the inactive branch while keeping BaseMana below the trigger.
                if (!active && card.Cost > game.CurrentPlayer.BaseMana)
                    card.Cost = game.CurrentPlayer.BaseMana;
                ICharacter target = NeedsMinionTarget(id)
                    ? AddMinion(game.CurrentOpponent, "CS2_182")
                    : null;
                int beforeEnemy = game.CurrentOpponent.Hero.Health;
                int beforeHand = game.CurrentPlayer.HandZone.Count;
                PlayCard(game, card, target);
                if (id == "NX2_015")
                    ResolveChoice(game);
                AssertManathirstEffect(game, id, active, card, target, beforeEnemy, beforeHand);
            }
        }

        [Fact]
        public void Manathirst_CloneAndThresholdBoundaries()
        {
            Game game = CreateGame(5);
            IPlayable card = AddToHand(game, "RLK_960");
            Game clone = game.Clone(resetRandomSeed: false);
            game.CurrentPlayer.BaseMana = 6;
            PlayCard(game, card);
            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "RLK_960t"));
            Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "RLK_960t"), guard =>
            {
                Assert.Equal(2, guard.AttackDamage);
                Assert.Equal(4, guard.Health);
            });
            Assert.Empty(clone.CurrentPlayer.BoardZone);
        }

        [Fact]
        public void Manathirst_AstalorChain_PreservesEachStageAndActiveBranches()
        {
            Game game = CreateGame(10);
            PlayCardFromHand(game, "RLK_222");
            IPlayable protector = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "RLK_222t1");
            game.CurrentPlayer.BaseMana = 20;
            game.CurrentPlayer.UsedMana = 0;
            PlayCard(game, protector);
            Assert.Equal(5, game.CurrentPlayer.Hero.Armor);
            IPlayable flamebringer = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "RLK_222t2");
            AddMinion(game.CurrentOpponent, "CS2_182").BaseHealth = 20;
            AddMinion(game.CurrentOpponent, "CS2_182").BaseHealth = 20;
            foreach (Minion enemy in game.CurrentOpponent.BoardZone)
                enemy.Health = enemy.BaseHealth;
            // The first Astalor stage already dealt its own 2 damage. Scope
            // this oracle to the final Flamebringer play.
            int beforeFinalHeroHealth = game.CurrentOpponent.Hero.Health;
            int beforeFinalBoardDamage = game.CurrentOpponent.BoardZone.Sum(m => m.BaseHealth - m.Health);
            game.CurrentPlayer.UsedMana = 0;
            PlayCard(game, flamebringer);
            int totalDamage = game.CurrentOpponent.BoardZone.Sum(m => m.BaseHealth - m.Health) - beforeFinalBoardDamage +
                (beforeFinalHeroHealth - game.CurrentOpponent.Hero.Health);
            Assert.Equal(14, totalDamage);
        }

        [Theory]
        [InlineData("DMF_054")]
        [InlineData("DMF_061")]
        [InlineData("DMF_082")]
        [InlineData("DMF_090")]
        [InlineData("DMF_118")]
        [InlineData("DMF_163")]
        [InlineData("DMF_244")]
        [InlineData("DMF_248")]
        [InlineData("DMF_526")]
        [InlineData("DMF_703")]
        [InlineData("WON_064")]
        [InlineData("YOP_003")]
        [InlineData("YOP_011")]
        [InlineData("YOP_015")]
        public void Corrupt_RemainingRoots_BaseAndCorruptedForms(string id)
        {
            foreach (bool corrupt in new[] { false, true })
            {
                Game game = CreateGame();
                IPlayable card;
                if (id == "YOP_015")
                {
                    AddMinion(game.CurrentPlayer, "CS2_182");
                    // Fiery War Axe costs 3 and its equipped state is part of
                    // the native cost comparison.  Equip it before creating
                    // the held Corrupt candidate so the false branch is not
                    // accidentally made Corrupt by a cost aura.
                    PlayCard(game, AddToHand(game, "CS2_106"));
                    Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
                    Assert.Equal("CS2_106", game.CurrentPlayer.Hero.Weapon.Card.Id);
                    Assert.Equal(3, game.CurrentPlayer.Hero.Weapon.AttackDamage);
                    card = AddToHand(game, id);
                }
                else if (id == "WON_064")
                {
                    card = AddToHand(game, id);
                    AddMinion(game.CurrentOpponent, "CS2_182");
                    AddMinion(game.CurrentOpponent, "CS2_182");
                }
                else
                    card = AddToHand(game, id);
                PrepareCorruptActivator(game, card, corrupt);
                // Corrupting DMF_248 replaces the in-hand minion with a
                // weapon entity; the original reference is stale afterward.
                if (id == "DMF_248" && corrupt)
                    card = game.CurrentPlayer.HandZone.Single(p => p.Id == card.Id);
                Assert.Equal(corrupt ? CorruptForm(id) : id, card.Card.Id);
                AssertCorruptEffect(game, id, corrupt, card);
            }
        }

        [Theory]
        [InlineData("MAW_003")]
        [InlineData("MAW_009")]
        [InlineData("MAW_033")]
        [InlineData("NX2_005")]
        [InlineData("REV_017")]
        [InlineData("REV_244")]
        [InlineData("REV_252")]
        [InlineData("REV_336")]
        [InlineData("REV_350")]
        [InlineData("REV_352")]
        [InlineData("REV_353")]
        [InlineData("REV_835")]
        [InlineData("REV_933")]
        [InlineData("REV_935")]
        [InlineData("REV_938")]
        [InlineData("REV_958")]
        public void Infuse_RemainingRoots_ThresholdAndFixedPoolBranches(string id)
        {
            if (id == "REV_353")
            {
                foreach (int deaths in new[] { 0, 4, 8 })
                {
                    Game game = CreateGame();
                    IPlayable card = AddToHand(game, id);
                    PrepareInfuseDeaths(game, id, deaths);
                    Assert.Equal(deaths < 4 ? id : deaths < 8 ? "REV_353t" : "REV_353t2", card.Card.Id);
                    PlayCard(game, card);
                    Assert.Equal(deaths < 4 ? 1 : deaths < 8 ? 2 : 3,
                        game.CurrentPlayer.BoardZone.Count(m =>
                            m.Card.Id == "REV_353t3" || m.Card.Id == "REV_353t4" || m.Card.Id == "REV_353t5"));
                }
                return;
            }

            int threshold = InfuseThreshold(id);
            foreach (bool infused in new[] { false, true })
            {
                Game game = CreateGame();
                IPlayable card = AddToHand(game, id);
                PrepareInfuseDeaths(game, id, infused ? threshold : Math.Max(0, threshold - 1));
                Assert.Equal(infused ? InfusedForm(id) : id, card.Card.Id);
                if (id == "NX2_005")
                    PlayCard(game, AddToHand(game, "CS2_231"));
                if (id == "MAW_009")
                {
                    AddMinion(game.CurrentPlayer, "CS2_171");
                    AddMinion(game.CurrentOpponent, "CS2_182");
                }
                if (id == "REV_017")
                {
                    game.CurrentPlayer.BaseMana = 10;
                    game.CurrentPlayer.UsedMana = 0;
                }
                PlayCard(game, card, InfuseTarget(game, id));
                AssertInfuseEffect(game, id, infused, card);
            }
        }

        [Theory]
        [InlineData("DEEP_029")]
        [InlineData("ETC_205")]
        [InlineData("ETC_318")]
        [InlineData("ETC_338")]
        [InlineData("ETC_369")]
        [InlineData("ETC_376")]
        [InlineData("ETC_541")]
        [InlineData("ETC_542")]
        [InlineData("ETC_831")]
        public void Finale_RemainingRoots_NormalAndFinaleBranches(string id)
        {
            foreach (bool finale in new[] { false, true })
            {
                Game game = CreateGame();
                PrepareFinaleState(game, id, finale);
                IPlayable card = AddToHand(game, id);
                int beforeBoard = game.CurrentPlayer.BoardZone.Count;
                int beforeEnemy = game.CurrentOpponent.BoardZone.Count;
                int beforeEnemyHero = game.CurrentOpponent.Hero.Health;
                PlayCard(game, card, FinaleTarget(game, id));
                AssertFinaleEffect(game, id, finale, card, beforeBoard, beforeEnemy, beforeEnemyHero);
            }
        }

        [Theory]
        [InlineData("DEEP_027")]
        [InlineData("TTN_430")]
        [InlineData("TTN_458")]
        [InlineData("TTN_490")]
        [InlineData("TTN_730")]
        [InlineData("TTN_801")]
        [InlineData("TTN_855t")]
        [InlineData("TTN_951")]
        public void Forge_RemainingRoots_OriginalAndForgedForms(string id)
        {
            foreach (bool forged in new[] { false, true })
            {
                Game game = CreateGame();
                PrepareForgeState(game, id);
                IPlayable card = AddToHand(game, id);
                if (forged)
                {
                    ForgeCard(game, card);
                }
                Assert.Equal(forged ? ForgeForm(id) : id, card.Card.Id);
                AssertForgeEffect(game, id, forged, card);
            }
        }

        [Fact]
        public void Forge_TTN951_CopyOfMarkedNourishKeepsChooseBothOnPublicPlay()
        {
            Game game = CreateGame();
            PrepareForgeState(game, "TTN_951");
            IPlayable forged = AddToHand(game, "TTN_951");
            ForgeCard(game, forged);
            PlayCard(game, forged);

            IPlayable markedNourish = game.CurrentPlayer.HandZone.Single(p =>
                p.Card.Id == "EX1_164" && p[GameTag.CHOOSE_BOTH] > 0);
            Assert.Contains(game.CurrentPlayer.Options(), task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                task.Source == markedNourish && task.ChooseOne == -1);

            // Generic.Copy is the public hand-copy entry point.  The copied
            // card must retain the forged per-card marker before Options()
            // exposes the combined choice and Game.Process plays it.
            IPlayable copiedNourish = Generic.Copy(
                game.CurrentPlayer, markedNourish, markedNourish, Zone.HAND);
            Assert.NotNull(copiedNourish);
            Assert.Contains(game.CurrentPlayer.Options(), task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                task.Source == copiedNourish && task.ChooseOne == -1);

            game.CurrentPlayer.BaseMana = 8;
            game.CurrentPlayer.UsedMana = 0;
            int beforeMana = game.CurrentPlayer.BaseMana;
            int beforeHand = game.CurrentPlayer.HandZone.Count;
            PlayCardChoice(game, copiedNourish, 0);
            Assert.Equal(beforeMana + 2, game.CurrentPlayer.BaseMana);
            Assert.Equal(beforeHand - 1 + 3, game.CurrentPlayer.HandZone.Count);
        }

        [Fact]
        public void Forge_TTN458_SpellPowerAddsPingsWithoutMultiplyingDamage()
        {
            Game game = CreateGame();
            for (int i = 0; i < 2; i++)
            {
                Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
                enemy.BaseHealth = 20;
                enemy.Health = 20;
            }
            Minion spellPowerSource = AddMinion(game.CurrentPlayer, "CS2_182");
            spellPowerSource.SpellPower = 2;
            IPlayable card = AddToHand(game, "TTN_458");
            PlayCard(game, card);
            Assert.Equal(7, game.CurrentOpponent.BoardZone.Sum(m => m.BaseHealth - m.Health));
        }

        [Theory]
        [InlineData("WW_325")]
        [InlineData("WW_384")]
        [InlineData("WW_403")]
        [InlineData("WW_436")]
        [InlineData("WW_900")]
        public void Quickdraw_RemainingRoots_FreshAndQuickdrawBranches(string id)
        {
            foreach (bool fresh in new[] { false, true })
            {
                Game game = CreateGame();
                PrepareQuickdrawState(game, id, fresh);
                IPlayable card = AddToHand(game, id);
                if (!fresh)
                    NextTurn(game);
                ICharacter target = id == "WW_325" || id == "WW_403"
                    ? AddMinion(game.CurrentOpponent, "CS2_182")
                    : null;
                PlayCard(game, card, target);
                AssertQuickdrawEffect(game, id, fresh, card);
            }
        }

        [Fact]
        public void Quickdraw_WW403_OpponentAuraConsumesOnFirstPlayOrExpiresAtTurnEnd()
        {
            Game consumed = CreateGame();
            IPlayable pocketSand = AddToHand(consumed, "WW_403");
            IPlayable opponentCard = AddToHand(consumed.CurrentOpponent, "CS2_182");
            PlayCard(consumed, pocketSand, AddMinion(consumed.CurrentOpponent, "CS2_182"));
            Assert.Equal(5, opponentCard.Cost);

            // End the caster's turn.  The opponent now owns the next-card aura
            // and can consume it by playing the first card from hand.
            Assert.True(consumed.Process(consumed.CurrentPlayer.Options().Single(
                task => task.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Same(opponentCard, consumed.CurrentPlayer.HandZone.Single(p => p.Card.Id == "CS2_182"));
            PlayCard(consumed, opponentCard);
            Assert.Equal(4, opponentCard.Cost);

            Game expired = CreateGame();
            IPlayable expiringSand = AddToHand(expired, "WW_403");
            IPlayable expiringCard = AddToHand(expired.CurrentOpponent, "CS2_182");
            PlayCard(expired, expiringSand, AddMinion(expired.CurrentOpponent, "CS2_182"));
            Assert.Equal(5, expiringCard.Cost);
            Assert.True(expired.Process(expired.CurrentPlayer.Options().Single(
                task => task.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Equal(5, expiringCard.Cost);
            Assert.True(expired.Process(expired.CurrentPlayer.Options().Single(
                task => task.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Equal(4, expiringCard.Cost);
        }

        [Theory]
        [InlineData("BAR_020")]
        [InlineData("BAR_031")]
        public void Frenzy_RemainingRoots_BaseAndFrenzyBranches(string id)
        {
            Game game = CreateGame();
            Minion minion = (Minion)PlayCardFromHand(game, id);
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            enemy.BaseHealth = 20;
            enemy.Health = 20;
            int beforeDeck = game.CurrentPlayer.DeckZone.Count;
            int beforeEnemyHealth = enemy.Health;
            int beforeHeroHealth = game.CurrentOpponent.Hero.Health;
            int beforeSourceHealth = minion.Health;
            DamageWithHeroPower(game, minion, 1);
            if (id == "BAR_020")
            {
                int enemyDamage = beforeEnemyHealth - enemy.Health;
                int heroDamage = beforeHeroHealth - game.CurrentOpponent.Hero.Health;
                int sourceDamage = beforeSourceHealth - minion.Health;
                Assert.True((enemyDamage > 0) ^ (heroDamage > 0));
                if (heroDamage > 0)
                {
                    Assert.Equal(minion.AttackDamage, heroDamage);
                    Assert.Equal(0, sourceDamage);
                }
                else
                {
                    Assert.Equal(minion.AttackDamage, enemyDamage);
                    // The hero-power fixture deals one damage before Frenzy's
                    // forced retaliation.
                    Assert.Equal(enemy.AttackDamage + 1, sourceDamage);
                }
            }
            else
            {
                Minion shuffled = (Minion)game.CurrentPlayer.DeckZone.GetAll().Single(p => p.Card.Id == "BAR_031");
                Assert.Equal(beforeDeck + 1, game.CurrentPlayer.DeckZone.Count);
                // Native BAR_031 is a 1/3 Raptor.  Each generation carries
                // only its permanent +2/+1 lineage bonus.
                Assert.Equal(3, shuffled.AttackDamage);
                Assert.Equal(4, shuffled.Health);
                Assert.True(Generic.Draw(game.CurrentPlayer, shuffled) != null);
                Minion second = (Minion)game.CurrentPlayer.HandZone.Single(p => p.Card.Id == "BAR_031");
                // Mark of the Wild targets a board minion, so move the
                // shuffled Raptor before applying ordinary source buffs.
                game.CurrentPlayer.UsedMana = 0;
                PlayCard(game, second);
                // These are ordinary source buffs, not the Frenzy lineage;
                // use the native +4/+4 Blessing of Kings path so the next
                // shuffled Raptor must exclude both stat changes.
                game.CurrentPlayer.UsedMana = 0;
                IPlayable firstOrdinaryBuff = AddToHand(game, "CS2_092");
                PlayCard(game, firstOrdinaryBuff, second);
                IPlayable secondOrdinaryBuff = AddToHand(game, "CS2_092");
                PlayCard(game, secondOrdinaryBuff, second);
                Assert.Equal(11, second.AttackDamage);
                Assert.Equal(12, second.Health);
                DamageWithHeroPower(game, second, 1);
                Minion twiceShuffled = (Minion)game.CurrentPlayer.DeckZone.GetAll().Single(p => p.Card.Id == "BAR_031");
                Assert.Equal(5, twiceShuffled.AttackDamage);
                Assert.Equal(5, twiceShuffled.Health);
            }
        }

        [Fact]
        public void Frenzy_BAR031_GenericHandCopyCarriesPermanentLineage()
        {
            Game game = CreateGame();
            Minion first = (Minion)PlayCardFromHand(game, "BAR_031");

            DamageWithHeroPower(game, first, 1);
            IPlayable firstShuffled = game.CurrentPlayer.DeckZone.GetAll()
                .Single(p => p.Card.Id == "BAR_031");
            Assert.Equal(3, ((Minion)firstShuffled).AttackDamage);
            Assert.Equal(4, ((Minion)firstShuffled).Health);

            IPlayable drawn = Generic.Draw(game.CurrentPlayer, firstShuffled);
            Assert.Same(firstShuffled, drawn);
            Minion copied = (Minion)Generic.Copy(
                game.CurrentPlayer, drawn, drawn, Zone.HAND);
            Assert.NotNull(copied);
            Assert.Equal(3, copied.AttackDamage);
            Assert.Equal(4, copied.Health);

            PlayCard(game, copied);
            DamageWithHeroPower(game, copied, 1);
            IPlayable secondShuffled = game.CurrentPlayer.DeckZone.GetAll()
                .Single(p => p.Card.Id == "BAR_031");
            Assert.Equal(5, ((Minion)secondShuffled).AttackDamage);
            Assert.Equal(5, ((Minion)secondShuffled).Health);
        }

        [Fact]
        public void Overheal_CrimsonClergy_ExcessHealingDraws()
        {
            Game game = CreateGame();
            Minion clergy = (Minion)PlayCardFromHand(game, "CS3_014");
            int before = game.CurrentPlayer.HandZone.Count;
            clergy.Damage = 2;
            HealWithHeroPower(game, clergy);
            Assert.Equal(before, game.CurrentPlayer.HandZone.Count);
            AddToDeck(game.CurrentPlayer, "CS2_231");
            clergy.Damage = 1;
            HealWithHeroPower(game, clergy);
            Assert.Equal(before + 1, game.CurrentPlayer.HandZone.Count);
        }

        [Fact]
        public void Continuation_CloneAndSeedIsolation()
        {
            Game game = CreateGame();
            Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
            IPlayable root = AddToHand(game, "BAR_020");
            int beforeOpponentHeroHealth = game.CurrentOpponent.Hero.Health;
            int beforeEnemyHealth = enemy.Health;
            Game clone = game.Clone(resetRandomSeed: false);
            PlayCard(game, root);
            DamageWithHeroPower(game, (Minion)root, 1);
            Assert.Equal(beforeOpponentHeroHealth, clone.CurrentOpponent.Hero.Health);
            Assert.Equal(beforeEnemyHealth, ((Minion)clone.IdEntityDic[enemy.Id]).Health);
            Assert.Equal("BAR_020", ((IPlayable)clone.IdEntityDic[root.Id]).Card.Id);
        }

        private static IEnumerable<string> AllRoots()
        {
            return DredgeRoots
                .Concat(ManathirstRoots)
                .Concat(CorruptRoots)
                .Concat(InfuseRoots)
                .Concat(FinaleRoots)
                .Concat(ForgeRoots)
                .Concat(QuickdrawRoots)
                .Concat(FrenzyRoots)
                .Concat(OverhealRoots)
                .Distinct();
        }

        private static Game CreateGame(int baseMana = 10)
        {
            Game game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = CardClass.MAGE,
                Player2HeroClass = CardClass.MAGE,
                FillDecks = false,
                Shuffle = false
            });
            game.StartGame();
            ClearHand(game.Player1);
            ClearHand(game.Player2);
            ClearDeck(game.Player1);
            ClearDeck(game.Player2);
            game.Player1.BaseMana = baseMana;
            game.Player2.BaseMana = baseMana;
            game.Player1.UsedMana = 0;
            game.Player2.UsedMana = 0;
            return game;
        }

        private static void ClearHand(Controller controller)
        {
            foreach (IPlayable entity in controller.HandZone.GetAll().ToList())
            {
                controller.HandZone.Remove(entity);
            }
        }

        private static void ClearDeck(Controller controller)
        {
            foreach (IPlayable entity in controller.DeckZone.GetAll().ToList())
            {
                controller.DeckZone.Remove(entity);
            }
        }

        private static IPlayable AddToHand(Game game, string id)
        {
            IPlayable entity = Generic.DrawCard(game.CurrentPlayer, Cards.FromId(id));
            Assert.NotNull(entity);
            return entity;
        }

        private static IPlayable AddToHand(Controller controller, string id)
        {
            IPlayable entity = Generic.DrawCard(controller, Cards.FromId(id));
            Assert.NotNull(entity);
            return entity;
        }

        private static IPlayable AddToDeck(Controller controller, string id)
        {
            // Entity.FromCard(..., zone) inserts the entity into that zone.
            // Adding it again creates duplicate references and duplicate public
            // options, which makes the acceptance fixture observe the same card
            // twice and can later make zone removal fail.
            return Entity.FromCard(controller, Cards.FromId(id), zone: controller.DeckZone);
        }

        private static Minion AddMinion(Controller controller, string id)
        {
            return (Minion)Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone);
        }

        private static IPlayable PlayCardFromHand(Game game, string id, ICharacter target = null)
        {
            IPlayable card = AddToHand(game, id);
            PlayCard(game, card, target);
            return card;
        }

        private static void PlayCard(Game game, IPlayable card, ICharacter target = null)
        {
            Assert.True(game.Process(PlayOption(game, card, target)));
        }

        private static void PlayCardChoice(Game game, IPlayable card, int chooseOne)
        {
            PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source == card &&
                (chooseOne <= 0 ? task.ChooseOne <= 0 : task.ChooseOne == chooseOne));
            Assert.NotNull(option);
            Assert.True(game.Process(option));
        }

        private static PlayerTask PlayOption(Game game, IPlayable card, ICharacter target = null)
        {
            PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task =>
                task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source == card &&
                (target == null || task.Target == target));
            Assert.NotNull(option);
            return option;
        }

        private static void ResolveChoice(Game game)
        {
            if (game.CurrentPlayer.Choice == null)
            {
                return;
            }
            Assert.NotEmpty(game.CurrentPlayer.Choice.Choices);
            Assert.True(game.Process(ChooseTask.Pick(game.CurrentPlayer, game.CurrentPlayer.Choice.Choices[0])));
        }

        private static void ForgeCard(Game game, IPlayable card)
        {
            PlayerTask forge = game.CurrentPlayer.Options().Single(task =>
                task.PlayerTaskType == PlayerTaskType.FORGE && task.Source == card);
            Assert.True(game.Process(forge));
        }

        private static void DamageWithHeroPower(Game game, ICharacter target, int amount)
        {
            Assert.Equal(1, amount);
            game.CurrentPlayer.UsedMana = 0;
            game.CurrentPlayer.Hero.HeroPower.IsExhausted = false;
            PlayerTask power = game.CurrentPlayer.Options().FirstOrDefault(task =>
                task.PlayerTaskType == PlayerTaskType.HERO_POWER && task.Target == target);
            Assert.NotNull(power);
            Assert.True(game.Process(power));
        }

        private static void HealWithHeroPower(Game game, ICharacter target)
        {
            game.CurrentPlayer.UsedMana = 0;
            game.CurrentPlayer.Hero.HeroPower = (HeroPower)Entity.FromCard(
                game.CurrentPlayer, Cards.FromId("CS1h_001"));
            game.CurrentPlayer.Hero.HeroPower.IsExhausted = false;
            PlayerTask power = game.CurrentPlayer.Options().Single(task =>
                task.PlayerTaskType == PlayerTaskType.HERO_POWER && task.Target == target);
            Assert.True(game.Process(power));
        }

        private static void NextTurn(Game game)
        {
            Assert.True(game.Process(game.CurrentPlayer.Options().Single(task => task.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.True(game.Process(game.CurrentPlayer.Options().Single(task => task.PlayerTaskType == PlayerTaskType.END_TURN)));
            game.CurrentPlayer.BaseMana = 10;
            game.CurrentPlayer.UsedMana = 0;
        }

        private static void PrepareDredgeDeck(Game game, string id, bool matchingChoice)
        {
            ClearDeck(game.CurrentPlayer);
            AddToDeck(game.CurrentPlayer, DredgeChoiceId(id, matchingChoice));
            AddToDeck(game.CurrentPlayer, "CS2_231");
            AddToDeck(game.CurrentPlayer, "CS2_182");
            if (id == "TSC_654" && !matchingChoice)
            {
                ClearDeck(game.CurrentPlayer);
                AddToDeck(game.CurrentPlayer, "CS2_200");
                AddToDeck(game.CurrentPlayer, "CS2_231");
                AddToDeck(game.CurrentPlayer, "CS2_182");
                game.CurrentPlayer.BaseMana = 2;
            }
            if (id == "TID_703")
            {
                AddMinion(game.CurrentPlayer, "CS2_182").Damage = 10;
                AddMinion(game.CurrentOpponent, "CS2_182").Damage = 10;
            }
        }

        private static string DredgeChoiceId(string id, bool matchingChoice)
        {
            switch (id)
            {
                case "TID_003": return matchingChoice ? "CS2_168" : "CS2_182";
                case "TID_099": return matchingChoice ? "CS2_171" : "CS2_182";
                case "TID_703": return "CS2_182";
                case "TSC_070": return matchingChoice ? "CS2_172" : "CS2_182";
                case "TSC_083": return matchingChoice ? "CS2_182" : "CS2_029";
                case "TSC_086": return matchingChoice ? "CS2_146" : "CS2_182";
                case "TSC_210": return matchingChoice ? "CS2_029" : "CS2_182";
                case "TSC_642": return matchingChoice ? "GVG_044" : "CS2_182";
                case "TSC_654": return matchingChoice ? "CS2_029" : "CS2_200";
                case "TSC_753": return matchingChoice ? "CS2_168" : "CS2_182";
                case "TSC_915": return "CS2_182";
                case "TSC_925": return matchingChoice ? "CS2_168" : "CS2_182";
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static void AssertDredgeEffect(Game game, string id, bool matchingChoice, int selectedId)
        {
            IPlayable selected = game.IdEntityDic[selectedId] as IPlayable;
            switch (id)
            {
                case "TID_003":
                    Assert.Equal(matchingChoice ? 1 : 0,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_168"));
                    if (matchingChoice)
                    {
                        Minion murloc = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_168");
                        Assert.Equal(2, murloc.AttackDamage);
                        Assert.Equal(2, murloc.Health);
                    }
                    break;
                case "TID_099":
                    Assert.Equal(matchingChoice ? 1 : 0,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_171"));
                    break;
                case "TID_703":
                    Assert.DoesNotContain(game.CurrentPlayer.BoardZone, m => m.Card.Id == "CS2_182");
                    Assert.DoesNotContain(game.CurrentOpponent.BoardZone, m => m.Card.Id == "CS2_182");
                    break;
                case "TSC_070":
                    Assert.Equal(matchingChoice ? Cards.FromId("CS2_172").Cost - 2 : Cards.FromId("CS2_182").Cost,
                        selected.Cost);
                    break;
                case "TSC_083":
                    if (matchingChoice)
                    {
                        Minion savedMinion = (Minion)selected;
                        Assert.Equal(6, savedMinion.AttackDamage);
                        Assert.Equal(7, savedMinion.Health);
                    }
                    break;
                case "TSC_086":
                    if (matchingChoice)
                    {
                        Assert.Equal(4, ((Minion)selected).AttackDamage);
                        Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
                        Assert.Equal(4, game.CurrentPlayer.Hero.Weapon.AttackDamage);
                    }
                    break;
                case "TSC_210":
                    Assert.Equal(matchingChoice ? 1 : Cards.FromId("CS2_182").Cost, selected.Cost);
                    break;
                case "TSC_642":
                    Assert.Equal(matchingChoice, game.CurrentPlayer.HandZone.Any(p => p.Card.Id == "GVG_044"));
                    break;
                case "TSC_654":
                    Assert.Equal(matchingChoice, game.CurrentPlayer.HandZone.Any(p => p.Card.Id == "CS2_029"));
                    break;
                case "TSC_753":
                    Assert.Equal(matchingChoice, selected.CostsHealth);
                    break;
                case "TSC_915":
                    Assert.Contains(selected, game.CurrentPlayer.DeckZone.GetAll());
                    break;
                case "TSC_925":
                    Assert.Equal(matchingChoice ? 2 : 1,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "TSC_925t"));
                    break;
            }
        }

        private static void PrepareManathirstDeck(Game game, string id)
        {
            switch (id)
            {
                case "NX2_015":
                    Minion beast = (Minion)AddToDeck(game.CurrentPlayer, "CS2_171");
                    beast.AttackDamage = 5;
                    beast.BaseHealth = 6;
                    beast.Health = 6;
                    break;
                case "RLK_601":
                    AddToDeck(game.CurrentPlayer, "CS2_121");
                    break;
                case "RLK_804":
                    AddToDeck(game.CurrentPlayer, "CS2_231");
                    break;
            }
            if (id == "RLK_209")
                game.CurrentPlayer.Hero.Damage = 5;
        }

        private static int ManathirstThreshold(string id)
        {
            switch (id)
            {
                case "NX2_005": return 8;
                case "NX2_015": return 10;
                case "RLK_209": return 6;
                case "RLK_222": return 5;
                case "RLK_601": return 7;
                case "RLK_804": return 6;
                case "RLK_960": return 6;
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static bool NeedsMinionTarget(string id)
        {
            return id == "RLK_804";
        }

        private static void AssertManathirstEffect(Game game, string id, bool active, IPlayable card,
            ICharacter target, int beforeEnemy, int beforeHand)
        {
            switch (id)
            {
                case "NX2_005":
                    Minion stitched = Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == "NX2_005");
                    Assert.Equal(active ? 5 : 1, stitched.AttackDamage);
                    Assert.Equal(active ? 5 : 1, stitched.Health);
                    break;
                case "NX2_015":
                    Assert.Contains(game.CurrentPlayer.BoardZone, m => m.Card.Id == "CS2_171");
                    Assert.Equal(active ? 2 : 1,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_171"));
                    Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "CS2_171"), m =>
                    {
                        Assert.Equal(5, m.AttackDamage);
                        Assert.Equal(6, m.Health);
                    });
                    break;
                case "RLK_209":
                    Assert.Equal(beforeEnemy - 1, game.CurrentOpponent.Hero.Health);
                    if (active)
                        Assert.True(game.CurrentPlayer.Hero.Health > 25);
                    break;
                case "RLK_222":
                    Assert.Contains(game.CurrentPlayer.HandZone, p => p.Card.Id == "RLK_222t1");
                    if (active)
                        Assert.Equal(beforeEnemy - 2, game.CurrentOpponent.Hero.Health);
                    break;
                case "RLK_601":
                    Minion taunt = (Minion)Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "CS2_121");
                    Assert.Equal(active ? 4 : 2, taunt.AttackDamage);
                    Assert.Equal(active ? 4 : 2, taunt.Health);
                    break;
                case "RLK_804":
                    Assert.NotNull(target);
                    Assert.Equal(3, ((Minion)target).Health);
                    if (active)
                        Assert.Contains(game.CurrentPlayer.HandZone, p => p.Card.Id == "CS2_231");
                    break;
                case "RLK_960":
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "RLK_960t"));
                    Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "RLK_960t"), guard =>
                    {
                        Assert.Equal(active ? 2 : 1, guard.AttackDamage);
                        Assert.Equal(active ? 4 : 2, guard.Health);
                        Assert.True(guard.HasTaunt);
                    });
                    break;
            }
        }

        private static void PrepareCorruptActivator(Game game, IPlayable card, bool corrupt)
        {
            // DMF_163's native Corrupt branch needs a high-cost spell that
            // does not create a friendly board tile.  Pyroblast is cost 10
            // and targets the opposing hero, preserving the empty-board
            // clown fixture while exercising public PlayCard.
            string activatorId = CorruptActivatorId(card, corrupt);
            IPlayable activator = AddToHand(game, activatorId);
            // Corrupt requires a strictly higher-cost card.  Equal cost is
            // already enough to enter the engine's corruption path, so the
            // non-corrupt branch must be strictly lower.
            activator.Cost = corrupt ? card.Cost + 1 : Math.Max(0, card.Cost - 1);
            if (activatorId == "EX1_279")
                PlayCard(game, activator, game.CurrentOpponent.Hero);
            else
                PlayCard(game, activator);
            // The activator deliberately consumes mana to establish the
            // Corrupt comparison.  Refill the legal test budget before the
            // root card is played; the fixture is testing the keyword branch,
            // not an out-of-mana rejection.
            game.CurrentPlayer.BaseMana = 10;
            game.CurrentPlayer.UsedMana = 0;
        }

        private static string CorruptActivatorId(IPlayable card, bool corrupt)
            => corrupt && card.Card.Id == "DMF_163" ? "EX1_279" : "CS2_182";

        private static string CorruptForm(string id)
        {
            switch (id)
            {
                case "DMF_054": return "DMF_054t";
                case "DMF_061": return "DMF_061t";
                case "DMF_082": return "DMF_082t";
                case "DMF_090": return "DMF_090t";
                case "DMF_118": return "DMF_118t";
                case "DMF_163": return "DMF_163t";
                case "DMF_244": return "DMF_244t";
                case "DMF_248": return "DMF_248t";
                case "DMF_526": return "DMF_526a";
                case "DMF_703": return "DMF_703t";
                case "WON_064": return "WON_064ts";
                case "YOP_003": return "YOP_003t";
                case "YOP_011": return "YOP_011t";
                case "YOP_015": return "YOP_015t";
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static void AssertCorruptEffect(Game game, string id, bool corrupt, IPlayable card)
        {
            ICharacter target = null;
            switch (id)
            {
                case "DMF_054":
                    ClearDeck(game.CurrentPlayer);
                    AddToDeck(game.CurrentPlayer, "CS2_182");
                    PlayCard(game, card);
                    IPlayable drawn = game.CurrentPlayer.HandZone.FirstOrDefault(p => p.Card.Id == "CS2_182");
                    Assert.NotNull(drawn);
                    Assert.Equal(corrupt ? 2 : 4, drawn.Cost);
                    return;
                case "DMF_061":
                    ClearDeck(game.CurrentPlayer);
                    AddToDeck(game.CurrentPlayer, "CS2_231");
                    if (corrupt)
                        PlayCard(game, card);
                    else
                        PlayCardChoice(game, card, 1);
                    Assert.Equal(corrupt, game.CurrentPlayer.BoardZone.Any(m => m.Card.Id == "DMF_061t2"));
                    return;
                case "DMF_082":
                    Minion other = AddMinion(game.CurrentPlayer, "CS2_182");
                    PlayCard(game, card);
                    Assert.Equal(5, other.AttackDamage);
                    Assert.Equal(corrupt ? 4 : 0, ((Minion)card).AttackDamage);
                    Assert.Equal(5, ((Minion)card).Health);
                    return;
                case "DMF_090":
                    Minion beast = AddMinionToHand(game, "CS2_171");
                    PlayCard(game, card);
                    Assert.Equal(corrupt ? 3 : 2, beast.AttackDamage);
                    Assert.Equal(corrupt ? 3 : 2, beast.Health);
                    return;
                case "DMF_118":
                    ClearDeck(game.CurrentPlayer);
                    ClearDeck(game.CurrentOpponent);
                    for (int i = 0; i < 6; i++)
                    {
                        AddToDeck(game.CurrentPlayer, "CS2_231");
                        AddToDeck(game.CurrentOpponent, "CS2_231");
                    }
                    PlayCard(game, card);
                    Assert.Equal(corrupt ? 6 : 1, game.CurrentPlayer.DeckZone.Count);
                    Assert.Equal(corrupt ? 1 : 6, game.CurrentOpponent.DeckZone.Count);
                    return;
                case "DMF_163":
                    PlayCard(game, card);
                    Assert.Equal(corrupt ? 7 : 3, game.CurrentPlayer.BoardZone.Count(m =>
                        m.Card.Id == (corrupt ? "DMF_163t" : "DMF_163")));
                    return;
                case "DMF_244":
                    PlayCard(game, card);
                    Assert.Equal(corrupt ? 5 : 3,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_101t"));
                    return;
                case "DMF_703":
                    PlayCard(game, card);
                    Assert.Equal(corrupt ? 2 : 1,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "DMF_703t2"));
                    return;
                case "DMF_248":
                    PlayCard(game, card);
                    if (corrupt)
                    {
                        Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
                        Assert.Equal("DMF_248t", game.CurrentPlayer.Hero.Weapon.Card.Id);
                    }
                    else
                    {
                        Assert.Null(game.CurrentPlayer.Hero.Weapon);
                        Assert.Contains(game.CurrentPlayer.BoardZone, m => m.Card.Id == "DMF_248");
                    }
                    return;
                case "DMF_526":
                    ClearDeck(game.CurrentPlayer);
                    AddToDeck(game.CurrentPlayer, "WW_437t");
                    PlayCard(game, card);
                    Minion rush = (Minion)Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "WW_437t");
                    Assert.Equal(corrupt ? 5 : 3, rush.AttackDamage);
                    Assert.Equal(corrupt ? 4 : 3, rush.Health);
                    return;
                case "WON_064":
                    Minion first = game.CurrentOpponent.BoardZone.First();
                    if (corrupt)
                        PlayCard(game, card);
                    else
                        PlayCard(game, card, first);
                    Assert.Equal(corrupt ? 0 : 1,
                        game.CurrentOpponent.BoardZone.Count(m => m.AttackDamage == 4));
                    return;
                case "YOP_003":
                    AddToDeck(game.CurrentPlayer, "CS2_231");
                    int hand = game.CurrentPlayer.HandZone.Count;
                    PlayCard(game, card);
                    Assert.Equal(corrupt ? hand : hand - 1, game.CurrentPlayer.HandZone.Count);
                    IPlayable fragmentDrawn = game.CurrentPlayer.HandZone.FirstOrDefault(p =>
                        p.Card.Id == "CS2_231" || p.Card.Id == "SCH_307t");
                    Assert.Equal(corrupt, fragmentDrawn != null);
                    return;
                case "YOP_011":
                    PlayCard(game, card);
                    Assert.Equal(corrupt, game.CurrentPlayer.Hero.Weapon.HasLifeSteal);
                    return;
                case "YOP_015":
                    target = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == "CS2_182");
                    int attack = ((Minion)target).AttackDamage;
                    PlayCard(game, card, target);
                    Assert.Equal(attack + 2, ((Minion)target).AttackDamage);
                    Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
                    Assert.Equal(corrupt ? 5 : 3, game.CurrentPlayer.Hero.Weapon.AttackDamage);
                    return;
            }
        }

        private static Minion AddMinionToHand(Game game, string id)
        {
            return (Minion)AddToHand(game, id);
        }

        private static int InfuseThreshold(string id)
        {
            switch (id)
            {
                case "MAW_003": return 3;
                case "MAW_009": return 3;
                case "MAW_033": return 7;
                case "NX2_005": return 2;
                case "REV_017": return 5;
                case "REV_244": return 3;
                case "REV_252": return 3;
                case "REV_336": return 5;
                case "REV_350": return 3;
                case "REV_352": return 3;
                case "REV_353": return 4;
                case "REV_835": return 5;
                case "REV_933": return 2;
                case "REV_935": return 2;
                case "REV_938": return 2;
                case "REV_958": return 3;
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static string InfusedForm(string id)
        {
            switch (id)
            {
                case "MAW_003": return "MAW_003t";
                case "MAW_009": return "MAW_009t";
                case "MAW_033": return "MAW_033t";
                case "NX2_005": return "NX2_005t";
                case "REV_017": return "REV_017t";
                case "REV_244": return "REV_244t";
                case "REV_252": return "REV_252t";
                case "REV_336": return "REV_336t4";
                case "REV_350": return "REV_350t2";
                case "REV_352": return "REV_352t";
                case "REV_353": return "REV_353t";
                case "REV_835": return "REV_835t";
                case "REV_933": return "REV_933t";
                case "REV_935": return "REV_935t";
                case "REV_938": return "REV_938t";
                case "REV_958": return "REV_958t";
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static void PrepareInfuseDeaths(Game game, string id, int count)
        {
            if (id == "REV_835")
            {
                for (int i = 0; i < Math.Min(4, count); i++)
                {
                    Minion imp = AddMinion(game.CurrentPlayer, "TTN_960t6");
                    while (!imp.ToBeDestroyed)
                        DamageWithHeroPower(game, imp, 1);
                }
                count = Math.Max(0, count - 4);
            }

            string deathId = id == "MAW_009" ? "CS2_171" : "CS2_231";
            for (int i = 0; i < count; i++)
            {
                Minion token = AddMinion(game.CurrentPlayer, deathId);
                while (!token.ToBeDestroyed)
                    DamageWithHeroPower(game, token, 1);
            }
            if (id == "REV_017")
            {
                AddMinion(game.CurrentOpponent, "CS2_182");
                AddMinion(game.CurrentOpponent, "CS2_182");
                AddMinion(game.CurrentOpponent, "CS2_182");
            }
            else if (id == "MAW_033")
                AddMinion(game.CurrentOpponent, "CS2_182");
            else if (id == "REV_252")
            {
                AddMinion(game.CurrentOpponent, "CS2_172");
                AddMinion(game.CurrentOpponent, "CS2_182");
            }
            if (id == "REV_958")
                AddMinion(game.CurrentPlayer, "CS2_182");
            if (id == "REV_352")
            {
                for (int i = 0; i < 3; i++)
                {
                    Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
                    enemy.Health = 20;
                }
            }
            if (id == "REV_933")
            {
                Minion damaged = AddMinion(game.CurrentPlayer, "CS2_182");
                damaged.Damage = 1;
            }
            if (id == "REV_835")
            {
                Minion existingImp = AddMinion(game.CurrentPlayer, "TTN_960t6");
                existingImp.AttackDamage = 7;
                existingImp.Health = 8;
            }
            if (id == "REV_938")
            {
                AddToDeck(game.CurrentPlayer, "CS2_029");
                AddToDeck(game.CurrentPlayer, "CS2_008");
            }
        }

        private static ICharacter InfuseTarget(Game game, string id)
        {
            if (id == "MAW_033")
                return game.CurrentOpponent.BoardZone.First();
            if (id == "REV_017")
                return game.CurrentOpponent.BoardZone.Skip(1).First();
            return null;
        }

        private static void AssertInfuseEffect(Game game, string id, bool infused, IPlayable card)
        {
            switch (id)
            {
                case "MAW_003":
                    ResolveChoice(game);
                    string[] basicTotemIds = infused
                        ? new[] { "CS2_050", "CS2_051", "CS2_052", "NEW1_009" }
                        : new[] { "AT_132_SHAMANa", "AT_132_SHAMANb", "AT_132_SHAMANc", "AT_132_SHAMANd" };
                    Assert.Equal(infused ? 4 : 1,
                        game.CurrentPlayer.BoardZone.Count(m => basicTotemIds.Contains(m.Card.Id)));
                    break;
                case "MAW_009":
                    Minion hound = (Minion)card;
                    Assert.Equal(infused, hound.IsRush);
                    Minion otherBeast = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_171");
                    if (infused)
                    {
                        PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(task =>
                            task.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                            task.Source == hound && task.Target == game.CurrentOpponent.BoardZone.First());
                        Assert.NotNull(attack);
                        Assert.True(game.Process(attack));
                        Assert.Equal(3, otherBeast.AttackDamage);
                        Assert.Equal(3, otherBeast.Health);
                    }
                    break;
                case "MAW_033":
                    Assert.Equal(infused ? 1 : 0,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_182"));
                    Assert.Equal(0,
                        game.CurrentOpponent.BoardZone.Count(m => m.Card.Id == "CS2_182"));
                    break;
                case "NX2_005":
                    Assert.Equal(infused ? 10 : 7, ((Minion)card).AttackDamage);
                    Assert.Equal(infused ? 10 : 7, ((Minion)card).Health);
                    break;
                case "REV_017":
                    Minion devourer = (Minion)card;
                    Assert.Equal(infused ? 16 : 8, devourer.AttackDamage);
                    Assert.Equal(infused ? 19 : 9, devourer.Health);
                    break;
                case "REV_244":
                    // The source remains on board; the effect adds one or
                    // two additional copies beside it.
                    Assert.Equal(infused ? 3 : 2,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == card.Card.Id));
                    break;
                case "REV_252":
                    Assert.Equal(infused ? 0 : 1, game.CurrentOpponent.BoardZone.Count);
                    break;
                case "REV_336":
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m =>
                        m.Card.Id == (infused ? "REV_336t3" : "REV_336t2")));
                    Assert.All(game.CurrentPlayer.BoardZone, m =>
                    {
                        Assert.Equal(infused ? 5 : 2, m.AttackDamage);
                        Assert.Equal(infused ? 5 : 2, m.Health);
                    });
                    break;
                case "REV_350":
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "REV_350t"));
                    Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "REV_350t"), m =>
                    {
                        Assert.Equal(infused ? 3 : 2, m.AttackDamage);
                        Assert.Equal(infused ? 3 : 1, m.Health);
                    });
                    break;
                case "REV_352":
                    Minion gargon = game.CurrentPlayer.BoardZone.Single(m =>
                        m.Card.Id == (infused ? "REV_352t" : "REV_352"));
                    Minion center = game.CurrentOpponent.BoardZone.Skip(1).First();
                    List<Minion> neighbors = game.CurrentOpponent.BoardZone.Where(m => m != center).ToList();
                    PlayerTask gargonAttack = game.CurrentPlayer.Options().FirstOrDefault(task =>
                        task.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                        task.Source == gargon && task.Target == center);
                    Assert.NotNull(gargonAttack);
                    Assert.True(game.Process(gargonAttack));
                    Assert.Equal(17, center.Health);
                    Assert.All(neighbors, m => Assert.Equal(infused ? 17 : 20, m.Health));
                    break;
                case "REV_353":
                    throw new Xunit.Sdk.XunitException("REV_353 uses the explicit 0/4/8 branch test above.");
                case "REV_835":
                    Assert.Equal(5, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "TTN_960t6"));
                    Assert.Equal(4, game.CurrentPlayer.BoardZone.Count(m =>
                        m.Card.Id == "TTN_960t6" && m.AttackDamage == (infused ? 5 : 3)));
                    Minion existingImp = game.CurrentPlayer.BoardZone.Single(m => m.AttackDamage == (infused ? 9 : 7));
                    Assert.Equal(infused ? 10 : 8, existingImp.Health);
                    break;
                case "REV_933":
                    Minion damaged = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "CS2_182");
                    PlayerTask heroAttack = game.CurrentPlayer.Options().FirstOrDefault(task =>
                        task.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
                        task.Target == game.CurrentOpponent.Hero);
                    Assert.NotNull(heroAttack);
                    Assert.True(game.Process(heroAttack));
                    Assert.Equal(infused ? 6 : 5, damaged.AttackDamage);
                    // The target starts damaged by one before the +2 health
                    // branch, so both forms end at six current health.
                    Assert.Equal(6, damaged.Health);
                    break;
                case "REV_935":
                    NextTurn(game);
                    int totems = game.CurrentPlayer.BoardZone.Count(m =>
                        m.Card.Id == "CS2_050" || m.Card.Id == "CS2_051" ||
                        m.Card.Id == "CS2_052" || m.Card.Id == "NEW1_009");
                    Assert.Equal(infused ? 2 : 1, totems);
                    break;
                case "REV_938":
                    Assert.Equal(infused ? 2 : 1, game.CurrentPlayer.HandZone.Count(p =>
                        p.Card.Id == "CS2_029" || p.Card.Id == "CS2_008"));
                    break;
                case "REV_958":
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "CS2_101t"));
                    Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "CS2_101t"), m =>
                    {
                        Assert.Equal(infused ? 3 : 1, m.AttackDamage);
                        Assert.Equal(1, m.Health);
                        Assert.Equal(infused, m.HasDivineShield);
                    });
                    break;
            }
        }

        private static void PrepareFinaleState(Game game, string id, bool finale)
        {
            int cost = Cards.FromId(id).Cost;
            game.CurrentPlayer.BaseMana = cost + (finale ? 0 : 1);
            game.CurrentPlayer.UsedMana = 0;
            if (id == "ETC_205")
            {
                AddToDeck(game.CurrentPlayer, "CS2_029");
                AddToDeck(game.CurrentPlayer, "CS2_008");
                AddToDeck(game.CurrentPlayer, "CS2_024");
            }
            else if (id == "ETC_318")
            {
                AddToDeck(game.CurrentPlayer, "CS2_171");
                AddToDeck(game.CurrentPlayer, "CS2_171");
                AddToDeck(game.CurrentPlayer, "CS2_171");
            }
            else if (id == "ETC_376")
            {
                AddToDeck(game.CurrentPlayer, "CS2_200");
                AddToDeck(game.CurrentPlayer, "CS2_200");
            }
            else if (id == "ETC_541")
            {
                AddToDeck(game.CurrentOpponent, "CS2_231");
                AddToDeck(game.CurrentOpponent, "CS2_182");
            }
            else if (id == "DEEP_029" || id == "ETC_542")
            {
                for (int i = 0; i < 2; i++)
                {
                    Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
                    enemy.BaseHealth = 20;
                    enemy.Health = 20;
                }
            }
        }

        private static ICharacter FinaleTarget(Game game, string id)
        {
            if (id == "ETC_338")
                return AddMinion(game.CurrentPlayer, "CS2_182");
            return null;
        }

        private static void AssertFinaleEffect(Game game, string id, bool finale, IPlayable card,
            int beforeBoard, int beforeEnemy, int beforeEnemyHero)
        {
            switch (id)
            {
                case "DEEP_029":
                    if (finale)
                    {
                        int damage = beforeEnemyHero - game.CurrentOpponent.Hero.Health +
                            game.CurrentOpponent.BoardZone.Sum(m => m.BaseHealth - m.Health);
                        Assert.Equal(game.CurrentPlayer.BaseMana, damage);
                    }
                    break;
                case "ETC_205":
                    if (finale)
                        ResolveChoice(game);
                    Assert.Equal(finale ? 4 : 3, game.CurrentPlayer.HandZone.Count(p =>
                        p.Card.Id == "CS2_029" || p.Card.Id == "CS2_008" || p.Card.Id == "CS2_024"));
                    break;
                case "ETC_318":
                    Assert.Equal(finale ? 3 : 2, game.CurrentPlayer.BoardZone.Count);
                    break;
                case "ETC_338":
                    Minion copy = (Minion)Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "CS2_182");
                    Minion target = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == "CS2_182");
                    Assert.Equal(finale ? 5 : 4, target.AttackDamage);
                    Assert.Equal(finale ? 7 : 5, target.Health);
                    Assert.Equal(finale ? 5 : 4, copy.AttackDamage);
                    Assert.Equal(finale ? 7 : 5, copy.Health);
                    break;
                case "ETC_369":
                    Assert.Equal(finale ? 1 : 0,
                        game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "ETC_369t"));
                    break;
                case "ETC_376":
                    Assert.Equal(2, game.CurrentPlayer.HandZone.Count(p => p.Card.Id == "CS2_200"));
                    if (finale)
                        Assert.All(game.CurrentPlayer.HandZone.Where(p => p.Card.Id == "CS2_200"), p => Assert.Equal(5, p.Cost));
                    break;
                case "ETC_541":
                    Assert.Equal(finale ? 1 : 2, game.CurrentPlayer.DeckZone.Count);
                    break;
                case "ETC_542":
                    if (finale)
                    {
                        // The Taunt source can die in the forced combat. The
                        // native observable is that the enemy minions have
                        // actually attacked it and taken retaliation damage.
                        Assert.True(game.CurrentOpponent.BoardZone.Any(m => m.Health < m.BaseHealth));
                    }
                    else
                    {
                        Assert.All(game.CurrentOpponent.BoardZone, m => Assert.Equal(m.BaseHealth, m.Health));
                    }
                    break;
                case "ETC_831":
                    // The finale card was intentionally played with zero
                    // remaining mana; give the follow-up beast legal mana.
                    game.CurrentPlayer.BaseMana = 10;
                    game.CurrentPlayer.UsedMana = 0;
                    IPlayable beast = AddToHand(game, "CS2_171");
                    PlayCard(game, beast);
                    Minion summoned = game.CurrentPlayer.BoardZone.First(m => m.Card.Id == "CS2_171");
                    Assert.Equal(finale ? 2 : 1, summoned.AttackDamage);
                    Assert.Equal(finale ? 2 : 1, summoned.Health);
                    break;
            }
        }

        private static void PrepareForgeState(Game game, string id)
        {
            switch (id)
            {
                case "DEEP_027":
                    AddToHand(game, "CS2_231");
                    AddToHand(game, "CS2_231");
                    break;
                case "TTN_430":
                    AddToDeck(game.CurrentPlayer, "CS2_182");
                    break;
                case "TTN_458":
                    for (int i = 0; i < 2; i++)
                    {
                        Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
                        enemy.BaseHealth = 20;
                        enemy.Health = 20;
                    }
                    break;
                case "TTN_490":
                    AddToHand(game, "CS2_029");
                    break;
                case "TTN_801":
                    AddToHand(game, "CS2_009");
                    break;
                case "TTN_951":
                    // Nourish is a concrete Choose One card.  The forged
                    // branch must preserve a per-card CHOOSE_BOTH marker and
                    // expose one combined public option; an ordinary draw
                    // keeps its two ordinary options.
                    AddToDeck(game.CurrentPlayer, "CS2_231");
                    AddToDeck(game.CurrentPlayer, "CS2_231");
                    AddToDeck(game.CurrentPlayer, "CS2_231");
                    AddToDeck(game.CurrentPlayer, "EX1_164");
                    AddToDeck(game.CurrentPlayer, "EX1_164");
                    break;
                case "TTN_855t":
                    foreach (string mageId in new[] { "CS2_033", "EX1_274", "EX1_559", "EX1_608" })
                    {
                        Minion dead = AddMinion(game.CurrentPlayer, mageId);
                        while (!dead.ToBeDestroyed)
                            DamageWithHeroPower(game, dead, 1);
                    }
                    break;
            }
        }

        private static string ForgeForm(string id)
        {
            switch (id)
            {
                case "DEEP_027": return "DEEP_027t";
                case "TTN_430": return "TTN_430t";
                case "TTN_458": return "TTN_458t";
                case "TTN_490": return "TTN_490t";
                case "TTN_730": return "TTN_730t";
                case "TTN_801": return "TTN_801t";
                case "TTN_855t": return "TTN_855";
                case "TTN_951": return "TTN_951t";
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private static void AssertForgeEffect(Game game, string id, bool forged, IPlayable card)
        {
            switch (id)
            {
                case "DEEP_027":
                    if (!forged)
                    {
                        int before = game.CurrentPlayer.HandZone.Count;
                        PlayCardChoice(game, card, 1);
                        Assert.Equal(before - 3, game.CurrentPlayer.HandZone.Count);
                    }
                    else
                    {
                        PlayCard(game, card);
                        Assert.Equal(2, game.CurrentPlayer.HandZone.Count);
                    }
                    break;
                case "TTN_430":
                    PlayCard(game, card);
                    ResolveChoice(game);
                    Assert.Equal(forged ? 2 : 1,
                        game.CurrentPlayer.HandZone.Count(p => p.Card.Id == "CS2_182"));
                    break;
                case "TTN_458":
                    PlayCard(game, card);
                    Assert.Equal(5, game.CurrentOpponent.BoardZone.Sum(m => m.BaseHealth - m.Health));
                    if (forged)
                        Assert.True(((Minion)card).HasLifeSteal);
                    break;
                case "TTN_490":
                    PlayCard(game, card);
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "TTN_960t6"));
                    if (forged)
                        Assert.All(game.CurrentPlayer.BoardZone.Where(m => m.Card.Id == "TTN_960t6"), m =>
                        {
                            // Native 3/2 Imps receive +2 Health, therefore 4.
                            Assert.Equal(4, m.Health);
                            Assert.True(m.HasTaunt);
                        });
                    break;
                case "TTN_730":
                    PlayCard(game, card);
                    NextTurn(game);
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m =>
                        m.Card.Id == (forged ? "TTN_730t" : "TTN_730")));
                    break;
                case "TTN_801":
                    PlayCard(game, card);
                    IPlayable nature = AddToHand(game, "CS2_009");
                    Assert.Equal(4, nature[GameTag.SPELL_SCHOOL]);
                    Minion natureTarget = game.CurrentPlayer.BoardZone.Single(m => m.Id == card.Id);
                    PlayCard(game, nature, natureTarget);
                    Minion token = game.CurrentPlayer.BoardZone.Single(m =>
                        m.Card.Id == (forged ? "TTN_801t2" : "TTN_801t1"));
                    Assert.Equal(4, token.AttackDamage);
                    Assert.Equal(2, token.Health);
                    Assert.Equal(forged, token.IsRush);
                    break;
                case "TTN_855t":
                    PlayCard(game, card);
                    Assert.Equal(forged ? 4 : 3, game.CurrentPlayer.BoardZone.Count);
                    Assert.All(game.CurrentPlayer.BoardZone, m =>
                    {
                        Assert.Equal(2, m.AttackDamage);
                        Assert.Equal(2, m.Health);
                    });
                    break;
                case "TTN_951":
                    PlayCard(game, card);
                    IPlayable nourish = game.CurrentPlayer.HandZone.First(p => p.Card.Id == "EX1_164");
                    if (forged)
                    {
                        // Leave enough, but not full, mana for the concrete
                        // Choose Both play.  This keeps the oracle tied to the
                        // public payment path and makes the +2 Mana result
                        // observable as 8 -> 10.
                        game.CurrentPlayer.BaseMana = 8;
                        game.CurrentPlayer.UsedMana = 0;
                        Game clone = game.Clone(resetRandomSeed: false);
                        IPlayable clonedNourish = clone.CurrentPlayer.HandZone.Single(p => p.Card.Id == "EX1_164");
                        Assert.Contains(clone.CurrentPlayer.Options(), task =>
                            task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                            task.Source == clonedNourish && task.ChooseOne == -1);
                        int cloneBeforeMana = clone.CurrentPlayer.BaseMana;
                        int cloneBeforeHand = clone.CurrentPlayer.HandZone.Count;
                        PlayCardChoice(clone, clonedNourish, 0);
                        Assert.Equal(cloneBeforeMana + 2, clone.CurrentPlayer.BaseMana);
                        Assert.Equal(cloneBeforeHand - 1 + 3, clone.CurrentPlayer.HandZone.Count);
                        Assert.Equal(8, game.CurrentPlayer.BaseMana);
                        Assert.Contains(game.CurrentPlayer.HandZone, p => p == nourish);
                        IPlayable ordinaryNourish = Generic.Draw(game.CurrentPlayer);
                        Assert.NotNull(ordinaryNourish);
                        Assert.Equal("EX1_164", ordinaryNourish.Card.Id);
                        Assert.Contains(game.CurrentPlayer.Options(), task =>
                            task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                            task.Source == ordinaryNourish && task.ChooseOne == 1);
                        Assert.Contains(game.CurrentPlayer.Options(), task =>
                            task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                            task.Source == ordinaryNourish && task.ChooseOne == 2);
                        Assert.Contains(game.CurrentPlayer.Options(), task =>
                            task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                            task.Source == nourish && task.ChooseOne == -1);
                        int beforeMana = game.CurrentPlayer.BaseMana;
                        int beforeHand = game.CurrentPlayer.HandZone.Count;
                        PlayCardChoice(game, nourish, 0);
                        Assert.Equal(beforeMana + 2, game.CurrentPlayer.BaseMana);
                        Assert.Equal(beforeHand - 1 + 3, game.CurrentPlayer.HandZone.Count);
                    }
                    else
                    {
                        int optionCount = game.CurrentPlayer.Options().Count(task =>
                            task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source == nourish);
                        Assert.True(optionCount >= 2);
                        Assert.DoesNotContain(game.CurrentPlayer.Options(), task =>
                            task.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                            task.Source == nourish && task.ChooseOne == -1);
                    }
                    break;
            }
        }

        private static void PrepareQuickdrawState(Game game, string id, bool fresh)
        {
            switch (id)
            {
                case "WW_384":
                    AddToDeck(game.CurrentPlayer, "CS2_029");
                    AddToDeck(game.CurrentOpponent, "CS2_008");
                    break;
                case "WW_436":
                    AddToHand(game, "CS2_008");
                    break;
                case "WW_403":
                    AddToHand(game.CurrentOpponent, "CS2_182");
                    break;
                case "WW_900":
                    for (int i = 0; i < 2; i++)
                    {
                        Minion enemy = AddMinion(game.CurrentOpponent, "CS2_182");
                        enemy.BaseHealth = 20;
                        enemy.Health = 20;
                    }
                    break;
            }
        }

        private static void AssertQuickdrawEffect(Game game, string id, bool fresh, IPlayable card)
        {
            switch (id)
            {
                case "WW_325":
                    Assert.Equal(1, game.CurrentOpponent.BoardZone.Single().Health);
                    Assert.Equal(fresh ? 1 : 3, ((Playable)card).PlayedCost);
                    break;
                case "WW_384":
                    ResolveChoice(game);
                    Assert.Equal(1, game.CurrentPlayer.HandZone.Count(p =>
                        p.Card.Id == (fresh ? "CS2_008" : "CS2_029")));
                    break;
                case "WW_403":
                    Assert.Equal(2, game.CurrentOpponent.BoardZone.Single().Health);
                    Assert.Equal(fresh ? 5 : 4,
                        game.CurrentOpponent.HandZone.Single(p => p.Card.Id == "CS2_182").Cost);
                    break;
                case "WW_436":
                    Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "WW_437t"));
                    Assert.Equal(fresh, game.CurrentPlayer.HandZone.Any(p => p.Card.Id == "CS2_008"));
                    break;
                case "WW_900":
                    Assert.Equal(fresh ? 4 : 2,
                        game.CurrentOpponent.BoardZone.Sum(m => m.BaseHealth - m.Health));
                    break;
            }
        }

    }
}

