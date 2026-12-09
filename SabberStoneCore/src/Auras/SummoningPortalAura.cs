using System;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Auras
{
	public class SummoningPortalAura : Aura
	{
		public SummoningPortalAura() : base(AuraType.HAND) { }
		
		private SummoningPortalAura(SummoningPortalAura prototype, IPlayable owner) : base(prototype, owner)
		{
			
		}

		public override void Activate(IPlayable owner, bool cloning = false)
		{
			var instance = new SummoningPortalAura(this, owner);
			owner.OngoingEffect = instance;
			owner.Controller.HandZone.Auras.Add(instance);
			owner.Game.Auras.Add(instance);
			if (!cloning)
				instance.AuraUpdateInstructionsQueue.Enqueue(new AuraUpdateInstruction(Instruction.AddAll), 1);
		}

		public override void Update()
		{
			bool addAllProcessed = false;
			while (AuraUpdateInstructionsQueue.Count > 0)
			{
				AuraUpdateInstruction inst = AuraUpdateInstructionsQueue.Dequeue();
				switch (inst.Instruction)
				{
					case Instruction.RemoveAll:
						RemoveAll();
						return;
					case Instruction.AddAll:
						addAllProcessed = true;
						AddAll();
						break;
					case Instruction.Add:
						if (addAllProcessed) break;
						Apply(inst.Src);
						AppliedEntityIdCollection.Add(inst.Src.Id);
						break;
					case Instruction.Remove:
						if (!AppliedEntityIdCollection.Remove(inst.Src.Id))
							break;
						DeApply(inst.Src);
						break;
				}
			}
		}

		private void AddAll()
		{
			Owner.Controller.HandZone.ForEach(p =>
			{
				Apply(p);
				AppliedEntityIdCollection.Add(p.Id);
			});
		}

		private void RemoveAll()
		{
			AppliedEntityIdCollection.ForEach(Game.IdEntityDic,
				(i, dict) => DeApply(dict[i]));
			Game.Auras.Remove(this);
		}

		// The effect of Summoning Portal is always applied before any other effects. Several portals stack, but the
		// floor of (1) holds for their sum: two portals take a (4) minion to (1), not (0) (rnilva 4b29d4a9).
		private static int PortalCost(int cardValue, int portals) =>
			portals == 0 ? cardValue : Math.Max(1, cardValue - 2 * portals);

		/// <summary>Other active portals of this controller that already apply to the entity.</summary>
		private int OtherPortals(IPlayable playable)
		{
			int count = 0;
			foreach (Aura aura in Owner.Controller.HandZone.Auras)
				if (aura != this && aura is SummoningPortalAura portal &&
				    portal.AppliedEntityIdCollection.Contains(playable.Id))
					count++;
			return count;
		}

		private void Apply(IPlayable playable)
		{
			if (!(playable is Minion m)) return;

			int cardValue = m.Card.Cost;
			int others = OtherPortals(m);
			int delta = PortalCost(cardValue, others + 1) - PortalCost(cardValue, others);

			int? eValue = m._modifiedCost;

			m.Cost = (eValue ?? cardValue) + delta;

			m._costManager?.QueueUpdate();
		}

		private new void DeApply(IPlayable playable)
		{
			Playable p = (Playable)playable;

			if (p._modifiedCost == null) return;

			int cardValue = p.Card.Cost;
			int others = OtherPortals(p);
			int delta = PortalCost(cardValue, others) - PortalCost(cardValue, others + 1);

			p.Cost = p._modifiedCost.Value + delta;

			p._costManager?.QueueUpdate();
		}
		
		public override void Clone(IPlayable clone)
		{
			Activate(clone, true);
		}
	}
}
