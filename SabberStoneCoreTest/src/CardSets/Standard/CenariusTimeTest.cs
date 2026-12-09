// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>subsystem G: Choose Thrice, skipped turns, the lunar cycle, minions sent into the future.</summary>
	public class CenariusTimeTest
	{
		private static Minion[] Mine(Game g) => g.Player1.BoardZone.GetAll().ToArray();

		[Fact]
		public void Cenarius_ChooseThrice_EachPickResolvesBeforeTheNext()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion croc = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			Minion cenarius = FixtureGameBuilder.PlayMinion(g, "EDR_209");
			Assert.Equal(new[] { "EDR_209a", "EDR_209b" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray());
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal((3, 6), (croc.AttackDamage, croc.Health));
			CardPlayTestHelper.Pick(g, 1);
			Minion ancient = Mine(g).Single(m => m.Card.Id == "EDR_209t5");
			Assert.True(ancient.HasTaunt);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Null(g.Player1.Choice);
			Assert.Equal((4, 9), (croc.AttackDamage, croc.Health));
			Assert.Equal((6, 8), (ancient.AttackDamage, ancient.Health));
			Assert.Equal((5, 8), (cenarius.AttackDamage, cenarius.Health));
		}

		[Fact]
		public void EndtimeMurozond_FillsTheBoardWithDragons_HealsFully_AndSkipsYourNextTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			g.Player1.Hero.Damage = 10;
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(g, "END_037");
			Assert.Equal(7, Mine(g).Length);
			Assert.All(Mine(g).Skip(2), m => Assert.True(m.Card.IsRace(Race.DRAGON), m.Card.Id));
			Assert.Equal(30, g.Player1.Hero.Health);
			CardPlayTestHelper.EndTurn(g);
			Assert.Same(g.Player2, g.CurrentPlayer);
			CardPlayTestHelper.EndTurn(g);
			Assert.Same(g.Player2, g.CurrentPlayer);
			CardPlayTestHelper.EndTurn(g);
			Assert.Same(g.Player1, g.CurrentPlayer);
		}

		[Fact]
		public void Aviana_FullMoonRisesOnTheThirdTurnAfter_ThenCardsCostOne()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			IPlayable yeti = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			IPlayable wisp = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Wisp);
			FixtureGameBuilder.PlayMinion(g, "EDR_895");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, yeti.Cost);
			Assert.Equal(1, wisp.Cost);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, yeti.Cost);
		}

		[Fact]
		public void Anachronos_SendsAllOtherMinionsTwoTurnsAhead_TheyReturnExhausted()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion croc = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion anachronos = FixtureGameBuilder.PlayMinion(g, "RLK_919");
			Assert.Equal(new[] { anachronos }, Mine(g));
			Assert.Empty(g.Player2.BoardZone);
			CardPlayTestHelper.PassRound(g);
			Assert.Single(Mine(g));
			Assert.Empty(g.Player2.BoardZone);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(new[] { anachronos, croc }, Mine(g));
			Assert.Equal(new[] { yeti }, g.Player2.BoardZone.GetAll());
			Assert.True(croc.IsExhausted);
		}

		/// <summary>
		/// Engine: an attack made by a start-of-turn trigger (Imprisoned Felmaw awakens) keeps the turn in
		/// MAIN_START_TRIGGERS while a start-of-turn choice (Sphere of Sapience) waits; the draw follows the pick.
		/// The attack must return to the turn-start phase before the draw.
		/// </summary>
		[Fact]
		public void AttackFromAStartOfTurnTrigger_DoesNotSkipTheWaitingTurnStart()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(g, "BT_211");
			CardPlayTestHelper.PlayFromHand(g, "SCH_259");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Pick(g, 0);
			int hand = g.Player1.HandZone.Count;
			CardPlayTestHelper.PassRound(g);

			Assert.Equal(30 - 5, g.Player2.Hero.Health);            // Felmaw awoke and attacked the only enemy
			Assert.NotNull(g.Player1.Choice);
			Assert.Equal(Step.MAIN_START_TRIGGERS, g.Step);
			Assert.Equal(hand, g.Player1.HandZone.Count);
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(Step.MAIN_ACTION, g.Step);
			Assert.Equal(hand + 1, g.Player1.HandZone.Count);
		}

		/// <summary>
		/// Engine (Velen): a Discover Battlecry replayed by Velen's Deathrattle on the opponent's turn is picked at
		/// random; the choice must not stay open into that turn.
		/// </summary>
		[Fact]
		public void Velen_DiscoverReplayedOnTheOpponentsTurn_DoesNotLeaveAChoiceOpen()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(g, "ONY_022");
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			Minion velen = FixtureGameBuilder.PlayMinion(g, "GDB_131");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, velen);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, velen);

			Assert.Equal(Zone.GRAVEYARD, velen.Zone.Type);
			Assert.Same(g.Player2, g.CurrentPlayer);
			Assert.Null(g.Player1.Choice);
			IPlayable spell = Assert.Single(g.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
		}

		[Fact]
		public void Runi_SendsTheHandsMinionsAhead_TheyReturnWithPlusFivePlusFive()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.ClearDeck(g.Player1);
			IPlayable yeti = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti);
			IPlayable croc = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc);
			IPlayable fireball = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.PlayMinion(g, "TIME_EVENT_998");
			Assert.Equal(new[] { fireball }, g.Player1.HandZone.ToArray());
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(new[] { fireball }, g.Player1.HandZone.ToArray());
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(new[] { fireball, yeti, croc }, g.Player1.HandZone.ToArray());
			Assert.Equal((4 + 5, 5 + 5), (((Minion)yeti).AttackDamage, ((Minion)yeti).Health));
			Assert.Equal((2 + 5, 3 + 5), (((Minion)croc).AttackDamage, ((Minion)croc).Health));
		}
	}
}
