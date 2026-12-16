using System;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Enchants
{
	internal readonly struct GenericEffect<TAttr, T> : IEffect where TAttr : Attr<T> where T : Playable
	{
		private readonly TAttr _attr;
		private readonly EffectOperator _operator;
		private readonly int _value;

		internal GenericEffect(TAttr attr, EffectOperator @operator, int value)
		{
			_attr = attr;
			_operator = @operator;
			_value = value;
		}

		public void ApplyTo(T entity)
		{
			_attr.Apply(entity, _operator, _value);
		}

		public void ApplyAuraTo(T playable)
		{
			_attr.ApplyAura(playable, _operator, _value);
		}

		public void RemoveFrom(T entity)
		{
			_attr.Remove(entity, _operator, _value);
		}

		public void RemoveAuraFrom(T playable)
		{
			_attr.RemoveAura(playable, _operator, _value);
		}

		void IEffect.ApplyTo(IEntity entity, bool oneTurnEffect)
		{
			if (!(entity is T playable))
				return;

			if (oneTurnEffect)
				playable.Game.OneTurnEffects.Add((playable.Id, this));

			int previous = 0;
			if (playable is Character character && (_attr.Tag == GameTag.ATK || _attr.Tag == GameTag.HEALTH))
				previous = _attr.Tag == GameTag.ATK ? character.AttackDamage : character.BaseHealth;

			ApplyTo(playable);

			if (playable is Character changed && (_attr.Tag == GameTag.ATK || _attr.Tag == GameTag.HEALTH))
			{
				int current = _attr.Tag == GameTag.ATK ? changed.AttackDamage : changed.BaseHealth;
				CardSets.Standard.ChaoticTendrilCardsGen.OnSaidanStatChanged(changed, _attr.Tag, current - previous, oneTurnEffect);
				if (_attr.Tag == GameTag.ATK)
				{
					CardSets.Standard.EngineCrewmateCardsGen.OnHeroAttackGained(changed, current - previous);
					CardSets.Standard.ServiceAceCardsGen.OnAttackGained(changed, current - previous);
				}
			}
		}

		void IEffect.ApplyAuraTo(IPlayable playable)
		{
			if (!(playable is T p))
				return;

			ApplyAuraTo(p);
		}

		void IEffect.RemoveFrom(IEntity entity)
		{
			if (!(entity is T playable))
				return;

			RemoveFrom(playable);
		}

		void IEffect.RemoveAuraFrom(IPlayable playable)
		{
			if (!(playable is T p))
				return;

			RemoveAuraFrom(p);
		}

		public IEffect ChangeValue(int newValue)
		{
			return new GenericEffect<TAttr, T>(_attr, _operator, newValue);
		}

		GameTag IEffect.Tag => _attr.Tag;
		EffectOperator IEffect.Operator => _operator;
		int IEffect.Value => _value;

		public override string ToString()
		{
			return $"{_operator} {_attr} {_value}";
		}
	}

	internal abstract class Attr<T> where T : Playable
	{
		public abstract void Apply(T entity, EffectOperator @operator, int value);
		public abstract void ApplyAura(T entity, EffectOperator @operator, int value);
		public abstract void Remove(T entity, EffectOperator @operator, int value);
		public abstract void RemoveAura(T entity, EffectOperator @operator, int value);
		public abstract GameTag Tag { get; }

		protected abstract ref int GetAuraRef(AuraEffects auraEffects);
	}

	internal abstract class IntAttr<T> : Attr<T> where T : Playable
	{
		protected abstract ref int? GetRef(T entity);

		protected abstract int GetCardValue(T entity);

		public override void Apply(T entity, EffectOperator @operator, int value)
		{
			ref int? target = ref GetRef(entity);

			if (@operator == EffectOperator.SET)
			{
				target = value;
				return;
			}

			int baseValue = target ?? GetCardValue(entity);

			switch (@operator)
			{
				case EffectOperator.ADD:
					target = baseValue + value;
					break;
				case EffectOperator.SUB:
					target = baseValue - value;
					break;
				case EffectOperator.MUL:
					target = baseValue * value;
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(@operator), @operator, null);
			}
		}

		public override void Remove(T entity, EffectOperator @operator, int value)
		{
			ref int? target = ref GetRef(entity);

			if (!target.HasValue)
				return;

			switch (@operator)
			{
				case EffectOperator.ADD:
					target -= value;
					break;
				case EffectOperator.SUB:
					target += value;
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(@operator), @operator, null);
			}
		}

		public override void ApplyAura(T entity, EffectOperator @operator, int value)
		{
			AuraEffects auraEffects = entity.AuraEffects;
			if (auraEffects == null)
			{
				auraEffects = new AuraEffects(entity.Card.Type);
				entity.AuraEffects = auraEffects;
			}

			ref int target = ref GetAuraRef(auraEffects);

			switch (@operator)
			{
				case EffectOperator.ADD:
					target += value;
					break;
				case EffectOperator.SUB:
					target -= value;
					break;
				case EffectOperator.MUL:
					target *= value;
					break;
				case EffectOperator.SET:
					GetRef(entity) = 0;
					target = value;
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(@operator), @operator, null);
			}
		}

		public override void RemoveAura(T entity, EffectOperator @operator, int value)
		{
			ref int target = ref GetAuraRef(entity.AuraEffects);

			switch (@operator)
			{
				case EffectOperator.ADD:
					target -= value;
					return;
				case EffectOperator.SUB:
					target += value;
					return;
				case EffectOperator.SET:
					target -= value;
					// ApplyAura zeroed the base under a SET aura; without restoring it a minion that loses the aura
					// and gets no new one (Crystal Core's hand aura on a minion played Dormant) is left with 0.
					// Changes made after the SET aura stay on top of the card's value.
					GetRef(entity) = (GetRef(entity) ?? 0) + GetCardValue(entity);
					return;
				default:
					throw new NotImplementedException();
			}
		}
	}

	internal abstract class BoolAttr<T> : Attr<T> where T : Playable
	{
		protected abstract ref bool? GetRef(T entity);

		public override void Apply(T entity, EffectOperator @operator, int value)
		{
			ref bool? target = ref GetRef(entity);

			if (@operator != EffectOperator.SET)
				throw new ArgumentOutOfRangeException(nameof(@operator), @operator, null);

			target = value > 0;
		}

		public override void Remove(T entity, EffectOperator @operator, int value)
		{
			ref bool? target = ref GetRef(entity);

			target = false;
		}

		public override void ApplyAura(T entity, EffectOperator @operator, int value)
		{
			AuraEffects auraEffects = entity.AuraEffects;
			if (auraEffects == null)
			{
				auraEffects = new AuraEffects(entity.Card.Type);
				entity.AuraEffects = auraEffects;
			}

			GetAuraRef(auraEffects)++;
		}

		public override void RemoveAura(T entity, EffectOperator @operator, int value)
		{
			GetAuraRef(entity.AuraEffects)--;
		}
	}

	internal abstract class SelfContainedIntAttr<TSelf, TTarget> : IntAttr<TTarget>
		where TSelf : SelfContainedIntAttr<TSelf, TTarget>, new() where TTarget : Playable
	{
		private static readonly TSelf _singleton = new TSelf();

		public static GenericEffect<TSelf, TTarget> Effect(EffectOperator @operator, int value)
		{
			return new GenericEffect<TSelf, TTarget>(_singleton, @operator, value);
		}
	}

	internal abstract class SelfContainedBoolAttr<TSelf, TTarget> : BoolAttr<TTarget>
		where TSelf : SelfContainedBoolAttr<TSelf, TTarget>, new() where TTarget : Playable
	{
		private static readonly TSelf _singleton = new TSelf();

		public static GenericEffect<TSelf, TTarget> Effect(bool value = true)
		{
			return new GenericEffect<TSelf, TTarget>(_singleton, EffectOperator.SET, value ? 1 : 0);
		}
	}

	internal class Cost : SelfContainedIntAttr<Cost, Playable>
	{
		private static readonly Cost Bounded = new Cost(1);
		private readonly int _minimum;

		public Cost() { }

		private Cost(int minimum) => _minimum = minimum;

		internal static IEffect ReduceAuraToOne(int value) =>
			new GenericEffect<Cost, Playable>(Bounded, EffectOperator.SUB, value);

		public override GameTag Tag => GameTag.COST;

		protected override ref int? GetRef(Playable entity)
		{
			return ref entity._modifiedCost;
		}

		protected override int GetCardValue(Playable entity)
		{
			return entity.Card.Cost;
		}

		protected override ref int GetAuraRef(AuraEffects auraEffects)
		{
			throw new NotImplementedException();
		}

		public override void Apply(Playable entity, EffectOperator @operator, int value)
		{
			base.Apply(entity, @operator, value);

			// A fixed cost cannot be reconstructed from the difference to the old printed cost.
			if (@operator == EffectOperator.SET && entity._costManager == null)
				entity._costManager = new Playable.CostManager();
			entity._costManager?.AddCostEnchantment(@operator, value);
			entity.RecordShatterCost(Effect(@operator, value));
		}

		public override void Remove(Playable entity, EffectOperator @operator, int value)
		{
			base.Remove(entity, @operator, value);
			entity._costManager?.QueueBoundedUpdate();
			if (entity.ShatterCostEffects != null)
			{
				entity.RecordShatterCost(Effect(@operator == EffectOperator.ADD ? EffectOperator.SUB : EffectOperator.ADD, value));
				entity._costManager?.QueueUpdate();
			}
		}

		public override void ApplyAura(Playable entity, EffectOperator @operator, int value)
		{
			Playable.CostManager costManager = entity._costManager;
			if (costManager == null)
			{
				costManager = new Playable.CostManager();
				entity._costManager = costManager;
			}

			costManager.AddCostAura(@operator, value, _minimum);
		}

		public override void RemoveAura(Playable entity, EffectOperator @operator, int value)
		{
			entity._costManager?.RemoveCostAura(@operator, value, _minimum);
		}
	}

	internal class ATK : SelfContainedIntAttr<ATK, Playable>
	{
		public override GameTag Tag => GameTag.ATK;

		protected override ref int? GetRef(Playable entity)
		{
			if (entity is Character c)
				return ref c._modifiedATK;
			throw new NotImplementedException();
		}

		protected override int GetCardValue(Playable entity)
		{
			return entity.Card.ATK;
		}

		protected override ref int GetAuraRef(AuraEffects auraEffects)
		{
			return ref auraEffects._data[3];
		}

		public override void Apply(Playable entity, EffectOperator @operator, int value)
		{
			if (@operator == EffectOperator.SET)
			{
				for (int i = entity.Game.OneTurnEffects.Count - 1; i >= 0; i--)
				{
					(int id, IEffect eff) = entity.Game.OneTurnEffects[i];
					if (id != entity.Id || !(eff is GenericEffect<ATK, Playable>)) continue;
					entity.Game.OneTurnEffects.RemoveAt(i);
				}
			}

			if (entity is Character)
			{
				base.Apply(entity, @operator, value);
				// Lost in the Park: a hero gaining Attack is a quest step
				if (entity is Hero hero && @operator == EffectOperator.ADD && value > 0)
					CardSets.Standard.QuestCardsGen.OnHeroAttackGain(hero, value);
			}
			else
				new Effect(Enums.GameTag.ATK, @operator, value).ApplyTo(entity);
		}

		//public override void ApplyAura(Playable entity, EffectOperator @operator, int value)
		//{
		//	if (entity is Weapon)
		//		entity = entity.Controller.Hero;

		//	base.ApplyAura(entity, @operator, value);
		//}

		//public override void RemoveAura(Playable entity, EffectOperator @operator, int value)
		//{
		//	if (entity is Weapon)
		//		entity = entity.Controller.Hero;

		//	base.RemoveAura(entity, @operator, value);
		//}
	}

	internal class Health : SelfContainedIntAttr<Health, Character>
	{
		public override GameTag Tag => GameTag.HEALTH;

		protected override ref int? GetRef(Character entity)
		{
			return ref entity._modifiedHealth;
		}

		protected override int GetCardValue(Character entity)
		{
			return entity.Card.Health;
		}

		protected override ref int GetAuraRef(AuraEffects auraEffects)
		{
			return ref auraEffects._data[4];
		}

		public override void Apply(Character entity, EffectOperator @operator, int value)
		{
			if (entity is Hero hero)
			{
				if (@operator == EffectOperator.SET && hero.BaseHealth <= value)
				{
					hero.Health = value;
					return;
				}

				int previousHealth = hero.Health;
				if (@operator == EffectOperator.SET)
					hero.Damage = hero.BaseHealth - value;
				else
					base.Apply(hero, @operator, value);
				CardSets.Standard.WildBCardsGen.OnHeroHealthGained(hero, hero.Health - previousHealth);
				return;
			}

			if (@operator == EffectOperator.SET && entity is Minion minion)
			{
				minion.Health = value;
				return;
			}

			base.Apply(entity, @operator, value);
		}

		public override void RemoveAura(Character entity, EffectOperator @operator, int value)
		{
			base.RemoveAura(entity, @operator, value);

			if (@operator == EffectOperator.ADD)
				entity.Damage -= value;
		}
	}

	internal class Stealth : SelfContainedBoolAttr<Stealth, Character>
	{
		public override GameTag Tag => GameTag.STEALTH;

		protected override ref bool? GetRef(Character entity)
		{
			return ref entity._modifiedStealth;
		}

		protected override ref int GetAuraRef(AuraEffects auraEffects)
		{
			throw new NotImplementedException();
		}
	}

	internal class Taunt : SelfContainedBoolAttr<Taunt, Minion>
	{
		public override GameTag Tag => GameTag.TAUNT;

		protected override ref bool? GetRef(Minion entity)
		{
			return ref entity._modifiedTaunt;
		}

		protected override ref int GetAuraRef(AuraEffects auraEffects)
		{
			return ref auraEffects._data[6];
		}
	}

	internal class CantBeTargetedBySpells : SelfContainedBoolAttr<CantBeTargetedBySpells, Character>
	{
		public override GameTag Tag => GameTag.CANT_BE_TARGETED_BY_SPELLS;

		protected override ref int GetAuraRef(AuraEffects auraEffects)
		{
			return ref auraEffects._data[2];
		}

		protected override ref bool? GetRef(Character entity)
		{
			return ref entity._modifiedCantBeTargetedBySpells;
		}
	}
}
