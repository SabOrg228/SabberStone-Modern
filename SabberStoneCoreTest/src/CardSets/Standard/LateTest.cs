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
    public class LateTest
    {
        private static readonly string[] ProGamerGestures = { "MIS_916a", "MIS_916b", "MIS_916c" };

        private static IPlayable PickChoice(Game game, string cardId)
        {
            Controller controller = game.CurrentPlayer;
            Assert.NotNull(controller.Choice);
            int id = Assert.Single(controller.Choice.Choices, choice =>
                (game.IdEntityDic[choice] as IPlayable)?.Card.Id == cardId);
            PlayerTask task = controller.Options().OfType<ChooseTask>()
                .Single(option => option.Choices.Count == 1 && option.Choices[0] == id);
            Assert.True(game.Process(task));
            return game.IdEntityDic[id] as IPlayable;
        }

        private static string[] ChoiceIds(Game game) =>
            CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id).ToArray();

        [Fact]
        public void BonediggerGeist_SpendsOneCorpseForExactStats()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            game.Player1.GainCorpses(1);

            Minion geist = FixtureGameBuilder.PlayMinion(game, "LEG_RLK_753");

            Assert.Equal((3, 4), (geist.AttackDamage, geist.Health));
            Assert.Equal(0, game.Player1.Corpses);
            Assert.Equal(8, game.Player1.RemainingMana);
        }

        [Fact]
        public void BonediggerGeist_DoesNotGainStatsWithoutACorpse()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);

            Minion geist = FixtureGameBuilder.PlayMinion(game, "LEG_RLK_753");

            Assert.Equal((2, 2), (geist.AttackDamage, geist.Health));
            Assert.Equal(0, game.Player1.Corpses);
            Assert.Equal(8, game.Player1.RemainingMana);
        }

        [Fact]
        public void SightlessMagistrate_DrawsBothPlayersUpToFiveCards()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
            CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182");
            for (int i = 0; i < 3; i++)
                CardPlayTestHelper.Hand(game, "CS2_182");
            for (int i = 0; i < 4; i++)
                CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);

            Minion magistrate = FixtureGameBuilder.PlayMinion(game, "MAW_008");

            Assert.Equal((5, 4), (magistrate.AttackDamage, magistrate.Health));
            Assert.Equal(5, game.Player1.HandZone.Count);
            Assert.Equal(5, game.Player2.HandZone.Count);
            Assert.Equal(6, game.Player1.RemainingMana);
        }

        [Fact]
        public void SightlessMagistrate_LeavesHandsAboveFiveUntouched()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            CardPlayTestHelper.Deck(game.Player2, "CS2_182");
            for (int i = 0; i < 5; i++)
                CardPlayTestHelper.Hand(game, "CS2_182");
            for (int i = 0; i < 6; i++)
                CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);

            FixtureGameBuilder.PlayMinion(game, "MAW_008");

            Assert.Equal(5, game.Player1.HandZone.Count);
            Assert.Equal(6, game.Player2.HandZone.Count);
            Assert.Equal(1, game.Player1.DeckZone.Count);
            Assert.Equal(1, game.Player2.DeckZone.Count);
        }

        [Fact]
        public void JuryDuty_BuffsExistingAndSummonedSilverHandRecruitsOnly()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion existingRecruit = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
            Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "MAW_015");

            Minion[] recruits = game.Player1.BoardZone.Where(minion => minion.Card.Id == "CS2_101t").ToArray();
            Assert.Equal(3, recruits.Length);
            Assert.All(recruits, recruit => Assert.Equal((2, 2), (recruit.AttackDamage, recruit.Health)));
            Assert.Contains(existingRecruit, recruits);
            Assert.Equal((4, 5), (other.AttackDamage, other.Health));
            Assert.Equal(7, game.Player1.RemainingMana);
        }

        [Fact]
        public void MurderAccusation_DestroysItsChosenTargetAfterAnotherEnemyMinionDies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion marked = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion trigger = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "MAW_019", marked);
            Assert.Contains(marked, game.Player2.BoardZone);

            CardPlayTestHelper.PlayFromHand(game, "EX1_161", trigger);

            Assert.Contains(trigger, game.Player2.GraveyardZone);
            Assert.Contains(marked, game.Player2.GraveyardZone);
            Assert.Equal(7, game.Player1.RemainingMana);
        }

        [Fact]
        public void MurderAccusation_DoesNotTriggerWhenAFriendlyMinionDies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion marked = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "MAW_019", marked);
            FixtureGameBuilder.Kill(game, friendly);

            Assert.Contains(marked, game.Player2.BoardZone);
            Assert.Contains(friendly, game.Player1.GraveyardZone);
        }

        [Fact]
        public void MurderAccusation_CanMarkAFriendlyMinionForDestructionAfterAnEnemyDies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion marked = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion trigger = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "MAW_019", marked);
            CardPlayTestHelper.PlayFromHand(game, "EX1_161", trigger);

            Assert.Contains(trigger, game.Player2.GraveyardZone);
            Assert.Contains(marked, game.Player1.GraveyardZone);
        }

        [Fact]
        public void TorghastCustodian_GainsOneAllowedKeywordPerEnemyMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Board(game.Player2, "CS2_182");

            Minion custodian = FixtureGameBuilder.PlayMinion(game, "MAW_030");

            int keywordCount = (custodian[GameTag.RUSH] > 0 ? 1 : 0)
                + (custodian[GameTag.DIVINE_SHIELD] > 0 ? 1 : 0)
                + (custodian[GameTag.WINDFURY] > 0 ? 1 : 0);
            Assert.Equal(1, keywordCount);
            Assert.Equal((6, 10), (custodian.AttackDamage, custodian.Health));
            Assert.Equal(2, game.Player1.RemainingMana);
        }

        [Fact]
        public void TorghastCustodian_GainsNoKeywordsWithoutEnemyMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);

            Minion custodian = FixtureGameBuilder.PlayMinion(game, "MAW_030");

            Assert.Equal(0, custodian[GameTag.RUSH]);
            Assert.Equal(0, custodian[GameTag.DIVINE_SHIELD]);
            Assert.Equal(0, custodian[GameTag.WINDFURY]);
        }

        [Theory]
        [InlineData(false, 8)]
        [InlineData(true, 5)]
        public void WizenedWildspeaker_RefreshesThreeOnlyWhenNoMinionWasPlayedLastTurn(bool playedMinion, int expectedMana)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            if (playedMinion)
                CardPlayTestHelper.PlayFromHand(game, "CS2_182");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            Minion wildspeaker = FixtureGameBuilder.PlayMinion(game, "MEND_041");

            Assert.Equal((3, 7), (wildspeaker.AttackDamage, wildspeaker.Health));
            Assert.True(wildspeaker.HasTaunt);
            Assert.Equal(expectedMana, game.Player1.RemainingMana);
        }

        [Fact]
        public void WastelandVanguard_DealsOnlyTheFirstThreeWhenNoEnemyMinionCanDie()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);

            Minion vanguard = FixtureGameBuilder.PlayMinion(game, "MEND_302");

            Assert.Equal((3, 3), (vanguard.AttackDamage, vanguard.Health));
            Assert.Equal(27, game.Player2.Hero.Health);
            Assert.Empty(game.Player2.GraveyardZone.OfType<Minion>());
            Assert.Equal(6, game.Player1.RemainingMana);
        }

        [Fact]
        public void WastelandVanguard_DealsTheSecondThreeAfterEnemyMinionsDie()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, seed: 251953);
            for (int i = 0; i < 7; i++)
            {
                Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
                enemy.Damage = enemy.BaseHealth - 1;
            }

            FixtureGameBuilder.PlayMinion(game, "MEND_302");

            int dead1HealthMinions = game.Player2.GraveyardZone.OfType<Minion>()
                .Count(minion => minion.Damage == minion.BaseHealth);
            Assert.Equal(6, 30 - game.Player2.Hero.Health + dead1HealthMinions);
            Assert.Equal(6, game.Player1.RemainingMana);
        }

        [Fact]
        public void Foamrender_SpendsThreeCorpsesAndRestoresDurabilityAfterAttacking()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            game.Player1.GainCorpses(3);

            CardPlayTestHelper.PlayFromHand(game, "MIS_101");
            Assert.Equal((5, 1), (game.Player1.Hero.Weapon.AttackDamage, game.Player1.Hero.Weapon.Durability));
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

            Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
            Assert.Equal(0, game.Player1.Corpses);
            Assert.Equal(5, game.Player1.RemainingMana);
        }

        [Fact]
        public void Foamrender_DoesNotSpendCorpsesWhenThereAreFewerThanThree()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
            game.Player1.GainCorpses(2);

            CardPlayTestHelper.PlayFromHand(game, "MIS_101");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

            Assert.Null(game.Player1.Hero.Weapon);
            Assert.Equal(2, game.Player1.Corpses);
        }

        [Fact]
        public void ReturnPolicy_OffersOnlyDeathrattleCardsPlayedThisGameAndTriggersThePick()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            IPlayable unplayed = CardPlayTestHelper.Hand(game, "EX1_029");
            Minion bloodmage = FixtureGameBuilder.PlayMinion(game, "EX1_012");

            CardPlayTestHelper.PlayFromHand(game, "MIS_102");

            string[] choices = ChoiceIds(game);
            Assert.Contains("EX1_012", choices);
            Assert.DoesNotContain("EX1_029", choices);
            PickChoice(game, "EX1_012");

            Assert.Contains(bloodmage, game.Player1.BoardZone);
            Assert.Contains(unplayed, game.Player1.HandZone);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
            Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "EX1_012");
            Assert.Equal(5, game.Player1.RemainingMana);
        }

        [Fact]
        public void WaveOfNostalgia_TransformsAllMinionsToPastLegendaryMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.Board(game.Player2, "CS2_182");
            HashSet<Card> standard = new HashSet<Card>(Cards.AllStandard);
            HashSet<string> pastLegendaries = new HashSet<string>(Cards.AllWild
                .Where(card => !standard.Contains(card)
                    && card.Type == CardType.MINION
                    && card.Rarity == Rarity.LEGENDARY
                    && card[GameTag.COLLECTIBLE] > 0)
                .Select(card => card.Id));

            CardPlayTestHelper.PlayFromHand(game, "MIS_701");

            Assert.Equal(5, game.Player1.RemainingMana);
            Assert.Single(game.Player1.BoardZone);
            Assert.Single(game.Player2.BoardZone);
            Assert.All(game.Player1.BoardZone.Concat(game.Player2.BoardZone), minion =>
            {
                Assert.Equal(CardType.MINION, minion.Card.Type);
                Assert.Equal(Rarity.LEGENDARY, minion.Card.Rarity);
                Assert.Contains(minion.Card.Id, pastLegendaries);
            });
        }

        [Fact]
        public void StandardizedPack_AddsFiveRandomTemporaryTauntMinionsThatExpire()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            HashSet<string> nativeTauntMinions = new HashSet<string>(Cards.AllWild
                .Where(card => card.Type == CardType.MINION
                    && card[GameTag.TAUNT] > 0
                    && card[GameTag.COLLECTIBLE] > 0)
                .Select(card => card.Id));

            CardPlayTestHelper.PlayFromHand(game, "MIS_705");

            IPlayable[] pack = game.Player1.HandZone.ToArray();
            Assert.Equal(5, pack.Length);
            Assert.All(pack, card =>
            {
                Assert.Equal(CardType.MINION, card.Card.Type);
                Assert.True(card.Card.Taunt);
                Assert.Equal(1, card[GameTag.TEMPORARY]);
                Assert.Contains(card.Card.Id, nativeTauntMinions);
            });
            Assert.Equal(9, game.Player1.RemainingMana);

            CardPlayTestHelper.EndTurn(game);

            Assert.All(pack, card =>
            {
                Assert.Contains(card, game.Player1.GraveyardZone);
                Assert.Equal(0, card[GameTag.TEMPORARY]);
            });
        }

        [Fact]
        public void DustBunny_AddsAValidJunkOnBattlecryAndAnotherOnDeathrattle()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            string[] junkIds = { "GAME_005", "WW_001t", "EX1_014t", "CS2_082" };
            Minion bunny = FixtureGameBuilder.PlayMinion(game, "MIS_706");

            IPlayable battlecryJunk = Assert.Single(game.Player1.HandZone);
            Assert.Contains(battlecryJunk.Card.Id, junkIds);
            Assert.Equal((3, 2), (bunny.AttackDamage, bunny.Health));
            Assert.Equal(7, game.Player1.RemainingMana);

            FixtureGameBuilder.Kill(game, bunny);

            IPlayable[] junk = game.Player1.HandZone.ToArray();
            Assert.Equal(2, junk.Length);
            Assert.All(junk, card => Assert.Contains(card.Card.Id, junkIds));
            Assert.Contains(battlecryJunk, junk);
        }

        [Fact]
        public void PartScrapper_LosesAtMostFiveArmorAndDiscountsOnlyTheNextMech()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            game.Player1.Hero.Armor = 7;
            IPlayable mech = CardPlayTestHelper.Hand(game, "BOT_218");
            IPlayable nextMech = CardPlayTestHelper.Hand(game, "BOT_218");

            CardPlayTestHelper.PlayFromHand(game, "MIS_902");

            Assert.Equal(2, game.Player1.Hero.Armor);
            Assert.Equal(1, mech.Cost);
            Assert.Equal(1, nextMech.Cost);
            CardPlayTestHelper.Play(game, mech);
            Assert.Equal(6, nextMech.Cost);
            Assert.Equal(7, game.Player1.RemainingMana);
        }

        [Fact]
        public void PartScrapper_NonMechDoesNotConsumeTheDiscountForTheNextMech()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            game.Player1.Hero.Armor = 3;
            IPlayable mech = CardPlayTestHelper.Deck(game.Player1, "BOT_218")[0];

            CardPlayTestHelper.PlayFromHand(game, "MIS_902");
            IPlayable nonMech = CardPlayTestHelper.Hand(game, "CS2_171");
            CardPlayTestHelper.Play(game, nonMech);

            Assert.Equal(0, game.Player1.Hero.Armor);
            Assert.Equal(7, game.Player1.RemainingMana);
            CardPlayTestHelper.PassRound(game);
            Assert.Contains(mech, game.Player1.HandZone);
            Assert.Equal(3, mech.Cost);
            CardPlayTestHelper.Play(game, mech);
            Assert.Equal(7, game.Player1.RemainingMana);
        }

        [Theory]
        [InlineData("MIS_916a", "MIS_916a", 0, 0)]
        [InlineData("MIS_916a", "MIS_916b", 0, 2)]
        [InlineData("MIS_916a", "MIS_916c", 2, 0)]
        [InlineData("MIS_916b", "MIS_916a", 2, 0)]
        [InlineData("MIS_916b", "MIS_916b", 0, 0)]
        [InlineData("MIS_916b", "MIS_916c", 0, 2)]
        [InlineData("MIS_916c", "MIS_916a", 0, 2)]
        [InlineData("MIS_916c", "MIS_916b", 2, 0)]
        [InlineData("MIS_916c", "MIS_916c", 0, 0)]
        public void ProGamer_ResolvesOwnerChoiceAgainstOpponentChoiceAtTheirTurnStart(
            string ownerGesture, string opponentGesture, int ownerDraws, int opponentBonusDraws)
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
            CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");

            Minion proGamer = FixtureGameBuilder.PlayMinion(game, "MIS_916");
            Assert.Equal((2, 3), (proGamer.AttackDamage, proGamer.Health));
            Assert.Equal(ProGamerGestures.OrderBy(id => id), ChoiceIds(game).OrderBy(id => id));
            PickChoice(game, ownerGesture);
            Assert.Null(game.Player1.Choice);
            Assert.Null(game.Player2.Choice);
            Assert.Equal(8, game.Player1.RemainingMana);

            int ownerDeck = game.Player1.DeckZone.Count;
            int opponentDeck = game.Player2.DeckZone.Count;
            CardPlayTestHelper.EndTurn(game);

            Assert.Same(game.Player2, game.CurrentPlayer);
            Assert.Equal(ProGamerGestures.OrderBy(id => id), ChoiceIds(game).OrderBy(id => id));
            PickChoice(game, opponentGesture);

            Assert.Equal(ownerDeck - ownerDraws, game.Player1.DeckZone.Count);
            Assert.Equal(opponentDeck - 1 - opponentBonusDraws, game.Player2.DeckZone.Count);
        }

        [Fact]
        public void Whirlweaver_DiscoversAClassOrNeutralElementalOnlyAfterACastLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            Minion whirlweaver = FixtureGameBuilder.PlayMinion(game, "NX2_003");

            Card[] offered = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, offered.Length);
            Assert.All(offered, card =>
            {
                Assert.Equal(CardType.MINION, card.Type);
                Assert.True(card.IsRace(Race.ELEMENTAL));
                Assert.True(Cards.IsClassOrNeutral(card, CardClass.MAGE));
            });
            Assert.Equal((4, 3), (whirlweaver.AttackDamage, whirlweaver.Health));
        }

        [Fact]
        public void Whirlweaver_DoesNotCountACurrentTurnSpellAsLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");

            Minion whirlweaver = FixtureGameBuilder.PlayMinion(game, "NX2_003");

            Assert.Null(game.Player1.Choice);
            Assert.Equal((4, 3), (whirlweaver.AttackDamage, whirlweaver.Health));
        }

        [Fact]
        public void FrostfinChomper_SummonsThreeOneOneMurlocsIfAnElementalWasPlayedLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion previousElemental = FixtureGameBuilder.PlayMinion(game, "LOOT_398");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            Minion chomper = FixtureGameBuilder.PlayMinion(game, "NX2_007");

            Minion[] summons = game.Player1.BoardZone
                .Where(minion => minion != chomper && minion != previousElemental).ToArray();
            Assert.Equal((2, 3), (chomper.AttackDamage, chomper.Health));
            Assert.Equal(3, summons.Length);
            Assert.All(summons, minion =>
            {
                Assert.Equal((1, 1), (minion.AttackDamage, minion.Health));
                Assert.True(minion.Card.IsRace(Race.MURLOC));
            });
        }

        [Fact]
        public void FrostfinChomper_DoesNotSummonMurlocsWithoutAnElementalLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            FixtureGameBuilder.PlayMinion(game, "CS2_182");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            Minion chomper = FixtureGameBuilder.PlayMinion(game, "NX2_007");

            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.DoesNotContain(game.Player1.BoardZone, minion => minion != chomper && minion.Card.IsRace(Race.MURLOC));
            Assert.Equal((2, 3), (chomper.AttackDamage, chomper.Health));
        }

        [Fact]
        public void NofinsImpOssible_GivesFriendlyDemonsAndMurlocsOneImplocDeathrattle()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion murloc = CardPlayTestHelper.Board(game.Player1, "EX1_506a");
            Minion demon = CardPlayTestHelper.Board(game.Player1, "EX1_319");
            Minion dualType = CardPlayTestHelper.Board(game.Player1, "BT_496");
            Minion vanilla = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion opponentDemon = CardPlayTestHelper.Board(game.Player2, "EX1_319");

            CardPlayTestHelper.PlayFromHand(game, "NX2_016");

            Assert.True(murloc.HasDeathrattle);
            Assert.True(demon.HasDeathrattle);
            Assert.True(dualType.HasDeathrattle);
            Assert.False(vanilla.HasDeathrattle);
            Assert.False(opponentDemon.HasDeathrattle);
            Assert.Equal(8, game.Player1.RemainingMana);

            FixtureGameBuilder.Kill(game, dualType);

            Minion imploc = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "NX2_016t");
            Assert.Equal((2, 2), (imploc.AttackDamage, imploc.Health));
            Assert.True(imploc.Card.IsRace(Race.DEMON));
            Assert.True(imploc.Card.IsRace(Race.MURLOC));
        }

        [Fact]
        public void ThePurator_DrawsEachTypePresentWhenItsDeckHasNoNeutralCards()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            string[] deck = { "BOT_906", "CFM_650", "DRG_229", "DMF_064", "LOOT_398" };
            CardPlayTestHelper.Deck(game.Player1, deck);
            Assert.All(game.Player1.DeckZone, card => Assert.NotEqual(CardClass.NEUTRAL, card.Card.Class));

            Minion purator = FixtureGameBuilder.PlayMinion(game, "NX2_023");

            Assert.Equal((4, 6), (purator.AttackDamage, purator.Health));
            Assert.True(purator.HasTaunt);
            Assert.Equal(deck.OrderBy(id => id), game.Player1.HandZone.Select(card => card.Card.Id).OrderBy(id => id));
            Assert.Empty(game.Player1.DeckZone);
            Assert.Equal(5, game.Player1.RemainingMana);
        }

        [Fact]
        public void ThePurator_DoesNotDrawWhenANameInTheDeckIsNeutral()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(game.Player1, "BOT_906", "CS2_182");

            FixtureGameBuilder.PlayMinion(game, "NX2_023");

            Assert.Empty(game.Player1.HandZone);
            Assert.Equal(2, game.Player1.DeckZone.Count);
        }

        [Fact]
        public void ThePurator_MaximizesTypeCoverageAcrossOverlappingTribes()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(game.Player1, "CFM_650", "DINO_404");

            FixtureGameBuilder.PlayMinion(game, "NX2_023");

            Assert.Equal(new[] { "CFM_650", "DINO_404" }.OrderBy(id => id),
                game.Player1.HandZone.Select(card => card.Card.Id).OrderBy(id => id));
            Assert.Empty(game.Player1.DeckZone);
        }
    }
}
