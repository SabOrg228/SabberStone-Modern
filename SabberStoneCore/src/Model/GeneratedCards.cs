// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Enums;

namespace SabberStoneCore.Model
{
    public partial class Game
    {
        private const GameTag GeneratedCardSequence = (GameTag)90550;
        private readonly Dictionary<int, Card> _generatedCards = new Dictionary<int, Card>();
        private readonly Dictionary<string, Card> _generatedCardsById = new Dictionary<string, Card>();

        // Runtime definitions belong to this game, never to the ordinary card pools.
        internal Card RegisterGeneratedCard(Card definition)
        {
            int sequence = ++this[GeneratedCardSequence];
            Card result = definition.WithIdentity($"ASSEMBLE/{sequence}/{definition.Id}", int.MaxValue - sequence);
            _generatedCards.Add(result.AssetId, result);
            _generatedCardsById.Add(result.Id, result);
            return result;
        }

        public Card ResolveCard(int assetId) => _generatedCards.TryGetValue(assetId, out Card card)
            ? card : Cards.FromAssetId(assetId);

        public Card ResolveCard(string id) => _generatedCardsById.TryGetValue(id, out Card card)
            ? card : Cards.FromId(id);

        // Some definitions (a mutated Watfin offer) keep an id that encodes their origin but reuse the
        // token's asset id, so they only join the id-keyed registry.
        internal void RegisterGeneratedCardId(Card card)
        {
            _generatedCardsById[card.Id] = card;
        }

        private void CopyGeneratedCards(Game source)
        {
            _generatedCards.Clear();
            _generatedCardsById.Clear();
            foreach (KeyValuePair<int, Card> entry in source._generatedCards)
                _generatedCards.Add(entry.Key, entry.Value);
            foreach (KeyValuePair<string, Card> entry in source._generatedCardsById)
                _generatedCardsById.Add(entry.Key, entry.Value);
        }
    }
}
