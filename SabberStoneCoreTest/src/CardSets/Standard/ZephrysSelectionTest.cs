// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ZephrysSelectionTest
	{
		private static Game Position(int remainingAfterWish = 8)
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Clear(g.Player1.DeckZone);
			g.Player1.UsedMana = 8 - remainingAfterWish;
			return g;
		}

		private static string[] Wish(Game g)
		{
			CardPlayTestHelper.PlayFromHand(g, "ULD_003");
			return CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray();
		}

		private static void Pick(Game g, string id)
		{
			CardPlayTestHelper.Pick(g, Array.FindIndex(CardPlayTestHelper.ChoiceCards(g), c => c.Id == id));
		}

		[Fact]
		public void SamePublicPositionProducesSameOrderedOffersAcrossSeeds()
		{
			Game g = Position(), other = g.Clone(resetRandomSeed: false);
			g.SetRandomSeed(1); other.SetRandomSeed(2);
			Assert.Equal(Wish(g), Wish(other));
		}

		[Fact]
		public void WishDoesNotConsumeRandomOrReportRandomEvent()
		{
			Game g = Position();
			int expected = g.Clone(resetRandomSeed: false).Random.Next();
			bool random = false;
			g.RandomHappenedEvent += (_, value) => random |= value;
			Wish(g);
			Assert.False(random);
			Assert.Equal(expected, g.Random.Next());
		}

		[Fact]
		public void EarlyEmptyBoardOffersGrowthAndDevelopmentFromSameFormerCategory()
		{
			Game g = Position(0); g.Player1.BaseMana = 2; g.Player1.UsedMana = 0;
			Assert.Equal(new[] { "CS2_013", "EX1_189", "NEW1_031" }, Wish(g).OrderBy(x => x, StringComparer.Ordinal).ToArray());
		}

		[Fact]
		public void SavageRoarCompletesLethalWithReadyBoard()
		{
			Game g = Position(3); g.Player2.Hero.Damage = 16;
			Minion a = CardPlayTestHelper.Board(g.Player1, "CS2_182"), b = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Assert.Contains("CS2_011", Wish(g)); Pick(g, "CS2_011");
			CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			Assert.Equal(6, a.AttackDamage); Assert.Equal(6, b.AttackDamage);
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(g, a, g.Player2.Hero); CardPlayTestHelper.Attack(g, b, g.Player2.Hero); CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState); Assert.Equal(0, g.Player1.RemainingMana);
		}

		[Fact]
		public void BloodlustCompletesLethalThatRoarCannot()
		{
			Game g = Position(5); g.Player2.Hero.Damage = 15;
			Minion[] board = Enumerable.Range(0, 3).Select(_ => CardPlayTestHelper.Board(g.Player1, "CS2_120")).ToArray();
			Assert.Contains("CS2_046", Wish(g)); Pick(g, "CS2_046"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			foreach (Minion m in board) { Assert.Equal(5, m.AttackDamage); CardPlayTestHelper.Attack(g, m, g.Player2.Hero); }
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void WindfuryOnReadyMinionProvidesTwoAttacks()
		{
			Game g = Position(2); g.Player2.Hero.Damage = 18;
			Minion ogre = CardPlayTestHelper.Board(g.Player1, "CS2_200");
			Assert.Contains("CS2_039", Wish(g)); Pick(g, "CS2_039"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone), ogre);
			CardPlayTestHelper.Attack(g, ogre, g.Player2.Hero); CardPlayTestHelper.Attack(g, ogre, g.Player2.Hero);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void SilenceRemovesTauntForBoardLethalWithNoMana()
		{
			Game g = Position(0); g.Player2.Hero.Damage = 26;
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182"), taunt = CardPlayTestHelper.Board(g.Player2, "CS2_179");
			Assert.Contains("EX1_332", Wish(g)); Pick(g, "EX1_332"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone), taunt);
			Assert.False(taunt.HasTaunt); CardPlayTestHelper.Attack(g, yeti, g.Player2.Hero);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void AreaDamageClearsSeveralTauntsForLethal()
		{
			Game g = Position(2); g.Player2.Hero.Damage = 26;
			Minion yeti = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			for (int i = 0; i < 3; i++) CardPlayTestHelper.Board(g.Player2, "CS2_065").Damage = 2;
			Assert.Contains("EX1_400", Wish(g)); Pick(g, "EX1_400"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			Assert.Empty(g.Player2.BoardZone); Assert.Equal(4, yeti.Health);
			CardPlayTestHelper.Attack(g, yeti, g.Player2.Hero); Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void FrozenBoardDoesNotCreateFalseRoarLethal()
		{
			Game g = Position(3); g.Player2.Hero.Damage = 16;
			CardPlayTestHelper.Board(g.Player1, "CS2_182").IsFrozen = true; CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Assert.NotEqual("CS2_011", Wish(g)[0]);
		}

		[Fact]
		public void LowHealthOffersUsableHealing()
		{
			Game g = Position(3); g.Player1.Hero.Damage = 29;
			CardPlayTestHelper.Board(g.Player2, "CS2_182"); CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Assert.Contains("CS2_007", Wish(g)); Pick(g, "CS2_007"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone), g.Player1.Hero);
			Assert.Equal(9, g.Player1.Hero.Health);
		}

		[Fact]
		public void EnemyWeaponOffersOozeAndRealWeaponRemoval()
		{
			Game g = Position(2);
			CardPlayTestHelper.EndTurn(g); CardPlayTestHelper.PlayFromHand(g, "EX1_411"); CardPlayTestHelper.EndTurn(g);
			g.Player1.UsedMana = 6;
			Assert.Contains("EX1_066", Wish(g)); Pick(g, "EX1_066"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			Assert.Null(g.Player2.Hero.Weapon);
		}

		[Fact]
		public void LargeEnemyBoardOffersSeveralRemovalAnswers()
		{
			Game g = Position(8);
			for (int i = 0; i < 4; i++) CardPlayTestHelper.Board(g.Player2, "CS2_200");
			string[] offers = Wish(g);
			Assert.Contains("EX1_197", offers); Assert.Contains("EX1_312", offers);
			Pick(g, "EX1_312"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			Assert.Empty(g.Player1.BoardZone); Assert.Empty(g.Player2.BoardZone);
		}

		[Theory]
		[InlineData("CS2_029", "EX1_561")]
		[InlineData("EX1_608", "CS2_231")]
		[InlineData("GAME_005", "CS2_200")]
		public void HiddenHandAndDeckIdentitiesDoNotChangeOffers(string first, string second)
		{
			Game a = Position(3), b = Position(3);
			CardPlayTestHelper.Hand(a, first); CardPlayTestHelper.Hand(b, second);
			CardPlayTestHelper.Deck(a.Player1, first); CardPlayTestHelper.Deck(b.Player1, second);
			CardPlayTestHelper.Hand(a, first, a.Player2); CardPlayTestHelper.Hand(b, second, b.Player2);
			CardPlayTestHelper.Deck(a.Player2, first); CardPlayTestHelper.Deck(b.Player2, second);
			Assert.Equal(Wish(a), Wish(b));
		}

		[Fact]
		public void HiddenSecretIdentityDoesNotChangeOffers()
		{
			Game a = Position(), b = Position();
			CardPlayTestHelper.PlayFromHand(a, "EX1_287"); CardPlayTestHelper.PlayFromHand(b, "EX1_289");
			a.Player1.UsedMana = b.Player1.UsedMana = 0;
			Assert.Equal(Wish(a), Wish(b));
		}

		[Fact]
		public void CloneWithPreservedRandomStateIsIsolatedAfterChoosing()
		{
			Game g = Position(); Wish(g);
			string before = g.Hash(); Game clone = g.Clone(resetRandomSeed: false);
			CardPlayTestHelper.Pick(clone, 0);
			Assert.Equal(before, g.Hash()); Assert.NotNull(g.Player1.Choice); Assert.Null(clone.Player1.Choice);
		}

		[Fact]
		public void RemovingDuplicateFromCurrentDeckEnablesNextWish()
		{
			Game g = Position(); CardPlayTestHelper.Deck(g.Player1, "CS2_120", "CS2_120");
			CardPlayTestHelper.PlayFromHand(g, "ULD_003"); Assert.Null(g.Player1.Choice);
			g.Player1.DeckZone.Remove(0);
			Assert.Equal(3, Wish(g).Distinct().Count());
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void ForecastDoesNotGenerateCardsFromReplacingHiddenHands(bool friendly)
		{
			Game g = Position(3);
			IPlayable zephrys = CardPlayTestHelper.Hand(g, "ULD_003");
			for (int i = 0; i < 8; i++) CardPlayTestHelper.Hand(g, "CS2_231");
			for (int i = 0; i < 9; i++) CardPlayTestHelper.Hand(g, "CS2_231", g.Player2);
			CardPlayTestHelper.Board(friendly ? g.Player1 : g.Player2, "BE_997");
			bool random = false; g.RandomHappenedEvent += (_, happened) => random |= happened;
			CardPlayTestHelper.Play(g, zephrys);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(g).Length);
			Assert.Equal(8, g.Player1.HandZone.Count); Assert.Equal(9, g.Player2.HandZone.Count);
			Assert.False(random);
		}

		[Fact]
		public void ForecastPreservesReferencesToHiddenEnchantmentCreator()
		{
			Game g = Position();
			Minion kirinTor = (Minion)CardPlayTestHelper.PlayFromHand(g, "EX1_612");
			CardPlayTestHelper.PlayFromHand(g, "EX1_049", kirinTor);
			Assert.Contains(kirinTor, g.Player1.HandZone);
			CardPlayTestHelper.Board(g.Player1, "CS2_182"); g.Player2.Hero.Damage = 22;
			g.Player1.UsedMana = 5;
			Assert.Equal(3, Wish(g).Length);
			Assert.Equal("EX1_612", kirinTor.Card.Id); Assert.Contains(kirinTor, g.Player1.HandZone);
		}

		[Fact]
		public void DemonClawsCombinesWithHeroicStrikeForLethal()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER); CardPlayTestHelper.Clear(g.Player1.DeckZone);
			CardPlayTestHelper.PlayFromHand(g, "CS2_106"); g.Player1.UsedMana = 5; g.Player2.Hero.Damage = 22;
			Assert.Contains("CS2_105", Wish(g)); Pick(g, "CS2_105"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			CardPlayTestHelper.UseHeroPower(g); Assert.Equal(8, g.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero); Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void GhoulChargeCombinesWithFireballForLethal()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT); CardPlayTestHelper.Clear(g.Player1.DeckZone);
			g.Player1.UsedMana = 2; g.Player2.Hero.Damage = 23;
			Assert.Equal("CS2_029", Wish(g)[0]); Pick(g, "CS2_029"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone), g.Player2.Hero);
			CardPlayTestHelper.UseHeroPower(g);
			Minion ghoul = Assert.Single(g.Player1.BoardZone, m => m.CanAttack);
			Assert.Equal(1, ghoul.AttackDamage); CardPlayTestHelper.Attack(g, ghoul, g.Player2.Hero);
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}

		[Fact]
		public void HiddenStartingListsStayPrivateAndOriginalListsArePreserved()
		{
			Game a = Position(3), b = Position(3);
			var starting = typeof(Controller).GetProperty("StartingHandWithCoin", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
			foreach (var item in new[] { (game: a, id: "CS2_029"), (game: b, id: "EX1_561") })
			{
				Controller c = item.game.Player1;
				for (int i = 0; i < c.DeckCards.Count; i++) c.DeckCards[i] = Cards.FromId(item.id);
				for (int i = 0; i < c.OpeningHand.Length; i++) c.OpeningHand[i] = (c.OpeningHand[i].Id, Cards.FromId(item.id));
				starting.SetValue(c, Enumerable.Repeat(Cards.FromId(item.id), ((Card[])starting.GetValue(c)).Length).ToArray());
			}
			Assert.Equal(Wish(a), Wish(b));
			Assert.All(a.Player1.DeckCards, card => Assert.Equal("CS2_029", card.Id));
			Assert.All(b.Player1.DeckCards, card => Assert.Equal("EX1_561", card.Id));
			Assert.All(a.Player1.OpeningHand, entry => Assert.Equal("CS2_029", entry.Card.Id));
			Assert.All(b.Player1.OpeningHand, entry => Assert.Equal("EX1_561", entry.Card.Id));
			Assert.All((Card[])starting.GetValue(a.Player1), card => Assert.Equal("CS2_029", card.Id));
			Assert.All((Card[])starting.GetValue(b.Player1), card => Assert.Equal("EX1_561", card.Id));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void SecretRemovalCountsSecretsRatherThanVisibleSidequests(bool secrets)
		{
			Game g = Position(3);
			string[] ids = secrets ? new[] { "EX1_287", "EX1_289", "EX1_294" } : new[] { "DRG_008", "DRG_051", "DRG_251" };
			foreach (string id in ids) g.Player2.SecretZone.Add((Spell)Entity.FromCard(g.Player2, Cards.FromId(id)));
			string[] offers = Wish(g);
			if (secrets)
			{
				Assert.Contains("EX1_544", offers); Pick(g, "EX1_544"); CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
				Assert.Empty(g.Player2.SecretZone);
			}
			else Assert.DoesNotContain("EX1_544", offers);
		}

		[Fact]
		public void AvengingWrathWithOnlyEnemyHeroIsGuaranteedLethal()
		{
			Game g = Position(6); g.Player2.Hero.Damage = 22;
			Assert.Contains("EX1_384", Wish(g)); Pick(g, "EX1_384");
			CardPlayTestHelper.Play(g, Assert.Single(g.Player1.HandZone));
			Assert.Equal(PlayState.LOST, g.Player2.PlayState);
		}
	}
}
