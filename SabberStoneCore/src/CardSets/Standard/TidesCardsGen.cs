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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TidesCardsGen
	{
		private const int Arcane = 1;
		private const int Fire = 2;
		private const int Frost = 3;
		private const int Holy = 5;
		private const int Shadow = 6;
		private const int Fel = 7;

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> OptionalCharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
		};

		private static readonly Dictionary<PlayReq, int> OptionalMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			CardEventCounters.HoldingCards.UnionWith(new[]
			{
				"TID_074", "TID_085", "TID_706", "TID_717", "TID_709"
			});

			cards["TID_074"] = new CardDef(OptionalCharacterTarget, new Power
			{
				TargetingCondition = new SelfCondition(card => card is IPlayable playable &&
					CardEventCounters.SpellsWhileHeld(playable).Count >= 3),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable card && CardEventCounters.SpellsWhileHeld(card).Count >= 3 && t is ICharacter target)
						Generic.DamageCharFunc.Invoke(card, target, 5, false);
				})
			});

			cards["TID_075"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int damage = 3; damage > 0; damage--)
					{
						Minion[] targets = c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToArray();
						if (targets.Length == 0)
							break;
						g.OnRandomHappened(targets.Length > 1);
						Generic.DamageCharFunc.Invoke((IPlayable)s, targets[g.Random.Next(targets.Length)], damage, false);
					}
				})
			});

			cards["TID_085"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable card && CardEventCounters.PlayedWhileHeld(card,
						p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Holy))
						new HealTask(6, EntityType.FRIENDS).Process(g, c, s, t, st);
				})
			});

			cards["TID_706"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable card && CardEventCounters.PlayedWhileHeld(card,
						p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Fel))
						new AddEnchantmentTask("TID_706e", EntityType.SOURCE).Process(g, c, s, t, st);
				})
			});
			cards["TID_706e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });

			cards["TID_709"] = new CardDef();
			cards["TID_709e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			cards["TID_709t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable spell in c.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("TID_709e"), (IPlayable)s, spell);
				})
			});
			cards["TID_709t2"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					Generic.DamageCharFunc.Invoke((IPlayable)s, target, 5, false);
					List<Minion> row = c.Opponent.BoardZone.ToList();
					int index = row.IndexOf(target);
					if (index > 0 && row[index - 1] is not Location && !row[index - 1].ToBeDestroyed)
						Generic.DamageCharFunc.Invoke((IPlayable)s, row[index - 1], 2, false);
					if (index + 1 < row.Count && row[index + 1] is not Location && !row[index + 1].ToBeDestroyed)
						Generic.DamageCharFunc.Invoke((IPlayable)s, row[index + 1], 2, false);
				})
			});
			cards["TID_709t3"] = new CardDef(new Power { PowerTask = new ArmorTask(8) });

			cards["TID_710"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable minion in c.DeckZone.Where(p => p.Card.Type == CardType.MINION && p.Card[GameTag.BATTLECRY] > 0).ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("TID_710e"), (IPlayable)s, minion);
				})
			});
			cards["TID_710e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			cards["TID_717"] = new CardDef(OptionalMinionTarget, new Power
			{
				TargetingCondition = new SelfCondition(card => card is IPlayable playable &&
					CardEventCounters.PlayedWhileHeld(playable,
						p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Shadow)),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion source) || !(t is Minion target) || !CardEventCounters.PlayedWhileHeld(source,
						p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Shadow))
						return;
					if (target.ToBeDestroyed || target.Untouchable)
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("TID_717e"), source, target);
					Generic.AddEnchantmentBlock(g, Cards.FromId("TID_717e2"), source, source);
				})
			})
			{
				TargetingPredicate = target => target is Minion && !(target is Location)
			};
			cards["TID_717e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-2)) });
			cards["TID_717e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });
			cards["TID_717e2b"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });
			cards["TID_717eb"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-2)) });

			cards["TID_718"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in c.Opponent.HandZone.ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("TID_718e2"), (IPlayable)s, card, 3);
				})
			});
			cards["TID_718e"] = new CardDef(new Power());
			cards["TID_718e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment marker) || !(marker.Target is IPlayable card))
							return;
						if (!(card.Zone is HandZone) || card.Controller == c)
						{
							marker.Remove();
							return;
						}
						if (--marker[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						marker.Remove();
						Generic.RemoveFromZone.Invoke(card.Controller, card);
						card.Controller.GraveyardZone.Add(card);
					})
				}
			});

			cards["TID_719"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("TID_719e"), (IPlayable)s, c.Opponent))
			});
			cards["TID_719e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentPlayer != c)
							((Enchantment)s).Remove();
					})
				}
			});
		}

		internal static void OnSpellCast(Game game, Controller controller, IPlayable spell)
		{
			if (!(spell is Spell) || spell.Controller != controller)
				return;
			string form = spell.Card[GameTag.SPELL_SCHOOL] == Fire ? "TID_709t2" :
				spell.Card[GameTag.SPELL_SCHOOL] == Frost ? "TID_709t3" :
				spell.Card[GameTag.SPELL_SCHOOL] == Arcane ? "TID_709t" : null;
			if (form == null)
				return;
			foreach (IPlayable card in controller.HandZone.Where(p => p.Card.Id == "TID_709").ToArray())
				Generic.ChangeEntityBlock(controller, card, Cards.FromId(form), false);
		}

		internal static void OnShatter(Game game, Controller controller)
		{
			foreach (Minion minion in controller.BoardZone.Where(m => m.Card.Id == "TIME_101" && !m.IsSilenced).ToArray())
				new DamageTask(2, EntityType.OP_MINIONS).Process(game, controller, minion, null);
		}
	}
}
