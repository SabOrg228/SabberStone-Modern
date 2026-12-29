// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// fixture helpers on top of <see cref="FixtureGameBuilder"/> / <see cref="DiscardFixture"/> (explicit decks, empty hands,
	/// 10 mana, Wild).
	/// </summary>
	internal static class DrawAndTargetFixture
	{
		internal static Game NewGame(CardClass p1 = CardClass.WARLOCK, CardClass p2 = CardClass.MAGE) =>
			FixtureGameBuilder.NewGame(p1, p2);

		internal static bool Playable(Game game, IPlayable card) =>
			game.CurrentPlayer.Options().Any(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));

		internal static bool CanTarget(Game game, IPlayable card, ICharacter target) =>
			game.CurrentPlayer.Options().Any(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
			                                      ReferenceEquals(o.Source, card) && ReferenceEquals(o.Target, target));

		internal static bool Dead(IPlayable p) => p.Zone is SabberStoneCore.Model.Zones.GraveyardZone;
	}

	/// <summary>
	/// Draw / deck family. Every effect goes through the public path:
	/// Options() -> PLAY_CARD -> Game.Process.
	/// </summary>
	public class UnseenAtlasDrawTest
	{
		// ---------------- JAIL_514 The Unseen Atlas ----------------

		[Fact]
		public void UnseenAtlas_CostsOneLessForEachCardInHand_IncludingItself()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable atlas = CardPlayTestHelper.Hand(game, "JAIL_514");
			game.AuraUpdate();
			Assert.Equal(9, atlas.Cost);
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_182");
			game.AuraUpdate();
			Assert.Equal(7, atlas.Cost);
		}

		[Fact]
		public void UnseenAtlas_DrawsThree()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_514"));
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TSC_908 Sir Finley, Sea Guide ----------------

		[Fact]
		public void SirFinley_SwapsHandWithTheBottomOfTheDeck()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_172", "CS2_120", "CS2_182", "CS2_182", "CS2_182");
			IPlayable murloc = CardPlayTestHelper.Hand(game, "EX1_506");
			IPlayable bear = CardPlayTestHelper.Hand(game, "CS2_189");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TSC_908"));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_172"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_120"));
			Assert.Equal(5, game.Player1.DeckZone.Count);
			Assert.Same(game.Player1.DeckZone, murloc.Zone);
			Assert.Same(game.Player1.DeckZone, bear.Zone);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone.Skip(2), "CS2_182"));
		}

		[Fact]
		public void SirFinley_EmptyHand_DrawsNothing()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TSC_908"));
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		// ---------------- BT_427 Feast of Souls ----------------

		[Fact]
		public void FeastOfSouls_DrawsForEachFriendlyMinionThatDiedThisTurn()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DEMONHUNTER);
			DiscardFixture.FillDeck(game.Player1, 5);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player2, "CS2_182"));
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_427"));
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void FeastOfSouls_DeathsLastTurnDoNotCount()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DEMONHUNTER);
			DiscardFixture.FillDeck(game.Player1, 5);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			CardPlayTestHelper.PassRound(game);
			Assert.Null(CardPlayTestHelper.PlayOption(game, CardPlayTestHelper.Hand(game, "BT_427")));
		}

		[Theory]
		[InlineData("BT_427")]
		[InlineData("CORE_BT_427")]
		public void FeastOfSouls_RequiresFriendlyDeathThisTurn(string id)
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DEMONHUNTER);
			DiscardFixture.FillDeck(game.Player1, 5);
			IPlayable feast = CardPlayTestHelper.Hand(game, id);
			Assert.Null(CardPlayTestHelper.PlayOption(game, feast));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player2, "CS2_182"));
			Assert.Null(CardPlayTestHelper.PlayOption(game, feast));
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			CardPlayTestHelper.Play(game, feast);
			Assert.Single(game.Player1.HandZone);
		}

		[Theory]
		[InlineData("NX2_050", "NX2_050", 2)]
		[InlineData("ULD_723", "CS2_182", 1)]
		[InlineData("ULD_723", "EX1_506", 2)]
		[InlineData("ULD_723", "ICC_026", 2)]
		[InlineData("ULD_723", "ULD_723", 2)]
		public void Menagerie_BoardCountsEachMinionAtMostOnce(string first, string second, int types)
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			DiscardFixture.FillDeck(game.Player1, 6);
			CardPlayTestHelper.Board(game.Player1, first);
			CardPlayTestHelper.Board(game.Player1, second);
			IPlayable trasher = CardPlayTestHelper.Hand(game, "DMF_528");
			game.AuraUpdate();
			int cost = trasher.Cost;
			CardPlayTestHelper.PlayFromHand(game, "ETC_372");
			Assert.Equal((5 - types, 5 - types, 2 + types, 30),
				(cost, game.Player1.DeckZone.Count, game.Player1.HandZone.Count, game.Player1.Hero.Health));
		}

		[Theory]
		[InlineData("NX2_050")]
		[InlineData("ULD_723")]
		public void Menagerie_HistoryCountsEachPlayOnce(string id)
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			C65Bonus.PlayFresh(game, id);
			Minion slider = C65Bonus.PlayFresh(game, "ETC_408");
			Minion band = C65Bonus.PlayFresh(game, "ETC_409");
			Assert.Equal((3, 4, 1),
				(slider.AttackDamage, slider.Health, C65Bonus.Effects(band).Count));
		}

		[Theory]
		[InlineData("NX2_050", "CS2_172")]
		[InlineData("ULD_723", "EX1_506")]
		public void Menagerie_FirehawkDrawsAndBuffsBothAssignableTypes(string first, string second)
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, first, second);
			CardPlayTestHelper.PlayFromHand(game, "TLC_222");
			Assert.Equal(2, game.Player1.HandZone.Count);
			foreach (Minion drawn in game.Player1.HandZone.Cast<Minion>())
				Assert.Equal((drawn.Card.ATK + 1, drawn.Card.Health + 1), (drawn.AttackDamage, drawn.Health));
		}

		// ---------------- SW_306 Encumbered Pack Mule ----------------

		[Fact]
		public void PackMule_WhenDrawn_AddsACopyToHand()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "SW_306");
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "SW_306"));
			Assert.Single(game.Player1.DeckZone);
		}

		// ---------------- ETC_372 Roaring Applause ----------------

		[Fact]
		public void RoaringApplause_CannonmasterTwoPatchesAndMistake_DrawsFive()
		{
			// Replay build 255790. The two Patches copies can fill Pirate and Demon.
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			DiscardFixture.FillDeck(game.Player1, 8);
			CardPlayTestHelper.Board(game.Player1, "CAP_107");
			CardPlayTestHelper.Board(game.Player1, "CFM_637");
			CardPlayTestHelper.Board(game.Player1, "CFM_637");
			CardPlayTestHelper.Board(game.Player1, "NX2_050");
			CardPlayTestHelper.PlayFromHand(game, "ETC_372");
			Assert.Equal(5, game.Player1.HandZone.Count);
			Assert.Equal(3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void RoaringApplause_DrawsOnePlusOnePerMinionType()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			DiscardFixture.FillDeck(game.Player1, 6);
			CardPlayTestHelper.Board(game.Player1, "CS2_172"); // Beast
			CardPlayTestHelper.Board(game.Player1, "CS2_172"); // Beast again: same type
			CardPlayTestHelper.Board(game.Player1, "EX1_506"); // Murloc
			CardPlayTestHelper.Board(game.Player1, "CS2_182"); // no type
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ETC_372"));
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void RoaringApplause_NoTypedMinions_DrawsOne()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARRIOR);
			DiscardFixture.FillDeck(game.Player1, 6);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ETC_372"));
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- BAR_873 Knight of Anointment ----------------

		[Fact]
		public void KnightOfAnointment_DrawsAHolySpell()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS1_130", "CS2_234", "CS2_182", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_873"));
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("CS1_130", game.Player1.HandZone[0].Card.Id);
		}

		[Fact]
		public void KnightOfAnointment_NoHolySpell_DrawsNothing()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_234", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_873"));
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- VAC_939 Eat! The! Imp! ----------------

		[Fact]
		public void EatTheImp_DestroysAFriendlyMinion_AndDrawsThree()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 5);
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "VAC_939");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, enemy));
			CardPlayTestHelper.Play(game, card, own);
			Assert.True(DrawAndTargetFixture.Dead(own));
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void EatTheImp_NoFriendlyMinion_NotPlayable()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Assert.False(DrawAndTargetFixture.Playable(game, CardPlayTestHelper.Hand(game, "VAC_939")));
		}

		// ---------------- WW_410 Triple Sevens ----------------

		[Fact]
		public void TripleSevens_DealsSeven_AndDrawsSeven()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.ROGUE);
			DiscardFixture.FillDeck(game.Player1, 9);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_200"); // 6/7
			IPlayable card = CardPlayTestHelper.Hand(game, "WW_410");
			Assert.Equal(7, card.Cost);
			CardPlayTestHelper.Play(game, card, target);
			Assert.True(DrawAndTargetFixture.Dead(target));
			Assert.Equal(7, game.Player1.HandZone.Count);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- TSC_079 Radar Detector ----------------

		[Fact]
		public void RadarDetector_DrawsMechsFromTheBottomFive_ThenShuffles()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			// bottom → top: mech, yeti, mech, yeti, yeti | mech (6th from the bottom), yeti
			CardPlayTestHelper.Deck(game.Player1, "EX1_556", "CS2_182", "EX1_556", "CS2_182", "CS2_182", "EX1_556", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "TSC_079"));
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p => Assert.Equal("EX1_556", p.Card.Id));
			Assert.Equal(5, game.Player1.DeckZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "EX1_556"));
		}

		// ---------------- JAM_001 Costumed Singer ----------------

		[Fact]
		public void CostumedSinger_AtTheEndOfYourTurn_DrawsASecret()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.MAGE, CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "EX1_287", "CS2_182", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAM_001"));
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("EX1_287", game.Player1.HandZone[0].Card.Id);
		}

		[Fact]
		public void CostumedSinger_OpponentTurnEnd_DoesNotDraw()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.MAGE, CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "EX1_287", "EX1_289", "CS2_182", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAM_001"));
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			// one secret from the Singer, one top card from the turn draw
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.HandZone.Count(p => p.Card.IsSecret));
		}

		// ---------------- EDR_571 Fae Trickster ----------------

		[Fact]
		public void FaeTrickster_Deathrattle_DrawsASpellCostingFiveOrMore()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "EX1_312", "CS2_029", "CS2_182");
			Minion trickster = CardPlayTestHelper.Board(game.Player1, "EDR_571");
			FixtureGameBuilder.Kill(game, trickster);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal("EX1_312", game.Player1.HandZone[0].Card.Id);
		}

		[Fact]
		public void FaeTrickster_OnlyCheapSpells_DrawsNothing()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_182");
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "EDR_571"));
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- AV_330 Gift of the Naaru ----------------

		[Fact]
		public void GiftOfTheNaaru_HealsAllCharacters_AndDrawsIfOneIsStillDamaged()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			DiscardFixture.FillDeck(game.Player1, 3);
			game.Player1.Hero.Damage = 5;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemy.Damage = 2;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "AV_330"));
			Assert.Equal(2, game.Player1.Hero.Damage);
			Assert.Equal(0, enemy.Damage);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void GiftOfTheNaaru_EverythingFullyHealed_DoesNotDraw()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			DiscardFixture.FillDeck(game.Player1, 3);
			game.Player1.Hero.Damage = 3;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "AV_330"));
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- FIR_954 Conflagrate ----------------

		[Fact]
		public void Conflagrate_DealsFive_AndTheMinionsOwnerDraws()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			int opponentHand = game.Player2.HandZone.Count;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200"); // 6/7
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "FIR_954"), enemy);
			Assert.Equal(5, enemy.Damage);
			Assert.Equal(opponentHand + 1, game.Player2.HandZone.Count);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void Conflagrate_OnOwnMinion_YouDraw()
		{
			Game game = DrawAndTargetFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 3);
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "FIR_954"), own);
			Assert.True(DrawAndTargetFixture.Dead(own));
			Assert.Single(game.Player1.HandZone);
		}

		// ---------------- SW_041 Sigil of Alacrity ----------------

		[Fact]
		public void SigilOfAlacrity_NextTurnDrawsAnExtraCard_ThatCostsOneLess()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DEMONHUNTER);
			// Sigils trigger first at the start of the turn, before the turn's draw — the Sigil takes the top card.
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_120", "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SW_041"));
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, game.Player1.HandZone.Count);
			IPlayable sigilDraw = game.Player1.HandZone.Single(p => p.Card.Id == "CS2_182");
			IPlayable turnDraw = game.Player1.HandZone.Single(p => p.Card.Id == "CS2_120");
			Assert.Equal(3, sigilDraw.Cost);
			Assert.Equal(turnDraw.Card.Cost, turnDraw.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		// ---------------- YOG_401 Sigil of Time ----------------

		[Fact]
		public void SigilOfTime_NextTurnDrawsThreeAdditionalCards()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.DEMONHUNTER);
			DiscardFixture.FillDeck(game.Player1, 8);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "YOG_401"));
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.HandZone);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, game.Player1.HandZone.Count);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(5, game.Player1.HandZone.Count);
		}
	}
}
