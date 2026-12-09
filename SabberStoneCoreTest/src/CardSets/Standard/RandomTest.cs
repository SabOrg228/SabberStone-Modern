// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family E: random card generation. Public path: Options() -> Game.Process(); explicit
	/// decks, empty hands, 10 mana, Wild format (shared NewGame fixture).
	/// </summary>
	public class RandomTest
	{
		private const string Yeti = "CS2_182";
		private const string Wisp = "CS2_231";
		private const string Moonfire = "CS2_008";
		private const string Fireball = "CS2_029";
		private const int Fire = 2;   // SPELL_SCHOOL

		private static Game NewGame(CardClass p1)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 10).ToArray());
			return g;
		}

		private static bool IsFireSpell(IPlayable p) => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == Fire;

		// ---------------- ETC_367 Melomania ----------------

		[Fact]
		public void Melomania_EachMinionPlayedThisTurnAddsAShamanSpell()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "ETC_367");
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Equal(2, g.Player1.HandZone.Count);
			Assert.All(g.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.True(Cards.IsClassCard(p.Card, CardClass.SHAMAN));
			});
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Clear(g.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(g, Wisp);
			Assert.Empty(g.Player1.HandZone);
		}

		// ---------------- ETC_540 Pyrotechnician ----------------

		[Fact]
		public void Pyrotechnician_AfterYouCastASpellAddsAFireSpell()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(g.Player1, "ETC_540");
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			IPlayable added = g.Player1.HandZone.Single();
			Assert.True(IsFireSpell(added), added.Card.Id);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player1.Hero);
			Assert.Single(g.Player1.HandZone);
		}

		// ---------------- GDB_301 Supernova ----------------

		[Fact]
		public void Supernova_FillsTheHandWithFireSpellsThatCostOne()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "GDB_301");
			Assert.Equal(10, g.Player1.HandZone.Count);
			IPlayable[] fire = g.Player1.HandZone.Skip(2).ToArray();
			Assert.Equal(8, fire.Length);
			Assert.All(fire, p =>
			{
				Assert.True(IsFireSpell(p), p.Card.Id);
				Assert.Equal(1, p.Cost);
			});
		}

		// ---------------- GDB_303 Blasteroid ----------------

		[Fact]
		public void Blasteroid_ShufflesFiveFireSpellsCostingTwoLess()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "GDB_303");
			IPlayable[] fire = g.Player1.DeckZone.Where(IsFireSpell).ToArray();
			Assert.Equal(15, g.Player1.DeckZone.Count);
			Assert.Equal(5, fire.Length);
			Assert.All(fire, p => Assert.Equal(System.Math.Max(0, p.Card.Cost - 2), p.Cost));
		}

		// ---------------- SCH_234 Shifty Sophomore ----------------

		[Fact]
		public void ShiftySophomore_SpellburstAddsOneComboCard()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(g.Player1, "SCH_234");
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			IPlayable combo = g.Player1.HandZone.Single();
			Assert.True(combo.Card[GameTag.COMBO] > 0, combo.Card.Id);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			Assert.Single(g.Player1.HandZone);
		}

		// ---------------- SCH_224 Headmaster Kel'Thuzad ----------------

		[Fact]
		public void HeadmasterKelThuzad_SpellburstSummonsTheMinionsTheSpellDestroyed()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "SCH_224");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, Fireball, enemy);
			Assert.True(enemy.Zone is GraveyardZone);
			Minion raised = g.Player1.BoardZone.Single(m => m.Card.Id == Yeti);
			Assert.Equal(4, raised.AttackDamage);
			Assert.Equal(5, raised.Health);

			Minion second = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, Fireball, second);
			Assert.True(second.Zone is GraveyardZone);
			Assert.Single(g.Player1.BoardZone, m => m.Card.Id == Yeti);
		}

		[Fact]
		public void HeadmasterKelThuzad_SpellThatKillsNothingSpendsTheSpellburst()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "SCH_224");
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, Fireball, enemy);
			Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == Yeti);
		}
	}
}
