// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Counter of a played minion, cards copied from the opponent, cards acting from the hand and deck.
	/// Observed behavior in Power.log: a countered minion keeps its paid mana and play
	/// counters, gets CANT_PLAY and leaves the board for SETASIDE before its Battlecry; Warptooth comes from hand and deck
	/// once four friendly characters were damaged on the own turn; IMPFERNAL!'s Deathrattle fires when the card is
	/// discarded from the hand or destroyed in the deck. Every effect goes through Options() -> Game.Process.
	/// </summary>
	public class CounterCopiesTest
	{
		private static Game NewGame(CardClass p1 = CardClass.PRIEST, CardClass p2 = CardClass.MAGE) => FixtureGameBuilder.NewGame(p1, p2);

		private static void Refill(Game game) => game.CurrentPlayer.UsedMana = 0;

		/// <summary>Picks the option of the current choice that shows <paramref name="cardId"/>.</summary>
		private static IPlayable PickCard(Game game, string cardId)
		{
			Card[] cards = CardPlayTestHelper.ChoiceCards(game);
			int index = System.Array.FindIndex(cards, c => c.Id == cardId);
			Assert.True(index >= 0, $"{cardId} is not offered");
			return CardPlayTestHelper.Pick(game, index);
		}

		/// <summary>Mind Vision (CS2_003): a copy of a random card in the opponent's hand, by the existing implementation.</summary>
		private static IPlayable MindVision(Game game)
		{
			CardPlayTestHelper.PlayFromHand(game, "CS2_003");
			Refill(game);
			return game.CurrentPlayer.HandZone.Last();
		}

		// ================================================================ Counter

		[Fact]
		public void Objection_CountersTheNextEnemyMinion_ManaSpentNoBattlecryToSetaside()
		{
			Game game = NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "MAW_006");
			Assert.Single(game.Player1.SecretZone);
			CardPlayTestHelper.EndTurn(game);

			Controller op = game.Player2;
			int hand = op.HandZone.Count;
			IPlayable engineer = CardPlayTestHelper.Hand(game, "EX1_015", op);  // Novice Engineer, Battlecry: draw a card
			CardPlayTestHelper.Play(game, engineer);

			Assert.Empty(op.BoardZone);
			Assert.Same(op.SetasideZone, engineer.Zone);
			Assert.Equal(1, engineer[GameTag.CANT_PLAY]);
			Assert.Equal(hand, op.HandZone.Count);  // no draw
			Assert.Equal(engineer.Card.Cost, op.UsedMana);
			Assert.Equal(1, op.NumMinionsPlayedThisTurn);
			Assert.Empty(game.Player1.SecretZone);

			// Only the next minion.
			IPlayable second = CardPlayTestHelper.Hand(game, "CS2_182", op);
			CardPlayTestHelper.Play(game, second);
			Assert.Same(op.BoardZone, second.Zone);
		}

		[Theory]
		[InlineData("MAW_006")]
		[InlineData("TSC_032")]
		public void CounteredAuraMinion_LeavesNoAura_CloneHashMatches(string counter)  // Regression:, w4164
		{
			Game game = NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, counter));
			if (counter == "TSC_032")
				PickCard(game, "TSC_032t");
			CardPlayTestHelper.EndTurn(game);

			Minion murloc = CardPlayTestHelper.Board(game.Player2, "CS2_168");  // Murloc Raider 2/1
			IPlayable leader = CardPlayTestHelper.Hand(game, "CORE_EX1_507", game.Player2);  // Murloc Warleader: other Murlocs +2 Attack
			CardPlayTestHelper.Play(game, leader);

			Assert.Same(game.Player2.SetasideZone, leader.Zone);
			Assert.Equal(2, murloc.AttackDamage);
			Assert.Equal(game.Hash(), game.Clone().Hash());
		}

		[Fact]
		public void Counter_MinionTransformedAsItEntersTheBoard_LeavesTheBoard()
		{
			Game game = NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "MAW_006");
			CardPlayTestHelper.EndTurn(game);

			Controller op = game.Player2;
			int deck = game.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "LOOT_526");  // The Darkness: transformed into its Dormant form on the board

			Assert.Empty(op.BoardZone);
			Assert.Equal(deck, game.Player1.DeckZone.Count);  // no Candles: no Battlecry
			Assert.Equal(game.Hash(), game.Clone().Hash());
		}

		[Fact]
		public void TeronGorefiend_DoesNotDestroyADormantMinion()  // Regression:
		{
			Game game = NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion dormant = CardPlayTestHelper.Board(game.Player1, "RLK_604");  // Thori'belore. Deathrattle: go Dormant
			dormant.Damage = dormant.BaseHealth - 1;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_008"), dormant);  // Moonfire
			Assert.Same(game.Player1.BoardZone, dormant.Zone);
			Assert.True(dormant.Untouchable);
			Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "BT_126");

			Assert.Same(game.Player1.GraveyardZone, other.Zone);
			Assert.Same(game.Player1.BoardZone, dormant.Zone);
			Assert.False(dormant.ToBeDestroyed);
		}

		[Fact]
		public void Okani_MinionCounter_SkipsSpells_CountersNextMinionOnce()
		{
			Game game = NewGame(CardClass.MAGE, CardClass.PRIEST);
			IPlayable okani = CardPlayTestHelper.Hand(game, "TSC_032");
			CardPlayTestHelper.Play(game, okani);
			PickCard(game, "TSC_032t");
			Assert.Equal(1, okani[GameTag.COUNTER]);
			CardPlayTestHelper.EndTurn(game);

			Controller op = game.Player2;
			IPlayable coin = CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Equal(0, coin[GameTag.CANT_PLAY]);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182", op);
			CardPlayTestHelper.Play(game, yeti);
			Assert.Same(op.SetasideZone, yeti.Zone);
			Assert.Equal(0, okani[GameTag.COUNTER]);

			IPlayable next = CardPlayTestHelper.Hand(game, "CS2_182", op);
			Refill(game);
			CardPlayTestHelper.Play(game, next);
			Assert.Same(op.BoardZone, next.Zone);
		}

		[Fact]
		public void Okani_SpellCounter_CountersTheNextSpell_NotWhenOkaniDied()
		{
			Game game = NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TSC_032"));
			PickCard(game, "TSC_032t2");
			CardPlayTestHelper.EndTurn(game);

			Controller op = game.Player2;
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");  // a minion is not countered
			Assert.Single(op.BoardZone);
			int health = game.Player1.Hero.Health;
			IPlayable spell = CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Contains(spell, op.SetasideZone);
			Assert.DoesNotContain(spell, op.GraveyardZone);
			Assert.Equal(health, game.Player1.Hero.Health);

			// A second Okani dies before the spell: nothing is countered.
			CardPlayTestHelper.EndTurn(game);
			Minion okani = (Minion)CardPlayTestHelper.Hand(game, "TSC_032");
			CardPlayTestHelper.Play(game, okani);
			PickCard(game, "TSC_032t2");
			CardPlayTestHelper.EndTurn(game);
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", okani);
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(health - 6, game.Player1.Hero.Health);
		}

		[Fact]
		public void TightLippedWitness_SecretsDoNotTrigger_WhileOnTheBoard()
		{
			Game game = NewGame(CardClass.MAGE, CardClass.MAGE);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");  // Counterspell for player 2
			CardPlayTestHelper.EndTurn(game);

			Minion witness = (Minion)CardPlayTestHelper.PlayFromHand(game, "MAW_032");
			int health = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(health - 6, game.Player2.Hero.Health);
			Assert.Single(game.Player2.SecretZone);

			// Without the Witness the secret works again.
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", witness);
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			Assert.Equal(health - 6, game.Player2.Hero.Health);
			Assert.Empty(game.Player2.SecretZone);
		}

		// ================================================================ copies from the opponent

		[Fact]
		public void MysteriousVisitor_ReducesOnlyCardsCopiedFromTheOpponent()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable copy = MindVision(game);
			Assert.Equal("CS2_182", copy.Card.Id);
			IPlayable own = CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "REV_246");
			Assert.Equal(copy.Card.Cost - 3, copy.Cost);
			Assert.Equal(own.Card.Cost, own.Cost);
		}

		[Fact]
		public void CopyMark_SurvivesClone()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable copy = MindVision(game);

			Game clone = game.Clone();
			CardPlayTestHelper.PlayFromHand(clone, "REV_246");
			Assert.Equal(copy.Card.Cost - 3, clone.IdEntityDic[copy.Id].Cost);
		}

		[Fact]
		public void HarvesterOfEnvy_StealsTheOriginal_FromHandOrDeck()
		{
			Game game = NewGame();
			CardPlayTestHelper.Board(game.Player1, "REV_011");
			IPlayable original = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			IPlayable copy = MindVision(game);
			CardPlayTestHelper.Play(game, copy);
			Assert.Same(game.Player1.HandZone, original.Zone);
			Assert.Same(game.Player1, original.Controller);
			Assert.Empty(game.Player2.HandZone);

			// From the deck: Psychic Conjurer's copy, the original leaves the opponent's deck.
			IPlayable deckOriginal = CardPlayTestHelper.Deck(game.Player2, "CS2_189")[0];
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_193");
			IPlayable deckCopy = game.Player1.HandZone.Last();
			Assert.Equal("CS2_189", deckCopy.Card.Id);
			Refill(game);
			CardPlayTestHelper.Play(game, deckCopy, game.Player2.Hero);
			Assert.Same(game.Player1.HandZone, deckOriginal.Zone);
			Assert.Empty(game.Player2.DeckZone);
		}

		[Fact]
		public void PsychicConjurer_CopiesADeckCard_OriginalStays()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_193");
			Assert.Equal("CS2_182", game.Player1.HandZone.Last().Card.Id);
			Assert.Single(game.Player2.DeckZone);
		}

		[Fact]
		public void IdentityTheft_DiscoversFromOpponentsHandThenDeck_CopiesMarked()
		{
			Game game = NewGame();
			foreach (string id in new[] { "CS2_182", "CS2_189", "CS2_168" })
				CardPlayTestHelper.Hand(game, id, game.Player2);
			CardPlayTestHelper.Deck(game.Player2, "CS2_118", "CS2_119", "CS2_201");

			CardPlayTestHelper.PlayFromHand(game, "REV_253");
			Assert.Subset(new HashSet<string> { "CS2_182", "CS2_189", "CS2_168" },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToHashSet());
			IPlayable fromHand = CardPlayTestHelper.Pick(game);
			Assert.Subset(new HashSet<string> { "CS2_118", "CS2_119", "CS2_201" },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToHashSet());
			IPlayable fromDeck = CardPlayTestHelper.Pick(game);
			Assert.Same(game.Player1.HandZone, fromHand.Zone);
			Assert.Same(game.Player1.HandZone, fromDeck.Zone);
			Assert.Equal(3, game.Player2.HandZone.Count);
			Assert.Equal(3, game.Player2.DeckZone.Count);

			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "REV_246");
			Assert.Equal(System.Math.Max(0, fromHand.Card.Cost - 3), fromHand.Cost);
			Assert.Equal(System.Math.Max(0, fromDeck.Card.Cost - 3), fromDeck.Cost);
		}

		[Fact]
		public void IntertwinedFate_OwnDeckThenOpponentsDeck_OnlyTheOpponentsCopyIsMarked()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.Deck(game.Player2, "CS2_201", "CS2_201", "CS2_201");

			CardPlayTestHelper.PlayFromHand(game, "TIME_432");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal("CS2_182", c.Id));
			IPlayable own = CardPlayTestHelper.Pick(game);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal("CS2_201", c.Id));
			IPlayable theirs = CardPlayTestHelper.Pick(game);
			Assert.Equal(3, game.Player1.DeckZone.Count);

			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "REV_246");
			Assert.Equal(own.Card.Cost, own.Cost);
			Assert.Equal(theirs.Card.Cost - 3, theirs.Cost);
		}

		[Fact]
		public void DejaVu_DiscoversACopyFromTheOpponentsHand()
		{
			Game game = NewGame(CardClass.ROGUE, CardClass.MAGE);
			foreach (string id in new[] { "CS2_182", "CS2_189", "CS2_168" })
				CardPlayTestHelper.Hand(game, id, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TIME_039");
			Assert.Equal(new[] { "CS2_168", "CS2_182", "CS2_189" },
				CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(id => id).ToArray());
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Same(game.Player1.HandZone, picked.Zone);
			Assert.Equal(3, game.Player2.HandZone.Count);
		}

		[Fact]
		public void Plagiarizarrr_CopiesTheTopCardOfTheOpponentsDeck()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player2, "CS2_168", "CS2_182");  // the last one is on top
			CardPlayTestHelper.PlayFromHand(game, "JAM_023");
			Assert.Equal("CS2_182", game.Player1.HandZone.Last().Card.Id);
			Assert.Equal(2, game.Player2.DeckZone.Count);
		}

		[Fact]
		public void TrickySatyr_CopiesTheLowestCostCardInTheOpponentsHand()
		{
			Game game = NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			foreach (string id in new[] { "CS2_182", "CS2_189", "CS2_029" })
				CardPlayTestHelper.Hand(game, id, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "EDR_521");
			Assert.Equal("CS2_189", game.Player1.HandZone.Last().Card.Id);
		}

		[Fact]
		public void MindEater_Deathrattle_CopiesACardInTheOpponentsDeck()
		{
			Game game = NewGame(CardClass.PRIEST, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			Minion eater = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_845");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", eater);  // Fireball: dies
			Assert.Equal("CS2_182", game.Player1.HandZone.Last().Card.Id);
			Assert.Single(game.Player2.DeckZone);
		}

		[Fact]
		public void MindSweeper_DealsTwoToEnemyMinions_OnlyIfACopyWasPlayedWhileHeld()
		{
			Game game = NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable sweeper = CardPlayTestHelper.Hand(game, "JAIL_432");
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", game.Player2.Hero);  // a card of our own
			Refill(game);
			IPlayable idle = CardPlayTestHelper.Hand(game, "JAIL_432");
			CardPlayTestHelper.Play(game, idle);
			Assert.Equal(enemy.BaseHealth, enemy.Health);

			CardPlayTestHelper.Hand(game, "CS2_189", game.Player2);
			IPlayable copy = MindVision(game);
			CardPlayTestHelper.Play(game, copy, game.Player2.Hero);
			Refill(game);
			CardPlayTestHelper.Play(game, sweeper);
			Assert.Equal(enemy.BaseHealth - 2, enemy.Health);
		}

		[Fact]
		public void TheftAccusation_DestroysTheAccused_AfterACopiedCardIsPlayed()
		{
			Game game = NewGame();
			Minion accused = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "MAW_023", accused);
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", game.Player2.Hero);  // not a copy
			Assert.False(accused.IsDead);
			Assert.Same(game.Player2.BoardZone, accused.Zone);

			CardPlayTestHelper.Hand(game, "CS2_189", game.Player2);
			IPlayable copy = MindVision(game);
			CardPlayTestHelper.Play(game, copy, game.Player2.Hero);
			Assert.Same(game.Player2.GraveyardZone, accused.Zone);
		}

		// ================================================================ from hand and deck

		[Fact]
		public void Warptooth_FourFriendlyCharactersDamagedOnOwnTurn_SummonsFromHandAndDeck()
		{
			Game game = NewGame(CardClass.WARLOCK, CardClass.MAGE);
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");  // Chillwind Yeti 4/5
			IPlayable inHand = CardPlayTestHelper.Hand(game, "JAIL_421");
			IPlayable inDeck = CardPlayTestHelper.Deck(game.Player1, "CS2_168", "JAIL_421")[1];

			CardPlayTestHelper.PlayFromHand(game, "CS2_062");  // Hellfire: 3 to every character
			Assert.Same(game.Player1.BoardZone, inHand.Zone);
			Assert.Same(game.Player1.BoardZone, inDeck.Zone);
			Assert.True(((Minion)inHand).CanAttack);  // Charge
		}

		[Fact]
		public void Warptooth_NotOnOpponentsTurn_NotForThreeCharacters()
		{
			Game game = NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable inHand = CardPlayTestHelper.Hand(game, "JAIL_421");
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");  // hero + 2 minions = 3
			Assert.Same(game.Player1.HandZone, inHand.Zone);

			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");  // 4 friendly characters of player 1, on player 2's turn
			Assert.Same(game.Player1.HandZone, inHand.Zone);
		}

		[Fact]
		public void Impfernal_DiscardedFromHand_DealsThreeToAllCharacters()
		{
			Game game = NewGame(CardClass.WARLOCK, CardClass.MAGE);
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Hand(game, "JAIL_398");
			int h1 = game.Player1.Hero.Health, h2 = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "EX1_308", game.Player2.Hero);  // Soulfire: 4 damage, discard a random card
			Assert.Equal(h2 - 4 - 3, game.Player2.Hero.Health);
			Assert.Equal(h1 - 3, game.Player1.Hero.Health);
			Assert.Equal(own.BaseHealth - 3, own.Health);
			Assert.Equal(enemy.BaseHealth - 3, enemy.Health);
		}

		[Fact]
		public void Impfernal_DestroyedInDeck_Triggers_PlayedOneSparesItself()
		{
			Game game = NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "JAIL_398", "CS2_168", "CS2_168");  // bottom three
			int h2 = game.Player2.Hero.Health;
			CardPlayTestHelper.PlayFromHand(game, "WW_092");  // Fracking: draw one of the bottom three, destroy the others
			PickCard(game, "CS2_168");
			Assert.Equal(h2 - 3, game.Player2.Hero.Health);

			// From the board: the ordinary Deathrattle, not on itself.
			Refill(game);
			Minion imp = (Minion)CardPlayTestHelper.PlayFromHand(game, "JAIL_398");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Refill(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", imp);  // Fireball: 6
			Assert.Same(game.Player1.GraveyardZone, imp.Zone);
			Assert.Equal(enemy.BaseHealth - 3, enemy.Health);
			Assert.Equal(h2 - 6, game.Player2.Hero.Health);
		}

		// ================================================================ Shudderwock + Brilliant Macaw (Regression: )

		[Fact]
		public void Macaw_RepeatsShudderwock_TheRepeatedMacawDoesNotStartANestedShudderwock()
		{
			Game game = NewGame(CardClass.SHAMAN, CardClass.MAGE);
			Controller me = game.Player1;
			CardPlayTestHelper.Deck(me, "CS2_168", "CS2_168", "CS2_168", "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "EX1_015");  // Novice Engineer, Battlecry: draw a card
			Refill(game);
			int hand = me.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "GIL_820");  // Shudderwock repeats the Engineer
			Assert.Equal(hand + 1, me.HandZone.Count);  // PlayFromHand puts the card in the hand first

			// Macaw repeats Shudderwock: the Engineer once more; the repeated Macaw finds Shudderwock again and stops.
			Refill(game);
			hand = me.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "DED_509");
			Assert.Equal(hand + 1, me.HandZone.Count);  // PlayFromHand puts the card in the hand first
			Assert.Equal(3, me.BoardZone.Count);
			Assert.Equal(0, me[(GameTag)90146]);
		}
	}
}
