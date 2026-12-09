// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Godfather Kazakus (CAP_405) Trial rules from 228 recorded plays. The test puts a Trial
	/// with fixed effects in hand, sets MODULAR_ENTITY_PART_1/2 to the effect dbfIds and plays it through Game.Process.
	/// </summary>
	public class ShamTrialTest
	{
		private const string Kazakus = "CAP_405";
		private const string Rushed = "CAP_405tb1", Grueling = "CAP_405tb2", Unending = "CAP_405tb3";
		private const string Detained = "CAP_405t1", Conspiracy = "CAP_405t2", Smuggling = "CAP_405t3",
			Crate = "CAP_405t4", Shiv = "CAP_405t5", Contract = "CAP_405t6", Perjury = "CAP_405t7",
			Swill = "CAP_405t8", Tonic = "CAP_405t9";
		private const string Yeti = "CS2_182", Raider = "CS2_168", Fireball = "CS2_029", Shieldbearer = "EX1_405";
		private const string Voidlord = "CORE_LOOT_368";

		private static readonly string[] Effects =
			{ Detained, Conspiracy, Smuggling, Crate, Shiv, Contract, Perjury, Swill, Tonic };

		private static Game NewGame(int seed = 251952) => FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST, seed);

		private static IPlayable Trial(Game g, string trial, string first, string second)
		{
			IPlayable card = CardPlayTestHelper.Hand(g, trial, g.CurrentPlayer);
			Assert.NotNull(Cards.FromId(first));
			Assert.NotNull(Cards.FromId(second));
			card[GameTag.MODULAR_ENTITY_PART_1] = Cards.FromId(first).AssetId;
			card[GameTag.MODULAR_ENTITY_PART_2] = Cards.FromId(second).AssetId;
			return card;
		}

		private static void PlayTrial(Game g, string trial, string first, string second) =>
			CardPlayTestHelper.Play(g, Trial(g, trial, first, second));

		private static string[] Offered(Game g) => CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray();

		// ---------------- the chain of choices ----------------

		[Fact]
		public void Battlecry_OffersThreeDifferentEffects()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, Kazakus);
			string[] offered = Offered(g);
			Assert.Equal(3, offered.Length);
			Assert.Equal(3, offered.Distinct().Count());
			Assert.All(offered, id => Assert.Contains(id, Effects));
		}

		[Fact]
		public void SecondChoice_DrawsFromTheEightOtherEffects()
		{
			var seenFirst = new HashSet<string>();
			bool unpickedOfferedAgain = false;
			for (int seed = 1; seed <= 40; seed++)
			{
				Game g = NewGame(seed);
				FixtureGameBuilder.PlayMinion(g, Kazakus);
				string[] first = Offered(g);
				seenFirst.UnionWith(first);
				string picked = CardPlayTestHelper.Pick(g, 0).Card.Id;

				string[] second = Offered(g);
				Assert.Equal(3, second.Length);
				Assert.Equal(3, second.Distinct().Count());
				Assert.All(second, id => Assert.Contains(id, Effects));
				Assert.DoesNotContain(picked, second);
				unpickedOfferedAgain |= second.Any(id => id == first[1] || id == first[2]);
			}
			// replays: every effect shows up in the first choice; an effect passed over there comes back in the second
			Assert.Equal(9, seenFirst.Count);
			Assert.True(unpickedOfferedAgain);
		}

		[Fact]
		public void ThirdChoice_IsTheLengthOfTheTrial_InServerOrder()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, Kazakus);
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(new[] { "CAP_405tb3b", "CAP_405tb2b", "CAP_405tb1b" }, Offered(g));
		}

		[Theory]
		[InlineData(2, Rushed, 7)]
		[InlineData(1, Grueling, 4)]
		[InlineData(0, Unending, 0)]
		public void Chain_PutsTheTrialIntoTheHand_WithBothEffectsInPickOrder(int length, string trialId, int cost)
		{
			Game g = NewGame();
			Minion kazakus = FixtureGameBuilder.PlayMinion(g, Kazakus);
			Card first = CardPlayTestHelper.Pick(g, 1).Card;
			Card second = CardPlayTestHelper.Pick(g, 2).Card;
			CardPlayTestHelper.Pick(g, length);

			Assert.Null(g.Player1.Choice);
			Assert.Same(g.Player1.BoardZone, kazakus.Zone);
			IPlayable trial = Assert.Single(g.Player1.HandZone);
			Assert.Equal(trialId, trial.Card.Id);
			Assert.Equal(cost, trial.Cost);
			Assert.Equal(first.AssetId, trial[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(second.AssetId, trial[GameTag.MODULAR_ENTITY_PART_2]);
		}

		[Fact]
		public void Chain_RushedTrial_IsPlayedFromTheHand()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, Kazakus);
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 2);
			IPlayable trial = Assert.Single(g.Player1.HandZone);
			Assert.Equal(Rushed, trial.Card.Id);
			Assert.Equal(7, g.Player1.RemainingMana);
			CardPlayTestHelper.Play(g, trial);
			Assert.Same(g.Player1.GraveyardZone, trial.Zone);
			Assert.Equal(0, g.Player1.RemainingMana);
		}

		[Fact]
		public void Chain_SurvivesACloneBetweenThePicks()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, Kazakus);
			Card first = CardPlayTestHelper.Pick(g, 0).Card;
			Game clone = g.Clone();
			Card second = CardPlayTestHelper.Pick(clone, 1).Card;
			CardPlayTestHelper.Pick(clone, 1);

			IPlayable trial = Assert.Single(clone.Player1.HandZone);
			Assert.Equal(Grueling, trial.Card.Id);
			Assert.Equal(first.AssetId, trial[GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(second.AssetId, trial[GameTag.MODULAR_ENTITY_PART_2]);
			Assert.NotNull(g.Player1.Choice);
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void Chain_WithAFullHand_BurnsTheTrial()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, Kazakus);
			for (int i = 0; i < 10; i++)
				CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 2);
			Assert.Null(g.Player1.Choice);
			Assert.Equal(10, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Equal(Yeti, p.Card.Id));
			Assert.Equal(1, g.Player1.GraveyardZone.Count(p => p.Card.Id == Rushed));
		}

		[Fact]
		public void DoubledBattlecry_PlotsTwoTrials_OneChainAfterTheOther()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, "LOE_077");   // Brann Bronzebeard
			FixtureGameBuilder.PlayMinion(g, Kazakus);
			var picks = new List<Card>();
			foreach (int length in new[] { 2, 1 })
			{
				picks.Add(CardPlayTestHelper.Pick(g, 0).Card);
				picks.Add(CardPlayTestHelper.Pick(g, 1).Card);
				Assert.Equal(new[] { "CAP_405tb3b", "CAP_405tb2b", "CAP_405tb1b" }, Offered(g));
				CardPlayTestHelper.Pick(g, length);
			}
			Assert.Null(g.Player1.Choice);
			Assert.Equal(new[] { Rushed, Grueling }, g.Player1.HandZone.Select(p => p.Card.Id));
			Assert.Equal(picks[0].AssetId, g.Player1.HandZone[0][GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(picks[1].AssetId, g.Player1.HandZone[0][GameTag.MODULAR_ENTITY_PART_2]);
			Assert.Equal(picks[2].AssetId, g.Player1.HandZone[1][GameTag.MODULAR_ENTITY_PART_1]);
			Assert.Equal(picks[3].AssetId, g.Player1.HandZone[1][GameTag.MODULAR_ENTITY_PART_2]);
		}

		// ---------------- Rushed Trial: the nine effects ----------------

		[Fact]
		public void Swill_Restores12_Crate_Draws3()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 20;
			int deck = g.Player1.DeckZone.Count;
			PlayTrial(g, Rushed, Swill, Crate);
			Assert.Equal(8, g.Player1.Hero.Damage);
			Assert.Equal(3, g.Player1.HandZone.Count);
			Assert.Equal(deck - 3, g.Player1.DeckZone.Count);
			Assert.Equal(7, g.Player1.UsedMana);
		}

		[Fact]
		public void Effects_RunInPickOrder()
		{
			Game drawThenDiscount = NewGame();
			CardPlayTestHelper.Deck(drawThenDiscount.Player1, Yeti, Yeti, Yeti);
			PlayTrial(drawThenDiscount, Rushed, Crate, Perjury);
			Assert.Equal(3, drawThenDiscount.Player1.HandZone.Count);
			Assert.All(drawThenDiscount.Player1.HandZone, p => Assert.Equal(2, p.Cost));

			Game discountThenDraw = NewGame();
			CardPlayTestHelper.Deck(discountThenDraw.Player1, Yeti, Yeti, Yeti);
			PlayTrial(discountThenDraw, Rushed, Perjury, Crate);
			Assert.Equal(3, discountThenDraw.Player1.HandZone.Count);
			Assert.All(discountThenDraw.Player1.HandZone, p => Assert.Equal(4, p.Cost));
		}

		[Fact]
		public void Shiv_Gives3_3_ToOwnMinionsInHandAndOnBoard()
		{
			Game g = NewGame();
			Minion mine = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			var held = (Minion)CardPlayTestHelper.Hand(g, Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(g, Fireball);
			var enemyHeld = (Minion)CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			PlayTrial(g, Rushed, Shiv, Swill);

			Assert.Equal(7, mine.AttackDamage);
			Assert.Equal(8, mine.Health);
			Assert.Equal(7, held.AttackDamage);
			Assert.Equal(8, held.Health);
			Assert.Equal(4, enemy.AttackDamage);
			Assert.Equal(5, enemy.Health);
			Assert.Equal(4, enemyHeld.AttackDamage);
			Assert.Equal(5, enemyHeld.Health);
			Assert.Equal(4, spell.Cost);
		}

		[Fact]
		public void Contract_SummonsThreeRandom3CostMinions()
		{
			Game g = NewGame();
			PlayTrial(g, Rushed, Contract, Swill);
			Assert.Equal(3, g.Player1.BoardZone.Count);
			Assert.All(g.Player1.BoardZone, m => Assert.Equal(3, m.Card.Cost));
			Assert.All(g.Player1.BoardZone, m => Assert.True(m.Card.Collectible));
		}

		[Fact]
		public void Contract_FillsOnlyTheFreeBoardSlots()
		{
			Game g = NewGame();
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(g.Player1, Yeti);
			PlayTrial(g, Rushed, Contract, Swill);
			Assert.Equal(7, g.Player1.BoardZone.Count);
			Assert.Equal(2, g.Player1.BoardZone.Count(m => m.Card.Id != Yeti && m.Card.Cost == 3));
		}

		[Fact]
		public void Perjury_ReducesMinionsInOwnHandBy2_NotBelowZero()
		{
			Game g = NewGame();
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			IPlayable raider = CardPlayTestHelper.Hand(g, Raider);
			IPlayable spell = CardPlayTestHelper.Hand(g, Fireball);
			IPlayable enemyYeti = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			PlayTrial(g, Rushed, Perjury, Swill);
			Assert.Equal(2, yeti.Cost);
			Assert.Equal(0, raider.Cost);
			Assert.Equal(4, spell.Cost);
			Assert.Equal(4, enemyYeti.Cost);
		}

		[Fact]
		public void Tonic_SummonsAVoidlord()
		{
			Game g = NewGame();
			PlayTrial(g, Rushed, Tonic, Swill);
			Minion voidlord = Assert.Single(g.Player1.BoardZone);
			Assert.Equal(Voidlord, voidlord.Card.Id);
			Assert.Equal(3, voidlord.AttackDamage);
			Assert.Equal(9, voidlord.Health);
		}

		[Fact]
		public void Conspiracy_TakesControlOfAnEnemyMinion()
		{
			Game g = NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			PlayTrial(g, Rushed, Conspiracy, Swill);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Same(enemy, Assert.Single(g.Player1.BoardZone));
			Assert.Same(g.Player1, enemy.Controller);
		}

		[Fact]
		public void Conspiracy_WithAFullBoard_DestroysTheMinion()
		{
			// replay ec7463a4: Tonic filled the board, the minion taken next got TO_BE_DESTROYED
			Game g = NewGame();
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			PlayTrial(g, Rushed, Conspiracy, Swill);
			Assert.Equal(7, g.Player1.BoardZone.Count);
			Assert.Empty(g.Player2.BoardZone);
			Assert.Same(g.Player2.GraveyardZone, enemy.Zone);
		}

		[Fact]
		public void Conspiracy_WithoutEnemyMinions_DoesNothing()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 20;
			PlayTrial(g, Rushed, Conspiracy, Swill);
			Assert.Empty(g.Player1.BoardZone);
			Assert.Equal(8, g.Player1.Hero.Damage);
		}

		[Fact]
		public void Smuggling_StealsTwoCardsFromTheEnemyHand()
		{
			Game g = NewGame();
			var theirs = new[] { CardPlayTestHelper.Hand(g, Yeti, g.Player2), CardPlayTestHelper.Hand(g, Fireball, g.Player2), CardPlayTestHelper.Hand(g, Raider, g.Player2) };
			PlayTrial(g, Rushed, Smuggling, Swill);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p => Assert.Contains(p, theirs));
			Assert.All(g.Player1.HandZone, p => Assert.Same(g.Player1, p.Controller));
			IPlayable left = Assert.Single(g.Player2.HandZone);
			Assert.Contains(left, theirs);
			Assert.DoesNotContain(left, g.Player1.HandZone);
		}

		[Fact]
		public void Smuggling_WithOneCardInTheEnemyHand_StealsIt()
		{
			Game g = NewGame();
			IPlayable only = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			PlayTrial(g, Rushed, Smuggling, Swill);
			Assert.Same(only, Assert.Single(g.Player1.HandZone));
			Assert.Empty(g.Player2.HandZone);
		}

		[Fact]
		public void Smuggling_IntoAFullHand_BurnsTheCard()
		{
			// replay 1681bf90: own hand of 10, the stolen card went to the graveyard of its owner
			Game g = NewGame();
			var theirs = new[] { CardPlayTestHelper.Hand(g, Yeti, g.Player2), CardPlayTestHelper.Hand(g, Fireball, g.Player2), CardPlayTestHelper.Hand(g, Raider, g.Player2) };
			IPlayable trial = Trial(g, Rushed, Smuggling, Swill);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.Play(g, trial);
			Assert.Equal(10, g.Player1.HandZone.Count);
			Assert.Equal(1, g.Player1.HandZone.Count(p => theirs.Contains(p)));
			Assert.Single(g.Player2.HandZone);
			Assert.Equal(1, g.Player2.GraveyardZone.Count(p => theirs.Contains(p)));
		}

		[Fact]
		public void Detained_TwoMinions_AttackEachOtherOnce_HeroesAreNotAttacked()
		{
			Game g = NewGame();
			Minion mine = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			PlayTrial(g, Rushed, Detained, Crate);
			// 4/5 against 4/5: the first attack leaves both at 1 Health, the second one kills both
			Assert.Same(g.Player1.GraveyardZone, mine.Zone);
			Assert.Same(g.Player2.GraveyardZone, enemy.Zone);
			Assert.Equal(0, g.Player1.Hero.Damage);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Detained_FriendlyMinionsAttackEachOther()
		{
			// 50 of the 74 attacks in the replays hit a minion of the attacker's own side
			Game g = NewGame();
			Minion a = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player1, Yeti);
			PlayTrial(g, Rushed, Detained, Crate);
			Assert.Same(g.Player1.GraveyardZone, a.Zone);
			Assert.Same(g.Player1.GraveyardZone, b.Zone);
			Assert.Equal(0, g.Player2.Hero.Damage);
		}

		[Fact]
		public void Detained_AMortallyWoundedMinionDoesNotAttack_AndIsNotATarget()
		{
			// Whoever goes first, the 0/4 is at 0 Health after one exchange: it does not attack afterwards and the
			// Yeti has no other minion to attack. Two exchanges would leave the same board, so count the attacks.
			Game g = NewGame();
			Minion shieldbearer = CardPlayTestHelper.Board(g.Player1, Shieldbearer);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, Yeti);
			PlayTrial(g, Rushed, Detained, Crate);
			Assert.Same(g.Player1.GraveyardZone, shieldbearer.Zone);
			Assert.Same(g.Player2.BoardZone, yeti.Zone);
			Assert.Equal(0, yeti.Damage);
			Assert.Equal(1, shieldbearer.NumAttacksThisTurn + yeti.NumAttacksThisTurn);
		}

		[Fact]
		public void Detained_ASingleMinion_DoesNotAttack()
		{
			Game g = NewGame();
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			PlayTrial(g, Rushed, Detained, Crate);
			Assert.Equal(0, enemy.Damage);
			Assert.Equal(0, enemy.NumAttacksThisTurn);
			Assert.Equal(0, g.Player1.Hero.Damage);
		}

		[Fact]
		public void Detained_EveryLivingMinionAttacksAtMostOnce()
		{
			for (int seed = 1; seed <= 20; seed++)
			{
				Game g = NewGame(seed);
				var minions = new List<Minion>();
				for (int i = 0; i < 3; i++)
				{
					minions.Add(CardPlayTestHelper.Board(g.Player1, "CS2_186"));   // War Golem 7/7
					minions.Add(CardPlayTestHelper.Board(g.Player2, "CS2_119"));   // Oasis Snapjaw 2/7
				}
				PlayTrial(g, Rushed, Detained, Swill);
				Assert.All(minions, m => Assert.InRange(m.NumAttacksThisTurn, 0, 1));
				// a minion that is still alive had a living minion to attack unless every other one was dead by then
				foreach (Minion survivor in minions.Where(m => m.Zone is BoardZone))
					if (minions.Count(m => m.Zone is BoardZone) > 1)
						Assert.Equal(1, survivor.NumAttacksThisTurn);
				Assert.Equal(0, g.Player1.Hero.Damage);
				Assert.Equal(0, g.Player2.Hero.Damage);
			}
		}

		// ---------------- Grueling and Unending Trials ----------------

		[Fact]
		public void GruelingTrial_FinishesAtTheStartOfTheNextOwnTurn()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 20;
			IPlayable trial = Trial(g, Grueling, Swill, Tonic);
			CardPlayTestHelper.Play(g, trial);
			Assert.Equal(4, g.Player1.UsedMana);
			Assert.Equal(20, g.Player1.Hero.Damage);
			Assert.Empty(g.Player1.BoardZone);

			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(20, g.Player1.Hero.Damage);
			Assert.Empty(g.Player1.BoardZone);

			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(8, g.Player1.Hero.Damage);
			Assert.Equal(Voidlord, Assert.Single(g.Player1.BoardZone).Card.Id);

			CardPlayTestHelper.PassRound(g);
			Assert.Equal(8, g.Player1.Hero.Damage);
			Assert.Single(g.Player1.BoardZone);
		}

		[Fact]
		public void UnendingTrial_FinishesAtTheStartOfTheFourthOwnTurn()
		{
			// replay 1010f39a: played on turn 9, ticks on 11, 13 and 15, the effects on 17
			Game g = NewGame();
			g.Player1.Hero.Damage = 20;
			IPlayable trial = Trial(g, Unending, Swill, Tonic);
			CardPlayTestHelper.Play(g, trial);
			Assert.Equal(0, g.Player1.UsedMana);
			for (int round = 1; round <= 3; round++)
			{
				CardPlayTestHelper.PassRound(g);
				Assert.Equal(20, g.Player1.Hero.Damage);
				Assert.Empty(g.Player1.BoardZone);
			}
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(8, g.Player1.Hero.Damage);
			Assert.Equal(Voidlord, Assert.Single(g.Player1.BoardZone).Card.Id);
		}

		[Fact]
		public void TwoPendingTrials_BothFinish()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 20;
			PlayTrial(g, Grueling, Swill, Crate);
			PlayTrial(g, Grueling, Tonic, Perjury);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(8, g.Player1.Hero.Damage);
			Assert.Equal(Voidlord, Assert.Single(g.Player1.BoardZone).Card.Id);
			// three cards of the Crate and the turn draw
			Assert.Equal(4, g.Player1.HandZone.Count);
		}

		[Fact]
		public void PendingTrial_SurvivesAClone()
		{
			Game g = NewGame();
			g.Player1.Hero.Damage = 20;
			PlayTrial(g, Grueling, Swill, Tonic);
			Game clone = g.Clone();
			CardPlayTestHelper.PassRound(clone);
			Assert.Equal(8, clone.Player1.Hero.Damage);
			Assert.Equal(Voidlord, Assert.Single(clone.Player1.BoardZone).Card.Id);
			Assert.Equal(20, g.Player1.Hero.Damage);
			Assert.Empty(g.Player1.BoardZone);

			CardPlayTestHelper.PassRound(g);
			Assert.Equal(8, g.Player1.Hero.Damage);
			Assert.Equal(Voidlord, Assert.Single(g.Player1.BoardZone).Card.Id);
		}
	}
}
