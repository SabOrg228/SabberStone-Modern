// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class FifthTest
    {
		private static Game NewHarmonicDiscoGame()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
			game.SetRandomSeed(4);
			return game;
		}

        [Fact]
        public void SoulSeeker_DoubleBattlecryDoesNotMoveTheCardTwice()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Board(g.Player1, "LOE_077");
            CardPlayTestHelper.Deck(g.Player2, "CS2_182", "CS2_182");
            Minion seeker = (Minion)CardPlayTestHelper.PlayFromHand(g, "MAW_004");
            Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "CS2_182"));
            Assert.Equal(1, CardPlayTestHelper.Count(g.Player2.DeckZone, "CS2_182"));
            Assert.Contains(seeker, g.Player2.DeckZone);
        }

        [Fact]
        public void HarmonicDisco_DiscoversAndSummonsFiveCostMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.PlayFromHand(g, "ETC_506");
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => { Assert.Equal(CardType.MINION, c.Type); Assert.Equal(5, c.Cost); });
            Minion picked = Assert.IsType<Minion>(CardPlayTestHelper.Pick(g));
            Assert.Contains(picked, g.Player1.BoardZone);
            Assert.Equal(picked.Card[GameTag.ATK] + 1, picked.AttackDamage);
            Assert.Equal(picked.Card[GameTag.HEALTH] + 1, picked.Health);
        }

        [Fact]
        public void HarmonicDisco_EntersWithBonusBeforeSummonTriggers()
        {
			Game g = NewHarmonicDiscoGame();
            Minion liadrin = CardPlayTestHelper.Board(g.Player1, "RLK_924");
            liadrin.AttackDamage = 4;
            CardPlayTestHelper.PlayFromHand(g, "ETC_506");
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            int index = System.Array.FindIndex(choices, c => c[GameTag.ATK] == 3 && c[GameTag.DIVINE_SHIELD] == 0);
            Assert.NotEqual(-1, index);
            Minion picked = Assert.IsType<Minion>(CardPlayTestHelper.Pick(g, index));
            Assert.Equal(4, picked.AttackDamage);
            Assert.False(picked.HasDivineShield);
        }

        [Fact]
        public void HarmonicDisco_ClonedChoiceKeepsPreSummonEffect()
        {
			Game g = NewHarmonicDiscoGame();
            Minion liadrin = CardPlayTestHelper.Board(g.Player1, "RLK_924");
            liadrin.AttackDamage = 4;
            CardPlayTestHelper.PlayFromHand(g, "ETC_506");
            Game clone = g.Clone(resetRandomSeed: false);
            int index = System.Array.FindIndex(CardPlayTestHelper.ChoiceCards(clone), c => c[GameTag.ATK] == 3 && c[GameTag.DIVINE_SHIELD] == 0);
            Assert.NotEqual(-1, index);
            Minion picked = Assert.IsType<Minion>(CardPlayTestHelper.Pick(clone, index));
            Assert.Equal(4, picked.AttackDamage);
            Assert.False(picked.HasDivineShield);
            Assert.NotNull(g.Player1.Choice);
        }

        [Fact]
        public void Jettison_SpendsArmorForSecondDiscover()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            g.Player1.Hero.Armor = 2;
            CardPlayTestHelper.PlayFromHand(g, "GDB_227");
            Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.Equal(CardType.SPELL, c.Type));
            CardPlayTestHelper.Pick(g);
            Assert.Equal(0, g.Player1.Hero.Armor);
            Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.Equal(CardType.SPELL, c.Type));
            CardPlayTestHelper.Pick(g);
            Assert.Equal(2, g.Player1.HandZone.Count);
        }

        [Fact]
        public void RemixedRhapsody_DealsThreeToAllMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion m = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "JAM_018t");
            Assert.Equal(4, m.Health);
        }

        [Fact]
        public void ResoundingRhapsody_DamagesTwice()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            Minion m = CardPlayTestHelper.Board(g.Player2, "CS2_181");
            CardPlayTestHelper.PlayFromHand(g, "JAM_018t2");
            Assert.Equal(1, m.Health);
        }

        [Fact]
        public void EmotionalRhapsody_GrantsTemporaryAttack()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.PlayFromHand(g, "JAM_018t3");
            Assert.Equal(5, g.Player1.Hero.AttackDamage);
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(0, g.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void WailingRhapsody_SummonsDemon()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.PlayFromHand(g, "JAM_018t4");
            Minion demon = Assert.Single(g.Player1.BoardZone);
            Assert.Equal("JAM_018t5", demon.Card.Id);
            Assert.Equal(5, demon.AttackDamage);
            Assert.Equal(5, demon.Health);
        }

        [Fact]
        public void RemixedRhapsody_GainsAFormInHand()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
            IPlayable card = CardPlayTestHelper.Hand(g, "JAM_018");
            Assert.Contains(card.Card.Id, new[] { "JAM_018t", "JAM_018t2", "JAM_018t3", "JAM_018t4" });
            CardPlayTestHelper.PassRound(g);
            Assert.Contains(card.Card.Id, new[] { "JAM_018t", "JAM_018t2", "JAM_018t3", "JAM_018t4" });
        }

        [Fact]
        public void Nathanos_DiscoversDeadFriendlyDeathrattle()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion cairne = CardPlayTestHelper.Board(g.Player1, "EX1_110");
            FixtureGameBuilder.Kill(g, cairne);
            Minion nathanos = (Minion)CardPlayTestHelper.PlayFromHand(g, "MAW_011");
            Assert.Contains(CardPlayTestHelper.ChoiceCards(g), c => c.Id == "EX1_110");
            CardPlayTestHelper.Pick(g);
            Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "EX1_110");
            Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "EX1_110t"));
            FixtureGameBuilder.Kill(g, nathanos);
            Assert.Equal(3, g.Player1.BoardZone.Count(m => m.Card.Id == "EX1_110t"));
        }

        [Fact]
        public void Nathanos_CloneRemembersDeathsOutsideGraveyard()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            Minion cairne = CardPlayTestHelper.Board(g.Player1, "EX1_110");
            FixtureGameBuilder.Kill(g, cairne);
            g.Player1.GraveyardZone.Remove(cairne);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(g.Hash(), clone.Hash());
            CardPlayTestHelper.PlayFromHand(clone, "MAW_011");
            Assert.Contains(CardPlayTestHelper.ChoiceCards(clone), c => c.Id == "EX1_110");
            Assert.Null(g.Player1.Choice);
        }

        [Fact]
        public void Nathanos_DoesNotOfferDiscardedMinions()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Hand(g, "EX1_110");
            CardPlayTestHelper.PlayFromHand(g, "EX1_308", g.Player2.Hero);
            Assert.Contains(g.Player1.GraveyardZone, p => p.Card.Id == "EX1_110");
            CardPlayTestHelper.PlayFromHand(g, "MAW_011");
            Assert.Null(g.Player1.Choice);
        }

        [Fact]
        public void TrainingSession_DiscoversTauntMinion()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "NX2_029");
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => { Assert.Equal(CardType.MINION, c.Type); Assert.Equal(1, c[GameTag.TAUNT]); });
        }

        [Fact]
        public void TrainingSession_RepeatsOnlyWhenPlayedThisTurn()
        {
            // This roll keeps the chosen minions from opening choices of their own.
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR, seed: 0);
            CardPlayTestHelper.PlayFromHand(g, "NX2_029");
            IPlayable picked = CardPlayTestHelper.Pick(g);
            CardPlayTestHelper.Play(g, picked);
            Assert.All(CardPlayTestHelper.ChoiceCards(g), c => Assert.Equal(1, c[GameTag.TAUNT]));
            IPlayable next = CardPlayTestHelper.Pick(g);
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.Play(g, next);
            Assert.Null(g.Player1.Choice);
        }

        [Fact]
        public void TrainingSession_TransformedPickDoesNotRepeat()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "NX2_029");
            CardPlayTestHelper.Pick(g);
            Minion plague = CardPlayTestHelper.Board(g.Player2, "RLK_831");
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", plague);
            IPlayable changed = Assert.Single(g.Player1.HandZone, p => p.Card.Id == "RLK_831");
            CardPlayTestHelper.Play(g, changed);
            Assert.Null(g.Player1.Choice);
        }

        [Fact]
        public void SuspiciousPirate_DiscoversWeapon()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "REV_006");
            Card[] choices = CardPlayTestHelper.ChoiceCards(g);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => Assert.Equal(CardType.WEAPON, c.Type));
        }

        [Fact]
        public void Rommath_RecastsSpellCreatedOutsideStartingDeck()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            Minion rommath = (Minion)CardPlayTestHelper.PlayFromHand(g, "RLK_803");
            Assert.Equal(65, g.Player1.Hero.Health + g.Player2.Hero.Health + rommath.Health);
        }

        [Fact]
        public void Rommath_RecastsEachResolutionOfDoubledSpell()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(g, "SW_031t7");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            g.Player1.UsedMana = 0;
            int casts = 0;
            g.TriggerManager.SpellCastResolvedTrigger += spell => casts++;
            CardPlayTestHelper.PlayFromHand(g, "RLK_803");
            Assert.Equal(2, casts);
        }

        [Fact]
        public void Rommath_CloneKeepsIndependentSpellHistory()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            Game clone = g.Clone(resetRandomSeed: false);
            Assert.Equal(g.Hash(), clone.Hash());
            CardPlayTestHelper.PlayFromHand(clone, "RLK_803");
            Assert.Equal(29, g.Player2.Hero.Health);
            Assert.NotEqual(g.Hash(), clone.Hash());
        }

        [Fact]
        public void Rommath_OnlyTriggersOncePerGame()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            CardPlayTestHelper.PlayFromHand(g, "RLK_803");
            int health = g.Player1.Hero.Health + g.Player2.Hero.Health;
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PlayFromHand(g, "RLK_803");
            Assert.Equal(health, g.Player1.Hero.Health + g.Player2.Hero.Health);
        }

        [Fact]
        public void Drakuru_ResurrectsVictimOnFriendlySide()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            Minion drakuru = CardPlayTestHelper.Board(g.Player1, "RLK_913");
            Minion victim = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.Attack(g, drakuru, victim);
            Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == "CS2_182");
        }

        [Fact]
        public void Antonidas_DoesNotCastWhenPreviousTurnLackedFire()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            CardPlayTestHelper.PlayFromHand(g, "BAR_913");
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PlayFromHand(g, "BAR_913");
            CardPlayTestHelper.PassRound(g);
            CardPlayTestHelper.PlayFromHand(g, "SW_113");
            Assert.Equal(30, g.Player2.Hero.Health);
        }

        [Fact]
        public void Antonidas_CastsThreeFireballsAfterThreeFireTurns()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.MAGE);
            for (int i = 0; i < 3; i++)
            {
                CardPlayTestHelper.PlayFromHand(g, "BAR_913");
                CardPlayTestHelper.PassRound(g);
            }
            CardPlayTestHelper.PlayFromHand(g, "SW_113");
            Assert.Equal(12, g.Player2.Hero.Health);
        }
    }
}
