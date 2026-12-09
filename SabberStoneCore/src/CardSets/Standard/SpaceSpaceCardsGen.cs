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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SpaceSpaceCardsGen
	{
		private const GameTag AdjacentPlays = GameTag.TAG_SCRIPT_DATA_NUM_1;
		private const string Navigator = "GDB_444e";
		private const string Maladaar = "GDB_470e";

		private static bool Draenei(IPlayable card) => card is Minion && card.Card.IsRace(Race.DRAENEI);

		private static bool StarshipTarget(ICharacter target) => target is Minion &&
			(target[GameTag.STARSHIP_PIECE] > 0 || target.Card[GameTag.STARSHIP] > 0);

		internal static void MarkAdjacentPlay(IPlayable adjacent)
		{
			if (adjacent.Card.Id == "GDB_341")
				adjacent[AdjacentPlays]++;
		}

		internal static void ResetAdjacentPlay(IPlayable card)
		{
			if (card.Card.Id == "GDB_341")
				card.NativeTags.Remove(AdjacentPlays);
		}

		internal static int Cost(IPlayable card, int cost)
		{
			if (card.Zone != card.Controller.HandZone)
				return cost;
			if (card.Card.Id == "GDB_341")
				cost -= card[AdjacentPlays];
			if (Draenei(card) && card.Controller.AppliedEnchantments != null)
				cost -= 2 * card.Controller.AppliedEnchantments.Count(e => e.Card.Id == Navigator);
			return Math.Max(0, cost);
		}

		internal static bool CostsCorpses(IPlayable card) => card.Zone == card.Controller.HandZone &&
			card.Controller.AppliedEnchantments?.Any(e => e.Card.Id == Maladaar) == true;

		internal static void ConsumeCorpseCost(IPlayable card)
		{
			foreach (Enchantment marker in card.Controller.AppliedEnchantments?.Where(e => e.Card.Id == Maladaar).ToArray()
				?? Array.Empty<Enchantment>())
				marker.Remove();
		}

		private static CardDef FutureDraenei(Action<Controller, Enchantment, Minion> effect) => new CardDef(new Power
		{
			Trigger = new Trigger(TriggerType.PLAY_MINION)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Enchantment marker && t is Minion minion && Draenei(minion))
					{
						marker.Remove();
						effect(c, marker, minion);
					}
				})
			}
		});

		private static CardDef AddControllerEffect(string id) => new CardDef(new Power
		{
			PowerTask = new AddEnchantmentTask(id, EntityType.CONTROLLER)
		});

		private static CardDef StatsEnchant(params IEffect[] effects) => new CardDef(new Power
		{
			Enchant = new Enchant(effects)
		});

		private static Dictionary<PlayReq, int> TargetMinion(bool optional = false) => new Dictionary<PlayReq, int>
		{
			{ optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["GDB_135"] = AddControllerEffect("GDB_135e");
			cards["GDB_135e"] = FutureDraenei((c, e, m) => c.UsedMana = Math.Max(0, c.UsedMana - m.AttackDamage));
			cards["GDB_140"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M74.Enchant(g, s, c, "GDB_140e", 3))
			});
			Power celestial = M81.Objective(TriggerType.TURN_END, (g, c, e) => { });
			celestial.Aura = new CelestialAura();
			cards["GDB_140e"] = new CardDef(celestial);
			cards["GDB_228"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count(Draenei)),
				PowerTask = new DrawTask(2)
			});
			cards["GDB_231"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable card in c.HandZone.Where(Draenei).ToArray())
							M74.Enchant(g, s, card, "GDB_231e");
					})
				}
			});
			cards["GDB_231e"] = StatsEnchant(Effects.Attack_N(2));
			cards["GDB_232"] = AddControllerEffect("GDB_232e");
			cards["GDB_232e"] = FutureDraenei((c, e, m) =>
			{
				if (m.AttackDamage > 0)
					M74.Enchant(c.Game, e, c.Hero, "GDB_232e2", m.AttackDamage);
			});
			cards["GDB_232e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true }
			});
			cards["GDB_233"] = new CardDef(new Power { PowerTask = new CustomTask(DwarfPlanet) });
			cards["GDB_235"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M74.Row(c).Where(m => m.Card.Id != "GDB_235" && !m.ToBeDestroyed))
						{
						m[GameTag.EXTRA_ATTACKS_THIS_TURN]++;
						bool wasReadyToAttack = m.TitanEnteredPlayTurn != g.Turn || m.HasCharge || m.AttackableByRush ||
							TitanMechanics.IsTitan(m) || OldGodMechanics.IsOldGod(m);
						if (wasReadyToAttack && m.NumAttacksThisTurn < TitanMechanics.AttackAllowance(m))
							m.IsExhausted = false;
						}
					})
				}
			});
			Dictionary<PlayReq, int> vulperaTarget = TargetMinion(optional: true);
			vulperaTarget.Add(PlayReq.REQ_ENEMY_TARGET, 0);
			cards["GDB_340"] = new CardDef(vulperaTarget, new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET)
			}) { TargetingPredicate = StarshipTarget };
			cards["GDB_341"] = new CardDef();
			cards["GDB_440"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Health + c.Opponent.Hero.Health == 42)
						M74.Enchant(g, s, c.Hero, "GDB_440e", 42);
				})
			});
			cards["GDB_440e"] = new CardDef(new Power { Enchant = Enchants.Enchants.SetHealthScriptTag });
			cards["GDB_441"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.OVERHEAL)
				{
					TriggerSource = TriggerSource.ALL_MINIONS_EXCEPT_SELF,
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M74.Enchant(g, s, t, "GDB_441e", g.CurrentEventData.EventNumber))
				}
			});
			cards["GDB_441e"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddHealthScriptTag });
			cards["GDB_443"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M64.DiscoverFromDeck(g, c, s, p => p is Spell,
					(game, controller, source, drawn) => M85.ReduceCost(game, source, drawn, 5)))
			});
			cards["GDB_444"] = AddControllerEffect(Navigator);
			cards[Navigator] = FutureDraenei((c, e, m) => Generic.ApplyOverload(c, m, 2, c.Game.History));
			cards["GDB_466"] = new CardDef();
			cards["GDB_466e"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion ship)
						StarshipMechanics.SummonCopy(ship);
				})
			});
			cards["GDB_470"] = AddControllerEffect(Maladaar);
			cards[Maladaar] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});
			cards["GDB_473"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET), new CustomTask((g, c, s, t, st) =>
					M63.AddToHand(c, s, EngineCrewmateCardsGen.RandomCrewmate(g))))
			});
			cards["GDB_476"] = new CardDef(TargetMinion(), new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var minion = (Minion)t;
					if (StarshipMechanics.Construction(c) != null)
						M74.RandomOf(g, minion.GetAdjacentMinions().Where(m => !m.ToBeDestroyed).ToArray())?.Destroy();
					minion.Destroy();
				})
			});
			cards["GDB_478"] = new CardDef(new Power { PowerTask = new CustomTask(AssimilatingBlight) });
			cards["GDB_723"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3 && !c.HandZone.IsFull; i++)
						M64.AddTemporary(g, c, s, M63.RandomCard(g, card => card.Type == CardType.MINION && card.IsRace(Race.DRAENEI)));
				})
			});
		}

		private static void DwarfPlanet(Game g, Controller c, IEntity source, IPlayable target, TaskStack stack)
		{
			Card[] pool = M63.FormatPool(g).Where(card => card.Type == CardType.MINION && card.Cost == 2).ToArray();
			var attackers = new List<Minion>();
			int openSlots = c.BoardZone.MaxSize - c.BoardZone.Count;
			for (int i = 0; i < openSlots && !c.BoardZone.IsFull && pool.Length > 0; i++)
			{
				var summoned = (Minion)Entity.FromCard(c, M74.RandomOf(g, pool));
				summoned[GameTag.DISPLAYED_CREATOR] = source.Id;
				Generic.SummonBlock(g, summoned, -1, source);
				attackers.Add(summoned);
			}
			foreach (Minion attacker in attackers)
			{
				if (attacker.Zone != c.BoardZone || attacker.Untouchable || attacker.ToBeDestroyed || g.State != State.RUNNING)
					continue;
				var enemies = M74.Row(c.Opponent).Where(m => !m.ToBeDestroyed).Cast<ICharacter>().ToList();
				if (!attacker.CantAttackHeroes && !c.Opponent.Hero.ToBeDestroyed)
					enemies.Add(c.Opponent.Hero);
				ICharacter enemy = M74.RandomOf(g, enemies);
				if (enemy != null && Generic.AttackBlock(c, attacker, enemy, true, false))
					c.NumOptionsPlayedThisTurn--;
			}
		}

		private static void AssimilatingBlight(Game g, Controller c, IEntity source, IPlayable target, TaskStack stack)
		{
			Card[] offers = M64.DiscoverChoices(g, c, card => card.Type == CardType.MINION && card.Cost == 3 && card.Deathrattle);
			if (offers.Length == 0)
				return;
			Generic.CreateChoiceCards(c, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, null);
			M64.LastChoice(c).BeforeSummonTask = new CustomTask((game, controller, s, picked, st) => picked[GameTag.REBORN] = 1);
		}

		private sealed class CelestialAura : IAura
		{
			private int _targetId;
			private int _attackBonus;
			private int _healthBonus;
			public IPlayable Owner { get; private set; }

			public void Activate(IPlayable owner) => AddToGame(owner, new CelestialAura());

			public void Clone(IPlayable owner) => AddToGame(owner, new CelestialAura
			{
				_targetId = _targetId,
				_attackBonus = _attackBonus,
				_healthBonus = _healthBonus
			});

			private static void AddToGame(IPlayable owner, CelestialAura aura)
			{
				aura.Owner = owner;
				owner.OngoingEffect = aura;
				owner.Game.Auras.Add(aura);
			}

			public void Update()
			{
				Controller c = Owner.Controller;
				Minion target = null;
				if (c.AppliedEnchantments.FirstOrDefault(e => e.Card.Id == Owner.Card.Id) == Owner)
					foreach (Minion minion in c.BoardZone)
					{
						if (minion.Untouchable || minion.ToBeDestroyed || minion.Card.Type != CardType.MINION)
							continue;
						if (target != null)
						{
							target = null;
							break;
						}
						target = minion;
					}
				if ((target?.Id ?? 0) == _targetId)
					return;
				Withdraw();
				if (target == null)
					return;
				_targetId = target.Id;
				// Preserve existing damage and withdraw only this aura's adjustment.
				_attackBonus = 10 - target.AttackDamage;
				_healthBonus = 10 - target.BaseHealth;
				Effects.Attack_N(_attackBonus).ApplyAuraTo(target);
				new Effect(GameTag.HEALTH, EffectOperator.ADD, _healthBonus).ApplyAuraTo(target);
			}

			private void Withdraw()
			{
				if (_targetId != 0 && Owner.Game.IdEntityDic.TryGetValue(_targetId, out IPlayable former) && former.AuraEffects != null)
				{
					Effects.Attack_N(_attackBonus).RemoveAuraFrom(former);
					new Effect(GameTag.HEALTH, EffectOperator.ADD, _healthBonus).RemoveAuraFrom(former);
				}
				_targetId = 0;
			}

			public void Remove()
			{
				Withdraw();
				Owner.OngoingEffect = null;
				Owner.Game.Auras.Remove(this);
			}
		}
	}
}
