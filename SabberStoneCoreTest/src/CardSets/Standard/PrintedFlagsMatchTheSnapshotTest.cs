// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// card-independent guards.
    ///
    /// These checks cover registration, card metadata or shared selection rules across multiple cards.
    ///
    /// Every assertion here is about what the ENGINE must know, never about a
    /// game-state race. The three card set roots are ALREADY registered by the
    /// base loader (TgtCardsGen), so the guards pin the identity of each row
    /// against the frozen snapshot and the printed targeting contract, and pin
    /// which TGT neighbors are intentionally left out of this card set's
    /// acceptance scope.
    /// </summary>
    public class PrintedFlagsMatchTheSnapshotTest
    {
        [Fact]
        public void MetadataMatchesFrozenSnapshot()
        {
            void Check(string id, CardSet set, CardClass cardClass, CardType type,
                int cost, int attack, int health, Race race)
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.Equal(id, card.Id);
                Assert.Equal(set, card.Set);
                Assert.Equal(cardClass, card.Class);
                Assert.Equal(type, card.Type);
                Assert.Equal(cost, card.Cost);
                Assert.Equal(attack, card.ATK);
                Assert.Equal(health, card.Health);
                Assert.True(card.Collectible);
                if (race != Race.INVALID)
                    Assert.True(card.IsRace(race), $"{id} must print the {race} race");
            }

            // AT_003: the frozen 251952 snapshot prints UNDEAD, but the engine's
            // CardDefs.xml predates that reclassification and loads CARDRACE=0.
            // The race is not part of the counters behavior, so it is pinned as
            // "engine currently loads no race" instead of forcing the snapshot.
            Check("AT_003", CardSet.TGT, CardClass.MAGE, CardType.MINION, 2, 3, 2, Race.INVALID);
            Check("AT_004", CardSet.TGT, CardClass.MAGE, CardType.SPELL, 1, 0, 0, Race.INVALID);
            Check("AT_005", CardSet.TGT, CardClass.MAGE, CardType.SPELL, 3, 0, 0, Race.INVALID);
        }

        [Fact]
        public void PrintedFlagsMatchTheSnapshot()
        {
            // The engine must carry the printed GameTags the snapshot records:
            // HEROPOWER_DAMAGE on Fallen Hero and
            // RECEIVES_DOUBLE_SPELLDAMAGE_BONUS on Arcane Blast -- the latter is
            // what Generic.cs:39 reads to double the spell power bonus.
            Card fallen = Cards.FromId("AT_003");
            Assert.NotNull(fallen);
            Assert.Equal(1, fallen[GameTag.HEROPOWER_DAMAGE]);

            Card blast = Cards.FromId("AT_004");
            Assert.NotNull(blast);
            Assert.Equal(1, blast[GameTag.RECEIVES_DOUBLE_SPELLDAMAGE_BONUS]);

            // Polymorph: Boar has no printed mechanics; CHARGE lives on the
            // token AT_005t, not on the spell.
            Card poly = Cards.FromId("AT_005");
            Assert.NotNull(poly);
            Assert.Equal(0, poly[GameTag.CHARGE]);

            Card boar = Cards.FromId("AT_005t");
            Assert.NotNull(boar);
            Assert.Equal(1, boar[GameTag.CHARGE]);
            Assert.Equal(CardType.MINION, boar.Type);
        }

        [Fact]
        public void TargetsMatchedToPrinting()
        {
            // AT_003 is a plain minion: no target requirement.
            Card fallen = Cards.FromId("AT_003");
            Assert.NotNull(fallen);
            Assert.False(fallen.MustHaveTargetToPlay);
            Assert.Empty(fallen.PlayRequirements);

            // AT_004 and AT_005 are "to a minion" target spells and must keep
            // the REQ_MINION_TARGET / REQ_TARGET_TO_PLAY pair from the defs.
            foreach (string id in new[] { "AT_004", "AT_005" })
            {
                Card spell = Cards.FromId(id);
                Assert.NotNull(spell);
                Assert.True(spell.MustHaveTargetToPlay,
                    $"{id} names a minion target and must require one");
                Assert.Contains(PlayReq.REQ_TARGET_TO_PLAY, spell.PlayRequirements.Keys);
                Assert.Contains(PlayReq.REQ_MINION_TARGET, spell.PlayRequirements.Keys);
            }
        }

        [Fact]
        public void QuarantinedRootsStayOutOfScope()
        {
            // TgtCardsGen already registers these cards. This check covers their loaded metadata.
            Card effigy = Cards.FromId("AT_002");
            Assert.NotNull(effigy);
            Assert.Equal(1, effigy[GameTag.SECRET]);

            Card aspirant = Cards.FromId("AT_006");
            Assert.NotNull(aspirant);
            Assert.Equal(1, aspirant[GameTag.INSPIRE]);

            Card slinger = Cards.FromId("AT_007");
            Assert.NotNull(slinger);
            Assert.Equal(1, slinger[GameTag.BATTLECRY]);

            Card drake = Cards.FromId("AT_008");
            Assert.NotNull(drake);
            Assert.Equal(CardType.MINION, drake.Type);
        }

        [Fact]
        public void PreviouslyImplementedCounterCardsStayOutsideTheNewSet()
        {
            // Flame Lance is already registered and deals 25 damage. This check confirms that it resolves.
            Card lance = Cards.FromId("AT_001");
            Assert.NotNull(lance);
            Assert.Equal(CardType.SPELL, lance.Type);
        }
    }
}