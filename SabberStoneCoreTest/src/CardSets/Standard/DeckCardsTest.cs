// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class DeckCardsTest
    {
        [Fact]
        public void Hagatha_DrawsTwoExpensiveSpellsAndTheSlimeCastsItsCapturedSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_028", "EX1_183");
            CardPlayTestHelper.PlayFromHand(game, "TOY_504");
            Assert.Empty(game.Player1.DeckZone);
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, card => Assert.StartsWith("TOY_504t/", card.Card.Id));
            IPlayable blizzard = Assert.Single(game.Player1.HandZone,
                card => card[GameTag.TAG_SCRIPT_DATA_NUM_1] == Cards.FromId("CS2_028").AssetId);
            Assert.Equal((6, 6, 6), (blizzard.Cost, ((Minion)blizzard).AttackDamage, ((Minion)blizzard).Health));
            Game clone = game.Clone(resetRandomSeed: false);
            Minion cloneSlime = (Minion)clone.IdEntityDic[blizzard.Id];
            Assert.Equal((6, 6, 6), (cloneSlime.Cost, cloneSlime.AttackDamage, cloneSlime.Health));
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, blizzard);
            Assert.Equal(6, game.Player1.UsedMana);
            Assert.Equal(2, enemy.Damage);
            Assert.True(enemy.IsFrozen);
            Assert.Single(game.Player1.HandZone);
        }

        [Fact]
        public void Pip_CopiesTheDiscountOnAOneCostCardInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion leader = FixtureGameBuilder.PlayMinion(game, "CS2_122");
            CardPlayTestHelper.PlayFromHand(game, "EX1_144", leader);
            IPlayable original = Assert.Single(game.Player1.HandZone);
            Assert.Equal(1, original.Cost);
            CardPlayTestHelper.PlayFromHand(game, "WW_394");
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, card =>
            {
                Assert.Equal("CS2_122", card.Card.Id);
                Assert.Equal(1, card.Cost);
            });
        }

        [Theory]
        [InlineData(false, 0)]
        [InlineData(true, 2)]
        public void SouthCoastChieftain_RequiresAnotherMurloc(bool otherMurloc, int damage)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            if (otherMurloc) CardPlayTestHelper.Board(game.Player1, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "BAR_040", otherMurloc ? game.Player2.Hero : null);
            Assert.Equal(damage, game.Player2.Hero.Damage);
        }

        [Fact]
        public void SouthCoastChieftain_DamagesTheChosenMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Board(game.Player1, "CS2_168");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "BAR_040", target);
            Assert.Equal(2, target.Damage);
            Assert.Equal(0, game.Player2.Hero.Damage);
        }

        [Fact]
        public void SerpentshrinePortal_PaysForTheTargetedSpellAndSummonsAThreeCostMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "BT_100", game.Player2.Hero);
            Assert.Equal(3, game.Player2.Hero.Damage);
            Assert.Equal(3, Assert.Single(game.Player1.BoardZone).Card.Cost);
            Assert.Equal(3, game.Player1.UsedMana);
            Assert.Equal(1, game.Player1.OverloadOwed);
        }

        [Fact]
        public void HagathaSlime_CastsACapturedTargetedSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1, "EX1_279");
            CardPlayTestHelper.PlayFromHand(game, "TOY_504");
            IPlayable slime = Assert.Single(game.Player1.HandZone);
            Assert.Equal((10, 10, 10), (slime.Cost, ((Minion)slime).AttackDamage, ((Minion)slime).Health));
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, slime, game.Player2.Hero);
            Assert.Equal(10, game.Player2.Hero.Damage);
            Assert.Equal(0, game.Player1.Hero.Damage);
            Assert.Equal(10, game.Player1.UsedMana);
        }

        [Fact]
        public void Hagatha_LeavesLegendaryMinionsCreatedByTransmogrifierInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            FixtureGameBuilder.PlayMinion(game, "DRG_092");
            CardPlayTestHelper.Deck(game.Player1, "CS2_028", "EX1_279");
            CardPlayTestHelper.PlayFromHand(game, "TOY_504");

            Assert.Empty(game.Player1.DeckZone);
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.All(game.Player1.HandZone, card =>
            {
                Assert.IsType<Minion>(card);
                Assert.Equal(Rarity.LEGENDARY, card.Card.Rarity);
            });
        }

        [Fact]
        public void HagathaSlime_GameplayCopyAndBounceRetainTheSpellAndPrintedStats()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1, "EX1_279");
            CardPlayTestHelper.PlayFromHand(game, "TOY_504");
            Minion slime = (Minion)Assert.Single(game.Player1.HandZone);
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, slime, game.Player2.Hero);
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", slime);
            CardPlayTestHelper.PlayFromHand(game, "TLC_624");
            Minion copy = Assert.Single(game.Player1.BoardZone,
                card => card.Card.AssetId == slime.Card.AssetId && card.Id != slime.Id);
            CardPlayTestHelper.PlayFromHand(game, "EX1_144", copy);
            Assert.Equal((8, 10, 10), (copy.Cost, copy.AttackDamage, copy.Health));
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, copy, game.Player2.Hero);
            Assert.Equal(20, game.Player2.Hero.Damage);
            Assert.Equal(8, game.Player1.UsedMana);
        }

        [Fact]
        public void ClockworkAssistant_CountsSpellsCastByASlimeWhileItIsHeld()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
            Minion assistant = (Minion)CardPlayTestHelper.Hand(game, "VAC_464t11");
            Assert.Equal((3, 3), (assistant.AttackDamage, assistant.Health));
            CardPlayTestHelper.Deck(game.Player1, "CS2_028");
            CardPlayTestHelper.PlayFromHand(game, "TOY_504");
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, Assert.Single(game.Player1.HandZone, card => card.Card.Id.StartsWith("TOY_504t/")));
            Assert.Equal(2, game.Player1.NumSpellsPlayedThisGame);
            Assert.Equal((4, 4), (assistant.AttackDamage, assistant.Health));
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, assistant);
            Assert.Equal((4, 4), (assistant.AttackDamage, assistant.Health));
        }

        [Fact]
        public void Nofin_BuffsOtherMinionsOnceAndMurlocsTwice()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion murloc = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "BAR_041");
            Assert.Equal((5, 6), (yeti.AttackDamage, yeti.Health));
            Assert.Equal((4, 3), (murloc.AttackDamage, murloc.Health));
        }

        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 2)]
        public void ProtectTheInnocent_UsesHealingFromTheCurrentTurn(bool heal, int count)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            if (heal)
            {
                game.Player1.Hero.Damage = 5;
                CardPlayTestHelper.PlayFromHand(game, "CS2_089");
            }
            CardPlayTestHelper.PlayFromHand(game, "AV_342");
            Assert.Equal(count, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion =>
            {
                Assert.Equal("AV_342t", minion.Card.Id);
                Assert.Equal((5, 5), (minion.AttackDamage, minion.Health));
                Assert.True(minion.HasTaunt);
            });
        }

        [Fact]
        public void FanClub_HealsOnlyFriendlyCharactersForThree()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            game.Player1.Hero.Damage = 5;
            Minion friend = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            friend.Damage = 4;
            enemy.Damage = 4;
            IPlayable location = CardPlayTestHelper.PlayFromHand(game, "ETC_449");
            PlayerTask activate = game.Player1.Options().Single(action =>
                action.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && action.Source == location);
            Assert.True(game.Process(activate));
            Assert.Equal(2, game.Player1.Hero.Damage);
            Assert.Equal(1, friend.Damage);
            Assert.Equal(4, enemy.Damage);
        }

        [Fact]
        public void RagingFelscreamer_DiscountsOnlyTheNextDemonAcrossTurns()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.PlayFromHand(game, "BT_416");
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            IPlayable first = CardPlayTestHelper.Hand(game, "EX1_313");
            IPlayable second = CardPlayTestHelper.Hand(game, "EX1_313");
            game.AuraUpdate();
            Assert.Equal(2, first.Cost);
            CardPlayTestHelper.Play(game, first);
            Assert.Equal(4, second.Cost);
            CardPlayTestHelper.Play(game, second);
            Assert.Equal(6, game.Player1.UsedMana);
        }
    }
}
