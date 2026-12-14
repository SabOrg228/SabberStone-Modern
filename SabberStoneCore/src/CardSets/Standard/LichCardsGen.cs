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
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Card definitions for the Return of the Lich King snapshot rows owned by this batch.
	/// Effects follow the card text and use the engine's public play, summon, trigger and death paths.
	/// </summary>
	internal static class LichCardsGen
	{
		private const int ArcaneSpellSchool = 1;
		private const string ArmorCostEnchant = "RLK_659e";
		private const string HealthCostEnchant = "RLK_927e";
		/// <summary>Engine-only per-corpse turn marker written by Game.DeathProcessingAndAuraUpdate.</summary>
		internal const GameTag MostRecentDeathTurn = (GameTag)90703;

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyUndeadTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 },
			{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.UNDEAD }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyCharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static Minion Resurrect(Game g, Controller c, IEntity source, Func<IPlayable, bool> filter)
		{
			IPlayable dead = M74.RandomOf(g, c.GraveyardZone
				.Where(p => p is Minion && !(p is Location) && SelfCondition.IsDead.Eval(p) && filter(p))
				.ToList());
			return dead == null ? null : M85.Summon(g, c, source, dead.Card);
		}

		private static void ResurrectAll(Game g, Controller c, IEntity source, Func<IPlayable, bool> filter)
		{
			foreach (IPlayable dead in c.GraveyardZone
				.Where(p => p is Minion && !(p is Location) && SelfCondition.IsDead.Eval(p) && filter(p))
				.ToList())
			{
				if (c.BoardZone.IsFull)
					break;
				M85.Summon(g, c, source, dead.Card);
			}
		}

		private static bool UndeadDiedAfterLastTurn(Controller c) =>
			c[CombatCardsGen.LastUndeadDeathTurn] >
			c[CombatCardsGen.LastCompletedUndeadOwnerTurn];

		/// <summary>
		/// Shared play-path hook for Anub'Rekhan. The controller enchantment carries the
		/// remaining count in TAG_SCRIPT_DATA_NUM_1 so legality queries remain side-effect free.
		/// </summary>
		internal static bool CostsArmorMinion(IPlayable playable) =>
			playable != null && playable.Card?.Type == CardType.MINION &&
			playable.Controller != null && playable.Zone == playable.Controller.HandZone &&
			playable.Controller.AppliedEnchantments?.Any(e => e.Card.Id == ArmorCostEnchant && e.ScriptTag1 > 0) == true;

		/// <summary>Consumes one Anub'Rekhan armor charge after the payment succeeds.</summary>
		internal static void ConsumeArmorMinion(IPlayable playable)
		{
			Enchantment marker = playable?.Controller?.AppliedEnchantments?
				.FirstOrDefault(e => e.Card.Id == ArmorCostEnchant && e.ScriptTag1 > 0);
			if (marker == null)
				return;

			if (marker.ScriptTag1 <= 1)
				marker.Remove();
			else
				marker[GameTag.TAG_SCRIPT_DATA_NUM_1] = marker.ScriptTag1 - 1;
		}

		internal static bool CostsHealthMinion(IPlayable playable) =>
			playable.Card.Type == CardType.MINION && Cards.IsClassCard(playable.Card, CardClass.PALADIN) &&
			playable.Zone == playable.Controller.HandZone &&
			playable.Controller.AppliedEnchantments?.Exists(e => e.Card.Id == HealthCostEnchant) == true;

		internal static void ConsumeHealthMinion(IPlayable playable)
		{
			if (CostsHealthMinion(playable))
				playable.Controller.AppliedEnchantments.Find(e => e.Card.Id == HealthCostEnchant).Remove();
		}

		internal static void OnHauntedCardPlayed(Game game, Controller player, IPlayable card)
		{
			Enchantment[] haunts = card.AppliedEnchantments?.Where(e => e.Card.Id == "RLK_822e2").ToArray();
			if (haunts == null)
				return;

			foreach (Enchantment haunt in haunts)
			{
				haunt.Remove();
				M85.Summon(game, player, card, Cards.FromId("RLK_822t"));
			}
		}

		private static void SetHealthToOne(Game g, IEntity source, Minion target)
		{
			if (target == null || target.ToBeDestroyed || target.IsDead)
				return;
			target.Damage = 0;
			M74.Enchant(g, source, target, "RLK_827e");
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Blazing Power: +1/+1 for each damaged friendly character, including the target.
			cards["RLK_605"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					int damaged = c.Hero.Damage > 0 ? 1 : 0;
					damaged += M74.Row(c).Count(m => m.Damage > 0);
					M74.Enchant(g, s, target, "RLK_605e", 1 + damaged);
				})
			});
			cards["RLK_605e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(0)) { UseScriptTag = true }
			});

			// Unending Swarm: resurrect every friendly dead minion with printed cost at most 2.
			cards["RLK_652"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					ResurrectAll(g, c, s, p => p.Card.Cost <= 2))
			});

			// Underking already has the same snapshot behavior in the core definitions.
			cards["RLK_657"] = new CardDef(new Power
			{
				PowerTask = new ArmorTask(6),
				DeathrattleTask = new ArmorTask(6)
			});

			// Elder Nadox: destroy a friendly Undead, then give all friendly minions that Attack.
			cards["RLK_658"] = new CardDef(FriendlyUndeadTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion undead) || undead.Controller != c || undead.IsDead || undead.ToBeDestroyed)
						return;
					int attack = undead.AttackDamage;
					undead.Destroy();
					foreach (Minion minion in M74.Row(c).Where(m => !m.IsDead && !m.ToBeDestroyed).ToList())
						M74.Enchant(g, s, minion, "RLK_658e", attack);
				})
			});
			cards["RLK_658e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true }
			});

			// Anub'Rekhan: the controller marker is consumed by the shared payment hook.
			cards["RLK_659"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					c.Hero.GainArmor((IPlayable)s, 5);
					Generic.AddEnchantmentBlock(g, Cards.FromId(ArmorCostEnchant), (IPlayable)s, c, 3);
				})
			});
			cards[ArmorCostEnchant] = new CardDef(new Power
			{
				// The turn-end trigger both makes this a real controller enchantment and
				// expires the remaining charges when the current turn ends.
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = RemoveEnchantmentTask.Task
				}
			});
			cards["RLK_659e2"] = new CardDef(new Power());

			// Sanctum Spellbender redirects an opponent's targeted spell once the target exists.
			cards["RLK_677"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TARGET)
				{
					TriggerSource = TriggerSource.ALL,
					OwnerCondition = (owner, source) =>
					{
						if (!(source is Spell spell) || spell.Controller == owner.Controller || owner.Zone != owner.Controller.BoardZone)
							return false;
						if (!(owner is Minion))
							return false;
						return owner.Game.CurrentEventData?.EventTarget is Minion original &&
							original.Id != owner.Id && spell.CardTarget == original.Id;
					},
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion spellbender && g.CurrentEventData?.EventSource is Spell spell)
							spell.CardTarget = spellbender.Id;
					})
				}
			});

			// Bonecaller: resurrect a random friendly Undead that died this game.
			cards["RLK_813"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					Resurrect(g, c, s, p => p.Card.IsRace(Race.UNDEAD)))
			});

			// Eversong Portal: Spell Damage improves the number of 4/4 Rush Lynxes.
			cards["RLK_819"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int amount = Generic.SpellDamageAmount((Spell)s, 1);
					for (int i = 0; i < amount && !c.BoardZone.IsFull; i++)
						M85.Summon(g, c, s, Cards.FromId("RLK_819t"));
				})
			});
			cards["RLK_819t"] = new CardDef(new Power());

			// Scourge Tamer uses the engine's native custom-Zombeast choice action.
			cards["RLK_821"] = new CardDef(new Power { PowerTask = SpecificTask.BuildABeast });

			// Haunting Nightmare: a random hand card receives the Soldier summon trigger.
			cards["RLK_822"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable haunted = M74.RandomOf(g, c.HandZone.ToList());
					if (haunted == null)
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("RLK_822e2"), (IPlayable)s, haunted);
				})
			});
			cards["RLK_822e"] = new CardDef(new Power());
			cards["RLK_822e2"] = new CardDef();
			cards["RLK_822t"] = new CardDef(new Power());

			// Arms Dealer: after a friendly Undead is summoned, give that minion +1 Attack.
			cards["RLK_824"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Minion minion && minion.Card.IsRace(Race.UNDEAD)),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion summoned && summoned.Card.IsRace(Race.UNDEAD) && !summoned.IsDead)
							M74.Enchant(g, s, summoned, "RLK_824e");
					})
				}
			});
			cards["RLK_824e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// Shockspitter: deal 1 plus the lifetime hero-attack count to the selected enemy character.
			cards["RLK_825"] = new CardDef(EnemyCharacterTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is ICharacter target)
							Generic.DamageCharFunc.Invoke((IPlayable)s, target, 1 + c.NumHeroAttacksThisGame, false);
					})
			});

			// Silvermoon Farstrider: Arcane is spell-school value 1 in this snapshot.
			cards["RLK_826"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable spell in c.HandZone.Where(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == ArcaneSpellSchool).ToList())
						M74.Enchant(g, s, spell, "RLK_826e");
				})
			});
			cards["RLK_826e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1))
			});

			// Keeneye Spotter: before combat damage, set the minion attacked by the owner's hero to 1 Health.
			cards["RLK_827"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					Condition = new SelfCondition(p =>
						p.Game.CurrentEventData?.EventTarget is Minion target && target.Controller == p.Controller.Opponent),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is Minion target)
							SetHealthToOne(g, s, target);
					})
				}
			});
			cards["RLK_827e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) });

			// High Cultist Basaleph: resurrect only friendly Undead whose individual death turn is after the owner's last turn.
			cards["RLK_832"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					ResurrectAll(g, c, s, p => p.Card.IsRace(Race.UNDEAD) &&
						p[MostRecentDeathTurn] > c[CombatCardsGen.LastCompletedUndeadOwnerTurn]))
			});

			// From De Other Side: copy each minion in hand, make the copies attack random enemy minions,
			// then destroy the copies. The hand snapshot prevents summoned copies from being copied again.
			cards["RLK_911"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] handMinions = c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToArray();
					var summoned = new List<Minion>();
					foreach (IPlayable handMinion in handMinions)
					{
						if (c.BoardZone.IsFull)
							break;
						if (!(Generic.Copy(c, (IPlayable)s, handMinion, Zone.PLAY, summon: false) is Minion copy))
							continue;
						Generic.SummonBlock.Invoke(g, copy, -1, s);
						if (copy.Zone?.Type == Zone.PLAY)
							summoned.Add(copy);
					}
					foreach (Minion copy in summoned)
					{
						if (copy.Zone != c.BoardZone || !M85.Alive(copy))
							continue;
						Minion enemy = M74.RandomOf(g, M85.EnemyMinions(c));
						if (enemy != null && Generic.AttackBlock.Invoke(c, copy, enemy, true, true))
							c.NumOptionsPlayedThisTurn--;
					}
					foreach (Minion copy in summoned)
						if (copy.Zone == c.BoardZone && !copy.ToBeDestroyed)
							copy.Destroy();
				})
			});

			// Scourge Troll is handled by the shared deathrattle hook so attached deathrattles
			// are duplicated without adding a second root death trigger.
			cards["RLK_912"] = new CardDef();

			// Daring Drake: holding any Dragon grants +1/+1.
			cards["RLK_916"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Any(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DRAGON)))
						M74.Enchant(g, s, (Minion)s, "RLK_916e");
				})
			});
			cards["RLK_916e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// Blood Crusader: the next Paladin minion this turn costs Health instead of Mana.
			cards["RLK_927"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask(HealthCostEnchant, EntityType.CONTROLLER)
			});
			cards[HealthCostEnchant] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			// Translocation Instructor: return the selected enemy minion to its deck and summon a random
			// minion taken from that same deck under its original controller.
			cards["RLK_950"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion selected) || selected.Controller != c.Opponent || selected.Zone != c.Opponent.BoardZone)
						return;
					IPlayable[] deck = c.Opponent.DeckZone.GetAll();
					Minion replacement = M74.RandomOf(g, deck
						.Where(p => p.Card.Type == CardType.MINION).OfType<Minion>().ToArray());
					if (replacement == null)
						return;

					int boardPosition = selected.ZonePosition;
					int deckPosition = Array.IndexOf(deck, replacement);
					c.Opponent.BoardZone.Remove(selected);
					selected.Reset();
					c.Opponent.DeckZone.Remove(replacement);
					c.Opponent.DeckZone.Add(selected, deckPosition);
					Generic.SummonBlock.Invoke(g, replacement, boardPosition, s);
				})
			});

			// Nerubian Flyer: summon the token only after a friendly Undead death after the owner's last turn.
			cards["RLK_956"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (UndeadDiedAfterLastTurn(c))
						M85.Summon(g, c, s, Cards.FromId("RLK_956t"));
				})
			});
			cards["RLK_956t"] = new CardDef(new Power());
		}
	}
}
