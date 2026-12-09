// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class WingCommanderMulverickSpecialTest
    {
        [Fact]
        public void AV_293_Mulverick_GrantsWyvernsForExactLethalOnly()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            FixtureGameBuilder.PlayMinion(game, "AV_293");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion exact = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            exact.Damage = 1;
            CardPlayTestHelper.Attack(game, attacker, exact);

            Minion wyvern = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "AV_293t");
            Assert.Equal((2, 2), (wyvern.AttackDamage, wyvern.Health));
            Assert.True(wyvern.IsRush);
            Minion overkill = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            CardPlayTestHelper.Attack(game, wyvern, overkill);
            Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "AV_293t");
        }

        [Theory]
        [InlineData(0, 2)]
        [InlineData(2, 4)]
        [InlineData(4, 8)]
        public void CATA_151_Azshara_GrantsWindfuryAndHeraldScaledTentacleAttack(int heralds, int attack)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            game.Player1[GameTag.HERALD_COLOSSAL_AMOUNT] = heralds;
            FixtureGameBuilder.PlayMinion(game, "CATA_151");

            Assert.Equal(3, game.Player1.BoardZone.Count);
            Assert.Equal(attack, game.Player1.Hero.AttackDamage);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(30 - 2 * attack, game.Player2.Hero.Health);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
            Assert.True(game.Player1.Hero.HasWindfury);
        }

        [Fact]
        public void DAL_573_Rhyssa_ResolvesASecretTwiceAndConsumesItOnce()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "DAL_573");
            IPlayable secret = CardPlayTestHelper.PlayFromHand(game, "EX1_132");
            CardPlayTestHelper.EndTurn(game);

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);

            Assert.Equal(24, game.Player1.Hero.Health);
            Assert.Equal(18, game.Player2.Hero.Health);
            Assert.Empty(game.Player1.SecretZone);
            Assert.Same(secret, Assert.Single(game.Player1.GraveyardZone));
        }

        [Fact]
        public void DAL_573_Rhyssa_DoublesMisdirectionThatReadsTheStack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "DAL_573");
            IPlayable secret = CardPlayTestHelper.PlayFromHand(game, "EX1_533");
            Minion attacker = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.EndTurn(game);

            CardPlayTestHelper.Attack(game, attacker, game.Player1.Hero);

            Assert.Empty(game.Player1.SecretZone);
            Assert.Same(secret, Assert.Single(game.Player1.GraveyardZone));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DRG_306_EnvoyOfLazul_ShowsOneHandCardAndTwoDeckCards(bool correct)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player2, "CS2_168", "CS2_182");
            IPlayable actual = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
            FixtureGameBuilder.PlayMinion(game, "DRG_306");

            Card[] shown = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(new[] { "CS2_029", "CS2_168", "CS2_182" }, shown.Select(card => card.Id).OrderBy(id => id));
            int index = System.Array.FindIndex(shown, card => (card == actual.Card) == correct);
            CardPlayTestHelper.Pick(game, index);

            Assert.Equal(correct ? 1 : 0, game.Player1.HandZone.Count);
            Assert.Equal(correct ? 1 : 0, CardPlayTestHelper.Count(game.Player1.HandZone, actual.Card.Id));
            Assert.Contains(actual, game.Player2.HandZone);
        }

        [Fact]
        public void DRG_306_EnvoyOfLazul_CopiesTheChosenHandBuffInAClone()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.PALADIN);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
            CardPlayTestHelper.PlayFromHand(game, "CFM_305");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Deck(game.Player2, "CS2_168", "CS2_231");
            FixtureGameBuilder.PlayMinion(game, "DRG_306");
            Game clone = game.Clone(resetRandomSeed: false);

            int index = System.Array.FindIndex(CardPlayTestHelper.ChoiceCards(clone), card => card.Id == "CS2_182");
            CardPlayTestHelper.Pick(clone, index);

            Minion copy = Assert.IsType<Minion>(Assert.Single(clone.Player1.HandZone));
            Assert.Equal((5, 6), (copy.AttackDamage, copy.Health));
            Assert.Empty(game.Player1.HandZone);
        }

        [Fact]
        public void JAM_015_RemixedTuningFork_ChangesFormAndResolvesThatFormsEffect()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182", "JAM_015");
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            IPlayable first = Assert.Single(game.Player1.HandZone, card => card is Weapon);
            Assert.StartsWith("JAM_015t", first.Card.Id);
            string firstForm = first.Card.Id;
            CardPlayTestHelper.PassRound(game);
            IPlayable next = game.IdEntityDic[first.Id];
            Assert.StartsWith("JAM_015t", next.Card.Id);
            Assert.NotEqual(firstForm, next.Card.Id);

            CardPlayTestHelper.Play(game, next);

            switch (next.Card.Id)
            {
                case "JAM_015t":
                    Assert.Equal(4, game.Player1.Hero.Weapon.AttackDamage);
                    break;
                case "JAM_015t2":
                    Assert.Equal(5, game.Player1.Hero.Armor);
                    break;
                case "JAM_015t3":
                    Minion adjacent = CardPlayTestHelper.Board(game.Player2, "CS2_182");
                    Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_182");
                    CardPlayTestHelper.Attack(game, game.Player1.Hero, defender);
                    Assert.Equal(2, adjacent.Damage);
                    break;
                default:
                    Assert.Equal("JAM_015t4", next.Card.Id);
                    Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
                    Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.Taunt));
                    break;
            }
        }

        [Fact]
        public void TIME_852_AzureDragonBundle_DiscountsDoublesAndResummons()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Assert.Equal(new[] { "TIME_852t1", "TIME_852t3" }, DeckRules.Bundle(Cards.FromId("TIME_852")).Select(card => card.Id));
            FixtureGameBuilder.PlayMinion(game, "TIME_852");
            IPlayable missiles = CardPlayTestHelper.Hand(game, "EX1_277");
            Assert.Equal(1, missiles.Cost);
            Minion malygos = FixtureGameBuilder.PlayMinion(game, "TIME_852t1");
            Assert.Equal(0, missiles.Cost);

            CardPlayTestHelper.Play(game, missiles);
            Assert.Equal(24, game.Player2.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            FixtureGameBuilder.Kill(game, malygos);
            CardPlayTestHelper.PlayFromHand(game, "TIME_852t3");
            Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "TIME_852t1");
        }

        [Fact]
        public void TSC_635_RadianceOfAzshara_UsesTheThreeSchoolsSeparately()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            IPlayable nature = CardPlayTestHelper.Hand(game, "EX1_238");
            FixtureGameBuilder.PlayMinion(game, "TSC_635");
            Assert.Equal(nature.Card.Cost - 1, nature.Cost);

            CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
            Assert.Equal(3, game.Player1.Hero.Armor);
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            Assert.Equal(19, game.Player2.Hero.Health);
            Assert.Equal(3, game.Player1.Hero.Armor);
        }

        [Fact]
        public void TSC_959_Zaqul_CurseTicksForTwoTurnsAndHealsItsGiver()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            game.Player1.Hero.Damage = 6;
            FixtureGameBuilder.PlayMinion(game, "TSC_959");
            Assert.Single(game.Player2.HandZone, card => card.Card.Id == "TSC_955t");

            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Equal(25, game.Player1.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(28, game.Player2.Hero.Health);
            Assert.Equal(26, game.Player1.Hero.Health);
            CardPlayTestHelper.PassRound(game);
            Assert.DoesNotContain(game.Player2.HandZone, card => card.Card.Id == "TSC_955t");
            Assert.Equal(28, game.Player2.Hero.Health);
        }
    }
}
