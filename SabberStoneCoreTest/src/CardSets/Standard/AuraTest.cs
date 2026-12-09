// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class AuraTest
    {
        [Fact]
        public void BAR_537_RazormaneBattleguard_DiscountsOnlyTheFirstTauntEachTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(game, "BAR_537");
            IPlayable first = CardPlayTestHelper.Hand(game, "CS2_179");
            IPlayable second = CardPlayTestHelper.Hand(game, "CS2_179");
            Assert.Equal(2, first.Cost);

            CardPlayTestHelper.Play(game, first);

            Assert.Equal(4, second.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(2, second.Cost);
        }

        [Fact]
        public void BAR_545_ArcaneLuminary_DiscountsGeneratedCardsWithFloorOne()
        {
            Game game = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            IPlayable fromDeck = game.Player1.HandZone[0];
            int deckCost = fromDeck.Cost;
            FixtureGameBuilder.PlayMinion(game, "BAR_545");

            IPlayable generated = CardPlayTestHelper.Hand(game, "CS2_182");
            IPlayable cheap = CardPlayTestHelper.Hand(game, "EX1_277");
            IPlayable coin = CardPlayTestHelper.Hand(game, "GAME_005");

            Assert.Equal(deckCost, fromDeck.Cost);
            Assert.Equal(2, generated.Cost);
            Assert.Equal(1, cheap.Cost);
            Assert.Equal(0, coin.Cost);
        }

        [Fact]
        public void BT_781_BulwarkOfAzzinoth_LosesDurabilityInsteadOfHeroHealth()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "BT_781");
            CardPlayTestHelper.EndTurn(game);

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);

            Assert.Equal(30, game.Player1.Hero.Health);
            Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void DMF_102_GameMaster_SetsTheFirstSecretToOneEachTurn()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.PlayMinion(game, "DMF_102");
            IPlayable first = CardPlayTestHelper.Hand(game, "EX1_287");
            IPlayable second = CardPlayTestHelper.Hand(game, "EX1_289");
            Assert.Equal(1, first.Cost);

            CardPlayTestHelper.Play(game, first);

            Assert.Equal(3, second.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(1, second.Cost);
        }

        [Fact]
        public void DMF_708_InaraStormcrash_GrantsTwoAttackAndTwoAttacksOnOwnTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            FixtureGameBuilder.PlayMinion(game, "DMF_708");
            Assert.Equal(2, game.Player1.Hero.AttackDamage);

            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

            Assert.Equal(26, game.Player2.Hero.Health);
            CardPlayTestHelper.EndTurn(game);
            Assert.False(game.Player1.Hero.HasWindfury);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void ETC_398_EyeOfShadow_HeroAttackHealsForItsDamage()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            game.Player1.Hero.Damage = 5;
            FixtureGameBuilder.PlayMinion(game, "ETC_398");
            CardPlayTestHelper.UseHeroPower(game);

            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

            Assert.Equal(26, game.Player1.Hero.Health);
            Assert.Equal(29, game.Player2.Hero.Health);
        }

        [Fact]
        public void GDB_103_ShatariCloakfield_DiscountsFirstSpellEachTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion piece = FixtureGameBuilder.PlayMinion(game, "GDB_103");
            IPlayable first = CardPlayTestHelper.Hand(game, "CS2_023");
            IPlayable second = CardPlayTestHelper.Hand(game, "CS2_023");
            Assert.Equal(2, first.Cost);
            Assert.True(piece.CantBeTargetedBySpells);

            CardPlayTestHelper.Play(game, first);

            Assert.Equal(3, second.Cost);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(2, second.Cost);
        }

        [Fact]
        public void LEG_RLK_115_RepulsiveGargantuan_BlocksHealForBothEnemyCharacters()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
            Minion ally = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            ally.Damage = 2;
            game.Player2.Hero.Damage = 2;
            Minion gargantuan = FixtureGameBuilder.PlayMinion(game, "LEG_RLK_115");
            CardPlayTestHelper.EndTurn(game);

            CardPlayTestHelper.UseHeroPower(game, ally);
            CardPlayTestHelper.PlayFromHand(game, "CS1_130", gargantuan);

            Assert.Equal(2, ally.Damage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_117", game.Player2.Hero);
            Assert.Equal(2, game.Player2.Hero.Damage);
        }

        [Fact]
        public void REV_014_RedHerring_GrantsStealthOnlyToOtherKindsOfMinions()
        {
            Game game = FixtureGameBuilder.NewGame();
            Minion first = FixtureGameBuilder.PlayMinion(game, "REV_014");
            Minion ally = FixtureGameBuilder.PlayMinion(game, "CS2_168");

            Assert.True(ally.HasStealth);
            Assert.False(first.HasStealth);
            FixtureGameBuilder.Kill(game, first);
            Assert.False(ally.HasStealth);
        }

        [Fact]
        public void SCH_519_VulperaToxinblade_BuffsAnEquippedWeaponWhileAlive()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.UseHeroPower(game);
            Minion vulpera = FixtureGameBuilder.PlayMinion(game, "SCH_519");
            Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);

            FixtureGameBuilder.Kill(game, vulpera);

            Assert.Equal(1, game.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void SCH_538_AceHunterKreen_ProtectsOtherAttackersFromRetaliation()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            FixtureGameBuilder.PlayMinion(game, "SCH_538");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.Attack(game, attacker, target);

            Assert.Equal(0, attacker.Damage);
            Assert.Equal(4, target.Damage);
            Assert.False(attacker.IsImmune);
        }

        [Fact]
        public void TOY_102_Footman_ProtectsOnlyAdjacentAttackers()
        {
            Game game = FixtureGameBuilder.NewGame();
            FixtureGameBuilder.PlayMinion(game, "TOY_102");
            Minion adjacent = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion distant = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.Attack(game, adjacent, first);
            CardPlayTestHelper.Attack(game, distant, second);

            Assert.Equal(0, adjacent.Damage);
            Assert.Equal(4, distant.Damage);
        }

        [Fact]
        public void WW_003_BountyBoard_DiscountsMatchingCardsOnlyOnce()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable legendary = CardPlayTestHelper.Hand(game, "EX1_116");
            IPlayable tradeable = CardPlayTestHelper.Hand(game, "SW_072");
            IPlayable ordinary = CardPlayTestHelper.Hand(game, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "WW_003");

            Assert.Equal(legendary.Card.Cost - 1, legendary.Cost);
            Assert.Equal(tradeable.Card.Cost - 1, tradeable.Cost);
            Assert.Equal(ordinary.Card.Cost, ordinary.Cost);
        }
    }
}
