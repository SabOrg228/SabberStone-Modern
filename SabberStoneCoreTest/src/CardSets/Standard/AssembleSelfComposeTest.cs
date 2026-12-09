// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// the assembled card made from one source's own top and own bottom must behave exactly like the
	/// native card. The same public script (play, attack, end turn, kill) runs against the native card and
	/// against Compose(id, id, id) in three board states, and the observable state is compared step by step.
	/// </summary>
	public sealed class AssembleSelfComposeTest
	{
		private enum RunStatus
		{
			Success,
			PlayUnavailable,
			ExecutionError
		}

		private static Card[] Templates() => (Card[])typeof(Game).Assembly
			.GetType("SabberStoneCore.CardSets.Standard.AssembleTemplates", true)
			.GetMethod("GetCards", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

		public static IEnumerable<object[]> RegisteredDonors()
		{
			foreach (Card template in Templates())
			{
				Card native;
				try { native = Cards.FromId(template.Id); }
				catch (KeyNotFoundException) { continue; }
				if (native.Power == null) continue;
				// The private templates carry the 255130 numbers; the registered card keeps 251952 stats where the
				// balance changed. That drift is not an Assemble defect.
				if (native.ATK != template.ATK || native.Health != template.Health || native.Cost != template.Cost) continue;
				yield return new object[] { template.Id };
			}
		}

		[Theory]
		[MemberData(nameof(RegisteredDonors))]
		public void SelfCompose_BehavesLikeTheNativeCard(string id)
		{
			var errors = new StringBuilder();
			int successfulScenarios = 0;
			for (int scenario = 0; scenario < 3; scenario++)
			{
				var native = Run(id, scenario, composed: false);
				var assembled = Run(id, scenario, composed: true);
				if (native.Status == RunStatus.ExecutionError || assembled.Status == RunStatus.ExecutionError)
					errors.AppendLine($"scenario {scenario}: execution error\n--- native\n{native.Log}\n--- assembled\n{assembled.Log}");
				else if (native.Status == RunStatus.PlayUnavailable || assembled.Status == RunStatus.PlayUnavailable)
				{
					if (native.Status != assembled.Status)
						errors.AppendLine($"scenario {scenario}: playability differs\n--- native\n{native.Log}\n--- assembled\n{assembled.Log}");
				}
				else
				{
					successfulScenarios++;
					if (native.Log != assembled.Log)
						errors.AppendLine($"scenario {scenario}:\n--- native\n{native.Log}\n--- assembled\n{assembled.Log}");
				}
			}
			if (successfulScenarios == 0)
				errors.AppendLine("No scenario reached a successful public play for the native and assembled cards.");
			Assert.True(errors.Length == 0, errors.ToString());
		}

		private static Card FirstCard(Func<Card, bool> filter) =>
			Cards.FormatTypeCards(FormatType.FT_WILD).Where(filter).OrderBy(c => c.Id, StringComparer.Ordinal).First();

		private static (RunStatus Status, string Log) Run(string id, int scenario, bool composed)
		{
			var log = new StringBuilder();
			try
			{
				Game g = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
				CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat("CS2_182", 10).ToArray());
				CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat("CS2_182", 10).ToArray());
				if (scenario >= 1)
				{
					Add(g, g.Player1, FirstCard(c => c.Type == CardType.MINION && c.IsRace(Race.DRAGON) && c.Cost <= 4));
					Add(g, g.Player1, FirstCard(c => c.Type == CardType.SPELL && c.Cost <= 2 &&
						c.PlayRequirements.Count == 0 && c[GameTag.SPELL_SCHOOL] == 7));
					Add(g, g.Player1, FirstCard(c => c.Type == CardType.SPELL && c.Cost >= 5 && c.PlayRequirements.Count == 0));
					CardPlayTestHelper.Board(g.Player1, "CS2_182");
					Minion damaged = CardPlayTestHelper.Board(g.Player1, "CS2_182");
					damaged.Damage = 2;
					Minion mech = (Minion)Entity.FromCard(g.Player1, FirstCard(c => c.Type == CardType.MINION &&
						c.IsRace(Race.MECHANICAL) && c.Cost <= 3 && c.Power == null));
					g.Player1.BoardZone.Add(mech);
					CardPlayTestHelper.Board(g.Player2, "CS2_182");
					CardPlayTestHelper.Board(g.Player2, "CS2_231");
				}
				if (scenario == 2)
				{
					// Spells before the play: damage to own hero, a heal, a Nature spell.
					CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player1.Hero);
					CardPlayTestHelper.PlayFromHand(g, "CS2_007", g.Player1.Hero);
				}
				g.Player1.UsedMana = 0;

				Card card = composed ? CompositionEffectsTest.Compose(id, id, id) : Cards.FromId(id);
				IPlayable source = Entity.FromCard(g.Player1, card);
				g.Player1.HandZone.Add(source);
				Snap(log, g, "setup");

				PlayerTask play = g.CurrentPlayer.Options().FirstOrDefault(o =>
					o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, source));
				if (play == null)
				{
					log.AppendLine("no play option");
					return (RunStatus.PlayUnavailable, log.ToString());
				}
				Assert.True(g.Process(play));
				Choices(g, log);
				Snap(log, g, "played");

				Minion minion = source as Minion;
				if (minion != null && minion.Zone == g.Player1.BoardZone)
				{
					PlayerTask attack = g.CurrentPlayer.Options().FirstOrDefault(o =>
						o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(o.Source, minion));
					if (attack != null) { Assert.True(g.Process(attack)); Choices(g, log); Snap(log, g, "attacked"); }
				}

				CardPlayTestHelper.EndTurn(g);
				Choices(g, log);
				Snap(log, g, "opponent turn");
				CardPlayTestHelper.EndTurn(g);
				Choices(g, log);
				Snap(log, g, "own turn 2");

				if (minion != null && minion.Zone == g.Player1.BoardZone)
				{
					if (g.Player1.HandZone.IsFull)
					{
						log.AppendLine("kill skipped: hand is full; no Naturalize or Twisting Nether can be added through a public play");
						return (RunStatus.Success, log.ToString());
					}
					g.Player1.UsedMana = 0;
					if (minion.CantBeTargetedBySpells || minion.Untouchable)
					{
						// Naturalize is a targeted spell. Elusive/Untouchable makes that public
						// action illegal, so use a legal untargeted removal when the hand has room.
						log.AppendLine($"kill fallback: Naturalize cannot target {minion.Card.Id} (cantBeTargetedBySpells={minion.CantBeTargetedBySpells}, untouchable={minion.Untouchable}); using Twisting Nether");
						IPlayable nether = CardPlayTestHelper.Hand(g, "EX1_312");
						PlayerTask netherPlay = CardPlayTestHelper.PlayOption(g, nether);
						if (netherPlay == null)
						{
							log.AppendLine("kill skipped: Twisting Nether has no legal public play option");
							return (RunStatus.Success, log.ToString());
						}
						Assert.True(g.Process(netherPlay));
					}
					else
					{
						IPlayable naturalize = CardPlayTestHelper.Hand(g, "EX1_161");
						PlayerTask naturalizePlay = CardPlayTestHelper.PlayOption(g, naturalize, minion);
						if (naturalizePlay == null)
						{
							log.AppendLine($"kill skipped: Naturalize has no legal public option for {minion.Card.Id}");
							return (RunStatus.Success, log.ToString());
						}
						Assert.True(g.Process(naturalizePlay));
					}
					Choices(g, log);
					Snap(log, g, "killed");
					CardPlayTestHelper.PassRound(g);
					Snap(log, g, "after kill");
				}
				return (RunStatus.Success, log.ToString());
			}
			catch (Exception e)
			{
				log.AppendLine("EXCEPTION " + e.GetType().Name + ": " + e.Message.Split('\n')[0]);
				return (RunStatus.ExecutionError, log.ToString());
			}
		}

		private static void Add(Game g, Controller c, Card card) => c.HandZone.Add(Entity.FromCard(c, card));

		private static void Choices(Game g, StringBuilder log)
		{
			for (int guard = 0; guard < 8 && g.CurrentPlayer.Choice != null; guard++)
			{
				log.AppendLine("choice: " + string.Join(",", g.CurrentPlayer.Choice.Choices.Select(i => g.IdEntityDic[i].Card.Id)));
				Assert.True(g.Process(g.CurrentPlayer.Options().OfType<ChooseTask>().First()));
			}
			Assert.Null(g.CurrentPlayer.Choice);
		}

		private static void Snap(StringBuilder log, Game g, string label)
		{
			log.AppendLine("== " + label);
			foreach (Controller c in new[] { g.Player1, g.Player2 })
			{
				log.Append($"P{c.PlayerId}: hero {c.Hero.Health}/{c.Hero.Armor} atk{c.Hero.AttackDamage} mana {c.RemainingMana}/{c.BaseMana}+{c.TemporaryMana} deck {c.DeckZone.Count} grave {c.GraveyardZone.Count}");
				log.AppendLine();
				log.AppendLine("  hand: " + string.Join(" ", c.HandZone.Select(h => h.Card.Id + "@" + h.Cost +
					(h is Minion hm ? $"[{hm.AttackDamage}/{hm.Health}]" : ""))));
				log.AppendLine("  board: " + string.Join(" ", c.BoardZone.Select(m =>
					$"{m.Card.Id}[{m.AttackDamage}/{m.Health}{(m.HasTaunt ? "T" : "")}{(m.HasDivineShield ? "D" : "")}{(m.HasStealth ? "S" : "")}{(m.HasWindfury ? "W" : "")}{(m.HasLifeSteal ? "L" : "")}{(m.Poisonous ? "P" : "")}{(m.IsFrozen ? "F" : "")}{(m.IsExhausted ? "x" : "")}]")));
			}
		}
	}
}
