// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Attack and spell triggers, damage modifiers. Every check goes through Options() -> Game.Process().</summary>
	public class BloodboundImpTest
	{
		[Fact]
		public void BloodboundImp_AttackHurtsOwnHeroForTwo()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARLOCK);
			Minion imp = FixtureGameBuilder.PlayMinion(g, "SW_084");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Attack(g, imp, g.Player2.Hero);
			Assert.Equal(28, g.Player1.Hero.Health);
			Assert.Equal(28, g.Player2.Hero.Health);
		}

		[Fact]
		public void Magehunter_AttackingAMinionSilencesIt_AttackingHeroDoesNot()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion hunter = FixtureGameBuilder.PlayMinion(g, "SCH_276");
			Minion kobold = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Kobold);
			Assert.Equal(1, kobold.SpellPower);
			CardPlayTestHelper.Attack(g, hunter, kobold);
			Assert.True(kobold.IsSilenced);
			Assert.Equal(0, kobold.SpellPower);
			CardPlayTestHelper.PassRound(g);
			Minion second = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Kobold);
			CardPlayTestHelper.Attack(g, hunter, g.Player2.Hero);
			Assert.False(second.IsSilenced);
		}

		[Fact]
		public void WrathspikeBrute_AfterBeingAttackedDealsOneToAllEnemies()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			Minion brute = FixtureGameBuilder.PlayMinion(g, "CORE_BT_510");
			CardPlayTestHelper.EndTurn(g);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Attack(g, yeti, brute);
			Assert.Equal(2, brute.Health);          // 6 - 4 from the Yeti
			Assert.Equal(1, yeti.Health);           // 5 - 3 retaliation - 1 from the trigger
			Assert.Equal(2, croc.Health);           // 3 - 1
			Assert.Equal(29, g.Player2.Hero.Health);
			Assert.Equal(30, g.Player1.Hero.Health);
		}

		[Fact]
		public void RehgarEarthfury_GetsLightningBoltAfterItselfOrAnAdjacentMinionAttacks()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion rehgar = FixtureGameBuilder.PlayMinion(g, "CORE_CATA_004");
			Minion adjacent = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Raptor);
			Minion far = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Assert.Equal(new[] { rehgar, adjacent, far }, g.Player1.BoardZone.ToArray());
			rehgar.IsExhausted = false;
			CardPlayTestHelper.Attack(g, adjacent, g.Player2.Hero);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "CORE_EX1_238"));
			CardPlayTestHelper.Attack(g, far, g.Player2.Hero);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.HandZone, "CORE_EX1_238"));
			CardPlayTestHelper.Attack(g, rehgar, g.Player2.Hero);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "CORE_EX1_238"));
		}

		[Fact]
		public void LakeThresher_AlsoDamagesMinionsNextToTheTarget()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion thresher = FixtureGameBuilder.PlayMinion(g, "CORE_SCH_605");
			Minion a = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Senjin);
			Minion c = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Attack(g, thresher, b);
			Assert.Equal(1, a.Health);              // 5 - 4
			Assert.Equal(1, b.Health);
			Assert.Equal(1, c.Health);
		}

		[Fact]
		public void Lurker_AfterFriendlyMinionAttacksDealsOneToRandomEnemy_TwoIfZerg()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(g, "SC_009");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Assert.Equal(30, g.Player2.Hero.Health);
			CardPlayTestHelper.Attack(g, yeti, g.Player2.Hero);
			Assert.Equal(30 - 4 - 1, g.Player2.Hero.Health);
			Minion zergling = CardPlayTestHelper.Board(g.Player1, "SC_010");
			CardPlayTestHelper.Attack(g, zergling, g.Player2.Hero);
			Assert.Equal(30 - 4 - 1 - zergling.AttackDamage - 2, g.Player2.Hero.Health);
		}

		[Fact]
		public void VeteranWarmedic_HolySpellSummonsALifestealMedic_OtherSpellsDoNot()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(g, "CORE_BAR_878");
			CardPlayTestHelper.PlayFromHand(g, "AT_055", g.Player1.Hero);        // Flash Heal, Holy
			Minion medic = g.Player1.BoardZone.Last();
			Assert.Equal("BAR_878t", medic.Card.Id);
			Assert.Equal(2, medic.AttackDamage);
			Assert.Equal(2, medic.Health);
			Assert.True(medic.HasLifeSteal);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
			Assert.Equal(1, g.Player1.BoardZone.Count(m => m.Card.Id == "BAR_878t"));
		}

		[Fact]
		public void AnimatedMoonwell_GainsAttackEqualToSpellCost()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion well = FixtureGameBuilder.PlayMinion(g, "EDR_254");
			Assert.Equal(1, well.AttackDamage);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			Assert.Equal(1 + 4, well.AttackDamage);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
			Assert.Equal(1 + 4, well.AttackDamage);
		}

		[Fact]
		public void BayfinBodybuilder_SilencesAndDestroysMinionSummonedForOpponentOnOwnTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "VAC_531");
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, "VAC_421");
			Assert.DoesNotContain(g.Player2.BoardZone, m => m.Card.Id == "VAC_421t");
			Assert.Contains(g.Player2.GraveyardZone, m => m.Card.Id == "VAC_421t");
			Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == "VAC_421");
		}

		[Fact]
		public void BayfinBodybuilder_DoesNotTouchOwnSummons()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "VAC_531");
			Minion yeti = FixtureGameBuilder.PlayMinion(g, BoardAndWeaponFixture.Yeti);
			Assert.Equal(g.Player1, yeti.Controller);
			Assert.Contains(g.Player1.BoardZone, m => m.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		[Fact]
		public void MoargArtificer_MinionsTakeDoubleDamageFromSpellsOnly()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "BT_733");
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Frostbolt, yeti);
			Assert.Equal(5 - 6, yeti.Health);
		}

		[Fact]
		public void MoargArtificer_HeroesAndNonSpellDamageAreNotDoubled()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion artificer = FixtureGameBuilder.PlayMinion(g, "BT_733");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Frostbolt, g.Player2.Hero);
			Assert.Equal(27, g.Player2.Hero.Health);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Attack(g, artificer, yeti);
			Assert.Equal(3, yeti.Health);
		}

		[Fact]
		public void QuantumDestabilizer_TakesDoubleDamageFromAllSources()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion destabilizer = CardPlayTestHelper.Board(g.Player1, "TIME_060");
			Minion raptor = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Raptor);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.Attack(g, raptor, destabilizer);
			Assert.Equal(9 - 6, destabilizer.Health);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, destabilizer);
			Assert.Equal(3 - 2, destabilizer.Health);
		}

		[Fact]
		public void KeymasterAlabaster_CoreVersionCopiesOpponentDrawsForOne()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			FixtureGameBuilder.PlayMinion(g, "CORE_SCH_717");
			CardPlayTestHelper.Deck(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.EndTurn(g);
			Card drawn = g.Player2.HandZone.Last().Card;
			IPlayable copy = g.Player1.HandZone.Last();
			Assert.Equal(drawn.Id, copy.Card.Id);
			Assert.Equal(1, copy.Cost);
		}

		[Fact]
		public void SelflessProtector_CanBePlayedFromHand_AndTakesOneExtraDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame();
			Minion protector = FixtureGameBuilder.PlayMinion(g, "CATA_208");
			Assert.Contains(protector, g.Player1.BoardZone);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, protector);
			Assert.Equal(6 - 2, protector.Health);
		}
	}
}
