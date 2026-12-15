#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion

using SabberStoneCore.Auras;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using System.Linq;

namespace SabberStoneCore.Model.Zones
{
	/// <summary>
	/// Zone for all entities which are held 'in hand'.
	/// </summary>
	public class HandZone : PositioningZone<IPlayable>
	{
		public HandZone(Controller controller) : base(Zone.HAND, Controller.MaxHandSize)
		{
			Game = controller.Game;
			Controller = controller;
		}

		private HandZone(Controller c, HandZone zone) : base(c, zone)
		{
		}

		public override int MaxSize
		{
			get
			{
				int maximum = Controller[GameTag.MAXHANDSIZE];
				return maximum > 0 ? maximum : base.MaxSize;
			}
		}

		public override bool IsFull => _count >= MaxSize;

		public override void Add(IPlayable entity, int zonePosition = -1) => Add(entity, zonePosition, true);

		private void Add(IPlayable entity, int zonePosition, bool notifyHandCount)
		{
			base.Add(entity, zonePosition);
			CardSets.Standard.SoulFragmentCardsGen.UpdateDeployment(entity);
			CardSets.Standard.AngstyRhapsodyCardsGen.RhapsodyEnterHand(entity);
			CardSets.Standard.LoudTotemcarverCardsGen.OnEnterHand(entity);
			CardSets.Standard.OskCardsGen.OnEnterHand(Game, Controller, entity);
			if (!Cards.IsClassOrNeutral(entity.Card, Controller.HeroClass))
				Controller[(GameTag)90932]++;
			CardSets.Standard.CataclysmSpecialCardsGen.ResetMagmawInHand(entity);
			entity.NativeTags.Remove(CardSets.Standard.FacelessReplicatorCardsGen.KillingSource);
			entity.NativeTags.Remove(Character.HonorablyKilled);
			CardSets.Standard.OtherCardsGen.ResetAdjacentPlay(entity);
			// The initial deal happens before the first turn, even though Turn is already 1.
			((Playable)entity).EnteredHandTurn = Game.Step == Step.BEGIN_DRAW ? -1 : Game.Turn;
			((Playable)entity).CostAtLastFriendlyPlay = -1;
			((Playable)entity).HasPlayedHigherCostWhileHeld = false;
			CardSets.Standard.CardEventCounters.OnEnterHand(entity);
			if (Game.Turn > 0 && !Cards.IsClassOrNeutral(entity.Card, CardClass.ROGUE))
				Controller[Controller.NonRogueCardsAdded]++;
			CardSets.Standard.SunkenCardsGen.ResetHeldSpells(entity);
			CardSets.Standard.SpaceOpeningCardsGen.OnEnterHand(entity);
			CardSets.Standard.LightOfTheNewMoonCardsGen.UpdateElementalHint(entity, Game.CurrentPlayer == Controller);
			if (entity[(GameTag)90021] == 0) ((Playable)entity).InfuseProgress = 0;
			entity.NativeTags.Remove((GameTag)90021);

			if (entity.Power?.Aura is AdaptiveCostEffect e)
				e.Activate((Playable)entity);
			else if (CardSets.Standard.ZilliaxCardsGen.HasTicking(entity.Card))
				CardSets.Standard.ZilliaxCardsGen.TickingDiscount.Activate((Playable)entity);
			else if (entity.Power?.Aura is AdaptiveEffect adaptive && adaptive.IsHealthCost)
			{
				adaptive.Activate(entity);
				entity.OngoingEffect.Update();
			}
			else if (entity.Power?.Aura is CardSets.Standard.AstralAutomatonCardsGen.DrawnWeaponAttack weaponAttack)
			{
				weaponAttack.Activate(entity);
				entity.OngoingEffect.Update();
			}
			CardSets.Standard.HandAndPlayCardsGen.RefreshDuke(entity);
			entity.Power?.Trigger?.Activate(entity, TriggerActivation.HAND);
			if (entity.AppliedEnchantments != null)
				foreach (Enchantment enchantment in entity.AppliedEnchantments)
					if (enchantment.ActivatedTrigger == null)
						enchantment.Power?.Trigger?.Activate(enchantment);
			if (entity.Power?.Aura is CardSets.Standard.StickybombSaboteurCardsGen.SabotageAura sabotage)
				sabotage.Activate(entity);

			CardSets.Standard.BandsCardsGen.RemixOnAdd(entity);
			CardSets.Standard.DruidOfTheSaberCardsGen.UluuOnEnterHand(entity);
			Game.TriggerManager.OnZoneTrigger(entity);
			CardSets.Standard.ShatterCardsGen.OnEnterHand(entity);
			CardSets.Standard.CoreMechanics.OnEnterHand(entity);
			CardSets.Standard.CoreMechanics.Stars(Controller);
			if (notifyHandCount)
				CardSets.Standard.QuestCardsGen.OnHandChanged(Controller);
			CardSets.Standard.FortuneCardsGen.RefreshFortunes(Controller);
			CardSets.Standard.BreadCardsGen.OnEnterHand(entity);
			if (notifyHandCount)
				CardSets.Standard.CardWC034tCardsGen.OnHandChanged(Controller);
		}

		public override IPlayable Remove(IPlayable entity) => Remove(entity, true);

		private IPlayable Remove(IPlayable entity, bool notifyHandCount)
		{
			if (entity.OngoingEffect is CardSets.Standard.StickybombSaboteurCardsGen.SabotageAura sabotage)
				sabotage.Remove();
			entity.NativeTags.Remove(CardSets.Standard.EffectsCardsGen.CurseTurn);
			((Playable)entity).InfuseProgress = 0;
			((Playable)entity).ResetCost();
			if (entity.OngoingEffect is AdaptiveEffect adaptive)
			{
				adaptive.Remove();
				adaptive.Update();
			}
			else if (entity.OngoingEffect is CardSets.Standard.AstralAutomatonCardsGen.DrawnWeaponAttack weaponAttack)
				weaponAttack.Remove();
			entity.AppliedEnchantments?.ForEach(p =>
			{
				p.ActivatedTrigger?.Remove();
				p.ActivatedTrigger = null;
			});
			IPlayable removed = base.Remove(entity);
			CardSets.Standard.CoreMechanics.Stars(Controller);
			if (notifyHandCount)
				OnHandCountChanged();
			return removed;
		}

		private void OnHandCountChanged()
		{
			CardSets.Standard.QuestCardsGen.OnHandChanged(Controller);
			CardSets.Standard.CardWC034tCardsGen.OnHandChanged(Controller);
		}

		internal void ShuffleTogether(HandZone other)
		{
			IPlayable[] first = this.ToArray();
			IPlayable[] second = other.ToArray();
			Card[] cards = first.Concat(second).Select(entity => entity.Card).ToArray();
			for (int i = cards.Length - 1; i > 0; i--)
			{
				int j = Game.Random.Next(i + 1);
				(cards[i], cards[j]) = (cards[j], cards[i]);
			}

			// Refills and quest progress observe the hands once reshuffling is complete.
			foreach (IPlayable entity in first)
				Remove(entity, false);
			foreach (IPlayable entity in second)
				other.Remove(entity, false);
			for (int i = 0; i < cards.Length; i++)
			{
				HandZone hand = i < first.Length ? this : other;
				IPlayable entity = Entity.FromCard(hand.Controller, cards[i]);
				// Hand-entry triggers can refill a hand mid-shuffle; the surplus burns
				// instead of throwing ZoneException, as with Draw and TSC_908.
				if (hand.IsFull)
				{
					Game.Log(LogLevel.INFO, BlockType.PLAY, "ShuffleTogether",
						!Game.Logging ? "" : $"Hand is full. Card {entity} shuffled is burnt to graveyard.");
					hand.Controller.GraveyardZone.Add(entity);
				}
				else
				{
					hand.Add(entity, -1, false);
				}
			}
			OnHandCountChanged();
			other.OnHandCountChanged();
			Game.OnRandomHappened(true);
		}

		public HandZone Clone(Controller c)
		{
			return new HandZone(c, this);
		}
	}
}

