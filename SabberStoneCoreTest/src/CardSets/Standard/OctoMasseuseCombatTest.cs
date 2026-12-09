// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family D: combat, damage and death effects. Public path: Options() -> Game.Process(); explicit
	/// decks, empty hands, 10 mana, Wild format (shared NewGame fixture).
	/// </summary>
	public class OctoMasseuseCombatTest
	{
		private const string Yeti = "CS2_182";             // 4/5
		private const string Deathwing = "NEW1_030";       // 12/12, placed directly (no Battlecry)
		private const string Moonfire = "CS2_008";         // 1 damage
		private const string Frostbolt = "CS2_024";        // 3 damage
		private const string Fireball = "CS2_029";         // 6 damage
		private const string Hellfire = "CS2_062";         // 3 damage to all characters
		private const string WarAxe = "CS2_106";           // 3/2 weapon
		private const string Recruit = "CS2_101t";

		private static Game NewGame(CardClass p1 = CardClass.MAGE)
		{
			Game g = FixtureGameBuilder.NewGame(p1, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 10).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 10).ToArray());
			return g;
		}

		private static bool Dead(Minion m) => m.Zone is GraveyardZone;

		private static void PickEntity(Game g, IPlayable entity)
		{
			Controller c = g.CurrentPlayer;
			Assert.NotNull(c.Choice);
			Assert.Contains(entity.Id, c.Choice.Choices);
			Assert.True(g.Process(ChooseTask.Pick(c, entity.Id)));
		}

		// ---------------- VAC_936 Octo-masseuse ----------------

		[Fact]
		public void OctoMasseuse_DealsOctupleDamageToMinionsOnly()
		{
			Game g = NewGame();
			Minion octo = CardPlayTestHelper.Board(g.Player1, "VAC_936");
			Minion wing = CardPlayTestHelper.Board(g.Player2, Deathwing);
			CardPlayTestHelper.Attack(g, octo, wing);
			Assert.Equal(8, wing.Damage);

			CardPlayTestHelper.PassRound(g);
			Minion octo2 = CardPlayTestHelper.Board(g.Player1, "VAC_936");
			CardPlayTestHelper.Attack(g, octo2, g.Player2.Hero);
			Assert.Equal(1, g.Player2.Hero.Damage);
		}

		// ---------------- DED_503 Shadowblade Slinger ----------------

		[Fact]
		public void ShadowbladeSlinger_DealsTheDamageTakenThisTurnToAnEnemyMinion()
		{
			Game g = NewGame(CardClass.WARLOCK);
			Minion wing = CardPlayTestHelper.Board(g.Player2, Deathwing);
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(g, "DED_503", wing);
			Assert.Equal(6, wing.Damage);
		}

		[Fact]
		public void ShadowbladeSlinger_DamageFromTheOpponentsTurnDoesNotCount()
		{
			Game g = NewGame(CardClass.WARLOCK);
			Minion wing = CardPlayTestHelper.Board(g.Player2, Deathwing);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Fireball, g.Player1.Hero);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player1.Hero);
			CardPlayTestHelper.PlayFromHand(g, "DED_503", wing);
			Assert.Equal(1, wing.Damage);
		}

		// ---------------- AV_130 Legionnaire ----------------

		[Fact]
		public void Legionnaire_DeathrattleGivesMinionsInHandPlusTwoPlusTwo()
		{
			Game g = NewGame();
			Minion legion = CardPlayTestHelper.Board(g.Player1, "AV_130");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			IPlayable fireball = CardPlayTestHelper.Hand(g, Fireball);
			FixtureGameBuilder.Kill(g, legion);
			Assert.Equal(6, ((Minion)yeti).AttackDamage);
			Assert.Equal(7, ((Minion)yeti).Health);
			Assert.Equal(4, fireball.Cost);
		}

		// ---------------- YOD_026 Fiendish Servant ----------------

		[Fact]
		public void FiendishServant_DeathrattleGivesItsAttackToAFriendlyMinion()
		{
			Game g = NewGame(CardClass.WARLOCK);
			Minion servant = CardPlayTestHelper.Board(g.Player1, "YOD_026");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, Yeti);
			FixtureGameBuilder.Kill(g, servant);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.Equal(5, yeti.Health);
		}

		// ---------------- EDR_842 Defiled Spear ----------------

		[Fact]
		public void DefiledSpear_AfterTheHeroAttacksDealsItsAttackToAnotherEnemy()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			Minion wing = CardPlayTestHelper.Board(g.Player2, Deathwing);
			CardPlayTestHelper.PlayFromHand(g, "EDR_842");
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(2, g.Player2.Hero.Damage);
			Assert.Equal(2, wing.Damage);
		}

		// ---------------- REV_955 Stewart the Steward ----------------

		[Fact]
		public void StewartTheSteward_NextRecruitGetsPlusThreeAndTheDeathrattle()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion stewart = CardPlayTestHelper.Board(g.Player1, "REV_955");
			FixtureGameBuilder.Kill(g, stewart);
			CardPlayTestHelper.UseHeroPower(g);
			Minion first = g.Player1.BoardZone.Single(m => m.Card.Id == Recruit);
			Assert.Equal(4, first.AttackDamage);
			Assert.Equal(4, first.Health);

			FixtureGameBuilder.Kill(g, first);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g);
			Minion second = g.Player1.BoardZone.Single(m => m.Card.Id == Recruit);
			Assert.Equal(4, second.AttackDamage);
			Assert.Equal(4, second.Health);

			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.UseHeroPower(g);
			Minion third = g.Player1.BoardZone.Last(m => m.Card.Id == Recruit);
			Assert.Equal(1, third.AttackDamage);
		}

		// ---------------- RLK_572 Potionmaster Putricide ----------------

		[Fact]
		public void PotionmasterPutricide_AfterAnyMinionDiesAddsAConcoction()
		{
			Game g = NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Board(g.Player1, "RLK_572");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, Fireball, enemy);
			Assert.True(Dead(enemy));
			IPlayable first = g.Player1.HandZone.Single();
			Assert.StartsWith("RLK_570t", first.Card.Id);
			Assert.Equal("Concoction", first.Card.Name.Split(' ').Last());

			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			CardPlayTestHelper.PlayFromHand(g, Fireball, own);
			Assert.Equal("Mixed Concoction", g.Player1.HandZone.Single().Card.Name);
		}

		// ---------------- TID_713 Bubbler ----------------

		[Fact]
		public void Bubbler_ExactlyOneDamageDestroysIt()
		{
			Game g = NewGame();
			Minion popped = CardPlayTestHelper.Board(g.Player1, "TID_713");
			Minion kept = CardPlayTestHelper.Board(g.Player1, "TID_713");
			CardPlayTestHelper.PlayFromHand(g, Moonfire, popped);
			Assert.True(Dead(popped));
			CardPlayTestHelper.PlayFromHand(g, Frostbolt, kept);
			Assert.False(Dead(kept));
			Assert.Equal(3, kept.Damage);
		}

		// ---------------- TOY_101 Night Elf Huntress ----------------

		[Fact]
		public void NightElfHuntress_DealsThreeToThreeDifferentPickedEnemies()
		{
			Game g = NewGame();
			Minion a = CardPlayTestHelper.Board(g.Player2, Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player2, Yeti);
			Minion spared = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TOY_101");
			PickEntity(g, a);
			Assert.DoesNotContain(a.Id, g.Player1.Choice.Choices);
			PickEntity(g, g.Player2.Hero);
			PickEntity(g, b);
			Assert.Null(g.Player1.Choice);
			Assert.Equal(3, a.Damage);
			Assert.Equal(3, b.Damage);
			Assert.Equal(3, g.Player2.Hero.Damage);
			Assert.Equal(0, spared.Damage);
		}

		// ---------------- TSC_638 Piranha Swarmer ----------------

		[Fact]
		public void PiranhaSwarmer_GainsAttackWhenAnotherSwarmerIsSummoned()
		{
			Game g = NewGame();
			Minion first = CardPlayTestHelper.Board(g.Player1, "TSC_638");
			IPlayable second = CardPlayTestHelper.PlayFromHand(g, "TSC_638");
			Assert.Equal(2, first.AttackDamage);
			Assert.Equal(1, ((Minion)second).AttackDamage);
			CardPlayTestHelper.PlayFromHand(g, "TSC_638t");
			Assert.Equal(3, first.AttackDamage);
			Assert.Equal(2, ((Minion)second).AttackDamage);
		}

		// ---------------- AV_102 Popsicooler ----------------

		[Fact]
		public void Popsicooler_DeathrattleFreezesTwoEnemyMinions()
		{
			Game g = NewGame();
			Minion cooler = CardPlayTestHelper.Board(g.Player1, "AV_102");
			Minion a = CardPlayTestHelper.Board(g.Player2, Yeti);
			Minion b = CardPlayTestHelper.Board(g.Player2, Yeti);
			FixtureGameBuilder.Kill(g, cooler);
			Assert.True(a.IsFrozen);
			Assert.True(b.IsFrozen);
		}

		// ---------------- AV_269 Flanking Maneuver ----------------

		[Fact]
		public void FlankingManeuver_ReplacesTheDemonOnceIfItDiesThisTurn()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "AV_269");
			Minion first = g.Player1.BoardZone.Single();
			Assert.Equal("AV_269t", first.Card.Id);
			Assert.True(first.IsRush);
			FixtureGameBuilder.Kill(g, first);
			Minion second = g.Player1.BoardZone.Single();
			Assert.Equal("AV_269t", second.Card.Id);
			FixtureGameBuilder.Kill(g, second);
			Assert.Empty(g.Player1.BoardZone);
		}

		[Fact]
		public void FlankingManeuver_NoReplacementOnALaterTurn()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "AV_269");
			CardPlayTestHelper.PassRound(g);
			FixtureGameBuilder.Kill(g, g.Player1.BoardZone.Single());
			Assert.Empty(g.Player1.BoardZone);
		}

		// ---------------- BT_351 Battlefiend ----------------

		[Fact]
		public void Battlefiend_GainsAttackAfterTheHeroAttacks()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			Minion fiend = CardPlayTestHelper.Board(g.Player1, "BT_351");
			CardPlayTestHelper.PlayFromHand(g, WarAxe);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(2, fiend.AttackDamage);
			CardPlayTestHelper.Attack(g, fiend, g.Player2.Hero);
			Assert.Equal(2, fiend.AttackDamage);
		}

		// ---------------- DMF_224 Expendable Performers ----------------

		[Fact]
		public void ExpendablePerformers_IfAllSevenDieThisTurnSummonsSevenMore()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "DMF_224");
			Assert.Equal(7, g.Player1.BoardZone.Count(m => m.Card.Id == "BT_036t"));
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, Hellfire);
			Assert.Equal(7, g.Player1.BoardZone.Count(m => m.Card.Id == "BT_036t"));
			Assert.Equal(7, g.Player1.GraveyardZone.Count(p => p.Card.Id == "BT_036t"));
			g.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(g, Hellfire);
			Assert.Empty(g.Player1.BoardZone);
		}

		[Fact]
		public void ExpendablePerformers_NoReinforcementsWhileOneSurvives()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "DMF_224");
			Minion[] performers = g.Player1.BoardZone.ToArray();
			foreach (Minion m in performers.Skip(1))
			{
				g.Player1.UsedMana = 0;
				FixtureGameBuilder.Kill(g, m);
			}
			Assert.Single(g.Player1.BoardZone);
			CardPlayTestHelper.PassRound(g);
			FixtureGameBuilder.Kill(g, performers[0]);
			Assert.Empty(g.Player1.BoardZone);
		}

		// ---------------- TIME_871 Heir of Hereafter ----------------

		[Fact]
		public void HeirOfHereafter_GainsTwoTwoPerDamagedMinion()
		{
			Game g = NewGame(CardClass.WARRIOR);
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.Board(g.Player2, Yeti);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, own);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, enemy);
			var heir = (Minion)CardPlayTestHelper.PlayFromHand(g, "TIME_871");
			Assert.Equal(6, heir.AttackDamage);
			Assert.Equal(10, heir.Health);
		}

		// ---------------- BT_011 Libram of Justice ----------------

		[Fact]
		public void LibramOfJustice_EquipsOneFourAndSetsEnemyHealthToOne()
		{
			Game g = NewGame(CardClass.PALADIN);
			Minion wing = CardPlayTestHelper.Board(g.Player2, Deathwing);
			Minion own = CardPlayTestHelper.Board(g.Player1, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "BT_011");
			Assert.Equal("BT_011t", g.Player1.Hero.Weapon.Card.Id);
			Assert.Equal(1, g.Player1.Hero.Weapon.AttackDamage);
			Assert.Equal(4, g.Player1.Hero.Weapon.Durability);
			Assert.Equal(1, wing.Health);
			Assert.Equal(12, wing.AttackDamage);
			Assert.Equal(5, own.Health);
		}

		// ---------------- TSC_923 Bioluminescence ----------------

		[Fact]
		public void Bioluminescence_GivesFriendlyMinionsSpellDamage()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(g.Player1, Yeti);
			CardPlayTestHelper.Board(g.Player1, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TSC_923");
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			Assert.Equal(3, g.Player2.Hero.Damage);
		}

		/// <summary>
		/// Engine: Ankylodon's summoned Beasts attack on the opponent's turn; a Vicious Fledgling that hits the hero
		/// opens Adapt for a player who cannot answer it, so the pick is random and no choice stays open.
		/// The Beasts are random, so the scan looks for a seed that summons a Fledgling.
		/// </summary>
		[Fact]
		public void Ankylodon_FledglingAdaptOnTheOpponentsTurn_DoesNotLeaveAChoiceOpen()
		{
			for (int seed = 251952; seed < 251952 + 2000; seed++)
			{
				Game g = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, seed);
				Minion anky = CardPlayTestHelper.Board(g.Player2, "DINO_422");
				FixtureGameBuilder.Kill(g, anky);
				Minion fledgling = g.Player2.BoardZone.FirstOrDefault(m => m.Card.Id == "UNG_075");
				if (fledgling == null || fledgling.NumAttacksThisTurn == 0)
					continue;

				Assert.Same(g.Player1, g.CurrentPlayer);
				Assert.Null(g.Player2.Choice);
				Assert.Single(fledgling.AppliedEnchantments, e => e.Card.Id.StartsWith("UNG_999t"));
				return;
			}
			Assert.Fail("no seed summons an attacking Vicious Fledgling");
		}

		/// <summary>
		/// Engine: Crystal Core makes the hand's minions 4/4; a minion played Dormant (Slagmaw) loses that hand aura
		/// and board auras skip it, so it must keep its printed stats instead of dropping to 0/0. A minion that
		/// enters awake still gets 4/4 from the board aura.
		/// </summary>
		[Fact]
		public void CrystalCore_SlagmawPlayedDormant_KeepsItsStats()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(g, "UNG_067t1");
			var slagmaw = (Minion)CardPlayTestHelper.Hand(g, "WW_375");
			IPlayable yeti = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "GAME_005");
			Assert.Equal((4, 4), (slagmaw.AttackDamage, slagmaw.Health));

			CardPlayTestHelper.Play(g, slagmaw);
			Assert.Equal(1, slagmaw[GameTag.DORMANT]);
			Assert.False(slagmaw.IsDead);
			Assert.Equal((16, 16), (slagmaw.AttackDamage, slagmaw.Health));

			g.Player1.UsedMana = 0;
			CardPlayTestHelper.Play(g, yeti);
			Assert.Equal((4, 4), (((Minion)yeti).AttackDamage, ((Minion)yeti).Health));
		}

		/// <summary>
		/// Engine: Wakener of Souls resurrects a composed (Assemble) Deathrattle minion; its card is not in the card
		/// table, so the resurrection must use the card itself, not look it up by id.
		/// </summary>
		[Fact]
		public void WakenerOfSouls_ResurrectsAComposedDeathrattleMinion()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion composed = CompositionEffectsTest.Play(g, "END_026", "TIME_052", "JAIL_123");
			Assert.True(composed.Card.Deathrattle);
			FixtureGameBuilder.Kill(g, composed);
			while (g.Player1.Choice != null)
				CardPlayTestHelper.Pick(g, 0);

			Minion wakener = CardPlayTestHelper.Board(g.Player1, "GDB_468");
			FixtureGameBuilder.Kill(g, wakener);
			while (g.Player1.Choice != null)
				CardPlayTestHelper.Pick(g, 0);

			Minion raised = Assert.Single(g.Player1.BoardZone, m => m.Card == composed.Card);
			Assert.NotSame(composed, raised);
		}
	}
}
