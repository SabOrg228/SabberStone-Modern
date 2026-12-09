// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DartThrowTest
	{
		private const string Yeti = "CS2_182";

		[Fact]
		public void DartThrow_TwoDartsHitTheOnlyEnemyMinionAndGiveACoin()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_006");

			Assert.Equal(4, target.Damage);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "GAME_005"));
		}

		[Fact]
		public void GeneralVezax_GainsArmorAndResummonsAfterDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion vezax = FixtureGameBuilder.PlayMinion(game, "YOG_500");

			Assert.True(vezax.IsRush);
			Assert.Equal(4, game.Player1.Hero.Armor);
			FixtureGameBuilder.Kill(game, vezax);

			Assert.Equal(0, game.Player1.Hero.Armor);
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("YOG_500", copy.Card.Id);
			Assert.Equal(7, copy.AttackDamage);
			Assert.Equal(6, copy.Health);
		}

		[Fact]
		public void Felsaber_CanAttackOnlyAfterTheHeroAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
			Minion felsaber = FixtureGameBuilder.PlayMinion(game, "YOP_002");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);

			Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(option.Source, felsaber));

			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			CardPlayTestHelper.Attack(game, felsaber, game.Player2.Hero);

			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void DunBaldarBunker_DrawsOneCostSecretsForThreeTurns()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "AV_226", "AV_226", "AV_226", "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AV_147");

			for (int turn = 0; turn < 3; turn++)
			{
				CardPlayTestHelper.EndTurn(game);
				CardPlayTestHelper.EndTurn(game);
			}

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "AV_226"));
			Assert.All(game.Player1.HandZone.Where(card => card.Card.Id == "AV_226"), card =>
				Assert.Equal(1, card.Cost));

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "AV_226"));
		}

		[Fact]
		public void BuildASnowman_SummonsFreezingSnowmanAndAddsSnowbrute()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(game, "AV_282");

			Minion snowman = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("AV_282t", snowman.Card.Id);
			Assert.Equal(3, snowman.AttackDamage);
			Assert.Equal(3, snowman.Health);
			Assert.False(snowman.IsFrozen);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "AV_282t2"));

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, snowman, enemy);
			Assert.True(enemy.IsFrozen);
		}

		[Fact]
		public void SerenaBloodfeather_StealsUntilBothStatsAreHigher()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, Yeti);
			Minion serena = (Minion)CardPlayTestHelper.PlayFromHand(game, "BAR_315", target);

			Assert.Equal(3, serena.AttackDamage);
			Assert.Equal(4, serena.Health);
			Assert.Equal(2, target.AttackDamage);
			Assert.Equal(2, target.Health);
		}

		[Fact]
		public void ConvictionRankOne_BuffsExactlyOneFriendlyMinionByThree()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.PRIEST);
			game.Player1.BaseMana = 4;
			Minion first = CardPlayTestHelper.Board(game.Player1, Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player1, Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_880");

			Assert.Equal(1, new[] { first, second }.Count(minion => minion.AttackDamage == 7));
			Assert.Equal(1, new[] { first, second }.Count(minion => minion.AttackDamage == 4));
		}

		[Fact]
		public void MindrotSubjugator_TransformsOnlyAdjacentMinionsIntoCopies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			Minion left = CardPlayTestHelper.Board(game.Player1, Yeti);
			IPlayable source = CardPlayTestHelper.Hand(game, "BE_093");
			Minion right = CardPlayTestHelper.Board(game.Player1, Yeti);

			PlayAt(game, source, 1);

			Assert.Equal("BE_093", game.Player1.BoardZone[0].Card.Id);
			Assert.Equal("BE_093", game.Player1.BoardZone[1].Card.Id);
			Assert.Equal("BE_093", game.Player1.BoardZone[2].Card.Id);
			Assert.Same(left, game.Player1.BoardZone[0]);
			Assert.Same(right, game.Player1.BoardZone[2]);
			Assert.All(game.Player1.BoardZone, minion =>
			{
				Assert.Equal(4, minion.AttackDamage);
				Assert.Equal(5, minion.Health);
			});
		}

		[Fact]
		public void TreasureFiend_DrawsTwoCardsThenDiscardsTheOther()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_023", Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_EVENT_103");

			IPlayable first = Assert.Single(game.Player1.HandZone, card => card.Card.Id == Yeti);
			IPlayable other = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_023");
			CardPlayTestHelper.Play(game, first);

			Assert.DoesNotContain(first, game.Player1.HandZone);
			Assert.DoesNotContain(other, game.Player1.HandZone);
			Assert.Contains(other, game.Player1.GraveyardZone);
		}

		[Fact]
		public void BeastmasterLeoroxx_SummonsThreeBeastsFromHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.Hand(game, "CS2_172");
			CardPlayTestHelper.PlayFromHand(game, "BT_214");

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_172"));
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void SightlessWatcher_PutsThePickedCardOnTopOfDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_023", "CS2_029", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "BT_323");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			IPlayable picked = CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(picked.Card.Id, game.Player1.DeckZone.TopCard.Card.Id);
			Assert.Equal(4, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void StickybombSaboteur_IncreasesOnlyCardsAdjacentToSabotage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			IPlayable first = CardPlayTestHelper.Hand(game, Yeti, game.Player2);
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_023", game.Player2);
			int firstCost = first.Cost;
			int secondCost = second.Cost;
			CardPlayTestHelper.PlayFromHand(game, "CATA_186");

			IPlayable sabotage = Assert.Single(game.Player2.HandZone, card => card.Card.Id == "CATA_186t");
			int sabotagePosition = game.Player2.HandZone.ToList().IndexOf(sabotage);
			Assert.Equal(2, sabotage.Cost);
			Assert.Equal(firstCost + (Math.Abs(game.Player2.HandZone.ToList().IndexOf(first) - sabotagePosition) == 1 ? 1 : 0), first.Cost);
			Assert.Equal(secondCost + (Math.Abs(game.Player2.HandZone.ToList().IndexOf(second) - sabotagePosition) == 1 ? 1 : 0), second.Cost);
		}

		[Fact]
		public void AlexstraszaGuardian_SetsHealthAndDamagesOpponentWhenFullyHealed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			game.Player1.BaseMana = 20;
			game.Player1.Hero.Damage = 20;
			CardPlayTestHelper.PlayFromHand(game, "CATA_307");

			Assert.Equal(15, game.Player1.Hero.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);
			Assert.Equal(23, game.Player1.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);

			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(15, game.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game,"CS2_029",game.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(game,"CS2_007",game.Player1.Hero);
			Assert.Equal(30,game.Player1.Hero.Health);
			Assert.Equal(15,game.Player2.Hero.Health);
		}

		[Fact]
		public void Multicaster_DrawsOncePerDistinctSpellSchoolCast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			game.Player1.BaseMana = 20;
			CardPlayTestHelper.Deck(game.Player1, Yeti, Yeti, Yeti);

			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "DED_524");

			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, Yeti));
		}

		[Fact]
		public void FelFissure_DamagesAllMinionsNowAndAtNextTurnStart()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_013");

			Assert.Equal(3, friendly.Health);
			Assert.Equal(3, enemy.Health);
			CardPlayTestHelper.PassRound(game);

			Assert.Equal(1, friendly.Health);
			Assert.Equal(1, enemy.Health);
		}

		[Fact]
		public void CrystalCluster_SummonsOneElementalForEachCrystalThatCannotFit()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_028");

			Assert.Equal(10, game.Player1.BaseMana);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "DEEP_028t"));
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == "DEEP_028t"), minion =>
			{
				Assert.Equal(3, minion.AttackDamage);
				Assert.Equal(7, minion.Health);
				Assert.True(minion.HasTaunt);
			});
		}

		[Fact]
		public void YoggMasterOfFate_DoesNotSpinBeforeTenSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, "GAME_005");
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");

			CardPlayTestHelper.PlayFromHand(game, "DMF_004");

			Assert.Equal(30, game.Player2.Hero.Health);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DMF_004"));
		}

		[Fact]
		public void RingToss_DiscoversAndCastsASecret()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "DMF_105");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(choices);
			Assert.All(choices, card => Assert.True(card.IsSecret, card.Id));
			CardPlayTestHelper.Pick(game, 0);

			Assert.Single(game.Player1.SecretZone);
		}

		[Fact]
		public void AuspiciousSpirits_SummonsARandomFourCostMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "DMF_186");

			Minion summoned = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(4, summoned.Card.Cost);
		}

		private static void PlayAt(Game game, IPlayable source, int position)
        {
            PlayCardTask task = game.CurrentPlayer.Options().OfType<PlayCardTask>()
                .Single(option => ReferenceEquals(option.Source, source) && option.ZonePosition == position);
            Assert.True(game.Process(task));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void YoggWheel_ResolvesEveryNonMysteryOutcomeThroughBattlecry(int outcome)
        {
            Game game = FixtureGameBuilder.NewGame();
            for (int i=0;i<10;i++) CardPlayTestHelper.PlayFromHand(game,"GAME_005");
            CardPlayTestHelper.Board(game.Player2,Yeti);
            CardPlayTestHelper.Board(game.Player2,Yeti);
            CardPlayTestHelper.Board(game.Player2,Yeti);
            // The hand outcome needs spells whose own costs do not depend on the full hand.
            int seed = outcome == 1 ? 5 : 1;
            for (;;seed++) {
                int roll=new Util.DeepCloneableRandom(seed).Next(100);
                if ((roll<95?roll/19:5)==outcome) break;
            }
            game.SetRandomSeed(seed);
            IPlayable yogg=CardPlayTestHelper.PlayFromHand(game,"DMF_004");
            Assert.Equal(outcome+1,yogg[(GameTag)90931]);
            switch(outcome) {
                case 1:
                    Assert.Equal(10,game.Player1.HandZone.Count);
                    Assert.All(game.Player1.HandZone,p=> { Assert.Equal(CardType.SPELL,p.Card.Type);Assert.Equal(0,p.Cost); });
                    CardPlayTestHelper.PassRound(game);
                    Assert.All(game.Player1.HandZone,p=>Assert.Equal(p.Card.Cost,p.Cost));
                    break;
                case 2:
                    Assert.Equal(7,game.Player1.BoardZone.Count);
                    Assert.Equal(7,game.Player2.BoardZone.Count);
                    Assert.All(game.Player1.BoardZone.Where(p=>p!=yogg),p=>Assert.True(p.IsRush));
                    break;
                case 3:
                    Assert.Equal(4,game.Player1.BoardZone.Count);
                    Assert.Empty(game.Player2.BoardZone);
                    break;
                case 4:
                    Assert.Single(game.Player1.BoardZone);
                    Assert.Empty(game.Player2.BoardZone);
                    Assert.Equal(19,((Minion)yogg).AttackDamage);
                    Assert.Equal(20,((Minion)yogg).Health);
                    break;
                case 5:
                    Assert.True(game.Player1.Hero.IsDead || game.Player2.Hero.IsDead);
                    break;
            }
        }

        [Fact]
        public void Sabotage_CloneRemovesOnlyItsOwnNeighborTaxAfterPlay()
        {
            Game game=FixtureGameBuilder.NewGame();
            CardPlayTestHelper.Hand(game,Yeti,game.Player2);
            CardPlayTestHelper.PlayFromHand(game,"CATA_186");
            IPlayable original=game.Player2.HandZone.Single(p=>p.Card.Id==Yeti);
            Assert.Equal(5,original.Cost);
            Game clone=game.Clone(resetRandomSeed:false);
            CardPlayTestHelper.EndTurn(clone);
            CardPlayTestHelper.Play(clone,clone.Player2.HandZone.Single(p=>p.Card.Id=="CATA_186t"));
            Assert.Equal(4,clone.Player2.HandZone.Single(p=>p.Card.Id==Yeti).Cost);
            Assert.Equal(5,original.Cost);
        }

        [Theory]
        [InlineData(5,2)]
        [InlineData(10,3)]
        public void Conviction_UpgradedRanksBuffDistinctMinions(int mana,int count)
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.PALADIN);
            game.Player1.BaseMana=mana;
            for(int i=0;i<4;i++) CardPlayTestHelper.Board(game.Player1,Yeti);
            CardPlayTestHelper.PlayFromHand(game,"BAR_880");
            Assert.Equal(count,game.Player1.BoardZone.Count(p=>p.AttackDamage==7));
            Assert.Equal(4-count,game.Player1.BoardZone.Count(p=>p.AttackDamage==4));
        }

        [Fact]
        public void FelFissure_RecalculatesSpellDamageForItsDelayedPulse()
        {
            Game game=FixtureGameBuilder.NewGame();
            Minion target=CardPlayTestHelper.Board(game.Player2,Yeti);
            CardPlayTestHelper.Board(game.Player1,"CS2_142");
            CardPlayTestHelper.PlayFromHand(game,"DEEP_013");
            Assert.Equal(2,target.Health);
            Assert.Empty(game.Player1.BoardZone);
            CardPlayTestHelper.PassRound(game);
            Assert.Equal(0,target.Health);
            Assert.Contains(target,game.Player2.GraveyardZone);
        }

        [Fact]
        public void Serena_DoesNotStealAStatThatIsAlreadyLower()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.PRIEST);
            Minion target=CardPlayTestHelper.Board(game.Player2,"CS2_051");
            Minion serena=(Minion)CardPlayTestHelper.PlayFromHand(game,"BAR_315",target);
            Assert.Equal(1,serena.AttackDamage);
            Assert.Equal(2,serena.Health);
            Assert.Equal(0,target.AttackDamage);
            Assert.Equal(1,target.Health);
        }

        [Fact]
        public void CorruptedSpells_UpgradeWhileHeldAndResolveBothRewards()
        {
            Game game=FixtureGameBuilder.NewGame();
            game.Player1.BaseMana=30;
            IPlayable spirits=CardPlayTestHelper.Hand(game,"DMF_186");
            IPlayable ring=CardPlayTestHelper.Hand(game,"DMF_105");
            CardPlayTestHelper.PlayFromHand(game,"CS2_200");
            Assert.Equal("DMF_186a",spirits.Card.Id);
            Assert.Equal("DMF_105t",ring.Card.Id);
            CardPlayTestHelper.Play(game,spirits);
            Assert.Equal(7,game.Player1.BoardZone.Last().Card.Cost);
            CardPlayTestHelper.Play(game,ring);
            CardPlayTestHelper.Pick(game,0);
            Assert.NotNull(game.Player1.Choice);
            CardPlayTestHelper.Pick(game,0);
            Assert.Equal(2,game.Player1.SecretZone.Count);
        }

        [Fact]
        public void YoggMysterybox_CastsOneRandomSpellForEachPriorSpell()
        {
            Game game=FixtureGameBuilder.NewGame();
            for(int i=0;i<10;i++) CardPlayTestHelper.PlayFromHand(game,"GAME_005");
            game.Player1.Hero.Armor=10000;
            game.Player2.Hero.Armor=10000;
            // The expanded spell pool changes the subsequent random casts.
            int seed=1026;
            while(new Util.DeepCloneableRandom(seed).Next(100)>=19) seed++;
            game.SetRandomSeed(seed);
            int casts=0;
            game.TriggerManager.SpellCastResolvedTrigger += _ => casts++;
            IPlayable yogg=CardPlayTestHelper.PlayFromHand(game,"DMF_004");
            Assert.Equal(1,yogg[(GameTag)90931]);
            Assert.Equal(10, casts);
            Assert.Equal(10,game.Player1.GraveyardZone.Concat(game.Player1.SecretZone)
                .Count(p=>p.Card.Type==CardType.SPELL && p.Card.Id!="GAME_005"));
        }

        [Fact]
        public void OrbitalSatellite_PlayingAnAdjacentCardGivesTwoClassLegalDiscovers()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.MAGE);
            IPlayable satellite=CardPlayTestHelper.Hand(game,"GDB_462");
            CardPlayTestHelper.PlayFromHand(game,"GAME_005");
            CardPlayTestHelper.Play(game,satellite);
            Assert.All(CardPlayTestHelper.ChoiceCards(game),p=>Assert.True(Cards.IsClassOrNeutral(p,CardClass.MAGE)));
            CardPlayTestHelper.Pick(game,0);
            Assert.NotNull(game.Player1.Choice);
            Assert.All(CardPlayTestHelper.ChoiceCards(game),p=>Assert.True(Cards.IsClassOrNeutral(p,CardClass.MAGE)));
            CardPlayTestHelper.Pick(game,0);
            Assert.Null(game.Player1.Choice);
            Assert.Equal(2,game.Player1.HandZone.Count);
        }

        [Fact]
        public void SpacerockCollector_EnemyComboDoesNotConsumeTheFriendlyDiscount()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.ROGUE,CardClass.ROGUE);
            IPlayable combo=CardPlayTestHelper.Hand(game,"EX1_134");
            CardPlayTestHelper.PlayFromHand(game,"GDB_875");
            Assert.Equal(combo.Card.Cost-1,combo.Cost);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game,"EX1_134");
            CardPlayTestHelper.EndTurn(game);
            Assert.Equal(combo.Card.Cost-1,combo.Cost);
            CardPlayTestHelper.Play(game,combo);
            IPlayable next=CardPlayTestHelper.Hand(game,"EX1_134");
            Assert.Equal(next.Card.Cost,next.Cost);
        }

        [Fact]
        public void Sif_PreservesOtherSpellDamageEnchantmentsAndCloneIsolation()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.MAGE);
            game.Player1.BaseMana=30;
            Minion sif=FixtureGameBuilder.PlayMinion(game,"TTN_071");
            CardPlayTestHelper.PlayFromHand(game,"TSC_923");
            Assert.Equal(3,sif.SpellPower);
            Game clone=game.Clone(resetRandomSeed:false);
            CardPlayTestHelper.PlayFromHand(clone,"EX1_277");
            Assert.Equal(4,clone.Player1.BoardZone.Single(p=>p.Id==sif.Id).SpellPower);
            Assert.Equal(3,sif.SpellPower);
        }

        [Theory]
        [InlineData(1,4,0)]
        [InlineData(2,0,4)]
        public void Niri_RepeatsTheChosenLivingRootsBranch(int choice,int damage,int tokens)
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.DRUID);
            game.Player1.BaseMana=20;
            FixtureGameBuilder.PlayMinion(game,"TLC_836");
            CardPlayTestHelper.PlayFromHand(game,"AT_037",choice==1?game.Player2.Hero:null,choice);
            Assert.Equal(damage,game.Player2.Hero.Damage);
            Assert.Equal(tokens,game.Player1.BoardZone.Count(p=>p.Card.Id=="AT_037t"));
        }

        [Fact]
        public void CraftersAura_ExpiresAfterThreeTicksWithAFullBoard()
        {
            Game game=FixtureGameBuilder.NewGame(CardClass.PALADIN);
            for(int i=0;i<7;i++) CardPlayTestHelper.Board(game.Player1,Yeti);
            IPlayable aura=CardPlayTestHelper.PlayFromHand(game,"TOY_808");
            Assert.Single(game.Player1.SecretZone);
            for(int tick=0;tick<3;tick++) CardPlayTestHelper.PassRound(game);
            Assert.Equal(7,game.Player1.BoardZone.Count);
            Assert.Empty(game.Player1.SecretZone);
            Assert.Contains(aura,game.Player1.GraveyardZone);
        }

        [Fact]
        public void EightHands_RecordsEveryDestroyedDeckCardForCeaselessExpanse()
        {
            Game game=FixtureGameBuilder.NewGame();
            string[] deck=Enumerable.Repeat(Yeti,8).Concat(new[]{"CS2_231","CS2_231"}).ToArray();
            CardPlayTestHelper.Deck(game.Player1,deck);
            CardPlayTestHelper.Deck(game.Player2,deck);
            IPlayable expanse=CardPlayTestHelper.Hand(game,"GDB_142");
            int before=expanse.Cost;
            CardPlayTestHelper.PlayFromHand(game,"GDB_477");
            Assert.Equal(before-5,expanse.Cost);
            Assert.Equal(2,game.Player1.GraveyardZone.Count(p=>p.Card.Id=="CS2_231"));
            Assert.Equal(2,game.Player2.GraveyardZone.Count(p=>p.Card.Id=="CS2_231"));
        }


	}
}





