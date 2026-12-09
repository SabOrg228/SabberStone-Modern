// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>C: keywords and keyword effects of snapshot 251952.</summary>
	public class KeywordDriftTest
	{
		[Theory]
		[InlineData("AT_069")]
		[InlineData("CS2_088")]
		[InlineData("EX1_110")]
		[InlineData("CORE_EX1_110")]
		[InlineData("OG_188")]
		[InlineData("WON_010")]
		[InlineData("OG_334")]
		[InlineData("WON_313")]
		[InlineData("UNG_010")]
		[InlineData("UNG_086")]
		public void Taunt(string id)
		{
			Game game = GolemStatFixture.NewGame();
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			var m = (Minion)CardPlayTestHelper.PlayFromHand(game, id, id == "AT_069" ? wisp : null);
			Assert.True(m.HasTaunt, id);
		}

		[Theory]
		[InlineData("EX1_089")]
		[InlineData("TRL_900")]
		[InlineData("CORE_TRL_900")]
		public void ChargeOrRush_AttacksOnPlay(string id)
		{
			Game game = GolemStatFixture.NewGame();
			Minion golem = GolemStatFixture.Golem(game.Player2);
			var m = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.Attack(game, m, golem);
			Assert.Equal(7 - m.AttackDamage, golem.Health);
		}

		[Theory]
		[InlineData("CS2_088", 7, 5, 7)]
		[InlineData("EX1_089", 3, 4, 2)]
		[InlineData("EX1_110", 6, 5, 5)]
		[InlineData("TRL_900", 4, 4, 2)]
		[InlineData("UNG_010", 7, 5, 8)]
		[InlineData("AT_011", 2, 1, 4)]
		[InlineData("AT_012", 5, 5, 5)]
		[InlineData("UNG_846", 2, 2, 2)]
		[InlineData("ULD_309", 3, 3, 3)]
		public void SnapshotStats(string id, int cost, int atk, int health)
		{
			Card card = Cards.FromId(id);
			Assert.Equal(cost, card.Cost);
			Assert.Equal(atk, card.ATK);
			Assert.Equal(health, card.Health);
		}

		[Theory]
		[InlineData("OG_209")]
		[InlineData("WON_336")]
		public void Hallazeal_SpellDamageAndLifesteal(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(22, game.Player1.Hero.Health);
		}

		[Theory]
		[InlineData("GVG_046")]
		[InlineData("WON_162")]
		public void KingOfBeasts_NoBattlecry(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			var king = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.False(king.HasBattleCry);
			Assert.Equal(king.Card.ATK + 1, king.AttackDamage);
		}

		[Theory]
		[InlineData("AT_012")]
		[InlineData("WON_058")]
		public void SpawnOfShadows_Battlecry(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.PRIEST);
			var m = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.True(m.HasBattleCry);
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("AT_018")]
		[InlineData("WON_063")]
		public void ConfessorPaletress_Battlecry(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(Rarity.LEGENDARY, game.Player1.BoardZone[1].Card.Rarity);
		}

		[Theory]
		[InlineData("AT_049")]
		[InlineData("WON_085")]
		public void ThunderBluffValiant_Battlecry(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			Minion totem = CardPlayTestHelper.Board(game.Player1, "CS2_050"); // Searing Totem 1/1
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(3, totem.AttackDamage);
		}

		[Theory]
		[InlineData("GVG_007")]
		[InlineData("WON_038")]
		public void FlameLeviathan_DrawnHitsAllButMechs(string id)
		{
			Game game = GolemStatFixture.NewGame();
			Minion mech = CardPlayTestHelper.Board(game.Player2, "GVG_006"); // Mechwarper, Mech 2/3
			Minion wisp = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion golem = GolemStatFixture.Golem(game.Player1);
			CardPlayTestHelper.Deck(game.Player2, id);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(28, game.Player1.Hero.Health);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.True(wisp.IsDead);
			Assert.Equal(5, golem.Health);
			Assert.Equal(mech.Card.Health, mech.Health);
			var leviathan = (Minion)game.Player2.HandZone.Single(p => p.Card.Id == id);
			CardPlayTestHelper.Play(game, leviathan);
			CardPlayTestHelper.Attack(game, leviathan, golem);
			Assert.True(golem.IsDead);
		}

		[Theory]
		[InlineData("GVG_056")]
		[InlineData("WON_114")]
		public void IronJuggernaut_BattlecryAndDeathrattle(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARRIOR);
			int deck = game.Player2.DeckZone.Count;
			var juggernaut = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(deck + 1, game.Player2.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", juggernaut);
			Assert.True(juggernaut.IsDead);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.DeckZone, "GVG_056t"));
		}

		[Fact]
		public void ShimmeringTempest_BattlecryNotDeathrattle()
		{
			Game game = GolemStatFixture.NewGame();
			var tempest = (Minion)CardPlayTestHelper.PlayFromHand(game, "UNG_846");
			Card spell = game.Player1.HandZone.Single().Card;
			Assert.Equal(CardType.SPELL, spell.Type);
			Assert.Equal(CardClass.MAGE, spell.Class);
			Assert.False(tempest.HasDeathrattle);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", tempest);
			Assert.True(tempest.IsDead);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void UnstableEvolution_Echo()
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_504", wisp);
			Minion evolved = game.Player1.BoardZone.Single();
			Assert.Equal(1, evolved.Card.Cost);
			IPlayable echo = game.Player1.HandZone.Single();
			Assert.Equal("LOOT_504", echo.Card.Id);
			CardPlayTestHelper.Play(game, echo, evolved);
			Assert.Equal(2, game.Player1.BoardZone.Single().Card.Cost);
			Assert.Equal("LOOT_504", game.Player1.HandZone.Single().Card.Id);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void DwarvenArchaeologist_DiscoverClassOrNeutral()
		{
			Game game = GolemStatFixture.NewGame();
			var archaeologist = (Minion)CardPlayTestHelper.PlayFromHand(game, "ULD_309");
			Assert.True(archaeologist.HasBattleCry);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(offers, c => Assert.True(c.Class == CardClass.MAGE || c.Class == CardClass.NEUTRAL, c.Id));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 1), picked.Cost);
		}
	}
}
