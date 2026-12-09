// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class HandTest
    {
        [Fact]
        public void Zakajz_ChangesCostsInHandAndDeck()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK, CardClass.MAGE);
            IPlayable handMinion = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            IPlayable handSpell = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball);
            IPlayable deckMinion = game.Player1.DeckZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Yeti);
            IPlayable deckSpell = game.Player1.DeckZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Fireball);
            FixtureGameBuilder.PlayMinion(game, "BE_728");
            Assert.Equal((3, 5, 3, 5), (handMinion.Cost, handSpell.Cost, deckMinion.Cost, deckSpell.Cost));
            Game clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PassRound(clone);
            Assert.Equal(5, clone.Player1.HandZone.Single(p => p.Card.Id == BoardAndWeaponFixture.Fireball && p.Zone.Type == Zone.HAND && p.Id == deckSpell.Id).Cost);
            Assert.Equal(2, game.Player1.DeckZone.Count);
        }
        [Fact]
        public void HumbleJudgment_SetsOnlyDrawnMinionsStats()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN, CardClass.MAGE);
            Minion existing = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.CoreHound);
            CardPlayTestHelper.PlayFromHand(game, "BE_154");
            Assert.Equal((4, 5), (existing.AttackDamage, existing.Health));
            Assert.Equal(4, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone.OfType<Minion>().Where(m => m != existing), m => Assert.Equal((2, 2), (m.AttackDamage, m.Health)));
        }

        [Fact]
        public void UnknowableOne_SetsOnlyComboMinionsInHand()
        {
            Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
            Minion combo = (Minion)CardPlayTestHelper.Hand(game, "EX1_134");
            Minion ordinary = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            FixtureGameBuilder.PlayMinion(game, "BE_725");
            Assert.Equal((6, 6), (combo.AttackDamage, combo.Health));
            Assert.Equal((4, 5), (ordinary.AttackDamage, ordinary.Health));
        }
    }
}
