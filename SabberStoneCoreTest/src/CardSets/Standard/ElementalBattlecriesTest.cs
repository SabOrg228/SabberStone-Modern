// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class ElementalBattlecriesTest
    {
        [Theory]
        [InlineData("WW_428")]
        [InlineData("YOD_007")]
        public void ElementalBattlecries_RequireAnElementalPlayedOnThePreviousTurn(string id)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, id);
            Assert.Null(game.Player1.Choice);
            Assert.Single(game.Player1.BoardZone);
        }

        [Fact]
        public void WW_428_DiscoversAnElementalFromTheFullPastPool()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "CS2_033");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.PlayFromHand(game, "WW_428");
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            var standard = Cards.AllStandard.Select(c => c.Id).ToHashSet();
            Assert.All(choices, card =>
            {
                Assert.True(card.IsRace(Race.ELEMENTAL));
                Assert.DoesNotContain(card.Id, standard);
            });
            CardPlayTestHelper.Pick(game);
            Assert.Single(game.Player1.HandZone);
        }

        [Fact]
        public void WW_429_DrawsAnElementalAndSplitsCostAttackAndHealthRoundingUp()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_033");
            CardPlayTestHelper.PlayFromHand(game, "WW_429");
            IPlayable[] halves = game.Player1.HandZone.Where(p => p.Card.Id == "CS2_033").ToArray();
            Assert.Equal(2, halves.Length);
            Assert.All(halves, half =>
            {
                Assert.Equal(2, half.Cost);
                Assert.Equal(2, ((Minion)half).AttackDamage);
                Assert.Equal(3, ((Minion)half).Health);
                Assert.True(((Minion)half).Card.Freeze);
            });
            Assert.Single(game.Player1.DeckZone);
            CardPlayTestHelper.Play(game, halves[0]);
            Assert.Equal(2, ((Minion)halves[0]).AttackDamage);
            Assert.Equal(3, ((Minion)halves[0]).Health);
        }

        [Fact]
        public void YOD_004_AddsAMechWhenAFriendlyMechDies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.PlayFromHand(game, "YOD_004");
            Minion mech = CardPlayTestHelper.Board(game.Player1, "GVG_085");
            FixtureGameBuilder.Kill(game, mech);
            IPlayable reward = Assert.Single(game.Player1.HandZone);
            Assert.True(reward.Card.IsRace(Race.MECHANICAL));
            Assert.True(reward.Card.Collectible);
        }

        [Fact]
        public void YOD_007_SummonsACopyAfterAnElementalWasPlayedLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "CS2_033");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.PlayFromHand(game, "YOD_007");
            Minion[] copies = game.Player1.BoardZone.Where(p => p.Card.Id == "YOD_007").ToArray();
            Assert.Equal(2, copies.Length);
            Assert.All(copies, copy =>
            {
                Assert.Equal(7, copy.AttackDamage);
                Assert.Equal(6, copy.Health);
            });
        }

        [Fact]
        public void YOD_015_DiscoversThenSummonsTheMinionWithThreeExtraHealth()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "YOD_015");
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card =>
            {
                Assert.Equal(CardType.MINION, card.Type);
                Assert.Equal(2, card.Cost);
            });
            CardPlayTestHelper.Pick(game);
            Minion summoned = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(choices[0].Id, summoned.Card.Id);
            Assert.Equal(choices[0].Health + 3, summoned.BaseHealth);
            Assert.Empty(game.Player1.HandZone);
        }

        [Fact]
        public void YOD_024_DamageSummonsABoomBotEvenWhenTheDamageKillsTheWrangler()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion wrangler = (Minion)CardPlayTestHelper.PlayFromHand(game, "YOD_024");
            CardPlayTestHelper.PlayFromHand(game, "CS2_024", wrangler);
            Minion bot = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("GVG_110t", bot.Card.Id);
            Assert.Equal(1, bot.AttackDamage);
            Assert.Equal(1, bot.Health);
            Assert.Contains(wrangler, game.Player1.GraveyardZone);
        }

        [Fact]
        public void YOG_505_BuffsFriendlyMinionsInAllThreeZones()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion board = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion hand = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");
            Minion deck = (Minion)CardPlayTestHelper.Deck(game.Player1, "CS2_182")[0];
            CardPlayTestHelper.PlayFromHand(game, "YOG_505");
            Assert.Equal(5, board.AttackDamage);
            Assert.Equal(5, hand.AttackDamage);
            Assert.Equal(5, deck.AttackDamage);
            Assert.Equal(4, enemy.AttackDamage);
            Assert.Equal(3, spell.Cost);
            CardPlayTestHelper.Play(game, hand);
            Assert.Equal(5, hand.AttackDamage);
        }

        [Theory]
        [InlineData(4, 1, 4)]
        [InlineData(5, 2, 0)]
        public void YOG_513_BuffsTheUndeadAndCopiesItOnlyWithFiveCorpses(int corpses, int count, int remaining)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            game.Player1[GameTag.CORPSES] = corpses;
            CardPlayTestHelper.PlayFromHand(game, "YOG_513", target);
            Assert.Equal(count, game.Player1.BoardZone.Count);
            Assert.Equal(remaining, game.Player1.Corpses);
            Assert.All(game.Player1.BoardZone, minion =>
            {
                Assert.Equal(target.Card.ATK + 2, minion.AttackDamage);
                Assert.Equal(target.Card.Health + 2, minion.Health);
            });
        }

        [Fact]
        public void YOG_520_FriendlyUndeadDeathDamagesTheHeroAndAddsAShadowPriestSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "YOG_520");
            Minion undead = CardPlayTestHelper.Board(game.Player1, "CS2_231");
            FixtureGameBuilder.Kill(game, undead);
            Assert.Equal(28, game.Player2.Hero.Health);
            IPlayable spell = Assert.Single(game.Player1.HandZone);
            Assert.Equal(CardType.SPELL, spell.Card.Type);
            Assert.True(Cards.IsClassCard(spell.Card, CardClass.PRIEST));
            Assert.Equal(6, spell.Card[GameTag.SPELL_SCHOOL]);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void YOP_008_FriendlyHealingAddsHealthEvenWhenTheTargetIsUndamaged(int damage)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "YOP_008");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            target.Damage = damage;
            CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_089", target);
            Assert.Equal(7, target.BaseHealth);
            Assert.Equal(7, target.Health);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void YOP_024_ChoosesOneSpellOrBothWithOneOverload(bool both)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "YOP_024");
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            int index = System.Array.FindIndex(choices, card => (card.Id == "YOP_024t") == both);
            Assert.NotEqual(-1, index);
            CardPlayTestHelper.Pick(game, index);
            Assert.Equal(both ? 2 : 1, game.Player1.HandZone.Count);
            Assert.Equal(both ? 1 : 0, game.Player1.OverloadOwed);
            Assert.All(game.Player1.HandZone, spell => Assert.Equal(CardType.SPELL, spell.Card.Type));
        }

        [Fact]
        public void YOP_024_ClonedPendingChoiceDoesNotChangeTheOriginalHandOrOverload()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "YOP_024");
            Game clone = game.Clone(resetRandomSeed: false);
            int bothIndex = System.Array.FindIndex(CardPlayTestHelper.ChoiceCards(clone), c => c.Id == "YOP_024t");
            CardPlayTestHelper.Pick(clone, bothIndex);
            Assert.Equal(2, clone.Player1.HandZone.Count);
            Assert.Equal(1, clone.Player1.OverloadOwed);
            Assert.NotNull(game.Player1.Choice);
            Assert.Empty(game.Player1.HandZone);
            Assert.Equal(0, game.Player1.OverloadOwed);
        }

        [Fact]
        public void YOP_008_OpponentHealingDoesNotGainTheHealthBonus()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.PALADIN);
            CardPlayTestHelper.PlayFromHand(game, "YOP_008");
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            target.Damage = 2;
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_089", target);
            Assert.Equal(5, target.BaseHealth);
            Assert.Equal(5, target.Health);
        }

        [Fact]
        public void YOG_513_RejectsEnemyUndeadAndFriendlyNonUndead()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");
            IPlayable spell = CardPlayTestHelper.Hand(game, "YOG_513");
            Assert.DoesNotContain(game.Player1.Options(), option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                option.Source == spell && (option.Target == own || option.Target == enemy));
        }
    }
}
