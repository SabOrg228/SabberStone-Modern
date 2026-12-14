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
	/// battlecries, deathrattles and spells. Discover and random pools are
	/// checked against the full native pool (no narrowing).
	/// </summary>
	public sealed class LOEA16BattlecryTest
	{
		private static readonly string[] Artifacts = { "LOEA16_3", "LOEA16_4", "LOEA16_5" };

		private static readonly string[] UpgradedHeroPowers =
		{
			"AT_132_DRUID", "AT_132_HUNTER", "AT_132_MAGE", "AT_132_PALADIN", "AT_132_PRIEST",
			"AT_132_ROGUE", "AT_132_SHAMAN", "AT_132_WARLOCK", "AT_132_WARRIOR"
		};

		private static void Kill(Game game, Minion minion) => CardPlayTestHelper.PlayFromHand(game, "CS2_029", minion);

		private static void AssertDiscoverClassPool(Game game, CardClass cls)
		{
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.Equal(3, choices.Select(c => c.Id).Distinct().Count());
			Assert.All(choices, c =>
			{
				Assert.True(c.Collectible);
				Assert.Contains(c.Class, new[] { cls, CardClass.NEUTRAL });
			});
		}

		[Fact]
		public void DRG_024_Sky_Raider_Adds_Random_Pirate()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "DRG_024");
			IPlayable pirate = Assert.Single(game.Player1.HandZone);
			Assert.True(pirate.Card.IsRace(Race.PIRATE));
			Assert.True(pirate.Card.Collectible);
		}

		[Fact]
		public void DRG_031_Necrium_Apothecary_Combo_Draws_Deathrattle_Minion_And_Gains_It()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "FP1_007", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			var apothecary = (Minion)CardPlayTestHelper.PlayFromHand(game, "DRG_031");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "FP1_007"));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_120"));
			Assert.True(apothecary.HasDeathrattle);

			Kill(game, apothecary);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "FP1_007t"));
		}

		[Fact]
		public void DRG_031_Necrium_Apothecary_Without_Combo_Does_Nothing()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "FP1_007", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "DRG_031");
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void DRG_036_Waxadred_Candle_Resummons_When_Drawn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion wax = CardPlayTestHelper.Board(game.Player1, "DRG_036");
			Kill(game, wax);
			IPlayable candle = Assert.Single(game.Player1.DeckZone);
			Assert.Equal("DRG_036t", candle.Card.Id);

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_036"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "DRG_036t"));
		}

		[Fact]
		public void DRG_060_Fire_Hawk_Gains_Attack_Per_Card_In_Opponent_Hand()
		{
			Game game = CardPlayTestHelper.NewGame();
			int opponentHand = game.Player2.HandZone.Count;
			Assert.True(opponentHand > 0);
			var hawk = (Minion)CardPlayTestHelper.PlayFromHand(game, "DRG_060");
			Assert.Equal(1 + opponentHand, hawk.AttackDamage);
		}

		[Fact]
		public void DRG_071_Bad_Luck_Albatross_Shuffles_Two_Into_Opponent_Deck()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion albatross = CardPlayTestHelper.Board(game.Player1, "DRG_071");
			Kill(game, albatross);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player2.DeckZone, "DRG_071t"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "DRG_071t"));
		}

		[Fact]
		public void DRG_086_Chromatic_Egg_Hatches_Into_Discovered_Dragon()
		{
			Game game = CardPlayTestHelper.NewGame();
			var egg = (Minion)CardPlayTestHelper.PlayFromHand(game, "DRG_086");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.True(c.IsRace(Race.DRAGON) && c.Type == CardType.MINION));
			Card picked = CardPlayTestHelper.Pick(game, 1).Card;
			Assert.Empty(game.Player1.HandZone); // secretly chosen, not added to hand

			Kill(game, egg);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, picked.Id));
		}

		[Fact]
		public void DRG_302_Grave_Rune_Gives_Deathrattle_Summon_Two_Copies()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "DRG_302", croc);
			Assert.True(croc.HasDeathrattle);
			Kill(game, croc);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_120"));
		}

		[Fact]
		public void DRG_308_Mindflayer_Kaahrj_Summons_New_Copy_Of_Chosen_Enemy()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			ogre.Damage = 3;
			var kaahrj = (Minion)CardPlayTestHelper.PlayFromHand(game, "DRG_308", ogre);
			Kill(game, kaahrj);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_200");
			Assert.Equal(7, copy.Health);
			Assert.Equal(game.Player1, copy.Controller);
		}

		[Fact]
		public void DRG_308_Mindflayer_Kaahrj_Only_Targets_Enemy_Minions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			IPlayable kaahrj = CardPlayTestHelper.Hand(game, "DRG_308");
			Assert.Null(CardPlayTestHelper.PlayOption(game, kaahrj, own));
			Assert.Null(CardPlayTestHelper.PlayOption(game, kaahrj, game.Player2.Hero));
		}

		[Fact]
		public void DRG_315_Embiggen_Buffs_Deck_Minions_And_Raises_Cost_Up_To_Ten()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			List<IPlayable> deck = CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_029", "NEW1_030");
			CardPlayTestHelper.PlayFromHand(game, "DRG_315");
			Assert.Equal(4, ((Minion)deck[0]).AttackDamage);
			Assert.Equal(5, ((Minion)deck[0]).Health);
			Assert.Equal(3, deck[0].Cost);
			Assert.Equal(4, deck[1].Cost); // spell untouched
			Assert.Equal(14, ((Minion)deck[2]).AttackDamage);
			Assert.Equal(10, deck[2].Cost);
		}

		[Fact]
		public void NEW1_016_Captains_Parrot_Draws_A_Pirate()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_146", "CS2_120", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "NEW1_016");
			Assert.Equal("CS2_146", Assert.Single(game.Player1.HandZone).Card.Id);
		}

		[Fact]
		public void LOE_023_Dark_Peddler_Discovers_One_Cost_Card()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "LOE_023");
			AssertDiscoverClassPool(game, CardClass.WARLOCK);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(1, c.Cost));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(picked, Assert.Single(game.Player1.HandZone));
		}

		[Fact]
		public void LOE_029_Jeweled_Scarab_Discovers_Three_Cost_Card()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "LOE_029");
			AssertDiscoverClassPool(game, CardClass.HUNTER);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(3, c.Cost));
			CardPlayTestHelper.Pick(game, 2);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void LOE_046_Huge_Toad_Deathrattle_Pings_Random_Enemy()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion toad = CardPlayTestHelper.Board(game.Player1, "LOE_046");
			Kill(game, toad);
			Assert.Equal(29, game.Player2.Hero.Health);
		}

		[Fact]
		public void LOE_047_Tomb_Spider_Discovers_A_Beast()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "LOE_047");
			AssertDiscoverClassPool(game, CardClass.HUNTER);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.True(c.IsRace(Race.BEAST)));
			CardPlayTestHelper.Pick(game);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void LOE_092_Arch_Thief_Rafaam_Discovers_Artifact()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "LOE_092");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(Artifacts.OrderBy(x => x), choices.Select(c => c.Id).OrderBy(x => x));
			int mirror = System.Array.FindIndex(choices, c => c.Id == "LOEA16_5");
			CardPlayTestHelper.Pick(game, mirror);
			IPlayable artifact = Assert.Single(game.Player1.HandZone);
			Assert.Equal("LOEA16_5", artifact.Card.Id);

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, artifact);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "LOEA16_5t"));
		}

		[Fact]
		public void LOEA16_3_Lantern_Of_Power_Gives_Ten_Ten()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "LOEA16_3", croc);
			Assert.Equal(12, croc.AttackDamage);
			Assert.Equal(13, croc.Health);
		}

		[Fact]
		public void LOEA16_4_Timepiece_Of_Horror_Splits_Ten_Damage_Among_Enemies()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "LOEA16_4");
			Assert.Equal(20, game.Player2.Hero.Health);
		}

		[Fact]
		public void ULD_229_Mischief_Maker_Swaps_Top_Deck_Cards()
		{
			Game game = CardPlayTestHelper.NewGame();
			IPlayable ownTop = CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_200").Last();
			IPlayable enemyTop = CardPlayTestHelper.Deck(game.Player2, "CS2_120", "CS2_029").Last();
			CardPlayTestHelper.PlayFromHand(game, "ULD_229");

			Assert.Equal("CS2_029", game.Player1.DeckZone.TopCard.Card.Id);
			Assert.Equal(game.Player1, game.Player1.DeckZone.TopCard.Controller);
			Assert.Equal("CS2_200", game.Player2.DeckZone.TopCard.Card.Id);
			Assert.Equal(game.Player2, game.Player2.DeckZone.TopCard.Controller);
			Assert.Equal(2, game.Player1.DeckZone.Count);
			Assert.Equal(2, game.Player2.DeckZone.Count);
			Assert.NotNull(ownTop);
			Assert.NotNull(enemyTop);
		}

		[Fact]
		public void ULD_286_Shadow_Of_Death_Shadows_Summon_Copy_When_Drawn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Minion croc = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "ULD_286", croc);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "ULD_286t"));

			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_120"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.DeckZone, "ULD_286t"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "ULD_286t"));
		}

		[Fact]
		public void ULD_324_Impbalming_Destroys_And_Shuffles_Three_Imps()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			int deck = game.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "ULD_324", ogre);
			Assert.DoesNotContain(ogre, game.Player2.BoardZone);
			Assert.Equal(deck + 3, game.Player1.DeckZone.Count);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "ULD_324t"));
		}

		[Fact]
		public void ULD_500_Sir_Finley_Of_The_Sands_Discovers_Upgraded_Hero_Power()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_200", "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "ULD_500");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.Contains(c.Id, UpgradedHeroPowers));
			Card picked = CardPlayTestHelper.Pick(game, 0).Card;
			Assert.Equal(picked.Id, game.Player1.Hero.HeroPower.Card.Id);
			Assert.NotEmpty(CardPlayTestHelper.HeroPowerOptions(game));
		}

		[Fact]
		public void ULD_500_Sir_Finley_Of_The_Sands_Needs_No_Duplicates()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "ULD_500");
			Assert.Null(game.Player1.Choice);
			Assert.Equal("CS2_101", game.Player1.Hero.HeroPower.Card.Id);
		}

		[Fact]
		public void ULD_706_Blatant_Decoy_Each_Player_Summons_Lowest_Cost_Minion()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			Minion decoy = CardPlayTestHelper.Board(game.Player1, "ULD_706");
			CardPlayTestHelper.Hand(game, "CS2_200");
			CardPlayTestHelper.Hand(game, "CS2_231");
			CardPlayTestHelper.Hand(game, "CS2_200", game.Player2);
			CardPlayTestHelper.Hand(game, "CS2_120", game.Player2);
			Kill(game, decoy);

			Assert.Equal("CS2_231", Assert.Single(game.Player1.BoardZone).Card.Id);
			Assert.Equal("CS2_120", Assert.Single(game.Player2.BoardZone).Card.Id);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_231"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player2.HandZone, "CS2_120"));
		}

		[Fact]
		public void AT_079_Mysterious_Challenger_Puts_One_Of_Each_Secret()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "EX1_130", "CS2_120", "EX1_130", "EX1_136");
			CardPlayTestHelper.PlayFromHand(game, "AT_079");
			Assert.Equal(2, game.Player1.SecretZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_130"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.SecretZone, "EX1_136"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "EX1_130"));
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void TRL_318_Hex_Lord_Malacrass_Copies_Opening_Hand_Except_Itself()
		{
			var deck = new List<Card>
			{
				Cards.FromId("CS2_023"), Cards.FromId("CS2_029"), Cards.FromId("TRL_318"),
				Cards.FromId("CS2_200"), Cards.FromId("CS2_120")
			};
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, deck, clearHand: false);
			Assert.Equal(new[] { "CS2_023", "CS2_029", "TRL_318", "CS2_200" },
				game.Player1.HandZone.Select(p => p.Card.Id).ToArray());

			IPlayable hexLord = game.Player1.HandZone[2];
			CardPlayTestHelper.Play(game, hexLord);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_023"));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_200"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "TRL_318"));
		}

		[Fact]
		public void TRL_345_Kragwa_Returns_Spells_Played_Last_Turn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero); // this turn: not returned
			CardPlayTestHelper.PlayFromHand(game, "TRL_345");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "EX1_277"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_008"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
		}

		[Fact]
		public void DAL_731_Duel_Summons_From_Both_Decks_And_They_Fight()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_200");
			CardPlayTestHelper.Deck(game.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "DAL_731");

			Minion ogre = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CS2_200", ogre.Card.Id);
			Assert.Equal(5, ogre.Health);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Empty(game.Player1.DeckZone);
			Assert.Empty(game.Player2.DeckZone);
		}

		// Found by the card set's full run (CloneSameSame): 's ULD_236 cast the
		// discovered spell with a null target, so a targeted spell (Cone of Cold) threw.
		// "cast it with random targets" -> ChoiceAction.SPELL_RANDOM.
		[Fact]
		public void ULD_236_Tortollan_Pilgrim_Casts_Targeted_Spell_At_Random_Target()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.Deck(game.Player1, "EX1_275"); // Cone of Cold: Freeze a minion and its neighbours, 1 damage
			CardPlayTestHelper.PlayFromHand(game, "ULD_236");
			CardPlayTestHelper.Pick(game);

			Assert.Null(game.Player1.Choice);
			Assert.Contains(game.Player1.BoardZone.Concat(game.Player2.BoardZone), m => m.IsFrozen);
		}

		// 's ULD_212 summoned the minion
		// without taking it out of the opponent's HandZone, so the dead card stayed listed
		// in hand (Zone = GRAVEYARD) and later re-entered play with negative Health or
		// broke a discard (ZoneException). Engine pattern (UNG_086): RemoveFromHand first.
		[Fact]
		public void ULD_212_Wild_Bloodstinger_Takes_The_Summoned_Minion_Out_Of_Hand()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER, CardClass.HUNTER);
			IPlayable taken = CardPlayTestHelper.Hand(game, "BOT_107"); // Missile Launcher 4/4
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "ULD_212"); // 6/9, attacks it

			Assert.DoesNotContain(taken, game.Player1.HandZone);
			Assert.Contains(taken, game.Player1.GraveyardZone);
		}
	}
}
