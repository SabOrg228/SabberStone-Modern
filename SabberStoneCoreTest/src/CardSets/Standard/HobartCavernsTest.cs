// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class HobartCavernsTest
	{
		[Theory]
		[InlineData("CFM_643")]
		[InlineData("WON_117")]
		public void Hobart_WithAWeaponGivesMinionsInHandAndDeckTwoTwoOnly(string cardId)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			var handMinion = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			var handWeapon = (Weapon)CardPlayTestHelper.Hand(game, "CS2_106");
			IPlayable handSpell = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_106", "CS2_024").ToArray();
			var deckMinion = (Minion)deck.Single(card => card.Card.Id == "CS2_182");
			var deckWeapon = (Weapon)deck.Single(card => card.Card.Id == "CS2_106");
			IPlayable deckSpell = deck.Single(card => card.Card.Id == "CS2_024");

			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			int equippedWeaponAttack = game.Player1.Hero.Weapon.AttackDamage;
			CardPlayTestHelper.PlayFromHand(game, cardId);

			Assert.Equal(handMinion.Card.ATK + 2, handMinion.AttackDamage);
			Assert.Equal(handMinion.Card.Health + 2, handMinion.Health);
			Assert.Equal(deckMinion.Card.ATK + 2, deckMinion.AttackDamage);
			Assert.Equal(deckMinion.Card.Health + 2, deckMinion.Health);
			Assert.Equal(handWeapon.Card.ATK, handWeapon.AttackDamage);
			Assert.Equal(deckWeapon.Card.ATK, deckWeapon.AttackDamage);
			Assert.Equal(equippedWeaponAttack, game.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(handSpell.Card.Cost, handSpell.Cost);
			Assert.Equal(deckSpell.Card.Cost, deckSpell.Cost);
		}

		[Theory]
		[InlineData("CFM_643")]
		[InlineData("WON_117")]
		public void Hobart_WithoutAWeaponDoesNotBuffMinionsWeaponsOrSpells(string cardId)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			var handMinion = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");
			var handWeapon = (Weapon)CardPlayTestHelper.Hand(game, "CS2_106");
			IPlayable handSpell = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable[] deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_106", "CS2_024").ToArray();
			var deckMinion = (Minion)deck.Single(card => card.Card.Id == "CS2_182");
			var deckWeapon = (Weapon)deck.Single(card => card.Card.Id == "CS2_106");
			IPlayable deckSpell = deck.Single(card => card.Card.Id == "CS2_024");

			CardPlayTestHelper.PlayFromHand(game, cardId);

			Assert.Equal(handMinion.Card.ATK, handMinion.AttackDamage);
			Assert.Equal(handMinion.Card.Health, handMinion.Health);
			Assert.Equal(deckMinion.Card.ATK, deckMinion.AttackDamage);
			Assert.Equal(deckMinion.Card.Health, deckMinion.Health);
			Assert.Equal(handWeapon.Card.ATK, handWeapon.AttackDamage);
			Assert.Equal(deckWeapon.Card.ATK, deckWeapon.AttackDamage);
			Assert.Equal(handSpell.Card.Cost, handSpell.Cost);
			Assert.Equal(deckSpell.Card.Cost, deckSpell.Cost);
		}

		[Theory]
		[InlineData("AT_036", "AT_036t")]
		[InlineData("WON_076", "WON_076t")]
		public void Anubarak_DeathrattleCyclesThroughItsOwnNerubianAndPrinting(string cardId, string tokenId)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, cardId);
			Minion anubarak = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(cardId, anubarak.Card.Id);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_076", anubarak);
			Minion nerubian = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(tokenId, nerubian.Card.Id);
			Assert.True(nerubian.HasDeathrattle);
			Assert.DoesNotContain(game.Player1.HandZone, card => card.Card.Id == cardId);

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_076", nerubian);
			Minion summonedAnubarak = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(cardId, summonedAnubarak.Card.Id);
			Assert.Equal(8, summonedAnubarak.AttackDamage);
			Assert.Equal(4, summonedAnubarak.Health);

			CardPlayTestHelper.PlayFromHand(game, "CS2_076", summonedAnubarak);
			Assert.Equal(tokenId, Assert.Single(game.Player1.BoardZone).Card.Id);
		}

		[Theory]
		[InlineData("OG_121")]
		[InlineData("WON_105")]
		public void Chogall_ReturnsDifferentDiscardedCardsAndTheySpendHealthInsteadOfMana(string cardId)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.WARLOCK);
			IPlayable discardedMinion = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "EX1_308", game.Player2.Hero);
			IPlayable discardedSpell = CardPlayTestHelper.Hand(game, "CS2_024");
			CardPlayTestHelper.PlayFromHand(game, "EX1_308", game.Player2.Hero);
			Assert.Equal(2, game.Player1.DiscardedEntities.Count);
			Assert.Contains(discardedMinion, game.Player1.GraveyardZone);
			Assert.Contains(discardedSpell, game.Player1.GraveyardZone);

			CardPlayTestHelper.PlayFromHand(game, cardId);
			IPlayable yeti = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
			IPlayable frostbolt = Assert.Single(game.Player1.HandZone, card => card.Card.Id == "CS2_024");
			Assert.NotSame(discardedMinion, yeti);
			Assert.NotSame(discardedSpell, frostbolt);
			Assert.Contains(discardedMinion, game.Player1.GraveyardZone);
			Assert.Contains(discardedSpell, game.Player1.GraveyardZone);
			Assert.True(yeti.CostsHealth);
			Assert.True(frostbolt.CostsHealth);

			int manaAfterChogall = game.Player1.RemainingMana;
			int healthBeforePlay = game.Player1.Hero.Health;
			CardPlayTestHelper.Play(game, yeti);
			Assert.Equal(healthBeforePlay - 4, game.Player1.Hero.Health);
			Assert.Equal(manaAfterChogall, game.Player1.RemainingMana);

			healthBeforePlay = game.Player1.Hero.Health;
			int opponentHealthBeforePlay = game.Player2.Hero.Health;
			CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);
			Assert.Equal(healthBeforePlay - 2, game.Player1.Hero.Health);
			Assert.Equal(manaAfterChogall, game.Player1.RemainingMana);
			Assert.Equal(opponentHealthBeforePlay - 3, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("OG_121")]
		[InlineData("WON_105")]
		public void Chogall_ReturnsEachRepeatedDiscardAndMarksEveryCopy(string cardId)
		{
			var game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.WARLOCK);
			IPlayable firstDiscardedCopy = CardPlayTestHelper.Hand(game, "CS2_182");
			IPlayable secondDiscardedCopy = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "EX1_308", game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "EX1_308", game.Player2.Hero);
			Assert.Equal(2, game.Player1.DiscardedEntities.Count);
			Assert.Contains(firstDiscardedCopy, game.Player1.GraveyardZone);
			Assert.Contains(secondDiscardedCopy, game.Player1.GraveyardZone);

			CardPlayTestHelper.PlayFromHand(game, cardId);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Assert.Contains(firstDiscardedCopy, game.Player1.GraveyardZone);
			Assert.Contains(secondDiscardedCopy, game.Player1.GraveyardZone);
			Assert.All(game.Player1.HandZone.Where(card => card.Card.Id == "CS2_182").ToArray(), card =>
			{
				Assert.True(card.CostsHealth);
				int healthBeforePlay = game.Player1.Hero.Health;
				int manaBeforePlay = game.Player1.RemainingMana;
				CardPlayTestHelper.Play(game, card);
				Assert.Equal(healthBeforePlay - 4, game.Player1.Hero.Health);
				Assert.Equal(manaBeforePlay, game.Player1.RemainingMana);
			});
		}
	}
}
