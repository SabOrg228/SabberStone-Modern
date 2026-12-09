// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Narain's Fortunes.  A Fortune keeps its own entity id and
	/// a native marker while its visible card is replaced with the current top
	/// card.  The zone hooks owned by the card set integration call
	/// <see cref="RefreshFortunes"/> after a deck or hand mutation.
	/// </summary>
	internal static class FortuneCardsGen
	{
		internal const string FortuneId = "VAC_420t";
		internal const string FortuneEnchantmentId = "VAC_420e1";
		// Card set-local tag.  It is native entity data, so ChangeEntityBlock and
		// Game.Clone preserve it when the concrete CardType changes.
		internal const GameTag FortuneMarkerTag = (GameTag)90900;
		private const GameTag FortuneTopEntity = (GameTag)90901;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["VAC_420"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable source = s as IPlayable;
					Card fortuneCard = Cards.FromId(FortuneId);
					for (int i = 0; i < 2; i++)
					{
						var tags = new EntityData
						{
							{ FortuneMarkerTag, 1 }
						};
						if (source != null)
							tags[GameTag.CREATOR] = source.Id;

						IPlayable fortune = Entity.FromCard(c, fortuneCard, tags);
						if (!Generic.AddHandPhase(c, fortune))
							continue;
						fortune = g.IdEntityDic[fortune.Id];

						// The native card carries the marker enchantment in the client.
						// The custom native tag is the authoritative marker because it
						// survives a cross-type ChangeEntityBlock replacement.
						Generic.AddEnchantmentBlock(g, Cards.FromId(FortuneEnchantmentId),
							source ?? fortune, fortune);
					}

					RefreshFortunes(c);
				})
			});

			// This is a real copy of the top card only after RefreshFortunes has
			// found a deck entity.  With an empty deck it remains this token and the
			// native always-false requirement keeps it out of PLAY_CARD options.
			cards[FortuneId] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_MUST_PLAY_OTHER_CARD_FIRST, 0 }
			}, new Power());
			cards[FortuneEnchantmentId] = new CardDef(new Power
			{
				Enchant = new Enchant(FortuneMarkerTag, EffectOperator.SET, 1)
			});
		}

		/// <summary>
		/// Refresh every still-held Fortune against the current top card.
		///
		/// This method intentionally examines the hand only.  Before PlayCard
		/// removes a Fortune from hand, BeforePlay clears its marker; therefore a
		/// played or bounced Fortune cannot change on later deck mutations.
		/// </summary>
		internal static void RefreshFortunes(Controller controller)
		{
			if (controller == null || controller.HandZone == null || controller.DeckZone == null)
				return;

			bool hasTopCard = controller.DeckZone.Count > 0;
			Card target = hasTopCard ? controller.DeckZone.TopCard.Card : Cards.FromId(FortuneId);
			int topId = hasTopCard ? controller.DeckZone.TopCard.Id : 0;

			foreach (IPlayable fortune in controller.HandZone
				.Where(p => p[FortuneMarkerTag] > 0)
				.ToArray())
			{
				IPlayable current = fortune;
				if (fortune.Card.Id != target.Id || fortune[FortuneTopEntity] != topId)
						current = Generic.ChangeEntityBlock(controller, fortune, target, true) ?? fortune;

				// ChangeEntityBlock copies NativeTags into a newly constructed
				// Minion/Spell/Weapon/Hero/Location.  Set it again defensively for
				// same-type changes and future engine implementations.
				current[FortuneMarkerTag] = 1;
				current[FortuneTopEntity] = topId;
			}
		}

		/// <summary>
		/// Clears the held-Fortune marker immediately before PlayCard removes a
		/// card from hand.  This is deliberately narrower than Reset: discounts,
		/// printed stats and the target card identity remain intact, while a
		/// Shadowstep/bounce can never make the played card dynamic again.
		/// </summary>
		internal static void BeforePlay(IPlayable card)
		{
			if (card == null || card[FortuneMarkerTag] == 0)
				return;

			card.NativeTags.Remove(FortuneMarkerTag);
			card.NativeTags.Remove(FortuneTopEntity);
			if (card.AppliedEnchantments == null)
				return;

			foreach (Enchantment enchantment in card.AppliedEnchantments
				.Where(e => e.Card?.Id == FortuneEnchantmentId)
				.ToArray())
				enchantment.Remove();
		}
	}
}
