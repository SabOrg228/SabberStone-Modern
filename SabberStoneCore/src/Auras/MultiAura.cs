using System.Collections;
using System.Collections.Generic;
using System.Text;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Auras
{
	/// <summary>
	/// A container class for multiple auras. Use this when you want to implement a <see cref="Power"/> with multiple auras.
	/// </summary>
	public class MultiAura : IAura, IReadOnlyList<IAura>
	{
		private readonly IReadOnlyList<IAura> _auras;

		public IPlayable Owner { get; set; }
		public bool On { get; set; } = true;

		public MultiAura(params IAura[] auras)
		{
			_auras = auras;
		}

		public void Update()
		{
			// Child Remove calls enqueue their cleanup; keep the container scheduled until they run.
			for (int i = 0; i < _auras.Count; i++)
				_auras[i].Update();
			if (!On)
				Owner.Game.Auras.Remove(this);
		}

		public void Remove()
		{
			On = false;
			Owner.OngoingEffect = null;
			for (int i = 0; i < _auras.Count; i++)
				_auras[i].Remove();
		}

		void IAura.Activate(IPlayable owner)
		{
			ActivateInternal(owner);
		}

		public void Clone(IPlayable clone)
		{
			ActivateInternal(clone, true);
		}

		public IEnumerator<IAura> GetEnumerator()
		{
			return _auras.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		public int Count => _auras.Count;

		public IAura this[int index] => _auras[index];

		public override string ToString()
		{
			var sb = new StringBuilder("[MA:");
			foreach (IAura a in _auras)
				sb.Append($"{{{a}}}");
			sb.Append("]");
			return sb.ToString();
		}

		private void ActivateInternal(IPlayable owner, bool cloning = false)
		{
			var auras = new List<IAura>(_auras.Count);

			for (int i = 0; i < _auras.Count; i++)
			{
				owner.OngoingEffect = null;
				if (cloning)
					_auras[i].Clone(owner);
				else
					_auras[i].Activate(owner);
				// A child can be inactive in this zone, such as a hand-only cost effect.
				// Remove only the instance it actually registered, never another card's aura.
				IAura child = owner.OngoingEffect;
				if (child == null) continue;
				auras.Add(child);
				owner.Game.Auras.Remove(child);
			}
			if (auras.Count == 0) return;

			IAura instance = new MultiAura(auras.ToArray())
			{
				Owner = owner,
			};
			owner.Game.Auras.Add(instance);
			owner.OngoingEffect = instance;
		}


	}
}
