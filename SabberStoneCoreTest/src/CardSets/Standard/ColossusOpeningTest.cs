// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class ColossusOpeningTest
	{
		[Fact]
		public void Colossus_DealsTwoSeparateHitsScaledByProtossSpells()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable colossus = CardPlayTestHelper.Hand(game, "SC_758");
			CardPlayTestHelper.PlayFromHand(game, "SC_755");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion shielded = CardPlayTestHelper.Board(game.Player2, "EX1_008");
			Assert.Equal(10, colossus.Cost);
			CardPlayTestHelper.Play(game, colossus);
			Assert.Equal(10, game.Player1.UsedMana);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(4, enemy.Damage);
			Assert.Equal(2, shielded.Damage);
			Assert.Same(game.Player2.GraveyardZone, shielded.Zone);
			Assert.Equal(0, friendly.Damage);
		}

		[Fact]
		public void Moonfang_LimitsEachHitUntilSilenced()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion moonfang = FixtureGameBuilder.PlayMinion(game, "YOP_035");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", moonfang);
			Assert.Equal(1, moonfang.Damage);
			Assert.Equal(2, moonfang.Health);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", moonfang);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", moonfang);
			Assert.Same(game.Player1.GraveyardZone, moonfang.Zone);
			Assert.Equal(7, moonfang.Damage);
		}

		[Fact]
		public void ResonanceCoil_DamagesAMinionAndGetsAProtossSpell()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable coil = CardPlayTestHelper.Hand(game, "SC_760");
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == coil && option.Target == game.Player2.Hero);
			CardPlayTestHelper.Play(game, coil, target);
			Assert.Equal(5, target.Damage);
			Assert.Same(game.Player2.GraveyardZone, target.Zone);
			IPlayable spell = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.Equal(1, spell.Card[(GameTag)3469]);
		}

		[Theory]
		[InlineData(false, 2)]
		[InlineData(true, 0)]
		public void Blink_DrawsAProtossMinionAndDiscountsWithCombo(bool combo, int cost)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			var deck = CardPlayTestHelper.Deck(game.Player1, "SC_764", "SC_759", "CS2_182");
			if (combo)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			CardPlayTestHelper.PlayFromHand(game, "SC_761");
			IPlayable drawn = Assert.Single(game.Player1.HandZone);
			Assert.Same(deck[0], drawn);
			Assert.Equal(cost, drawn.Cost);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		[Theory]
		[InlineData(false, 7, 5, 8)]
		[InlineData(true, 11, 10, 16)]
		public void Immortal_SpendsFourManaOnlyIfAvailable(bool coin, int spent, int attack, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			if (coin)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Minion immortal = FixtureGameBuilder.PlayMinion(game, "SC_763");
			Assert.True(immortal.HasTaunt);
			Assert.True(immortal.HasDivineShield);
			Assert.Equal(spent, game.Player1.TotalManaSpentThisGame);
			Assert.Equal(attack, immortal.AttackDamage);
			Assert.Equal(health, immortal.Health);
		}

		[Theory]
		[InlineData("SC_752", "SC_765", 28)]
		[InlineData("SC_765", "SC_752", 28)]
		[InlineData("SC_765", "SC_765", 26)]
		public void HighTemplar_DamagesEnemiesAndMergesAfterBothBattlecries(string first, string second, int health)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion a = FixtureGameBuilder.PlayMinion(game, first);
			var b = (Minion)CardPlayTestHelper.Hand(game, second);
			CardPlayTestHelper.PlayFromHand(game, "SC_755");
			Assert.Equal(4, b.Cost);
			CardPlayTestHelper.Play(game, b);
			Assert.Equal(health, game.Player2.Hero.Health);
			Assert.Equal(0, friendly.Damage);
			Assert.Same(game.Player1.SetasideZone, a.Zone);
			Assert.Same(game.Player1.SetasideZone, b.Zone);
			Assert.Equal("SC_671t1", Assert.Single(game.Player1.BoardZone, m => m != friendly).Card.Id);
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(true, 3)]
		public void BabaNaga_OnlyTargetsWhenASpellWasCastWhileHeld(bool castWhileHeld, int damage)
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			if (!castWhileHeld)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			IPlayable naga = CardPlayTestHelper.Hand(game, "TSC_017");
			if (castWhileHeld)
				CardPlayTestHelper.PlayFromHand(game, "GAME_005");
			Assert.Equal(castWhileHeld, game.Player1.Options().Any(option => option.Source == naga && option.Target == target));
			CardPlayTestHelper.Play(game, naga, castWhileHeld ? target : null);
			Assert.Equal(damage, target.Damage);
		}

		[Fact]
		public void BabaNaga_CloneKeepsItsOwnReadinessAndReturningToHandResetsIt()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable original = CardPlayTestHelper.Hand(game, "TSC_017");
			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable cloned = clone.IdEntityDic[original.Id];
			CardPlayTestHelper.PlayFromHand(clone, "GAME_005");
			Assert.Contains(clone.Player1.Options(), option => option.Source == cloned && option.Target == clone.Player2.Hero);
			Assert.DoesNotContain(game.Player1.Options(), option => option.Source == original && option.Target != null);
			CardPlayTestHelper.Play(clone, cloned, clone.Player2.Hero);
			Assert.Equal(27, clone.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(clone, "EX1_144", (Minion)cloned);
			Assert.Same(clone.Player1.HandZone, cloned.Zone);
			Assert.DoesNotContain(clone.Player1.Options(), option => option.Source == cloned && option.Target != null);
		}

		[Fact]
		public void BarbaricSorceress_SwapsOnlySpellCosts()
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			IPlayable bolt = CardPlayTestHelper.Hand(game, "CS2_024", game.Player2);
			IPlayable bystander = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			FixtureGameBuilder.PlayMinion(game, "TSC_020");
			Assert.Equal(2, fireball.Cost);
			Assert.Equal(4, bolt.Cost);
			Assert.Equal(4, bystander.Cost);
		}

		[Fact]
		public void GorlocRavager_DrawsThreeMurlocsPastOtherMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_173", "EX1_506", "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "TSC_034");
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(deck.Take(3), minion => Assert.Same(game.Player1.HandZone, minion.Zone));
			Assert.Same(deck[3], Assert.Single(game.Player1.DeckZone));
		}

		[Theory]
		[InlineData("CS2_029", false)]
		[InlineData("CS2_087", true)]
		public void ShimmeringSunfish_GainsBothKeywordsOnlyWhileHoldingHolySpell(string spell, bool gainsKeywords)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(game, spell);
			Minion sunfish = FixtureGameBuilder.PlayMinion(game, "TSC_060");
			Assert.Equal(gainsKeywords, sunfish.HasTaunt);
			Assert.Equal(gainsKeywords, sunfish.HasDivineShield);
		}
	}
}
