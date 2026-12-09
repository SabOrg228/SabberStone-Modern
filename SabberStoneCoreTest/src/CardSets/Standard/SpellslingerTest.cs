// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Early numeric-rule regressions. Setup inserts cards directly; every card under
	/// test is selected from Controller.Options() and processed through Game.Process().
	/// </summary>
	public class SpellslingerTest
	{
		[Fact]
		public void Spellslinger_AT_007_DiscountsOnlyTheFriendlyRandomSpell()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			IPlayable spellslinger = CardPlayTestHelper.Hand(game, "AT_007");

			CardPlayTestHelper.Play(game, spellslinger);

			IPlayable friendlySpell = Assert.Single(game.Player1.HandZone);
			IPlayable enemySpell = Assert.Single(game.Player2.HandZone);
			Assert.Equal(CardType.SPELL, friendlySpell.Card.Type);
			Assert.Equal(CardType.SPELL, enemySpell.Card.Type);
			Assert.True(friendlySpell.Card.Cost > 0);
			Assert.Equal(Math.Max(0, friendlySpell.Card.Cost - 2), friendlySpell.Cost);
			Assert.Equal(enemySpell.Card.Cost, enemySpell.Cost);
		}

		[Fact]
		public void FloopsGloriousGloop_BOT_444_RefreshesSpentManaOnDeath()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Minion victim = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "BOT_444");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", victim);

			Assert.DoesNotContain(victim, game.Player1.BoardZone);
			Assert.Equal(6, game.Player1.RemainingMana);
			Assert.Equal(0, game.Player1.TemporaryMana);
		}

		[Fact]
		public void RazaTheChained_CFM_020_SetsTheHeroPowerCostToZero()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_168");

			CardPlayTestHelper.PlayFromHand(game, "CFM_020");

			Assert.Equal(0, game.Player1.Hero.HeroPower.Cost);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(5, game.Player1.RemainingMana);
		}

		[Fact]
		public void JadeShuriken_CFM_690_DealsThreeWithoutCombo()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CFM_690", game.Player2.Hero);

			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void JadeShuriken_CFM_690_ComboSummonsGolemWithoutExtraDamage()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CFM_630");
			CardPlayTestHelper.PlayFromHand(game, "CFM_690", game.Player2.Hero);

			Assert.Equal(27, game.Player2.Hero.Health);
			Minion golem = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("CFM_712_t01", golem.Card.Id);
			Assert.Equal(1, golem.AttackDamage);
			Assert.Equal(1, golem.Health);
		}

		[Fact]
		public void JadeLightning_CFM_707_DealsThreeAndUpgradesTheGolem()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "CFM_707", game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(("CFM_712_t01", 1, 1),
				(game.Player1.BoardZone[0].Card.Id, game.Player1.BoardZone[0].AttackDamage,
					game.Player1.BoardZone[0].Health));

			CardPlayTestHelper.PlayFromHand(game, "CFM_707", game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(("CFM_712_t02", 2, 2),
				(game.Player1.BoardZone[1].Card.Id, game.Player1.BoardZone[1].AttackDamage,
					game.Player1.BoardZone[1].Health));
		}

		[Fact]
		public void StolenGoods_CFM_752_DrawsAndBuffsATauntMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Deck(game.Player1, "CS2_200", "CS2_179");

			CardPlayTestHelper.PlayFromHand(game, "CFM_752");

			Minion drawn = Assert.Single(game.Player1.HandZone.OfType<Minion>());
			Assert.Equal("CS2_179", drawn.Card.Id);
			Assert.Equal(5, drawn.AttackDamage);
			Assert.Equal(7, drawn.Health);
		}

		[Fact]
		public void IKnowAGuy_CFM_940_BuffsTheDiscoveredTauntMinion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CFM_940");

			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, card => Assert.Equal(1, card[GameTag.TAUNT]));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Minion minion = Assert.IsType<Minion>(picked);
			Assert.Equal(minion.Card.ATK + 1, minion.AttackDamage);
			Assert.Equal(minion.Card.Health + 2, minion.Health);
		}

		[Fact]
		public void ToxicReinforcements_DRG_255_SummonsTwoAttackLeperGnomes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "DRG_255");
			for (int i = 0; i < 3; i++)
			{
				CardPlayTestHelper.UseHeroPower(game);
				if (i < 2)
					CardPlayTestHelper.PassRound(game);
			}

			Minion[] gnomes = game.Player1.BoardZone.Where(m => m.Card.Id == "DRG_255t2").ToArray();
			Assert.Equal(3, gnomes.Length);
			Assert.All(gnomes, gnome =>
			{
				Assert.Equal(2, gnome.AttackDamage);
				Assert.Equal(1, gnome.Health);
			});
		}
	}
}
