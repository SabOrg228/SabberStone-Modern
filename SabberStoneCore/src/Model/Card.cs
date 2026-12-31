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
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using System;
using SabberStoneCore.Loader;

namespace SabberStoneCore.Model
{
	/// <summary>
	/// Object representing a known entity.
	///
	/// All properties exposed by these instances are defined by `resources/Data/CardDefs.xml`.
	/// <see cref="CardLoader"/> for extraction procedures.
	/// </summary>
	public sealed class Card
	{
		/// <summary>
		/// Constraint condition based on the state of a target <see cref="ICharacter"/>.
		/// Returns true if the target is valid for this card.
		/// The result of this predicate is independent of <see cref="TargetingType"/> of this card.
		/// null if there is no such a condtion for this card.
		/// </summary>
		public TargetingPredicate TargetingPredicate { get; private set; }
		/// <summary>
		/// Returns true if playing this card requires targeting, based on the given state of a <see cref="Controller"/>.
		/// Can be null.
		/// </summary>
		public AvailabilityPredicate TargetingAvailabilityPredicate { get; private set; }
		/// <summary>
		/// Returns false if this card cannot be played with respect to the given state of a <see cref="Controller"/>.
		/// </summary>
		public AvailabilityPredicate PlayAvailabilityPredicate { get; private set; }
		/// <summary>
		/// True if playing this card requires at least one valid target.
		/// </summary>
		public bool MustHaveTargetToPlay { get; private set; }
		/// <summary>
		/// Represents the range of characters in which a card can target.
		/// </summary>
		public TargetingType TargetingType { get; private set; }

		public int ATK { get; private set; }
		public int Health { get; private set; }
		public int SpellPower { get; private set; }
		public bool Taunt { get; private set; }
		public bool Charge { get; private set; }
		public bool Stealth { get; internal set; }
		public bool Poisonous { get; private set; }
		public bool DivineShield { get; private set; }
		public bool Windfury { get; private set; }
		public bool LifeSteal { get; private set; }
		public bool Echo { get; private set; }
		public bool Rush { get; private set; }
		public bool CantBeTargetedBySpells { get; private set; }
		public bool CantBeTargetedByHeroPowers => CantBeTargetedBySpells;
		public bool CantAttack { get; private set; }
		public bool Modular { get; private set; }
		public bool ChooseOne { get; private set; }
		public bool Combo { get; private set; }
		public bool IsSecret { get; private set; }
		public bool IsQuest { get; private set; }
		public bool IsSidequest => this[GameTag.SIDEQUEST] > 0;
		/// <summary>OBJECTIVE (2311): a spell that waits in the secret zone while it counts turns; no SECRET tag, no uniqueness.</summary>
		public bool IsObjective => this[(GameTag)2311] > 0;
		public bool Deathrattle { get; internal set; }
		public bool Untouchable { get; private set; }
		public bool HideStat { get; private set; }
		public bool ReceivesDoubleSpelldamageBonus { get; private set; }
		public bool Freeze { get; }
		public bool Overkill { get; }

		public bool TwinSpell { get; }
		public bool Tradeable { get; internal set; }
		public bool Dredge { get; internal set; }
		public int Manathirst { get; internal set; }
		public bool HasManathirst => Manathirst > 0;
		public bool IsManathirstActive(Controller controller) => HasManathirst && controller != null && controller.BaseMana >= Manathirst;
		public int Colossal { get; internal set; }
		public bool HasColossal => Colossal > 0;
		public bool ColossalLimb { get; internal set; }
		public bool ColossalLimbOnLeft { get; internal set; }
		public List<string> ColossalAppendages { get; internal set; } = new List<string>();
		private Card()
		{

		}

		internal Card(string id, int assetId, Tag[] tags,
			Dictionary<PlayReq, int> playRequirements, string[] entourage, Tag[] refTags)
		{
			Id = id;
			AssetId = assetId;
			Entourage = entourage;
			PlayRequirements = playRequirements;
			var tagDict = new Dictionary<GameTag, int>();
			var refTagDict = new Dictionary<GameTag, int>();

			#region Preprocessing tags.
			foreach (Tag tag in tags)
			{
				if (tag.TagValue.HasIntValue)
				{
					tagDict.Add(tag.GameTag, tag.TagValue);
					switch (tag.GameTag)
					{
						case GameTag.COST:
							Cost = tag.TagValue;
							break;
						case GameTag.ATK:
							ATK = tag.TagValue;
							break;
						case GameTag.HEALTH:
							Health = tag.TagValue;
							break;
						case GameTag.OVERLOAD:
							HasOverload = true;
							Overload = tag.TagValue;
							break;
						case GameTag.SPELLPOWER:
							SpellPower = tag.TagValue;
							break;
						case GameTag.CHOOSE_ONE:
							ChooseOne = true;
							break;
						case GameTag.COMBO:
							Combo = true;
							break;
						case GameTag.TAUNT:
							Taunt = true;
							break;
						case GameTag.CHARGE:
							Charge = true;
							break;
						case GameTag.STEALTH:
							Stealth = true;
							break;
						case GameTag.POISONOUS:
							Poisonous = true;
							break;
						case GameTag.DIVINE_SHIELD:
							DivineShield = true;
							break;
						case GameTag.WINDFURY:
							Windfury = true;
							break;
						case GameTag.LIFESTEAL:
							LifeSteal = true;
							break;
						case GameTag.ECHO:
							Echo = true;
							break;
						case GameTag.RUSH:
							Rush = true;
							break;
						case GameTag.OVERKILL:
							Overkill = true;
							break;
						case GameTag.TWINSPELL:
							TwinSpell = true;
							break;
						case GameTag.TRADEABLE:
							Tradeable = true;
							break;
						case GameTag.DREDGE:
							Dredge = true;
							break;
						case GameTag.MANATHIRST:
							Manathirst = (int)tag.TagValue;
							break;
						case GameTag.COLOSSAL:
							Colossal = (int)tag.TagValue;
							break;
						case GameTag.COLOSSAL_LIMB:
							ColossalLimb = true;
							break;
						case GameTag.COLOSSAL_LIMB_ON_LEFT:
							ColossalLimbOnLeft = (int)tag.TagValue == 1;
							break;
						case GameTag.CANT_BE_TARGETED_BY_SPELLS:
						case GameTag.ELUSIVE:
							CantBeTargetedBySpells = true;
							break;
						case GameTag.CANT_ATTACK:
							CantAttack = true;
							break;
						case GameTag.MODULAR:
							Modular = true;
							break;
						case GameTag.SECRET:
							IsSecret = true;
							break;
						case GameTag.QUEST:
						case GameTag.QUESTLINE:
							IsQuest = true;
							break;
						case GameTag.DEATHRATTLE:
							Deathrattle = true;
							break;
						case GameTag.UNTOUCHABLE:
							Untouchable = true;
							break;
						case GameTag.HIDE_STATS:
							HideStat = true;
							break;
						case GameTag.RECEIVES_DOUBLE_SPELLDAMAGE_BONUS:
							ReceivesDoubleSpelldamageBonus = true;
							break;
						case GameTag.FREEZE:
							Freeze = true;
							break;
						case GameTag.CARDRACE:
							Race = (Race)(int)tag.TagValue;
							break;
						case GameTag.CLASS:
							Class = (CardClass)(int)tag.TagValue;
							break;
						case GameTag.CARDTYPE:
							Type = (CardType)(int)tag.TagValue;
							break;
					}
				}
				else if
					(tag.TagValue.HasBoolValue)
				{
					tagDict.Add(tag.GameTag, tag.TagValue ? 1 : 0);
				}
				else if
					(tag.TagValue.HasStringValue)
				{
					switch (tag.GameTag)
					{
						case GameTag.CARDNAME:
							Name = tag.TagValue;
							break;
						case GameTag.CARDTEXT:
							Text = tag.TagValue;
							break;
					}
				}
			}
			foreach (Tag tag in refTags)
			{
				if (refTagDict.ContainsKey(tag.GameTag))
					continue;

				if (tag.TagValue.HasIntValue)
				{
					refTagDict.Add(tag.GameTag, tag.TagValue);
				}
				else if (tag.TagValue.HasBoolValue)
				{
					refTagDict.Add(tag.GameTag, tag.TagValue ? 1 : 0);
				}
			}
			#endregion

			#region Preprocessing requirements
			int characterType = 0;
			int friendlyCheck = 0;
			bool needsTarget = false;
			foreach (KeyValuePair<PlayReq, int> requirement in playRequirements)
			{
				switch (requirement.Key)
				{
					case PlayReq.REQ_TARGET_TO_PLAY:
						MustHaveTargetToPlay = true;
						needsTarget = true;
						break;
					case PlayReq.REQ_DRAG_TO_PLAY:  // TODO
					case PlayReq.REQ_NONSELF_TARGET:
					case PlayReq.REQ_TARGET_IF_AVAILABLE:
						needsTarget = true;
						break;
					case PlayReq.REQ_MINION_TARGET:
						characterType = 1;
						break;
					case PlayReq.REQ_LOCATION_TARGET:
						characterType = 1;
						TargetingPredicate += p => p is Location;
						break;
					case PlayReq.REQ_TARGET_HAS_BONUS_EFFECT:
						TargetingPredicate += p => p is Minion m && CardSets.Standard.BonusMechanics.HasAny(m);
						break;
					case PlayReq.REQ_FRIENDLY_TARGET:
						friendlyCheck = 1;
						break;
					case PlayReq.REQ_ENEMY_TARGET:
						friendlyCheck = -1;
						break;
					case PlayReq.REQ_HERO_TARGET:
						characterType = -1;
						break;
					case PlayReq.REQ_TARGET_WITH_RACE:
						TargetingPredicate += TargetingPredicates.ReqTargetWithRace(requirement.Value);
						break;
					case PlayReq.REQ_FROZEN_TARGET:
						TargetingPredicate += TargetingPredicates.ReqFrozenTarget;
						break;
					case PlayReq.REQ_DAMAGED_TARGET:
						TargetingPredicate += TargetingPredicates.ReqDamagedTarget;
						break;
					case PlayReq.REQ_UNDAMAGED_TARGET:
						TargetingPredicate += TargetingPredicates.ReqUndamagedTarget;
						break;
					case PlayReq.REQ_TARGET_MAX_ATTACK:
						TargetingPredicate += TargetingPredicates.ReqTargetMaxAttack(requirement.Value);
						break;
					case PlayReq.REQ_TARGET_MIN_ATTACK:
						TargetingPredicate += TargetingPredicates.ReqTargetMinAttack(requirement.Value);
						break;
					case PlayReq.REQ_MUST_TARGET_TAUNTER:
						TargetingPredicate += TargetingPredicates.ReqMustTargetTaunter;
						break;
					case PlayReq.REQ_STEALTHED_TARGET:
						TargetingPredicate += TargetingPredicates.ReqStealthedTarget;
						break;
					case PlayReq.REQ_TARGET_WITH_DEATHRATTLE:
						TargetingPredicate += TargetingPredicates.ReqTargetWithDeathrattle;
						break;
					case PlayReq.REQ_LEGENDARY_TARGET:
						TargetingPredicate += TargetingPredicates.ReqLegendaryTarget;
						break;
					case PlayReq.REQ_TARGET_FOR_COMBO:
						needsTarget = true;
						TargetingAvailabilityPredicate += TargetingPredicates.ReqTargetForCombo;
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN:
						needsTarget = true;
						TargetingAvailabilityPredicate += TargetingPredicates.ElementalPlayedLastTurn;
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND:
						needsTarget = true;
						TargetingAvailabilityPredicate += TargetingPredicates.DragonInHand;
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_MINIMUM_FRIENDLY_MINIONS:
						needsTarget = true;
						TargetingAvailabilityPredicate += TargetingPredicates.MinimumFriendlyMinions(requirement.Value);
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_MINIMUM_FRIENDLY_SECRETS:
						needsTarget = true;
						TargetingAvailabilityPredicate += TargetingPredicates.MinimumFriendlySecrets(requirement.Value);
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_NO_3_COST_CARD_IN_DECK:
						// TODO
						TargetingType = TargetingType.AllMinions;
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_HERO_HAS_ATTACK:
						needsTarget = true;
						TargetingAvailabilityPredicate += TargetingPredicates.ReqHeroHasAttack;
						break;
					case PlayReq.REQ_NUM_MINION_SLOTS:
						PlayAvailabilityPredicate += TargetingPredicates.ReqNumMinionSlots;
						break;
					case PlayReq.REQ_MINIMUM_ENEMY_MINIONS:
						PlayAvailabilityPredicate += TargetingPredicates.ReqMinimumEnemyMinions(requirement.Value);
						break;
					case PlayReq.REQ_MINIMUM_TOTAL_MINIONS:
						PlayAvailabilityPredicate += TargetingPredicates.ReqMinimumTotalMinions(requirement.Value);
						break;
					case PlayReq.REQ_HAND_NOT_FULL:
						PlayAvailabilityPredicate += TargetingPredicates.ReqHandNotFull;
						break;
					case PlayReq.REQ_WEAPON_EQUIPPED:
						PlayAvailabilityPredicate += TargetingPredicates.ReqWeaponEquipped;
						break;
					case PlayReq.REQ_ENTIRE_ENTOURAGE_NOT_IN_PLAY:
						PlayAvailabilityPredicate += TargetingPredicates.ReqEntireEntourageNotInPlay(assetId);
						break;
					case PlayReq.REQ_FRIENDLY_MINIONS_OF_RACE_DIED_THIS_GAME:
						PlayAvailabilityPredicate += TargetingPredicates.ReqFriendlyMinionOfRaceDiedThisGame((Race) requirement.Value);
						break;
					case PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_GAME:
						PlayAvailabilityPredicate += TargetingPredicates.ReqFriendlyMinionDiedThisGame;
						break;
					case PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_TURN:
						PlayAvailabilityPredicate += (c, card) => c.NumFriendlyMinionsThatDiedThisTurn > 0;
						break;
					case PlayReq.REQ_FRIENDLY_MINION_OF_RACE_DIED_THIS_TURN:
						PlayAvailabilityPredicate +=
							TargetingPredicates.ReqFriendlyMinionOfRaceDiedThisTurn((Race) requirement.Value);
						break;
					case PlayReq.REQ_MUST_PLAY_OTHER_CARD_FIRST:
						PlayAvailabilityPredicate += (c, card) => false;
						break;
					//	REQ_STEADY_SHOT
					//	REQ_MINION_OR_ENEMY_HERO	//	Steady Shot
					//	REQ_MINION_SLOT_OR_MANA_CRYSTAL_SLOT	//	Jade Blossom
					case PlayReq.REQ_SECRET_ZONE_CAP_FOR_NON_SECRET:
						PlayAvailabilityPredicate += TargetingPredicates.ReqSecretZoneCapForNonSecret;
						break;
				}
			}

			if (needsTarget)
			{
				if (characterType > 0)
				{
					if (friendlyCheck == 0)
						TargetingType = TargetingType.AllMinions;
					else if (friendlyCheck == 1)
						TargetingType = TargetingType.FriendlyMinions;
					else
						TargetingType = TargetingType.EnemyMinions;
				}
				else if (characterType == 0)
				{
					if (friendlyCheck == 0)
						TargetingType = TargetingType.All;
					else if (friendlyCheck == 1)
						TargetingType = TargetingType.FriendlyCharacters;
					else
						TargetingType = TargetingType.EnemyCharacters;
				}
				else
					TargetingType = TargetingType.Heroes;
			}
			#endregion

			Tags = tagDict;
			RefTags = refTagDict;
			// spell damage information add ... 
			if (Text != null && (Text.Contains("$") || tagDict.ContainsKey(GameTag.AFFECTED_BY_SPELL_POWER)))
			{
				Text += " @spelldmg";
				IsAffectedBySpellDamage = true;
			}
		}

		internal void AddTargetingAvailability(AvailabilityPredicate predicate) =>
			TargetingAvailabilityPredicate += predicate;

		internal void AddTargetingPredicate(TargetingPredicate predicate) =>
			TargetingPredicate += predicate;

		internal void SetPlayRequirements(Dictionary<PlayReq, int> playReqs)
		{
			PlayRequirements = playReqs;
			bool needsTarget = false;
			TargetingType type = TargetingType.All;
			foreach (KeyValuePair<PlayReq, int> requirement in playReqs)
			{
				switch (requirement.Key)
			{
				case PlayReq.REQ_TARGET_TO_PLAY:
					MustHaveTargetToPlay = true;
					needsTarget = true;
					break;
				case PlayReq.REQ_DRAG_TO_PLAY:  // TODO
				case PlayReq.REQ_NONSELF_TARGET:
				case PlayReq.REQ_TARGET_IF_AVAILABLE:
					needsTarget = true;
					break;
				case PlayReq.REQ_MINION_TARGET:
					type &= ~TargetingType.Hero;
					break;
				case PlayReq.REQ_LOCATION_TARGET:
					type &= ~TargetingType.Hero;
					TargetingPredicate += p => p is Location;
					break;
				case PlayReq.REQ_TARGET_HAS_BONUS_EFFECT:
					TargetingPredicate += p => p is Minion m && CardSets.Standard.BonusMechanics.HasAny(m);
					break;
				case PlayReq.REQ_FRIENDLY_TARGET:
					type &= ~TargetingType.Enemy;
					break;
				case PlayReq.REQ_ENEMY_TARGET:
					type &= ~TargetingType.Friendly;
					break;
				case PlayReq.REQ_HERO_TARGET:
					type &= ~TargetingType.Minion;
					break;
				case PlayReq.REQ_TARGET_WITH_RACE:
					TargetingPredicate += TargetingPredicates.ReqTargetWithRace(requirement.Value);
					break;
				case PlayReq.REQ_FROZEN_TARGET:
					TargetingPredicate += TargetingPredicates.ReqFrozenTarget;
					break;
				case PlayReq.REQ_DAMAGED_TARGET:
					TargetingPredicate += TargetingPredicates.ReqDamagedTarget;
					break;
				case PlayReq.REQ_UNDAMAGED_TARGET:
					TargetingPredicate += TargetingPredicates.ReqUndamagedTarget;
					break;
				case PlayReq.REQ_TARGET_MAX_ATTACK:
					TargetingPredicate += TargetingPredicates.ReqTargetMaxAttack(requirement.Value);
					break;
				case PlayReq.REQ_TARGET_MIN_ATTACK:
					TargetingPredicate += TargetingPredicates.ReqTargetMinAttack(requirement.Value);
					break;
				case PlayReq.REQ_MUST_TARGET_TAUNTER:
					TargetingPredicate += TargetingPredicates.ReqMustTargetTaunter;
					break;
				case PlayReq.REQ_STEALTHED_TARGET:
					TargetingPredicate += TargetingPredicates.ReqStealthedTarget;
					break;
				case PlayReq.REQ_TARGET_WITH_DEATHRATTLE:
					TargetingPredicate += TargetingPredicates.ReqTargetWithDeathrattle;
					break;
				case PlayReq.REQ_LEGENDARY_TARGET:
					TargetingPredicate += TargetingPredicates.ReqLegendaryTarget;
					break;
				case PlayReq.REQ_TARGET_FOR_COMBO:
					needsTarget = true;
					TargetingAvailabilityPredicate += TargetingPredicates.ReqTargetForCombo;
					break;
				case PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN:
					needsTarget = true;
					TargetingAvailabilityPredicate += TargetingPredicates.ElementalPlayedLastTurn;
					break;
				case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND:
					needsTarget = true;
					TargetingAvailabilityPredicate += TargetingPredicates.DragonInHand;
					break;
				case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_MINIMUM_FRIENDLY_MINIONS:
					needsTarget = true;
					TargetingAvailabilityPredicate += TargetingPredicates.MinimumFriendlyMinions(requirement.Value);
					break;
				case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_MINIMUM_FRIENDLY_SECRETS:
					needsTarget = true;
					TargetingAvailabilityPredicate += TargetingPredicates.MinimumFriendlySecrets(requirement.Value);
					break;
				case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_NO_3_COST_CARD_IN_DECK:
					// TODO
					TargetingType = TargetingType.AllMinions;
					break;
				case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_HERO_HAS_ATTACK:
					needsTarget = true;
					TargetingAvailabilityPredicate += TargetingPredicates.ReqHeroHasAttack;
					break;
				case PlayReq.REQ_NUM_MINION_SLOTS:
					PlayAvailabilityPredicate += TargetingPredicates.ReqNumMinionSlots;
					break;
				case PlayReq.REQ_MINIMUM_ENEMY_MINIONS:
					PlayAvailabilityPredicate += TargetingPredicates.ReqMinimumEnemyMinions(requirement.Value);
					break;
				case PlayReq.REQ_MINIMUM_TOTAL_MINIONS:
					PlayAvailabilityPredicate += TargetingPredicates.ReqMinimumTotalMinions(requirement.Value);
					break;
				case PlayReq.REQ_HAND_NOT_FULL:
					PlayAvailabilityPredicate += TargetingPredicates.ReqHandNotFull;
					break;
				case PlayReq.REQ_WEAPON_EQUIPPED:
					PlayAvailabilityPredicate += TargetingPredicates.ReqWeaponEquipped;
					break;
				case PlayReq.REQ_ENTIRE_ENTOURAGE_NOT_IN_PLAY:
					PlayAvailabilityPredicate += TargetingPredicates.ReqEntireEntourageNotInPlay(AssetId);
					break;
				case PlayReq.REQ_FRIENDLY_MINIONS_OF_RACE_DIED_THIS_GAME:
					PlayAvailabilityPredicate += TargetingPredicates.ReqFriendlyMinionOfRaceDiedThisGame((Race) requirement.Value);
					break;
				case PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_GAME:
					PlayAvailabilityPredicate += TargetingPredicates.ReqFriendlyMinionDiedThisGame;
					break;
				case PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_TURN:
					PlayAvailabilityPredicate += (c, card) => c.NumFriendlyMinionsThatDiedThisTurn > 0;
					break;
				case PlayReq.REQ_FRIENDLY_MINION_OF_RACE_DIED_THIS_TURN:
					PlayAvailabilityPredicate +=
						TargetingPredicates.ReqFriendlyMinionOfRaceDiedThisTurn((Race) requirement.Value);
					break;
				case PlayReq.REQ_MUST_PLAY_OTHER_CARD_FIRST:
					PlayAvailabilityPredicate += (c, card) => false;
					break;
				//	REQ_STEADY_SHOT
				//	REQ_MINION_OR_ENEMY_HERO	//	Steady Shot
				//	REQ_MINION_SLOT_OR_MANA_CRYSTAL_SLOT	//	Jade Blossom
				case PlayReq.REQ_SECRET_ZONE_CAP_FOR_NON_SECRET:
					PlayAvailabilityPredicate += TargetingPredicates.ReqSecretZoneCapForNonSecret;
					break;
			}
			}

			if (needsTarget)
			{
				//if ((type & TargetingType.Enemy) != TargetingType.Enemy &&
				//    (type & TargetingType.Friendly) != TargetingType.Friendly)
				//{
				//	type |= TargetingType.Enemy;
				//	type |= TargetingType.Friendly;
				//}
				TargetingType = type;
			}
		}

		/// <summary>
		/// Unique asset id of that card nummeric representation.
		/// </summary>
		public int AssetId { get; private set; }

		/// <summary>
		/// Unique card ID, as defined in
		/// </summary>
		public string Id { get; private set; }

		// Rules shared by multiple printings can refer to their common definition.
		private string _definitionId;
		internal string DefinitionId => _definitionId ?? Id;

		/// <summary>
		/// Name of the card, localized in the extracted language.
		/// </summary>
		public string Name { get; internal set; }

		/// <summary>
		/// Flavour text of the card, localized in the extracted language.
		/// </summary>
		public string Text { get; internal set; }

		/// <summary>
		/// Contains all card ID's which are generated by this specific card.
		///
		/// For example Ysera, the dragon which produces on DREAM card after your turn,
		/// has entourage: DREAM_01, DREAM_02, DREAM_03, DREAM_04, DREAM_05
		/// </summary>
		public string[] Entourage { get; internal set; }

		private string[] _chooseOneOptions;
		internal string[] ChooseOneOptions => _chooseOneOptions ??
			(Id == "TRL_343"
				? new[] { "TRL_343at1", "TRL_343ct1", "TRL_343dt1", "TRL_343bt1" }
				: Entourage?.Length == 2 ? Entourage : new[] { Id + "a", Id + "b" });

		/// <summary>
		/// Properties set on this instance.
		/// These properties represent health, attack, # turns in play etc.
		/// <see cref="GameTag"/> for all possibilities.
		/// </summary>
		public Dictionary<GameTag, int> Tags { get; private set; }

		/// <summary>
		/// Declares all effects that are triggered by this instance.
		/// Possibilities are SpellPower, DeathRattle, Charge etc.
		/// </summary>
		public Dictionary<GameTag, int> RefTags { get; private set; }

		/// <summary>
		/// Requirements that must have been met before this card can be moved into
		/// play zone.
		/// <see cref="PlayReq"/> for all possibilities.
		/// </summary>
		public Dictionary<PlayReq, int> PlayRequirements { get; private set; }

		/// <summary>
		/// Provides easy access to the value of a specific Tag set on this instance.
		/// <seealso cref="Tags"/>
		/// </summary>
		/// <param name="t">The <see cref="GameTag"/> which value is queried</param>
		/// <returns></returns>
		public int this[GameTag t]
			=> Tags.TryGetValue(t, out int value) ? value : 0;

		/// <summary>
		/// Indicates if this card occurs in the player's collection. Only collectible
		/// cards can be put together in a deck.
		///
		/// Non-collectible cards are generated during the game, like Ysera's Dream cards.
		/// </summary>
		public bool Collectible => this[GameTag.COLLECTIBLE] == 1;

		/// <summary>
		/// A card can have NO class or AT MOST one.
		/// The cardclass is coupled with the chosen hero to represent the player.
		///
		/// Cards with a specific class can NOT be put into a deck with other classcards.
		/// <seealso cref="CardClass"/>
		/// </summary>
		public CardClass Class { get; }


		private Race Race;
		private HashSet<Race> _additionalRaces = new HashSet<Race>();

		internal void AddRace(Race race) => _additionalRaces.Add(race);

		// full replacement from the snapshot table; the first race is the primary one.
		internal void SetRaces(Race[] races)
		{
			_additionalRaces.Clear();
			Race = races.Length > 0 ? races[0] : Race.INVALID;
			if (Race == Race.INVALID)
				Tags.Remove(GameTag.CARDRACE);
			else
				Tags[GameTag.CARDRACE] = (int)Race;
			for (int i = 1; i < races.Length; i++)
				_additionalRaces.Add(races[i]);
		}

		/// <summary>
		/// To get the raw Race defined by the card Date, typically shouldn't be use
		/// Consider using IsRace instead
		/// <see cref="Race"/>
		/// </summary>
		public Race GetRawRace()
		{
			return Race;
		}

		public bool IsRace(Race race)
		{
			if (Race == Race.ALL)
				return true;
			return Race == race || _additionalRaces.Contains(race);
		}

		private static readonly Race[] ConstructedTypes =
		{
			Race.BEAST, Race.DEMON, Race.DRAENEI, Race.DRAGON, Race.ELEMENTAL, Race.MECHANICAL,
			Race.MURLOC, Race.NAGA, Race.PIRATE, Race.QUILBOAR, Race.TOTEM, Race.UNDEAD
		};

		// Each minion fills one slot. Reassign earlier flexible minions when a later one needs their slot.
		internal static int CountUniqueMinionTypes(IEnumerable<Card> cards)
		{
			var assigned = new Card[ConstructedTypes.Length];
			int visited = 0;
			bool Assign(Card card)
			{
				for (int i = 0; i < assigned.Length; i++)
				{
					if ((visited & (1 << i)) != 0 || !card.IsRace(ConstructedTypes[i]))
						continue;
					visited |= 1 << i;
					if (assigned[i] == null || Assign(assigned[i]))
					{
						assigned[i] = card;
						return true;
					}
				}
				return false;
			}

			int count = 0;
			foreach (Card card in cards)
			{
				visited = 0;
				if (card?.Type == CardType.MINION && Assign(card) && ++count == assigned.Length)
					break;
			}
			return count;
		}

		public bool HasMultipleRaces => Race == Race.ALL || _additionalRaces.Count > 0;

		/// <summary>
		/// <see cref="Faction"/>
		/// </summary>
		public Faction Faction => (Faction)this[GameTag.FACTION];

		/// <summary>
		/// <see cref="Rarity"/>
		/// </summary>
		public Rarity Rarity => (Rarity)this[GameTag.RARITY];

		/// <summary>
		/// The actual type of a card has limitations on it's usage.
		/// A hero card cannot be put into a deck for example.. imagine that!
		/// Knights of the Frozen Throne , is beyond imagination? With
		/// Deathknigth heros in the deck!
		/// <see cref="CardType"/>
		/// </summary>
		public CardType Type { get; }

		/// <summary>
		/// <see cref="CardSet"/>
		/// </summary>
		public CardSet Set => (CardSet)this[GameTag.CARD_SET];

		/// <summary>
		/// Original mana-cost of this card.
		/// </summary>
		public int Cost { get; private set; }

		/// <summary>
		/// True if this card will incur Overload when played.
		/// Overload is an effect that locks mana crystals.
		/// Locked mana crystals can't be spent during one turn.
		/// </summary>
		public bool HasOverload { get; internal set; }

		/// <summary>
		/// The amount of overload incurred by this card when played.
		/// </summary>
		public int Overload { get; internal set; }

		/// <summary>
		/// Returns to which multi class group this card belongs.
		/// <see cref="MultiClassGroup"/>
		/// </summary>
		public bool RequiresTarget => PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_TO_PLAY);

		/// <summary>
		/// Requires a target for combo
		/// </summary>
		public bool RequiresTargetForCombo => PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_FOR_COMBO);

		/// <summary>
		/// Requires a target if available
		/// </summary>
		public bool RequiresTargetIfAvailable => PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_IF_AVAILABLE) ||
		                                         PlayRequirements.ContainsKey(PlayReq.REQ_DRAG_TO_PLAY);

		/// <summary>
		/// Requires a target if available and dragon in hand
		/// </summary>
		public bool RequiresTargetIfAvailableAndDragonInHand
			=> PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND);

		/// <summary>
		/// Requires a target if available and element played last turn
		/// </summary>
		public bool RequiresTargetIfAvailableAndElementalPlayedLastTurn
			=> PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN);

		/// <summary>
		/// Requires a target if available and minimum friendly minions
		/// </summary>
		public bool RequiresTargetIfAvailableAndMinimumFriendlyMinions
			=> PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_IF_AVAILABLE_AND_MINIMUM_FRIENDLY_MINIONS);

		/// <summary>
		/// Requires a target if available and minimum friendly secrets
		/// </summary>
		public bool RequiresTargetIfAvailableAndMinimumFriendlySecrets
			=> PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_IF_AVAILABLE_AND_MINIMUM_FRIENDLY_SECRETS);

		public bool RequiresTargetIfAvailableAndNo3CostCardInDeck
			=> PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_IF_AVAILABLE_AND_NO_3_COST_CARD_IN_DECK);

		/// <summary>
		/// Maximum amount of copies that are allowed in one deck.
		/// </summary>
		public int MaxAllowedInDeck => Rarity == Rarity.LEGENDARY ? 1 : 2;

		/// <summary>
		/// True if the effects of this card are implemented.
		/// </summary>
		public bool Implemented { get; set; }

		/// <summary>
		/// Holds a list of Buffs/Debuffs on this card instance.
		/// <seealso cref="Power"/>
		/// </summary>
		//public List<Power> Powers { get; set; } = new List<Power>();
		public Power Power { get; set; }

		/// <summary>
		/// True if this card increases it's owners spell damage.
		/// </summary>
		public bool IsAffectedBySpellDamage { get; set; }

		/// <summary>
		/// Multi class group.
		/// </summary>
		public int MultiClassGroup => this[GameTag.MULTI_CLASS_GROUP];

		/// <summary>
		/// Check whether this card is playable with respect to the state of a given <see cref="Controller"/>.
		/// </summary>
		public bool IsPlayableByCardReq(in Controller c)
		{
			//return PlayAvailabilityPredicate?.Invoke(c) ?? true;

			if (PlayAvailabilityPredicate != null)
			{
				//if (PlayAvailabilityPredicate.)

				bool flag = true;
				foreach (Delegate predicate in PlayAvailabilityPredicate.GetInvocationList())
					flag &= ((AvailabilityPredicate) predicate).Invoke(c, this);
				return flag;
			}
			return true;
		}

		/// <summary>Calculates if a target is valid by testing the game state for each hardcoded requirement.
		/// </summary>
		/// <param name="c">The controller of the source.</param>
		/// <param name="target">The proposed target.</param>
		/// <returns><c>true</c> if the proposed target is valid, <c>false</c> otherwise.</returns>
		public bool TargetingRequirements(in Controller c, in ICharacter target)
		{
			if (PlayRequirements.ContainsKey(PlayReq.REQ85) && target.AttackDamage > c.RemainingMana)
				return false;
			if (PlayRequirements.ContainsKey(PlayReq.REQ_DAMAGED_TARGET_UNLESS_COMBO) && !c.IsComboActive && target.Damage == 0)
				return false;
			if (PlayRequirements.ContainsKey(PlayReq.REQ_LOCATION_TARGET))
				return target is Location location && location.Zone == location.Controller.BoardZone;
			if (target.Card.Untouchable || target is Minion minion && minion.Untouchable)
				return false;

			if ((target.HasStealth || target.IsImmune) && target.Controller != c)
				return false;

			if (!TargetingPredicate?.Invoke(target) ?? false)
				return false;

			return true;
		}

		public List<ICharacter> GetValidPlayTargets(in Controller c)
		{
			var output = new List<ICharacter>(2);

			if (!TargetingAvailabilityPredicate?.Invoke(c, this) ?? false)
				return output;

			bool friendlyMinions = false;
			bool enemyMinions = false;
			bool hero = false;
			bool enemyHero = false;
			switch (TargetingType)
			{
				case TargetingType.None:
					// If this is a non-targeting card, return an empty list
					return output;
				case TargetingType.All:
					friendlyMinions = true;
					enemyMinions = true;
					hero = true;
					enemyHero = true;
					break;
				case TargetingType.FriendlyCharacters:
					friendlyMinions = true;
					hero = true;
					break;
				case TargetingType.EnemyCharacters:
					enemyMinions = true;
					enemyHero = true;
					break;
				case TargetingType.AllMinions:
					friendlyMinions = true;
					enemyMinions = true;
					break;
				case TargetingType.FriendlyMinions:
					friendlyMinions = true;
					break;
				case TargetingType.EnemyMinions:
					enemyMinions = true;
					break;
				case TargetingType.Heroes:
					hero = true;
					enemyHero = true;
					break;
				default:
					throw new ArgumentOutOfRangeException();
			}

			if (friendlyMinions)
			{
				var span = c.BoardZone.GetSpan();
				for (int i = 0; i < span.Length; i++)
					if (TargetingRequirements(in c, span[i]))
						output.Add(span[i]);
			}

			if (enemyMinions)
			{
				var span = c.Opponent.BoardZone.GetSpan();
				for (int i = 0; i < span.Length; i++)
					if (TargetingRequirements(in c, span[i]))
						output.Add(span[i]);
			}

			if (hero)
			{
				if (TargetingRequirements(in c, c.Hero))
					output.Add(c.Hero);
			}

			if (enemyHero)
			{
				if (TargetingRequirements(in c, c.Opponent.Hero))
					output.Add(c.Opponent.Hero);
			}

			return output;
		}


		/// <summary>
		/// Returns a string representation.
		/// </summary>
		/// <returns></returns>
		public override string ToString()
		{
			return $"[{Name}]";
		}
		/// <summary>
		/// Returns a substring of the name of this instance.
		/// </summary>
		/// <param name="size">The maximum length of the substring in # characters.</param>
		/// <returns></returns>
		public string AbbreviatedName(int size)
		{
			if (Name.Length <= size)
			{
				return Name;
			}
			else if (!Name.Contains(" "))
			{
				return Name.Substring(0, size);
			}
			else
			{
				string[] strArray = Name.Split(' ');
				return String.Join("", strArray.Select(p => p.Length > 4 ? p.Substring(0, 4) : p).ToList()).Substring(0, 7);
			}

		}

		/// <summary>
		/// Returns a string containing all information about this instance.
		/// </summary>
		/// <param name="gameTag"></param>
		/// <param name="playReq"></param>
		/// <returns></returns>
		public string FullPrint(bool gameTag = false, bool playReq = false)
		{
			var builder = new StringBuilder();
			builder.Append($"[CARD: {Name} - {Id} (Col={Collectible},Set={Set})]");
			if (gameTag)
			{
				builder.Append("\n   GameTags:");
				Tags.ToList().ForEach(pair => builder.Append($"\n   - {pair.Key} -> {pair.Value}"));
			}
			if (playReq)
			{
				builder.Append("\n   PlayReq:");
				PlayRequirements.ToList().ForEach(pair => builder.Append($"\n   - {pair.Key} -> {pair.Value}"));
			}
			return builder.ToString();
		}

		internal static readonly Card CardGame = new Card()
		{
			Id = "Game",
			Name = "Game",
			Tags = new Dictionary<GameTag, int> { [GameTag.CARDTYPE] = (int)CardType.GAME },
			//PlayRequirements = new Dictionary<PlayReq, int>(),
		};

		internal static readonly Card CardPlayer = new Card()
		{
			Id = "Player",
			Name = "Player",
			Tags = new Dictionary<GameTag, int> { [GameTag.CARDTYPE] = (int)CardType.PLAYER },
			//PlayRequirements = new Dictionary<PlayReq, int>(),
		};

		public Card Clone()
		{
			var clone = (Card)MemberwiseClone();
			clone.Tags = new Dictionary<GameTag, int>(Tags);
			clone.RefTags = new Dictionary<GameTag, int>(RefTags);
			clone.ColossalAppendages = new List<string>(ColossalAppendages);
			clone._additionalRaces = new HashSet<Race>(_additionalRaces);
			return clone;
		}

		internal Card AsHiddenPrinting(string id, int assetId, Rarity rarity, bool collectible)
		{
			Card card = WithIdentity(id, assetId);
			card._definitionId = Id;
			card.Tags[GameTag.CARD_SET] = (int)CardSet.CORE_HIDDEN;
			card.Tags[GameTag.RARITY] = (int)rarity;
			card.Tags[GameTag.COLLECTIBLE] = collectible ? 1 : 0;
			card.PlayRequirements = new Dictionary<PlayReq, int>(PlayRequirements);
			if (ChooseOne)
				card._chooseOneOptions = ChooseOneOptions;
			return card;
		}

		internal Card WithIdentity(string id, int assetId)
		{
			Card clone = Clone();
			clone.Id = id;
			clone.AssetId = assetId;
			return clone;
		}

		/// <summary>Watfin's generated minion keeps its changed printed properties across zone changes.</summary>
		internal static Card CreateSuspiciousCard(Game game, Card original, int mutation, Card renamed, Race addedRace)
		{
			Card token = Cards.FromId("JAIL_EVENT_100t");
			Card card = original.WithIdentity("JAIL_EVENT_100t/" + original.Id + "/" + mutation + "/" +
				(renamed?.AssetId ?? (int)addedRace), token.AssetId);
			if (original.ChooseOne)
				card._chooseOneOptions = original.ChooseOneOptions;
			card.Tags[GameTag.MODULAR_ENTITY_PART_1] = original.AssetId;
			switch (mutation)
			{
				case 0:
					card.Cost = Math.Max(0, card.Cost - 1);
					card.Tags[GameTag.COST] = card.Cost;
					break;
				case 1:
					card.ATK++;
					card.Tags[GameTag.ATK] = card.ATK;
					break;
				case 2:
					card.Health++;
					card.Tags[GameTag.HEALTH] = card.Health;
					break;
				case 3:
					card.AddRace(addedRace);
					break;
				case 4:
					card.Name = renamed.Name;
					break;
			}
			game.RegisterGeneratedCardId(card);
			return card;
		}

		public static Card CreateZombeastCard(in Card firstCard, in Card secondCard, bool modifyTags)
		{
			Card zombeast = firstCard.Clone();
			zombeast.ATK += secondCard.ATK;
			zombeast.Health += secondCard.Health;
			zombeast.Cost += secondCard.Cost;
			zombeast.Taunt = secondCard.Taunt;
			zombeast.Poisonous = secondCard.Poisonous;
			zombeast.Stealth = secondCard.Stealth;
			zombeast.Windfury = secondCard.Windfury;
			zombeast.Charge = secondCard.Charge;
			zombeast.LifeSteal = secondCard.LifeSteal;
			zombeast.CantBeTargetedBySpells = secondCard.CantBeTargetedBySpells;
			zombeast.Rush = secondCard.Rush;
			zombeast.Echo = secondCard.Echo;
			zombeast.Name = "Zombeast";
			zombeast.Text = secondCard.Text + "\n" + zombeast.Text;

			zombeast.Tags.Add(GameTag.MODULAR_ENTITY_PART_1, firstCard.AssetId);
			zombeast.Tags.Add(GameTag.MODULAR_ENTITY_PART_2, secondCard.AssetId);

			if (modifyTags)
			{
				// a part without an ATK/HEALTH/COST tag (value 0) used to throw KeyNotFoundException.
				zombeast.Tags[GameTag.ATK] = firstCard[GameTag.ATK] + secondCard[GameTag.ATK];
				zombeast.Tags[GameTag.HEALTH] = firstCard[GameTag.HEALTH] + secondCard[GameTag.HEALTH];
				zombeast.Tags[GameTag.COST] = firstCard[GameTag.COST] + secondCard[GameTag.COST];
				if (secondCard.Tags.ContainsKey(GameTag.TAUNT))
					zombeast.Tags[GameTag.TAUNT] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.POISONOUS))
					zombeast.Tags[GameTag.POISONOUS] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.STEALTH))
					zombeast.Tags[GameTag.STEALTH] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.WINDFURY))
					zombeast.Tags[GameTag.WINDFURY] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.CHARGE))
					zombeast.Tags[GameTag.CHARGE] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.LIFESTEAL))
					zombeast.Tags[GameTag.LIFESTEAL] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.CANT_BE_TARGETED_BY_HERO_POWERS))
					zombeast.Tags[GameTag.CANT_BE_TARGETED_BY_HERO_POWERS] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.CANT_BE_TARGETED_BY_SPELLS))
					zombeast.Tags[GameTag.CANT_BE_TARGETED_BY_SPELLS] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.RUSH))
					zombeast.Tags[GameTag.RUSH] = 1;
				if (secondCard.Tags.ContainsKey(GameTag.ECHO))
					zombeast.Tags[GameTag.ECHO] = 1;

				// OVERRIDECARDNAME: 46119
				// OVERRIDECARDTEXTBUILDER: 14
				// RARITY: INVALID;
			}

			return zombeast;
		}

		/// <summary>
		/// Creates Victor Nefarius's Creation while retaining executable properties from both cards.
		/// The legacy Zombeast factory intentionally keeps the second card's keyword flags for Rexxar.
		/// </summary>
		internal static Card CreateVictorNefariusCreationCard(in Card firstCard, in Card secondCard, bool modifyTags)
		{
			Card creation = CreateZombeastCard(in firstCard, in secondCard, modifyTags);
			creation.SpellPower = firstCard.SpellPower + secondCard.SpellPower;
			creation.HasOverload = firstCard.HasOverload || secondCard.HasOverload;
			creation.Overload = firstCard.Overload + secondCard.Overload;
			creation.IsAffectedBySpellDamage = firstCard.IsAffectedBySpellDamage || secondCard.IsAffectedBySpellDamage;
			creation.Taunt = firstCard.Taunt || secondCard.Taunt;
			creation.Poisonous = firstCard.Poisonous || secondCard.Poisonous;
			creation.Stealth = firstCard.Stealth || secondCard.Stealth;
			creation.Windfury = firstCard.Windfury || secondCard.Windfury;
			creation.Charge = firstCard.Charge || secondCard.Charge;
			creation.DivineShield = firstCard.DivineShield || secondCard.DivineShield;
			creation.LifeSteal = firstCard.LifeSteal || secondCard.LifeSteal;
			creation.CantBeTargetedBySpells = firstCard.CantBeTargetedBySpells || secondCard.CantBeTargetedBySpells;
			creation.Rush = firstCard.Rush || secondCard.Rush;
			creation.Echo = firstCard.Echo || secondCard.Echo;
			creation.CantAttack = firstCard.CantAttack || secondCard.CantAttack;
			creation.Modular = firstCard.Modular || secondCard.Modular;
			creation.ChooseOne = firstCard.ChooseOne || secondCard.ChooseOne;
			creation.Combo = firstCard.Combo || secondCard.Combo;
			creation.IsSecret = firstCard.IsSecret || secondCard.IsSecret;
			creation.IsQuest = firstCard.IsQuest || secondCard.IsQuest;
			creation.Deathrattle = firstCard.Deathrattle || secondCard.Deathrattle;
			creation.Untouchable = firstCard.Untouchable || secondCard.Untouchable;
			creation.HideStat = firstCard.HideStat || secondCard.HideStat;
			creation.ReceivesDoubleSpelldamageBonus =
				firstCard.ReceivesDoubleSpelldamageBonus || secondCard.ReceivesDoubleSpelldamageBonus;
			creation.Tradeable = firstCard.Tradeable || secondCard.Tradeable;
			creation.Dredge = firstCard.Dredge || secondCard.Dredge;
			creation.Manathirst = Math.Max(firstCard.Manathirst, secondCard.Manathirst);
			creation.Colossal = Math.Max(firstCard.Colossal, secondCard.Colossal);
			creation.ColossalLimb = firstCard.ColossalLimb || secondCard.ColossalLimb;
			creation.ColossalLimbOnLeft = firstCard.ColossalLimbOnLeft || secondCard.ColossalLimbOnLeft;
			if (firstCard.ColossalAppendages.Count > 0 || secondCard.ColossalAppendages.Count > 0)
			{
				creation.ColossalAppendages = new List<string>(firstCard.ColossalAppendages);
				creation.ColossalAppendages.AddRange(secondCard.ColossalAppendages);
			}

			var requirements = new Dictionary<PlayReq, int>(firstCard.PlayRequirements ??
				new Dictionary<PlayReq, int>());
			if (secondCard.PlayRequirements != null)
				foreach (KeyValuePair<PlayReq, int> requirement in secondCard.PlayRequirements)
					if (!requirements.ContainsKey(requirement.Key))
						requirements.Add(requirement.Key, requirement.Value);
			creation.SetPlayRequirements(requirements);
			foreach (KeyValuePair<GameTag, int> reference in secondCard.RefTags)
				if (!creation.RefTags.ContainsKey(reference.Key))
					creation.RefTags.Add(reference.Key, reference.Value);

			if (modifyTags)
			{
				GameTag[] unionTags =
				{
					GameTag.TAUNT, GameTag.POISONOUS, GameTag.STEALTH, GameTag.WINDFURY, GameTag.CHARGE,
					GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL, GameTag.CANT_BE_TARGETED_BY_HERO_POWERS,
					GameTag.CANT_BE_TARGETED_BY_SPELLS, GameTag.ELUSIVE, GameTag.RUSH, GameTag.ECHO,
					GameTag.CANT_ATTACK, GameTag.MODULAR, GameTag.CHOOSE_ONE, GameTag.COMBO,
					GameTag.SECRET, GameTag.QUEST, GameTag.QUESTLINE, GameTag.DEATHRATTLE,
					GameTag.UNTOUCHABLE, GameTag.HIDE_STATS, GameTag.RECEIVES_DOUBLE_SPELLDAMAGE_BONUS,
					GameTag.BATTLECRY, GameTag.TRADEABLE, GameTag.DREDGE, GameTag.MANATHIRST,
					GameTag.COLOSSAL, GameTag.COLOSSAL_LIMB, GameTag.COLOSSAL_LIMB_ON_LEFT,
					GameTag.REBORN, GameTag.SPELLBURST, GameTag.DORMANT, GameTag.TITAN,
					GameTag.SPELLPOWER, GameTag.OVERLOAD
				};
				foreach (GameTag tag in unionTags)
					if (firstCard.Tags.ContainsKey(tag) || secondCard.Tags.ContainsKey(tag))
						creation.Tags[tag] = Math.Max(firstCard[tag], secondCard[tag]);
				if (creation.SpellPower > 0)
					creation.Tags[GameTag.SPELLPOWER] = creation.SpellPower;
				if (creation.HasOverload)
					creation.Tags[GameTag.OVERLOAD] = creation.Overload;
				creation.Tags[GameTag.ZOMBEAST] = 1;
			}

			return creation;
		}

		public static Card CreateKazakusPotion(in Card firstCard, in Card secondCard, in Card thirdCard, bool modifyTags)
		{
			Card potion = firstCard.Clone();
			potion.Tags[GameTag.MODULAR_ENTITY_PART_1] = secondCard.AssetId;
			potion.Tags[GameTag.MODULAR_ENTITY_PART_2] = thirdCard.AssetId;
			potion.Text = secondCard.Text + "\n" + thirdCard.Text;
			var requirements = new Dictionary<PlayReq, int>(secondCard.PlayRequirements);
			foreach (KeyValuePair<PlayReq, int> kvp in thirdCard.PlayRequirements)
				requirements[kvp.Key] = kvp.Value;
			potion.SetPlayRequirements(requirements);
			potion.Power = new Power { PowerTask = Tasks.ComplexTask.Create(secondCard.Power.PowerTask, thirdCard.Power.PowerTask) };
			potion.Implemented = true;
			return potion;
		}

		public static Card GetTigerCard(int value, bool modifyTags)
		{
			Card instance = Cards.FromId("TRL_309t");
			instance.ATK = value;
			instance.Health = value;
			if (modifyTags)
			{
				instance.Tags[GameTag.ATK] = value;
				instance.Tags[GameTag.HEALTH] = value;
			}

			return instance;
		}
	}
}
