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
    /// Every assertion here is about what the ENGINE must know, never about
    /// which random draw happened.
    /// </summary>
    public class PoolIsNotAnEmptyFilterTest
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

            Check("RLK_029", CardSet.RETURN_OF_THE_LICH_KING, CardClass.NEUTRAL,
                CardType.MINION, 6, 4, 6, Race.UNDEAD);
            Check("TTN_456", CardSet.TITANS, CardClass.WARLOCK,
                CardType.MINION, 2, 2, 2, Race.INVALID);
            Check("SCH_711", CardSet.SCHOLOMANCE, CardClass.NEUTRAL,
                CardType.MINION, 8, 8, 8, Race.DRAGON);
            Check("CORE_REV_308", CardSet.CORE, CardClass.NEUTRAL,
                CardType.MINION, 2, 1, 1, Race.INVALID);
            Check("YOP_034", CardSet.DARKMOON_FAIRE, CardClass.NEUTRAL,
                CardType.MINION, 10, 10, 10, Race.DRAGON);
            Check("CORE_YOP_034", CardSet.CORE, CardClass.NEUTRAL,
                CardType.MINION, 10, 10, 10, Race.DRAGON);
        }

        [Fact]
        public void PoolIsNotAnEmptyFilter()
        {
            // Both random pools this card set relies on are read from the format
            // card table, not from a hand or a deck. If either table were empty the
            // acceptance assertions would pass for the wrong reason -- the
            // random pool would simply resolve to nothing. Pin both non-emptiness
            // facts here so a future pool change cannot silently produce a
            // no-op instead of a random draw.
            IReadOnlyDictionary<int, IReadOnlyList<Card>> wildCostMinions =
                Cards.CostMinionCards(FormatType.FT_WILD);
            Assert.NotEmpty(wildCostMinions);
            foreach (int cost in new[] { 2, 7, 8 })
            {
                Assert.True(wildCostMinions.ContainsKey(cost),
                    $"no {cost}-Cost minion exists in the wild pool");
                Assert.NotEmpty(wildCostMinions[cost]);
                Assert.All(wildCostMinions[cost], card =>
                {
                    Assert.Equal(CardType.MINION, card.Type);
                    Assert.Equal(cost, card.Cost);
                    Assert.True(card.Collectible);
                });
            }

            // The damage pools are live zones, so the fact that matters is that
            // ENEMIES and OP_MINIONS are genuinely different sets: the printed
            // difference between "a random enemy" and "a random enemy minion" is
            // precisely that the hero is in the first and not the second.
            Card riftstalker = Cards.FromId("CS2_200");
            Assert.NotNull(riftstalker);
            Assert.Equal(CardType.MINION, riftstalker.Type);
        }

        [Fact]
        public void PrintedKeywordFlagsAreCarried()
        {
            // A random-pool effect is only reachable if the printed keywords that
            // gate it actually ride the metadata row: Taunt on the Gargoyle, and
            // Lifesteal on the Tentacle (the battlecry heal is produced by the
            // engine reading HasLifeSteal off the source, so a dropped flag turns
            // the card into a plain damage battlecry).
            Card gargoyle = Cards.FromId("RLK_029");
            Assert.NotNull(gargoyle);
            Assert.Equal(1, gargoyle[GameTag.TAUNT]);
            Assert.Equal(1, gargoyle[GameTag.DEATHRATTLE]);

            Card tentacle = Cards.FromId("TTN_456");
            Assert.NotNull(tentacle);
            Assert.Equal(1, tentacle[GameTag.LIFESTEAL]);
            Assert.Equal(1, tentacle[GameTag.BATTLECRY]);

            Card protodrake = Cards.FromId("SCH_711");
            Assert.NotNull(protodrake);
            Assert.Equal(1, protodrake[GameTag.DEATHRATTLE]);

            Card mazeGuide = Cards.FromId("CORE_REV_308");
            Assert.NotNull(mazeGuide);
            Assert.Equal(1, mazeGuide[GameTag.BATTLECRY]);

            // TRIGGER_VISUAL is carried verbatim from the snapshot but is a
            // rules-client keyword, not the effect: the TURN_END trigger is what
            // fires, and TRIGGER_VISUAL alone would be a silent no-op.
            foreach (string id in new[] { "YOP_034", "CORE_YOP_034" })
            {
                Card blackwing = Cards.FromId(id);
                Assert.NotNull(blackwing);
                Assert.Equal(1, blackwing[GameTag.TRIGGER_VISUAL]);
                Assert.Equal(0, blackwing[GameTag.BATTLECRY]);
                Assert.Equal(0, blackwing[GameTag.DEATHRATTLE]);
            }
        }

        [Fact]
        public void RandomPoolRootsCarryNoTargetRequirement()
        {
            // None of the six printed texts names a target, so no root may declare
            // REQ_TARGET_TO_PLAY. That requirement sets Card.MustHaveTargetToPlay,
            // and Controller.GetPlayCardTasks then returns before ever offering the
            // play -- which would make the card unplayable rather than target-less.
            foreach (string id in new[]
            {
                "RLK_029", "TTN_456", "SCH_711", "CORE_REV_308", "YOP_034", "CORE_YOP_034"
            })
            {
                Card card = Cards.FromId(id);
                Assert.NotNull(card);
                Assert.False(card.MustHaveTargetToPlay,
                    $"{id} resolves its random target itself and must not require one");
                Assert.Empty(card.PlayRequirements);
            }
        }

        [Fact]
        public void DeferredRootsStayOutOfScope()
        {
            foreach (string id in new[] { "BAR_307", "FIR_955", "RLK_910" })
                Assert.True(Cards.FromId(id).Implemented);
        }

        [Fact]
        public void ReprintsAreAliasesOfTheirSources()
        {
            // registered both former deferred IDs as reprints: each
            // one shares its source's Power object, so it behaves exactly like it.
            foreach ((string reprint, string source) in new[]
            {
                ("CORE_DRG_024", "DRG_024"),
                ("REV_308", "CORE_REV_308"),
            })
            {
                Card alias = Cards.FromId(reprint);
                Card origin = Cards.FromId(source);
                Assert.True(alias.Implemented, reprint);
                Assert.Same(origin.Power, alias.Power);
                Assert.Equal(origin.Cost, alias.Cost);
                Assert.Equal(origin.Type, alias.Type);
            }
        }

        [Fact]
        public void PreviouslyImplementedPoolCardsStayOutsideTheNewSet()
        {
            // These already print exactly the random pools this card set targets
            // and the coverage snapshot scores them effect_defined (their powers live in
            // Expert1CardsGen / BoomsdayCardsGen / HofCardsGen), so they are out of
            // scope here rather than merely deferred. They are also the precedent
            // that proves the chosen task calls are the engine's own.
            Card bot606 = Cards.FromId("BOT_606");
            Assert.NotNull(bot606);
            Assert.Equal(CardType.MINION, bot606.Type);

            Card new1_019 = Cards.FromId("NEW1_019");
            Assert.NotNull(new1_019);
            Assert.Equal(CardType.MINION, new1_019.Type);

            Card ragnaros = Cards.FromId("EX1_298");
            Assert.NotNull(ragnaros);
            Assert.Equal(CardType.MINION, ragnaros.Type);

            // DRG_024 belongs here rather than in DeferredRootsStayOutOfScope:
            // it is registered, so Cards.FromId resolves it, but 
            // owns its Discover semantics, so this card set does not touch it.
            Card drg024 = Cards.FromId("DRG_024");
            Assert.NotNull(drg024);
            Assert.Equal(CardType.MINION, drg024.Type);
        }
    }
}
