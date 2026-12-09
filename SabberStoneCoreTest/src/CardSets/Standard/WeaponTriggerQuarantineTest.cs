// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class WeaponTriggerQuarantineTest
    {
        [Fact]
        public void MAW_029_WithoutWeapon_DrawsWeaponFromDeck()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(game.Player1, "CS2_106");
            FixtureGameBuilder.PlayMinion(game, "MAW_029");
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_106");
        }

        [Fact]
        public void MAW_029_WithWeapon_BuffsItInsteadOfDrawing()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.Deck(game.Player1, "CS2_106");
            CardPlayTestHelper.PlayFromHand(game, "CS2_106");
            var weapon = game.Player1.Hero.Weapon;
            int attack = weapon.AttackDamage, durability = weapon.Durability;
            FixtureGameBuilder.PlayMinion(game, "MAW_029");
            Assert.Equal(attack + 1, weapon.AttackDamage);
            Assert.Equal(durability + 1, weapon.Durability);
            Assert.Single(game.Player1.DeckZone);
        }

        [Theory]
        [InlineData(false, 1, 3)]
        [InlineData(true, 4, 6)]
        public void FIR_777_RequiresHeroPowerThisTurn(bool usePower, int attack, int health)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            if (usePower)
                CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            var minion = FixtureGameBuilder.PlayMinion(game, "FIR_777");
            Assert.Equal(attack, minion.AttackDamage);
            Assert.Equal(health, minion.Health);
            Assert.True(minion.HasTaunt);
            Assert.True(minion.HasLifeSteal);
        }

        [Fact]
        public void FIR_777_PowerUsedOnPreviousTurnDoesNotCount()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            var minion = FixtureGameBuilder.PlayMinion(game, "FIR_777");
            Assert.Equal(1, minion.AttackDamage);
            Assert.Equal(3, minion.Health);
        }

        [Fact]
        public void DINO_132_EndOfTurn_DamagesEnemyMinion()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            FixtureGameBuilder.PlayMinion(game, "DINO_132");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, game.Player2.BoardZone.Count);
            Assert.Equal(30, game.Player2.Hero.Health);
            Assert.True(target.IsDead);
        }

        [Fact]
        public void DINO_132_DoesNotTriggerOnOpponentTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            FixtureGameBuilder.PlayMinion(game, "DINO_132");
            CardPlayTestHelper.EndTurn(game);
            var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(5, target.Health);
        }

        [Fact]
        public void TOY_356_Deathrattle_DamagesEnemy()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            var minion = FixtureGameBuilder.PlayMinion(game, "TOY_356");
            Assert.True(minion.IsRush);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", minion);
            Assert.Equal(23, game.Player2.Hero.Health);
        }

        [Fact]
        public void SW_006_Deathrattle_SummonsThreeCostMinion()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            var minion = FixtureGameBuilder.PlayMinion(game, "SW_006");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", minion);
            Assert.Single(game.Player1.BoardZone);
            Assert.Equal(3, game.Player1.BoardZone[0].Card.Cost);
        }

        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 2)]
        public void TOY_516_ComboSummonsCopy(bool combo, int count)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            if (combo)
                CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            var minion = FixtureGameBuilder.PlayMinion(game, "TOY_516");
            Assert.True(minion.IsRush);
            Assert.Equal(count, game.Player1.BoardZone.Count);
            Assert.All(game.Player1.BoardZone, m => Assert.Equal("TOY_516", m.Card.Id));
        }

        [Fact]
        public void TLC_220_OnlyFriendlyElementalSummonsTrigger()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            FixtureGameBuilder.PlayMinion(game, "TLC_220");
            Assert.Equal(30, game.Player2.Hero.Health);
            FixtureGameBuilder.PlayMinion(game, BoardAndWeaponFixture.Yeti);
            Assert.Equal(30, game.Player2.Hero.Health);
            FixtureGameBuilder.PlayMinion(game, "UNG_809");
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.EndTurn(game);
            FixtureGameBuilder.PlayMinion(game, "UNG_809");
            Assert.Equal(30, game.Player1.Hero.Health);
        }

        [Fact]
        public void SW_025_Attack_ReducesBattlecryMinionInHand()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            var battlecry = CardPlayTestHelper.Hand(game, "ETC_418");
            var other = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "SW_025");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(1, battlecry.Cost);
            Assert.Equal(4, other.Cost);
        }

        [Fact]
        public void TOY_810_Attack_BuffsHandMinionsOnly()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
            var minion = (SabberStoneCore.Model.Entities.Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            var spell = CardPlayTestHelper.Hand(game, "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "TOY_810");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Equal(5, minion.AttackDamage);
            Assert.Equal(6, minion.Health);
            Assert.Equal(4, spell.Cost);
        }

        [Theory]
        [InlineData("SW_025", 2)]
        [InlineData("TOY_810", 3)]
        public void WeaponTrigger_AlsoFiresOnBreakingAttack(string id, int attacks)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
            var held = CardPlayTestHelper.Hand(game, "ETC_418");
            CardPlayTestHelper.PlayFromHand(game, id);
            for (int i = 0; i < attacks; i++)
            {
                CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
                if (i + 1 < attacks)
                {
                    CardPlayTestHelper.EndTurn(game);
                    CardPlayTestHelper.EndTurn(game);
                }
            }
            Assert.Null(game.Player1.Hero.Weapon);
            if (id == "SW_025")
                Assert.Equal(0, held.Cost);
            else
                Assert.Equal(4, ((SabberStoneCore.Model.Entities.Minion)held).AttackDamage);
        }

        [Fact]
        public void SW_454_AttackTracksDrawsAndResetsAtTurnBoundary()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            int before = game.Player1.NumCardsDrawnThisTurn;
            CardPlayTestHelper.PlayFromHand(game, "SW_454");
            Assert.Equal(before, game.Player1.Hero.AttackDamage);
            Assert.Equal(before, game.Player1.Hero.Weapon.AttackDamage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            Assert.Equal(before + 2, game.Player1.Hero.AttackDamage);
            Assert.Equal(before + 2, game.Player1.Hero.Weapon.AttackDamage);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
            FixtureGameBuilder.PlayMinion(game, "EX1_050");
            Assert.Equal(2, game.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(0, game.Player1.Hero.AttackDamage);
        }

        [Fact]
        public void SW_454_CloneTracksItsOwnDraws()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "SW_454");
            var clone = game.Clone(resetRandomSeed: false);
            int original = game.Player1.Hero.Weapon.AttackDamage;
            CardPlayTestHelper.PlayFromHand(clone, "CS2_023");
            Assert.Equal(original + 2, clone.Player1.Hero.Weapon.AttackDamage);
            Assert.Equal(original, game.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void SW_454_PreservesWeaponBuffAcrossDrawAndTurnChange()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "SW_454");
            int draws = game.Player1.NumCardsDrawnThisTurn;
            FixtureGameBuilder.PlayMinion(game, "MAW_029");
            Assert.Equal(draws + 1, game.Player1.Hero.Weapon.AttackDamage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            Assert.Equal(draws + 3, game.Player1.Hero.Weapon.AttackDamage);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(1, game.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void SW_454_UpdatesInHandAndKeepsAttackWhenEquipped()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            var weapon = (SabberStoneCore.Model.Entities.Weapon)CardPlayTestHelper.Hand(game, "SW_454");
            int initial = game.Player1.NumCardsDrawnThisTurn;
            Assert.Equal(initial, weapon.AttackDamage);
            CardPlayTestHelper.PlayFromHand(game, "CS2_023");
            Assert.Equal(initial + 2, weapon.AttackDamage);
            CardPlayTestHelper.Play(game, weapon);
            Assert.Same(weapon, game.Player1.Hero.Weapon);
            Assert.Equal(initial + 2, weapon.AttackDamage);
        }

        [Fact]
        public void SW_454_InHandCloneUpdatesIndependently()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            var weapon = (SabberStoneCore.Model.Entities.Weapon)CardPlayTestHelper.Hand(game, "SW_454");
            int initial = weapon.AttackDamage;
            var clone = game.Clone(resetRandomSeed: false);
            var copied = (SabberStoneCore.Model.Entities.Weapon)clone.Player1.HandZone.First(p => p.Card.Id == "SW_454");
            CardPlayTestHelper.PlayFromHand(clone, "CS2_023");
            Assert.Equal(initial + 2, copied.AttackDamage);
            Assert.Equal(initial, weapon.AttackDamage);
            CardPlayTestHelper.Play(clone, copied);
            Assert.Equal(initial + 2, clone.Player1.Hero.Weapon.AttackDamage);
        }

        [Fact]
        public void TTN_715_WhenDrawn_AddsDragon()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.Deck(game.Player1, "TTN_715");
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(2, game.Player1.HandZone.Count);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "TTN_715" && p.Card.Taunt);
            Assert.All(game.Player1.HandZone, p => Assert.True(p.Card.IsRace(Race.DRAGON)));
        }

        [Fact]
        public void RLK_914_Deathrattle_AddsShadowSpell()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            var minion = FixtureGameBuilder.PlayMinion(game, "RLK_914");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", minion);
            Assert.Single(game.Player1.HandZone);
            var card = game.Player1.HandZone[0].Card;
            Assert.Equal(CardType.SPELL, card.Type);
            Assert.Equal(6, card[GameTag.SPELL_SCHOOL]);
        }

        [Fact]
        public void BT_252_HealsTargetAndDiscoversSpell()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            game.Player1.Hero.Damage = 5;
            CardPlayTestHelper.PlayFromHand(game, "BT_252", game.Player1.Hero);
            Assert.Equal(28, game.Player1.Hero.Health);
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
            Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(CardType.SPELL, c.Type));
            var picked = CardPlayTestHelper.Pick(game);
            Assert.Contains(picked, game.Player1.HandZone);
        }

        [Fact]
        public void DMF_187_DiscoverThenReducesAllSpellsIncludingChoice()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            var spell = CardPlayTestHelper.Hand(game, "CS2_029");
            var minion = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "DMF_187");
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => Assert.Equal(CardType.SPELL, c.Type));
            int chosenCost = choices[0].Cost;
            var picked = CardPlayTestHelper.Pick(game);
            Assert.Equal(System.Math.Max(0, chosenCost - 1), picked.Cost);
            Assert.Equal(3, spell.Cost);
            Assert.Equal(4, minion.Cost);
        }

        [Fact]
        public void ETC_326_DiscoversLegendaryMinion()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            FixtureGameBuilder.PlayMinion(game, "ETC_326");
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => { Assert.Equal(CardType.MINION, c.Type); Assert.Equal(Rarity.LEGENDARY, c.Rarity); });
            var picked = CardPlayTestHelper.Pick(game);
            Assert.Contains(picked, game.Player1.HandZone);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ETC_103_ExcludesSpellsCurrentlyInOpponentsDeck(bool opponentHasCards)
        {
            var baseline = BoardAndWeaponFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
            CardPlayTestHelper.ClearDeck(baseline.Player2);
            FixtureGameBuilder.PlayMinion(baseline, "ETC_103");
            var initial = CardPlayTestHelper.ChoiceCards(baseline);
            Assert.Equal(3, initial.Length);
            Assert.All(initial, c =>
            {
                Assert.Equal(CardType.SPELL, c.Type);
                Assert.True(c.Class == CardClass.MAGE ||
                    (c[GameTag.MULTIPLE_CLASSES] & (1 << ((int)CardClass.MAGE - 1))) != 0 || c.MultiClassGroup == 3);
            });

            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
            var ids = initial.Select(c => c.Id).ToArray();
            CardPlayTestHelper.Deck(opponentHasCards ? game.Player2 : game.Player1, ids);
            if (!opponentHasCards)
            {
                CardPlayTestHelper.ClearDeck(game.Player2);
                CardPlayTestHelper.Hand(game, ids[0], game.Player2);
            }
            FixtureGameBuilder.PlayMinion(game, "ETC_103");
            var offered = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, offered.Length);
            if (opponentHasCards)
                Assert.All(offered, card => Assert.DoesNotContain(card.Id, ids));
            else
                Assert.Equal(ids, offered.Select(c => c.Id).ToArray());
            CardPlayTestHelper.Pick(game);
        }

        [Fact]
        public void DiscoverCache_DistinguishesDifferentFilterValues()
        {
            var type = typeof(SabberStoneCore.Tasks.SimpleTasks.DiscoverTask)
                .GetNestedType("DiscoverCriteria", System.Reflection.BindingFlags.NonPublic);
            var ctor = type.GetConstructors()[0];
            object holy = ctor.Invoke(new object[] { CardType.SPELL, CardClass.INVALID, (GameTag.SPELL_SCHOOL, RelaSign.EQ, 5) });
            object shadow = ctor.Invoke(new object[] { CardType.SPELL, CardClass.INVALID, (GameTag.SPELL_SCHOOL, RelaSign.EQ, 6) });
            Assert.NotEqual(holy, shadow);
        }

        [Theory]
        [InlineData("CS2_231", false)]
        [InlineData("CS2_074", false)]
        [InlineData("SCH_350", false)]
        [InlineData("CS2_029", true)]
        [InlineData("SCH_302", true)]
        public void AV_711_CopiesOnlyWhenHoldingAnotherClass(string heldCard, bool copies)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Hand(game, heldCard);
            var original = FixtureGameBuilder.PlayMinion(game, "AV_711");
            Assert.Equal(copies ? 2 : 1, CardPlayTestHelper.Count(game.Player1.BoardZone, "AV_711"));
            if (copies)
            {
                var copy = game.Player1.BoardZone.Single(p => p != original && p.Card.Id == "AV_711");
                Assert.Equal(original.AttackDamage, copy.AttackDamage);
                Assert.Equal(original.Health, copy.Health);
            }
        }

        [Fact]
        public void AV_711_CopiesModifiedStatsAndRespectsBoardLimit()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Hand(game, "CS2_029");
            var agent = (SabberStoneCore.Model.Entities.Minion)CardPlayTestHelper.Hand(game, "AV_711");
            agent.AttackDamage = 5;
            CardPlayTestHelper.Play(game, agent);
            Assert.All(game.Player1.BoardZone.Where(p => p.Card.Id == "AV_711"), p => Assert.Equal(5, p.AttackDamage));
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "AV_711"));
            CardPlayTestHelper.Clear(game.Player1.BoardZone);
            for (int i = 0; i < 6; i++) CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            FixtureGameBuilder.PlayMinion(game, "AV_711");
            Assert.Equal(7, game.Player1.BoardZone.Count);
            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "AV_711"));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void JAIL_875_AttackDiscoversDruidCardAndDiscountsItByHeroAttack(bool lastDurability)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
            CardPlayTestHelper.PlayFromHand(game, "JAIL_875");
            game.Player1.Hero.Weapon.AttackDamage = 3;
            if (lastDurability) game.Player1.Hero.Weapon.Damage = 3;
            int attack = game.Player1.Hero.AttackDamage;
            Assert.Equal(3, attack);
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.Equal(3, choices.Length);
            Assert.All(choices, c => Assert.True(c.Class == CardClass.DRUID ||
                (c[GameTag.MULTIPLE_CLASSES] & (1 << ((int)CardClass.DRUID - 1))) != 0 || c.MultiClassGroup == 2));
            int originalCost = choices[0].Cost;
            var clone = game.Clone(resetRandomSeed: false);
            var clonedPick = CardPlayTestHelper.Pick(clone);
            Assert.Equal(System.Math.Max(0, originalCost - attack), clonedPick.Cost);
            Assert.NotNull(game.Player1.Choice);
            var picked = CardPlayTestHelper.Pick(game);
            Assert.Equal(System.Math.Max(0, originalCost - attack), picked.Cost);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DMF_107_OpponentDamagePreventsSecret(bool opponentDealsDamage)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "DMF_107");
            CardPlayTestHelper.PlayFromHand(game, "CS2_062"); // damage on owner's turn does not count
            CardPlayTestHelper.EndTurn(game);
            if (opponentDealsDamage)
                CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(opponentDealsDamage ? 1 : 0, game.Player1.SecretZone.Count);
            Assert.Equal(opponentDealsDamage ? 1 : 4, game.Player1.HandZone.Count);
        }

        [Fact]
        public void DMF_107_DamageToArmorAlsoPreventsSecret()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            game.Player1.Hero.Armor = 10;
            CardPlayTestHelper.PlayFromHand(game, "DMF_107");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            CardPlayTestHelper.EndTurn(game);
            Assert.Single(game.Player1.SecretZone);
            Assert.Equal(30, game.Player1.Hero.Health);
        }

        [Fact]
        public void VAC_960_AttackSummonsOneCostMinionFromDeck()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Raider);
            CardPlayTestHelper.PlayFromHand(game, "VAC_960");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Single(game.Player1.BoardZone);
            Assert.Equal(BoardAndWeaponFixture.Raider, game.Player1.BoardZone[0].Card.Id);
            Assert.Single(game.Player1.DeckZone);
            Assert.Equal(BoardAndWeaponFixture.Yeti, game.Player1.DeckZone[0].Card.Id);
        }

        [Fact]
        public void VAC_960_FullBoardLeavesCardInDeck()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Raider);
            for (int i = 0; i < 7; i++) CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "VAC_960");
            CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
            Assert.Single(game.Player1.DeckZone);
            Assert.Equal(7, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void SW_063_GrantsWindfuryOnlyToAdjacentMinionsAndRemovesIt()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            var left = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            var right = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Raptor);
            var far = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
            var source = CardPlayTestHelper.Hand(game, "SW_063");
            var action = game.Player1.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.PlayCardTask>()
                .First(o => object.ReferenceEquals(o.Source, source) && o.ZonePosition == 1);
            Assert.True(game.Process(action));
            Assert.True(left.HasWindfury);
            Assert.True(right.HasWindfury);
            Assert.False(far.HasWindfury);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", (SabberStoneCore.Model.Entities.Minion)source);
            Assert.False(left.HasWindfury);
            Assert.False(right.HasWindfury);
        }

        [Fact]
        public void SW_063_GrantsAndRemovesSecondAttackAfterFirstAttack()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            var minion = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Attack(game, minion, game.Player2.Hero);
            Assert.True(minion.IsExhausted);
            var aura = FixtureGameBuilder.PlayMinion(game, "SW_063");
            Assert.True(minion.HasWindfury);
            Assert.False(minion.IsExhausted);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", aura);
            Assert.False(minion.HasWindfury);
            Assert.True(minion.IsExhausted);
        }

        [Fact]
        public void SW_063_OverlappingAurasSurviveRemovalAndClone()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            var target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            var first = FixtureGameBuilder.PlayMinion(game, "SW_063");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            var second = CardPlayTestHelper.Hand(game, "SW_063");
            var action = game.Player1.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.PlayCardTask>()
                .First(o => object.ReferenceEquals(o.Source, second) && o.ZonePosition == 2);
            Assert.True(game.Process(action));
            Assert.True(target.HasWindfury);
            var clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.PlayFromHand(clone, "EX1_332", clone.Player1.BoardZone.First(m => m.Id == first.Id));
            Assert.True(clone.Player1.BoardZone.First(m => m.Id == target.Id).HasWindfury);
            Assert.True(target.HasWindfury);
        }

        [Fact]
        public void WC_040_IncreasesEnemySpellCostAndStopsWhenSilenced()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
            var enemySpell = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
            var enemyMinion = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
            var friendlySpell = CardPlayTestHelper.Hand(game, "CS2_029");
            var source = FixtureGameBuilder.PlayMinion(game, "WC_040");
            Assert.True(source.HasTaunt);
            Assert.Equal(6, enemySpell.Cost);
            Assert.Equal(4, enemyMinion.Cost);
            Assert.Equal(4, friendlySpell.Cost);
            CardPlayTestHelper.Deck(game.Player2, "CS2_023");
            CardPlayTestHelper.EndTurn(game);
            var newSpell = game.Player2.HandZone.First(p => p.Card.Id == "CS2_023");
            Assert.Equal(5, newSpell.Cost);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", source);
            Assert.Equal(4, enemySpell.Cost);
            Assert.Equal(3, newSpell.Cost);
        }

        [Fact]
        public void ETC_312_SetsHeroPowerCostAndLosesDurability()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "ETC_312");
            Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero);
            Assert.Null(game.Player1.Hero.Weapon);
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
        }

        [Fact]
        public void ETC_081_ImmunityOnlyDuringOwnersTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            FixtureGameBuilder.PlayMinion(game, "ETC_081");
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(30, game.Player1.Hero.Health);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
            Assert.Equal(24, game.Player1.Hero.Health);
            CardPlayTestHelper.EndTurn(game);
            Assert.True(game.Player1.Hero.IsImmune);
        }

        [Fact]
        public void ETC_081_OverlappingImmunitySurvivesTurnAndSilence()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            var ganis = CardPlayTestHelper.Board(game.Player1, "GVG_021");
            FixtureGameBuilder.PlayMinion(game, "ETC_081");
            Assert.True(game.Player1.Hero.IsImmune);
            CardPlayTestHelper.EndTurn(game);
            Assert.True(game.Player1.Hero.IsImmune);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", ganis);
            Assert.False(game.Player1.Hero.IsImmune);
            CardPlayTestHelper.EndTurn(game);
            Assert.True(game.Player1.Hero.IsImmune);
        }

        [Fact]
        public void TIME_606_HeroPowerCostTracksHandSize()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Hand(game, "GAME_005");
            CardPlayTestHelper.Hand(game, "GAME_005");
            CardPlayTestHelper.Hand(game, "GAME_005");
            CardPlayTestHelper.Hand(game, "CS2_023");
            FixtureGameBuilder.PlayMinion(game, "TIME_606");
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
            CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == "GAME_005"));
            Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
            CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == "CS2_023"));
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
        }

        [Fact]
        public void TIME_606_CloneAndSilenceRemoveConditionalDiscount()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Hand(game, "GAME_005");
            CardPlayTestHelper.Hand(game, "GAME_005");
            CardPlayTestHelper.Hand(game, "CS2_023");
            var source = FixtureGameBuilder.PlayMinion(game, "TIME_606");
            Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
            var clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Play(clone, clone.Player1.HandZone.First(p => p.Card.Id == "CS2_023"));
            Assert.Equal(2, clone.Player1.Hero.HeroPower.Cost);
            Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", source);
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
        }

        [Fact]
        public void TIME_606_DiscountAppliesToReplacedHeroPower()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
            var source = FixtureGameBuilder.PlayMinion(game, "TIME_606");
            FixtureGameBuilder.PlayMinion(game, "AT_132");
            Assert.Equal("AT_132_HUNTER", game.Player1.Hero.HeroPower.Card.Id);
            Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(27, game.Player2.Hero.Health);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", source);
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
        }

        [Fact]
        public void VAC_435_DiscountsFirstSpellEachTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            var first = CardPlayTestHelper.Hand(game, "CS2_023");
            var second = CardPlayTestHelper.Hand(game, "CS2_024");
            var minion = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
            FixtureGameBuilder.PlayMinion(game, "VAC_435");
            Assert.Equal(1, first.Cost);
            Assert.Equal(0, second.Cost);
            Assert.Equal(4, minion.Cost);
            CardPlayTestHelper.Play(game, first);
            Assert.Equal(2, second.Cost);
            Assert.Equal(3, first.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, second.Cost);
            CardPlayTestHelper.PlayFromHand(game, "GAME_005");
            Assert.Equal(0, second.Cost);
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(0, second.Cost);
        }

        [Fact]
        public void VAC_435_CloneAndSilenceRemoveDiscountIndependently()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.Hand(game, "CS2_023");
            var held = CardPlayTestHelper.Hand(game, "CS2_024");
            var source = FixtureGameBuilder.PlayMinion(game, "VAC_435");
            var clone = game.Clone(resetRandomSeed: false);
            CardPlayTestHelper.Play(clone, clone.Player1.HandZone.First(p => p.Card.Id == "CS2_023"));
            Assert.Equal(2, clone.Player1.HandZone.First(p => p.Card.Id == "CS2_024").Cost);
            Assert.Equal(0, held.Cost);
            CardPlayTestHelper.PlayFromHand(game, "EX1_332", source);
            Assert.Equal(2, held.Cost);
        }

        [Fact]
        public void JAM_014_TransformsFriendlyMinionIntoBuffedCopy()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            var target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            var source = CardPlayTestHelper.Hand(game, "JAM_014");
            FixtureGameBuilder.PlayMinion(game, "END_021");
            CardPlayTestHelper.Play(game, source, target);
            var copies = game.Player1.BoardZone.Where(m => m.Card.Id == "JAM_014").ToArray();
            Assert.Equal(2, copies.Length);
            Assert.All(copies, m => { Assert.Equal(6, m.AttackDamage); Assert.Equal(5, m.Health); Assert.True(m.HasTaunt); });
        }

        [Fact]
        public void JAM_014_CanBePlayedWithoutFriendlyTarget()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            FixtureGameBuilder.PlayMinion(game, "JAM_014");
            Assert.Single(game.Player1.BoardZone);
        }

        [Fact]
        public void JAM_014_CannotTargetEnemyMinion()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
            var friendly = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            var enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            var source = CardPlayTestHelper.Hand(game, "JAM_014");
            Assert.Null(CardPlayTestHelper.PlayOption(game, source, enemy));
            Assert.NotNull(CardPlayTestHelper.PlayOption(game, source, friendly));
        }

        [Fact]
        public void SCH_302_ShieldsEnemyAndSummonsOneOneCopy()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            target.Damage = 2;
            target.HasWindfury = true;
            CardPlayTestHelper.PlayFromHand(game, "SCH_302", target);
            Assert.True(target.HasDivineShield);
            Assert.Single(game.Player1.BoardZone);
            var copy = game.Player1.BoardZone[0];
            Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
            Assert.Equal(1, copy.AttackDamage);
            Assert.Equal(1, copy.Health);
            Assert.True(copy.HasDivineShield);
            Assert.True(copy.HasWindfury);
        }

        [Fact]
        public void SCH_302_FullBoardStillGivesShield()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            var target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
            for (int i = 0; i < 7; i++) CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "SCH_302", target);
            Assert.True(target.HasDivineShield);
            Assert.Equal(7, game.Player1.BoardZone.Count);
        }

        [Fact]
        public void SCH_302_CopyRetainsDeathrattle()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
            var target = CardPlayTestHelper.Board(game.Player2, "EX1_096");
            CardPlayTestHelper.PlayFromHand(game, "SCH_302", target);
            var copy = game.Player1.BoardZone[0];
            Assert.True(copy.HasDeathrattle);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", copy);
            Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Yeti);
            Assert.Empty(game.Player1.DeckZone);
        }

        [Fact]
        public void DiscoverRunePool_ExcludesThreeRuneCards()
        {
            for (int sample = 0; sample < 50; sample++)
            {
                var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
                for (int i = 0; i < sample; i++) game.Random.Next();
                CardPlayTestHelper.PlayFromHand(game, "TLC_435");
                Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(
                    card[GameTag.COST_BLOOD] + card[GameTag.COST_FROST] + card[GameTag.COST_UNHOLY] < 3,
                    $"Three-rune card in Discover: {card.Id}"));
            }
        }

        [Fact]
        public void DiscoverFromDeck_StillAllowsThreeRuneCard()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            CardPlayTestHelper.Deck(game.Player1, "RLK_063");
            CardPlayTestHelper.PlayFromHand(game, "TLC_515");
            Assert.Single(CardPlayTestHelper.ChoiceCards(game));
            Assert.Equal("RLK_063", CardPlayTestHelper.ChoiceCards(game)[0].Id);
        }

        [Fact]
        public void ClassPool_ContainsBothClassesOfDualClassCard()
        {
            var pools = SabberStoneCore.Model.Cards.FormatTypeClassCards(FormatType.FT_WILD);
            Assert.Contains(pools[CardClass.PRIEST], c => c.Id == "SCH_302");
            Assert.Contains(pools[CardClass.PALADIN], c => c.Id == "SCH_302");
            Assert.DoesNotContain(pools[CardClass.MAGE], c => c.Id == "SCH_302");
            Assert.Contains(pools[CardClass.DRUID], c => c.Id == "CFM_715");
            Assert.Contains(pools[CardClass.ROGUE], c => c.Id == "CFM_715");
            Assert.Contains(pools[CardClass.SHAMAN], c => c.Id == "CFM_715");
            Assert.DoesNotContain(pools[CardClass.MAGE], c => c.Id == "CFM_715");
            Assert.Contains(pools[CardClass.MAGE], c => c.Id == BoardAndWeaponFixture.Yeti);
        }

        [Fact]
        public void BT_252_CanDiscoverDualClassPriestSpell()
        {
            bool found = false;
            // Native spell registrations shift the random stream; scan 2000 samples
            // while keeping the complete Priest/Paladin pool.
            for (int sample = 0; sample < 2000 && !found; sample++)
            {
                var game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
                for (int i = 0; i < sample; i++) game.Random.Next();
                CardPlayTestHelper.PlayFromHand(game, "BT_252", game.Player1.Hero);
                found = CardPlayTestHelper.ChoiceCards(game).Any(card => card.Id == "SCH_302");
            }
            Assert.True(found, "Priest/Palladin spell SCH_302 never appeared in the Discover pool");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TLC_463_DiscardsFromTheCorrectHand(bool kindred)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            if (kindred)
            {
                CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Croc);
                CardPlayTestHelper.PassRound(game);
            }
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            var ownCard = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player1);
            var enemyCard = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
            FixtureGameBuilder.PlayMinion(game, "TLC_463");
            Assert.Equal(!kindred, game.Player2.HandZone.Contains(enemyCard));
            Assert.Equal(kindred, game.Player1.HandZone.Contains(ownCard));
        }

        [Fact]
        public void TLC_463_KindredTriggersTheOpponentsDiscardEffects()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
            CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Croc);
            CardPlayTestHelper.PassRound(game);
            CardPlayTestHelper.Clear(game.Player1.HandZone);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.Hand(game, "RLK_532", game.Player2);
            FixtureGameBuilder.PlayMinion(game, "TLC_463");
            Assert.Contains(game.Player2.BoardZone, p => p.Card.Id == "RLK_532");
            Assert.DoesNotContain(game.Player1.BoardZone, p => p.Card.Id == "RLK_532");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void BT_021_DiscoversMageMinionOrKeepsAllWithNoDeckMinions(bool hasDeckMinion)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
            CardPlayTestHelper.Deck(game.Player1, hasDeckMinion ? BoardAndWeaponFixture.Yeti : "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "BT_021");
            if (hasDeckMinion)
            {
                var choices = CardPlayTestHelper.ChoiceCards(game);
                Assert.Equal(3, choices.Length);
                Assert.All(choices, card => Assert.Equal(CardType.MINION, card.Type));
                CardPlayTestHelper.Pick(game);
                Assert.Single(game.Player1.HandZone);
            }
            else
            {
                Assert.Null(game.Player1.Choice);
                Assert.Equal(3, game.Player1.HandZone.Count);
                Assert.All(game.Player1.HandZone, p => Assert.Equal(CardType.MINION, p.Card.Type));
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void RLK_025_DiscoversFrostRuneOnlyIfTargetDies(bool lethal)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            var target = CardPlayTestHelper.Board(game.Player2, lethal ? BoardAndWeaponFixture.Raider : BoardAndWeaponFixture.Yeti);
            CardPlayTestHelper.PlayFromHand(game, "RLK_025", target);
            if (!lethal) { Assert.Null(game.Player1.Choice); Assert.Equal(2, target.Health); return; }
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.NotEmpty(choices);
            Assert.All(choices, c => { Assert.True(c[GameTag.COST_FROST] > 0); Assert.True(c[GameTag.COST_BLOOD] + c[GameTag.COST_FROST] + c[GameTag.COST_UNHOLY] < 3); });
            CardPlayTestHelper.Pick(game);
        }

        [Theory]
        [InlineData("RLK_116")]
        [InlineData("CORE_RLK_116")]
        public void RLK_116_RequiresFriendlyUndeadDeathAndDiscoversUnholyRune(string id)
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            FixtureGameBuilder.PlayMinion(game, id);
            Assert.Null(game.Player1.Choice);
            var undead = CardPlayTestHelper.Board(game.Player1, "RLK_113");
            FixtureGameBuilder.Kill(game, undead);
            FixtureGameBuilder.PlayMinion(game, id);
            var choices = CardPlayTestHelper.ChoiceCards(game);
            Assert.NotEmpty(choices);
            Assert.All(choices, c => { Assert.True(c[GameTag.COST_UNHOLY] > 0); Assert.True(c[GameTag.COST_BLOOD] + c[GameTag.COST_FROST] + c[GameTag.COST_UNHOLY] < 3); });
            CardPlayTestHelper.Pick(game);
        }

        [Fact]
        public void RLK_116_SeesFriendlyUndeadDeathOnOpponentTurn()
        {
            var game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
            var undead = CardPlayTestHelper.Board(game.Player1, "RLK_113");
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "CS2_076", undead);
            CardPlayTestHelper.EndTurn(game);
            FixtureGameBuilder.PlayMinion(game, "RLK_116");
            Assert.NotEmpty(CardPlayTestHelper.ChoiceCards(game));
        }
    }
}
