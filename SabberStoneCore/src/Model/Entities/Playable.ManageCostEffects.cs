using System;
using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;

namespace SabberStoneCore.Model.Entities
{
	public partial class Playable
	{
		internal class CostManager
		{
			private readonly List<(EffectOperator Operator, int Value, int Minimum)> _costEffects =
				new List<(EffectOperator, int, int)>();
			private readonly List<(EffectOperator Operator, int Value)> _costEnchantments =
				new List<(EffectOperator Operator, int Value)>();

			private int _cachedValue;
			private int _boundedCostAuras;
			private bool _toBeUpdated;
			private AdaptiveCostEffect _adaptiveCostEffect;

			public CostManager()
			{
				_toBeUpdated = true;
			}

			public CostManager(AdaptiveCostEffect adaptiveEffect)
			{
				_adaptiveCostEffect = adaptiveEffect;
			}

			private CostManager(CostManager original)
			{
				_cachedValue = original._cachedValue;
				_toBeUpdated = original._toBeUpdated;
				_costEffects.AddRange(original._costEffects);
				_costEnchantments.AddRange(original._costEnchantments);
				_boundedCostAuras = original._boundedCostAuras;
			}

			public int CachedValue
			{
				get => _cachedValue;
				set => _cachedValue = value;
			}

			/// <summary>
			/// Apply a new Cost effect of an <see cref="Aura"/>
			/// </summary>
			public void AddCostAura(EffectOperator @operator, int value, int minimum)
			{
				_costEffects.Add((@operator, value, minimum));
				if (minimum > 0)
					_boundedCostAuras++;
				if (_boundedCostAuras > 0)
				{
					_toBeUpdated = true;
					return;
				}

				switch (@operator)
				{
					case EffectOperator.ADD:
						_cachedValue += value;
						break;
					case EffectOperator.SUB:
						_cachedValue -= value;
						break;
					case EffectOperator.SET:
						_cachedValue = value;
						break;
				}
			}

			/// <summary>
			/// Remove an applied Cost effect of an <see cref="Aura"/>.
			/// </summary>
			/// <exception cref="KeyNotFoundException"></exception>
			public void RemoveCostAura(EffectOperator @operator, int value, int minimum)
			{
				// TODO: Fix the behaviour when adaptive cost effect + redraw
				if (!_costEffects.Remove((@operator, value, minimum)))
					//throw new KeyNotFoundException($"Can't remove cost aura [{@operator} {value}]");
					return;
				if (minimum > 0)
					_boundedCostAuras--;
				if (minimum > 0 || _boundedCostAuras > 0)
				{
					_toBeUpdated = true;
					return;
				}

				switch (@operator)
				{
					case EffectOperator.SUB:
						_cachedValue += value;
						break;
					case EffectOperator.ADD:
						_cachedValue -= value;
						break;
					case EffectOperator.SET:
						_toBeUpdated = true;
						break;
				}

			}

			/// <summary>
			/// Activate <see cref="AdaptiveCostEffect"/> to calculate and reflect its result.
			/// </summary>
			public void ActivateAdaptiveEffect(AdaptiveCostEffect adaptiveCostEffect)
			{
				_adaptiveCostEffect = adaptiveCostEffect;
			}

			/// <summary>
			/// Tie in for <see cref="AdaptiveCostEffectObsolete"/> to calculate and reflect its result.
			/// </summary>
			public void UpdateAdaptiveEffect(int setValue = -1)
			{
				if (setValue > 0)
					_cachedValue = setValue;
				else
					_toBeUpdated = true;
			}

			public void DeactivateAdaptiveEffect()
			{
				_adaptiveCostEffect = null;
			}

			/// <summary>
			/// Add a new permanent cost enchantment effect
			/// </summary>
			public void AddCostEnchantment(EffectOperator @operator, int value)
			{
				_costEnchantments.Add((@operator, value));
				if (_boundedCostAuras > 0)
				{
					_toBeUpdated = true;
					return;
				}
				ref int c = ref _cachedValue;

				switch (@operator)
				{
					case EffectOperator.SUB:
						c -= value;
						break;
					case EffectOperator.ADD:
						c += value;
						break;
					case EffectOperator.SET:
						_toBeUpdated = true;
						break;
				}

			}

			public int GetCost(int c)
			{
				int cost = _toBeUpdated ? GetCostInternal(c) : _cachedValue;

				return cost > 0 ? cost : 0;
			}

			internal void QueueUpdate()
			{
				_toBeUpdated = true;
			}

			internal void QueueBoundedUpdate()
			{
				if (_boundedCostAuras > 0)
					_toBeUpdated = true;
			}

			/// <summary>
			/// Applies older entity's cost enchantments to the new one.
			/// </summary>
			/// <param name="newCardCost"></param>
			/// <returns></returns>
			internal int EntityChanged(int newCardCost)
			{
				for (int i = 0; i < _costEnchantments.Count; i++)
				{
					(EffectOperator @operator, int value) = _costEnchantments[i];
					switch (@operator)
					{
						case EffectOperator.SUB:
							newCardCost -= value;
							break;
						case EffectOperator.ADD:
							newCardCost += value;
							break;
						case EffectOperator.SET:
							newCardCost = value;
							break;
					}
				}

				newCardCost = GetCostInternal(newCardCost);

				return newCardCost > 0 ? newCardCost : 0;
			}

			private int GetCostInternal(int c)
			{
				// 1. Get cost with enchantments first (c)
				// e.g. Emperor Thaurissan

				// 2. Apply cost aura effects next. (e.g. Naga Sea Witch, Sorcerer's Apprentice)
				var effects = _costEffects;
				for (int i = 0; i < effects.Count; i++)
				{
					var e = effects[i];
					switch (e.Operator)
					{
						case EffectOperator.ADD:
							c += e.Value;
							break;
						case EffectOperator.SUB:
							if (e.Minimum == 0)
								c -= e.Value;
							else if (c > e.Minimum)
								c = Math.Max(e.Minimum, c - e.Value);
							break;
						case EffectOperator.SET:
							c = e.Value;
							break;
						default:
							throw new ArgumentOutOfRangeException();
					}
				}

				// 3. Lastly apply Adaptive Cost Effect (e.g. Giants)
				c = _adaptiveCostEffect?.Apply(c) ?? c;

				_cachedValue = c;

				_toBeUpdated = false;

				return c;
			}

			public CostManager Clone()
			{
				return new CostManager(this);
			}
		}

		internal CostManager _costManager;
		internal int? _modifiedCost;
		// Shatter recombines the actual operations: two SET(5) effects still cost 5.
		internal List<IEffect> ShatterCostEffects;

		internal void RecordShatterCost(IEffect effect)
		{
			if (Card[GameTag.SHATTER] == 1 || Card[GameTag.SHATTERED] == 1)
				(ShatterCostEffects ?? (ShatterCostEffects = new List<IEffect>())).Add(effect);
		}

		public int Cost
		{
			get
			{
				if (CardSets.Standard.RevCardsGen.BonelordMakesCardFree(this))
					return 0;

				int cost = _costManager?.GetCost(_modifiedCost ?? (_modifiedCost = Card.Cost).Value) ??
					(_modifiedCost.HasValue ? _modifiedCost < 0 ? 0 : _modifiedCost.Value : (_modifiedCost = Card.Cost).Value);
				if (Zone?.Type == Enums.Zone.HAND && Card[GameTag.OUTCAST] > 0 && Controller[(GameTag)90014] > 0)
					cost = Math.Max(0, cost - 1);
				cost = CardSets.Standard.AnomaliesCardsGen.Cost(this, cost);
				cost = CardSets.Standard.AuraCardsGen.Cost(this, cost);
				cost = CardSets.Standard.SpaceSpaceCardsGen.Cost(this, cost);
				cost = CardSets.Standard.HeroesCardsGen.HandCost(this, cost);
				return CardSets.Standard.CoreMechanics.Cost(this, CardSets.Standard.ThirdCardsGen.FrostFeverCost(this, cost));
			}
			set
			{
				_modifiedCost = value;
				_costManager?.QueueBoundedUpdate();
				RecordShatterCost(Effects.SetCost(value));

				if (_history)
					Game.PowerHistory.Add(PowerHistoryBuilder.TagChange(Id, GameTag.COST, Cost));
			}
		}

		internal void ResetCost()
		{
			_costManager = null;
			_modifiedCost = null;
			ShatterCostEffects = null;
			if (OngoingEffect is AdaptiveCostEffect ace)
				ace.Remove();

			if (_history)
				Game.PowerHistory.Add(PowerHistoryBuilder.TagChange(Id, GameTag.COST, Card.Cost));
		}

		public override int this[GameTag t]
		{
			get => t == GameTag.COST ? Cost : base[t];
			set
			{
				if (t == GameTag.COST)
					Cost = value;
				else
					base[t] = value;
			}
		}
	}
}
