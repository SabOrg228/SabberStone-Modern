// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class PriestOfAnsheTest
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AV_335_RamTamer_BuffsAndGainsStealthOnlyWithSecret(bool secret)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            if (secret)
                CardPlayTestHelper.PlayFromHand(game, "EX1_610");

            Minion ram = FixtureGameBuilder.PlayMinion(game, "AV_335");

            Assert.Equal(secret ? (5, 4) : (4, 3), (ram.AttackDamage, ram.Health));
            Assert.Equal(secret, ram.HasStealth);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void BAR_062_LushwaterMurcenary_RequiresAnotherMurloc(bool anotherMurloc)
        {
            Game game = FixtureGameBuilder.NewGame();
            if (anotherMurloc)
                CardPlayTestHelper.Board(game.Player1, "CS2_168");

            Minion mercenary = FixtureGameBuilder.PlayMinion(game, "BAR_062");

            Assert.Equal(anotherMurloc ? (4, 3) : (3, 2), (mercenary.AttackDamage, mercenary.Health));
        }

        [Theory]
        [InlineData("BAR_313")]
        [InlineData("CORE_BAR_313")]
        public void PriestOfAnshe_CountsHealthRestoredToAMinion(string id)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion damaged = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            damaged.Damage = 2;
            CardPlayTestHelper.UseHeroPower(game, damaged);

            Minion priest = FixtureGameBuilder.PlayMinion(game, id);

            Assert.Equal((8, 8), (priest.AttackDamage, priest.Health));
        }

        [Fact]
        public void BT_488_SoulSplit_CopiesOnlyAFriendlyDemon()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion demon = CardPlayTestHelper.Board(game.Player1, "EX1_319");
            Minion nonDemon = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemyDemon = CardPlayTestHelper.Board(game.Player2, "EX1_319");
            IPlayable split = CardPlayTestHelper.Hand(game, "BT_488");

            Assert.Null(CardPlayTestHelper.PlayOption(game, split, nonDemon));
            Assert.Null(CardPlayTestHelper.PlayOption(game, split, enemyDemon));
            CardPlayTestHelper.Play(game, split, demon);

            Minion copy = Assert.Single(game.Player1.BoardZone, m => m.Id != demon.Id && m.Card == demon.Card);
            Assert.Equal((demon.AttackDamage, demon.Health), (copy.AttackDamage, copy.Health));
        }

        [Fact]
        public void BT_720_RuststeedRaider_LosesFourAttackWhenTheTurnEnds()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion raider = FixtureGameBuilder.PlayMinion(game, "BT_720");
            Assert.Equal(5, raider.AttackDamage);
            Assert.True(raider.HasTaunt);
            Assert.True(raider.IsRush);

            CardPlayTestHelper.EndTurn(game);

            Assert.Equal(1, raider.AttackDamage);
        }

        [Fact]
        public void DMF_116_NamelessOne_BecomesAFourFourBeforeSilencingTheOriginal()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_179");
            enemy.Damage = 2;
            IPlayable nameless = CardPlayTestHelper.PlayFromHand(game, "DMF_116", enemy);

            var copy = (Minion)game.IdEntityDic[nameless.Id];
            Assert.Equal(enemy.Card, copy.Card);
            Assert.Equal((4, 4), (copy.AttackDamage, copy.Health));
            Assert.True(copy.HasTaunt);
            Assert.True(enemy.IsSilenced);
            Assert.False(enemy.HasTaunt);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ETC_101_CowbellSoloist_OnlyTargetsAndDealsDamageWhenAlone(bool hasAlly)
        {
            Game game = FixtureGameBuilder.NewGame();
            if (hasAlly)
                CardPlayTestHelper.Board(game.Player1, "CS2_182");
            IPlayable soloist = CardPlayTestHelper.Hand(game, "ETC_101");
            Hero enemy = game.Player2.Hero;
            int before = enemy.Health;

            Assert.Equal(!hasAlly, CardPlayTestHelper.PlayOption(game, soloist, enemy) != null);
            CardPlayTestHelper.Play(game, soloist, hasAlly ? null : enemy);

            Assert.Equal(before - (hasAlly ? 0 : 2), enemy.Health);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void REV_900_ScuttlebuttGhoul_CopiesItselfOnlyWithSecret(bool secret)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            if (secret)
                CardPlayTestHelper.PlayFromHand(game, "EX1_287");

            FixtureGameBuilder.PlayMinion(game, "REV_900");

            Assert.Equal(secret ? 2 : 1, CardPlayTestHelper.Count(game.Player1.BoardZone, "REV_900"));
        }

        [Fact]
        public void RLK_122_TheScourge_FillsOnlyTheOpenSlotsWithUndead()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            Minion original = CardPlayTestHelper.Board(game.Player1, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "RLK_122");

            Assert.Equal(7, game.Player1.BoardZone.Count);
            Assert.Contains(original, game.Player1.BoardZone);
            Assert.All(game.Player1.BoardZone.Where(m => m != original), minion => Assert.True(minion.IsRace(Race.UNDEAD)));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void SCH_530_SorcerousSubstitute_RequiresSpellDamage(bool spellDamage)
        {
            Game game = FixtureGameBuilder.NewGame();
            if (spellDamage)
                CardPlayTestHelper.Board(game.Player1, "CS2_142");

            FixtureGameBuilder.PlayMinion(game, "SCH_530");

            Assert.Equal(spellDamage ? 2 : 1, CardPlayTestHelper.Count(game.Player1.BoardZone, "SCH_530"));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WON_052_BronzeDragonknight_CopiesItselfAtFiveAttack(bool buffed)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            IPlayable knight = CardPlayTestHelper.Hand(game, "WON_052");
            if (buffed)
            {
                CardPlayTestHelper.PlayFromHand(game, "CFM_305");
                CardPlayTestHelper.PlayFromHand(game, "CFM_305");
            }

            CardPlayTestHelper.Play(game, knight);

            Assert.Equal(buffed ? 2 : 1, CardPlayTestHelper.Count(game.Player1.BoardZone, "WON_052"));
            Assert.All(game.Player1.BoardZone, minion => Assert.Equal(buffed ? 5 : 3, minion.AttackDamage));
        }

        [Fact]
        public void WC_015_WaterMoccasin_PoisonOnlyWhileAlone()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion snake = FixtureGameBuilder.PlayMinion(game, "WC_015");
            Assert.True(snake.HasStealth);
            Assert.True(snake.Poisonous);

            Minion ally = FixtureGameBuilder.PlayMinion(game, "CS2_168");
            Assert.False(snake.Poisonous);
            FixtureGameBuilder.Kill(game, ally);

            Assert.True(snake.Poisonous);
        }

        [Fact]
        public void CATA_613_Survivalist_ImmuneOnlyWhileAlone()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion survivalist = FixtureGameBuilder.PlayMinion(game, "CATA_613");
            Assert.True(survivalist.IsImmune);

            Minion ally = FixtureGameBuilder.PlayMinion(game, "CS2_168");
            Assert.False(survivalist.IsImmune);
            CardPlayTestHelper.PassRound(game);
            FixtureGameBuilder.Kill(game, ally);

            Assert.True(survivalist.IsImmune);
        }

        [Fact]
        public void TSC_067_AmbassadorFaelin_AddsThreeColossalsBelowTheCurrentDeck()
        {
            Game game = FixtureGameBuilder.NewGame();
            IPlayable[] original = game.Player1.DeckZone.ToArray();

            FixtureGameBuilder.PlayMinion(game, "TSC_067");

            Assert.Equal(original, game.Player1.DeckZone.Skip(3).ToArray());
            Assert.All(game.Player1.DeckZone.Take(3), card => Assert.NotEmpty(card.Card.ColossalAppendages));
        }
    }
}
