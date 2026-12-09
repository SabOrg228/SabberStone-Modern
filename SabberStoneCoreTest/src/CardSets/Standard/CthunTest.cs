// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;
using static SabberStoneCoreTest.CardSets.Standard.OngoingSlotTest;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// C'Thun OG_280 copies proxy buffs (CopyCthun) when it enters the hand and again when played.
	/// The second copy clones the proxy OngoingEnchant over the occupied slot, leaving the first in
	/// Game.Auras without a slot. When C'Thun loses its slot (through silence or being shuffled into the deck),
	/// cloning revives the orphaned aura.
	/// </summary>
	public class CthunTest
	{
		[Fact]
		public void BuffedCthunPlayedThenSilencedClonesTheSame()
		{
			Game game = NewGame();
			var cthun = (Minion)Generic.DrawCard(game.Player1, Cards.FromId("OG_280"));
			Play(game, "OG_162", game.Player2.Hero); // Disciple of C'Thun: +2/+2 to C'Thun in hand
			Assert.Equal(cthun.Card.ATK + 2, cthun.AttackDamage);
			EndTurns(game);

			Play(game, cthun);
			Assert.Equal(Zone.PLAY, cthun.Zone.Type);
			Assert.Equal(cthun.Card.ATK + 2, cthun.AttackDamage);
			EndTurns(game);

			Play(game, "CS2_203", cthun); // Ironbeak Owl

			Assert.True(cthun.IsSilenced);
			Assert.Null(cthun.OngoingEffect);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}
	}
}
