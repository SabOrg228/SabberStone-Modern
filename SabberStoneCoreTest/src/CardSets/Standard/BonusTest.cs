// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Helpers for the Bonus Effect keyword: the eight keywords of the pool (order of the WW_810 Chameleons).</summary>
	internal static class C65Bonus
	{
		internal static readonly string[] Names =
			{ "DivineShield", "Taunt", "Rush", "Windfury", "Elusive", "Poisonous", "Lifesteal", "Reborn" };

		/// <summary>The Bonus Effects a minion has right now (indexes into <see cref="Names"/>).</summary>
		internal static List<int> Effects(Minion m)
		{
			bool[] has =
			{
				m.HasDivineShield, m.HasTaunt, m.IsRush, m.HasWindfury,
				m.CantBeTargetedBySpells, m.Poisonous, m.HasLifeSteal, m[GameTag.REBORN] > 0
			};
			return Enumerable.Range(0, has.Length).Where(i => has[i]).ToList();
		}

		/// <summary>Plays a minion through the public path.</summary>
		internal static Minion Play(Game game, string id) => FixtureGameBuilder.PlayMinion(game, id);

		/// <summary>Plays a minion after refilling the mana (a setup of many plays must not run out of it).</summary>
		internal static Minion PlayFresh(Game game, string id)
		{
			RefreshMana(game);
			return Play(game, id);
		}

		/// <summary>
		/// Kills a minion that spells may not target (Elusive): lethal damage is set up, the next spell (Moonfire on the
		/// enemy hero) runs the death processing.
		/// </summary>
		internal static void Slay(Game game, Minion minion)
		{
			minion.Damage += minion.Health;
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			Assert.True(minion.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
		}

		internal static void RefreshMana(Game game) => game.CurrentPlayer.UsedMana = 0;
	}

	/// <summary>
	/// Bonus Effect. A Bonus Effect is one of eight keywords (Divine Shield, Taunt, Rush, Windfury,
	/// Elusive, Poisonous, Lifesteal, Reborn) given as plain tags, no enchantment (replays: a TAG_CHANGE on the minion).
	/// A pick may repeat a keyword the minion already has; "N Bonus Effects" are N different ones.
	/// </summary>
	public class BonusTest
	{
		// ---------------- GDB_321 Mutating Lifeform ----------------

		[Fact]
		public void MutatingLifeform_Stats_AndNoEffectAtFirst()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion life = C65Bonus.Play(game, "GDB_321");
			Assert.Equal(3, life.AttackDamage);
			Assert.Equal(8, life.Health);
			Assert.Empty(C65Bonus.Effects(life));
		}

		[Fact]
		public void MutatingLifeform_SurvivesDamage_GainsOneBonusEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion life = C65Bonus.Play(game, "GDB_321");
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, life);
			Assert.Single(C65Bonus.Effects(life));
		}

		[Fact]
		public void MutatingLifeform_EveryHit_Repeats()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion life = C65Bonus.Play(game, "GDB_321");
			for (int i = 0; i < 7; i++)
			{
				// Clear the previous keyword so picking that same keyword again is observable.
				ClearBonusEffects(life);
				CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, life);
				Assert.Equal(i + 1, life.Damage);
				Assert.Single(C65Bonus.Effects(life));
			}
		}

		private static void ClearBonusEffects(Minion minion)
		{
			minion.HasDivineShield = false;
			minion.HasTaunt = false;
			minion.IsRush = false;
			minion.HasWindfury = false;
			minion.CantBeTargetedBySpells = false;
			minion.Poisonous = false;
			minion.HasLifeSteal = false;
			minion[GameTag.REBORN] = 0;
		}

		[Fact]
		public void MutatingLifeform_FatalDamage_NoEffect_NoReborn()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion life = C65Bonus.Play(game, "GDB_321");
			life.Damage = 7;
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, life);
			Assert.True(life.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void MutatingLifeform_OtherMinionsDamage_NoEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion life = C65Bonus.Play(game, "GDB_321");
			Minion other = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, other);
			Assert.Empty(C65Bonus.Effects(life));
		}

		[Fact]
		public void MutatingLifeform_SilenceRemovesTheEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion life = C65Bonus.Play(game, "GDB_321");
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, life);
			Assert.NotEmpty(C65Bonus.Effects(life));
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", life);
			Assert.Empty(C65Bonus.Effects(life));
		}

		// ---------------- EDR_849 Dreambound Raptor ----------------

		[Fact]
		public void DreamboundRaptor_Stats()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion raptor = C65Bonus.Play(game, "EDR_849");
			Assert.Equal(2, raptor.AttackDamage);
			Assert.Equal(1, raptor.Health);
			Assert.True(raptor.Card.IsRace(Race.BEAST));
		}

		[Fact]
		public void DreamboundRaptor_AfterYouPlayAMinion_ItGetsOneBonusEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EDR_849");
			Minion yeti = C65Bonus.Play(game, MinionPlayFixture.Yeti);
			Assert.Single(C65Bonus.Effects(yeti));
		}

		[Fact]
		public void DreamboundRaptor_OnlyTheFirstBuffsTheSecond()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion raptor = C65Bonus.Play(game, "EDR_849");
			Assert.Empty(C65Bonus.Effects(raptor));
			Minion second = C65Bonus.Play(game, "EDR_849");
			Assert.Single(C65Bonus.Effects(second));
			Assert.Empty(C65Bonus.Effects(raptor));
		}

		[Fact]
		public void DreamboundRaptor_Spell_NoEffect_AndEnemyMinion_NoEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion raptor = CardPlayTestHelper.Board(game.Player1, "EDR_849");
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, mine);
			Assert.Empty(C65Bonus.Effects(mine));

			CardPlayTestHelper.EndTurn(game);
			Minion theirs = C65Bonus.Play(game, MinionPlayFixture.Yeti);
			Assert.Empty(C65Bonus.Effects(theirs));
			Assert.Empty(C65Bonus.Effects(raptor));
		}

		[Fact]
		public void DreamboundRaptor_EachPlay_GetsItsOwnEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "EDR_849");
			var seen = new HashSet<int>();
			for (int i = 0; i < 6; i++)
			{
				Minion m = C65Bonus.Play(game, MinionPlayFixture.Raider);
				Assert.Single(C65Bonus.Effects(m));
				seen.UnionWith(C65Bonus.Effects(m));
				game.Player1.BoardZone.Remove(m);
			}
			Assert.True(seen.Count >= 2);
		}

		// ---------------- TOY_350 Painted Canvasaur ----------------

		[Fact]
		public void PaintedCanvasaur_Battlecry_EachOtherFriendlyBeast_GetsOneBonusEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion beastA = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			Minion beastB = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			Minion notBeast = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion enemyBeast = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Croc);

			Minion canvasaur = C65Bonus.Play(game, "TOY_350");

			Assert.Equal(3, canvasaur.AttackDamage);
			Assert.Equal(2, canvasaur.Health);
			Assert.Single(C65Bonus.Effects(beastA));
			Assert.Single(C65Bonus.Effects(beastB));
			Assert.Empty(C65Bonus.Effects(notBeast));
			Assert.Empty(C65Bonus.Effects(enemyBeast));
			Assert.Empty(C65Bonus.Effects(canvasaur));
		}

		[Fact]
		public void PaintedCanvasaur_NoOtherBeast_Nothing()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion notBeast = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			C65Bonus.Play(game, "TOY_350");
			Assert.Empty(C65Bonus.Effects(notBeast));
		}

		[Fact]
		public void PaintedCanvasaur_EffectsAreRolledPerBeast()
		{
			Game game = MinionPlayFixture.NewGame();
			var beasts = new List<Minion>();
			for (int i = 0; i < 6; i++)
				beasts.Add(CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc));
			C65Bonus.Play(game, "TOY_350");
			Assert.All(beasts, b => Assert.Single(C65Bonus.Effects(b)));
			Assert.True(beasts.Select(b => C65Bonus.Effects(b)[0]).Distinct().Count() >= 2);
		}

		// ---------------- TLC_444 Story of Galvadon ----------------

		[Fact]
		public void StoryOfGalvadon_GivesThreeDifferentBonusEffects()
		{
			Game game = MinionPlayFixture.NewGame();
			for (int i = 0; i < 6; i++)
			{
				C65Bonus.RefreshMana(game);
				Minion target = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
				CardPlayTestHelper.PlayFromHand(game, "TLC_444", target);
				Assert.Equal(3, C65Bonus.Effects(target).Count);
				game.Player1.BoardZone.Remove(target);
			}
		}

		[Fact]
		public void StoryOfGalvadon_CanTargetAnEnemyMinion()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "TLC_444", enemy);
			Assert.Equal(3, C65Bonus.Effects(enemy).Count);
		}

		[Fact]
		public void StoryOfGalvadon_TargetWithTaunt_KeepsIt_AndGetsThreeMore()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion shield = CardPlayTestHelper.Board(game.Player1, "CS2_179");   // Sen'jin Shieldmasta, Taunt
			CardPlayTestHelper.PlayFromHand(game, "TLC_444", shield);
			Assert.Contains(1, C65Bonus.Effects(shield));
			Assert.InRange(C65Bonus.Effects(shield).Count, 3, 4);
		}

		[Fact]
		public void StoryOfGalvadon_HeroIsNotATarget()
		{
			Game game = MinionPlayFixture.NewGame();
			IPlayable spell = CardPlayTestHelper.Hand(game, "TLC_444");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, game.Player1.Hero));
		}

		// ---------------- TLC_465 Stranglevine ----------------

		[Fact]
		public void Stranglevine_Deathrattle_GivesARandomFriendlyMinionAnEffectAndTheDeathrattle()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion vine = C65Bonus.Play(game, "TLC_465");
			Assert.Equal(3, vine.AttackDamage);
			Assert.Equal(2, vine.Health);
			Minion friend = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);

			FixtureGameBuilder.Kill(game, vine);

			Assert.Single(C65Bonus.Effects(friend));
			Assert.True(LocationAndEnchantFixture.HasEnchantment(friend, "TLC_465e"));
			Assert.Empty(C65Bonus.Effects(enemy));
		}

		[Fact]
		public void Stranglevine_PassedOnDeathrattle_FiresAgain_OnTheNextMinion()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion vine = C65Bonus.Play(game, "TLC_465");
			Minion first = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);

			FixtureGameBuilder.Kill(game, vine);
			Minion holder = LocationAndEnchantFixture.HasEnchantment(first, "TLC_465e") ? first : second;
			Minion other = holder == first ? second : first;
			Assert.True(LocationAndEnchantFixture.HasEnchantment(holder, "TLC_465e"));
			Assert.False(LocationAndEnchantFixture.HasEnchantment(other, "TLC_465e"));

			C65Bonus.Slay(game, holder);
			Assert.True(LocationAndEnchantFixture.HasEnchantment(other, "TLC_465e"));
			Assert.NotEmpty(C65Bonus.Effects(other));
		}

		[Fact]
		public void Stranglevine_NoFriendlyMinion_NothingHappens()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion vine = C65Bonus.Play(game, "TLC_465");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			FixtureGameBuilder.Kill(game, vine);
			Assert.Empty(C65Bonus.Effects(enemy));
			Assert.False(LocationAndEnchantFixture.HasEnchantment(enemy, "TLC_465e"));
		}

		// ---------------- WW_810 Camouflage Mount ----------------

		[Fact]
		public void CamouflageMount_Gives_Plus3Plus3_AndOneBonusEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "WW_810", target);
			Assert.Equal(2 + 3, target.AttackDamage);
			Assert.Equal(1 + 3, target.Health);
			Assert.Single(C65Bonus.Effects(target));
		}

		[Fact]
		public void CamouflageMount_WhenItDies_SummonsAChameleonWithTheSameKeyword()
		{
			Game game = MinionPlayFixture.NewGame();
			var chameleons = new HashSet<int>();
			for (int round = 0; round < 8; round++)
			{
				C65Bonus.RefreshMana(game);
				Minion target = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
				CardPlayTestHelper.PlayFromHand(game, "WW_810", target);
				int effect = C65Bonus.Effects(target).Single();
				string chameleonId = "WW_810t" + (effect + 1);

				C65Bonus.Slay(game, target);

				Minion chameleon = game.Player1.BoardZone.Single(m => m.Card.Id == chameleonId);
				Assert.Equal(3, chameleon.AttackDamage);
				Assert.Equal(3, chameleon.Health);
				Assert.True(chameleon.Card.IsRace(Race.BEAST));
				Assert.Contains(effect, C65Bonus.Effects(chameleon));
				chameleons.Add(effect);
				game.Player1.BoardZone.Remove(chameleon);
			}
			Assert.True(chameleons.Count >= 3);
		}

		[Fact]
		public void CamouflageMount_Silenced_LosesTheDeathrattleAndTheBuff()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "WW_810", target);
			CardPlayTestHelper.PlayFromHand(game, "EX1_332", target);
			Assert.Equal(2, target.AttackDamage);
			FixtureGameBuilder.Kill(game, target);
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- ETC_409 The One-Amalgam Band ----------------

		[Fact]
		public void OneAmalgamBand_Stats()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion band = C65Bonus.Play(game, "ETC_409");
			Assert.Equal(6, band.AttackDamage);
			Assert.Equal(6, band.Health);
		}

		[Fact]
		public void OneAmalgamBand_NothingPlayedBefore_NoEffect()
		{
			Game game = MinionPlayFixture.NewGame();
			Minion band = C65Bonus.Play(game, "ETC_409");
			Assert.Empty(C65Bonus.Effects(band));
		}

		[Fact]
		public void OneAmalgamBand_OneEffectPerDifferentRacePlayedThisGame()
		{
			Game game = MinionPlayFixture.NewGame();
			C65Bonus.PlayFresh(game, MinionPlayFixture.Croc);        // Beast
			C65Bonus.PlayFresh(game, MinionPlayFixture.Mech);        // Mech
			C65Bonus.PlayFresh(game, MinionPlayFixture.Elemental);   // Elemental
			C65Bonus.PlayFresh(game, MinionPlayFixture.Dragon);      // Dragon
			Minion band = C65Bonus.PlayFresh(game, "ETC_409");
			Assert.Equal(4, C65Bonus.Effects(band).Count);
		}

		[Fact]
		public void OneAmalgamBand_SameRaceTwice_CountsOnce_RaceLessMinionsNever()
		{
			Game game = MinionPlayFixture.NewGame();
			C65Bonus.PlayFresh(game, MinionPlayFixture.Croc);
			C65Bonus.PlayFresh(game, MinionPlayFixture.Croc);
			C65Bonus.PlayFresh(game, MinionPlayFixture.Yeti);         // no race
			Minion band = C65Bonus.PlayFresh(game, "ETC_409");
			Assert.Single(C65Bonus.Effects(band));
		}

		[Fact]
		public void OneAmalgamBand_OnlyMinionsYouPlayed_NotSummonedNotTheEnemys_NotSpells()
		{
			Game game = MinionPlayFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Mech);                 // on the board, not played
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Elemental);
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			Minion band = C65Bonus.Play(game, "ETC_409");
			Assert.Empty(C65Bonus.Effects(band));
		}

		[Fact]
		public void OneAmalgamBand_EffectsAreCappedAtTheEightKeywords()
		{
			Game game = MinionPlayFixture.NewGame();
			// nine different races: Beast, Mech, Elemental, Dragon, Murloc, Demon, Pirate, Totem, Undead
			string[] minions = { MinionPlayFixture.Croc, MinionPlayFixture.Mech, MinionPlayFixture.Elemental, MinionPlayFixture.Dragon, "CS2_168", "CS2_065", "NEW1_022",
				"EX1_575", "RLK_867" };
			foreach (string id in minions)
			{
				game.Player1.UsedMana = 0;
				FixtureGameBuilder.PlayMinion(game, id);
				if (game.Player1.BoardZone.Count >= 6)
					game.Player1.BoardZone.Remove(0);
			}
			game.Player1.UsedMana = 0;
			Minion band = C65Bonus.Play(game, "ETC_409");
			Assert.Equal(8, C65Bonus.Effects(band).Count);
		}

		// ---------------- CATA_206 Twisted Monstrosity ----------------

		[Fact]
		public void TwistedMonstrosity_InHand_StartsWithTauntAndElusive()
		{
			Game game = MinionPlayFixture.NewGame();
			var card = (Minion)CardPlayTestHelper.Hand(game, "CATA_206");
			Assert.Equal(6, card.AttackDamage);
			Assert.Equal(5, card.Health);
			Assert.Equal(new[] { 1, 4 }, C65Bonus.Effects(card));
		}

		[Fact]
		public void TwistedMonstrosity_EachTurnInHand_SwapsToTwoRandomBonusEffects()
		{
			Game game = MinionPlayFixture.NewGame();
			var card = (Minion)CardPlayTestHelper.Hand(game, "CATA_206");
			var seen = new List<string> { string.Join(",", C65Bonus.Effects(card)) };
			for (int i = 0; i < 6; i++)
			{
				CardPlayTestHelper.PassRound(game);
				List<int> now = C65Bonus.Effects(card);
				Assert.Equal(2, now.Count);
				seen.Add(string.Join(",", now));
			}
			Assert.True(seen.Distinct().Count() >= 3, "the pair never changed: " + string.Join(" | ", seen));
		}

		[Fact]
		public void TwistedMonstrosity_Played_KeepsItsCurrentPair_AndStopsSwapping()
		{
			Game game = MinionPlayFixture.NewGame();
			var card = (Minion)CardPlayTestHelper.Hand(game, "CATA_206");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			List<int> pair = C65Bonus.Effects(card);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(pair, C65Bonus.Effects(card));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(pair, C65Bonus.Effects(card));
		}

		[Fact]
		public void TwistedMonstrosity_Swaps_ReplaceTheOldPair_NoLeftovers()
		{
			Game game = MinionPlayFixture.NewGame();
			var card = (Minion)CardPlayTestHelper.Hand(game, "CATA_206");
			for (int i = 0; i < 10; i++)
			{
				CardPlayTestHelper.PassRound(game);
				Assert.Equal(2, C65Bonus.Effects(card).Count);
			}
		}
	}
}
