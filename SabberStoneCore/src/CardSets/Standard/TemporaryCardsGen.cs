// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Temporary cards (Cursed Catacombs, Sketch Artist, the hero Gifts,
	/// Celestial Projectionist, Sweetened Snowflurry, Evocation, Throw Glaive, Wilderness Pack, Submerged Spacerock,
	/// Spelunker, Deadline, Bloodpetal Biome).
	/// </summary>
	internal static class TemporaryCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		/// <summary>After-pick task of a Discover: the pick in hand becomes Temporary.</summary>
		internal static readonly ISimpleTask PickIsTemporary = new CustomTask((g, c, s, t, st) =>
		{
			if (t is IPlayable picked && picked.Zone is HandZone)
				M.MakeTemporary(g, s, picked);
		});

		private static ISimpleTask DiscoverTemporary(params string[] ids) => new CustomTask((g, c, s, t, st) =>
			Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
				ids.Select(Cards.FromId).ToArray(), PickIsTemporary));

		/// <summary>Adds <paramref name="count"/> random Temporary cards of the format pool (repeats allowed).</summary>
		private static ISimpleTask RandomTemporary(Func<Card, bool> filter, int count) =>
			new CustomTask((g, c, s, t, st) =>
			{
				for (int i = 0; i < count && !c.HandZone.IsFull; i++)
					M.AddTemporary(g, c, s, MinionPlayFixture.RandomCard(g, filter));
			});

		internal static bool FrostSpell(Card p) => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == 3;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [GBL_999e] Temporary - Discarded at the end of your turn.
			cards["GBL_999e"] = new CardDef(M.TemporaryPower());

			// [TLC_451] Cursed Catacombs - Discover another card from your deck. Make it Temporary.
			cards["TLC_451"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.DiscoverFromDeck(g, c, s, p => true, (g2, c2, s2, drawn) => M.MakeTemporary(g2, s2, drawn)))
			});

			// [TOY_916] Sketch Artist - Battlecry: Draw a Shadow spell. Get a Temporary copy of it.
			cards["TOY_916"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] shadow = c.DeckZone
						.Where(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == 6).ToArray();
					if (shadow.Length == 0)
						return;
					g.OnRandomHappened(true);
					IPlayable drawn = Generic.Draw(c, shadow[g.Random.Next(shadow.Length)]);
					if (drawn != null)
						M.AddTemporary(g, c, s, drawn.Card);
				})
			});

			// The anniversary Gifts: Discover a Temporary classic spell of the hero (GIFT_02 options from the replays;
			// the others follow the same classic cards).
			cards["GIFT_02"] = new CardDef(new Power { PowerTask = DiscoverTemporary("CS2_024", "CS2_023", "CS2_029") });
			cards["GIFT_03"] = new CardDef(new Power { PowerTask = DiscoverTemporary("BRM_013", "EX1_617", "EX1_537") });
			cards["GIFT_06"] = new CardDef(new Power { PowerTask = DiscoverTemporary("EX1_259", "EX1_246", "CS2_046") });
			cards["GIFT_07"] = new CardDef(new Power { PowerTask = DiscoverTemporary("CS2_108", "EX1_606", "EX1_407") });
			cards["GIFT_10"] = new CardDef(new Power { PowerTask = DiscoverTemporary("OG_047", "CS2_013", "CS2_012") });
			cards["GIFT_11"] = new CardDef(new Power { PowerTask = DiscoverTemporary("EX1_302", "EX1_309", "EX1_312") });

			// [TTN_742] Celestial Projectionist - Battlecry: Choose a friendly minion. Add a Temporary copy of it to
			// your hand. (Replays: the target is a friendly minion.)
			cards["TTN_742"] = new CardDef(FriendlyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m)
						M.AddTemporary(g, c, s, m.Card);
				})
			});

			// [TOY_307] Sweetened Snowflurry - Miniaturize. Battlecry: Get 2 random Temporary Frost spells.
			cards["TOY_307"] = new CardDef(new Power { PowerTask = RandomTemporary(FrostSpell, 2) });
			cards["TOY_307t"] = new CardDef(new Power { PowerTask = RandomTemporary(FrostSpell, 2) });

			// [BT_006] Evocation - Fill your hand with random Mage spells. They are Temporary.
			cards["BT_006"] = new CardDef(new Power
			{
				PowerTask = RandomTemporary(p => p.Type == CardType.SPELL && p.Class == CardClass.MAGE, 10)
			});

			// [DMF_225] Throw Glaive - Deal $2 damage to a minion. If it dies, add a Temporary copy of this to your hand.
			cards["DMF_225"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion m && (m.ToBeDestroyed || m.Health <= 0))
							M.AddTemporary(g, c, s, Cards.FromId("DMF_225"));
					}))
			});

			// [MIS_104] Wilderness Pack - Add 5 random Beasts to your hand. They are Temporary.
			cards["MIS_104"] = new CardDef(new Power
			{
				PowerTask = RandomTemporary(p => p.Type == CardType.MINION && p.IsRace(Race.BEAST), 5)
			});

			// [TID_707] Submerged Spacerock - Deathrattle: Add two Arcane Mage spells to your hand. They are Temporary.
			cards["TID_707"] = new CardDef(new Power
			{
				DeathrattleTask = RandomTemporary(p => p.Type == CardType.SPELL && p.Class == CardClass.MAGE &&
					p[GameTag.SPELL_SCHOOL] == 1, 2)
			});

			// [TLC_450] Spelunker - Battlecry: Your next Temporary card costs (2) less.
			cards["TLC_450"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TLC_450e", EntityType.CONTROLLER) });
			var temporary = new SelfCondition(p => p[GameTag.TEMPORARY] == 1);
			cards["TLC_450e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = temporary,
					RemoveTrigger = (TriggerType.PLAY_CARD, temporary)
				}
			});

			// [WORK_007] Deadline - Tradeable, Temporary. Destroy a minion.
			// The card itself is Temporary: discarded at the end of your turn while it is in your hand.
			cards["WORK_007"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is IPlayable self && self.Zone is HandZone)
							Generic.DiscardBlock.Invoke(c, self);
					})
				}
			});

			// [TLC_449] Bloodpetal Biome - (Location) Discover a Temporary 1-Cost minion.
			cards["TLC_449"] = new CardDef(new Power
			{
				PowerTask = MinionPlayFixture.Discover(p => p.Type == CardType.MINION && p.Cost == 1, afterPick: PickIsTemporary)
			});
		}
	}
}
