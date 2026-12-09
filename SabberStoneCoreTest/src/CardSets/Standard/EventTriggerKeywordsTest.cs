#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
#endregion
using Xunit;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public sealed class EventTriggerKeywordsTest
    {
        [Fact]
        public void Unregistered_BAR_025_Frenzy_GainsDivineShieldAfterSurvivingDamage()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            IPlayable entity = Generic.DrawCard(game.CurrentPlayer, Cards.FromId("BAR_025"));
            game.Process(PlayCardTask.Minion(game.CurrentPlayer, entity));
            Minion minion = (Minion)entity;

            DamageWithMageHeroPower(game, minion);
            Assert.True(minion.HasDivineShield);
            Assert.Equal(1, minion.Damage);

            DamageWithMageHeroPower(game, minion);
            Assert.False(minion.HasDivineShield);
            Assert.Equal(1, minion.Damage);

            DamageWithMageHeroPower(game, minion);
            Assert.False(minion.HasDivineShield);
            Assert.Equal(2, minion.Damage);
        }

        [Fact]
        public void Unregistered_BAR_896_Frenzy_DrawsOnceAfterSurvivingDamage()
        {
            Game game = CreateGame(CardClass.MAGE, CardClass.MAGE);
            IPlayable entity = Generic.DrawCard(game.CurrentPlayer, Cards.FromId("BAR_896"));
            game.Process(PlayCardTask.Minion(game.CurrentPlayer, entity));
            Minion minion = (Minion)entity;
            int handBeforeDamage = game.CurrentPlayer.HandZone.Count;

            DamageWithMageHeroPower(game, minion);
            Assert.Equal(handBeforeDamage + 1, game.CurrentPlayer.HandZone.Count);

            DamageWithMageHeroPower(game, minion);
            Assert.Equal(handBeforeDamage + 1, game.CurrentPlayer.HandZone.Count);
        }

        [Fact]
        public void AT_011_Overheal_RequiresExcessHealing()
        {
            Game exactHealGame = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            Minion exactHealChampion = PlayMinion(exactHealGame, "Holy Champion");
            exactHealChampion.Damage = 2;
            int exactHealAttack = exactHealChampion.AttackDamage;
            PlaySpell(exactHealGame, "Holy Nova");

            Assert.Equal(0, exactHealChampion.Damage);
            Assert.Equal(exactHealAttack, exactHealChampion.AttackDamage);

            Game excessHealGame = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            Minion excessHealChampion = PlayMinion(excessHealGame, "Holy Champion");
            excessHealChampion.Damage = 1;
            int excessHealAttack = excessHealChampion.AttackDamage;
            PlaySpell(excessHealGame, "Holy Nova");

            Assert.Equal(0, excessHealChampion.Damage);
            Assert.Equal(excessHealAttack + 2, excessHealChampion.AttackDamage);
        }

        [Fact]
        public void CFM_606_Overheal_RequiresExcessHealing()
        {
            Game exactHealGame = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            Minion exactHealGeode = PlayMinion(exactHealGame, "Mana Geode");
            exactHealGeode.Damage = 2;
            PlaySpell(exactHealGame, "Holy Nova");
            Assert.Single(exactHealGame.CurrentPlayer.BoardZone);

            Game fullHealthGame = CreateGame(CardClass.PRIEST, CardClass.PRIEST);
            PlayMinion(fullHealthGame, "Mana Geode");
            PlaySpell(fullHealthGame, "Holy Nova");
            Assert.Equal(2, fullHealthGame.CurrentPlayer.BoardZone.Count);
        }

        private static Minion PlayMinion(Game game, string cardName)
        {
            IPlayable entity = Generic.DrawCard(game.CurrentPlayer, Cards.FromName(cardName));
            game.Process(PlayCardTask.Minion(game.CurrentPlayer, entity));
            return (Minion)entity;
        }

        private static void PlaySpell(Game game, string cardName)
        {
            IPlayable spell = Generic.DrawCard(game.CurrentPlayer, Cards.FromName(cardName));
            game.Process(PlayCardTask.Spell(game.CurrentPlayer, spell));
        }

        private static void DamageWithMageHeroPower(Game game, Minion minion)
        {
            game.CurrentPlayer.Hero.HeroPower.IsExhausted = false;
            game.Process(HeroPowerTask.Any(game.CurrentPlayer, minion));
        }

        private static Game CreateGame(CardClass player1Class, CardClass player2Class)
        {
            Game game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = player1Class,
                Player2HeroClass = player2Class,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }
    }
}
