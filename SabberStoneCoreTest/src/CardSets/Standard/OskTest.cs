// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class OskTest
    {
        public static TheoryData<string> Forms => new TheoryData<string>
        {
            "TLC_452t1", "TLC_452t2", "TLC_452t3", "TLC_452t4", "TLC_452t5", "TLC_452t6", "TLC_452t7", "TLC_452t8", "TLC_452t9",
            "TLC_452t13", "TLC_452t14", "TLC_452t15", "TLC_452t16", "TLC_452t17", "TLC_452t18", "TLC_452t19", "TLC_452t20", "TLC_452t21", "TLC_452t22", "TLC_452t23", "TLC_452t24",
            "TLC_452t26", "TLC_452t27", "TLC_452t28", "TLC_452t29", "TLC_452t30", "TLC_452t31", "TLC_452t32", "TLC_452t33", "TLC_452t34", "TLC_452t35"
        };

        [Fact]
        public void TLC_452_HandCardChangesToAFormAtTheStartOfItsTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Hand(game, "TLC_452");

            CardPlayTestHelper.PassRound(game);

            Assert.Contains(game.Player1.HandZone, card => card.Card.Id.StartsWith("TLC_452t"));
        }

        [Theory]
        [MemberData(nameof(Forms))]
        public void TLC_452_EachPrintedFormHasAPublicPlayPath(string formId)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion enemy = formId == "TLC_452t22" ? null : CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_172");
            Minion secondEnemy = null;
            IPlayable enemyHand = null;
            IPlayable handMinion = null;
            int initialCost = 0;
            if (formId == "TLC_452t8") game.Player1.Hero.Damage = 10;
            if (formId == "TLC_452t9") game.Player1.UsedMana = 2;
            if (formId == "TLC_452t15")
            {
                enemyHand = CardPlayTestHelper.Hand(game, "CS2_172", game.Player2);
                initialCost = enemyHand.Cost;
            }
            if (formId == "TLC_452t5") handMinion = CardPlayTestHelper.Hand(game, "CS2_172");
            if (formId == "TLC_452t18") CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
            if (formId == "TLC_452t7") CardPlayTestHelper.Deck(game.Player1, "CS2_172", "CS2_172", "CS2_172", "CS2_172", "CS2_172", "CS2_172", "CS2_172", "CS2_172", "CS2_172", "CS2_172");
            if (formId == "TLC_452t21" || formId == "TLC_452t34")
                secondEnemy = CardPlayTestHelper.Board(game.Player2, "CS2_172");
            if (formId == "TLC_452t19") CardPlayTestHelper.Board(game.Player2, "TTN_737");
            if (formId == "TLC_452t34")
            {
                enemy.AttackDamage = 2;
                enemy.Health = 5;
                secondEnemy.AttackDamage = 3;
                secondEnemy.Health = 5;
            }
            if (formId == "TLC_452t23") CardPlayTestHelper.Deck(game.Player1, "CS2_172");
            if (formId == "TLC_452t32") CardPlayTestHelper.Deck(game.Player1, "CS2_106");
            if (formId == "TLC_452t27")
            {
                game.Player1.Hero.Damage = 8;
                friendly.Damage = 1;
            }
            IPlayable form = CardPlayTestHelper.Hand(game, formId);

            PlayerTask option = game.Player1.Options().FirstOrDefault(candidate =>
                candidate.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(candidate.Source, form) &&
                ((formId == "TLC_452t1" || formId == "TLC_452t13" || formId == "TLC_452t26" || formId == "TLC_452t35" || formId == "TLC_452t19")
                    ? ReferenceEquals(candidate.Target, enemy)
                    : true));
            Assert.NotNull(option);
            if (formId == "TLC_452t19")
                Assert.DoesNotContain(form.ValidPlayTargets, target => target.Card[GameTag.TITAN] != 0);
            Assert.True(game.Process(option));

            switch (formId)
            {
                case "TLC_452t1":
                    Assert.True(enemy.IsDead);
                    Assert.Equal(5, ((Minion)form).Health - ((Minion)form).Card.Health);
                    Assert.Equal(5, game.Player1.Hero.Health - 30);
                    break;
                case "TLC_452t4":
                    Assert.NotNull(game.Player1.Choice);
                    IPlayable discovered = CardPlayTestHelper.Pick(game);
                    Assert.Equal(Math.Max(0, discovered.Card.Cost - 3), discovered.Cost);
                    break;
                case "TLC_452t2":
                    Assert.Equal(3, game.Player1.CurrentSpellPower);
                    break;
                case "TLC_452t5":
                    Assert.Equal(0, handMinion.Cost);
                    break;
                case "TLC_452t3":
                    Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "TTN_737t2"));
                    Assert.All(game.Player1.BoardZone.Where(minion => minion.Card.Id == "TTN_737t2"), minion =>
                    {
                        Assert.Equal(3, minion.AttackDamage);
                        Assert.Equal(3, minion.Health);
                        Assert.True(minion.HasTaunt);
                        Assert.True(minion[GameTag.REBORN] != 0);
                    });
                    break;
                case "TLC_452t6":
                    Assert.Equal(4, CardPlayTestHelper.Count(game.Player1.BoardZone, "TTN_862t4"));
                    Assert.All(game.Player1.BoardZone.Where(minion => minion.Card.Id == "TTN_862t4"), minion =>
                    {
                        Assert.Equal(2, minion.AttackDamage);
                        Assert.Equal(2, minion.Health);
                        Assert.True(minion.HasTaunt);
                    });
                    break;
                case "TLC_452t7":
                    Assert.Equal(10, game.Player1.HandZone.Count);
                    break;
                case "TLC_452t8":
                    Assert.Equal(0, game.Player1.Hero.Damage);
                    break;
                case "TLC_452t9":
                    Assert.Equal(0, game.Player1.UsedMana);
                    break;
                case "TLC_452t13":
                    Assert.Equal(5, enemy.Damage);
                    break;
                case "TLC_452t14":
                    Assert.Single(game.Player1.SecretZone);
                    Assert.True(game.Player1.SecretZone[0].Card.IsSecret);
                    Assert.Equal(CardClass.MAGE, game.Player1.SecretZone[0].Card.Class);
                    break;
                case "TLC_452t15":
                    Assert.Equal(initialCost + 1, enemyHand.Cost);
                    CardPlayTestHelper.PassRound(game);
                    Assert.Equal(initialCost, enemyHand.Cost);
                    break;
                case "TLC_452t16":
                    Assert.Equal(2, enemy.AttackDamage);
                    Assert.Equal(2, enemy.Health);
                    break;
                case "TLC_452t17":
                    Assert.Equal(5, friendly.AttackDamage);
                    Assert.Equal(4, friendly.Health);
                    break;
                case "TLC_452t18":
                    Assert.Contains(game.Player1.HandZone, card => card is Minion minion && card.Card.Id == "CS2_182" && card.Cost == 2 && minion.AttackDamage == 2 && minion.Health == 2);
                    break;
                case "TLC_452t19":
                    Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, "TTN_737"));
                    Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, "CS2_182"));
                    Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_182"));
                    Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "CS2_182" && minion.AttackDamage == enemy.AttackDamage + 2 && minion.Health == enemy.Health + 2);
                    break;
                case "TLC_452t20":
                    Assert.Contains(game.Player1.BoardZone, minion => minion != friendly && minion.Cost == 6 && minion.HasTaunt && minion.HasLifeSteal);
                    break;
                case "TLC_452t21":
                    Assert.NotNull(game.Player1.Choice);
                    CardPlayTestHelper.Pick(game);
                    Assert.NotNull(game.Player1.Choice);
                    CardPlayTestHelper.Pick(game);
                    Assert.DoesNotContain(game.Player2.BoardZone, minion => minion.Card.Id == "CS2_182" || minion.Card.Id == "CS2_172");
                    break;
                case "TLC_452t22":
                    Assert.Equal(8, ((Minion)form).AttackDamage);
                    Assert.Equal(7, ((Minion)form).Health);
                    Assert.Equal(4, game.Player2.Hero.Damage);
                    break;
                case "TLC_452t23":
                    Assert.Equal(7, ((Minion)form).AttackDamage);
                    Assert.Equal(8, ((Minion)form).Health);
                    Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_172");
                    break;
                case "TLC_452t24":
                    Assert.Equal(9, ((Minion)form).Health);
                    Assert.True(((Minion)form).CantBeTargetedBySpells);
                    break;
                case "TLC_452t26":
                    Assert.True(enemy.IsDead);
                    break;
                case "TLC_452t28":
                    Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "TTN_960t5"));
                    Assert.All(game.Player1.BoardZone.Where(minion => minion.Card.Id == "TTN_960t5"), minion =>
                    {
                        Assert.Equal(6, minion.AttackDamage);
                        Assert.Equal(6, minion.Health);
                    });
                    break;
                case "TLC_452t29":
                    Assert.DoesNotContain(game.Player1.BoardZone, minion => minion != form && minion.Card.Id == "CS2_172");
                    Assert.DoesNotContain(game.Player2.BoardZone, minion => minion.Card.Id == "CS2_182");
                    break;
                case "TLC_452t30":
                    Assert.Equal(5, game.Player1.Hero.Armor);
                    Assert.Equal(11, ((Minion)form).Health);
                    break;
                case "TLC_452t31":
                    Assert.Equal(5, game.Player1.Hero.AttackDamage);
                    Assert.Equal(11, ((Minion)form).AttackDamage);
                    break;
                case "TLC_452t32":
                    Assert.Equal(8, ((Minion)form).AttackDamage);
                    Assert.Equal(8, ((Minion)form).Health);
                    Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_106");
                    break;
                case "TLC_452t27":
                    Assert.Equal(3, enemy.Damage);
                    Assert.Equal(3, game.Player2.Hero.Damage);
                    Assert.Equal(0, friendly.Damage);
                    Assert.Equal(2, game.Player1.Hero.Damage);
                    break;
                case "TLC_452t33":
                    Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "YOG_514");
                    break;
                case "TLC_452t34":
                    Assert.Equal(6, enemy.Damage);
                    Assert.Equal(4, secondEnemy.Damage);
                    break;
                case "TLC_452t35":
                    Assert.Same(game.Player1, enemy.Controller);
                    break;
            }
        }

        [Fact]
        public void TLC_452t2_NextSpellReceivesThePrintedCostAndSpellDamageBonus()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "TLC_452t2");
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", enemy);

            Assert.Equal(4, enemy.Damage);
        }

        [Fact]
        public void TLC_452t1_DestroyedMinionHealthIsGainedByTheFormAndHero()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.Damage = 1;
            IPlayable form = CardPlayTestHelper.Hand(game, "TLC_452t1");
            int health = enemy.Health;

            PlayerTask option = game.Player1.Options().First(candidate =>
                candidate.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(candidate.Source, form) && ReferenceEquals(candidate.Target, enemy));
            Assert.True(game.Process(option));

            Minion played = Assert.IsType<Minion>(form);
            Assert.Equal(health, played.Health - played.Card.Health);
            Assert.Equal(health, game.Player1.Hero.Health - 30);
        }
    }
}
