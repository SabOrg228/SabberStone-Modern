using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
// ReSharper disable ObjectCreationAsStatement

namespace SabberStoneCore.Auras
{
	public class AdjacentAura : IAura
	{
		private Minion _left;
		private Minion _right;
		private bool _toBeRemoved;

		private readonly IEffect[] _effects;
		private readonly Minion _owner; 
		private readonly BoardZone _board;
		private readonly bool _history;

		public readonly Card EnchantmentCard;

		/// <summary>Value of the effects, read from the owner when the aura is created (null: the enchantment's own).</summary>
		private readonly Func<IPlayable, int> _value;

		IPlayable IAura.Owner => _owner;
		public bool BoardChanged { get; set; }


		public AdjacentAura(params IEffect[] effects)
		{
			_effects = effects;
		}

		public AdjacentAura(string enchantmentId)
		{
			EnchantmentCard = Cards.FromId(enchantmentId);
			//_effects = EnchantmentCard.Power.Enchant.Effects;
		}

		/// <summary>An adjacent aura whose amount depends on its owner (Herald soldiers: their level).</summary>
		public AdjacentAura(string enchantmentId, Func<IPlayable, int> value) : this(enchantmentId)
		{
			_value = value;
		}

		private AdjacentAura(AdjacentAura prototype, Minion owner, bool cloning) : this()
		{
			EnchantmentCard = prototype.EnchantmentCard;
			_value = prototype._value;
			_effects = prototype._effects ?? EnchantmentCard.Power.Enchant.Effects;
			if (_value != null)
			{
				int value = _value(owner);
				_effects = _effects.Select(e => e.ChangeValue(value)).ToArray();
			}
			_owner = owner;
			_history = owner.Game.History;
			owner.OngoingEffect = this;
			owner.Game.Auras.Add(this);
			_board = owner.Controller.BoardZone;
			_board.AdjacentAuras.Add(this);

			if (cloning)
			{
				if (prototype._left != null)
					_left = (Minion)owner.Game.IdEntityDic[prototype._left.Id];
				if (prototype._right != null)
					_right = (Minion)owner.Game.IdEntityDic[prototype._right.Id];
			}
		}

		public void Update()
		{
			if (_toBeRemoved)
			{
				if (_left != null)
					DeApply(_left);
				if (_right != null)
					DeApply(_right);
				if (_owner.OngoingEffect == this)
					_owner.OngoingEffect = null;
				_owner.Game.Auras.Remove(this);
				_board.AdjacentAuras.Remove(this);
				return;
			}

			if (!BoardChanged) return;
			if (_owner.Zone != _board || _owner[GameTag.DORMANT] > 0)
			{
				if (_left != null)
				{
					DeApply(_left);
					_left = null;
				}
				if (_right != null)
				{
					DeApply(_right);
					_right = null;
				}
				BoardChanged = false;
				return;
			}

			int pos = _owner.ZonePosition;

			// Check left-side
			if (_left != null)
			{
				if (_left.Zone != _board || _left.ZonePosition != pos - 1 || _left.Untouchable)
				{
					DeApply(_left);
					_left = null;
				}
			}
			if (_left == null && pos > 0)
			{
				Minion left = _board[pos - 1];
				// a location shares the BoardZone with minions but takes no minion auras (as in Aura.Apply).
				if (!left.Untouchable && left.Card.Type != CardType.LOCATION)
				{
					Apply(left);
					_left = left;
				}
			}

			// Check right-side
			if (_right != null)
			{
				if (_right.Zone != _board || _right.ZonePosition != pos + 1 || _right.Untouchable)
				{
					DeApply(_right);
					_right = null;
				}
			}
			if (_right == null && pos < _board.Count - 1)
			{
				Minion right = _board[pos + 1];
				if (!right.Untouchable && right.Card.Type != CardType.LOCATION)
				{
					Apply(right);
					_right = right;
				}
			}

			BoardChanged = false;
		}

		public void Remove()
		{
			_toBeRemoved = true;
			if (_left != null)
			{
				DeApply(_left);
				_left = null;
			}
			if (_right != null)
			{
				DeApply(_right);
				_right = null;
			}
			if (_owner.OngoingEffect == this)
				_owner.OngoingEffect = null;
			_owner.Game.Auras.Remove(this);
			_board.AdjacentAuras.Remove(this);
		}

		public void Clone(IPlayable clone)
		{
			if (_toBeRemoved) return;
			new AdjacentAura(this, (Minion) clone, true);
		}

		void IAura.Activate(IPlayable owner)
		{
			new AdjacentAura(this, (Minion) owner, false);
		}

		private void Apply(Minion m)
		{
			for (int i = 0; i < _effects.Length; i++)
				_effects[i].ApplyAuraTo(m);

			if (EnchantmentCard != null && _history)
			{
				Enchantment.GetInstance(m.Controller, _owner, m, in EnchantmentCard);
				for (int i = 0; i < _effects.Length; i++)
					_owner.Game.PowerHistory.Add(
						PowerHistoryBuilder.TagChange(_owner.Id, _effects[i].Tag, _owner[_effects[i].Tag]));
			}
		}

		private void DeApply(Minion m)
		{
			for (int i = 0; i < _effects.Length; i++)
				_effects[i].RemoveAuraFrom(m);

			if (EnchantmentCard != null && (_history || EnchantmentCard.Power.Trigger != null))
			{
				int cardId = EnchantmentCard.AssetId;
				List<Enchantment> enchantments = m.AppliedEnchantments;
				for (int i = enchantments.Count - 1; i >= 0; i--)
					if (enchantments[i].Creator == _owner && enchantments[i].Card.AssetId == cardId)
					{
						enchantments.RemoveAt(i);
						break;
					}

				if (_history)
					for (int i = 0; i < _effects.Length; i++)
						_owner.Game.PowerHistory.Add(
							PowerHistoryBuilder.TagChange(_owner.Id, _effects[i].Tag, _owner[_effects[i].Tag]));
			}
		}

		public override string ToString()
		{
			return $"[AdjAura:{_owner}]";
		}
	}
}
