// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class DeckRewardsTest
	{
		[Fact]
		public void WondersAvatar_OpensFiveStandardPackCardsAndPlaysThem()
		{
			var game = FixtureGameBuilder.NewGame(seed: 100);
			int lastId = game.IdEntityDic.Values.Max(entity => entity.Id);
			var avatar = CardPlayTestHelper.PlayFromHand(game, "WON_145");
			var contents = FixtureGameBuilder.CreatedAfter(game, lastId, game.Player1)
				.Where(card => card[GameTag.CREATOR] == avatar.Id && card.Card.Collectible).ToArray();

			Assert.Equal(5, contents.Length);
			Assert.Contains(contents, card => card.Card.Rarity != Rarity.COMMON);
			Assert.All(contents, card =>
			{
				Assert.Contains(card.Card.Set, new[] { CardSet.EMERALD_DREAM, CardSet.THE_LOST_CITY, CardSet.TIME_TRAVEL,
					CardSet.CATACLYSM, CardSet.ESCAPEFROM_VIOLET_HOLD, CardSet.BE });
				Assert.NotEqual(CardSet.CORE, card.Card.Set);
				Assert.IsNotType<HandZone>(card.Zone);
			});
		}
	}
}
