// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Public-path tests for the second half of the simple replay queue. Setup only
    /// arranges cards in zones; every card under test is selected from Options() and
    /// executed through Game.Process().
    /// </summary>
    public sealed class BarakKodobaneTest
    {
        [Fact]
        public void BarakKodobane_DrawsOneSpellAtEachRequestedCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(game.Player1, "AT_004", "AT_064", "AT_051", "CS2_168");

            CardPlayTestHelper.PlayFromHand(game, "BAR_551");

            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "AT_004");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "AT_064");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "AT_051");
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
        }

        [Fact]
        public void Mankrik_ShufflesHisWifeIntoTheDeck()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168");
            int before = game.Player1.DeckZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "BAR_721");

            Assert.Equal(before + 1, game.Player1.DeckZone.Count);
            Assert.Contains(game.Player1.DeckZone, p => p.Card.Id == "BAR_721t");
        }

        [Fact]
        public void Mankrik_WifeCastsWhenDrawnAndAttacksTheEnemyHero()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168");
            CardPlayTestHelper.PlayFromHand(game, "BAR_721");
            IPlayable wife = Assert.Single(game.Player1.DeckZone, p => p.Card.Id == "BAR_721t");
            game.Player1.DeckZone.Remove(wife);
            game.Player1.DeckZone.Add(wife);
            int heroBefore = game.Player2.Hero.Health;
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");

            Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "BAR_721t2");
            Assert.Equal(heroBefore - 3, game.Player2.Hero.Health);
        }

        [Fact]
        public void Xyrella_DealsExactlyTheHealthRestoredThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion healed = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            healed.Damage = 3;
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "AT_055", healed);
            int firstBefore = first.Health;
            int secondBefore = second.Health;
            CardPlayTestHelper.PlayFromHand(game, "BAR_735");

            Assert.Equal(firstBefore - 3, first.Health);
            Assert.Equal(secondBefore - 3, second.Health);
        }

        [Fact]
        public void NorthwatchCommander_DrawsAMinionOnlyWithASecret()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            Spell secret = (Spell)Entity.FromCard(game.Player1, Cards.FromId("EX1_287"));
            game.Player1.SecretZone.Add(secret);

            CardPlayTestHelper.PlayFromHand(game, "BAR_876");

            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
        }

        [Fact]
        public void NorthwatchCommander_DoesNotDrawWithoutASecret()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "BAR_876");

            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
        }

        [Fact]
        public void Fury_UsesTheRankAllowedByCurrentMana()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            game.Player1.BaseMana = 10;
            int before = game.Player1.Hero.AttackDamage;

            CardPlayTestHelper.PlayFromHand(game, "BAR_891");

            Assert.Equal(before + 4, game.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void SoulRend_DestroysOneDeckCardForEachKilledMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_168");
            Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_168");
            int before = game.Player1.DeckZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "BAR_911");

            Assert.DoesNotContain(friendly, game.Player1.BoardZone);
            Assert.DoesNotContain(enemy, game.Player2.BoardZone);
            Assert.Equal(before - 2, game.Player1.DeckZone.Count);
        }

        [Fact]
        public void BoggspineKnuckles_TransformsFriendlyMinionsAfterHeroAttack()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion one = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            Minion two = CardPlayTestHelper.Board(game.Player1, "CS2_119");
            int oneCost = one.Card.Cost;
            int twoCost = two.Card.Cost;
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "BT_102");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.Equal(oneCost + 1, game.Player1.BoardZone[0].Card.Cost);
            Assert.Equal(twoCost + 1, game.Player1.BoardZone[1].Card.Cost);
        }

        [Fact]
        public void BogstrokClacker_TransformsAnAdjacentMinionToTheNextCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion adjacent = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            int oldCost = adjacent.Card.Cost;

            CardPlayTestHelper.PlayFromHand(game, "BT_106");

            Assert.Equal(2, game.Player1.BoardZone.Count);
            Assert.Equal(oldCost + 1, adjacent.Card.Cost);
            Assert.NotEqual("CS2_168", adjacent.Card.Id);
        }

        [Fact]
        public void Kelidan_DestroyTargetedMinionWhenNotDrawnThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "BT_196", target);

            Assert.DoesNotContain(target, game.Player2.BoardZone);
        }

        [Fact]
        public void Kelidan_DestroysAllOtherMinionsWhenDrawnThisTurn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "BT_196");
            CardPlayTestHelper.Hand(game, "CS2_023");
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            IPlayable kelidan = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BT_196");
            Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.Play(game, kelidan);

            Assert.DoesNotContain(own, game.Player1.BoardZone);
            Assert.DoesNotContain(enemy, game.Player2.BoardZone);
            Assert.Contains(game.Player1.BoardZone, m => ReferenceEquals(m, kelidan));
        }

        [Fact]
        public void Kelidan_HandGeneratedThisTurnIsNotTreatedAsDrawn()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            IPlayable kelidan = CardPlayTestHelper.Hand(game, "BT_196");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion survivor = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.Play(game, kelidan, target);

            Assert.DoesNotContain(target, game.Player2.BoardZone);
            Assert.Contains(survivor, game.Player2.BoardZone);
        }

        [Fact]
        public void Kelidan_DrawMarkerSurvivesDrawingAnotherCard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_168", "BT_196");
            CardPlayTestHelper.Hand(game, "CS2_023");
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            IPlayable kelidan = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "BT_196");
            IPlayable other = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
            Assert.Equal("BT_196", kelidan.Card.Id);
            Assert.Equal("CS2_168", other.Card.Id);
            Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.Play(game, kelidan);

            Assert.DoesNotContain(own, game.Player1.BoardZone);
            Assert.DoesNotContain(enemy, game.Player2.BoardZone);
            Assert.Contains(game.Player1.BoardZone, m => ReferenceEquals(m, kelidan));
        }

        [Fact]
        public void LurkerBelow_RepeatsUntilTheChainReachesASurvivor()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            CardPlayTestHelper.Board(game.Player2, "CS2_168");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
            CardPlayTestHelper.Board(game.Player2, "CS2_168");
            CardPlayTestHelper.Board(game.Player2, "CS2_168");

            CardPlayTestHelper.PlayFromHand(game, "BT_230", target);

            Assert.Empty(game.Player2.BoardZone);
        }

        [Fact]
        public void SethekkVeilweaver_AddsAPriestSpellAfterCastingOnAMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "BT_254");
            int before = game.Player1.HandZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "CS2_029", target);

            Assert.Equal(before + 1, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Class == CardClass.PRIEST);
        }

        [Fact]
        public void DarkPortal_DrawsAMinionAndDiscountsItWithEightCardsInHand()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            for (int i = 0; i < 8; i++)
                CardPlayTestHelper.Hand(game, "CS2_168");
            int before = game.Player1.HandZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "BT_302");

            IPlayable drawn = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
            Assert.Equal(0, drawn.Cost);
            Assert.Equal(before + 1, game.Player1.HandZone.Count);
        }

        [Fact]
        public void DarkPortal_DoesNotDiscountWithOnlySevenOtherCards()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            for (int i = 0; i < 7; i++)
                CardPlayTestHelper.Hand(game, "CS2_168");

            CardPlayTestHelper.PlayFromHand(game, "BT_302");

            IPlayable drawn = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
            Assert.Equal(4, drawn.Cost);
        }

        [Fact]
        public void Nethrandamus_UpgradesAfterAFriendlyMinionDies()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            IPlayable secondCard = CardPlayTestHelper.Hand(game, "BT_481");
            Minion victim = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            FixtureGameBuilder.Kill(game, victim);

            Assert.Equal(1, secondCard[(GameTag)108001]);
            int lastId = game.IdEntityDic.Values.Max(p => p.Id);
            CardPlayTestHelper.Play(game, secondCard);

            Minion[] summoned = game.Player1.BoardZone.Where(m => m.Id > lastId).ToArray();
            Assert.Equal(2, summoned.Length);
            Assert.All(summoned, m => Assert.Equal(1, m.Card.Cost));
        }

        [Fact]
        public void BlackjackStunner_ReturnsMinionAndAddsExactlyTwoCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Spell secret = (Spell)Entity.FromCard(game.Player1, Cards.FromId("EX1_287"));
            game.Player1.SecretZone.Add(secret);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "BT_711", target);

            IPlayable returned = Assert.Single(game.Player2.HandZone, p => p.Card.Id == "CS2_182");
            Assert.Equal(6, returned.Cost);
        }

        [Fact]
        public void BlackjackStunner_WithoutASecretNeedsNoTarget()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "BT_711");

            Assert.Contains(target, game.Player2.BoardZone);
        }

        [Fact]
        public void InfectiousSporeling_TurnsADamagedMinionIntoAnotherSporeling()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion source = FixtureGameBuilder.PlayMinion(game, "BT_731");
            Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.PassRound(game);

            CardPlayTestHelper.Attack(game, source, target);

            Assert.Contains(game.Player2.BoardZone, m => m.Card.Id == "BT_731");
            Assert.Contains(target, game.Player2.BoardZone);
            Assert.Equal("BT_731", target.Card.Id);
        }

        [Fact]
        public void Altruis_DamagesAllEnemiesAfterPlayingAnOutcastCard()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            FixtureGameBuilder.PlayMinion(game, "BT_937");
            Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int firstBefore = first.Health;
            int secondBefore = second.Health;
            CardPlayTestHelper.Hand(game, "CS2_168");

            CardPlayTestHelper.PlayFromHand(game, "CS2_168");

            Assert.Equal(firstBefore - 1, first.Health);
            Assert.Equal(secondBefore - 1, second.Health);
        }

        [Fact]
        public void StonetalonStriker_TransformsInHandAfterADragonIsPlayed()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            IPlayable striker = CardPlayTestHelper.Hand(game, "CATA_551");
            CardPlayTestHelper.Hand(game, "CORE_NEW1_023");

            CardPlayTestHelper.PlayFromHand(game, "CORE_NEW1_023");

            Assert.Equal("CATA_551t", striker.Card.Id);
            Assert.True(striker.Card.IsRace(Race.DRAGON));
            Minion transformed = (Minion)striker;
            Assert.Equal(6, transformed.AttackDamage);
            Assert.Equal(6, transformed.Health);
        }

        [Fact]
        public void GronnGiant_ReducesCostByTheLastCardPlayed()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable giant = CardPlayTestHelper.Hand(game, "CATA_616");

            CardPlayTestHelper.PlayFromHand(game, "CS2_182");

            Assert.Equal(5, giant.Cost);
            CardPlayTestHelper.PlayFromHand(game, "CS2_168");
            Assert.Equal(8, giant.Cost);
        }

        [Fact]
        public void DestructivePhoenix_PrepareDiscardsTheChosenCardAndSummonsACopyAfterThreeTurns()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
            IPlayable phoenix = CardPlayTestHelper.Hand(game, "CATA_EVENT_001");
            CardPlayTestHelper.Hand(game, "CS2_168");

            CardPlayTestHelper.Play(game, phoenix);
            Assert.Contains(game.CurrentPlayer.Choice.Choices, id => game.IdEntityDic[id].Card.Id == "CS2_168");
            CardPlayTestHelper.Pick(game, 0);
            Enchantment marker = Assert.Single(game.Player1.AppliedEnchantments,
                e => e.Card.Id == "CATA_EVENT_001e");
            Assert.Equal(3, marker[(GameTag)108003]);
            Minion original = Assert.IsType<Minion>(phoenix);
            CardPlayTestHelper.PlayFromHand(game, "CS2_009", original);
            int copiedAttack = original.AttackDamage;
            int copiedHealth = original.Health;
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(2, marker[(GameTag)108003]);
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "CATA_EVENT_001"));
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(1, marker[(GameTag)108003]);
            Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "CATA_EVENT_001"));
            CardPlayTestHelper.PassRound(game);

            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
            Assert.Contains(game.Player1.GraveyardZone, p => p.Card.Id == "CS2_168");
            Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "CATA_EVENT_001"));
            Assert.Contains(game.Player1.BoardZone,
                m => m != original && m.AttackDamage == copiedAttack && m.Health == copiedHealth);
        }

        [Fact]
        public void CommissaryCrook_SpendsRemainingManaAndSummonsThatCost()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable crook = CardPlayTestHelper.Hand(game, "CATA_EVENT_400");
            PlayerTask prepare = game.CurrentPlayer.Options().Single(o =>
                o.PlayerTaskType == PlayerTaskType.PREPARE && ReferenceEquals(o.Source, crook));
            Assert.True(game.Process(prepare));
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            int remainingBeforePlay = game.Player1.RemainingMana;
            int crookCost = crook.Cost;

            CardPlayTestHelper.Play(game, crook);

            Assert.Equal(0, game.Player1.RemainingMana);
            Assert.Contains(game.Player1.BoardZone, m => m != crook && m.Card.Cost == remainingBeforePlay - crookCost);
        }

        [Fact]
        public void CommissaryCrook_WithZeroRemainingManaStillSummonsACostZeroMinion()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            IPlayable crook = CardPlayTestHelper.Hand(game, "CATA_EVENT_400");
            game.Player1.UsedMana = game.Player1.BaseMana + game.Player1.TemporaryMana - crook.Cost;

            CardPlayTestHelper.Play(game, crook);

            Assert.Contains(game.Player1.BoardZone, m => m != crook && m.Card.Cost == 0);
        }

        [Fact]
        public void Boomkin_ChooseOneRestoresExactlyEight()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            game.Player1.Hero.Damage = 12;

            CardPlayTestHelper.PlayFromHand(game, "CORE_ONY_018", null, 1);

            Assert.Equal(4, game.Player1.Hero.Damage);
        }

        [Fact]
        public void MenagerieMug_BuffsThreeFriendlyMinionsOfDifferentTypes()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
            Minion murloc = CardPlayTestHelper.Board(game.Player1, "CS2_168");
            Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_119");
            Minion dualType = CardPlayTestHelper.Board(game.Player1, "BT_201");
            int murlocAttack = murloc.AttackDamage;
            int beastAttack = beast.AttackDamage;
            int dualTypeAttack = dualType.AttackDamage;
            int murlocHealth = murloc.Health;
            int beastHealth = beast.Health;
            int dualTypeHealth = dualType.Health;

            CardPlayTestHelper.PlayFromHand(game, "CORE_WON_141");

            Assert.Equal(murlocAttack + 1, murloc.AttackDamage);
            Assert.Equal(beastAttack + 1, beast.AttackDamage);
            Assert.Equal(dualTypeAttack + 1, dualType.AttackDamage);
            Assert.Equal(murlocHealth + 1, murloc.Health);
            Assert.Equal(beastHealth + 1, beast.Health);
            Assert.Equal(dualTypeHealth + 1, dualType.Health);
        }

        [Fact]
        public void WarCache_AddsOneWarriorCardOfEachType()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            int before = game.Player1.HandZone.Count;

            CardPlayTestHelper.PlayFromHand(game, "CS3_009");

            Assert.Equal(before + 3, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, p => Cards.IsClassCard(p.Card, CardClass.WARRIOR) && p.Card.Type == CardType.MINION);
            Assert.Contains(game.Player1.HandZone, p => Cards.IsClassCard(p.Card, CardClass.WARRIOR) && p.Card.Type == CardType.SPELL);
            Assert.Contains(game.Player1.HandZone, p => Cards.IsClassCard(p.Card, CardClass.WARRIOR) && p.Card.Type == CardType.WEAPON);
        }

        [Fact]
        public void JerryRigCarpenter_DrawsAndSplitsAChooseOneSpell()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
            CardPlayTestHelper.Deck(game.Player1, "CORE_ONY_018", "CORE_AT_037");

            CardPlayTestHelper.PlayFromHand(game, "DED_003");

            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CORE_AT_037");
            Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CORE_ONY_018");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "AT_037a");
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "AT_037b");
        }

        [Fact]
        public void Parrrley_SwapsARealOpponentDeckCardForParrrley()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Deck(game.Player2, "CS2_182");

            CardPlayTestHelper.PlayFromHand(game, "DED_005");

            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
            Assert.Contains(game.Player2.DeckZone, p => p.Card.Id == "DED_005");
        }
    }
}
