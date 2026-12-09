// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class RevendrethTest
	{
		[Fact]
		public void ONY_001_OnyxianWarder_SummonsTwoRushWhelpsWhenHoldingADragon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "EX1_284");
			CardPlayTestHelper.PlayFromHand(game, "ONY_001");

			Minion[] whelps = game.Player1.BoardZone.Where(m => m.Card.Id == "ONY_001t").ToArray();
			Assert.Equal(2, whelps.Length);
			Assert.All(whelps, whelp =>
			{
				Assert.Equal(2, whelp.AttackDamage);
				Assert.Equal(1, whelp.Health);
				Assert.True(whelp.IsRush);
			});
		}

		[Fact]
		public void ONY_009_PetCollector_SummonsABeastFromTheDeckCostingFiveOrLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_201", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "ONY_009");

			Minion beast = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_120");
			Assert.Equal(2, beast.Card.Cost);
			Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "CS2_201");
			Assert.DoesNotContain(game.Player1.DeckZone, p => p.Card.Id == "CS2_120");
		}

		[Fact]
		public void ONY_012_SpiritMount_BuffsSpellDamageAndLeavesARaptorOnDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "ONY_012", target);

			Assert.Equal(target.Card.ATK + 1, target.AttackDamage);
			Assert.Equal(target.Card.Health + 2, target.Health);
			Assert.Equal(1, game.Player1.CurrentSpellPower);
			FixtureGameBuilder.Kill(game, target);

			Minion raptor = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "ONY_012t");
			Assert.Equal(1, raptor.AttackDamage);
			Assert.Equal(2, raptor.Health);
			Assert.Equal(1, raptor[GameTag.SPELLPOWER]);
		}

		[Fact]
		public void ONY_017_HornOfWrathion_DrawsADragonAndSummonsTwoWhelps()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, "EX1_284");
			CardPlayTestHelper.PlayFromHand(game, "ONY_017");

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "EX1_284");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "ONY_001t"));
			Assert.All(game.Player1.BoardZone.Where(m => m.Card.Id == "ONY_001t"), whelp => Assert.True(whelp.IsRush));
		}

		[Fact]
		public void ONY_036_RazorglaiveSentinel_DrawsAfterPlayingTheRightmostCard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "ONY_036");
			CardPlayTestHelper.Deck(game.Player1, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_168");
			IPlayable rightmost = CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Play(game, rightmost);

			Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void REV_248_BoonOfTheAscended_SummonsTheBuffedTauntCopy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "REV_248", target);

			Assert.Equal(target.Card.Health + 2, target.Health);
			Minion kyrian = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "REV_248t");
			Assert.Equal(target.AttackDamage, kyrian.AttackDamage);
			Assert.Equal(target.Health, kyrian.Health);
			Assert.True(kyrian.HasTaunt);
		}

		[Fact]
		public void REV_362_CastleKennels_GivesABeastAttackAndRush()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			Minion beast = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			IPlayable location = CardPlayTestHelper.PlayFromHand(game, "REV_362");
			PlayerTask action = game.Player1.Options().Single(o =>
				o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				ReferenceEquals(o.Source, location) && ReferenceEquals(o.Target, beast));
			Assert.True(game.Process(action));

			Assert.Equal(beast.Card.ATK + 2, beast.AttackDamage);
			Assert.True(beast.IsRush);
			Assert.Equal(2, ((Location)location).Durability);
		}

		[Fact]
		public void REV_365_ConvokeTheSpirits_CastsExactlyEightDruidSpells()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, seed: 251974);
			int historyStart = game.PowerHistory.Full.Count;
			CardPlayTestHelper.PlayFromHand(game, "REV_365");

			int depth = 0;
			int generatedSpellCasts = 0;
			foreach (IPowerHistoryEntry entry in game.PowerHistory.Full.Skip(historyStart))
			{
				if (entry is PowerHistoryBlockStart block)
				{
					if (depth == 2 && block.BlockType == BlockType.POWER &&
						game.IdEntityDic.TryGetValue(block.Source, out IPlayable source) &&
						source.Card.Type == CardType.SPELL)
					{
						Assert.True(Cards.IsClassCard(source.Card, CardClass.DRUID));
						generatedSpellCasts++;
					}
					depth++;
				}
				else if (entry is PowerHistoryBlockEnd)
					depth = System.Math.Max(0, depth - 1);
			}
			Assert.Equal(8, generatedSpellCasts);
		}

		[Fact]
		public void REV_372_ShadowWaltz_SummonsAnExtraTauntAfterAMinionDies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			FixtureGameBuilder.Kill(game, enemy);
			CardPlayTestHelper.PlayFromHand(game, "REV_372");

			Minion[] shadows = game.Player1.BoardZone.Where(m => m.Card.Id == "REV_372t").ToArray();
			Assert.Equal(2, shadows.Length);
			Assert.All(shadows, shadow =>
			{
				Assert.Equal(3, shadow.AttackDamage);
				Assert.Equal(5, shadow.Health);
				Assert.True(shadow.HasTaunt);
			});
		}

		[Fact]
		public void REV_510_Kryxis_DiscardsHandAndDrawsThreeAfterDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_168", "CS2_182", "CS2_120");
			CardPlayTestHelper.Hand(game, "CS2_168");
			CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.Hand(game, "CS2_120");
			Minion kryxis = (Minion)CardPlayTestHelper.PlayFromHand(game, "REV_510");

			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_168");
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_182");
			Assert.DoesNotContain(game.Player1.HandZone, p => p.Card.Id == "CS2_120");
			FixtureGameBuilder.Kill(game, kryxis);

			Assert.Equal(3, game.Player1.HandZone.Count(p =>
				p.Card.Id == "CS2_168" || p.Card.Id == "CS2_182" || p.Card.Id == "CS2_120"));
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void REV_921_Stonewright_BuffsExistingAndFutureTotems()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion existing = CardPlayTestHelper.Board(game.Player1, "CS2_050");
			CardPlayTestHelper.PlayFromHand(game, "REV_921");
			Assert.Equal(existing.Card.ATK + 2, existing.AttackDamage);

			Minion future = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_050");
			Assert.Equal(future.Card.ATK + 2, future.AttackDamage);
		}

		[Fact]
		public void REV_924_PrimordialWave_TransformsEnemyDownAndFriendlyUpOneCost()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "REV_924");

			Minion enemy = Assert.Single(game.Player2.BoardZone);
			Minion friendly = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(3, enemy.Card.Cost);
			Assert.Equal(3, friendly.Card.Cost);
			Assert.NotEqual("CS2_182", enemy.Card.Id);
			Assert.NotEqual("CS2_120", friendly.Card.Id);
		}
	}
}
