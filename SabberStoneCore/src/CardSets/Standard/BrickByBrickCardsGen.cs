// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M65 = SabberStoneCore.CardSets.Standard.ShatterCardsGen;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// family H: delayed effects, splits and a vanilla minion. Rules from the snapshot text and replays
	///
	/// </summary>
	internal static class BrickByBrickCardsGen
	{
		private static readonly string[] ObjectiveIds = { "DINO_405_objective", "ETC_387b_objective", "ETC_387c_objective" };

		/// <summary>The counters of Hatching Ceremony and Rhythm and Roots: an enchantment on the controller.</summary>
		internal static Card[] ObjectiveCards()
		{
			var cards = new Card[ObjectiveIds.Length];
			for (int i = 0; i < cards.Length; i++)
				cards[i] = new Card(ObjectiveIds[i], -(101801 + i), new[]
				{
					new Tag(GameTag.CARDNAME, ObjectiveIds[i]), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
			return cards;
		}

		/// <summary>Starts a counter: the enchantment goes on the controller, TAG_SCRIPT_DATA_NUM_1 = steps left.</summary>
		private static ISimpleTask Start(string enchantment, int steps) => new CustomTask((g, c, s, t, st) =>
			Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, c, steps));

		private static ISimpleTask DrawMinions() => new DrawMinionTask(false, 3, false);

		private static ISimpleTask BuffMinionsInHand() => ComplexTask.Create(
			new IncludeTask(EntityType.HAND),
			new FilterStackTask(SelfCondition.IsMinion),
			new AddEnchantmentTask("CATA_820e", EntityType.STACK));

		/// <summary>The last step of Rhythm and Roots: three tokens come to the board of the controller.</summary>
		private static Power Arrival(TriggerType type, string token) => M81.Objective(type, (g, c, e) =>
		{
			if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] != 1)
				return;
			for (int i = 0; i < 3; i++)
				M63.Summon(g, c, e.Creator ?? e, Cards.FromId(token));
		});

		/// <summary>Halves a stat: the first half keeps the smaller part, the second one the larger (replays of TIME_030).</summary>
		private static int Taken(int value, bool second) => second ? value / 2 : value - value / 2;

		private static void MoveTo(HandZone hand, IPlayable card, int position)
		{
			while (card.ZonePosition > position)
				hand.Swap(card, hand[card.ZonePosition - 1]);
		}

		private static void Halve(Game g, IEntity source, IPlayable half, int cost, int attack, int health, bool second)
		{
			Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_030e1"), (IPlayable)source, half, Taken(cost, second));
			Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_030e2"), (IPlayable)source, half,
				Taken(attack, second), Taken(health, second));
		}

		/// <summary>
		/// A random minion of the hand leaves it for two copies with their Cost, Attack and Health halved. The second
		/// half takes the slot of the original, the first half stands to its right (replays: 4 plays, positions of
		/// the copies after the original left the hand).
		/// </summary>
		private static void Diverge(Game g, Controller c, IEntity source)
		{
			IPlayable[] minions = c.HandZone.GetAll().Where(p => p is Minion).ToArray();
			if (minions.Length == 0)
				return;
			g.OnRandomHappened(true);
			var original = (Minion)minions[g.Random.Next(minions.Length)];
			int cost = original.Cost, attack = original.AttackDamage, health = original.BaseHealth;
			int position = original.ZonePosition;
			IPlayable first = Generic.Copy(c, source, original, Zone.HAND);
			c.HandZone.Remove(original);
			c.SetasideZone.Add(original);
			// the first copy is still in the hand, so the second one carries the same enchantments
			IPlayable second = Generic.Copy(c, source, first, Zone.HAND);
			Halve(g, source, first, cost, attack, health, false);
			Halve(g, source, second, cost, attack, health, true);
			MoveTo(c.HandZone, second, position);
			MoveTo(c.HandZone, first, position + 1);
		}

		/// <summary>
		/// Draws are made; the owner picks one of the drawn cards that reached the hand and it costs (2) less.
		/// The options are copies, the pick reduces the drawn original (replays of TIME_770: SETASIDE copies).
		/// </summary>
		private static void PickDrawn(Game g, Controller c, IEntity source, TaskStack st)
		{
			IPlayable[] drawn = st?.Playables?.Where(p => p.Zone is HandZone).ToArray();
			if (drawn == null || drawn.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				drawn.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (t2 is IPlayable copy && g2.IdEntityDic.TryGetValue(copy[GameTag.LINKED_ENTITY], out IPlayable original) &&
					    original.Zone is HandZone)
						M85.ReduceCost(g2, s2, original, 2);
				}));
			Choice choice = M64.LastChoice(c);
			for (int i = 0; i < choice.Choices.Count; i++)
				g.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = drawn[i].Id;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [DINO_405] Hatching Ceremony - At the end of your next turn, give your minions +2/+2.
			// Replays (4 plays): the counter steps at the end of the play turn and at the end of the next own turn,
			// the second step gives every friendly minion DINO_405e. The spell lies in the secret zone until the second step
			// (see ObjectiveMechanics).
			cards["DINO_405"] = new CardDef(new Power { PowerTask = Start("DINO_405_objective", 2) });
			cards["DINO_405_objective"] = new CardDef(M81.Objective(TriggerType.TURN_END, (g, c, e) =>
			{
				if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] != 1)
					return;
				IPlayable source = e.Creator ?? e;
				foreach (Minion m in c.BoardZone.GetAll().ToList())
					Generic.AddEnchantmentBlock(g, Cards.FromId("DINO_405e"), source, m);
			}));
			cards["DINO_405e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [CATA_820] Supply Run - Shatter. Draw 3 minions. Give minions in your hand +2/+2.
			cards["CATA_820"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(DrawMinions(), BuffMinionsInHand()),
				Trigger = M65.SplitTrigger()
			});
			cards["CATA_820t"] = new CardDef(new Power { PowerTask = DrawMinions(), Trigger = M65.MergeTrigger() });
			cards["CATA_820t2"] = new CardDef(new Power { PowerTask = BuffMinionsInHand() });
			cards["CATA_820e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [ETC_387] Rhythm and Roots - Choose One (Secretly) - Summon three 5/5 Ancients in 2 turns; or 8/8 Giants in 4 turns.
			// Replays: the counter steps at the start of each own turn after the play; the last step
			// summons the three tokens (QUEST_PROGRESS_TOTAL 4 for the Giants, the Ancients arrive on the second step).
			cards["ETC_387"] = new CardDef(new Power());
			cards["ETC_387b"] = new CardDef(new Power { PowerTask = Start("ETC_387b_objective", 2) });
			cards["ETC_387c"] = new CardDef(new Power { PowerTask = Start("ETC_387c_objective", 4) });
			cards["ETC_387b_objective"] = new CardDef(Arrival(TriggerType.TURN_START, "ETC_387bt"));
			cards["ETC_387c_objective"] = new CardDef(Arrival(TriggerType.TURN_START, "ETC_387ct"));
			cards["ETC_387ct"] = new CardDef();

			// [TIME_030] Divergence - Split a random minion in your hand into two halves.
			cards["TIME_030"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Diverge(g, c, s))
			});
			// Divergent: Cost split in half (TAG_SCRIPT_DATA_NUM_1 = Cost taken away).
			cards["TIME_030e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });
			// Diverged: Attack and Health split in half (NUM_1 = Attack taken away, NUM_2 = Health taken away).
			cards["TIME_030e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(ATK.Effect(EffectOperator.SUB, 0), Health.Effect(EffectOperator.SUB, 0))
				{
					UseScriptTag = true
				}
			});

			// [TIME_770] Fast Forward - Draw 2 cards. Pick one to have its Cost reduced by (2).
			cards["TIME_770"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new DrawTask(true, 2),
					new CustomTask((g, c, s, t, st) => PickDrawn(g, c, s, st)))
			});

			// [TIME_053] Sandmaw - 3 mana 7/2 Beast Elemental. The snapshot has no card text: a vanilla minion.
			cards["TIME_053"] = new CardDef();
		}
	}
}
