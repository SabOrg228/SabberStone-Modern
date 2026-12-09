// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// the five Excavate cards. Excavate itself (tiers, pools, class rewards) is pinned by
	/// ExcavateFoundationTest; here the cards must call it at the right moment, from the public path.
	/// Includes the nine treasures whose effects are now implemented.
	/// </summary>
	public class ExcavateTest
	{
		private static readonly string[] Tier1 =
			{ "WW_001t", "WW_001t2", "WW_001t3", "WW_001t4", "WW_001t18", "DEEP_999t1" };
		private static readonly string[] Tier2 =
			{ "WW_001t5", "WW_001t7", "WW_001t8", "WW_001t9", "WW_001t16", "DEEP_999t2" };

		private static IPlayable Treasure(Game game, int index = 0) => game.Player1.HandZone.ToList()[index];

		// ---------------- WW_002 Burrow Buster ----------------

		[Fact]
		public void BurrowBuster_Stats_AndRush()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion buster = FixtureGameBuilder.PlayMinion(game, "WW_002");
			Assert.Equal(6, buster.AttackDamage);
			Assert.Equal(5, buster.Health);
			Assert.True(buster.IsRush);
			Assert.True(buster.Card.IsRace(Race.MECHANICAL));
		}

		[Fact]
		public void BurrowBuster_Battlecry_AddsATierOneTreasure_FromThisCard()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion buster = FixtureGameBuilder.PlayMinion(game, "WW_002");
			Assert.Single(game.Player1.HandZone);
			IPlayable treasure = Treasure(game);
			Assert.Contains(treasure.Card.Id, Tier1);
			Assert.Equal(buster.Id, treasure[GameTag.CREATOR]);
			Assert.Equal(1, ExcavateMechanics.Total(game.Player1));
			Assert.Equal(1, ExcavateMechanics.Progress(game.Player1));
		}

		[Fact]
		public void BurrowBuster_SecondExcavate_IsTierTwo()
		{
			Game game = MinionPlayFixture.NewGame();
			FixtureGameBuilder.PlayMinion(game, "WW_002");
			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, "WW_002");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Contains(Treasure(game, 1).Card.Id, Tier2);
			Assert.Equal(2, ExcavateMechanics.Total(game.Player1));
		}

		// ---------------- WW_442 Mo'arg Drillfist ----------------

		[Fact]
		public void MoargDrillfist_Stats_NoExcavateOnPlay()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion drillfist = FixtureGameBuilder.PlayMinion(game, "WW_442");
			Assert.Equal(4, drillfist.AttackDamage);
			Assert.Equal(5, drillfist.Health);
			Assert.True(drillfist.HasTaunt);
			Assert.True(drillfist.Card.IsRace(Race.DEMON));
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(0, ExcavateMechanics.Total(game.Player1));
		}

		[Fact]
		public void MoargDrillfist_Deathrattle_Excavates()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion drillfist = FixtureGameBuilder.PlayMinion(game, "WW_442");
			FixtureGameBuilder.Kill(game, drillfist);
			Assert.Single(game.Player1.HandZone);
			Assert.Contains(Treasure(game).Card.Id, Tier1);
			Assert.Equal(drillfist.Id, Treasure(game)[GameTag.CREATOR]);
		}

		[Fact]
		public void MoargDrillfist_EnemyDeathrattle_ExcavatesForItsOwner()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "WW_442");
			CardPlayTestHelper.PlayFromHand(game, "EX1_161", enemy);   // Naturalize
			Assert.DoesNotContain(game.Player1.HandZone, p => Tier1.Contains(p.Card.Id));
			Assert.Single(game.Player2.HandZone, p => Tier1.Contains(p.Card.Id));
		}

		[Fact]
		public void MoargDrillfist_Silenced_NoExcavate()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion drillfist = FixtureGameBuilder.PlayMinion(game, "WW_442");
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", drillfist);
			FixtureGameBuilder.Kill(game, drillfist);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- WW_009 Cryopreservation ----------------

		[Fact]
		public void Cryopreservation_FreezesAnEnemyMinion_AndExcavates()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.PlayFromHand(game, "WW_009", enemy);
			Assert.True(enemy.IsFrozen);
			Assert.Single(game.Player1.HandZone);
			Assert.Contains(Treasure(game).Card.Id, Tier1);
			Assert.Equal(spell.Id, Treasure(game)[GameTag.CREATOR]);
		}

		[Fact]
		public void Cryopreservation_CanFreezeTheEnemyHero()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "WW_009", game.Player2.Hero);
			Assert.True(game.Player2.Hero.IsFrozen);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void Cryopreservation_FriendlyTargets_AreNotLegal()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "WW_009");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, mine));
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, game.Player1.Hero));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, game.Player2.Hero));
		}

		// ---------------- WW_352 Reap What You Sow ----------------

		[Fact]
		public void ReapWhatYouSow_Deals3_AndExcavates()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_352", enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Single(game.Player1.HandZone);
			Assert.Contains(Treasure(game).Card.Id, Tier1);
		}

		[Fact]
		public void ReapWhatYouSow_AnyCharacter_Hero()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "WW_352", game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void ReapWhatYouSow_FriendlyMinion_IsALegalTarget()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_352", mine);
			Assert.Equal(3, mine.Damage);
		}

		[Fact]
		public void ReapWhatYouSow_BenefitsFromSpellDamage()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, "CS2_142");   // Kobold Geomancer, Spell Damage +1
			CardPlayTestHelper.PlayFromHand(game, "WW_352", enemy);
			Assert.Equal(4, enemy.Damage);
		}

		// ---------------- WW_378 Smokestack ----------------

		[Fact]
		public void Smokestack_KillsAOneHealthMinion_Excavates()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);   // 2/1
			CardPlayTestHelper.PlayFromHand(game, "WW_378", raider);
			Assert.True(raider.Zone is GraveyardZone);
			Assert.Single(game.Player1.HandZone);
			Assert.Contains(Treasure(game).Card.Id, Tier1);
		}

		[Fact]
		public void Smokestack_MinionSurvives_NoExcavate()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_378", yeti);
			Assert.Equal(1, yeti.Damage);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(0, ExcavateMechanics.Total(game.Player1));
		}

		[Fact]
		public void Smokestack_OnlyMinionsAreTargets()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable spell = CardPlayTestHelper.Hand(game, "WW_378");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, game.Player2.Hero));
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, game.Player1.Hero));
		}

		[Fact]
		public void Smokestack_FriendlyMinion_IsALegalTarget()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion raider = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "WW_378", raider);
			Assert.True(raider.Zone is GraveyardZone);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void Smokestack_DamageAbsorbedByDivineShield_NoExcavate()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion shielded = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			shielded.HasDivineShield = true;
			CardPlayTestHelper.PlayFromHand(game, "WW_378", shielded);
			Assert.False(shielded.HasDivineShield);
			Assert.True(shielded.Zone is BoardZone);
			Assert.Empty(game.Player1.HandZone);
		}

		// ---------------- the three tiers are advanced by these cards like by WW_001 ----------------

		[Fact]
		public void FourExcavates_WalkTheTiers_AndEndOnTheClassReward()
		{
			Game game = MinionPlayFixture.NewGame(CardClass.MAGE);
			for (int i = 0; i < 4; i++)
			{
				game.Player1.UsedMana = 0;
				CardPlayTestHelper.PlayFromHand(game, "WW_352", game.Player2.Hero);
			}
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Contains(Treasure(game, 0).Card.Id, Tier1);
			Assert.Contains(Treasure(game, 1).Card.Id, Tier2);
			Assert.Equal(Rarity.EPIC, Treasure(game, 2).Card.Rarity);
			Assert.Equal("WW_001t24", Treasure(game, 3).Card.Id);
			Assert.Equal(0, ExcavateMechanics.Progress(game.Player1));
		}
	}
}
