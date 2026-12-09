// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Opponent hand and deck, stored references, cost and form changes.</summary>
	public class CoilfangConstrictorTest
	{
		private const string LootHoarder = "EX1_096";   // 2/1, Deathrattle: draw a card
		private const string HarvestGolem = "EX1_556";  // 2/3, Deathrattle: summon a 2/1
		private const string BloodfenRaptor = "CS2_172";

		private static bool CanPlay(Game g, IPlayable card) =>
			g.CurrentPlayer.Options().Any(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));

		[Fact]
		public void CoilfangConstrictor_ChosenEnemyCardCannotBePlayedOnTheirNextTurnOnly()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable a = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti, g.Player2);
			IPlayable b = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc, g.Player2);
			IPlayable c = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Raptor, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "TID_744");
			Assert.Equal(3, g.Player1.Choice.Choices.Count);
			IPlayable chosen = CardPlayTestHelper.Pick(g, 1);
			CardPlayTestHelper.EndTurn(g);
			Assert.False(CanPlay(g, chosen));
			foreach (IPlayable other in new[] { a, b, c }.Where(p => p != chosen))
				Assert.True(CanPlay(g, other));
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.True(CanPlay(g, chosen));
		}

		[Fact]
		public void EmeraldBounty_DrawsTwoCardsThatCannotBePlayedThisTurnOrNext()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "EDR_234");
			IPlayable[] drawn = g.Player1.HandZone.ToArray();
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc }, drawn.Select(p => p.Card.Id).ToArray());
			Assert.All(drawn, p => Assert.False(CanPlay(g, p)));
			CardPlayTestHelper.PassRound(g);
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Raptor);
			Assert.All(drawn, p => Assert.False(CanPlay(g, p)));
			IPlayable fresh = g.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Raptor);
			Assert.True(CanPlay(g, fresh));
			CardPlayTestHelper.PassRound(g);
			Assert.All(drawn, p => Assert.True(CanPlay(g, p)));
		}

		[Fact]
		public void HighCultistHerenn_SummonsTwoDeathrattleMinionsFromTheDeckAndTheyFight()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, LootHoarder, HarvestGolem);
			CardPlayTestHelper.PlayFromHand(g, "TLC_810");
			Assert.Equal(new[] { "TLC_810", HarvestGolem }.OrderBy(i => i).ToArray(),
				g.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(i => i).ToArray());
			Minion golem = g.Player1.BoardZone.Single(m => m.Card.Id == HarvestGolem);
			Assert.Equal(1, golem.Health);
			Assert.Contains(g.Player1.GraveyardZone, p => p.Card.Id == LootHoarder);
			Assert.Equal(new[] { BoardAndWeaponFixture.Yeti }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void FelsoulJailer_DiscardsAnEnemyMinionAndReturnsItOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(g.Player2); // Naturalize gives the enemy two draws
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball, g.Player2);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti, g.Player2);
			Minion jailer = FixtureGameBuilder.PlayMinion(g, "CS3_003");
			Assert.Equal(new[] { BoardAndWeaponFixture.Fireball }, g.Player2.HandZone.Select(p => p.Card.Id).ToArray());
			FixtureGameBuilder.Kill(g, jailer);
			Assert.Equal(new[] { BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti }, g.Player2.HandZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void FelsoulJailer_WithoutAnEnemyMinionReturnsNothing()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(g.Player2); // Naturalize gives the enemy two draws
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball, g.Player2);
			Minion jailer = FixtureGameBuilder.PlayMinion(g, "CS3_003");
			FixtureGameBuilder.Kill(g, jailer);
			Assert.Equal(new[] { BoardAndWeaponFixture.Fireball }, g.Player2.HandZone.Select(p => p.Card.Id).ToArray());
		}

		[Fact]
		public void ExoticHoundmaster_DrawsABeastAndImbuesTheHeroPower()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "EDR_226");
			Assert.Equal(new[] { BoardAndWeaponFixture.Croc }, g.Player1.HandZone.Select(p => p.Card.Id).ToArray());
			Assert.Equal(1, g.Player1[GameTag.IMBUE_COUNT]);
		}

		[Fact]
		public void RaDen_DeathrattleSummonsEachOtherMinionPlayedThatDidNotStartInTheDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(g, BoardAndWeaponFixture.Elemental);
			FixtureGameBuilder.PlayMinion(g, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			g.Player1.UsedMana = 0;
			Minion raden = FixtureGameBuilder.PlayMinion(g, "TTN_481");
			FixtureGameBuilder.Kill(g, raden);
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == BoardAndWeaponFixture.Elemental));
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id == BoardAndWeaponFixture.Croc));
			Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "TTN_481");
			Assert.Equal(4, g.Player1.BoardZone.Count);
		}

		[Fact]
		public void NajakHexxen_TakesAnEnemyMinionAndGivesItBackOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion najak = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_331", yeti);
			Assert.Same(g.Player1, yeti.Controller);
			FixtureGameBuilder.Kill(g, najak);
			Assert.Same(g.Player2, yeti.Controller);
			Assert.Contains(yeti, g.Player2.BoardZone);
		}

		[Fact]
		public void Fatebreaker_CastsAShredOfTimeFromTheDeckAndGainsThreeThree()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(g.Player1, "TIME_025t", BoardAndWeaponFixture.Yeti);
			Minion fate = (Minion)CardPlayTestHelper.PlayFromHand(g, "TIME_028");
			Assert.Equal(7, fate.AttackDamage);
			Assert.Equal(7, fate.Health);
			Assert.DoesNotContain(g.Player1.DeckZone, p => p.Card.Id == "TIME_025t");
			Assert.Equal(1, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void Fatebreaker_WithoutAShredIsAPlainBody()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion fate = (Minion)CardPlayTestHelper.PlayFromHand(g, "TIME_028");
			Assert.Equal(4, fate.AttackDamage);
			Assert.Equal(4, fate.Health);
		}

		[Fact]
		public void Murozond_AttackBecomesInfinityAtTheStartOfYourNextTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion muro = (Minion)CardPlayTestHelper.PlayFromHand(g, "TIME_024");
			Assert.Equal(8, muro.AttackDamage);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(8, muro.AttackDamage);
			CardPlayTestHelper.EndTurn(g);
			Assert.True(muro.AttackDamage >= 1000000000);
		}

		[Fact]
		public void AcolyteOfInfinity_SetsAHandCardCostToInfinityAndRestoresItOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			IPlayable card = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			Minion acolyte = (Minion)CardPlayTestHelper.PlayFromHand(g, "END_018");
			Assert.True(card.Cost >= 1000000000);
			FixtureGameBuilder.Kill(g, acolyte);
			Assert.Equal(4, card.Cost);
		}

		[Fact]
		public void Alarashi_TransformsHandMinionsIntoDemonsKeepingCostAndStats()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			IPlayable yeti = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "EDR_493");
			IPlayable[] hand = g.Player1.HandZone.ToArray();
			Assert.Equal(2, hand.Length);
			Assert.DoesNotContain(hand, p => ReferenceEquals(p, yeti));
			IPlayable minion = hand.Single(p => p.Card.Type == CardType.MINION);
			Assert.True(minion.Card.IsRace(Race.DEMON));
			Assert.Equal(4, minion.Cost);
			Assert.Equal(4, ((Minion)minion).AttackDamage);
			Assert.Equal(5, ((Minion)minion).Health);
			Assert.Contains(hand, p => p.Card.Id == BoardAndWeaponFixture.Fireball);
		}

		[Fact]
		public void DeckOfLunacy_TransformsDeckSpellsIntoSpellsCostingThreeMoreKeepingTheirCost()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			var deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Moonfire, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(g, "DMF_108");
			IPlayable[] now = g.Player1.DeckZone.ToArray();
			Assert.Equal(3, now.Length);
			Assert.Contains(now, p => p.Card.Id == BoardAndWeaponFixture.Yeti);
			IPlayable[] spells = now.Where(p => p.Card.Type == CardType.SPELL).ToArray();
			Assert.Equal(2, spells.Length);
			Assert.Contains(spells, p => p.Card.Cost == 3 && p.Cost == 0);
			Assert.Contains(spells, p => p.Card.Cost == 5 && p.Cost == 2);
		}

		[Fact]
		public void Ashamane_FillsTheHandWithCopiesFromTheEnemyDeckCostingThreeLess()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Senjin, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(g, "EDR_527");
			IPlayable[] hand = g.Player1.HandZone.ToArray();
			Assert.Equal(3, hand.Length);
			Assert.Equal(3, g.Player2.DeckZone.Count);
			foreach (IPlayable p in hand)
				Assert.Equal(System.Math.Max(0, p.Card.Cost - 3), p.Cost);
			Assert.Equal(new[] { BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Senjin, BoardAndWeaponFixture.Yeti }.OrderBy(i => i).ToArray(),
				hand.Select(p => p.Card.Id).OrderBy(i => i).ToArray());
		}

		[Fact]
		public void DissolvingOoze_DestroysAFriendlyMinionAndGivesBonesOfItsStats()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion target = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, "TLC_252", yeti);
			Assert.Contains(yeti, g.Player1.GraveyardZone.OfType<Minion>());
			IPlayable bones = Assert.Single(g.Player1.HandZone);
			Assert.Equal("TLC_829t", bones.Card.Id);
			CardPlayTestHelper.Play(g, bones, target);
			Assert.Equal(2 + 4, target.AttackDamage);
			Assert.Equal(3 + 5, target.Health);
		}

		[Fact]
		public void Chronochiller_StopsTheStartOfTurnDrawWhileOnTheBoard()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Board(g.Player1, "TIME_617");
			CardPlayTestHelper.PassRound(g);
			Assert.Empty(g.Player1.HandZone);
			Game plain = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PassRound(plain);
			Assert.Single(plain.Player1.HandZone);
		}

		[Fact]
		public void WizenedTruthseeker_ResetsTheCostOfEveryCardInBothHands()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			IPlayable mine = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			IPlayable theirs = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball, g.Player2);
			mine.Cost = 1;
			theirs.Cost = 1;
			CardPlayTestHelper.PlayFromHand(g, "TIME_057");
			Assert.Equal(4, mine.Cost);
			Assert.Equal(4, theirs.Cost);
		}

		[Fact]
		public void PortalmancerSkyla_SwapsTheCostsOfTheLowestAndHighestSpellsInHand()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable low = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Moonfire);
			IPlayable mid = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Frostbolt);
			IPlayable high = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "WORK_063");
			Assert.Equal(4, low.Cost);
			Assert.Equal(2, mid.Cost);
			Assert.Equal(0, high.Cost);
		}

		[Fact]
		public void CityChiefEsho_BuffsEveryOtherMinionWhenTheDeckSharesAType()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion onBoard = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable inHand = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			var deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "TLC_110");
			Assert.Equal(6, onBoard.AttackDamage);
			Assert.Equal(7, onBoard.Health);
			Assert.Equal(6, ((Minion)inHand).AttackDamage);
			Assert.Equal(4, ((Minion)deck[0]).AttackDamage);
			Assert.Equal(5, ((Minion)deck[1]).AttackDamage);
		}

		[Fact]
		public void CityChiefEsho_MixedTypesInTheDeckGiveNothing()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion onBoard = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(g, "TLC_110");
			Assert.Equal(4, onBoard.AttackDamage);
		}

		[Fact]
		public void Lumia_MakesAHeroImmuneForTheRestOfTheTurnAfterItTakesDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(g, "GDB_144");
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			Assert.Equal(24, g.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			Assert.Equal(24, g.Player2.Hero.Health);
			Assert.True(g.Player2.Hero.IsImmune);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Frostbolt, g.Player1.Hero);
			Assert.Equal(27, g.Player1.Hero.Health);
			Assert.True(g.Player1.Hero.IsImmune);
			CardPlayTestHelper.EndTurn(g);
			Assert.False(g.Player2.Hero.IsImmune);
			Assert.False(g.Player1.Hero.IsImmune);
		}

		[Fact]
		public void ParalyticPoison_GivesTheWeaponAttackAndMakesTheHeroImmuneWhileAttacking()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.WarAxe);
			CardPlayTestHelper.PlayFromHand(g, "BAR_321");
			Assert.Equal(4, g.Player1.Hero.AttackDamage);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, yeti);
			Assert.Equal(30, g.Player1.Hero.Health);
			Assert.Equal(1, yeti.Health);
		}

		[Fact]
		public void ForgottenMillennium_FillsTheHandWithUndeadThatCostHealthOnlyThisTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(g, "TIME_615");
			IPlayable[] hand = g.Player1.HandZone.ToArray();
			Assert.Equal(10, hand.Length);
			Assert.All(hand, p => Assert.True(p.Card.Type == CardType.MINION && p.Card.IsRace(Race.UNDEAD)));
			IPlayable cheap = hand.OrderBy(p => p.Card.Cost).First();
			int mana = g.Player1.RemainingMana;
			int health = g.Player1.Hero.Health;
			CardPlayTestHelper.Play(g, cheap);
			Assert.Equal(mana, g.Player1.RemainingMana);
			Assert.Equal(health - cheap.Card.Cost, g.Player1.Hero.Health);
			CardPlayTestHelper.PassRound(g);
			IPlayable other = g.Player1.HandZone.First(p => p.Card.Type == CardType.MINION);
			Assert.False(other.CostsHealth);
		}

		[Fact]
		public void TitanforgedTraps_DiscoversASecretAndCastsIt_ForgedDoesItTwice()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TTN_302");
			Card[] offers = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, o => Assert.True(o.IsSecret));
			CardPlayTestHelper.Pick(g);
			Assert.Equal(offers[0].Id, Assert.Single(g.Player1.SecretZone).Card.Id);

			Game g2 = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g2, "TTN_302t");
			CardPlayTestHelper.Pick(g2);
			Assert.Single(g2.Player1.SecretZone);
			Assert.NotNull(g2.Player1.Choice);
			Card first = g2.Player1.SecretZone.Single().Card;
			Assert.DoesNotContain(CardPlayTestHelper.ChoiceCards(g2), o => o.Id == first.Id);
			CardPlayTestHelper.Pick(g2);
			Assert.Equal(2, g2.Player1.SecretZone.Count);
			Assert.Null(g2.Player1.Choice);
		}

		[Theory]
		[InlineData(4, 1)]
		[InlineData(5, 2)]
		[InlineData(10, 3)]
		public void LivingSeed_DrawsABeastAndReducesItsCostByTheRank(int baseMana, int reduction)
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.CoreHound, BoardAndWeaponFixture.Fireball);
			g.Player1.BaseMana = baseMana;
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, "BAR_536");
			IPlayable beast = Assert.Single(g.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.CoreHound, beast.Card.Id);
			Assert.Equal(7 - reduction, beast.Cost);
		}

		[Fact]
		public void YShaarjTheDefiler_AddsCopiesOfPlayedCorruptedCardsCostingZeroThisTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(g, "DMF_117t");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, "DMF_188");
			IPlayable copy = Assert.Single(g.Player1.HandZone);
			Assert.Equal("DMF_117t", copy.Card.Id);
			Assert.Equal(0, copy.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(copy.Card.Cost, copy.Cost);
		}
	}
}
