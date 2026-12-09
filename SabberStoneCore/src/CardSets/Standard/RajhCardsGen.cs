// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Rajh and its Hero Power. Rules come from 176 Rajh choices in recorded games (Power.log blocks and the XML
	/// Choices elements).
	/// </summary>
	internal static class RajhCardsGen
	{
		/// <summary>
		/// The fixed Rajh pool: every card seen as a base or donor in the replays (each 39-116 times, no fifteenth).
		/// Insect Claw is a weapon and only ever a donor; the other thirteen are minions and also serve as the base.
		/// </summary>
		internal static readonly string[] RajhPool =
		{
			"BE_701", "BE_997", "TLC_254", "BE_008", "TIME_100", "CORE_TTN_843", "TLC_833", "CORE_RLK_083",
			"CORE_EX1_559", "FIR_955", "TLC_623", "CATA_133", "CORE_BAR_878", "EDR_462"
		};

		private static Card _insectClaw;

		/// <summary>
		/// Insect Claw is the only weapon of the pool, so the minion-only Assemble templates lack it: the source is
		/// the engine card with the 255130 text, whose '&' marks the two halves.
		/// </summary>
		internal static Card InsectClawSource()
		{
			if (_insectClaw != null)
				return _insectClaw;
			Card card = Cards.FromId("TLC_833").Clone();
			card.Text = "After your hero attacks,& summon a 2/1 Grub with <b>Rush</b>.";
			return _insectClaw = card;
		}

		// The power is never played in the replays (973 TRIGGER blocks, no PLAY): a requirement no board meets keeps
		// it out of Options().
		private static readonly Dictionary<PlayReq, int> Passive =
			new Dictionary<PlayReq, int> { { PlayReq.REQ_MINIMUM_TOTAL_MINIONS, 99 } };

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_004] Rajh - Battlecry: Assemble a minion from any class. Transform it into a Passive Hero Power.
			// The pick never enters the hand: the server creates Sun's Radiance in PLAY carrying the two half sources
			// (4572/4573) and moves the old Hero Power to SETASIDE.
			cards["BE_004"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					AssembleMechanics.Begin(g, c, (IPlayable)s, "BE_004", new CustomTask((g2, c2, s2, selected, st2) =>
					{
						if (selected == null)
							return;
						Card power = Cards.FromId("BE_004p").Clone();
						power.Power = selected.Card.Power;
						power.Text = selected.Card.Text;
						power.Tags[(GameTag)4572] = selected.Card[(GameTag)4572];
						power.Tags[(GameTag)4573] = selected.Card[(GameTag)4573];
						new ReplaceHeroPower(g2.RegisterGeneratedCard(power)).Process(g2, c2, c2.Hero, null);
					}), ChoiceAction.STACK))
			});

			// [BE_004p] Sun's Radiance - {0}. The definition is the passive shell without a Power; each Rajh pick
			// registers its own copy with the assembled Power (EngineHookCards).
			cards["BE_004p"] = new CardDef(Passive);
		}
	}
}
