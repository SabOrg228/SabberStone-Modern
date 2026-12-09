// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// armor and armor as a resource.
	///
	/// The five roots are deliberately kept here rather than adding generic armor
	/// abstractions: the snapshot has one armor-priced spell, one location that
	/// spends armor, and one set-local "armor gained this turn" predicate.
	/// </summary>
	internal static class ArmorCardsGen
	{
		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Forge of Origination has no activation target: its own effect creates
			// the Golem.  Register the target-less location shape with the shared
			// location option builder so an empty board still exposes ACTIVATE_LOCATION.
			LocationMechanics.Untargeted("BE_561");

			// [BE_558] Stone Gauntlet - After your hero attacks, convert 5 of your hero's Health to Armor.
			// Health is paid directly (like a health-cost card): it bypasses armor and
			// damage triggers, then the same amount is gained as armor.
			cards["BE_558"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.Hero == null || c.Hero.Health <= 0)
							return;
						c.Hero.Damage += 5;
						c.Hero.GainArmor((IPlayable)s, 5);
					})
				}
			});

			// [BE_559] Show of Force - Deal 3 damage to a minion. If you've gained Armor
			// this turn, destroy it instead.
			cards["BE_559"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || target.ToBeDestroyed)
						return;
					if (ArmorCostMechanics.ArmorGainedThisTurn(c))
						target.Destroy();
					else
						Generic.DamageCharFunc.Invoke((IPlayable)s, target, 3, true);
				})
			});

			// [BE_561] Forge of Origination - location activation, not play, summons
			// the golem. Armor is spent only when all three points are available.
			cards["BE_561"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					Minion golem = (Minion)Entity.FromCard(c, Cards.FromId("BE_561t"), new EntityData
					{
						{ GameTag.ZONE, (int)Zone.PLAY },
						{ GameTag.DISPLAYED_CREATOR, s.Id }
					});
					Generic.SummonBlock.Invoke(g, golem, -1, s);
					if (golem.Zone?.Type != Zone.PLAY || c.Hero.Armor < 3)
						return;
					c.Hero.Armor -= 3;
					Effects.Attack_N(3).ApplyTo(golem);
					Effects.Health_N(3).ApplyTo(golem);
				})
			});
			cards["BE_561t"] = new CardDef();

			// [BE_042] Anvil of Reshaping - Give your hero +4 Attack this turn.
			// Costs Armor instead of Mana. ArmorCostMechanics is consulted by
			// the shared play/pay path for this card's resource.
			cards["BE_042"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero != null)
						Effects.Attack_N(4).ApplyTo(c.Hero, true);
				})
			});

			// [BE_000] Lightcaller - the snapshot's LIFESTEAL weapon tag gives the
			// ordinary hit to its controller; Generic.ApplyLifesteal additionally heals
			// the opposing hero for this card only (the replay order is opponent first).
			cards["BE_000"] = new CardDef();
		}
	}

	/// <summary>Card set-local armor predicates and resource identity.</summary>
	internal static class ArmorCostMechanics
	{
		internal const GameTag ArmorGainedTurn = (GameTag)90702;

		internal static bool CostsArmor(IPlayable playable) =>
			playable != null && (playable.Card?.Id == "BE_042" || LichCardsGen.CostsArmorMinion(playable));

		internal static void OnArmorGained(Controller controller)
		{
			if (controller != null)
				controller[ArmorGainedTurn] = controller.Game.Turn;
		}

		internal static bool ArmorGainedThisTurn(Controller controller) =>
			controller != null && controller[ArmorGainedTurn] > 0 &&
			controller[ArmorGainedTurn] == controller.Game.Turn;

		internal static bool IsBothPlayersLifesteal(IPlayable source) =>
			source is Hero hero && hero.Weapon?.Card?.Id == "BE_000";
	}
}
