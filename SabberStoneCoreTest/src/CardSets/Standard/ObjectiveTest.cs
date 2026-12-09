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
	/// an Objective (OBJECTIVE = 2311) lies in the secret zone, takes a slot and
	/// shows QUEST_PROGRESS until its last step, then goes to the graveyard (replays: DINO_405 4 plays, END_011 and
	/// BE_726 hundreds; ZONE=SECRET on play, REQ_SECRET_ZONE_CAP on END_011 with a full zone, two copies of END_011
	/// side by side). Every test drives Controller.Options() -> Game.Process().
	/// </summary>
	public class ObjectiveTest
	{
		private const string Aura = "END_011";            // Acceleration Aura (0): at the start of your turn, a temporary Mana Crystal. Lasts 3 turns
		private static readonly string[] Secrets = { "EX1_289", "EX1_287", "EX1_294", "EX1_295", "EX1_594" };
		// Expected from the printed duration in each card text. Keep this independent from
		// QUEST_PROGRESS_TOTAL so a metadata change cannot make the test accept itself.
		private static readonly Dictionary<string, int> ExpectedObjectiveTotals = new Dictionary<string, int>
		{
			["AV_268"] = 3, ["AV_344"] = 3, ["AV_360"] = 3, ["AV_400"] = 3,
			["AV_657"] = 3, ["AV_660"] = 3, ["AV_661"] = 3, ["AV_664"] = 3,
			["BE_005"] = 2, ["BE_085"] = 2, ["BE_090t1"] = 2, ["BE_090t2"] = 2,
			["BE_090t3"] = 2, ["BE_146"] = 3, ["BE_726"] = 2, ["CATA_480"] = 3,
			["END_011"] = 3, ["GDB_140"] = 3, ["JAIL_327"] = 3, ["LEG_TTN_908"] = 3,
			["TIME_009t1"] = 3, ["TIME_009t2"] = 3, ["TIME_700"] = 3, ["TTN_851"] = 2,
			["TTN_854"] = 2, ["VAC_922"] = 3, ["WW_341"] = 3
		};

		private static Game NewGame(CardClass p1 = CardClass.PALADIN, CardClass p2 = CardClass.PRIEST) => BoardAndWeaponFixture.NewGame(p1, p2);

		private static Spell PlayObjective(Game g, string id = Aura) => (Spell)CardPlayTestHelper.PlayFromHand(g, id);

		private static void Rounds(Game g, int n)
		{
			for (int i = 0; i < n; i++)
				CardPlayTestHelper.PassRound(g);
		}

		/// <summary>A real Secret placed in the zone of the controller (setup; the action under test goes through Options).</summary>
		private static void PutSecrets(Controller c, int n)
		{
			for (int i = 0; i < n; i++)
				Entity.FromCard(c, Cards.FromId(Secrets[i]), zone: c.SecretZone);
		}

		private static bool IsPlayable(Game g, IPlayable p) => CardPlayTestHelper.PlayOption(g, p) != null;

		// ---------------- the primitive ----------------

		[Fact]
		public void Objective_LiesInTheSecretZoneWithItsProgressUntilTheLastStep()
		{
			Game g = NewGame();
			Spell spell = PlayObjective(g);

			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			Assert.Same(spell, Assert.Single(g.Player1.SecretZone));
			Assert.DoesNotContain(spell, g.Player1.GraveyardZone);
			Assert.Equal((0, 3), (spell[GameTag.QUEST_PROGRESS], spell[GameTag.QUEST_PROGRESS_TOTAL]));

			for (int step = 1; step <= 2; step++)
			{
				Rounds(g, 1);   // the start of the next own turn
				Assert.Equal(Zone.SECRET, spell.Zone.Type);
				Assert.Equal((step, 3), (spell[GameTag.QUEST_PROGRESS], spell[GameTag.QUEST_PROGRESS_TOTAL]));
				Assert.Single(g.Player1.SecretZone);
			}

			Rounds(g, 1);
			Assert.Equal(Zone.GRAVEYARD, spell.Zone.Type);
			Assert.Contains(spell, g.Player1.GraveyardZone);
			Assert.Equal(3, spell[GameTag.QUEST_PROGRESS]);
			Assert.Empty(g.Player1.SecretZone);
			Assert.Empty(g.Player1.AppliedEnchantments ?? new List<Enchantment>());
		}

		[Fact]
		public void Objective_CopiesLieSideBySideAndCountSeparately()
		{
			Game g = NewGame();
			Spell first = PlayObjective(g);
			Rounds(g, 1);
			Spell second = PlayObjective(g);   // replay 0b562a08: two END_011, 1 step apart

			Assert.Equal(2, g.Player1.SecretZone.Count);
			Assert.Equal((1, 0), (first[GameTag.QUEST_PROGRESS], second[GameTag.QUEST_PROGRESS]));
			Rounds(g, 1);
			Assert.Equal((2, 1), (first[GameTag.QUEST_PROGRESS], second[GameTag.QUEST_PROGRESS]));
			Rounds(g, 1);
			Assert.Equal(Zone.GRAVEYARD, first.Zone.Type);
			Assert.Equal(Zone.SECRET, second.Zone.Type);
			Assert.Same(second, Assert.Single(g.Player1.SecretZone));
			Rounds(g, 1);
			Assert.Equal(Zone.GRAVEYARD, second.Zone.Type);
			Assert.Equal(3, second[GameTag.QUEST_PROGRESS]);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void Objective_TakesAFifthSlot_AndFreesItWithTheLastStep()
		{
			Game g = NewGame(CardClass.MAGE);
			PutSecrets(g.Player1, 4);
			IPlayable objective = CardPlayTestHelper.Hand(g, Aura);
			Assert.True(IsPlayable(g, objective));

			CardPlayTestHelper.Play(g, objective);
			Assert.Equal(5, g.Player1.SecretZone.Count);
			Assert.True(g.Player1.SecretZone.IsFull);
			Assert.False(IsPlayable(g, CardPlayTestHelper.Hand(g, "TIME_700")));   // another Objective
			Assert.False(IsPlayable(g, CardPlayTestHelper.Hand(g, Secrets[4])));   // a sixth Secret

			Rounds(g, 3);
			Assert.Equal(4, g.Player1.SecretZone.Count);
			Assert.False(g.Player1.SecretZone.IsFull);
			Assert.True(IsPlayable(g, CardPlayTestHelper.Hand(g, Secrets[4])));
		}

		[Fact]
		public void Objective_CannotBePlayedWithFiveSecrets()
		{
			Game g = NewGame(CardClass.MAGE);
			PutSecrets(g.Player1, 5);
			IPlayable objective = CardPlayTestHelper.Hand(g, Aura);

			Assert.False(IsPlayable(g, objective));   // replays: REQ_SECRET_ZONE_CAP
			Assert.Contains(objective, g.Player1.HandZone);
		}

		[Fact]
		public void Objective_AFifthSecretMakesRoomForNothingElse()
		{
			Game g = NewGame(CardClass.MAGE);
			PutSecrets(g.Player1, 4);
			CardPlayTestHelper.PlayFromHand(g, Secrets[4]);   // a real Secret takes the fifth slot

			Assert.False(IsPlayable(g, CardPlayTestHelper.Hand(g, Aura)));
		}

		[Fact]
		public void Objective_FlareDestroysTheSecretsAndLeavesTheObjective()
		{
			Game g = NewGame(CardClass.PALADIN, CardClass.HUNTER);
			Spell objective = PlayObjective(g);
			PutSecrets(g.Player1, 1);
			CardPlayTestHelper.EndTurn(g);

			CardPlayTestHelper.PlayFromHand(g, "EX1_544");   // Flare: destroy all enemy Secrets

			Assert.Same(objective, Assert.Single(g.Player1.SecretZone));
			Assert.Equal(Zone.SECRET, objective.Zone.Type);
			Assert.Equal(1, g.Player1.GraveyardZone.Count(p => p.Card.Id == Secrets[0]));
		}

		[Fact]
		public void Objective_EaterOfSecretsCountsOnlyTheSecrets()
		{
			Game g = NewGame(CardClass.PALADIN, CardClass.PRIEST);
			PlayObjective(g);
			PutSecrets(g.Player1, 2);
			CardPlayTestHelper.EndTurn(g);

			var eater = (Minion)CardPlayTestHelper.PlayFromHand(g, "OG_254");   // 2/4, +1/+1 for each Secret it destroys

			Assert.Equal((4, 6), (eater.AttackDamage, eater.Health));
			Assert.Equal(Aura, Assert.Single(g.Player1.SecretZone).Card.Id);
		}

		[Fact]
		public void Objective_IsNotASecretForChattyBartender()
		{
			Game g = NewGame();
			CardPlayTestHelper.Board(g.Player1, "REV_513");   // at the end of your turn, if you control a Secret, 2 damage to all enemies
			PlayObjective(g);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);

			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(5, enemy.Health);
			Assert.Equal(30, g.Player2.Hero.Health);

			CardPlayTestHelper.EndTurn(g);
			PutSecrets(g.Player1, 1);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(3, enemy.Health);
			Assert.Equal(28, g.Player2.Hero.Health);
		}

		[Fact]
		public void Objective_TheCloneKeepsTheSpellInTheZoneAndFinishesApart()
		{
			Game g = NewGame();
			Spell spell = PlayObjective(g);
			Rounds(g, 1);

			Game clone = g.Clone(resetRandomSeed: false);
			Spell copy = Assert.IsType<Spell>(Assert.Single(clone.Player1.SecretZone));
			Assert.Equal(spell.Id, copy.Id);
			Assert.Equal((1, 3), (copy[GameTag.QUEST_PROGRESS], copy[GameTag.QUEST_PROGRESS_TOTAL]));

			Rounds(clone, 2);
			Assert.Equal(Zone.GRAVEYARD, copy.Zone.Type);
			Assert.Equal(3, copy[GameTag.QUEST_PROGRESS]);
			Assert.Empty(clone.Player1.SecretZone);
			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			Assert.Equal(1, spell[GameTag.QUEST_PROGRESS]);
			Assert.Single(g.Player1.SecretZone);
		}

		// ---------------- DINO_405 Hatching Ceremony, the full cycle ----------------

		[Fact]
		public void HatchingCeremony_LiesInTheSecretZoneUntilTheSecondOwnTurnEnds()
		{
			Game g = NewGame();
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Spell spell = PlayObjective(g, "DINO_405");
			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			Assert.Equal((0, 2), (spell[GameTag.QUEST_PROGRESS], spell[GameTag.QUEST_PROGRESS_TOTAL]));

			CardPlayTestHelper.EndTurn(g);                                    // the end of the play turn: the first step
			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			Assert.Equal(1, spell[GameTag.QUEST_PROGRESS]);
			Assert.Equal((4, 5), (yeti.AttackDamage, yeti.Health));

			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			Assert.Equal(1, spell[GameTag.QUEST_PROGRESS]);
			Assert.Single(g.Player1.SecretZone);

			CardPlayTestHelper.EndTurn(g);                                    // the end of the next own turn: the last step
			Assert.Equal(Zone.GRAVEYARD, spell.Zone.Type);
			Assert.Equal(2, spell[GameTag.QUEST_PROGRESS]);
			Assert.Empty(g.Player1.SecretZone);
			Assert.Equal((6, 7), (yeti.AttackDamage, yeti.Health));
		}

		// ---------------- Objectives that a card creates ----------------

		[Fact]
		public void ScenicVista_MistahVistahPutsItInTheSecretZone()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "VAC_519");
			Spell vista = Assert.IsType<Spell>(Assert.Single(g.Player1.SecretZone));
			Assert.Equal("VAC_519t3", vista.Card.Id);
			Assert.Equal((0, 3), (vista[GameTag.QUEST_PROGRESS], vista[GameTag.QUEST_PROGRESS_TOTAL]));

			Rounds(g, 2);
			Assert.Equal((2, 3), (vista[GameTag.QUEST_PROGRESS], vista[GameTag.QUEST_PROGRESS_TOTAL]));
			Rounds(g, 1);
			Assert.Equal(Zone.GRAVEYARD, vista.Zone.Type);
			Assert.Equal(3, vista[GameTag.QUEST_PROGRESS]);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void ScenicVista_NeedsAFreeSlot()
		{
			Game g = NewGame(CardClass.MAGE);
			PutSecrets(g.Player1, 5);
			CardPlayTestHelper.PlayFromHand(g, "VAC_519");

			Assert.Equal(5, g.Player1.SecretZone.Count);
			Assert.DoesNotContain(g.Player1.SecretZone, p => p.Card.Id == "VAC_519t3");
		}

		[Fact]
		public void UrsolsAura_LiesInTheSecretZoneForThreeTurns()
		{
			Game g = NewGame();
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(g, "EDR_259");
			Spell aura = Assert.IsType<Spell>(Assert.Single(g.Player1.SecretZone));
			Assert.Equal("EDR_259e1", aura.Card.Id);
			Assert.Equal((0, 3), (aura[GameTag.QUEST_PROGRESS], aura[GameTag.QUEST_PROGRESS_TOTAL]));

			Rounds(g, 3);
			Assert.Equal(Zone.GRAVEYARD, aura.Zone.Type);
			Assert.Equal(3, aura[GameTag.QUEST_PROGRESS]);
			Assert.Empty(g.Player1.SecretZone);
		}

		[Theory]
		[InlineData("CAP_405tb2", 1)]   // Grueling Trial: the effects at the start of the next own turn
		[InlineData("CAP_405tb3", 4)]   // Unending Trial: replay 1010f39a, played on turn 9, steps on 11, 13, 15, the effects on 17
		public void ShamTrial_LiesInTheSecretZoneUntilItsEffectsHappen(string id, int total)
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			IPlayable trial = CardPlayTestHelper.Hand(g, id);
			trial[GameTag.MODULAR_ENTITY_PART_1] = Cards.FromId("CAP_405t8").AssetId;   // Swill
			trial[GameTag.MODULAR_ENTITY_PART_2] = Cards.FromId("CAP_405t9").AssetId;   // Tonic
			CardPlayTestHelper.Play(g, trial);
			Assert.Equal(Zone.SECRET, trial.Zone.Type);
			Assert.Equal((0, total), (trial[GameTag.QUEST_PROGRESS], trial[GameTag.QUEST_PROGRESS_TOTAL]));

			for (int step = 1; step < total; step++)
			{
				CardPlayTestHelper.PassRound(g);
				Assert.Equal(Zone.SECRET, trial.Zone.Type);
				Assert.Equal(step, trial[GameTag.QUEST_PROGRESS]);
				Assert.Empty(g.Player1.BoardZone);
			}
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(Zone.GRAVEYARD, trial.Zone.Type);
			Assert.Equal(total, trial[GameTag.QUEST_PROGRESS]);
			Assert.Equal("CORE_LOOT_368", Assert.Single(g.Player1.BoardZone).Card.Id);   // the Voidlord of Swill and Tonic
			Assert.Empty(g.Player1.SecretZone);
		}

		[Fact]
		public void LoveEverlasting_LiesInTheSecretZoneAndLeavesAtTheEndOfATurnWithoutSpells()
		{
			// ETC_335 has no turn counter; the replays show QUEST_PROGRESS 0 when it goes to the graveyard
			Game g = NewGame();
			Spell spell = PlayObjective(g, "ETC_335");
			Assert.Equal(Zone.SECRET, spell.Zone.Type);

			CardPlayTestHelper.EndTurn(g);   // a spell (this one) was played this turn
			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);   // no spell this turn
			Assert.Equal(Zone.GRAVEYARD, spell.Zone.Type);
			Assert.Equal(0, spell[GameTag.QUEST_PROGRESS]);
			Assert.Empty(g.Player1.SecretZone);
		}

		// ---------------- every Objective card ----------------

		[Fact]
		public void TheObjectiveCardsOfTheEngineAreTheOnesTheseTestsCover()
		{
			// a new Objective in the card pool has to get a test here: played cards below, created ones above
			string[] covered =
			{
				"AV_147", "AV_268", "AV_290", "AV_344", "AV_360", "AV_400", "AV_657", "AV_660", "AV_661", "AV_664",
				"BE_005", "BE_085", "BE_090t1", "BE_090t2", "BE_090t3", "BE_146", "BE_726",
				"CAP_405tb2", "CAP_405tb3", "CAP_405tb3b", "CATA_480", "DINO_405", "EDR_259e1", "END_011", "ETC_335",
				"GDB_124t", "GDB_140", "JAIL_327", "LEG_TTN_908", "SC_011", "TIME_009t1", "TIME_009t2", "TIME_700", "TLC_232", "TLC_466", "TOY_808", "TTN_851", "TTN_854", "VAC_519t3", "VAC_922", "WW_341"
			};
			string[] all = Cards.All.Where(c => c.IsObjective && c.Type == CardType.SPELL).Select(c => c.Id).OrderBy(id => id, System.StringComparer.Ordinal).ToArray();

			Assert.Equal(covered, all);
		}

		/// <summary>Objective spells that a player casts from hand, with their counter (QUEST_PROGRESS_TOTAL of the card).</summary>
		public static IEnumerable<object[]> Played => new[]
		{
			"AV_268", "AV_344", "AV_360", "AV_400", "AV_657", "AV_660", "AV_661", "AV_664",
			"BE_005", "BE_085", "BE_090t1", "BE_090t2", "BE_090t3", "BE_146", "BE_726",
			"CATA_480", "END_011", "GDB_140", "JAIL_327", "LEG_TTN_908", "TIME_009t1", "TIME_009t2", "TIME_700", "TTN_851", "TTN_854", "VAC_922", "WW_341"
		}.Select(id => new object[] { id });

		[Theory]
		[MemberData(nameof(Played))]
		public void EveryObjective_LiesInTheSecretZoneAndEndsInTheGraveyardAtItsTotal(string id)
		{
			Game g = NewGame();
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Wisp, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(BoardAndWeaponFixture.Wisp, 20).ToArray());
			Assert.True(ExpectedObjectiveTotals.TryGetValue(id, out int total), id);
			Assert.Equal(total, Cards.FromId(id)[GameTag.QUEST_PROGRESS_TOTAL]);

			Spell spell = PlayObjective(g, id);
			Assert.Equal(Zone.SECRET, spell.Zone.Type);
			Assert.Contains(spell, g.Player1.SecretZone);
			Assert.Equal((0, total), (spell[GameTag.QUEST_PROGRESS], spell[GameTag.QUEST_PROGRESS_TOTAL]));

			for (int progress = 1; progress <= total; progress++)
			{
				CardPlayTestHelper.EndTurn(g);
				if (g.Player1.Choice != null)
					CardPlayTestHelper.Pick(g);
				CardPlayTestHelper.EndTurn(g);
				if (g.Player1.Choice != null)
					CardPlayTestHelper.Pick(g);

				Assert.Equal(progress, spell[GameTag.QUEST_PROGRESS]);
				Assert.Equal(progress < total ? Zone.SECRET : Zone.GRAVEYARD, spell.Zone.Type);
			}

			Assert.Equal(Zone.GRAVEYARD, spell.Zone.Type);
			Assert.Equal(total, spell[GameTag.QUEST_PROGRESS]);
			Assert.DoesNotContain(spell, g.Player1.SecretZone);
		}
	}
}
