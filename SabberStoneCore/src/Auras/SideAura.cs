// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;

namespace SabberStoneCore.Auras
{
	/// <summary>
	/// an aura by side of the owner (TTN_862 Argus: every friendly minion to the left has one set of
	/// effects, every one to the right the other). Recomputed on every aura update (a board holds at most seven
	/// minions); dormant bodies and locations are skipped, as for <see cref="AdjacentAura"/>.
	/// </summary>
	public class SideAura : IAura
	{
		private readonly IEffect[] _left;
		private readonly IEffect[] _right;
		private readonly Minion _owner;
		private readonly BoardZone _board;
		// Ids of the minions that currently have the left / right effects.
		private readonly List<int> _onLeft = new List<int>();
		private readonly List<int> _onRight = new List<int>();
		private bool _toBeRemoved;

		IPlayable IAura.Owner => _owner;

		public SideAura(IEffect[] left, IEffect[] right)
		{
			_left = left;
			_right = right;
		}

		private SideAura(SideAura prototype, Minion owner, bool cloning)
		{
			_left = prototype._left;
			_right = prototype._right;
			_owner = owner;
			owner.OngoingEffect = this;
			owner.Game.Auras.Add(this);
			_board = owner.Controller.BoardZone;
			if (cloning)
			{
				_onLeft.AddRange(prototype._onLeft);
				_onRight.AddRange(prototype._onRight);
			}
		}

		void IAura.Activate(IPlayable owner) => new SideAura(this, (Minion)owner, false);

		public void Clone(IPlayable clone)
		{
			if (_toBeRemoved) return;
			new SideAura(this, (Minion)clone, true);
		}

		public void Update()
		{
			if (_toBeRemoved)
			{
				Detach();
				return;
			}
			bool active = _owner.Zone == _board && _owner[GameTag.DORMANT] == 0;
			int pos = _owner.ZonePosition;
			var left = new List<int>();
			var right = new List<int>();
			if (active)
				foreach (Minion m in _board.GetAll())
				{
					if (m == _owner || m.Card.Type == CardType.LOCATION)
						continue;
					(m.ZonePosition < pos ? left : right).Add(m.Id);
				}
			Sync(_onLeft, left, _left);
			Sync(_onRight, right, _right);
		}

		private void Sync(List<int> applied, List<int> wanted, IEffect[] effects)
		{
			foreach (int id in applied.Where(id => !wanted.Contains(id)).ToArray())
			{
				if (_owner.Game.IdEntityDic.TryGetValue(id, out IPlayable p))
					foreach (IEffect e in effects)
						e.RemoveAuraFrom(p);
				applied.Remove(id);
			}
			foreach (int id in wanted.Where(id => !applied.Contains(id)))
			{
				IPlayable p = _owner.Game.IdEntityDic[id];
				foreach (IEffect e in effects)
					e.ApplyAuraTo(p);
				applied.Add(id);
			}
		}

		private void Detach()
		{
			Sync(_onLeft, new List<int>(), _left);
			Sync(_onRight, new List<int>(), _right);
			if (_owner.OngoingEffect == this)
				_owner.OngoingEffect = null;
			_owner.Game.Auras.Remove(this);
		}

		public void Remove()
		{
			_toBeRemoved = true;
			Detach();
		}

		public override string ToString() => $"[SideAura:{_owner}]";
	}
}
