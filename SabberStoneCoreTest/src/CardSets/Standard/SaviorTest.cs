// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class SaviorTest
    {
        [Fact]
        public void Savior_BuffsExistingAndFutureRecruitsAfterLosingShield()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
            Minion recruit = CardPlayTestHelper.Board(g.Player1, "CS2_101t");
            Minion savior = FixtureGameBuilder.PlayMinion(g, "MEND_801");
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, savior);
            Assert.False(savior.HasDivineShield);
            Assert.Equal(2, recruit.Health);
            CardPlayTestHelper.UseHeroPower(g);
            Assert.Equal(2, g.Player1.BoardZone.Last().Health);
            Assert.Equal(1, savior.Health);
        }

        [Theory]
        [InlineData(1, false)]
        [InlineData(2, true)]
        public void Bud_UsesOriginalDeckEntityWithoutDrawing(int branch, bool minion)
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Coin);
            IPlayable original = g.Player1.DeckZone.Single(p => (p.Card.Type == CardType.MINION) == minion);
            CardPlayTestHelper.PlayFromHand(g, "REV_311", chooseOne: branch);
            CardPlayTestHelper.Pick(g);
            Assert.DoesNotContain(original, g.Player1.DeckZone);
            Assert.Empty(g.Player1.HandZone);
            if (minion) Assert.Same(original, Assert.Single(g.Player1.BoardZone));
            else Assert.Equal(3, g.Player1.RemainingMana);
        }

        [Fact]
        public void Ghoul_InfectionSummonsAnotherGhoul()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion survivor = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
            Minion ghoul = FixtureGameBuilder.PlayMinion(g, "RLK_653");
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, ghoul);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, survivor);
            Assert.Equal("RLK_653", Assert.Single(g.Player1.BoardZone).Card.Id);
        }

        [Fact]
        public void Hope_BuffsBoardHandAndDeckAfterHeroAttacks()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            Minion board = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
            IPlayable hand = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
            IPlayable deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Raptor).Single();
            CardPlayTestHelper.PlayFromHand(g, "RLK_828");
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.Equal(5, board.AttackDamage);
            Assert.Equal(6, board.Health);
            Assert.Equal(3, hand[GameTag.ATK]);
            Assert.Equal(4, hand[GameTag.HEALTH]);
            Assert.Equal(4, deck[GameTag.ATK]);
            Assert.Equal(3, deck[GameTag.HEALTH]);
        }

        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 2)]
        public void MirrorDimension_ChecksHeldDragon(bool dragon, int count)
        {
            Game g = BoardAndWeaponFixture.NewGame();
            if (dragon) CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Dragon);
            CardPlayTestHelper.PlayFromHand(g, "TIME_006");
            Assert.Equal(count, g.Player1.BoardZone.Count);
            Assert.All(g.Player1.BoardZone, m => { Assert.Equal(0, m.AttackDamage); Assert.Equal(4, m.Health); Assert.True(m.HasTaunt); });
        }

        [Fact]
        public void Hope_DoesNotAffectDormantMinionOnBoard()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            Minion dormant = FixtureGameBuilder.PlayMinion(g, "TIME_063");
            CardPlayTestHelper.PlayFromHand(g, "RLK_828");
            CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
            Assert.True(dormant.Untouchable);
            Assert.Equal(8, dormant.AttackDamage);
            Assert.Equal(8, dormant.Health);
        }

        [Fact]
        public void Wo_DiscoversNatureSpellFromPastAfterSpell()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            FixtureGameBuilder.PlayMinion(g, "TIME_013");
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Coin);
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card => { Assert.Equal(CardType.SPELL, card.Type); Assert.Equal(4, card[GameTag.SPELL_SCHOOL]); Assert.DoesNotContain(card, Cards.AllStandard); });
            Card pick = CardPlayTestHelper.Pick(g).Card;
            Assert.Contains(g.Player1.HandZone, p => p.Card == pick);
        }

        [Fact]
        public void Chronogor_DrawsHighestAndGivesOpponentLowestFromOwnersDeck()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Croc);
            FixtureGameBuilder.PlayMinion(g, "TIME_032");
            Assert.Equal(new[] { BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Yeti }.OrderBy(x => x), g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
            Assert.Equal(new[] { BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Raider }.OrderBy(x => x), g.Player2.HandZone.Select(p => p.Card.Id).OrderBy(x => x));
            Assert.Equal(BoardAndWeaponFixture.Croc, Assert.Single(g.Player1.DeckZone).Card.Id);
        }

        [Fact]
        public void Chronogor_ForeignDrawWorksWithFullRecipientsDeckAndPreservesEntity()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.CoreHound);
            CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(BoardAndWeaponFixture.Yeti, 60).ToArray());
            FixtureGameBuilder.PlayMinion(g, "TIME_032");
            Assert.Equal(60, g.Player2.DeckZone.Count);
            Assert.Equal(2, g.Player2.NumCardsDrawnThisTurn);
            Assert.Contains(deck[0], g.Player2.HandZone);
            Assert.Contains(deck[1], g.Player2.HandZone);
            Assert.Same(g.Player2, deck[0].Controller);
            Assert.Empty(g.Player1.DeckZone);
            Assert.Equal(0, g.Player2.Hero.Damage);
        }

        [Fact]
        public void Chronogor_OverdrawBurnsForeignEntitiesInRecipientsGraveyardWithoutFatigue()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Wisp, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.CoreHound);
            CardPlayTestHelper.ClearDeck(g.Player2);
            for (int i = 0; i < 10; i++) CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti, g.Player2);
            FixtureGameBuilder.PlayMinion(g, "TIME_032");
            Assert.Equal(10, g.Player2.HandZone.Count);
            Assert.Contains(deck[0], g.Player2.GraveyardZone);
            Assert.Contains(deck[1], g.Player2.GraveyardZone);
            Assert.Same(g.Player2, deck[0].Controller);
            Assert.Equal(2, g.Player2.NumCardsDrawnThisTurn);
            Assert.Equal(0, g.Player2.Hero.Damage);
            Assert.Empty(g.Player1.DeckZone);
        }

        [Fact]
        public void Nozdormu_StartsDormantAndWakesOnFifthOwnerTurn()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion m = FixtureGameBuilder.PlayMinion(g, "TIME_063");
            Assert.True(m.Untouchable);
            for (int i = 0; i < 4; i++) { CardPlayTestHelper.PassRound(g); Assert.True(m.Untouchable); }
            CardPlayTestHelper.PassRound(g);
            Assert.False(m.Untouchable);
            Assert.Equal(8, m.AttackDamage);
            Assert.Equal(8, m.Health);
        }

        [Fact]
        public void Nozdormu_NewestExpansionHastensDormancyButOlderCardDoesNot()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion m = FixtureGameBuilder.PlayMinion(g, "TIME_063");
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Wisp);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "BE_193");
            for (int i = 0; i < 3; i++) { CardPlayTestHelper.PassRound(g); Assert.True(m.Untouchable); }
            CardPlayTestHelper.PassRound(g);
            Assert.False(m.Untouchable);
        }

        [Fact]
        public void Nozdormu_CloneProgressIsIndependentWithPreservedRandomState()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion original = FixtureGameBuilder.PlayMinion(g, "TIME_063");
            IPlayable newest = CardPlayTestHelper.Hand(g, "BE_193");
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(g.Hash(), clone.Hash());
            string before = g.Hash();
            CardPlayTestHelper.Play(clone, clone.IdEntityDic[newest.Id]);
            Assert.Equal(before, g.Hash());
            for (int i = 0; i < 4; i++) { CardPlayTestHelper.PassRound(g); CardPlayTestHelper.PassRound(clone); }
            Assert.True(original.Untouchable);
            Assert.False(((Minion)clone.IdEntityDic[original.Id]).Untouchable);
        }

        [Fact]
        public void Traveler_ShadowAttacksEnemyMinion()
        {
            Game g = BoardAndWeaponFixture.NewGame();
            Minion target = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
            Minion traveler = FixtureGameBuilder.PlayMinion(g, "TIME_434");
            CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, traveler);
            Assert.Equal(4, target.Damage);
            Assert.Empty(g.Player1.BoardZone);
        }

        [Fact]
        public void SlowMotion_AffectsOpponentHandAndNewCardsUntilNextTurnEnds()
        {
            Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            IPlayable enemy = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti, g.Player2);
            CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Croc);
            CardPlayTestHelper.PlayFromHand(g, "TIME_716");
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(5, enemy.Cost);
            CardPlayTestHelper.PlayFromHand(g, "CS2_023");
            IPlayable added = g.Player2.HandZone.Last();
            Assert.Equal(3, added.Cost);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(4, enemy.Cost);
            Assert.Equal(2, added.Cost);
        }
    }
}
