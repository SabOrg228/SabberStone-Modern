// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class LieInWaitTest
    {
        [Fact]
        public void LieInWait_FiveShufflesAwardMasterDusk()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "TLC_513");
            Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Assert.DoesNotContain(g.Player1.HandZone, p => p.Card.Id == "TLC_513t");
            Assert.Equal(1, g.Player1.SecretZone.Quest.QuestProgress);
            for (int i = 2; i <= 4; i++)
            {
                g.Player1.UsedMana = 0;
                CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
                Assert.Equal(i, g.Player1.SecretZone.Quest.QuestProgress);
                Assert.DoesNotContain(g.Player1.HandZone, p => p.Card.Id == "TLC_513t");
            }
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "BRM_007", target);
            Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TLC_513t");
            Assert.DoesNotContain(g.Player1.SecretZone, p => p.Card.Id == "TLC_513");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void NefersetWeaponsmith_GeneratesWeaponAndAppliesCombo(bool combo)
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            if (combo) CardPlayTestHelper.PlayFromHand(g, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "TLC_516");
            IPlayable weapon = Assert.Single(g.Player1.HandZone);
            Assert.Equal(CardType.WEAPON, weapon.Card.Type);
            Assert.NotEqual(CardClass.ROGUE, weapon.Card.Class);
            Assert.Equal(weapon.Card.ATK + (combo ? 2 : 0), ((Weapon)weapon).AttackDamage);
        }

        [Fact]
        public void WillfulWatcher_DeathDestroysExactlyTopThreeCards()
        {
            Game g = FixtureGameBuilder.NewGame();
            var deck = CardPlayTestHelper.Deck(g.Player1, "CS2_168", "CS2_118", "CS2_119", "CS2_182");
            FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "TLC_621"));
            Assert.Same(deck[0], Assert.Single(g.Player1.DeckZone));
            Assert.All(deck.Skip(1), p => Assert.Contains(p, g.Player1.GraveyardZone));
        }

        [Fact]
        public void Nablya_CopiesOnlyDamagedMinionsAndGivesRush()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion damaged = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            damaged.Damage = 2;
            CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "TLC_624");
            Assert.Equal(4, g.Player1.BoardZone.Count);
            Minion copy = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == damaged.Card.Id && m != damaged);
            Assert.Equal(damaged.AttackDamage, copy.AttackDamage);
            Assert.Equal(damaged.Health, copy.Health);
            Assert.Equal(1, copy[GameTag.RUSH]);
            Assert.Equal(0, damaged[GameTag.RUSH]);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ManufacturingError_DrawsExactlyThreeWithConditionalDiscount(bool minion)
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, minion ? "CS2_182" : "CS2_032", "CS2_029", "CS2_023", "CS2_022");
            CardPlayTestHelper.PlayFromHand(g, "TOY_371");
            Assert.Equal(3, g.Player1.HandZone.Count);
            Assert.Single(g.Player1.DeckZone);
            Assert.All(g.Player1.HandZone, p => Assert.Equal(System.Math.Max(0, p.Card.Cost - (minion ? 0 : 3)), p.Cost));
        }

        [Fact]
        public void Colifero_DrawsMinionAndTransformsOtherFriendlyMinions()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182");
            CardPlayTestHelper.Board(g.Player1, "CS2_168");
            CardPlayTestHelper.Board(g.Player1, "CS2_118");
            CardPlayTestHelper.PlayFromHand(g, "TOY_703");
            Assert.Equal("CS2_182", Assert.Single(g.Player1.HandZone).Card.Id);
            Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "CS2_182"));
            Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "TOY_703");
        }

        [Fact]
        public void CardboardGolem_ExtendsHeldAuraForEachBattlecry()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Board(g.Player1, "CS2_182");
            IPlayable aura = CardPlayTestHelper.Hand(g, "WW_341");
            CardPlayTestHelper.PlayFromHand(g, "TOY_809");
            CardPlayTestHelper.PlayFromHand(g, "TOY_809");
            Minion recipient = g.Player1.BoardZone.First(m => !(m is SabberStoneCore.Model.Entities.Location));
            CardPlayTestHelper.Play(g, aura);
            Assert.True(g.Player1.AppliedEnchantments?.Any(e => e.Card.Id == "WW_341e" && e[GameTag.TAG_SCRIPT_DATA_NUM_1] == 5) == true);
            for (int i = 0; i < 4; i++)
            {
                CardPlayTestHelper.EndTurn(g);
                CardPlayTestHelper.EndTurn(g);
                Assert.Equal(recipient.Card.ATK + 2, recipient.AttackDamage);
            }
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(recipient.Card.ATK, recipient.AttackDamage);
        }

        [Fact]
        public void SpinelSpellstone_BuffsOnlyUndeadHeldInHand()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            Minion undead = (Minion)CardPlayTestHelper.Hand(g, "EX1_012");
            Minion other = (Minion)CardPlayTestHelper.Hand(g, "CS2_168");
            CardPlayTestHelper.PlayFromHand(g, "TOY_825");
            Assert.Equal(undead.Card.ATK + 1, undead.AttackDamage);
            Assert.Equal(undead.Card.Health + 1, undead.Health);
            Assert.Equal(other.Card.ATK, other.AttackDamage);
        }

        [Fact]
        public void FancyPackaging_OnlyOffersShieldedMinionsAndBuffsExactly()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion shielded = CardPlayTestHelper.Board(g.Player1, "EX1_008");
            Minion plain = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            IPlayable spell = CardPlayTestHelper.Hand(g, "TOY_881");
            Assert.Null(CardPlayTestHelper.PlayOption(g, spell, plain));
            int attack = shielded.AttackDamage, health = shielded.Health;
            CardPlayTestHelper.Play(g, spell, shielded);
            Assert.Equal(attack + 2, shielded.AttackDamage);
            Assert.Equal(health + 3, shielded.Health);
        }

        [Fact]
        public void MultiStrike_ExtraAttackCannotTargetHeroAndAttackExpires()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion one = CardPlayTestHelper.Board(g.Player2, "CS2_101t");
            Minion two = CardPlayTestHelper.Board(g.Player2, "CS2_101t");
            CardPlayTestHelper.PlayFromHand(g, "TSC_006");
            Assert.Equal(2, g.Player1.Hero.AttackDamage);
            CardPlayTestHelper.Attack(g, g.Player1.Hero, one);
            Assert.DoesNotContain(g.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && ReferenceEquals(o.Target, g.Player2.Hero));
            CardPlayTestHelper.Attack(g, g.Player1.Hero, two);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(0, g.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void SerpentWig_RepeatsOnlyAfterNagaWasPlayedWhileHeld()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            IPlayable wig = CardPlayTestHelper.Hand(g, "TSC_215");
            CardPlayTestHelper.PlayFromHand(g, "TSC_827");
            Minion naga = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            int attack = naga.AttackDamage, health = naga.Health;
            CardPlayTestHelper.Play(g, wig, naga);
            Assert.Equal(attack + 1, naga.AttackDamage);
            Assert.Equal(health + 2, naga.Health);
            Assert.Equal("TSC_215", Assert.Single(g.Player1.HandZone).Card.Id);
        }

        [Fact]
        public void LadyStheno_AttacksEnemyHeroWhenItHasLowestHealth()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion stheno = CardPlayTestHelper.Board(g.Player1, "TSC_218");
            CardPlayTestHelper.Board(g.Player2, "CS2_182");
            g.Player2.Hero.Damage = 29;
            CardPlayTestHelper.PlayFromHand(g, "GAME_005");
            Assert.Equal(PlayState.LOST, g.Player2.PlayState);
            Assert.Equal(stheno.Card.Health, stheno.Health);
        }

        [Fact]
        public void Bottomfeeder_DeathPlacesPermanentlyBuffedCopyAtBottom()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DRUID);
            var deck = CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_118");
            FixtureGameBuilder.Kill(g, CardPlayTestHelper.Board(g.Player1, "TSC_653"));
            Minion bottom = (Minion)g.Player1.DeckZone[0];
            Assert.Equal("TSC_653", bottom.Card.Id);
            Assert.Equal(3, bottom.AttackDamage);
            Assert.Equal(5, bottom.Health);
            Assert.Same(deck[1], g.Player1.DeckZone.TopCard);
        }

        [Fact]
        public void Hooktusk_SevenPreviousPiratesUnlockPlunder()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            for (int i = 0; i < 7; i++)
            {
                g.Player1.UsedMana = 0;
                FixtureGameBuilder.Kill(g, (Minion)CardPlayTestHelper.PlayFromHand(g, "CS2_146"));
            }
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "TSC_934");
            Assert.Equal(new[] { "TSC_934t", "TSC_934t2", "TSC_934t3" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).OrderBy(id => id));
            int before = g.Player1.HandZone.Count, enemy = g.Player2.DeckZone.Count;
            CardPlayTestHelper.Pick(g, 0);
            Assert.Equal(before + 5, g.Player1.HandZone.Count);
            Assert.Equal(enemy - 5, g.Player2.DeckZone.Count);
        }

        [Fact]
        public void ChainedGuardian_DiscountSurvivesPlaguesLeavingDeck()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            IPlayable guardian = CardPlayTestHelper.Hand(g, "TTN_459");
            CardPlayTestHelper.PlayFromHand(g, "TTN_454", g.Player2.Hero);
            Assert.Equal(9, guardian.Cost);
            foreach (IPlayable plague in g.Player2.DeckZone.Where(p => p.Card.Id.StartsWith("TTN_450t")).ToArray())
                g.Player2.DeckZone.Remove(plague);
            Assert.Equal(9, guardian.Cost);
        }
    }
}
