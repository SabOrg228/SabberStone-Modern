// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class VerdantDreamsaberTest
    {
        [Fact]
        public void VerdantDreamsaber_DiscountedBattlecryAttacksTwice()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable saber = CardPlayTestHelper.Hand(g, "EDR_014");
            CardPlayTestHelper.Board(g.Player1, "BRM_028");
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(3, saber.Cost);
            CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.Play(g, saber);
            Assert.Empty(g.Player2.BoardZone);
            Assert.Equal(2, ((Minion)saber).Damage);
            Assert.Equal(0, g.Player2.Hero.Damage);
        }

        [Fact]
        public void VerdantDreamsaber_FullCostDoesNotAttack()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.PlayFromHand(g, "EDR_014");
            Assert.Equal(0, enemy.Damage);
            Assert.Contains(enemy, g.Player2.BoardZone);
        }

        [Fact]
        public void BeanstalkBrute_BuffsTopThreeMinionsSkippingSpells()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            var deck = CardPlayTestHelper.Deck(g.Player1, "CS2_168", "CS2_182", "CS2_029", "CS2_231", "CS2_120");
            CardPlayTestHelper.PlayFromHand(g, "EDR_230");
            Assert.Equal(deck[0].Card.ATK, ((Minion)deck[0]).AttackDamage);
            foreach (int i in new[] { 1, 3, 4 })
            {
                Assert.Equal(deck[i].Card.ATK + 4, ((Minion)deck[i]).AttackDamage);
                Assert.Equal(deck[i].Card.Health + 4, ((Minion)deck[i]).Health);
            }
        }

        [Fact]
        public void Merithra_ResurrectsDifferentExpensiveMinionsOnly()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "CS2_232"));
            FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "CS2_232"));
            FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "CS2_168"));
            CardPlayTestHelper.PlayFromHand(g, "EDR_238");
            Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "CS2_232");
            Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "CS2_168");
        }

        [Fact]
        public void Merithra_DoesNotResurrectAnExpensiveMinionBurnedFromTheDeck()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(g.Player1, "CS2_232", "CS2_168");
            for (int i = 0; i < 9; i++) CardPlayTestHelper.Hand(g, "CS2_231");
            CardPlayTestHelper.PlayFromHand(g, "CS2_023");
            Assert.Single(g.Player1.GraveyardZone, p => p.Card.Id == "CS2_232");
            CardPlayTestHelper.Play(g, g.Player1.HandZone.First(p => p.Card.Id == "CS2_231"));
            CardPlayTestHelper.PlayFromHand(g, "EDR_238");
            Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "CS2_232");
        }

        [Fact]
        public void ForbiddenShrine_SpendsRemainingManaAndCastsMatchingSpell()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable shrine = CardPlayTestHelper.PlayFromHand(g, "EDR_520");
            g.Player1.UsedMana = 8;
            var before = g.IdEntityDic.Select(pair => pair.Key).ToHashSet();
            var action = g.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && o.Source == shrine);
            Assert.True(g.Process(action));
            Assert.Equal(0, g.Player1.RemainingMana);
            Assert.Contains(g.IdEntityDic.Values, p => !before.Contains(p.Id) && p.Card.Type == CardType.SPELL &&
                p.Card.Cost == 2 && (p.Zone == g.Player1.GraveyardZone || p.Zone == g.Player1.SecretZone));
            Assert.Equal(2, ((Location)shrine).Durability);
        }

        [Fact]
        public void Renferal_LocksOpponentCardForExactlyOneTurn()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable target = CardPlayTestHelper.Hand(g, "CS2_231", g.Player2);
            CardPlayTestHelper.PlayFromHand(g, "EDR_526");
            CardPlayTestHelper.EndTurn(g);
            Assert.Null(CardPlayTestHelper.PlayOption(g, target));
            CardPlayTestHelper.PassRound(g);
            Assert.NotNull(CardPlayTestHelper.PlayOption(g, target));
        }

        [Fact]
        public void ForbiddenShrine_EmptyExactCostPoolStillSpendsMana()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable shrine = CardPlayTestHelper.PlayFromHand(g, "EDR_520");
            Assert.DoesNotContain(Cards.FormatTypeCards(g.FormatType), card => card.Type == CardType.SPELL && card.Cost == 19);
            g.Player1[GameTag.MAXRESOURCES] = 20;
            g.Player1.BaseMana = 20;
            g.Player1.UsedMana = 1;
            var action = g.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && o.Source == shrine);
            Assert.True(g.Process(action));
            Assert.Equal(0, g.Player1.RemainingMana);
            Assert.Equal(2, ((Location)shrine).Durability);
        }

        [Fact]
        public void Renferal_SecondPlayTrapsTwoDifferentCards()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable renferal = CardPlayTestHelper.PlayFromHand(g, "EDR_526");
            CardPlayTestHelper.PlayFromHand(g, "EX1_144", (Minion)renferal);
            IPlayable a = CardPlayTestHelper.Hand(g, "CS2_231", g.Player2);
            IPlayable b = CardPlayTestHelper.Hand(g, "CS2_168", g.Player2);
            CardPlayTestHelper.Play(g, renferal);
            CardPlayTestHelper.EndTurn(g);
            Assert.Null(CardPlayTestHelper.PlayOption(g, a));
            Assert.Null(CardPlayTestHelper.PlayOption(g, b));
        }

        [Fact]
        public void Harbinger_ReturnToHandSummonsTwoNativeTwoCostMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion harbinger = (Minion)CardPlayTestHelper.PlayFromHand(g, "EDR_781");
            CardPlayTestHelper.PlayFromHand(g, "EX1_144", harbinger);
            Assert.Contains(harbinger, g.Player1.HandZone);
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => Assert.Equal(2, m.Card.Cost));
        }

        [Fact]
        public void Harbinger_CreatedInHandDoesNotSummon()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Hand(g, "EDR_781");
            Assert.Empty(g.Player1.BoardZone);
        }

        [Fact]
        public void Chronikar_GrantsAttackOnThreeFriendlyTurnsOnly()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "END_006");
            Assert.Equal(3, g.Player1.Hero.AttackDamage);
            for (int i = 0; i < 2; i++)
            {
                CardPlayTestHelper.EndTurn(g);
                Assert.Equal(0, g.Player1.Hero.AttackDamage);
                CardPlayTestHelper.EndTurn(g);
                Assert.Equal(3, g.Player1.Hero.AttackDamage);
            }
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(0, g.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void StaticWaveform_LosesExactlyOneStatOnEachTurnStart()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion wave = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_089");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(10, wave.AttackDamage + wave.Health);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(9, wave.AttackDamage + wave.Health);
        }

        [Fact]
        public void CrowdSurfer_PassesStatsAndDeathrattleToEitherSide()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion surfer = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_104");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_168");
            FixtureGameBuilder.Kill(g, surfer);
            Assert.Equal(enemy.Card.ATK + 1, enemy.AttackDamage);
            Assert.Equal(enemy.Card.Health + 1, enemy.Health);
            Assert.True(enemy.HasDeathrattle);
            Minion friendly = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            FixtureGameBuilder.Kill(g, enemy);
            Assert.Equal(friendly.Card.ATK + 1, friendly.AttackDamage);
            Assert.True(friendly.HasDeathrattle);
        }

        [Fact]
        public void RockMasterVoone_CopiesOneMinionOfEachType()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Hand(g, "CS2_171");
            CardPlayTestHelper.Hand(g, "CS2_171");
            CardPlayTestHelper.Hand(g, "EX1_506");
            CardPlayTestHelper.Hand(g, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "ETC_121");
            Assert.Equal(3, CardPlayTestHelper.Count(g.Player1.HandZone, "CS2_171"));
            Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "EX1_506"));
            Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "CS2_182"));
        }

        [Fact]
        public void BarrelOfMonkeys_ProducesExactlyThreeMonkeys()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(g, "ETC_207");
            CardPlayTestHelper.Play(g, g.Player1.HandZone.Single(p => p.Card.Id == "ETC_207t"));
            CardPlayTestHelper.Play(g, g.Player1.HandZone.Single(p => p.Card.Id == "ETC_207t2"));
            Assert.Equal(3, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal(1, m.AttackDamage); Assert.Equal(4, m.Health); Assert.True(m.HasTaunt); });
            Assert.Empty(g.Player1.HandZone);
        }

        [Fact]
        public void NecroticExplosion_UsesPinnedBaseNumbersAndLifesteal()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            g.Player1.Hero.Damage = 10;
            CardPlayTestHelper.PlayFromHand(g, "ETC_210", g.Player2.Hero);
            Assert.Equal(6, g.Player2.Hero.Damage);
            Assert.Equal(4, g.Player1.Hero.Damage);
            Assert.Equal(3, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal("ETC_522t", m.Card.Id); Assert.Equal(2, m.AttackDamage); Assert.Equal(2, m.Health); });
        }

        [Fact]
        public void NecroticExplosion_UpgradesOncePerCorpseSpentBeforeDraw()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            IPlayable explosion = CardPlayTestHelper.Deck(g.Player1, "ETC_210").Single();
            CardPlayTestHelper.Board(g.Player1, "CS2_231");
            g.Player1.GainCorpses(5);
            CardPlayTestHelper.PlayFromHand(g, "RLK_707");
            Assert.Equal(5, g.Player1.CorpsesSpentThisGame);
            Assert.Equal(18, explosion[GameTag.TAG_SCRIPT_DATA_NUM_1] + explosion[GameTag.TAG_SCRIPT_DATA_NUM_2] + explosion[(GameTag)2889] + explosion[(GameTag)2919]);
        }

        [Fact]
        public void NecroticExplosion_CloneSpendingDoesNotModifyOriginal()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            IPlayable explosion = CardPlayTestHelper.Deck(g.Player1, "ETC_210").Single();
            g.Player1.GainCorpses(5);
            Game clone = g.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "RLK_707");
            IPlayable copied = clone.Player1.DeckZone.Single();
            Assert.Equal(5, g.Player1.Corpses);
            Assert.Equal(0, clone.Player1.Corpses);
            Assert.Equal(13, explosion[GameTag.TAG_SCRIPT_DATA_NUM_1] + explosion[GameTag.TAG_SCRIPT_DATA_NUM_2] + explosion[(GameTag)2889] + explosion[(GameTag)2919]);
            Assert.Equal(18, copied[GameTag.TAG_SCRIPT_DATA_NUM_1] + copied[GameTag.TAG_SCRIPT_DATA_NUM_2] + copied[(GameTag)2889] + copied[(GameTag)2919]);
        }

        [Fact]
        public void NecroticExplosion_SevenSoulsCapRedirectsAllFurtherUpgrades()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            IPlayable explosion = CardPlayTestHelper.Hand(g, "ETC_210");
            explosion[GameTag.TAG_SCRIPT_DATA_NUM_2] = 7;
            g.Player1.GainCorpses(5);
            CardPlayTestHelper.PlayFromHand(g, "RLK_707");
            Assert.Equal(7, explosion[GameTag.TAG_SCRIPT_DATA_NUM_2]);
            Assert.Equal(15, explosion[GameTag.TAG_SCRIPT_DATA_NUM_1] + explosion[(GameTag)2889] + explosion[(GameTag)2919]);
        }

        [Fact]
        public void NecroticExplosion_HandCopyPreservesItsCurrentUpgrades()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.DEATHKNIGHT);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.Clear(g.Player2.HandZone);
            IPlayable original = CardPlayTestHelper.Hand(g, "ETC_210", g.Player2);
            g.Player2.GainCorpses(5);
            CardPlayTestHelper.PlayFromHand(g, "RLK_707");
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_003");
            IPlayable copy = g.Player1.HandZone.Single(p => p.Card.Id == "ETC_210");
            foreach (GameTag tag in new[] { GameTag.TAG_SCRIPT_DATA_NUM_1, GameTag.TAG_SCRIPT_DATA_NUM_2, (GameTag)2889, (GameTag)2919 })
                Assert.Equal(original[tag], copy[tag]);
        }

        [Fact]
        public void Chronikar_CloneOwnsItsRemainingAttackSchedule()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "END_006");
            Game clone = g.Clone(resetRandomSeed: false);
            for (int i = 0; i < 3; i++) CardPlayTestHelper.PassRound(clone);
            Assert.Equal(0, clone.Player1.Hero.AttackDamage);
            Assert.Equal(3, g.Player1.Hero.AttackDamage);
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(3, g.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void Harbinger_SilenceEndsWhenReturningToHand()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion harbinger = (Minion)CardPlayTestHelper.PlayFromHand(g, "EDR_781");
            CardPlayTestHelper.PlayFromHand(g, "EX1_332", harbinger);
            CardPlayTestHelper.PlayFromHand(g, "EX1_144", harbinger);
            Assert.False(harbinger.IsSilenced);
            Assert.Equal(2, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => Assert.Equal(2, m.Card.Cost));
        }

        [Fact]
        public void Kangor_WithoutAHandMinionStaysInTheGraveyard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion kangor = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_329");
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", kangor);
            Assert.Contains(kangor, g.Player1.GraveyardZone);
            Assert.Empty(g.Player1.BoardZone);
            Assert.DoesNotContain(kangor, g.Player1.HandZone);
        }

        [Fact]
        public void Kangor_TriggeredWhileAliveSwapsOutOfAFullBoard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion kangor = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_329");
            for (int i = 0; i < 6; i++) CardPlayTestHelper.Board(g.Player1, "CS2_231");
            IPlayable replacement = CardPlayTestHelper.Hand(g, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "ICC_052", kangor);
            Assert.Contains(kangor, g.Player1.HandZone);
            Assert.DoesNotContain(kangor, g.Player1.BoardZone);
            Assert.Contains((Minion)replacement, g.Player1.BoardZone);
            Assert.Equal(7, g.Player1.BoardZone.Count);
            Assert.True(replacement.HasLifeSteal);
        }

        [Fact]
        public void Kangor_DeathrattleSwapsWithHandMinionAndGrantsLifesteal()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion kangor = (Minion)CardPlayTestHelper.PlayFromHand(g, "ETC_329");
            IPlayable replacement = CardPlayTestHelper.Hand(g, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "EX1_161", kangor);
            Assert.Contains(kangor, g.Player1.HandZone);
            Assert.Contains((Minion)replacement, g.Player1.BoardZone);
            Assert.True(replacement.HasLifeSteal);
            Assert.DoesNotContain(kangor, g.Player1.GraveyardZone);
        }

        [Fact]
        public void PartyAnimal_BuffsOnlyOneOfEachMinionType()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion a = (Minion)CardPlayTestHelper.Hand(g, "CS2_171");
            Minion b = (Minion)CardPlayTestHelper.Hand(g, "CS2_171");
            Minion murloc = (Minion)CardPlayTestHelper.Hand(g, "EX1_506");
            Minion neutral = (Minion)CardPlayTestHelper.Hand(g, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "ETC_350");
            Assert.Equal(a.Card.ATK + b.Card.ATK + 1, a.AttackDamage + b.AttackDamage);
            Assert.Equal(a.Card.Health + b.Card.Health + 1, a.Health + b.Health);
            Assert.Equal(murloc.Card.ATK + 1, murloc.AttackDamage);
            Assert.Equal(neutral.Card.ATK, neutral.AttackDamage);
        }
    }
}
