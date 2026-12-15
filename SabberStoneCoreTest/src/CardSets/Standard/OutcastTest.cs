// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// closure of the Outcast quarantine . Every effect is driven through
	/// Controller.Options() -> Game.Process(); the Outcast bonus comes from the real hand position
	/// (sole card or an edge of the hand), never from a flag set by the test.
	/// </summary>
	public sealed class OutcastTest
	{
		private const string Wisp = "CS2_231";
		private const string SpectralSight = "BT_491";     // 2 mana spell, Outcast: draw another
		private const string SigilRunner = "BT_480";       // 1/1 minion, Outcast: draw a card

		private static Game NewGame(CardClass p1 = CardClass.DEMONHUNTER, CardClass p2 = CardClass.MAGE) => CardPlayTestHelper.NewGame(p1, p2);

		/// <summary>Puts the card between two Wisps so it is not on an edge of the hand: no Outcast bonus.</summary>
		private static IPlayable Middle(Game game, string id)
		{
			CardPlayTestHelper.Hand(game, Wisp);
			IPlayable card = CardPlayTestHelper.Hand(game, id);
			CardPlayTestHelper.Hand(game, Wisp);
			return card;
		}

		private static bool IsOutcastCard(IPlayable p) => p.Card[GameTag.OUTCAST] > 0;

		private static Card[] OutcastPool(Game game) =>
			Cards.FormatTypeCards(game.FormatType).Where(c => c.Collectible && c[GameTag.OUTCAST] > 0).ToArray();

		// ---------------------------------------------------------------- DMF_217 Line Hopper

		[Fact]
		public void DMF_217_Line_Hopper_Discounts_Only_Outcast_Cards_In_Hand()
		{
			Game game = NewGame();
			IPlayable sight = CardPlayTestHelper.Hand(game, SpectralSight);
			IPlayable wisp = CardPlayTestHelper.Hand(game, Wisp);
			Assert.Equal(2, sight.Cost);
			CardPlayTestHelper.PlayFromHand(game, "DMF_217");
			Assert.Equal(1, sight.Cost);
			Assert.Equal(wisp.Card.Cost, wisp.Cost);

			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, sight);
			Assert.Equal(mana - 1, game.Player1.RemainingMana);
		}

		[Fact]
		public void DMF_217_Line_Hopper_Discount_Ends_When_It_Dies()
		{
			Game game = NewGame();
			IPlayable sight = CardPlayTestHelper.Hand(game, SpectralSight);
			var hopper = (Minion)CardPlayTestHelper.PlayFromHand(game, "DMF_217");
			Assert.Equal(1, sight.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", hopper); // Fireball
			Assert.DoesNotContain(hopper, game.Player1.BoardZone);
			Assert.Equal(2, sight.Cost);
		}

		// ---------------------------------------------------------------- DMF_222 Redeemed Pariah

		[Fact]
		public void DMF_222_Redeemed_Pariah_Grows_After_Any_Card_With_Outcast_Is_Played()
		{
			Game game = NewGame();
			Minion pariah = CardPlayTestHelper.Board(game.Player1, "DMF_222");
			Assert.Equal((2, 3), (pariah.AttackDamage, pariah.Health));

			// Not an Outcast card: no growth.
			CardPlayTestHelper.PlayFromHand(game, Wisp);
			Assert.Equal((2, 3), (pariah.AttackDamage, pariah.Health));

			// An Outcast card from the middle of the hand (no Outcast bonus) still has the keyword.
			IPlayable sight = Middle(game, SpectralSight);
			Assert.False(sight.Zone == null);
			CardPlayTestHelper.Play(game, sight);
			Assert.Equal((3, 4), (pariah.AttackDamage, pariah.Health));

			// An Outcast minion.
			CardPlayTestHelper.PlayFromHand(game, SigilRunner);
			Assert.Equal((4, 5), (pariah.AttackDamage, pariah.Health));
		}

		// ---------------------------------------------------------------- CS3_019 Kor'vas Bloodthorn

		[Fact]
		public void CS3_019_Korvas_Returns_To_Hand_After_An_Outcast_Card_Only()
		{
			Game game = NewGame();
			Minion korvas = CardPlayTestHelper.Board(game.Player1, "CS3_019");
			Assert.True(korvas.HasCharge);
			Assert.True(korvas.HasLifeSteal);

			CardPlayTestHelper.PlayFromHand(game, Wisp);
			Assert.Contains(korvas, game.Player1.BoardZone);

			CardPlayTestHelper.PlayFromHand(game, SpectralSight);
			Assert.DoesNotContain(korvas, game.Player1.BoardZone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS3_019"));
		}

		// ---------------------------------------------------------------- RLK_210 Wretched Exile

		[Fact]
		public void RLK_210_Wretched_Exile_Adds_A_Random_Outcast_Card_After_An_Outcast_Card()
		{
			Game game = NewGame();
			CardPlayTestHelper.Board(game.Player1, "RLK_210");

			CardPlayTestHelper.PlayFromHand(game, Wisp);
			Assert.Empty(game.Player1.HandZone);

			// Middle of the hand: Sigil Runner draws nothing, so the only new card is the Exile's gift.
			IPlayable runner = Middle(game, SigilRunner);
			CardPlayTestHelper.Play(game, runner);
			Assert.Equal(3, game.Player1.HandZone.Count);
			IPlayable gift = game.Player1.HandZone.Single(IsOutcastCard);
			Assert.True(gift.Card.Collectible);
		}

		[Fact]
		public void RLK_210_Random_Outcast_Pool_Is_The_Whole_Format_Pool()
		{
			var seen = new HashSet<string>();
			Card[] expected = null;
			for (int seed = 1; seed <= 600; seed++)
			{
				var game = new Game(new GameConfig
				{
					RandomSeed = seed,
					StartPlayer = 1,
					Player1HeroClass = CardClass.DEMONHUNTER,
					Player2HeroClass = CardClass.MAGE,
					FillDecks = false,
					Shuffle = false
				});
				game.StartGame();
				game.Player1.BaseMana = 10;
				expected = expected ?? OutcastPool(game);
				while (game.Player1.HandZone.Count > 0)
					game.Player1.HandZone.Remove(0);
				CardPlayTestHelper.Board(game.Player1, "RLK_210");
				IPlayable runner = Middle(game, SigilRunner);
				CardPlayTestHelper.Play(game, runner);
				foreach (IPlayable p in game.Player1.HandZone.Where(IsOutcastCard))
					seen.Add(p.Card.Id);
			}
			Assert.Equal(expected.Select(c => c.Id).OrderBy(x => x), seen.OrderBy(x => x));
		}

		// ---------------------------------------------------------------- RLK_213 Vengeful Walloper

		[Fact]
		public void RLK_213_Vengeful_Walloper_Costs_One_Less_For_Each_Outcast_Card_Played_This_Game()
		{
			Game game = NewGame();
			IPlayable walloper = CardPlayTestHelper.Hand(game, "RLK_213");
			Assert.Equal(7, walloper.Cost);

			// A card without Outcast does not count.
			CardPlayTestHelper.PlayFromHand(game, Wisp);
			Assert.Equal(7, walloper.Cost);

			CardPlayTestHelper.PlayFromHand(game, SpectralSight);
			Assert.Equal(6, walloper.Cost);
			CardPlayTestHelper.PlayFromHand(game, SigilRunner);
			Assert.Equal(5, walloper.Cost);

			// Outcast cards played before it was drawn count too.
			IPlayable late = CardPlayTestHelper.Hand(game, "RLK_213");
			Assert.Equal(5, late.Cost);

			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, walloper);
			Assert.Equal(mana - 5, game.Player1.RemainingMana);
		}

		// ---------------------------------------------------------------- NX2_025 Calamity's Grasp

		[Fact]
		public void NX2_025_Calamitys_Grasp_Deathrattle_Adds_A_Random_Outcast_Card()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "NX2_025");
			Assert.Equal("NX2_025", game.Player1.Hero.Weapon?.Card.Id);
			Assert.Empty(game.Player1.HandZone);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_066"); // Acidic Swamp Ooze: destroy the enemy weapon
			Assert.Null(game.Player1.Hero.Weapon);

			IPlayable gift = Assert.Single(game.Player1.HandZone);
			Assert.True(IsOutcastCard(gift));
			Assert.True(gift.Card.Collectible);
		}

		// ---------------------------------------------------------------- RLK_215 Felerin

		[Fact]
		public void RLK_215_Felerin_Adds_Outcast_Cards_To_Both_Ends_Of_The_Hand_For_Two_Less()
		{
			Game game = NewGame();
			CardPlayTestHelper.Hand(game, Wisp);
			CardPlayTestHelper.Hand(game, Wisp);
			IPlayable felerin = CardPlayTestHelper.Hand(game, "RLK_215");
			CardPlayTestHelper.Hand(game, Wisp);
			CardPlayTestHelper.Play(game, felerin);

			var hand = game.Player1.HandZone.ToList();
			Assert.Equal(5, hand.Count);
			Assert.True(IsOutcastCard(hand[0]));
			Assert.True(IsOutcastCard(hand[4]));
			Assert.All(hand.Skip(1).Take(3), p => Assert.Equal(Wisp, p.Card.Id));
			Assert.Equal(Math.Max(0, hand[0].Card.Cost - 2), hand[0].Cost);
			Assert.Equal(Math.Max(0, hand[4].Card.Cost - 2), hand[4].Cost);
		}

		[Fact]
		public void RLK_215_Felerin_With_One_Free_Slot_Does_Not_Overfill_The_Hand()
		{
			Game game = NewGame();
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, Wisp);
			IPlayable felerin = CardPlayTestHelper.Hand(game, "RLK_215");
			CardPlayTestHelper.Play(game, felerin);
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.True(IsOutcastCard(game.Player1.HandZone[0]));
		}

		// ---------------------------------------------------------------- YOP_001 / CORE_YOP_001 Illidari Studies

		[Theory]
		[InlineData("YOP_001")]
		[InlineData("CORE_YOP_001")]
		public void Illidari_Studies_Discovers_An_Outcast_Card_And_The_Next_One_Costs_One_Less(string id)
		{
			Game game = NewGame();
			IPlayable sight = CardPlayTestHelper.Hand(game, SpectralSight);
			IPlayable studies = CardPlayTestHelper.Hand(game, id);
			Assert.Equal(2, sight.Cost);
			CardPlayTestHelper.Play(game, studies);

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, c => Assert.True(c[GameTag.OUTCAST] > 0 && c.Collectible));
			Assert.All(offers, c => Assert.True(c.Class == CardClass.DEMONHUNTER || c.Class == CardClass.NEUTRAL || c.Class == CardClass.INVALID));
			IPlayable picked = CardPlayTestHelper.Pick(game, 0);
			Assert.Contains(picked.Card.Id, game.Player1.HandZone.Select(p => p.Card.Id));

			// "Your next one": both Outcast cards in hand are one cheaper until one of them is played.
			IPlayable discovered = game.Player1.HandZone.First(p => p.Card.Id == picked.Card.Id);
			Assert.Equal(1, sight.Cost);
			Assert.Equal(Math.Max(0, discovered.Card.Cost - 1), discovered.Cost);

			CardPlayTestHelper.Play(game, sight);
			Assert.Equal(discovered.Card.Cost, discovered.Cost);
		}

		[Fact]
		public void Illidari_Studies_Offers_Come_From_The_Whole_Outcast_Pool()
		{
			var seen = new HashSet<string>();
			Card[] expected = null;
			for (int seed = 1; seed <= 150; seed++)
			{
				var game = new Game(new GameConfig
				{
					RandomSeed = seed,
					StartPlayer = 1,
					Player1HeroClass = CardClass.DEMONHUNTER,
					Player2HeroClass = CardClass.MAGE,
					FillDecks = false,
					Shuffle = false
				});
				game.StartGame();
				game.Player1.BaseMana = 10;
				expected = expected ?? OutcastPool(game).Where(c => c.Class == CardClass.DEMONHUNTER ||
					c.Class == CardClass.NEUTRAL || c.Class == CardClass.INVALID).ToArray();
				while (game.Player1.HandZone.Count > 0)
					game.Player1.HandZone.Remove(0);
				CardPlayTestHelper.PlayFromHand(game, "YOP_001");
				foreach (Card c in CardPlayTestHelper.ChoiceCards(game))
					seen.Add(c.Id);
			}
			Assert.Subset(new HashSet<string>(expected.Select(c => c.Id)), seen);
			Assert.True(seen.Count >= expected.Length - 3, $"{seen.Count} of {expected.Length} pool cards offered");
		}

		// ---------------------------------------------------------------- JAIL_892 Cosmic Manifestations

		[Fact]
		public void JAIL_892_Cosmic_Manifestations_Damages_And_Shuffles_A_Demon_Hunter_Spell()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, Wisp);
			IPlayable spell = Middle(game, "JAIL_892");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, game.Player2.Hero));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, game.Player1.Hero));
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);

			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			IPlayable shuffled = game.Player1.DeckZone.Single(p => p.Card.Id != Wisp);
			Assert.Equal(CardType.SPELL, shuffled.Card.Type);
			Assert.Equal(CardClass.DEMONHUNTER, shuffled.Card.Class);
		}

		[Fact]
		public void JAIL_892_Cosmic_Manifestations_Outcast_Does_It_Again()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, Wisp);
			IPlayable spell = CardPlayTestHelper.Hand(game, "JAIL_892"); // sole card: Outcast
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);

			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count(p => p.Card.Type == CardType.SPELL));
		}

		// ---------------------------------------------------------------- END_005 Bygone Echoes

		[Fact]
		public void END_005_Bygone_Echoes_Summons_One_Four_Cost_Minion_Without_Corpses_Or_Outcast()
		{
			Game game = NewGame();
			IPlayable spell = Middle(game, "END_005");
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(1, game.Player1.BoardZone.Count);
			Assert.Equal(4, game.Player1.BoardZone[0].Card.Cost);
		}

		[Fact]
		public void END_005_Bygone_Echoes_Spends_Four_Corpses_For_Another_Minion()
		{
			Game game = NewGame();
			game.Player1.GainCorpses(5);
			IPlayable spell = Middle(game, "END_005");
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(4, m.Card.Cost));
			Assert.Equal(1, game.Player1.Corpses);
		}

		[Fact]
		public void END_005_Bygone_Echoes_Does_Not_Spend_Fewer_Than_Four_Corpses()
		{
			Game game = NewGame();
			game.Player1.GainCorpses(3);
			IPlayable spell = Middle(game, "END_005");
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(1, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player1.Corpses);
		}

		[Fact]
		public void END_005_Bygone_Echoes_Outcast_Adds_A_Third_Minion()
		{
			Game game = NewGame();
			IPlayable spell = CardPlayTestHelper.Hand(game, "END_005"); // sole card: Outcast
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(2, game.Player1.BoardZone.Count);

			game = NewGame();
			game.Player1.GainCorpses(4);
			spell = CardPlayTestHelper.Hand(game, "END_005");
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Assert.Equal(0, game.Player1.Corpses);
		}

		// ---------------------------------------------------------------- TOY_643 Blind Box

		[Fact]
		public void TOY_643_Blind_Box_Gets_Two_Random_Demons()
		{
			Game game = NewGame();
			IPlayable box = Middle(game, "TOY_643");
			CardPlayTestHelper.Play(game, box);

			Assert.Null(game.Player1.Choice);
			Assert.Equal(4, game.Player1.HandZone.Count);
			IPlayable[] gifts = game.Player1.HandZone.Where(p => p.Card.Id != Wisp).ToArray();
			Assert.Equal(2, gifts.Length);
			Assert.All(gifts, p =>
			{
				Assert.Equal(CardType.MINION, p.Card.Type);
				Assert.True(p.Card.IsRace(Race.DEMON));
			});
		}

		[Fact]
		public void TOY_643_Blind_Box_Outcast_Discovers_Between_The_Two_Demons()
		{
			Game game = NewGame();
			IPlayable box = CardPlayTestHelper.Hand(game, "TOY_643"); // sole card: Outcast
			CardPlayTestHelper.Play(game, box);

			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, c => Assert.True(c.Type == CardType.MINION && c.IsRace(Race.DEMON)));
			Assert.Empty(game.Player1.HandZone);
			IPlayable picked = CardPlayTestHelper.Pick(game, 0);
			Assert.Equal(picked.Card.Id, Assert.Single(game.Player1.HandZone).Card.Id);
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------------------------------------------------------- TOY_913 Ci'Cigi

		private static readonly string[] FirstEdition = { "TOY_913t1", "TOY_913t2", "TOY_913t3" };

		[Fact]
		public void TOY_913_CiCigi_Battlecry_Gets_One_First_Edition_Card()
		{
			Game game = NewGame();
			IPlayable cicigi = Middle(game, "TOY_913");
			CardPlayTestHelper.Play(game, cicigi);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.HandZone.Single(p => p.Card.Id != Wisp).Card.Id, FirstEdition);
		}

		[Fact]
		public void TOY_913_CiCigi_Outcast_Gets_A_Second_Card()
		{
			Game game = NewGame();
			IPlayable cicigi = CardPlayTestHelper.Hand(game, "TOY_913"); // sole card: Outcast
			CardPlayTestHelper.Play(game, cicigi);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Contains(p.Card.Id, FirstEdition));
		}

		[Fact]
		public void TOY_913_CiCigi_Deathrattle_Gets_A_First_Edition_Card()
		{
			Game game = NewGame();
			Minion cicigi = CardPlayTestHelper.Board(game.Player1, "TOY_913");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.Play(game, fireball, cicigi);
			Assert.DoesNotContain(cicigi, game.Player1.BoardZone);
			IPlayable gift = Assert.Single(game.Player1.HandZone);
			Assert.Contains(gift.Card.Id, FirstEdition);
		}

		[Fact]
		public void TOY_913t1_Aldrachi_Warblades_Is_A_Lifesteal_2_3_Weapon()
		{
			Game game = NewGame();
			game.Player1.Hero.Damage = 5;
			CardPlayTestHelper.PlayFromHand(game, "TOY_913t1");
			Weapon blades = game.Player1.Hero.Weapon;
			Assert.NotNull(blades);
			Assert.Equal((2, 3), (blades.AttackDamage, blades.Durability));
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(3, game.Player1.Hero.Damage);
		}

		[Fact]
		public void TOY_913t2_Battlefiend_Gains_Attack_After_Your_Hero_Attacks()
		{
			Game game = NewGame();
			Minion fiend = CardPlayTestHelper.Board(game.Player1, "TOY_913t2");
			Assert.Equal((2, 2), (fiend.AttackDamage, fiend.Health));
			CardPlayTestHelper.PlayFromHand(game, "CS2_106"); // Fiery War Axe
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(3, fiend.AttackDamage);
		}

		[Fact]
		public void TOY_913t3_Glaivebound_Adept_Deals_4_Only_If_Your_Hero_Attacked_This_Turn()
		{
			Game game = NewGame();
			IPlayable adept = CardPlayTestHelper.Hand(game, "TOY_913t3");
			CardPlayTestHelper.Play(game, adept, game.Player2.Hero);
			Assert.Equal(30, game.Player2.Hero.Health);

			game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			adept = CardPlayTestHelper.Hand(game, "TOY_913t3");
			CardPlayTestHelper.Play(game, adept, game.Player2.Hero);
			Assert.Equal(23, game.Player2.Hero.Health);
			Minion body = Assert.IsType<Minion>(adept);
			Assert.Equal((7, 4), (body.AttackDamage, body.Health));
		}

		// ---------------------------------------------------------------- remainder

		[Fact]
		public void ETC_405_Glaivetar_Deathrattle_Draws_One_More_Card_For_Each_Outcast_Card_Played_While_Equipped()
		{
			Game game = NewGame();
			// An Outcast card played before the weapon is equipped does not count.
			CardPlayTestHelper.PlayFromHand(game, SigilRunner);
			CardPlayTestHelper.Deck(game.Player1, Wisp, Wisp, Wisp, Wisp, Wisp, Wisp);
			CardPlayTestHelper.PlayFromHand(game, "ETC_405");
			Assert.Equal("ETC_405", game.Player1.Hero.Weapon?.Card.Id);
			CardPlayTestHelper.PlayFromHand(game, Wisp); // not an Outcast card
			CardPlayTestHelper.PlayFromHand(game, SigilRunner);
			CardPlayTestHelper.PlayFromHand(game, SpectralSight);
			int hand = game.Player1.HandZone.Count;
			int deck = game.Player1.DeckZone.Count;

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_066"); // Acidic Swamp Ooze destroys the weapon
			Assert.Null(game.Player1.Hero.Weapon);
			// Two Outcast cards while equipped: Draw 1 + 2.
			Assert.Equal(deck - 3, game.Player1.DeckZone.Count);
			Assert.Equal(hand + 3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void ETC_405_Glaivetar_Without_Outcast_Cards_Draws_One()
		{
			Game game = NewGame();
			CardPlayTestHelper.Deck(game.Player1, Wisp, Wisp, Wisp);
			CardPlayTestHelper.PlayFromHand(game, "ETC_405");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_066");
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		// ---------------------------------------------------------------- found defect: DRG_055 

		[Fact]
		public void DRG_055_Hoard_Pillager_Equips_A_New_Copy_Of_The_Destroyed_Weapon()
		{
			// the graveyard entity itself became the hero's
			// weapon again (zone GRAVEYARD, aura still active) and the clone lost its ongoing effect.
			Game game = NewGame(CardClass.SHAMAN, CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "TRL_352"); // Likkim: 1/3 weapon with an adaptive Attack aura
			Weapon dead = game.Player1.Hero.Weapon;
			Assert.NotNull(dead);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_066"); // Acidic Swamp Ooze destroys it
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Equal(Zone.GRAVEYARD, dead.Zone.Type);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "DRG_055");
			Weapon again = game.Player1.Hero.Weapon;
			Assert.NotNull(again);
			Assert.Equal("TRL_352", again.Card.Id);
			Assert.NotSame(dead, again);
			Assert.NotEqual(Zone.GRAVEYARD, again.Zone?.Type);
			Assert.Equal(Zone.GRAVEYARD, dead.Zone.Type);
			Assert.Equal(3, again.Durability);
			Assert.Equal(game.Hash(), game.Clone().Hash());
		}

		[Fact]
		public void ReferencedCardsAreImplemented()
		{
			foreach (string id in new[]
			{
				"DMF_217", "DMF_222", "CS3_019", "RLK_210", "RLK_213", "NX2_025", "RLK_215", "YOP_001",
				"CORE_YOP_001", "ETC_405", "JAIL_892", "END_005", "TOY_643", "TOY_913", "TOY_913t1", "TOY_913t2", "TOY_913t3"
			})
				Assert.True(Cards.FromId(id).Implemented, id);
		}
	}
}
