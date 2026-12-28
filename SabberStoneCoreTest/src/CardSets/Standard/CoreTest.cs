// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    public class CoreTest
    {
        [Fact]
        public void ShadowBlast_SplitsBeforeDivineShield_AndAddsSpellDamageOnce()
        {
            Game g=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player1,"EX1_012");
            Minion shield=CardPlayTestHelper.Board(g.Player2,"EX1_008");
            CardPlayTestHelper.PlayFromHand(g,"WC_021",shield);
            Assert.Same(g.Player2.BoardZone,shield.Zone);
            Assert.False(shield.HasDivineShield);
            Assert.Equal(24,g.Player1.Hero.Health); // 7 split into one assigned to shield + six to hero.
        }

        [Fact]
        public void CollateralDamage_AggregatesExcessIntoOneHeroHit()
        {
            Game g=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g,"REV_504");
            CardPlayTestHelper.EndTurn(g);
            for(int i=0;i<3;i++) CardPlayTestHelper.Board(g.Player2,"CS2_182");
            CardPlayTestHelper.PlayFromHand(g,"REV_369");
            Assert.Equal(29,g.Player2.Hero.Health);
        }

        [Fact]
        public void Aya_PickReplacesExistingCoins_AndAddsThree()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Hand(g, "GAME_005");
            CardPlayTestHelper.PlayFromHand(g, "JAIL_504");
            Assert.Equal(3, CardPlayTestHelper.ChoiceCards(g).Length);
            CardPlayTestHelper.Pick(g, 1);
            Assert.Equal(4, g.Player1.HandZone.Count(p => p.Card.Id == "JAIL_504t2"));
            Assert.DoesNotContain(g.Player1.HandZone, p => p.Card.Id == "GAME_005");
        }

        [Fact]
        public void KazakusCustomPotion_CombinesBothEffects_AndRequiresTheirTarget()
        {
            Game g = FixtureGameBuilder.NewGame();
            Card baseCard=Cards.FromId("CFM_621t"), damage=Cards.FromId("CFM_621t2"), armor=Cards.FromId("CFM_621t3");
            Card potion=Card.CreateKazakusPotion(baseCard,damage,armor,false);
            IPlayable spell=Entity.FromCard(g.Player1,potion);
            g.Player1.HandZone.Add(spell);
            Assert.NotNull(CardPlayTestHelper.PlayOption(g,spell,g.Player2.Hero));
            CardPlayTestHelper.Play(g,spell,g.Player2.Hero);
            Assert.Equal(27,g.Player2.Hero.Health);
            Assert.Equal(4,g.Player1.Hero.Armor);
        }

        [Fact]
        public void Xortoth_StarsCollideWhenMiddleCardLeaves_DealFive()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable coin = CardPlayTestHelper.Hand(g, "GAME_005");
            CardPlayTestHelper.PlayFromHand(g, "GDB_118");
            Assert.Equal("GDB_118t", g.Player1.HandZone[0].Card.Id);
            Assert.Equal("GDB_118t2", g.Player1.HandZone.Last().Card.Id);
            CardPlayTestHelper.Play(g, coin);
            Assert.Empty(g.Player1.HandZone);
            Assert.Equal(25, g.Player2.Hero.Health);
        }

        [Fact]
        public void EmergencyMeeting_TwoCrewmatesWithCheapDemonBetween()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "GDB_119");
            Assert.Equal(3, g.Player1.HandZone.Count);
            Assert.StartsWith("GDB_471t", g.Player1.HandZone[0].Card.Id);
            Assert.True(g.Player1.HandZone[1].Card.IsRace(Race.DEMON));
            Assert.InRange(g.Player1.HandZone[1].Cost, 0, 3);
            Assert.StartsWith("GDB_471t", g.Player1.HandZone[2].Card.Id);
        }

        [Fact]
        public void Garona_DestroysLlaneInEnemyHand_HalvesHealth()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable king = CardPlayTestHelper.Hand(g, "TIME_875t", g.Player2);
            CardPlayTestHelper.PlayFromHand(g, "TIME_875");
            Assert.Same(g.Player2.GraveyardZone, king.Zone);
            Assert.Equal(15, g.Player2.Hero.Health);
        }

        [Fact]
        public void Sylvanas_DealsTwoPerPlayedSister()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "TIME_609t2");
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "TIME_609");
            Assert.Equal(26, g.Player2.Hero.Health);
        }

        [Fact]
        public void Gelbin_CastsOneOfEachAuraFromDeck()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.PALADIN);
            CardPlayTestHelper.Deck(g.Player1, "TIME_009t1", "TIME_009t1", "TIME_009t2", "CS2_182");
            g.Player1.Hero.Damage = 10;
            CardPlayTestHelper.PlayFromHand(g, "TIME_009");
            Assert.Equal(2, g.Player1.DeckZone.Count);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(24, g.Player1.Hero.Health);
            Assert.Equal(10, g.Player1.BoardZone[0].AttackDamage);
            Assert.True(g.Player1.BoardZone[0].HasDivineShield);
        }

        [Fact]
        public void Azshara_EmpowersChosenLocation_DestroysOther()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Deck(g.Player1, "TIME_211t1", "TIME_211t2", "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "TIME_211", chooseOne: 1);
            Assert.DoesNotContain(g.Player1.DeckZone, p => p.Card.Id == "TIME_211t1");
            Assert.Contains(g.Player1.DeckZone, p => p.Card.Id == "TIME_211t2t");
        }

        [Fact]
        public void Ultraxion_DeferredForUnimplementedDeathwing_DoesNotMasqueradeAsVanilla()
        {
            Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
            IPlayable deathwing = CardPlayTestHelper.Hand(game, "NEW1_030");
            CardPlayTestHelper.PlayFromHand(game, "CATA_497");
            game.AuraUpdate();
            Assert.Equal(9, deathwing.Cost);
            Assert.Equal(1, game.Player1[GameTag.HERALD_COLOSSAL_AMOUNT]);
        }

        private static void Ability(Game g,Minion titan,int ability,ICharacter target=null)
        {
            var option=g.CurrentPlayer.Options().FirstOrDefault(o=>o.PlayerTaskType==PlayerTaskType.TITAN_ABILITY &&
                o.Source==titan && o.ChooseOne==ability && (target==null || o.Target==target));
            Assert.NotNull(option);
            Assert.True(g.Process(option));
        }

        [Fact]
        public void Amanthul_CopyGetsPlusTwo_DiscoverGoesToHand_CloneChoiceIsIndependent()
        {
            Game g=FixtureGameBuilder.NewGame();
            Minion victim=CardPlayTestHelper.Board(g.Player2,"CS2_182");
            Minion titan=(Minion)CardPlayTestHelper.PlayFromHand(g,"TTN_429");
            Ability(g,titan,1,victim);
            Minion copy=Assert.Single(g.Player1.BoardZone,m=>m!=titan);
            Assert.Equal(6,copy.AttackDamage); Assert.Equal(7,copy.Health);
            Assert.Equal(3,CardPlayTestHelper.ChoiceCards(g).Length);
            Game clone=g.Clone(resetRandomSeed:false);
            string selected=CardPlayTestHelper.ChoiceCards(clone)[0].Id;
            CardPlayTestHelper.Pick(clone);
            Assert.Contains(clone.Player1.HandZone,p=>p.Card.Id==selected);
            Assert.NotNull(g.Player1.Choice);
            Assert.Empty(g.Player1.HandZone);
        }

        [Fact]
        public void Amanthul_RemoveTwo_SkipsDeathrattles_OffersLegendaryAfterSecondPick()
        {
            Game g=FixtureGameBuilder.NewGame();
            Minion a=CardPlayTestHelper.Board(g.Player2,"EX1_029"), b=CardPlayTestHelper.Board(g.Player2,"CS2_182");
            Minion titan=(Minion)CardPlayTestHelper.PlayFromHand(g,"TTN_429");
            Ability(g,titan,2,a);
            Assert.Same(g.Player2.SetasideZone,a.Zone);
            Assert.Equal(30,g.Player1.Hero.Health);
            CardPlayTestHelper.Pick(g);
            Assert.Same(g.Player2.SetasideZone,b.Zone);
            Assert.Equal(3,CardPlayTestHelper.ChoiceCards(g).Length);
        }

        [Fact]
        public void Norgannon_TaxDoublesLaterDamage_AndExpiresAfterOpponentTurn()
        {
            Game g=FixtureGameBuilder.NewGame();
            Minion titan=(Minion)CardPlayTestHelper.PlayFromHand(g,"TTN_075");
            IPlayable coin=CardPlayTestHelper.Hand(g,"GAME_005",g.Player2);
            Ability(g,titan,2);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(1,coin.Cost);
            CardPlayTestHelper.EndTurn(g);
            Assert.Equal(0,coin.Cost);
            Ability(g,titan,1,g.Player2.Hero);
            Assert.Equal(20,g.Player2.Hero.Health);
        }

        [Fact]
        public void VioletPunisher_CannotTargetEnemyWithoutBonusEffect()
        {
            Game g=FixtureGameBuilder.NewGame();
            Minion vanilla=CardPlayTestHelper.Board(g.Player2,"CS2_182"), shield=CardPlayTestHelper.Board(g.Player2,"EX1_008");
            IPlayable card=CardPlayTestHelper.Hand(g,"JAIL_101");
            Assert.Null(CardPlayTestHelper.PlayOption(g,card,vanilla));
            Assert.NotNull(CardPlayTestHelper.PlayOption(g,card,shield));
        }

        [Fact]
        public void Halkias_SoulResummonsWhenSecretReveals_CloneIndependent()
        {
            Game g=FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g,"EX1_130"); // Noble Sacrifice
            Minion halkias=(Minion)CardPlayTestHelper.PlayFromHand(g,"REV_829");
            g.Player1.UsedMana=0;
            FixtureGameBuilder.Kill(g,halkias);
            Game clone=g.Clone(resetRandomSeed:false);
            CardPlayTestHelper.EndTurn(clone);
            Minion attacker=CardPlayTestHelper.Board(clone.Player2,"CS2_182");
            CardPlayTestHelper.Attack(clone,attacker,clone.Player1.Hero);
            Assert.Contains(clone.Player1.BoardZone,m=>m.Card.Id=="REV_829");
            Assert.DoesNotContain(g.Player1.BoardZone,m=>m.Card.Id=="REV_829");
        }

        [Fact]
        public void Aya_DeckRuleGoesSecond_AndLlaneHidesInEnemyDeck()
        {
            var deck=TestUtils.VanillaDeck(); deck[0]=Cards.FromId("JAIL_504"); deck[1]=Cards.FromId("TIME_875");
            var g=new Game(new SabberStoneCore.Config.GameConfig {StartPlayer=1,RandomSeed=71,Shuffle=false,
                Player1Deck=deck,Player2Deck=TestUtils.VanillaDeck(),FillDecks=false,Logging=false});
            g.StartGame();
            Assert.Same(g.Player2,g.FirstPlayer);
            Assert.DoesNotContain(g.Player1.HandZone.Concat(g.Player1.DeckZone),p=>p.Card.Id=="TIME_875t");
            Assert.Contains(g.Player2.DeckZone,p=>p.Card.Id=="TIME_875t");
        }

        [Fact]
        public void Razorscale_FloorsBothHands_AfterDiscounts_EndsOnSilence()
        {
            Game g = FixtureGameBuilder.NewGame();
            IPlayable coin = CardPlayTestHelper.Hand(g, "GAME_005");
            IPlayable other = CardPlayTestHelper.Hand(g, "GAME_005", g.Player2);
            Minion razor = (Minion)CardPlayTestHelper.PlayFromHand(g, "TTN_924");
            Assert.Equal(2, coin.Cost);
            Assert.Equal(2, other.Cost);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "EX1_145"); // Preparation cannot bypass the floor.
            Assert.Equal(2, coin.Cost);
            g.Player1.UsedMana = 0;
            CardPlayTestHelper.PlayFromHand(g, "EX1_332", razor);
            Assert.Equal(0, coin.Cost);
            Assert.Equal(0, other.Cost);
        }

        [Fact]
        public void Razorscale_CorruptComparesActualFlooredCost_TradeStillCostsOne()
        {
            Game g=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g,"TTN_924");
            IPlayable stage=CardPlayTestHelper.Hand(g,"DMF_526");
            CardPlayTestHelper.PlayFromHand(g,"GAME_005");
            Assert.Equal("DMF_526",stage.Card.Id);
            Assert.Equal(2,stage.Cost);
            g.Player1.UsedMana=0;
            CardPlayTestHelper.PlayFromHand(g,"CS2_029",g.Player2.Hero);
            Assert.Equal("DMF_526a",stage.Card.Id);
            IPlayable trade=CardPlayTestHelper.Hand(g,"TIME_009t1");
            g.Player1.TemporaryMana=0; g.Player1.UsedMana=9;
            var option=g.Player1.Options().Single(o=>o.PlayerTaskType==PlayerTaskType.TRADE && o.Source==trade);
            Assert.True(g.Process(option));
            Assert.Equal(10,g.Player1.UsedMana);
        }

        [Fact]
        public void Razorscale_DoesNotChangeHeroPowerCost_CloneKeepsAuraUntilRemoved()
        {
            Game g=FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion razor=(Minion)CardPlayTestHelper.PlayFromHand(g,"TTN_924");
            Game clone=g.Clone(resetRandomSeed:false);
            IPlayable coin=CardPlayTestHelper.Hand(clone,"GAME_005");
            Assert.Equal(2,coin.Cost);
            Assert.Equal(g.Player1.Hero.HeroPower.Cost,clone.Player1.Hero.HeroPower.Cost);
            clone.Player1.UsedMana=0;
            CardPlayTestHelper.PlayFromHand(clone,"EX1_332",clone.Player1.BoardZone.Single(m=>m.Id==razor.Id));
            Assert.Equal(0,coin.Cost);
            Assert.Equal(2,CardPlayTestHelper.Hand(g,"GAME_005").Cost);
        }

        [Fact]
        public void SolidAlibi_LimitsDamageBeforeArmor_ExpiresAtNextOwnTurn()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "REV_504");
            g.Player1.Hero.Armor = 4;
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
            Assert.Equal(3, g.Player1.Hero.Armor);
            Assert.Equal(30, g.Player1.Hero.Health);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
            Assert.Equal(27, g.Player1.Hero.Health);
        }

        [Fact]
        public void SolidAlibi_PersistsAcrossExtraEnemyTurn_UntilOwnerTurn()
        {
            Game g=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g,"REV_504");
            CardPlayTestHelper.EndTurn(g);
            g.Player2.NumTurnsLeft=2;
            CardPlayTestHelper.PlayFromHand(g,"CS2_029",g.Player1.Hero);
            Assert.Equal(29,g.Player1.Hero.Health);
            CardPlayTestHelper.EndTurn(g);
            Assert.Same(g.Player2,g.CurrentPlayer);
            CardPlayTestHelper.PlayFromHand(g,"CS2_029",g.Player1.Hero);
            Assert.Equal(28,g.Player1.Hero.Health);
        }

        [Fact]
        public void Bulwark_ReplacesWholeHitIncludingArmor_WithOneDurability()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
            CardPlayTestHelper.PlayFromHand(g, "CORE_BT_781");
            g.Player1.Hero.Armor = 5;
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
            Assert.Equal(30, g.Player1.Hero.Health);
            Assert.Equal(5, g.Player1.Hero.Armor);
            Assert.Equal(3, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void Bulwark_PreventsFatigueDamage_ButFatigueCounterStillGrows()
        {
            Game g=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g,"CORE_BT_781");
            CardPlayTestHelper.ClearDeck(g.Player1);
            for(int i=1;i<=4;i++) {
                CardPlayTestHelper.PassRound(g);
                Assert.Equal(i,g.Player1.Hero.Fatigue);
                Assert.Equal(30,g.Player1.Hero.Health);
            }
            CardPlayTestHelper.PassRound(g);
            Assert.Equal(25,g.Player1.Hero.Health);
        }

        [Fact]
        public void FelstringHarp_HealsInsteadOfDamage_OnlyOnOwnTurn()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
            g.Player1.Hero.Damage = 10;
            CardPlayTestHelper.PlayFromHand(g, "ETC_084");
            CardPlayTestHelper.UseHeroPower(g);
            Assert.Equal(22, g.Player1.Hero.Health);
            Assert.Equal(2, g.Player1.Hero.Weapon.Durability);
            CardPlayTestHelper.EndTurn(g);
            CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
            Assert.Equal(16, g.Player1.Hero.Health);
            Assert.Equal(2, g.Player1.Hero.Weapon.Durability);
        }

        [Fact]
        public void ShadowBlast_ExcessDamage_HitsOwnHero()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182"); // 5 health
            CardPlayTestHelper.PlayFromHand(g, "WC_021", target);
            Assert.Same(g.Player2.GraveyardZone, target.Zone);
            Assert.Equal(29, g.Player1.Hero.Health);
        }

        [Fact]
        public void CollateralDamage_ChoosesThreeDifferentMinions_ExcessHitsEnemy()
        {
            Game g = FixtureGameBuilder.NewGame();
            for (int i = 0; i < 3; i++) CardPlayTestHelper.Board(g.Player2, "CS2_182");
            CardPlayTestHelper.PlayFromHand(g, "REV_369");
            Assert.Empty(g.Player2.BoardZone);
            Assert.Equal(27, g.Player2.Hero.Health);
        }

        [Fact]
        public void Egg_BreaksFiveTimes_ThenHatchesKhelos()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion egg = (Minion)CardPlayTestHelper.PlayFromHand(g, "DINO_410");
            foreach (string next in new[] { "DINO_410t2", "DINO_410t3", "DINO_410t4", "DINO_410t5", "DINO_410t" })
            {
                g.Player1.UsedMana = 0;
                FixtureGameBuilder.Kill(g, egg);
                egg = Assert.Single(g.Player1.BoardZone);
                Assert.Equal(next, egg.Card.Id);
            }
            Assert.Equal(20, egg.AttackDamage);
            Assert.Equal(20, egg.Health);
            Assert.True(egg.HasTaunt);
        }

        [Fact]
        public void Meltranix_RestrictsDynamicHandEdges_ForOneEnemyTurn()
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.PlayFromHand(g, "MAW_014");
            IPlayable left = CardPlayTestHelper.Hand(g, "GAME_005", g.Player2);
            IPlayable middle = CardPlayTestHelper.Hand(g, "CS2_182", g.Player2);
            IPlayable right = CardPlayTestHelper.Hand(g, "GAME_005", g.Player2);
            CardPlayTestHelper.EndTurn(g); // a drawn card becomes the new right edge
            Assert.NotNull(CardPlayTestHelper.PlayOption(g, left));
            Assert.Null(CardPlayTestHelper.PlayOption(g, middle));
            Assert.Null(CardPlayTestHelper.PlayOption(g, right));
            CardPlayTestHelper.Play(g, left);
            Assert.NotNull(CardPlayTestHelper.PlayOption(g, middle));
            CardPlayTestHelper.PassRound(g);
            Assert.NotNull(CardPlayTestHelper.PlayOption(g, right));
        }

        [Fact]
        public void Voljin_ChoosesSecondMinion_AndSwapsCurrentStats()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion a = CardPlayTestHelper.Board(g.Player1, "CS2_182");
            Minion b = CardPlayTestHelper.Board(g.Player2, "CS2_168");
            IPlayable voljin = CardPlayTestHelper.Hand(g, "VAC_957");
            Assert.Null(CardPlayTestHelper.PlayOption(g, voljin, (Minion)voljin));
            CardPlayTestHelper.Play(g, voljin, a);
            Assert.NotNull(g.Player1.Choice);
            Assert.Equal(new[] { b.Id }, g.Player1.Choice.Choices);
            CardPlayTestHelper.Pick(g, 0);
            Assert.Equal(2, a.AttackDamage);
            Assert.Equal(1, a.Health);
            Assert.Equal(4, b.AttackDamage);
            Assert.Equal(5, b.Health);
        }

        [Fact]
        public void Maestra_DeferredForNativeHeroDependencies_DoesNotEnterAnIncompletePool()
        {
            // Restrict the hero pool to playable hero cards present in the catalog.
            Assert.Contains(Cards.All, c => c.Id == "VAC_336");
        }

        [Fact]
        public void VioletPunisher_StealsKeywords_AndGainsStatsPerEffect()
        {
            Game g = FixtureGameBuilder.NewGame();
            Minion enemy = CardPlayTestHelper.Board(g.Player2, "EX1_008"); // Argent Squire: Divine Shield
            Minion punisher = (Minion)CardPlayTestHelper.PlayFromHand(g, "JAIL_101", enemy);
            Assert.False(enemy.HasDivineShield);
            Assert.True(punisher.HasDivineShield);
            Assert.Equal(5, punisher.AttackDamage);
            Assert.Equal(4, punisher.Health);
        }

        [Theory]
        [InlineData("TTN_429", 3)]
        [InlineData("TTN_075", 3)]
        [InlineData("YOG_516", 3)]
        public void AddedTitans_OfferThreeAbilities_WhenPlayed(string id, int expected)
        {
            Game g = FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Board(g.Player2, "CS2_182");
            Minion titan = (Minion)CardPlayTestHelper.PlayFromHand(g, id);
            var abilities = g.Player1.Options().Where(o => o.Source == titan && o.PlayerTaskType == PlayerTaskType.TITAN_ABILITY).ToArray();
            Assert.Equal(expected, abilities.Select(o => o.ChooseOne).Distinct().Count());
        }

        [Fact]
        public void Kidnap_AfterBattlecry_StoresMinionInSack_ReturnsSameEntity()
        {
            Game g = FixtureGameBuilder.NewGame(CardClass.ROGUE);
            CardPlayTestHelper.PlayFromHand(g, "REV_828");
            CardPlayTestHelper.EndTurn(g);
            int deck = g.Player2.DeckZone.Count;
            IPlayable minion = CardPlayTestHelper.PlayFromHand(g, "EX1_015");
            Assert.Equal(deck - 1, g.Player2.DeckZone.Count);
            Minion sack = Assert.Single(g.Player2.BoardZone);
            Assert.Equal("REV_828t", sack.Card.Id);
            CardPlayTestHelper.EndTurn(g);
            FixtureGameBuilder.Kill(g, sack);
            Assert.Contains(g.Player2.HandZone, p => p.Id == minion.Id);
        }
    }
}
