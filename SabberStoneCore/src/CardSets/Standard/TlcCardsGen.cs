// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TlcCardsGen
	{
		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static bool HasMinionType(Card card)
		{
			return Enum.GetValues(typeof(Race)).Cast<Race>().Any(r =>
				r != Race.INVALID && r != Race.BLANK && r != Race.ALL && card.IsRace(r));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Relic Miner destroys the actual top entity, then offers a normal class/neutral
			// Discover pool restricted to the destroyed card's rarity.
			cards["TLC_109"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.Count == 0)
						return;
					IPlayable top = c.DeckZone.TopCard;
					Rarity rarity = top.Card.Rarity;
					DeckMechanics.Destroy(c, top);
					Card[] choices = EmeraldDreamMechanics.DiscoverChoices(g, c, card => card.Rarity == rarity);
					if (choices.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
				})
			});

			// Hatchery Helper buffs the other friendly minions that currently have at most
			// two Attack; locations are not minions even though they derive from Minion.
			cards["TLC_233"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion source)) return;
					foreach (Minion minion in c.BoardZone.Where(m => m != source && !(m is Location) &&
						!m.ToBeDestroyed && m.AttackDamage <= 2).ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_233e"), source, minion);
				})
			});
			cards["TLC_233e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1).Concat(new[] { Effects.TauntEff }).ToArray())
			});

			cards["TLC_483"] = new CardDef();

			// Knockback scales by the owner's shuffle-action counter (one increment per owner
			// shuffle action, including a multi-card shuffle as one action).
			cards["TLC_517"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable source && t is Minion target && !(target is Location))
						Generic.DamageCharFunc.Invoke(source, target,
							1 + c[UnderbrushTrackerCardsGen.ShuffleActions], true);
				})
			});

			// Bugsquasher accepts enemy minions with any real minion type.  Race.ALL/blank are
			// not a type by themselves; an Amalgam still passes because it reports a concrete race.
			cards["TLC_633"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable source && t is Minion target && !(target is Location) && HasMinionType(target.Card))
						Generic.DamageCharFunc.Invoke(source, target, 6, false);
				})
			})
			{
				TargetingPredicate = target => target is Minion minion && !(target is Location) && HasMinionType(minion.Card)
			};

			// Silithid Queen's Kindred check is the shared one-turn history predicate.  The
			// enchantment itself is real and expires through the normal one-turn lifecycle.
			cards["TLC_903"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is not IPlayable source)
						return;
					int count = EmeraldDreamMechanics.KindredCount(c, source.Card);
					for (int i = 0; i < count; i++)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_903e"), source, c.Hero);
				})
			});
			cards["TLC_903e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(5)) { IsOneTurnEffect = true }
			});
		}

		internal static void OnDiscovered(Game game, Controller controller, IPlayable picked)
		{
			if (picked == null) return;
			foreach (Minion breaker in controller.BoardZone.Where(m => m.Card.Id == "TLC_483" && !m.IsSilenced).ToArray())
				Effects.ReduceCost(1).ApplyTo(picked);
		}
	}
}
