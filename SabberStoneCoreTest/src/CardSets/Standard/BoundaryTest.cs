// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BoundaryTest
	{
		[Theory]
		[InlineData(9)]
		[InlineData(10)]
		public void Sap_ReturnsToTheTargetControllersHandOrBurnsOnlyTheTarget(int handSize)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			Controller opponent = game.Player2;
			for (int i = 0; i < handSize; i++)
				CardPlayTestHelper.Hand(game, "CS2_182", opponent);
			IPlayable[] oldHand = opponent.HandZone.ToArray();
			Minion target = CardPlayTestHelper.Board(opponent, "CS2_172");
			Minion other = CardPlayTestHelper.Board(opponent, "CS2_120");
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable sap = CardPlayTestHelper.Hand(game, "EX1_581");

			Assert.Null(CardPlayTestHelper.PlayOption(game, sap, friendly));
			CardPlayTestHelper.Play(game, sap, target);

			Assert.Same(opponent, target.Controller);
			Assert.Same(other, Assert.Single(opponent.BoardZone));
			Assert.Same(friendly, Assert.Single(game.Player1.BoardZone));
			Assert.Empty(game.Player1.HandZone);
			Assert.DoesNotContain(target, opponent.DeckZone);
			if (handSize == 9)
			{
				Assert.Same(opponent.HandZone, target.Zone);
				Assert.Equal(oldHand.Append(target), opponent.HandZone);
				Assert.Empty(opponent.GraveyardZone);
			}
			else
			{
				Assert.Equal(oldHand, opponent.HandZone);
				Assert.Same(opponent.GraveyardZone, target.Zone);
				Assert.Same(target, Assert.Single(opponent.GraveyardZone));
			}
		}

		[Fact]
		public void Counterspell_WaitsForTheOpponentAndConsumesExactlyOneSpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.MAGE);
			Spell secret = (Spell)CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Same(secret, Assert.Single(game.Player1.SecretZone));
			Assert.Equal(1, game.Player2.Hero.Damage);

			EndTurn(game);
			game.Player2.BaseMana = 10;
			IPlayable blocked = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			IPlayable unblocked = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			int initialMana = game.Player2.RemainingMana;

			CardPlayTestHelper.Play(game, blocked, game.Player1.Hero);

			Assert.Same(game.Player2.GraveyardZone, blocked.Zone);
			Assert.Same(game.Player1.GraveyardZone, secret.Zone);
			Assert.Empty(game.Player1.SecretZone);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Equal(initialMana - 4, game.Player2.RemainingMana);

			CardPlayTestHelper.Play(game, unblocked, game.Player1.Hero);

			Assert.Equal(6, game.Player1.Hero.Damage);
			Assert.Equal(initialMana - 8, game.Player2.RemainingMana);
		}

		[Fact]
		public void Apprentice_DiscountExposesOnlyLegalOptionsAtTheNewManaBoundary()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "EX1_608");
			game.Player1.UsedMana = 10;

			Assert.Equal(1, frostbolt.Cost);
			Assert.Equal(3, fireball.Cost);
			Assert.Null(CardPlayTestHelper.PlayOption(game, frostbolt, game.Player2.Hero));
			game.Player1.UsedMana = 9;
			Assert.Null(CardPlayTestHelper.PlayOption(game, fireball, game.Player2.Hero));
			CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);

			Assert.Equal(0, game.Player1.RemainingMana);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.Same(game.Player1.GraveyardZone, frostbolt.Zone);
			Assert.Same(game.Player1.HandZone, fireball.Zone);
		}

		[Fact]
		public void ClearancePromoter_CloneUsesTheSameRandomStateAndIsolatesHandAndBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable[] spells = { CardPlayTestHelper.Hand(game, "CS2_029"), CardPlayTestHelper.Hand(game, "CS2_024"), CardPlayTestHelper.Hand(game, "CS2_023") };
			int[] costs = spells.Select(spell => spell.Cost).ToArray();
			Minion promoter = FixtureGameBuilder.PlayMinion(game, "TOY_390");
			IPlayable naturalize = CardPlayTestHelper.Hand(game, "EX1_161");
			Game clone = game.Clone(resetRandomSeed: false);
			var clonedPromoter = (Minion)clone.IdEntityDic[promoter.Id];
			var clonedNaturalize = (IPlayable)clone.IdEntityDic[naturalize.Id];
			IPlayable[] clonedSpells = spells.Select(spell => (IPlayable)clone.IdEntityDic[spell.Id]).ToArray();

			CardPlayTestHelper.Play(clone, clonedNaturalize, clonedPromoter);

			int[] clonedDiscounts = clonedSpells.Select((spell, i) => costs[i] - spell.Cost).ToArray();
			Assert.Equal(new[] { 0, 1, 1 }, clonedDiscounts.OrderBy(discount => discount));
			Assert.Equal(costs, spells.Select(spell => spell.Cost));
			Assert.Same(promoter, Assert.Single(game.Player1.BoardZone));
			Assert.Empty(clone.Player1.BoardZone);
			Assert.Contains(clonedPromoter, clone.Player1.GraveyardZone);
			Assert.Same(game.Player1.HandZone, naturalize.Zone);
			Assert.All(spells, spell => Assert.Same(game.Player1.HandZone, spell.Zone));
			Assert.All(clonedSpells, spell => Assert.Same(clone.Player1.HandZone, spell.Zone));

			CardPlayTestHelper.Play(game, naturalize, promoter);

			Assert.Equal(clonedDiscounts, spells.Select((spell, i) => costs[i] - spell.Cost));
		}

		[Fact]
		public void MorphingCard_TransformsInPlaceWhenTheHandIsFull()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			IPlayable drawn = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_182"));
			IPlayable[] otherCards = Enumerable.Range(0, 9).Select(_ => CardPlayTestHelper.Hand(game, "CS2_182")).ToArray();
			IPlayable original = CardPlayTestHelper.Hand(game, "TOY_700t13");
			int entityId = original.Id;

			EndTurn(game);
			EndTurn(game);

			IPlayable transformed = game.Player1.HandZone.Last();
			Assert.NotEqual("TOY_700t13", transformed.Card.Id);
			Assert.Equal(entityId, transformed.Id);
			Assert.True(Cards.IsClassOrNeutral(transformed.Card, CardClass.MAGE));
			Assert.Equal(System.Math.Max(0, transformed.Card.Cost - 1), transformed.Cost);
			Assert.Same(game.Player1.HandZone, transformed.Zone);
			Assert.Equal(otherCards.Append(transformed), game.Player1.HandZone);
			Assert.Same(drawn, Assert.Single(game.Player1.GraveyardZone));
		}

		private static void EndTurn(Game game) =>
			Assert.True(game.Process(game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN)));
	}
}
