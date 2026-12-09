// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Text;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// [BE_004] Rajh - Battlecry: Assemble a minion from any class. Transform it into a Passive Hero Power.
	/// Observed across 176 Rajh choices in recorded games: a base and two donors (four options), all from a fixed
	/// 14-card pool; the base is always a minion (Insect Claw is only a donor), donors have no cost limit and never
	/// share a half with the base. The pick becomes Sun's Radiance (BE_004p) with 4572/4573 naming the sources of
	/// the two halves; it is never played, only triggers.
	/// </summary>
	public sealed class RajhTest
	{
		private static readonly Dictionary<int, string> PoolByDbf = new Dictionary<int, string>
		{
			[129943] = "BE_701", [132135] = "BE_997", [118257] = "TLC_254", [132535] = "BE_008",
			[121051] = "TIME_100", [127589] = "CORE_TTN_843", [117813] = "TLC_833", [117027] = "CORE_RLK_083",
			[120426] = "CORE_EX1_559", [115754] = "FIR_955", [117918] = "TLC_623", [122970] = "CATA_133",
			[130580] = "CORE_BAR_878", [114308] = "EDR_462"
		};

		private static readonly HashSet<string> Pool = new HashSet<string>(PoolByDbf.Values);
		private static readonly HashSet<string> Bases = new HashSet<string>(PoolByDbf.Values.Where(id => id != "TLC_833"));

		private static Game Start(int seed, CardClass heroClass = CardClass.PALADIN)
		{
			Game g = FixtureGameBuilder.NewGame(heroClass, CardClass.PRIEST, seed);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat("CS2_182", 8).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat("CS2_182", 8).ToArray());
			return g;
		}

		private static string Source(IPlayable option, int tag) =>
			PoolByDbf.TryGetValue(option.Card[(GameTag)tag], out string id) ? id : $"dbf {option.Card[(GameTag)tag]}";

		private static string Base(Game g, IPlayable rajh) => g.IdEntityDic[rajh[(GameTag)4694]].Card.Id;

		/// <summary>Plays Rajh on successive seeds until the wanted recipe is offered, then picks it.</summary>
		private static Game WithRecipe(string first, string second, CardClass heroClass = CardClass.PALADIN)
		{
			for (int seed = 1; seed < 3000; seed++)
			{
				Game g = Start(seed, heroClass);
				CardPlayTestHelper.PlayFromHand(g, "BE_004");
				int id = g.Player1.Choice.Choices.FirstOrDefault(c =>
					Source(g.IdEntityDic[c], 4572) == first && Source(g.IdEntityDic[c], 4573) == second);
				if (id == 0)
					continue;
				Assert.True(g.Process(ChooseTask.Pick(g.Player1, id)));
				Assert.Null(g.Player1.Choice);
				return g;
			}
			throw new Xunit.Sdk.XunitException($"recipe {first}/{second} not offered on seeds 1..2999");
		}

		[Fact]
		public void Rajh_OffersFourRecipes_BaseAndTwoDonorsFromThePool()
		{
			var errors = new StringBuilder();
			for (int seed = 1; seed <= 40; seed++)
			{
				Game g = Start(seed);
				IPlayable rajh = CardPlayTestHelper.PlayFromHand(g, "BE_004");
				Assert.NotNull(g.Player1.Choice);
				string primary = Base(g, rajh);
				IPlayable[] options = g.Player1.Choice.Choices.Select(id => g.IdEntityDic[id]).ToArray();
				string[] donors = options.Select(o => Source(o, 4572) == primary ? Source(o, 4573) : Source(o, 4572))
					.Distinct().ToArray();
				if (!Bases.Contains(primary)) errors.AppendLine($"seed {seed}: base {primary}");
				if (options.Length != 4) errors.AppendLine($"seed {seed}: {options.Length} options");
				if (donors.Length != 2 || donors.Contains(primary) || donors.Any(d => !Pool.Contains(d)))
					errors.AppendLine($"seed {seed}: donors {string.Join(",", donors)} for {primary}");
				if (options.Any(o => (Source(o, 4572) == primary) == (Source(o, 4573) == primary)))
					errors.AppendLine($"seed {seed}: an option is not base half + donor half");
			}
			Assert.True(errors.Length == 0, errors.ToString());
		}

		[Fact]
		public void Rajh_Pool_IsTheFourteenReplayCards_InsectClawOnlyAsDonor()
		{
			var bases = new Dictionary<string, int>();
			var donors = new HashSet<string>();
			for (int seed = 1; seed <= 150; seed++)
			{
				Game g = Start(seed, (CardClass)new[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 1, 14 }[seed % 11]);
				IPlayable rajh = CardPlayTestHelper.PlayFromHand(g, "BE_004");
				string primary = Base(g, rajh);
				bases[primary] = bases.TryGetValue(primary, out int n) ? n + 1 : 1;
				foreach (int id in g.Player1.Choice.Choices)
					foreach (string half in new[] { Source(g.IdEntityDic[id], 4572), Source(g.IdEntityDic[id], 4573) })
						if (half != primary)
							donors.Add(half);
			}
			Assert.True(Bases.SetEquals(bases.Keys),
				string.Join(", ", bases.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}")));
			Assert.Equal(Pool.OrderBy(x => x), donors.OrderBy(x => x));
		}

		[Fact]
		public void RajhPool_EveryBaseAndDonorHalfCombination_Composes()
		{
			var errors = new StringBuilder();
			System.Reflection.Assembly core = typeof(Game).Assembly;
			const System.Reflection.BindingFlags flags =
				System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
			var pool = (Card[])core.GetType("SabberStoneCore.Actions.AssembleMechanics", true)
				.GetMethod("RajhPool", flags).Invoke(null, null);
			System.Reflection.MethodInfo tryCompose = core.GetType("SabberStoneCore.Actions.AssembleHalfCompiler", true)
				.GetMethod("TryCompose", flags);
			Assert.Equal(14, pool.Length);
			foreach (Card primary in pool.Where(c => c.Type == CardType.MINION))
				foreach (Card donor in pool.Where(c => c.Id != primary.Id))
					foreach (var (first, second) in new[] { (donor, primary), (primary, donor) })
					{
						object result = tryCompose.Invoke(null, new object[] { primary, first, second });
						var type = result.GetType();
						if (!(bool)type.GetProperty("Supported", System.Reflection.BindingFlags.NonPublic |
								System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).GetValue(result))
							errors.AppendLine($"{first.Id} top + {second.Id} bottom: " + type.GetProperty("Reason",
								System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public |
								System.Reflection.BindingFlags.Instance).GetValue(result));
					}
			Assert.True(errors.Length == 0, errors.ToString());
		}

		[Fact]
		public void Rajh_Pick_BecomesPassiveSunsRadiance_NotACardInHand()
		{
			Game g = Start(7);
			string oldPower = g.Player1.Hero.HeroPower.Card.Id;
			IPlayable rajh = CardPlayTestHelper.PlayFromHand(g, "BE_004");
			IPlayable option = g.IdEntityDic[g.Player1.Choice.Choices[2]];
			Assert.True(g.Process(ChooseTask.Pick(g.Player1, option.Id)));

			HeroPower power = g.Player1.Hero.HeroPower;
			Assert.EndsWith("BE_004p", power.Card.Id);
			Assert.Equal("Sun's Radiance", power.Card.Name);
			Assert.Equal(option.Card[(GameTag)4572], power.Card[(GameTag)4572]);
			Assert.Equal(option.Card[(GameTag)4573], power.Card[(GameTag)4573]);
			Assert.Contains(g.Player1.SetasideZone, p => p.Card.Id == oldPower);
			Assert.Empty(g.Player1.HandZone);
			Minion minion = Assert.IsType<Minion>(rajh);
			Assert.Equal(g.Player1.BoardZone, minion.Zone);
			Assert.Equal(4, minion.AttackDamage);
			Assert.Equal(4, minion.Health);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(g));
			CardPlayTestHelper.PassRound(g);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(g));
		}

		[Fact]
		public void SpellTop_DrawBottom_CastingASpellDrawsOneCard()
		{
			// Archmage Antonidas top (Whenever you cast a spell) + OC91 Chariot bottom (draw a card).
			Game g = WithRecipe("CORE_EX1_559", "BE_701");
			CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player2.Hero);
			Assert.Single(g.Player1.HandZone);
			Assert.Equal(24, g.Player2.Hero.Health);
		}

		[Fact]
		public void EndOfTurnTop_SummonBottom_SummonsOneRushDemonAtEndOfTurn()
		{
			// Stonecarver top (At the end of your turn) + Eredar Deceptor bottom (summon a 1/1 Demon with Rush).
			Game g = WithRecipe("TLC_623", "CORE_TTN_843");
			Assert.Single(g.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(g);
			Minion demon = Assert.Single(g.Player1.BoardZone, m => m.Card.Id != "BE_004");
			Assert.Equal("TTN_843t1", demon.Card.Id);
			Assert.Equal(1, demon.AttackDamage);
			Assert.Equal(1, demon.Health);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, g.Player1.BoardZone.Count);
		}

		[Fact]
		public void EndOfTurnTop_OtherMinionsBottom_BuffsEveryFriendlyMinion()
		{
			// Hourglass Attendant top (At the end of your turn) + Iridescent Flitterwing bottom (give your other
			// minions +1/+1): with the Hero Power as the source, Rajh is one of the "other" minions.
			Game g = WithRecipe("TIME_100", "CATA_133");
			Minion rajh = Assert.Single(g.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(5, rajh.AttackDamage);
			Assert.Equal(5, rajh.Health);
		}

		[Fact]
		public void HandEntryTop_FireballBottom_CardsFromThePowerDoNotRetrigger()
		{
			// The replay example (f68ad3d9): Proto-Pandaren top (After a card enters your hand except from this) +
			// Archmage Antonidas bottom (add a Fireball). Arcane Intellect entering the hand and its two draws give
			// three Fireballs; the Fireballs themselves do not trigger the power again.
			Game g = WithRecipe("BE_997", "CORE_EX1_559");
			CardPlayTestHelper.PlayFromHand(g, "CS2_023");
			Assert.Equal(5, g.Player1.HandZone.Count);
			Assert.Equal(3, CardPlayTestHelper.Count(g.Player1.HandZone, "CS2_029"));
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "CS2_182"));
		}

		[Fact]
		public void HeroDamageTop_DrawBottom_OnlyOnOwnersTurn()
		{
			// Emberroot Destroyer top (Whenever your hero takes damage on your turn) + OC91 Chariot bottom.
			Game g = WithRecipe("FIR_955", "BE_701");
			CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
			Assert.Equal(24, g.Player1.Hero.Health);
			Assert.Single(g.Player1.HandZone);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
			Assert.Equal(18, g.Player1.Hero.Health);
			Assert.Single(g.Player1.HandZone);
		}

		[Fact]
		public void SunsRadiance_Clone_KeepsTheRecipeIndependently()
		{
			Game g = WithRecipe("CORE_EX1_559", "BE_701");
			Game clone = g.Clone(resetRandomSeed: false, history: g.History);
			Assert.Equal(g.Hash(), clone.Hash());
			Assert.Equal(g.Player1.Hero.HeroPower.Card.Id, clone.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.PlayFromHand(clone, "CS2_029", clone.Player2.Hero);
			Assert.Single(clone.Player1.HandZone);
			Assert.Empty(g.Player1.HandZone);
		}

		[Fact]
		public void FinsBeyondTime_ReturnIntoAFullHand_BurnsTheRest()
		{
			// Regression: Proto-Pandaren gives a spell after each card that returns, so the hand fills before the
			// nine stashed cards are back; the rest goes to the graveyard instead of throwing.
			Game g = Start(251952);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(g, "CS2_182");
			IPlayable fins = CardPlayTestHelper.Hand(g, "TIME_706");
			CardPlayTestHelper.Board(g.Player1, "BE_997");
			CardPlayTestHelper.Play(g, fins);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(10, g.Player1.HandZone.Count);
			int yetisInHand = CardPlayTestHelper.Count(g.Player1.HandZone, "CS2_182");
			Assert.InRange(yetisInHand, 1, 8);
			Assert.Equal(9 - yetisInHand, CardPlayTestHelper.Count(g.Player1.GraveyardZone, "CS2_182"));
		}

		[Fact]
		public void Rajh_EveryClassAndPick_RunsTwoTurnsByPublicActions()
		{
			var errors = new StringBuilder();
			CardClass[] classes =
			{
				CardClass.DEATHKNIGHT, CardClass.DEMONHUNTER, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE,
				CardClass.PALADIN, CardClass.PRIEST, CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR
			};
			foreach (CardClass heroClass in classes)
				foreach (int seed in new[] { 251952, 251953, 251954 })
					for (int pick = 0; pick < 4; pick++)
					{
						try
						{
							Game g = Start(seed, heroClass);
							CardPlayTestHelper.Board(g.Player1, "CS2_182");
							CardPlayTestHelper.Board(g.Player2, "CS2_182");
							CardPlayTestHelper.PlayFromHand(g, "BE_004");
							Assert.True(g.Process(ChooseTask.Pick(g.Player1, g.Player1.Choice.Choices[pick])));
							for (int guard = 0; guard < 6 && g.CurrentPlayer.Choice != null; guard++)
								g.Process(ChooseTask.Pick(g.CurrentPlayer, g.CurrentPlayer.Choice.Choices[0]));
							CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player1.Hero);
							for (int round = 0; round < 2; round++)
							{
								CardPlayTestHelper.EndTurn(g);
								for (int guard = 0; guard < 6 && g.CurrentPlayer.Choice != null; guard++)
									g.Process(ChooseTask.Pick(g.CurrentPlayer, g.CurrentPlayer.Choice.Choices[0]));
							}
							Assert.Empty(CardPlayTestHelper.HeroPowerOptions(g));
						}
						catch (System.Exception e)
						{
							errors.AppendLine($"{heroClass} seed {seed} pick {pick}: {e.GetType().Name}: {e.Message.Split('\n')[0]}");
						}
					}
			Assert.True(errors.Length == 0, errors.ToString());
		}
	}
}
