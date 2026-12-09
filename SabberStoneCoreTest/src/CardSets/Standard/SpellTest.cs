// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class SpellTest
    {
        [Fact]
        public void BAR_307_VoidFlayer_DealsOneDamagePerSpellInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.Hand(game, "CS2_023");
            CardPlayTestHelper.Hand(game, "CS2_168");

            FixtureGameBuilder.PlayMinion(game, "BAR_307");

            Assert.Equal(2, enemy.Damage);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void BAR_844_OutridersAxe_DrawsForAKillAndDoesNotDrawForANonlethalAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(game, "BAR_844");
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_168");
            IPlayable top = game.Player1.DeckZone.TopCard;

            CardPlayTestHelper.Attack(game, game.Player1.Hero, first);

            Assert.Same(top, Assert.Single(game.Player1.HandZone));
            CardPlayTestHelper.PassRound(game);
            int handCount = game.Player1.HandZone.Count;
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, second);
            Assert.Equal(handCount, game.Player1.HandZone.Count);
        }

        [Fact]
        public void FIR_955_EmberrootDestroyer_TriggersOnlyForDamageOnTheOwnersTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "FIR_955");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(3, enemy.Damage);

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            Assert.Equal(3, enemy.Damage);
        }

        [Fact]
        public void GDB_104_FelfireThrusters_DamagesTwoDifferentTargetsOnce()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion thrusters = FixtureGameBuilder.PlayMinion(game, "GDB_104");
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "GAME_005");

            Assert.Equal(thrusters.AttackDamage, first.Damage);
            Assert.Equal(thrusters.AttackDamage, second.Damage);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Equal(thrusters.AttackDamage, first.Damage);
            Assert.Equal(thrusters.AttackDamage, second.Damage);
        }

        [Fact]
        public void StarshipInheritsTheFelfireThrustersAndCloakfieldEffects()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            FixtureGameBuilder.PlayMinion(game, "GDB_104");
            FixtureGameBuilder.PlayMinion(game, "GDB_103");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "EX1_312");
            CardPlayTestHelper.PassRound(game);
            Game clone = game.Clone(resetRandomSeed: false);
            IPlayable intellect = CardPlayTestHelper.Hand(clone, "CS2_023");
            Assert.Equal(3, intellect.Cost);
            PlayerTask launch = Assert.Single(clone.Player1.Options(), option => option is LaunchStarshipTask);

            Assert.True(clone.Process(launch));

            Minion ship = Assert.Single(clone.Player1.BoardZone);
            Assert.True(ship.CantBeTargetedBySpells);
            Assert.Equal(2, intellect.Cost);
            Minion first = CardPlayTestHelper.Board(clone.Player2, "CS2_182");
            Minion second = CardPlayTestHelper.Board(clone.Player2, "CS2_182");
            CardPlayTestHelper.Play(clone, intellect);
            Assert.Equal(ship.AttackDamage, first.Damage);
            Assert.Equal(ship.AttackDamage, second.Damage);
            Assert.NotNull(StarshipMechanics.Construction(game.Player1));
        }

        [Fact]
        public void GDB_311_DeepSpaceCurator_AddsAMinionOfThePaidCostForFree()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "GDB_311");
            IPlayable intellect = CardPlayTestHelper.Hand(game, "CS2_023");
            CardPlayTestHelper.PlayFromHand(game, "EX1_608");
            Assert.Equal(2, intellect.Cost);
            int lastId = game.IdEntityDic.Values.Max(entity => entity.Id);

            CardPlayTestHelper.Play(game, intellect);

            IPlayable result = Assert.Single(game.Player1.HandZone, card => card.Id > lastId);
            Assert.Equal(2, result.Card.Cost);
            Assert.Equal(0, result.Cost);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Equal(3, game.Player1.HandZone.Count);
        }

        [Fact]
        public void GDB_442_Kure_HolySpellsKeepSpellburstAvailable()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion kure = FixtureGameBuilder.PlayMinion(game, "GDB_442");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "CS1_130", target);
            CardPlayTestHelper.PlayFromHand(game, "CS1_130", target);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");

            Minion[] summoned = game.Player1.BoardZone.Where(minion => minion != kure).ToArray();
            Assert.Equal(3, summoned.Length);
            Assert.All(summoned, minion => Assert.Equal(3, minion.Card.Cost));
            Assert.Equal(0, kure[GameTag.SPELLBURST]);
        }

        [Fact]
        public void LEG_RLK_710_RimefangSword_DiscountsOnlyASpellAfterAttacking()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.PlayFromHand(game, "LEG_RLK_710");
            IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");
            IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_182");

            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

            Assert.Equal(spell.Card.Cost - 1, spell.Cost);
            Assert.Equal(minion.Card.Cost, minion.Cost);
        }

        [Fact]
        public void RLK_541_Vexallus_DoublesArcaneAndLeavesFrostAtOneCast()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "RLK_541");

            CardPlayTestHelper.PlayFromHand(game, "EX1_277");
            Assert.Equal(24, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
            Assert.Equal(21, game.Player2.Hero.Health);
        }

        [Fact]
        public void RLK_910_ShadowSuffusion_CopiesItsDeathrattleThroughGameClone()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion original = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "RLK_910");
            Game copy = game.Clone(resetRandomSeed: false);

            FixtureGameBuilder.Kill(copy, (Minion)copy.IdEntityDic[original.Id]);

            Assert.Equal(27, copy.Player2.Hero.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.Contains(original, game.Player1.BoardZone);
        }

        [Fact]
        public void SCH_157_EnchantedCauldron_CastsOneSpellOfTheSameCost()
        {
            Game game = FixtureGameBuilder.NewGame(seed: 251953);
            FixtureGameBuilder.PlayMinion(game, "SCH_157");
            var resolved = new List<Card>();
            game.TriggerManager.SpellCastResolvedTrigger += entity => resolved.Add(entity.Card);

            IPlayable first = CardPlayTestHelper.PlayFromHand(game, "GAME_005");

            Assert.Equal(2, resolved.Count);
            Assert.Equal(first.Card, resolved[0]);
            Assert.Equal(0, resolved[1].Cost);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Equal(3, resolved.Count);
        }

        [Fact]
        public void SCH_706_Plagiarize_CopiesEveryCardPlayedOnTheOpponentsTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable secret = CardPlayTestHelper.PlayFromHand(game, "SCH_706");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");

            CardPlayTestHelper.EndTurn(game);

            Assert.Contains(secret, game.Player1.GraveyardZone);
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_168"));
            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
        }

        [Fact]
        public void SW_314_LightbringersHammer_OnlyAttacksMinionsAndHealsForDamage()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            game.Player1.Hero.Damage = 6;
            CardPlayTestHelper.PlayFromHand(game, "SW_314");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int weaponAttack = game.Player1.Hero.Weapon.AttackDamage;
            Assert.DoesNotContain(game.Player1.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK && option.Target == game.Player2.Hero);

            CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

            Assert.Equal(weaponAttack, enemy.Damage);
            Assert.Equal(24 + weaponAttack - enemy.AttackDamage, game.Player1.Hero.Health);
        }
    }
}
