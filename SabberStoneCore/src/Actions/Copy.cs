using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;
using System.Collections.Generic;
using SabberStoneCore.Enchants;

namespace SabberStoneCore.Actions
{
	public partial class Generic
	{
		public static IPlayable Copy(in Controller controller, in IEntity creator, in IPlayable source, Zone targetZone, bool deathrattle = false, bool summon = true, bool copyNativeTags = false)
		{
			// Determine whether enchantments should be also copied.
			// Whenever a card moves forward in that flow (Deck -> Hand, Hand -> Play, Deck -> Play),
			// it retains enchantments. If a card moves backwards in zones
			// (Play -> Hand, Hand -> Deck, Play -> Deck, Play/Hand/Deck -> Graveyard and
			// Graveyard -> Play/Hand/Deck), it loses enchantments.
			// https://playhearthstone.com/en-gb/blog/21965466
			bool copyEnchantments;

			Zone sourceZone = source.Zone?.Type ?? Zone.PLAY;

			if (sourceZone == Zone.GRAVEYARD)
				copyEnchantments = false;
			else if (sourceZone == targetZone)
				copyEnchantments = true;
			else if (targetZone == Zone.SETASIDE)
				copyEnchantments = false;
			else if (targetZone == Zone.PLAY)
				copyEnchantments = true;
			else if (sourceZone == Zone.DECK)
				copyEnchantments = true;
			else if (sourceZone == Zone.HAND && targetZone != Zone.DECK)
				copyEnchantments = true;
			else
				copyEnchantments = false;

			IPlayable copiedEntity;

			if (copyEnchantments)
			{
				var tags = copyNativeTags ? new EntityData((EntityData)source.NativeTags) : new EntityData();
				if (copyNativeTags)
				{
					tags.Remove(GameTag.ENTITY_ID);
					tags.Remove(GameTag.CONTROLLER);
					tags.Remove(GameTag.ZONE);
					tags.Remove(GameTag.ZONE_POSITION);
				}
				tags[GameTag.DISPLAYED_CREATOR] = creator.Id;

				copiedEntity = Entity.FromCard(in controller, source.Card, tags);
				copiedEntity[GameTag.CHOOSE_BOTH] = source[GameTag.CHOOSE_BOTH];
				// The captured hand base accompanies the copied character stats.
				// Dynamic board auras subtract that already-applied contribution.
				if (source.Power?.HandStatBase != null)
					copiedEntity[GameTag.TAG_SCRIPT_DATA_NUM_1] = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
				if (source.Card.Id == "SCH_621")
					copiedEntity[CardSets.Standard.VikingCardsGen.RattlegoreDecay] = source[CardSets.Standard.VikingCardsGen.RattlegoreDecay];
				if (source[CardSets.Standard.EngineCrewmateCardsGen.DjManastormMark] > 0)
					copiedEntity[CardSets.Standard.EngineCrewmateCardsGen.DjManastormMark] = 1;
				// A hand copy retains spells counted while the original minion was held.
				if (source.Card.Id == "NX2_026" || source.Card.Id == "TSC_609" || source.Card.Id == "TSC_641" || source.Card.Id == "TSC_643")
					copiedEntity[CardSets.Standard.LoudTotemcarverCardsGen.HeldSpells] = source[CardSets.Standard.LoudTotemcarverCardsGen.HeldSpells];
				// Climactic Necrotic Explosion copies retain their four upgraded numbers.
				if (source.Card.Id == "ETC_210")
					foreach (GameTag tag in new[] { GameTag.TAG_SCRIPT_DATA_NUM_1, GameTag.TAG_SCRIPT_DATA_NUM_2, (GameTag)2889, (GameTag)2919 })
						copiedEntity[tag] = source[tag];
				// Sunscale Raptor's permanent Frenzy lineage must follow its
				// copied stats; script tags on other cards can be transient.
				if (source.Card.Id == "BAR_031")
					copiedEntity[GameTag.TAG_SCRIPT_DATA_NUM_2] = source[GameTag.TAG_SCRIPT_DATA_NUM_2];

				int? modifiedCost = ((Playable)source)._modifiedCost;

				if (modifiedCost.HasValue)
					copiedEntity.Cost = modifiedCost.Value;
				((Playable)copiedEntity).ShatterCostEffects = ((Playable)source).ShatterCostEffects == null
					? null : new List<IEffect>(((Playable)source).ShatterCostEffects);
				if (source.Card[GameTag.SHATTER] == 1 && source[GameTag.SHATTER] == 0)
					copiedEntity[GameTag.SHATTER] = 0;

				if (copiedEntity is Character c)
					((Character)source).CopyInternalAttributes(in c);


				if (source.AppliedEnchantments != null)
				{
					foreach (Enchantment e in source.AppliedEnchantments)
					{
						Enchantment instance = Enchantment.GetInstance(in controller, e.Creator, copiedEntity, e.Card);
						if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
						{
							instance[GameTag.TAG_SCRIPT_DATA_NUM_1] = e[GameTag.TAG_SCRIPT_DATA_NUM_1];
							if (e[GameTag.TAG_SCRIPT_DATA_NUM_2] > 0)
								instance[GameTag.TAG_SCRIPT_DATA_NUM_2] = e[GameTag.TAG_SCRIPT_DATA_NUM_2];
						}
						instance.CapturedCard = e.CapturedCard;
						instance.CapturedDeathrattleCard = e.CapturedDeathrattleCard;

						if (e.IsOneTurnActive)
							instance.Game.OneTurnEffectEnchantments.Add(instance);
					}
					
				}

				//var kvps = new KeyValuePair<GameTag, int>[source.NativeTags.Count];
				//source.NativeTags.CopyTo(kvps, 0);

				//for (int i = 0; i < kvps.Length; i++)
				//{
				//	switch (kvps[i].Key)
				//	{
				//		case GameTag.ENTITY_ID:
				//		case GameTag.CONTROLLER:
				//		case GameTag.ZONE:
				//		case GameTag.ZONE_POSITION:
				//		case GameTag.CREATOR:
				//		case GameTag.DISPLAYED_CREATOR:
				//		case GameTag.EXHAUSTED:
				//			continue;
				//		case GameTag.COST:
				//			copiedEntity.AuraEffects.ToBeUpdated = true;
				//			goto default;
				//		default:
				//			tags.Add(kvps[i]);
				//			break;
				//	}
				//}

				List<(int entityId, IEffect effect)> oneTurnEffects = controller.Game.OneTurnEffects;
				for (int i = oneTurnEffects.Count - 1; i >= 0; i--)
				{
					(int id, IEffect effect) = oneTurnEffects[i];
					if (id == source.Id)
						oneTurnEffects.Add((copiedEntity.Id, effect));
				}
			}
			else
			{
				copiedEntity = Entity.FromCard(in controller, source.Card);
				copiedEntity.NativeTags.Add(GameTag.DISPLAYED_CREATOR, creator.Id);
			}

			CardSets.Standard.CounterAndCopyMechanics.MarkCopy(copiedEntity, source);
			CardSets.Standard.BreadCardsGen.CopyPayload(source, copiedEntity);
			CardSets.Standard.StormwindSpecialCardsGen.CopyBoxContents(source, copiedEntity);

			switch (targetZone)
			{
				case Zone.HAND:
					Generic.AddHandPhase.Invoke(controller, copiedEntity);
					break;
				case Zone.DECK:
					Generic.ShuffleIntoDeck.Invoke(controller, creator, copiedEntity);
					break;
				case Zone.PLAY:
					// Some effects must finish preparing a copy before its summon event.
					if (!summon) break;
					int position = -1;
					if (deathrattle)
					{
						position = ((Minion) source).LastBoardPosition;
						if (position > controller.BoardZone.Count)
							position = controller.BoardZone.Count;
					}
					Generic.SummonBlock.Invoke(controller.Game, (Minion) copiedEntity, position, creator);
					break;
				case Zone.SETASIDE:
					controller.SetasideZone.Add(copiedEntity);
					break;
			}

			// On a full board the summon does not happen; an aura on the unsummoned copy would be ownerless.
			if (copyEnchantments && targetZone == Zone.PLAY && (!summon || copiedEntity.Zone != null) &&
			    source.OngoingEffect != null && copiedEntity.OngoingEffect == null)
				source.OngoingEffect.Clone(copiedEntity);

			return copiedEntity;
		}
	}
}
