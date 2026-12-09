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
	/// Dark Gift. Every Discover option gets its own gift from the pool of ten seen in the replays;
	/// the gift's enchantment goes on the pick together with HAS_DARK_GIFT.
	/// </summary>
	public class DarkGiftTest
	{
		private const GameTag GiftSlot = (GameTag)90064;

		private static readonly string[] Gifts =
		{
			"EDR_100t", "EDR_100t1", "EDR_100t2", "EDR_100t3", "EDR_100t5",
			"EDR_100t6", "EDR_100t7", "EDR_100t8", "EDR_100t9", "EDR_100t13"
		};

		private static string GiftOn(IPlayable p)
		{
			string[] found = Gifts.Where(g => LocationAndEnchantFixture.HasEnchantment(p, g + "e") || (g == "EDR_100t8" && LocationAndEnchantFixture.HasEnchantment(p, "EDR_100t8e1")))
				.ToArray();
			return Assert.Single(found);
		}

		private static void AssertGiftedDiscover(Game game)
		{
			Controller c = game.CurrentPlayer;
			Assert.Equal(3, c.Choice.Choices.Count);
			int[] slots = c.Choice.Choices.Select(id => game.IdEntityDic[id][GiftSlot]).ToArray();
			Assert.All(slots, s => Assert.InRange(s, 1, Gifts.Length));
			Assert.Equal(3, slots.Distinct().Count());
		}

		/// <summary>Forces the gift of the first option (a fixture choice of the random gift), then picks it.</summary>
		private static IPlayable PickWithGift(Game game, string gift)
		{
			Controller c = game.CurrentPlayer;
			game.IdEntityDic[c.Choice.Choices[0]][GiftSlot] = System.Array.IndexOf(Gifts, gift) + 1;
			return CardPlayTestHelper.Pick(game);
		}

		/// <summary>Xavius on a one-card deck: the only option is <paramref name="id"/>, drawn with <paramref name="gift"/>.</summary>
		private static IPlayable GiftedFromDeck(Game game, string id, string gift)
		{
			IPlayable original = CardPlayTestHelper.Deck(game.Player1, id)[0];
			FixtureGameBuilder.PlayMinion(game, "EDR_856");
			PickWithGift(game, gift);
			Assert.True(original.Zone is HandZone);
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
			return original;
		}

		private static Game CreatureOfMadness(out Card[] choices)
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "EDR_105");
			choices = CardPlayTestHelper.ChoiceCards(game);
			return game;
		}

		// ---------------- subsystem ----------------

		[Fact]
		public void CreatureOfMadness_DiscoversThreeCostMinions_EachWithItsOwnGift()
		{
			Game game = CreatureOfMadness(out Card[] choices);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(3, c.Cost);
			});
			AssertGiftedDiscover(game);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.True(picked.Zone is HandZone);
			Assert.Equal(1, picked[GameTag.HAS_DARK_GIFT]);
			GiftOn(picked);
		}

		[Fact]
		public void Gift_WakingTerror_PlusThreeAttackAndLifesteal()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t");
			Assert.Equal(m.Card.ATK + 3, m.AttackDamage);
			Assert.True(m.HasLifeSteal);
		}

		[Fact]
		public void Gift_WellRested_PlusTwoPlusTwoAndElusive()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t1");
			Assert.Equal(m.Card.ATK + 2, m.AttackDamage);
			Assert.Equal(m.Card.Health + 2, m.Health);
			Assert.Equal(1, m[GameTag.ELUSIVE]);
		}

		[Fact]
		public void Gift_ShortClaws_CostsTwoLessMinusTwoAttack()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t2");
			Assert.Equal(m.Card.Cost - 2, m.Cost);
			Assert.Equal(System.Math.Max(0, m.Card.ATK - 2), m.AttackDamage);
		}

		[Fact]
		public void Gift_BundledUp_PlusFourHealthAndTaunt()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t3");
			Assert.Equal(m.Card.Health + 4, m.Health);
			Assert.True(m.HasTaunt);
		}

		[Fact]
		public void Gift_LivingNightmare_PlayingItSummonsATwoTwoCopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			IPlayable yeti = GiftedFromDeck(game, MinionPlayFixture.Yeti, "EDR_100t5");
			CardPlayTestHelper.Play(game, yeti);
			Minion copy = Assert.Single(game.Player1.BoardZone, x => x != yeti);
			Assert.Equal(MinionPlayFixture.Yeti, copy.Card.Id);
			Assert.Equal(2, copy.AttackDamage);
			Assert.Equal(2, copy.Health);
		}

		[Fact]
		public void Gift_Sleepwalker_Charge()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t6");
			Assert.True(m.HasCharge);
		}

		[Fact]
		public void Gift_RudeAwakening_BattlecryTriggersTwice()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			IPlayable engineer = GiftedFromDeck(game, "EX1_015", "EDR_100t7");   // Novice Engineer: draw a card
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, MinionPlayFixture.Mech);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.Play(game, engineer);
			Assert.Equal(hand - 1 + 2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Gift_SweetDreams_PlusFourPlusFive_OnTopOfTheDeck()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t8");
			Assert.True(m.Zone is DeckZone);
			Assert.Same(m, game.Player1.DeckZone.TopCard);
			Assert.Equal(m.Card.ATK + 4, m.AttackDamage);
			Assert.Equal(m.Card.Health + 5, m.Health);
		}

		[Fact]
		public void Gift_PersistingHorror_RebornWithFullHealthAndEnchantments()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			var yeti = (Minion)GiftedFromDeck(game, MinionPlayFixture.Yeti, "EDR_100t9");
			Assert.Equal(1, yeti[GameTag.REBORN]);
			CardPlayTestHelper.Play(game, yeti);
			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", yeti);   // Blessing of Kings +4/+4
			yeti.Damage = 3;
			FixtureGameBuilder.Kill(game, yeti);
			Minion back = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(MinionPlayFixture.Yeti, back.Card.Id);
			Assert.Equal(8, back.AttackDamage);
			Assert.Equal(9, back.Health);
		}

		[Fact]
		public void Gift_HarpysTalons_DivineShieldAndWindfury()
		{
			Game game = CreatureOfMadness(out _);
			var m = (Minion)PickWithGift(game, "EDR_100t13");
			Assert.True(m.HasDivineShield);
			Assert.True(m.HasWindfury);
		}

		// ---------------- cards ----------------

		[Fact]
		public void TreacherousTormentor_DiscoversALegendaryMinionWithAGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "EDR_102");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(Rarity.LEGENDARY, c.Rarity);
			});
			AssertGiftedDiscover(game);
		}

		[Fact]
		public void Darkrider_HoldingADragon_DiscoversADragonWithAGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(game, MinionPlayFixture.Dragon);
			FixtureGameBuilder.PlayMinion(game, "EDR_456");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.DRAGON)));
			AssertGiftedDiscover(game);
		}

		[Fact]
		public void Darkrider_WithoutADragon_DoesNothing()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			FixtureGameBuilder.PlayMinion(game, "EDR_456");
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void AvantGardening_DiscoversADeathrattleMinionWithAGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "EDR_488");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.True(c.Deathrattle);
			});
			AssertGiftedDiscover(game);
		}

		[Fact]
		public void NightmareFuel_DiscoversACopyOfAMinionInTheOpponentsDeck()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player2, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, MinionPlayFixture.Mech, MinionPlayFixture.Moonfire);
			CardPlayTestHelper.PlayFromHand(game, "EDR_528");
			Assert.Equal(new[] { MinionPlayFixture.Croc, MinionPlayFixture.Yeti, MinionPlayFixture.Mech }.OrderBy(i => i), CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(i => i));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(0, picked[GameTag.HAS_DARK_GIFT]);
			Assert.Equal(4, game.Player2.DeckZone.Count);
		}

		[Fact]
		public void NightmareFuel_Combo_WithADarkGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player2, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, MinionPlayFixture.Mech);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			CardPlayTestHelper.PlayFromHand(game, "EDR_528");
			AssertGiftedDiscover(game);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, picked[GameTag.HAS_DARK_GIFT]);
		}

		[Fact]
		public void RiteOfAtrocity_DiscoversAnUndead_TwoCorpsesBuyAGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1[GameTag.CORPSES] = 3;
			CardPlayTestHelper.PlayFromHand(game, "EDR_811");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.UNDEAD)));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, picked[GameTag.HAS_DARK_GIFT]);
			Assert.Equal(1, game.Player1.Corpses);
		}

		[Fact]
		public void RiteOfAtrocity_IsAShadowSpell_TriggersShadowclothNeedle()
		{
			// Snapshot 255130 gives Rite of Atrocity the Shadow school (251952 had none).
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "SW_012");
			CardPlayTestHelper.PlayFromHand(game, "EDR_811");
			CardPlayTestHelper.Pick(game);
			Assert.Equal(1, game.Player2.Hero.Damage);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void RiteOfAtrocity_WithoutCorpses_NoGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1[GameTag.CORPSES] = 1;
			CardPlayTestHelper.PlayFromHand(game, "EDR_811");
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(0, picked[GameTag.HAS_DARK_GIFT]);
			Assert.Equal(1, game.Player1.Corpses);
		}

		[Fact]
		public void ShadowflameSuffusion_DealsTwo_ThenDiscoversAWarriorMinionWithAGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "FIR_939", enemy);
			Assert.Equal(2, enemy.Damage);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.Equal(CardClass.WARRIOR, c.Class);
			});
			AssertGiftedDiscover(game);
		}

		[Fact]
		public void Jumpscare_DiscoversABigDemonWithAGift_ShufflesTheOtherTwo()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.PlayFromHand(game, "EDR_882");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(choices, c =>
			{
				Assert.True(c.IsRace(Race.DEMON));
				Assert.True(c.Cost >= 5);
			});
			AssertGiftedDiscover(game);
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(1, picked[GameTag.HAS_DARK_GIFT]);
			Assert.Equal(choices.Where(c => c.Id != picked.Card.Id || choices.Count(x => x.Id == c.Id) > 1)
				.Select(c => c.Id).OrderBy(i => i).Take(2),
				game.Player1.DeckZone.Select(p => p.Card.Id).OrderBy(i => i));
		}

		[Fact]
		public void WingsOfEternity_DiscoversADragonFromThePast()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "END_027");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c =>
			{
				Assert.True(c.IsRace(Race.DRAGON));
				Assert.DoesNotContain(c, Cards.AllStandard);
			});
			AssertGiftedDiscover(game);
		}

		[Fact]
		public void Cremate_DiscoversAMinionWithAGift_ThatCostsTwoLess()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "FIR_900");
			AssertGiftedDiscover(game);
			IPlayable picked = PickWithGift(game, "EDR_100t");
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 2), picked.Cost);
		}

		[Fact]
		public void ShadowflameStalker_DiscoversADemonWithAGift_AndGetsACopy()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			FixtureGameBuilder.PlayMinion(game, "FIR_924");
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.DEMON)));
			AssertGiftedDiscover(game);
			IPlayable picked = PickWithGift(game, "EDR_100t13");
			List<IPlayable> demons = game.Player1.HandZone.Where(p => p.Card.Id == picked.Card.Id).ToList();
			Assert.Equal(2, demons.Count);
			Assert.All(demons, d => Assert.True(((Minion)d).HasDivineShield));
		}

		[Fact]
		public void NightmareLordXavius_DiscoversAMinionFromYourDeck_DrawsItWithAGift()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARLOCK);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Croc, MinionPlayFixture.Mech, MinionPlayFixture.Moonfire);
			FixtureGameBuilder.PlayMinion(game, "EDR_856");
			Assert.Equal(new[] { MinionPlayFixture.Croc, MinionPlayFixture.Yeti, MinionPlayFixture.Mech }.OrderBy(i => i), CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).OrderBy(i => i));
			AssertGiftedDiscover(game);
			int yeti = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(c => c.Id == MinionPlayFixture.Yeti);
			CardPlayTestHelper.Pick(game, yeti);
			Assert.True(deck[0].Zone is HandZone);
			Assert.Equal(1, deck[0][GameTag.HAS_DARK_GIFT]);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}
	}
}
