// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Public-path coverage for the second half of the snapshot queue.  Fixtures only
    /// arrange zones; the card under test is always selected from Controller.Options()
    /// and executed through Game.Process().
    /// </summary>
    public sealed class ElementalDrawAndBoardEffectsTest
    {
        [Fact]
        public void UnchainedGladiator_DrawsForEachElementalPlayedLastTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_118", "CS2_119", "CS2_201", "CS2_186");
            game.Player1.NumElementalsPlayedLastTurn = 2;
            int before = game.Player1.HandZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "TTN_475");

            Assert.Equal(before + 3, game.Player1.HandZone.Count);
        }

        [Fact]
        public void SensoryDeprivation_DestroysOriginalAtTwentyHealth()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion original = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            original.AttackDamage += 2;
            original.BaseHealth += 3;
            game.Player1.Hero.Damage = 10;
            int copiedAttack = original.AttackDamage;
            int copiedHealth = original.Health;

            CardPlayTestHelper.PlayFromHand(game, "VAC_417");

            Assert.DoesNotContain(original, game.Player2.BoardZone);
            Minion copy = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(original.Card.Id, copy.Card.Id);
            Assert.Equal(copiedAttack, copy.AttackDamage);
            Assert.Equal(copiedHealth, copy.Health);
        }

        [Fact]
        public void KingTide_IncreasesSpellCostForBothPlayers()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable ownSpell = CardPlayTestHelper.Hand(game, "CS2_029", game.Player1);
            IPlayable enemySpell = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
            int ownBaseCost = ownSpell.Card.Cost;
            int enemyBaseCost = enemySpell.Card.Cost;

            CardPlayTestHelper.PlayFromHand(game, "VAC_524");

            Assert.Equal(5, ownSpell.Cost);
            Assert.Equal(5, enemySpell.Cost);

            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(5, ownSpell.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(5, ownSpell.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(ownBaseCost, ownSpell.Cost);
            Assert.Equal(enemyBaseCost, enemySpell.Cost);
        }

        [Fact]
        public void MoltenRune_ForgeCastsDamageAndCopyTwice()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            IPlayable rune = CardPlayTestHelper.Hand(game, "TTN_477");

            PlayerTask forge = game.CurrentPlayer.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.FORGE && ReferenceEquals(option.Source, rune));
            Assert.True(game.Process(forge));
            Assert.Equal("TTN_477t1", rune.Card.Id);

            int before = target.Health;
            CardPlayTestHelper.Play(game, rune, target);

            Assert.Equal(before - 6, target.Health);
            Assert.Equal(2, game.Player1.HandZone.Count(card => card.Card.Type == CardType.SPELL));
        }

        [Fact]
        public void MoltenRune_AllowsCharacterTargetAndUsesSpellDamage()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            CardPlayTestHelper.Board(game.Player1, "CS2_142");
            IPlayable rune = CardPlayTestHelper.Hand(game, "TTN_477");

            Assert.Contains(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, rune) && ReferenceEquals(option.Target, friendly));

            int before = friendly.Health;
            CardPlayTestHelper.Play(game, rune, friendly);

            Assert.Equal(before - 4, friendly.Health);
        }

        [Fact]
        public void RunefueledGolem_OffersOnlyWeaponsFromTheNativeDiscoverPool()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);

            CardPlayTestHelper.PlayFromHand(game, "TTN_714");

            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, card => Assert.Equal(CardType.WEAPON, card.Type));
            Assert.Equal(choices.Length, choices.Select(card => card.Id).Distinct().Count());
        }

        [Fact]
        public void Smelt_WithThreeArmor_RepeatsOnTheOnlyMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion minion = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            game.Player1.Hero.Armor = 3;
            int beforeAttack = minion.AttackDamage;
            int beforeHealth = minion.Health;

            CardPlayTestHelper.PlayFromHand(game, "TTN_803");

            Assert.Equal(beforeAttack + 6, minion.AttackDamage);
            Assert.Equal(beforeHealth + 6, minion.Health);
            Assert.Equal(0, game.Player1.Hero.Armor);
        }

        [Fact]
        public void Smelt_WithoutThreeArmorDoesNotRepeat()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion minion = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
            game.Player1.Hero.Armor = 2;
            int beforeAttack = minion.AttackDamage;
            int beforeHealth = minion.Health;

            CardPlayTestHelper.PlayFromHand(game, "TTN_803");

            Assert.Equal(beforeAttack + 3, minion.AttackDamage);
            Assert.Equal(beforeHealth + 3, minion.Health);
            Assert.Equal(2, game.Player1.Hero.Armor);
        }

        [Fact]
        public void InventorsAura_ReducesMechCostAndExpiresAfterTwoTurns()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            IPlayable mech = CardPlayTestHelper.Hand(game, "GVG_006");
            int baseCost = mech.Card.Cost;

            CardPlayTestHelper.PlayFromHand(game, "TTN_854");
            Assert.Equal(baseCost - 1, mech.Cost);

            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(baseCost - 1, mech.Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(baseCost, mech.Cost);
        }

        [Fact]
        public void MythicalTerror_ForcesEachEnemyMinionToAttackIt()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion terror = (Minion)CardPlayTestHelper.PlayFromHand(game, "TTN_866");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int terrorBefore = terror.Health;
            int enemyAttack = enemy.AttackDamage;

            CardPlayTestHelper.EndTurn(game);

            Assert.Equal(terrorBefore - enemyAttack, terror.Health);
            // The forced attack is made at the end of the opponent's turn; the
            // opponent's next turn readies the minion before this public action
            // returns.  Terror damage is the observable result of that attack.
        }

        [Fact]
        public void Mimiron_GetsOneGadgetAfterAFriendlyMechIsPlayed()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(game, "TTN_920");
            CardPlayTestHelper.PlayFromHand(game, "GVG_006");

            string[] gadgetIds = { "TTN_920t5", "TTN_920t6", "TTN_920t7", "TTN_920t8", "TTN_920t9", "TTN_920t10" };
            Assert.Contains(game.Player1.HandZone, card => gadgetIds.Contains(card.Card.Id));
        }

        [Fact]
        public void Mimiron_GadgetCostAuraIgnoresEnemyPlayAndExpiresWithoutAPlay()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable held = CardPlayTestHelper.Hand(game, "CS2_200");
            int baseCost = held.Card.Cost;

            CardPlayTestHelper.PlayFromHand(game, "TTN_920t5");
            Assert.Equal(baseCost - 2, held.Cost);

            IPlayable enemyCard = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
            // Switch the fixture's active controller without advancing a turn so the
            // enemy action can be processed while the owner's one-shot aura remains.
            game.CurrentPlayer = game.Player2;
            PlayerTask enemyPlay = game.Player2.Options().Single(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, enemyCard));
            Assert.True(game.Process(enemyPlay));
            Assert.Equal(baseCost - 2, held.Cost);

            game.CurrentPlayer = game.Player1;
            IPlayable ownCard = CardPlayTestHelper.Hand(game, "CS2_182");
            CardPlayTestHelper.Play(game, ownCard);
            Assert.Equal(baseCost, held.Cost);

            Game noPlay = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            IPlayable expires = CardPlayTestHelper.Hand(noPlay, "CS2_200");
            int expiresBaseCost = expires.Card.Cost;
            CardPlayTestHelper.PlayFromHand(noPlay, "TTN_920t5");
            Assert.Equal(expiresBaseCost - 2, expires.Cost);
            CardPlayTestHelper.EndTurn(noPlay);
            Assert.Equal(expiresBaseCost, expires.Cost);
        }

        [Fact]
        public void FinalGasp_DealsExactlyOneDamageToAMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int before = target.Health;

            CardPlayTestHelper.PlayFromHand(game, "WC_022", target);

            Assert.Equal(before - 1, target.Health);
        }

        [Fact]
        public void FinalGasp_UsesSpellDamageForItsOneDamageEffect()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(game.Player1, "CS2_142");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int before = target.Health;

            CardPlayTestHelper.PlayFromHand(game, "WC_022", target);

            Assert.Equal(before - 2, target.Health);
        }

        [Fact]
        public void MimironsGadget_DirectDamageUsesSpellDamage()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Board(game.Player1, "CS2_142");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int before = target.Health;

            CardPlayTestHelper.PlayFromHand(game, "TTN_920t10", target);

            Assert.Equal(before - 4, target.Health);
        }

        [Fact]
        public void FinalGasp_SummonsAnAdventurerWhenTheDamageKills()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            target.Damage = target.Health - 1;

            CardPlayTestHelper.PlayFromHand(game, "WC_022", target);

            Minion adventurer = Assert.Single(game.Player1.BoardZone);
            Assert.StartsWith("WC_034t", adventurer.Card.Id);
            Assert.Equal(2, adventurer.AttackDamage);
            Assert.Equal(2, adventurer.Health);
        }

        [Fact]
        public void ReinforcedPlating_GainsExactlySixArmor()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            int before = game.Player1.Hero.Armor;

            CardPlayTestHelper.PlayFromHand(game, "WW_334");

            Assert.Equal(before + 6, game.Player1.Hero.Armor);
        }

        [Fact]
        public void BlastCharge_RequiresADamagedEnemyMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            IPlayable card = CardPlayTestHelper.Hand(game, "WW_380");

            Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, card) && ReferenceEquals(option.Target, target));

            target.Damage = 1;
            Assert.Contains(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, card) && ReferenceEquals(option.Target, target));

            CardPlayTestHelper.Play(game, card, target);
            Assert.DoesNotContain(target, game.Player2.BoardZone);
            Assert.Equal(1, SabberStoneCore.Actions.ExcavateMechanics.Total(game.Player1));
        }

        [Fact]
        public void DeputizationAura_FollowsLeftmostAndLastsThreeOwnerTurns()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.Board(game.Player1, "CS2_168");
            Minion left = game.Player1.BoardZone.First();
            int before = left.AttackDamage;

            CardPlayTestHelper.PlayFromHand(game, "WW_341");

            Assert.Equal(before + 2, left.AttackDamage);
            Assert.Equal(1, left[GameTag.LIFESTEAL]);

            for (int i = 0; i < 2; i++)
            {
                CardPlayTestHelper.EndTurn(game);
                CardPlayTestHelper.EndTurn(game);
                Assert.Equal(before + 2, left.AttackDamage);
            }
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(before, left.AttackDamage);
            Assert.Equal(0, left[GameTag.LIFESTEAL]);

            Game dynamic = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            Minion next = CardPlayTestHelper.Board(dynamic.Player1, "CS2_168");
            Minion first = CardPlayTestHelper.Board(dynamic.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(dynamic, "WW_341");
            Assert.Equal(first.AttackDamage, next.AttackDamage);
            FixtureGameBuilder.Kill(dynamic, first);
            Assert.Equal(next.Card.ATK + 2, next.AttackDamage);
            Assert.Equal(1, next[GameTag.LIFESTEAL]);
        }

        [Fact]
        public void UnderTheSea_DrawsADifferentSpellAndSummonsItsCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_029");

            CardPlayTestHelper.PlayFromHand(game, "VAC_431");

            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_029");
            Minion summoned = Assert.Single(game.Player1.BoardZone);
            Assert.Equal(CardType.MINION, summoned.Card.Type);
            Assert.Equal(4, summoned.Card.Cost);
        }

        [Fact]
        public void SeaShanty_CostsOneLessForEachTargetedSpellAndSummonsThreeFiveFives()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
            IPlayable shanty = CardPlayTestHelper.Hand(game, "VAC_558");

            Assert.Equal(9, shanty.Cost);
            game.Player1.UsedMana = 0;
            CardPlayTestHelper.Play(game, shanty);

            Assert.Equal(3, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, minion =>
            {
                Assert.Equal(5, minion.AttackDamage);
                Assert.Equal(5, minion.Health);
                Assert.True(minion.Card.IsRace(Race.PIRATE));
            });
        }

        [Fact]
        public void Griftah_OffersAmuletsAndGivesTheChosenRealAndPhonyCards()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Clear(game.Player2.HandZone);

            CardPlayTestHelper.PlayFromHand(game, "VAC_959");
            string[] allowed = { "VAC_959t01t", "VAC_959t05t", "VAC_959t06t", "VAC_959t07t", "VAC_959t08t", "VAC_959t09t", "VAC_959t10t" };
            Card[] choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, choice => Assert.Contains(choice.Id, allowed));

            string chosen = choices[0].Id;
            CardPlayTestHelper.Pick(game, 0);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == chosen);
            Assert.Contains(game.Player2.HandZone, card => card.Card.Id == chosen.Substring(0, chosen.Length - 1));
        }

        [Fact]
        public void DiscoAtTheEndOfTime_ExpiresOnlyTheSecretsItCast()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Spell existing = (Spell)Entity.FromCard(game.Player1, Cards.FromId("EX1_287"));
            game.Player1.SecretZone.Add(existing);

            CardPlayTestHelper.PlayFromHand(game, "WON_040");
            Assert.Contains(existing, game.Player1.SecretZone);
            IPlayable[] created = game.Player1.SecretZone
                .Where(secret => !ReferenceEquals(secret, existing))
                .ToArray();
            Assert.NotEmpty(created);
            Assert.All(created, secret => Assert.True(secret.Card.IsSecret));

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            Assert.Same(existing, Assert.Single(game.Player1.SecretZone));
            Assert.All(created, secret =>
            {
                Assert.DoesNotContain(secret, game.Player1.SecretZone);
                Assert.Contains(secret, game.Player1.GraveyardZone);
                Assert.Same(game.Player1.GraveyardZone, secret.Zone);
            });
        }

        [Fact]
        public void DiscoAtTheEndOfTime_StolenSecretLandsInItsNewOwnersGraveyard()
        {
            // A secret cast by Disco can change owners before the expiry.
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(game, "WON_040");
            Spell stolen = game.Player1.SecretZone.First(secret => secret.Card.IsSecret);
            game.Player1.SecretZone.Remove(stolen);
            stolen.Controller = game.Player2;
            game.Player2.SecretZone.Add(stolen);

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);

            Assert.Contains(stolen, game.Player2.GraveyardZone);
            Assert.DoesNotContain(stolen, game.Player1.GraveyardZone);
        }

        [Fact]
        public void AlloyAdvisor_GainsThreeArmorWhenItTakesDamage()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            Minion advisor = (Minion)CardPlayTestHelper.PlayFromHand(game, "WORK_023");
            int beforeArmor = game.Player1.Hero.Armor;

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", advisor);

            Assert.Equal(beforeArmor + 3, game.Player1.Hero.Armor);
        }

        [Fact]
        public void EnvoyOfProsperity_PutsTheHighestCostCardOnTop()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            CardPlayTestHelper.Hand(game, "CS2_182");
            CardPlayTestHelper.Hand(game, "CS2_200");

            CardPlayTestHelper.PlayFromHand(game, "WORK_031");

            Assert.Equal("CS2_200", game.Player1.DeckZone.TopCard.Card.Id);
            Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "CS2_200");
        }

        [Fact]
        public void UnGoroBrochure_FlipsInHandAndDrawsDiscountedSpells()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            // The turn transition draws the top card before the brochure is
            // played; keep that automatic draw a minion so both brochure draws
            // are the two spells under test.
            CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_182", "CS2_200");
            IPlayable brochure = CardPlayTestHelper.Hand(game, "WORK_050");

            CardPlayTestHelper.EndTurn(game);
            Assert.Equal("WORK_050t", brochure.Card.Id);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Play(game, brochure);

            Assert.Equal(2, game.Player1.HandZone.Count(card => card.Card.Id == "CS2_029"));
            Assert.All(game.Player1.HandZone.Where(card => card.Card.Id == "CS2_029"), card => Assert.Equal(3, card.Cost));
        }

        [Fact]
        public void Elise_SummonsFourFiveFiveCopiesOnlyForADuplicateFreeDeck()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_200", "GVG_006", "CS2_186");
            game.Player1.StartingDeckIds.Clear();
            foreach (IPlayable card in game.Player1.DeckZone)
                game.Player1.StartingDeckIds.Add(card.Id);

            Minion elise = (Minion)CardPlayTestHelper.PlayFromHand(game, "WW_392");

            Assert.Equal(5, game.Player1.BoardZone.Count);
            Minion[] copies = game.Player1.BoardZone
                .Where(minion => !ReferenceEquals(minion, elise))
                .ToArray();
            Assert.Equal(4, copies.Length);
            Assert.All(copies, copy =>
            {
                Assert.Equal(5, copy.AttackDamage);
                Assert.Equal(5, copy.Health);
            });
        }

        [Fact]
        public void Elise_DoesNothingWhenTheStartingDeckHasDuplicates()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
            game.Player1.StartingDeckIds.Clear();
            foreach (IPlayable card in game.Player1.DeckZone)
                game.Player1.StartingDeckIds.Add(card.Id);

            CardPlayTestHelper.PlayFromHand(game, "WW_392");

            Assert.Single(game.Player1.BoardZone);
        }

        [Fact]
        public void HighNoonDuelist_DrawsBothCardsAndDestroysTheCheaperOne()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            CardPlayTestHelper.Deck(game.Player2, "CS2_200");
            Minion duelist = CardPlayTestHelper.Board(game.Player1, "WW_399");

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", duelist);

            Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
            Assert.Contains(game.Player2.HandZone, card => card.Card.Id == "CS2_200");
        }

        [Fact]
        public void PossePossession_SummonsAFourFourCopyFromTheOpponentsHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);

            CardPlayTestHelper.PlayFromHand(game, "WW_600");

            Minion copy = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("CS2_182", copy.Card.Id);
            Assert.Equal(4, copy.AttackDamage);
            Assert.Equal(4, copy.Health);
        }

        [Fact]
        public void HeadlessHorseman_AttachesBeastDeathrattlesToAllFriendlyMinions()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "WW_812");

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", target);

            Assert.DoesNotContain(target, game.Player1.BoardZone);
            Assert.Contains(game.Player1.BoardZone, minion =>
                minion.Card.IsRace(Race.BEAST) && minion.Card.Cost <= 3);
        }

        [Fact]
        public void TwistedKnowledge_OffersTwoSequentialDiscoverChoices()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);

            CardPlayTestHelper.PlayFromHand(game, "YOD_025");
            Assert.NotNull(game.Player1.Choice);
            Assert.Equal(3, game.Player1.Choice.Choices.Count);

            IPlayable picked = CardPlayTestHelper.Pick(game);
            Assert.True(Cards.IsClassCard(picked.Card, CardClass.WARLOCK), picked.Card.Id);

            Assert.NotNull(game.Player1.Choice);
            Assert.Equal(3, game.Player1.Choice.Choices.Count);
            Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(Cards.IsClassCard(card, CardClass.WARLOCK), card.Id));
            CardPlayTestHelper.Pick(game);
            Assert.Null(game.Player1.Choice);
        }
    }
}

