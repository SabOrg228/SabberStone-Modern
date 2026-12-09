// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class CompositionEffectsTest
    {
        // Arrange an explicit native recipe; execution of the resulting minion
        // still uses legal public play, choice, attack and end-turn actions.
        private static Card[] Templates() => (Card[])typeof(Game).Assembly
            .GetType("SabberStoneCore.CardSets.Standard.AssembleTemplates", true)
            .GetMethod("GetCards", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        internal static Card Compose(string primary, string first, string second)
        {
            Card[] cards = Templates();
            return (Card)typeof(Game).Assembly.GetType("SabberStoneCore.Actions.AssembleHalfCompiler", true)
                .GetMethod("Compose", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null,
                    new object[] { cards.Single(c => c.Id == primary), cards.Single(c => c.Id == first), cards.Single(c => c.Id == second) });
        }

        internal static Minion Play(Game g, string primary, string first, string second)
        {
            Card card = Compose(primary, first, second);
            Minion entity = (Minion)Entity.FromCard(g.Player1, card);
            g.Player1.HandZone.Add(entity);
            CardPlayTestHelper.Play(g, entity);
            return entity;
        }

        // The residual of (JAIL_446, second Hero Power) was closed by every source composes now.
        // The test name keeps "Residual" because the baseline gate matches tests by name.
        private static readonly string[] NotComposable = new string[0];

        [Fact]
        public void NativeCatalog_AllSourcesComposeTheirOwnDefinition_ExceptTheDocumentedResidual()
        {
            Card[] cards = Templates();
            Assert.Equal(299, cards.Length);
            var errors = new List<string>();
            var rejected = new List<string>();
            foreach (Card card in cards)
                try { Compose(card.Id, card.Id, card.Id); }
                catch (TargetInvocationException e) { rejected.Add(card.Id); errors.Add(card.Id + ": " + e.InnerException.Message); }
            Assert.True(rejected.SequenceEqual(NotComposable), string.Join(Environment.NewLine, errors));
        }

        [Fact]
        public void Sampler_NeverOffersASourceThatCannotCompose()
        {
            var mechanics = typeof(Game).Assembly.GetType("SabberStoneCore.Actions.AssembleMechanics", true);
            var composable = mechanics.GetMethod("Composable", BindingFlags.NonPublic | BindingFlags.Static);
            foreach (Card card in Templates())
                Assert.Equal(!NotComposable.Contains(card.Id), (bool)composable.Invoke(null, new object[] { card }));
        }

        [Fact]
        public void SelfRetriggering_AttackTriggerPlusAttackRecipe_IsRejected()
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            MethodInfo tryCompose = typeof(Game).Assembly
                .GetType("SabberStoneCore.Actions.AssembleHalfCompiler", true)
                .GetMethod("TryCompose", flags);
            Card shell = Cards.FromId("CAP_005");   // attack trigger: "Whenever a friendly ... minion attacks"
            Card bottom = Cards.FromId("BE_999");   // "attack a random enemy"

            object result = tryCompose.Invoke(null, new object[] { shell, shell, bottom });

            System.Type type = result.GetType();
            bool supported = (bool)type.GetProperty("Supported",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(result);
            Assert.False(supported);
        }

        [Fact]
        public void PrizeVendor_WithAcolyteBottom_DrawsOnlyForOwner_OnPlayAndDeath()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182", "CS2_182");
            CardPlayTestHelper.Deck(g.Player2, "CS2_182", "CS2_182", "CS2_182");
            Minion result = Play(g, "CORE_DMF_067", "CORE_DMF_067", "CORE_RLK_121");
            Assert.Single(g.Player1.HandZone);
            Assert.Empty(g.Player2.HandZone);
            Assert.Equal(2, g.Player1.DeckZone.Count);
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", result);
            Assert.Equal(2, g.Player1.HandZone.Count);
            Assert.Empty(g.Player2.HandZone);
            Assert.Single(g.Player1.DeckZone);
        }

        [Fact]
        public void Golem_WithSlithererBottom_ChoosesCthunAbilityOnlyOnDeath()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion result = Play(g, "BE_861", "BE_861", "BE_204");
            Assert.Equal(4, g.Player1.UsedMana);
            Assert.True(result.HasTaunt);
            Assert.Equal(1, result[GameTag.REBORN]);
            Assert.Null(g.Player1.Choice);
            FixtureGameBuilder.Kill(g, result);
            Assert.Equal(4, g.Player1.Choice.Choices.Count);
            PlayerTask servants = g.Player1.Options().Single(o => o is ChooseTask pick &&
                g.IdEntityDic[pick.Choices.Single()].Card.Id == "BE_013t4");
            Assert.True(g.Process(servants));
            Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == "BE_013t5"));
            Assert.All(g.Player1.BoardZone.Where(m => m.Card.Id == "BE_013t5"), m =>
            { Assert.Equal(2, m.AttackDamage); Assert.Equal(3, m.Health); });
        }

        [Fact]
        public void Thassarian_WithRunthakTop_TriggersDamageOnAttack_WithoutOldHandBuff()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion held = (Minion)CardPlayTestHelper.Hand(g, "CS2_231");
            // A 4/5 survives the 2 damage of "Whenever this attacks", so the attack itself is not cancelled.
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            Minion result = Play(g, "RLK_223", "CS3_025", "RLK_223");
            Assert.Equal(1, result[GameTag.RUSH]);
            Assert.Equal(0, result[GameTag.REBORN]);
            Assert.False(result.HasDeathrattle);
            Assert.Equal(30, g.Player2.Hero.Health);
            CardPlayTestHelper.Attack(g, result, enemy);
            // The trigger picks a random enemy before combat: the hero lost 2, or the minion took 2 and then 3 more.
            Assert.True(g.Player2.Hero.Health == 28 ? enemy.Damage == 3 : enemy.IsDead,
                $"hero {g.Player2.Hero.Health}, enemy damage {enemy.Damage}");
            Assert.Equal(1, held.AttackDamage);
            Assert.Equal(1, held.Health);
        }

        [Fact]
        public void PageturnerTop_OnlyFriendlyElementalSummonsTriggerDonorEffect()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182");
            Play(g, "TLC_220", "TLC_220", "END_026");
            CardPlayTestHelper.PlayFromHand(g, "CS2_231");
            Assert.Empty(g.Player1.HandZone);
            CardPlayTestHelper.PlayFromHand(g, "CS2_033");
            Assert.Single(g.Player1.HandZone);
        }

        [Fact]
        public void FullHealthTop_TriggersOnlyWhenUndamaged()
        {
            Game damaged = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(damaged.Player1, "CS2_182", "CS2_182");
            Minion result = Play(damaged, "CATA_305", "CATA_305", "END_026");
            CardPlayTestHelper.PlayFromHand(damaged, "CS2_008", result);
            Assert.True(damaged.Process(damaged.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Empty(damaged.Player1.HandZone);

            Game healthy = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(healthy.Player1, "CS2_182", "CS2_182");
            Play(healthy, "CATA_305", "CATA_305", "END_026");
            Assert.True(healthy.Process(healthy.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Single(healthy.Player1.HandZone);
        }

        [Fact]
        public void EnemyDeathTop_TriggersOnlyDuringOwnersTurn()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182", "CS2_182");
            Play(g, "BE_996", "BE_996", "END_026");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", enemy);
            Assert.Equal(2, g.Player1.DeckZone.Count);
            Assert.True(g.Process(g.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", enemy);
            Assert.Equal(2, g.Player1.DeckZone.Count);
        }

        [Fact]
        public void SpellOnMinionTop_IgnoresSpellsTargetingHeroes()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182");
            Play(g, "END_026", "END_026", "END_026");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player2.Hero);
            Assert.Equal(2, g.Player1.DeckZone.Count);
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_231");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", enemy);
            Assert.Single(g.Player1.DeckZone);
        }

        [Fact]
        public void DamagedMinionBottom_ScalesBuffWithBothBoards()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion friendly = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", friendly);
            CardPlayTestHelper.PlayFromHand(g, "CS2_008", enemy);
            Card template = Templates().Single(c => c.Id == "TIME_871");
            Minion result = Play(g, "TIME_871", "TIME_871", "TIME_871");
            Assert.Equal(template[GameTag.ATK] + 4, result.AttackDamage);
            Assert.Equal(template.Health + 4, result.Health);
        }

        [Fact]
        public void ReplacedBottom_UsesIndependentOtherMinionDamage()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion friendly = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
            Minion result = Play(g, "TIME_871", "TIME_871", "UNG_848");
            Assert.Equal(2, friendly.Damage);
            Assert.Equal(2, enemy.Damage);
            Assert.Equal(0, result.Damage);
        }

        [Fact]
        public void Whelp_WithTime100Top_DrawsAtTurnEnd_WithoutOldHandBuff()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182");
            Minion held = (Minion)CardPlayTestHelper.Hand(g, "CS2_231");
            Minion result = Play(g, "END_026", "TIME_100", "END_026");
            Assert.True(result.HasDivineShield);
            Assert.Single(g.Player1.HandZone);
            Assert.True(g.Process(g.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
            Assert.Equal(2, g.Player1.HandZone.Count);
            Assert.Equal(1, held.AttackDamage);
            Assert.Equal(1, held.Health);
        }
    }
}
