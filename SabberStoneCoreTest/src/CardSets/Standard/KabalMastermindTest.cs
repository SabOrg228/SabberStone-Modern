// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class KabalMastermindTest
	{
		[Fact]
		public void KabalMastermind_BuffsFutureImpFormantsOnSummon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "CAP_406");
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CAP_404");
			CardPlayTestHelper.EndTurn(game);

			Minion imp = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CAP_400t2t");
			Assert.Equal((5, 5), (imp.AttackDamage, imp.Health));
			Assert.Equal((2, 3), (game.Player1.BoardZone[1].AttackDamage, game.Player1.BoardZone[1].Health));
		}

		[Fact]
		public void Felfisher_DiscountsForEarlierAndLaterFelSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "BT_801", target);
			IPlayable fisher = CardPlayTestHelper.Hand(game, "CATA_529");
			Assert.Equal(5, fisher.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(5, fisher.Cost);
			CardPlayTestHelper.PlayFromHand(game, "BT_801", target);
			Assert.Equal(4, fisher.Cost);
			CardPlayTestHelper.Play(game, fisher);
			Assert.Contains(fisher, game.Player1.BoardZone.Cast<IPlayable>());
		}

		[Fact]
		public void Logosh_SummonsFromTheDeadMinionsControllersHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Deck(game.Player2, "CS2_023", "CS2_029");
			IPlayable candidate = CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);
			CardPlayTestHelper.Hand(game, "CS2_023", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "CATA_610", enemy);
			FixtureGameBuilder.Kill(game, enemy);
			Assert.Same(candidate, Assert.Single(game.Player2.BoardZone));
		}

		[Fact]
		public void ConjurationSpecialist_ReplacesSelectedSpellWithTwoOfItsCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_120");
			IPlayable spell = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable other = CardPlayTestHelper.Hand(game, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "CATA_979");
			Assert.Contains(spell.Id, game.Player1.Choice.Choices);
			int choice = game.Player1.Choice.Choices.IndexOf(spell.Id);
			CardPlayTestHelper.Pick(game, choice);

			Assert.DoesNotContain(spell, game.Player1.HandZone);
			Assert.Contains(minion, game.Player1.HandZone);
			Assert.Contains(other, game.Player1.HandZone);
			IPlayable[] generated = game.Player1.HandZone.Where(p => p != minion && p != other).ToArray();
			Assert.Equal(2, generated.Length);
			Assert.All(generated, p => Assert.Equal((CardType.SPELL, 3), (p.Card.Type, p.Card.Cost)));
		}

		[Fact]
		public void Vanessa_CopiesLastOpponentPlayOnlyWithCombo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			FixtureGameBuilder.PlayMinion(game, "CS3_005");
			Assert.Equal("CS2_120", Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void NordrassilDruid_DiscountsOneSpellThisTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			IPlayable first = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_120");
			FixtureGameBuilder.PlayMinion(game, "CS3_012");
			Assert.Equal((0, 0, 2), (first.Cost, second.Cost, minion.Cost));
			CardPlayTestHelper.Play(game, first);
			Assert.Equal(3, second.Cost);
			FixtureGameBuilder.PlayMinion(game, "CS3_012");
			Assert.Equal(0, second.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, second.Cost);
		}

		[Fact]
		public void EnslavedFelLord_DealsItsCombatDamageToBothNeighbours()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion center = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion outside = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion lord = FixtureGameBuilder.PlayMinion(game, "CS3_021");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, lord, center);
			Assert.Equal((1, 1, 1, 5, 6), (left.Health, center.Health, right.Health, outside.Health, lord.Health));
		}

		[Fact]
		public void PursuitOfJustice_StacksOnFutureRecruitsAndClonesIndependently()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion existing = CardPlayTestHelper.Board(game.Player1, "CS2_101t");
			CardPlayTestHelper.PlayFromHand(game, "CS3_029");
			Game clone = game.Clone(resetRandomSeed: false);
			CardPlayTestHelper.PlayFromHand(clone, "CS3_029");
			CardPlayTestHelper.UseHeroPower(clone);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, existing.AttackDamage);
			Assert.Equal(2, game.Player1.BoardZone[1].AttackDamage);
			Assert.Equal(3, clone.Player1.BoardZone[1].AttackDamage);
		}

		[Theory]
		[InlineData(1, "DED_001at", 3, 1, false)]
		[InlineData(2, "DED_001bt", 1, 3, true)]
		public void DruidOfTheReef_EntersInChosenForm(int option, string id, int attack, int health, bool taunt)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "DED_001", option);
			Minion form = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(id, form.Card.Id);
			Assert.Equal((attack, health, taunt), (form.AttackDamage, form.Health, form.HasTaunt));
			Assert.Equal(!taunt, form.AttackableByRush);
		}

		[Fact]
		public void DruidOfTheReef_CombinesBothFormsWithUntappedPotential()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "ULD_131");
			for (int turn = 0; turn < 4; turn++)
				CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "DED_001");
			Minion form = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(("DED_001c", 3, 3, true, true),
				(form.Card.Id, form.AttackDamage, form.Health, form.HasTaunt, form.IsRush));
		}

		[Fact]
		public void DefiasBlastfisher_DealsOneHitPlusOnePerFriendlyBeast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.Board(game.Player1, "CS2_171");
			FixtureGameBuilder.PlayMinion(game, "DED_007");
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void MonstrousParrot_CopiesLastFriendlyDeathrattleMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "EX1_096"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player2, "EX1_556"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_120"));
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			FixtureGameBuilder.PlayMinion(game, "DED_008");
			Assert.Equal("EX1_096", Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void MonstrousParrot_RecognizesADeathrattleGrantedAfterSilence()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", target);
			CardPlayTestHelper.PlayFromHand(game, "CATA_610", target);
			FixtureGameBuilder.Kill(game, target);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			FixtureGameBuilder.PlayMinion(game, "DED_008");
			Assert.Equal("CS2_120", Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void SunwingSquawker_UsesLastFriendlyTargetEvenAfterItDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", friendly);
			CardPlayTestHelper.PlayFromHand(game, "CS2_087", enemy);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", friendly);
			Assert.Contains(friendly, game.Player1.GraveyardZone);
			CardPlayTestHelper.EndTurn(game);
			Minion squawker = FixtureGameBuilder.PlayMinion(game, "DED_501");
			Assert.Equal((6, 4), (squawker.AttackDamage, squawker.Health));
		}

		[Fact]
		public void Hullbreaker_DrawsSpellsAndHurtsItsHeroOnPlayAndDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_120", "CS2_023", "CS2_120");
			Minion hullbreaker = FixtureGameBuilder.PlayMinion(game, "DED_505");
			Card first = Assert.Single(game.Player1.HandZone).Card;
			Assert.Contains(first.Id, new[] { "CS2_023", "CS2_029" });
			Assert.Equal(30 - first.Cost, game.Player1.Hero.Health);
			FixtureGameBuilder.Kill(game, hullbreaker);
			Assert.Equal(new[] { "CS2_023", "CS2_029" }, game.Player1.HandZone.Select(p => p.Card.Id).OrderBy(id => id));
			Assert.Equal(23, game.Player1.Hero.Health);
		}

		[Fact]
		public void ProvingGrounds_SummonsAndMakesTwoFriendlyMinionsFightOnce()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			var drawn = CardPlayTestHelper.Deck(game.Player1, "CS2_023", "CS2_182", "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "DED_508");
			Assert.Collection(game.Player1.DeckZone, card => Assert.Same(drawn[0], card));
			Assert.Contains(drawn[1], game.Player1.GraveyardZone);
			Minion winner = Assert.Single(game.Player1.BoardZone);
			Assert.Same(drawn[2], winner);
			Assert.Equal(3, winner.Health);
		}

		[Fact]
		public void Copycat_CopiesOnlyTheFirstSubsequentOpponentCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "DED_514");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			FixtureGameBuilder.Kill(game, Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "DED_514"));
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal("CS2_120", Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void MaddestBomber_SplitsExactlyTwelveAcrossOtherCharacters()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion bomber = FixtureGameBuilder.PlayMinion(game, "DED_521");
			Assert.Equal(8, bomber.Health);
			Assert.Equal(48, game.Player1.Hero.Health + game.Player2.Hero.Health);
		}

		[Fact]
		public void Goliath_PicksEnemyMinionsAndStopsWhenNoTargetRemains()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "DED_525");
			CardPlayTestHelper.Pick(game);
			Assert.Equal(3, enemy.Health);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(1, enemy.Health);
			CardPlayTestHelper.Pick(game);
			Assert.Contains(enemy, game.Player2.GraveyardZone);
			Assert.Null(game.Player1.Choice);
			Assert.Equal(5, ally.Health);
		}

		[Fact]
		public void Goliath_CloneResumesTheRemainingRocketsIndependently()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion victim = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", victim);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, "DED_525");
			CardPlayTestHelper.Pick(game);
			Game clone = game.Clone(resetRandomSeed: false);
			for (int rocket = 0; rocket < 4; rocket++)
				CardPlayTestHelper.Pick(clone);
			Assert.Null(clone.Player1.Choice);
			Assert.Equal(1, Assert.IsType<Minion>(clone.IdEntityDic[victim.Id]).Health);
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(9, victim.Health);
		}

		[Fact]
		public void Goliath_RepeatedBattlecryNeverOffersAKilledMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "LOE_077");
			Minion first = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion second = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", second);
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", second);
			CardPlayTestHelper.PassRound(game);

			FixtureGameBuilder.PlayMinion(game, "DED_525");
			for (int shot = 0; shot < 3; shot++)
				CardPlayTestHelper.Pick(game, game.Player1.Choice.Choices.IndexOf(first.Id));
			Assert.Contains(first, game.Player2.GraveyardZone);
			for (int shot = 0; shot < 7; shot++)
			{
				Assert.Equal(second.Id, Assert.Single(game.Player1.Choice.Choices));
				CardPlayTestHelper.Pick(game);
			}
			Assert.Equal(1, second.Health);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void MismatchedFossils_DiscoversBothRacesAndSwapsOnlyStats()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, seed: 251953);
			CardPlayTestHelper.PlayFromHand(game, "DEEP_001");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.BEAST)));
			IPlayable beast = CardPlayTestHelper.Pick(game);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.UNDEAD)));
			IPlayable undead = CardPlayTestHelper.Pick(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
			var foundBeast = Assert.IsType<Minion>(game.Player1.HandZone[0]);
			var foundUndead = Assert.IsType<Minion>(game.Player1.HandZone[1]);
			Assert.Equal((beast.Card.Id, beast.Card.Cost, undead.Card.ATK, undead.Card.Health),
				(foundBeast.Card.Id, foundBeast.Cost, foundBeast.AttackDamage, foundBeast.Health));
			Assert.Equal((undead.Card.Id, undead.Card.Cost, beast.Card.ATK, beast.Card.Health),
				(foundUndead.Card.Id, foundUndead.Cost, foundUndead.AttackDamage, foundUndead.Health));
		}

		[Fact]
		public void MismatchedFossils_FinishesEachPairBeforeTheNextCast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			FixtureGameBuilder.PlayMinion(game, "SW_031t7");
			CardPlayTestHelper.PlayFromHand(game, "DEEP_001");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.BEAST)));
			CardPlayTestHelper.Pick(game);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.UNDEAD)));
			CardPlayTestHelper.Pick(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.BEAST)));
			CardPlayTestHelper.Pick(game);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.UNDEAD)));
			CardPlayTestHelper.Pick(game);
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void DiggingStraightDown_DamagesTargetAndExcavates()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "DEEP_009", enemy);
			Assert.Contains(enemy, game.Player2.GraveyardZone);
			Assert.Equal(1, Assert.Single(game.Player1.HandZone).Cost);
		}

		[Fact]
		public void HiddenGem_HealsItsOwnSideAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion ally = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "EX1_400");
			Minion gem = FixtureGameBuilder.PlayMinion(game, "DEEP_023");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal((5, 4, 2), (ally.Health, enemy.Health, gem.Health));
		}

		[Fact]
		public void IridescentGyreworm_GivesEachSurvivingAllyOneBonusEffect()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion one = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion two = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			FixtureGameBuilder.Kill(game, FixtureGameBuilder.PlayMinion(game, "DEEP_035"));
			Assert.Equal(1, CountBonusEffects(one));
			Assert.Equal(1, CountBonusEffects(two));
			Assert.Equal(0, CountBonusEffects(enemy));
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void Maruut_UsesStartingDeckAndSummonsThePickedElemental(bool duplicate)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952, StartPlayer = 1, FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.SHAMAN, Player2HeroClass = CardClass.MAGE,
				Player1Deck = new[] { "CS2_120", "CS2_182", "CS2_231", "CS2_172", duplicate ? "CS2_120" : "CS2_200" }
					.Select(Cards.FromId).ToList(),
				Player2Deck = TestUtils.VanillaDeck(), FillDecks = false, Shuffle = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120");
			FixtureGameBuilder.PlayMinion(game, "DEEP_037");
			if (duplicate)
			{
				Assert.Null(game.Player1.Choice);
				Assert.Single(game.Player1.BoardZone);
				return;
			}

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, card => Assert.True(card.IsRace(Race.ELEMENTAL)));
			CardPlayTestHelper.Pick(game, 1);
			Assert.Equal(offers[1].Id, game.Player1.BoardZone[1].Card.Id);
			Assert.Equal(new[] { offers[0].Id, offers[2].Id }, game.Player1.HandZone.Select(p => p.Card.Id));
		}

		[Fact]
		public void SkittishSaucier_DiscountsOnlyOriginalNeighbours()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable outside = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable left = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable saucier = CardPlayTestHelper.Hand(game, "DINO_137");
			IPlayable right = CardPlayTestHelper.Hand(game, "CS2_023");
			IPlayable next = CardPlayTestHelper.Hand(game, "CS2_023");
			CardPlayTestHelper.Play(game, saucier);
			Assert.Equal((3, 2, 2, 3), (outside.Cost, left.Cost, right.Cost, next.Cost));
		}

		private static int CountBonusEffects(Minion minion) => new[]
		{
			minion.HasTaunt, minion.HasDivineShield, minion.CantBeTargetedBySpells, minion.Poisonous,
			minion.HasLifeSteal, minion.HasWindfury, minion.IsRush, minion[GameTag.REBORN] > 0
		}.Count(active => active);
	}
}
