// SPDX-License-Identifier: AGPL-3.0-or-later

#region copyright
// Hearthstone location entity support for SabberStone.
#endregion

using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Zones;

namespace SabberStoneCore.Model.Entities
{
	/// <summary>
	/// A location occupies a board slot but is not a minion for combat or summon
	/// resolution.  The existing board container stores locations as minions so
	/// that positioning and cloning remain compatible with the core zone model.
	/// </summary>
	public sealed class Location : Minion
	{
		// Dynamic cards (for example Elise's generated locations) carry their
		// activation mode on the card itself.  This avoids leaking one generated
		// card's targeting rule into another card with the same root id.
		private const GameTag DynamicTargetMode = (GameTag)90322;

		public Location(in Controller controller, in Card card,
			in IDictionary<GameTag, int> tags, in int id = -1)
			: base(in controller, in card, in tags, in id)
		{
		}

		private Location(in Controller controller, in Location location)
			: base(in controller, location)
		{
		}

		/// <summary>
		/// Remaining uses of this location.  Locations are moved directly to the
		/// graveyard when durability reaches zero; they never enter the normal
		/// minion death queue.
		/// </summary>
		public int Durability
		{
			get => this[GameTag.DURABILITY];
			internal set
			{
				int durability = Math.Max(0, value);
				this[GameTag.DURABILITY] = durability;
				if (durability == 0)
					Destroy();
			}
		}

		/// <summary>
		/// The first game turn on which this location can be activated again.
		/// A value of zero means it is ready immediately.
		/// </summary>
		public int ReadyTurn
		{
			get => this[GameTag.TAG_SCRIPT_DATA_NUM_1];
			internal set => this[GameTag.TAG_SCRIPT_DATA_NUM_1] = Math.Max(0, value);
		}

		/// <summary>
		/// False for a location whose effect takes no target (TLC_449): it is activated with a null target.
		/// Listed explicitly: the snapshot has no PlayReqs for most locations (REV_290, REV_602, REV_983 are
		/// targeted with an empty PlayReq list), so targeting can't be read from them.
		/// </summary>
		public bool NeedsTarget
		{
			get
			{
				if (Card.Id == "GDB_136t") return CardSets.Standard.SpaceCardsGen.LensNeedsTarget(this);
				int dynamicMode = Card[DynamicTargetMode];
				if (dynamicMode > 0)
					return dynamicMode == 2;
				return !CardSets.Standard.EmeraldDreamMechanics.UntargetedLocations.Contains(Card.DefinitionId);
			}
		}

		public bool CanActivate =>
			(Card.Id != "GDB_136t" || CardSets.Standard.SpaceCardsGen.AbsorbedSpell(this) != null) &&
			Card != null && (Card.Id == "NX2_036" || Card.Power?.PowerTask != null) && Card.Implemented &&
			Card.Type == CardType.LOCATION &&
			Zone == Controller.BoardZone &&
			Controller == Game.CurrentPlayer &&
			Durability > 0 &&
			Game.Turn >= ReadyTurn &&
			(Card.Id != "ETC_533" || Controller.Corpses >= 3) &&
			(Card.Id != "BE_780" || CardSets.Standard.QueueCardsGen.UldirUnlocked(this));

		/// <summary>
		/// Locations cannot attack. Untouchable also keeps them out
		/// of character target collections and attack target generation.
		/// </summary>
		public override bool CanAttack => false;

		public override bool IsValidPlayTarget(ICharacter target) => target == null;

		public bool CanTarget(ICharacter target)
		{
			if (target == null || target.Game != Game)
				return false;
			if (Card.Id == "GDB_136t") return CardSets.Standard.SpaceCardsGen.LensCanTarget(this, target);
			int dynamicMode = Card[DynamicTargetMode];
			if (dynamicMode > 0)
				return dynamicMode == 2 && target is Minion dynamicMinion &&
				       dynamicMinion.Controller == Controller && dynamicMinion.Card.Type == CardType.MINION &&
				       dynamicMinion.Zone == Controller.BoardZone && !dynamicMinion.Untouchable && !dynamicMinion.ToBeDestroyed;
			CardSets.Standard.LocationMechanics.TargetRules.TryGetValue(Card.DefinitionId,
				out Func<Location, ICharacter, bool> rule);
			// a hero is a target only for a location whose rule accepts it (CATA_527).
			if (target is Hero hero)
				return rule != null && Card.TargetingRequirements(Controller, hero) &&
				       rule(this, hero);
			return target is Minion minion && minion.Card.Type == CardType.MINION &&
			       minion.Zone == minion.Controller.BoardZone && !minion.Untouchable && !minion.ToBeDestroyed &&
			       (Card.Id == "NX2_036" ? minion.Controller == Controller :
				       Card.TargetingRequirements(Controller, minion) && (rule == null || rule(this, minion)));
		}

		/// <summary>
		/// A location cannot receive damage through the character damage path.
		/// </summary>
		public override bool IsImmune
		{
			get => true;
			set { }
		}

		/// <summary>
		/// Keep locations out of the normal minion death queue.  Setting the flag
		/// still performs the requested destruction through the location path.
		/// </summary>
		public override bool ToBeDestroyed
		{
			get => false;
			set
			{
				if (value)
					Destroy();
			}
		}

		/// <summary>
		/// Removes the location from its current zone and records it in the
		/// controller's graveyard without adding it to Game.DeadMinions.
		/// </summary>
		public override void Destroy()
		{
			if (Zone == Controller.GraveyardZone)
				return;

			// the server kills a location in the DEATHS block and then triggers its Deathrattle
			// (observed with SC_000); like a minion, the Deathrattle is queued once the body leaves the board.
			bool deathrattle = false;
			if (Zone is BoardZone board)
			{
				LastBoardPosition = ZonePosition;
				board.Remove(this);
				deathrattle = HasDeathrattle;
			}
			else if (Zone != null)
				Zone.Remove(this);

			if (deathrattle)
			{
				ActivateTask(PowerActivation.DEATHRATTLE);
				if (Controller.ExtraDeathrattle(false))
					ActivateTask(PowerActivation.DEATHRATTLE);
			}

			if (Zone != Controller.GraveyardZone)
				Controller.GraveyardZone.Add(CardSets.Standard.CeaselessCardsGen.RecordDestroyedCard(Game, this));
		}

		public override IPlayable Clone(in Controller controller)
		{
			return new Location(in controller, this);
		}
	}
}
