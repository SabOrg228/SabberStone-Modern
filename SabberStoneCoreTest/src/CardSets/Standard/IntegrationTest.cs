// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class IntegrationTest
    {
        [Fact]
        public void Archaedas_BurnedDiscoverTransformsWithinTheGraveyard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Board(game.Player1, "JAIL_407");
            for (int i = 0; i < 9; i++)
                CardPlayTestHelper.Hand(game, "CS2_231");
            CardPlayTestHelper.PlayFromHand(game, "BE_055");
            Assert.Equal(10, game.Player1.HandZone.Count);
            Card spell = CardPlayTestHelper.ChoiceCards(game)[0];
            IPlayable picked = CardPlayTestHelper.Pick(game);
            Weapon weapon = Assert.IsType<Weapon>(game.IdEntityDic[picked.Id]);
            Assert.Same(game.Player1.GraveyardZone, weapon.Zone);
            Assert.Same(weapon, Assert.Single(game.Player1.GraveyardZone, p => p.Id == picked.Id));
            Assert.Equal("BE_055t", weapon.Card.Id);
            Assert.Equal(spell.Cost, weapon.Cost);
            Assert.Equal(10, game.Player1.HandZone.Count);
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "BE_055t");
        }

        [Fact]
        public void TTN_466_DamageAbsorbedByHeroArmorStillGrantsTheFullArmor()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion minotaur = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_466");
            CardPlayTestHelper.PassRound(game);
            game.Player2.Hero.Armor = 5;
            CardPlayTestHelper.Attack(game, minotaur, game.Player2.Hero);
            Assert.Equal(5, game.Player1.Hero.Armor);
            Assert.Equal(0, game.Player2.Hero.Armor);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void VAC_924_EquipsThePhysicalDeckWeaponWithItsModifiedAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Board(game.Player1, "NEW1_018");
            Weapon weapon = (Weapon)CardPlayTestHelper.Deck(game.Player1, "CS2_082")[0];
            weapon.AttackDamage = 5;
            CardPlayTestHelper.PlayFromHand(game, "VAC_924");
            Assert.Same(weapon, game.Player1.Hero.Weapon);
            Assert.Equal(5, game.Player1.Hero.Weapon.AttackDamage);
            Assert.Empty(game.Player1.DeckZone);
        }

        [Fact]
        public void VAC_416_UsesTheDestroyedMinionsAttackWithItsNativeSpellDamageImmunity()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Board(game.Player1, "EX1_284");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Assert.Equal(1, game.Player1.CurrentSpellPower);
            CardPlayTestHelper.PlayFromHand(game, "VAC_416", target);
            Assert.Contains(target, game.Player2.GraveyardZone);
            Assert.Equal(26, game.Player2.Hero.Health);
        }

        [Fact]
        public void VAC_941_ReplacesNonWarlockCardsInTheDeckAndPreservesExistingWarlockCards()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable kept = CardPlayTestHelper.Hand(game, "EX1_319");
            IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029", "EX1_319").ToArray();
            CardPlayTestHelper.PlayFromHand(game, "VAC_941");
            Assert.All(game.Player1.DeckZone, card => Assert.True(Cards.IsClassCard(card.Card, CardClass.WARLOCK)));
            Assert.Same(kept, Assert.Single(game.Player1.HandZone));
            Assert.Equal("EX1_319", kept.Card.Id);
            Assert.Equal(1, kept.Cost);
            Assert.Equal("EX1_319", deck[2].Card.Id);
            Assert.Equal(1, deck[2].Cost);
            foreach (int id in deck.Take(2).Select(card => card.Id))
            {
                IPlayable changed = game.IdEntityDic[id];
                Assert.Equal(System.Math.Max(0, changed.Card.Cost - 1), changed.Cost);
            }
        }

        [Fact]
        public void TTN_090_LocationCanChooseEitherHeroAsACharacter()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable prison = CardPlayTestHelper.PlayFromHand(game, "TTN_090");
            Assert.Contains(game.Player1.Options(), option => option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == prison && option.Target == game.Player1.Hero);
            Assert.Contains(game.Player1.Options(), option => option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                option.Source == prison && option.Target == game.Player2.Hero);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void VAC_920_AttackGainedInHandOrAfterSilenceDoesNotDiscountCards(bool silenced)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            IPlayable ace = silenced ? CardPlayTestHelper.PlayFromHand(game, "VAC_920") : CardPlayTestHelper.Hand(game, "VAC_920");
            if (silenced) CardPlayTestHelper.PlayFromHand(game, "EX1_332", (Minion)ace);
            IPlayable expensive = CardPlayTestHelper.Hand(game, "CS2_032");
            int before = expensive.Cost;
            CardPlayTestHelper.PlayFromHand(game, "YOG_505");
            Assert.Equal(before, expensive.Cost);
        }

        [Fact]
        public void TSC_829_DiscountCountsManaPaidAfterSpellDiscounts()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            game.Player1.BaseMana = 20;
            IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "EX1_608");
            int manaBeforeSpell = game.Player1.UsedMana;
            Assert.Equal(3, fireball.Cost);
            CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
            Assert.Equal(manaBeforeSpell + 3, game.Player1.UsedMana);
            IPlayable giant = CardPlayTestHelper.Hand(game, "TSC_829");

            Assert.Equal(17, giant.Cost);
        }

        [Fact]
        public void TTN_079_ExcessDamageStillHitsTheHeroWhenRetaliationKillsTheAttacker()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_171");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "CS1_042");
            CardPlayTestHelper.PlayFromHand(game, "TTN_079", attacker);
            Assert.Equal(3, attacker.AttackDamage);
            Assert.Equal(2, defender.Health);

            CardPlayTestHelper.Attack(game, attacker, defender);

            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Contains(attacker, game.Player1.GraveyardZone);
            Assert.Contains(defender, game.Player2.GraveyardZone);
        }

        [Fact]
        public void TTN_079_DivineShieldPreventsExcessDamage()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "EX1_008");
            CardPlayTestHelper.PlayFromHand(game, "TTN_079", attacker);

            CardPlayTestHelper.Attack(game, attacker, defender);

            Assert.False(defender.HasDivineShield);
            Assert.Equal(defender.Card.Health, defender.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void TTN_079_DamageLimitRestrictsTheExcessToDamageActuallyDealt()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_168");
            CardPlayTestHelper.Board(game.Player2, "TTN_858").HasTaunt = false;
            CardPlayTestHelper.PlayFromHand(game, "TTN_079", attacker);

            CardPlayTestHelper.Attack(game, attacker, defender);

            Assert.Equal(29, game.Player2.Hero.Health);
            Assert.Contains(defender, game.Player2.GraveyardZone);
        }

        [Fact]
        public void TTN_079_SilenceRemovesBothTheBonusAndTheExcessDamageEffect()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "TTN_079", attacker);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", attacker);

            CardPlayTestHelper.Attack(game, attacker, defender);

            Assert.Equal(4, attacker.AttackDamage);
            Assert.Equal(30, game.Player2.Hero.Health);
        }

        [Fact]
        public void TTN_079_ClonedEnchantmentKeepsExcessDamageAndIsolatesTheOriginal()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion defender = CardPlayTestHelper.Board(game.Player2, "CS1_042");
            CardPlayTestHelper.PlayFromHand(game, "TTN_079", attacker);
            Game clone = game.Clone(resetRandomSeed: false);
            Minion copy = clone.Player1.BoardZone.Single(m => m.Id == attacker.Id);
            Minion targetCopy = clone.Player2.BoardZone.Single(m => m.Id == defender.Id);

            CardPlayTestHelper.Attack(clone, copy, targetCopy);

            Assert.Equal(26, clone.Player2.Hero.Health);
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.Equal(0, attacker.NumAttacksThisTurn);
            Assert.Contains(defender, game.Player2.BoardZone);
        }
    }
}
