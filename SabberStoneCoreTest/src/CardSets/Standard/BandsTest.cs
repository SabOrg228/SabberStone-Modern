// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BandsTest
	{
		[Fact]
		public void DispenseOBot_ChangesInHandAndResolvesTheCurrentBattlecry()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "JAM_000");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			IPlayable bot = Assert.Single(game.Player1.HandZone, card => card.Card.Id.StartsWith("JAM_000"));
			string originalForm = bot.Card.Id;
			Assert.StartsWith("JAM_000t", originalForm);
			CardPlayTestHelper.PassRound(game);
			bot = game.IdEntityDic[bot.Id];
			Assert.StartsWith("JAM_000t", bot.Card.Id);
			Assert.NotEqual(originalForm, bot.Card.Id);
			var oldHand = game.Player1.HandZone.Select(card => card.Id).ToHashSet();
			CardPlayTestHelper.Play(game, bot);
			IPlayable[] generated = game.Player1.HandZone.Where(card => !oldHand.Contains(card.Id)).ToArray();
			Assert.Equal(2, generated.Length);
			Assert.All(generated, card => Assert.True(bot.Card.Id switch
			{
				"JAM_000t" => card is Spell && card.Card[GameTag.SPELL_SCHOOL] == 3,
				"JAM_000t2" => card is Minion && card.Card.IsRace(Race.MECHANICAL),
				"JAM_000t3" => card.Card.Id == "GAME_005",
				"JAM_000t4" => card is Spell && card.Card.IsSecret && card.Card.Class == CardClass.MAGE,
				_ => false
			}));
		}

		[Fact]
		public void DeadAir_ResummonsOnlyFriendlyUndeadAtFullHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Minion undead = CardPlayTestHelper.Board(game.Player1, "RLK_008t");
			Minion ordinary = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "RLK_008t");
			Assert.True(undead.Card.IsRace(Race.UNDEAD));
			undead.Damage = 1;
			CardPlayTestHelper.PlayFromHand(game, "JAM_008");
			Assert.Contains(undead, game.Player1.GraveyardZone);
			Assert.Contains(ordinary, game.Player1.BoardZone);
			Assert.Same(enemy, Assert.Single(game.Player2.BoardZone));
			Minion raised = Assert.Single(game.Player1.BoardZone, m => m.Card == undead.Card);
			Assert.NotSame(undead, raised);
			Assert.Equal(0, raised.Damage);
		}

		[Fact]
		public void DanceFloor_EnablesAFriendlySummoningSickMinionToAttackMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			var location = LocationAndEnchantFixture.PlayLocation(game, "JAM_009");
			Minion ally = FixtureGameBuilder.PlayMinion(game, "CS2_231");
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == ally);
			LocationAndEnchantFixture.Activate(game, location);
			Assert.True(ally.IsRush);
			Assert.False(enemy.IsRush);
			Assert.DoesNotContain(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == ally && o.Target == game.Player2.Hero);
			CardPlayTestHelper.Attack(game, ally, enemy);
			Assert.Equal(1, enemy.Damage);
			Assert.Equal(1, location.Durability);
		}

		[Fact]
		public void AbyssalBassist_CountsWeaponsFromTheHeroPowerAndFromHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable bassist = CardPlayTestHelper.Hand(game, "JAM_016");
			Assert.Equal(7, bassist.Cost);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(5, bassist.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Assert.Equal(3, bassist.Cost);
			CardPlayTestHelper.Play(game, bassist);
			Assert.Equal(7, game.Player1.UsedMana);
			Assert.True(((Minion)bassist).HasLifeSteal);
		}

		[Fact]
		public void PopularPixie_RefreshesTheHeroPower()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
			FixtureGameBuilder.PlayMinion(game, "JAM_026", chooseOne: 1);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(6, game.Player1.UsedMana);
		}

		[Fact]
		public void PopularPixie_MakesOneLaterHeroPowerFree()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "JAM_026", chooseOne: 2);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(0, game.Player1.UsedMana);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
		}

		[Theory]
		[InlineData(false, 8, 8, 2)]
		[InlineData(true, 9, 7, 2)]
		public void Doomkin_TakesOnlyAnEmptyCrystal(bool spend, int friendly, int enemy, int manaLeft)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 7;
			game.Player2.BaseMana = 7;
			CardPlayTestHelper.EndTurn(game);
			if (spend)
				CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.EndTurn(game);
			FixtureGameBuilder.PlayMinion(game, "JAM_029");
			Assert.Equal(friendly, game.Player1.BaseMana);
			Assert.Equal(enemy, game.Player2.BaseMana);
			Assert.Equal(manaLeft, game.Player1.RemainingMana);
		}

		[Fact]
		public void RemixedMusician_ChangesFormAndPlaysWithRushAndTheCurrentKeyword()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "JAM_033");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			IPlayable musician = Assert.Single(game.Player1.HandZone, card => card.Card.Id.StartsWith("JAM_033"));
			string originalForm = musician.Card.Id;
			Assert.StartsWith("JAM_033t", originalForm);
			CardPlayTestHelper.PassRound(game);
			var form = (Minion)game.IdEntityDic[musician.Id];
			Assert.StartsWith("JAM_033t", form.Card.Id);
			Assert.NotEqual(originalForm, form.Card.Id);
			CardPlayTestHelper.Play(game, form);
			Assert.True(form.IsRush);
			Assert.True(form.Card.Id switch
			{
				"JAM_033t" => form.HasDivineShield,
				"JAM_033t2" => form.HasWindfury,
				"JAM_033t3" => form.HasLifeSteal,
				"JAM_033t4" => form.Poisonous,
				_ => false
			});
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void GrimtotemBuzzkill_DrawsThreeOnlyIfAWeaponWasDiscarded(bool hasWeapon)
		{
			Game game = FixtureGameBuilder.NewGame();
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_231", "CS2_120", "CS2_179");
			IPlayable weapon = hasWeapon ? CardPlayTestHelper.Hand(game, "CS2_106") : null;
			IPlayable other = CardPlayTestHelper.Hand(game, "CS2_029");
			FixtureGameBuilder.PlayMinion(game, "JAM_035");
			Assert.Contains(other, game.Player1.HandZone);
			Assert.Equal(hasWeapon ? 1 : 4, game.Player1.DeckZone.Count);
			if (hasWeapon)
			{
				Assert.Contains(weapon, game.Player1.GraveyardZone);
				Assert.All(deck.Skip(1), card => Assert.Contains(card, game.Player1.HandZone));
			}
		}
	}
}
