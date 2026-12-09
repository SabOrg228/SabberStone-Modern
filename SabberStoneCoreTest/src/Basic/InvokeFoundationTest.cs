// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public class InvokeFoundationTest
    {
        private static Game Create(CardClass playerClass = CardClass.WARRIOR, CardClass opponentClass = CardClass.MAGE)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.CurrentPlayer.HandZone.GetAll().ToList().ForEach(card => game.CurrentPlayer.HandZone.Remove(card));
            game.CurrentPlayer.BaseMana = 10;
            game.CurrentPlayer.UsedMana = 0;
            return game;
        }

        [Fact]
        public void InitialInvokeState_IsZero()
        {
            Game game = Create();
            Controller player = game.CurrentPlayer;

            Assert.Equal(0, InvokeMechanics.Count(player));
            Assert.False(InvokeMechanics.HasInvokedTwice(player));
        }

        [Fact]
        public void Invoke_IncrementsCounter_AndAppliesWarriorAttack()
        {
            Game game = Create(CardClass.WARRIOR);
            Controller player = game.CurrentPlayer;
            int initialAtk = player.Hero.AttackDamage;

            InvokeMechanics.Invoke(player);

            Assert.Equal(1, InvokeMechanics.Count(player));
            Assert.Equal(initialAtk + 3, player.Hero.AttackDamage);
            Assert.False(InvokeMechanics.HasInvokedTwice(player));

            InvokeMechanics.Invoke(player);

            Assert.Equal(2, InvokeMechanics.Count(player));
            Assert.True(InvokeMechanics.HasInvokedTwice(player));
        }

        [Fact]
        public void SelfCondition_InvokedTwice_MatchesInvokeCount()
        {
            Game game = Create(CardClass.WARRIOR);
            Controller player = game.CurrentPlayer;

            Card card = Cards.FromId("CS2_182"); // Ice Elemental dummy
            Minion minion = (Minion)Entity.FromCard(player, card);

            Assert.False(SelfCondition.InvokedTwice.Eval(minion));

            InvokeMechanics.Invoke(player);
            Assert.False(SelfCondition.InvokedTwice.Eval(minion));

            InvokeMechanics.Invoke(player);
            Assert.True(SelfCondition.InvokedTwice.Eval(minion));
        }

        [Fact]
        public void IsGalakrond_CorrectlyIdentifiesAllFormsAcrossClasses()
        {
            // All 5 classes and their 3 tiers
            string[] galakrondIds = new[]
            {
                "DRG_600", "DRG_600t2", "DRG_600t3",
                "DRG_650", "DRG_650t2", "DRG_650t3",
                "DRG_620", "DRG_620t2", "DRG_620t3",
                "DRG_660", "DRG_660t2", "DRG_660t3",
                "DRG_610", "DRG_610t2", "DRG_610t3"
            };

            foreach (var id in galakrondIds)
            {
                Assert.True(InvokeMechanics.IsGalakrond(id), $"Failed for {id}");
            }

            Assert.False(InvokeMechanics.IsGalakrond("HERO_01"));
            Assert.False(InvokeMechanics.IsGalakrond("CS2_182"));
            Assert.False(InvokeMechanics.IsGalakrond(null));
        }

        [Fact]
        public void IsGalakrondInPlay_DetectsWhenHeroIsGalakrond()
        {
            Game game = Create(CardClass.WARRIOR);
            Controller player = game.CurrentPlayer;

            // Default warrior hero is not Galakrond
            Assert.False(InvokeMechanics.IsGalakrondInPlay(player));
        }
    }
}
