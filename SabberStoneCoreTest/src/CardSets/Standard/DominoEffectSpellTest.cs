// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Spells (Domino Effect, Confront the Tol'vir, Wildfire, removal and
	/// conditional follow-ups).
	/// </summary>
	public class DominoEffectSpellTest
	{
		private static Minion[] Ogres(Controller c, int n) =>
			Enumerable.Range(0, n).Select(_ => CardPlayTestHelper.Board(c, "CS2_200")).ToArray(); // 6/7

		// ---------------- MIS_027 Domino Effect ----------------
		// Replays (61 casts): the chain runs from the target to the far edge, +1 damage per step, Spell Damage
		// does not apply, deaths do not stop it, a location stops it. a Dormant minion stops it too.

		[Fact]
		public void DominoEffect_FromTheLeftEdge_RunsRight_PlusOneEachStep()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion[] o = Ogres(game.Player2, 4);
			IPlayable card = CardPlayTestHelper.Hand(game, "MIS_027");
			Assert.Equal(3, card.Cost);
			CardPlayTestHelper.Play(game, card, o[0]);
			Assert.Equal(new[] { 2, 3, 4, 5 }, o.Select(m => m.Damage).ToArray());
		}

		[Fact]
		public void DominoEffect_FromTheRightEdge_RunsLeft()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion[] o = Ogres(game.Player2, 3);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_027"), o[2]);
			Assert.Equal(new[] { 4, 3, 2 }, o.Select(m => m.Damage).ToArray());
		}

		[Fact]
		public void DominoEffect_SpellDamageDoesNotApply()
		{
			Game game = DrawAndTargetFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "CS2_142"); // Kobold Geomancer, Spell Damage +1
			Minion[] o = Ogres(game.Player2, 2);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_027"), o[0]);
			Assert.Equal(new[] { 2, 3 }, o.Select(m => m.Damage).ToArray());
		}

		[Fact]
		public void DominoEffect_DeathsDoNotStopTheChain()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion w1 = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion w2 = CardPlayTestHelper.Board(game.Player2, "CS2_231");
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_027"), w1);
			Assert.True(DrawAndTargetFixture.Dead(w1));
			Assert.True(DrawAndTargetFixture.Dead(w2));
			Assert.Equal(4, ogre.Damage);
		}

		[Fact]
		public void DominoEffect_StopsAtALocation()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion a = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion b = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Board(game.Player2, "REV_290"); // Cathedral of Atonement
			Minion d = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_027"), a);
			Assert.Equal(2, a.Damage);
			Assert.Equal(3, b.Damage);
			Assert.Equal(0, d.Damage);
		}

		[Fact]
		public void DominoEffect_StopsAtADormantMinion()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion a = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion dormant = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			dormant[GameTag.DORMANT] = 1;
			Minion c = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_027"), a);
			Assert.Equal(2, a.Damage);
			Assert.Equal(0, dormant.Damage);
			Assert.Equal(0, c.Damage);
		}

		[Fact]
		public void DominoEffect_FromTheMiddle_GoesOneWayOnly()
		{
			// Not covered by replays: the direction is a random pick, then fixed.
			Game game = DrawAndTargetFixture.NewGame();
			Minion[] o = Ogres(game.Player2, 5);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "MIS_027"), o[2]);
			int[] d = o.Select(m => m.Damage).ToArray();
			Assert.Equal(2, d[2]);
			bool left = d[1] == 3 && d[0] == 4 && d[3] == 0 && d[4] == 0;
			bool right = d[3] == 3 && d[4] == 4 && d[1] == 0 && d[0] == 0;
			Assert.True(left ^ right, string.Join(",", d));
		}

		// ---------------- ICC_041 Defile: cast cap ----------------
		// Regression: (16 GB): Gruntled Patron (Frenzy: summon another) keeps a death in every cast, the recursion
		// never ended. hearthstone.wiki.gg: Defile stops after 13 recasts (14 casts); the simulator uses that cap.

		[Fact]
		public void Defile_EndlessDeaths_StopsAfterFourteenCasts()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "BAR_070"); // Gruntled Patron 3/3
			CardPlayTestHelper.Board(game.Player2, "CS2_231"); // dies in cast 1
			CardPlayTestHelper.Board(game.Player2, "CS2_172"); // dies in cast 2; from cast 3 on a Patron dies every cast
			Minion counter = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			counter[GameTag.HEALTH] = 30;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ICC_041"));
			Assert.Equal(14, counter.Damage);
			Assert.True(game.Player1.BoardZone.Count <= 7);
		}

		[Fact]
		public void Defile_CastCountResetsForTheNextDefile()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.WARLOCK);
			Minion counter = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ICC_041"));
			Assert.Equal(2, counter.Damage); // Wisp died -> one recast, then nothing died
			CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "ICC_041"));
			Assert.Equal(4, counter.Damage);
		}

		// ---------------- CATA_560 Confront the Tol'vir ----------------
		// every 1-Cost minion you played this game, duplicates included, while there is room.

		[Fact]
		public void ConfrontTheTolvir_SummonsEachOneCostMinionPlayed_IncludingDuplicates()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "CS2_168"); // Murloc Raider, 1-Cost (Wisp costs 0)
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "EX1_008"); // Argent Squire
			CardPlayTestHelper.PlayFromHand(game, "CS2_172"); // 2-Cost, not summoned
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.PassRound(game);
			foreach (Minion m in game.Player1.BoardZone.ToList())
				FixtureGameBuilder.Kill(game, m);
			IPlayable card = CardPlayTestHelper.Hand(game, "CATA_560");
			Assert.Equal(4, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player1.BoardZone.Count(m => m.Card.Id == "CS2_168"));
			Assert.Equal(1, game.Player1.BoardZone.Count(m => m.Card.Id == "EX1_008"));
		}

		[Fact]
		public void ConfrontTheTolvir_StopsWhenTheBoardIsFull()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.HUNTER);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_560"));
			Assert.Equal(7, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void ConfrontTheTolvir_OpponentsOneCostMinionsDoNotCount()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CATA_560"));
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- SCH_524 Shield of Honor ----------------

		[Fact]
		public void ShieldOfHonor_DamagedMinionGetsPlusThreeAttackAndDivineShield()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion healthy = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			yeti.Damage = 1;
			IPlayable card = CardPlayTestHelper.Hand(game, "SCH_524");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, healthy));
			CardPlayTestHelper.Play(game, card, yeti);
			Assert.Equal(7, yeti.AttackDamage);
			Assert.True(yeti.HasDivineShield);
		}

		// ---------------- BAR_546 Wildfire ----------------

		[Fact]
		public void Wildfire_HeroPowerDealsOneMoreDamage_Stacking()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_546"));
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BAR_546"));
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		// ---------------- CORE_BAR_801 Wound Prey ----------------

		[Fact]
		public void WoundPrey_DealsOne_AndSummonsARushHyena()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CORE_BAR_801"), game.Player2.Hero);
			Assert.Equal(29, game.Player2.Hero.Health);
			Minion hyena = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("BAR_035t", hyena.Card.Id);
			Assert.Equal(1, hyena.AttackDamage);
			Assert.Equal(1, hyena.Health);
			Assert.True(hyena.IsRush);
		}

		// ---------------- SCH_604 Overwhelm ----------------

		[Fact]
		public void Overwhelm_DealsTwoPlusOnePerBeast()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.Board(game.Player1, "CS2_172");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "SCH_604"), ogre);
			Assert.Equal(4, ogre.Damage);
		}

		// ---------------- CS3_002 Ritual of Doom ----------------

		[Fact]
		public void RitualOfDoom_WithFiveMinions_SummonsADemonicTyrant()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion victim = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS3_002"), victim);
			Assert.True(DrawAndTargetFixture.Dead(victim));
			Minion tyrant = game.Player1.BoardZone.Single(m => m.Card.Id == "CS3_002t");
			Assert.Equal(5, tyrant.AttackDamage);
			Assert.Equal(5, tyrant.Health);
		}

		[Fact]
		public void RitualOfDoom_WithFourMinions_OnlyDestroys()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion victim = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS3_002"), victim);
			Assert.True(DrawAndTargetFixture.Dead(victim));
			Assert.Equal(3, game.Player1.BoardZone.Count);
		}

		// ---------------- BAR_910 Grimoire of Sacrifice ----------------

		[Fact]
		public void GrimoireOfSacrifice_DestroysAFriendlyMinion_DealsTwoToEnemyMinions()
		{
			Game game = DrawAndTargetFixture.NewGame();
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion other = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "BAR_910");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, enemy));
			CardPlayTestHelper.Play(game, card, own);
			Assert.True(DrawAndTargetFixture.Dead(own));
			Assert.Equal(0, other.Damage);
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- RLK_823 Undying Allies ----------------

		[Fact]
		public void UndyingAllies_UndeadPlayedThisTurnGetsReborn()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "RLK_823"));
			var yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			var undead = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_532");
			Assert.True(undead[GameTag.REBORN] == 1);
			Assert.False(yeti[GameTag.REBORN] == 1);
			CardPlayTestHelper.PassRound(game);
			var later = (Minion)CardPlayTestHelper.PlayFromHand(game, "RLK_532");
			Assert.False(later[GameTag.REBORN] == 1);
		}

		// ---------------- NX2_019 Mind Sear ----------------

		[Fact]
		public void MindSear_KillsTheMinion_DealsThreeToTheEnemyHero()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			Minion raptor = CardPlayTestHelper.Board(game.Player2, "CS2_172");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "NX2_019"), raptor);
			Assert.True(DrawAndTargetFixture.Dead(raptor));
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void MindSear_MinionSurvives_NoHeroDamage()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "NX2_019"), yeti);
			Assert.Equal(2, yeti.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- CORE_SW_108 First Flame ----------------

		[Fact]
		public void FirstFlame_DealsTwo_AndAddsSecondFlame()
		{
			Game game = DrawAndTargetFixture.NewGame(CardClass.MAGE);
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CORE_SW_108"), ogre);
			Assert.Equal(2, ogre.Damage);
			IPlayable second = game.Player1.HandZone.Single(p => p.Card.Id == "SW_108t");
			CardPlayTestHelper.Play(game, second, ogre);
			Assert.Equal(4, ogre.Damage);
		}
	}
}
