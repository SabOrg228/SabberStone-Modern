// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class BadlandsFirstTest
	{
		[Fact]
		public void AmphibiousElixir_RestoresFiveAndDiscoversASpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.Damage = 3;

			CardPlayTestHelper.PlayFromHand(game, "WW_080", target);

			Assert.Equal(0, target.Damage);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(offers);
			Assert.All(offers, card =>
			{
				Assert.Equal(CardType.SPELL, card.Type);
				Assert.True(card.Class == CardClass.SHAMAN || card.Class == CardClass.NEUTRAL, card.Id);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Contains(picked, game.Player1.HandZone);
		}

		[Fact]
		public void DetonationJuggernaut_BuffsTauntMinionsInHandAndHasTaunt()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion taunt = (Minion)CardPlayTestHelper.Hand(game, "CS2_179");
			Minion ordinary = (Minion)CardPlayTestHelper.Hand(game, "CS2_182");

			Minion juggernaut = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_329"));

			Assert.Equal(3, juggernaut.AttackDamage);
			Assert.Equal(4, juggernaut.Health);
			Assert.Equal(1, juggernaut[GameTag.TAUNT]);
			Assert.Equal(5, taunt.AttackDamage);
			Assert.Equal(7, taunt.Health);
			Assert.Equal(4, ordinary.AttackDamage);
			Assert.Equal(5, ordinary.Health);
		}

		[Fact]
		public void HolyCowboy_DiscountsOnlyTheNextHolySpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			IPlayable firstHoly = CardPlayTestHelper.Hand(game, "CS2_093");
			IPlayable secondHoly = CardPlayTestHelper.Hand(game, "CS2_093");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");

			CardPlayTestHelper.PlayFromHand(game, "WW_335");

			Assert.Equal(4, fireball.Cost);
			Assert.Equal(1, firstHoly.Cost);
			Assert.Equal(1, secondHoly.Cost);
			IPlayable discounted = firstHoly.Cost == 1 ? firstHoly : secondHoly;
			IPlayable remaining = ReferenceEquals(discounted, firstHoly) ? secondHoly : firstHoly;
			CardPlayTestHelper.Play(game, fireball, game.Player2.Hero);
			Assert.Equal(1, discounted.Cost);
			CardPlayTestHelper.Play(game, discounted);
			Assert.Equal(3, remaining.Cost);
		}

		[Fact]
		public void BadlandsBandits_FillsAvailableHandSpacesAndSummonsTheRest()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			for (int i = 0; i < 6; i++)
				CardPlayTestHelper.Hand(game, "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "WW_345");

			string[] generated = game.Player1.HandZone.Concat(game.Player1.BoardZone)
				.Select(card => card.Card.Id)
				.Where(id => id.StartsWith("WW_345t"))
				.OrderBy(id => id)
				.ToArray();
			Assert.Equal(new[]
			{
				"WW_345t1", "WW_345t2", "WW_345t3", "WW_345t4",
				"WW_345t5", "WW_345t6", "WW_345t7", "WW_345t8"
			}, generated);
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Equal(4, game.Player1.HandZone.Count(card => card.Card.Id.StartsWith("WW_345t")));
		}

		[Fact]
		public void Battlepickaxe_GainsDurabilityOnlyAfterTauntMinionsArePlayed()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			IPlayable taunt = CardPlayTestHelper.Hand(game, "VAN_CS1_042");
			IPlayable ordinary = CardPlayTestHelper.Hand(game, "CS2_120");
			IPlayable secondTaunt = CardPlayTestHelper.Hand(game, "VAN_CS1_042");
			CardPlayTestHelper.PlayFromHand(game, "WW_347");
			Weapon weapon = game.Player1.Hero.Weapon;
			Assert.Equal(1, weapon.Durability);

			CardPlayTestHelper.Play(game, taunt);
			Assert.Equal(2, weapon.Durability);
			CardPlayTestHelper.Play(game, ordinary);
			Assert.Equal(2, weapon.Durability);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, weapon.Durability);
			CardPlayTestHelper.Play(game, secondTaunt);
			Assert.Equal(2, weapon.Durability);
		}

		[Fact]
		public void BadlandsBrawler_WinsBrawlAfterTwoExcavations()
		{
			Game emptyBoard = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Minion loneBrawler = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(emptyBoard, "WW_349"));
			Assert.Equal(new[] { loneBrawler }, emptyBoard.Player1.BoardZone.ToArray());

			Game brawl = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(brawl.Player1, "CS2_182");
			CardPlayTestHelper.Board(brawl.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(brawl, "WW_349");
			Assert.Equal(1, brawl.Player1.BoardZone.Count + brawl.Player2.BoardZone.Count);

			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			Excavate(game.Player1, 2);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			Minion brawler = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_349"));

			Assert.Same(game.Player1.BoardZone, brawler.Zone);
			Assert.Equal(new[] { brawler }, game.Player1.BoardZone.ToArray());
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void HarrowingOx_DiscountsOnlyTheNextCardAfterTwoExcavations()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Excavate(game.Player1, 1);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			IPlayable noThreshold = CardPlayTestHelper.Hand(game, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WW_356");
			Assert.Equal(4, noThreshold.Cost);

			Game excavatedTwice = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			Excavate(excavatedTwice.Player1, 2);
			CardPlayTestHelper.Clear(excavatedTwice.Player1.HandZone);
			IPlayable nextCard = CardPlayTestHelper.Hand(excavatedTwice, "CS2_182");
			IPlayable laterCard = CardPlayTestHelper.Hand(excavatedTwice, "CS2_182");
			CardPlayTestHelper.PlayFromHand(excavatedTwice, "WW_356");
			Assert.Equal(0, nextCard.Cost);
			Assert.Equal(0, laterCard.Cost);

			CardPlayTestHelper.Play(excavatedTwice, nextCard);
			Assert.Equal(4, laterCard.Cost);
		}

		[Fact]
		public void FlintFirearm_RepeatsAfterPlayingTheQuickdrawCardThisTurnOnly()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251952);
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");

			Minion flint = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_379"));

			IPlayable first = Assert.Single(game.Player1.HandZone, card =>
				card.Card[GameTag.QUICKDRAW] == 1 && card[GameTag.DISPLAYED_CREATOR] == flint.Id);
			PlayerTask firstPlay = game.Player1.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, first));
			Assert.NotNull(firstPlay);
			Assert.True(game.Process(firstPlay));
			while (game.Player1.Choice != null)
				CardPlayTestHelper.Pick(game);

			IPlayable second = Assert.Single(game.Player1.HandZone, card =>
				card.Card[GameTag.QUICKDRAW] == 1 && card[GameTag.DISPLAYED_CREATOR] == flint.Id);
			EndTurn(game);
			EndTurn(game);
			PlayerTask secondPlay = game.Player1.Options().FirstOrDefault(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, second));
			Assert.NotNull(secondPlay);
			Assert.True(game.Process(secondPlay));
			while (game.Player1.Choice != null)
				CardPlayTestHelper.Pick(game);
			Assert.DoesNotContain(game.Player1.HandZone, card =>
				card.Card[GameTag.QUICKDRAW] == 1 && card[GameTag.DISPLAYED_CREATOR] == flint.Id);
		}

		[Fact]
		public void DangBlastedElemental_DealsTwoToAllMinionsExceptFriendlyElementals()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion friendlyElemental = CardPlayTestHelper.Board(game.Player1, "UNG_809");
			Minion friendlyOrdinary = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemyElemental = CardPlayTestHelper.Board(game.Player2, "UNG_928");
			Minion enemyOrdinary = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion elemental = Assert.IsType<Minion>(CardPlayTestHelper.PlayFromHand(game, "WW_397"));

			FixtureGameBuilder.Kill(game, elemental);

			Assert.Equal(0, friendlyElemental.Damage);
			Assert.Equal(2, friendlyOrdinary.Damage);
			Assert.Equal(2, enemyElemental.Damage);
			Assert.Equal(2, enemyOrdinary.Damage);
		}

		[Fact]
		public void SnakeEyes_DiscoversTheRolledCostsAndAddsAnotherChoiceForDoubles()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "WW_400");

			int firstCost = ChoiceCost(game);
			CardPlayTestHelper.Pick(game);
			int secondCost = ChoiceCost(game);
			CardPlayTestHelper.Pick(game);
			Assert.Equal(firstCost == secondCost, game.Player1.Choice != null);
			if (game.Player1.Choice != null)
			{
				Assert.Equal(firstCost, ChoiceCost(game));
				CardPlayTestHelper.Pick(game);
			}
			Assert.Null(game.Player1.Choice);
		}

		[Fact]
		public void ParchedDesperado_GainsThreeAttackWhenASpellWasCastWhileHeld()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable held = CardPlayTestHelper.Hand(game, "WW_407");

			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player2.Hero);
			CardPlayTestHelper.Play(game, held);

			Assert.Equal(3, game.Player1.Hero.AttackDamage);
			EndTurn(game);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void LoadTheChamber_DamagesAndDiscountsTheNextNagaFelSpellAndWeapon()
		{
			Game nagaGame = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable naga = CardPlayTestHelper.Hand(nagaGame, "TSC_827");
			IPlayable nextNaga = CardPlayTestHelper.Hand(nagaGame, "TSC_827");
			CardPlayTestHelper.PlayFromHand(nagaGame, "WW_409", nagaGame.Player2.Hero);
			Assert.Equal(2, nagaGame.Player2.Hero.Damage);
			Assert.Equal(0, naga.Cost);
			Assert.Equal(0, nextNaga.Cost);
			CardPlayTestHelper.Play(nagaGame, naga);
			Assert.Equal(1, nextNaga.Cost);

			Game spellGame = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable felSpell = CardPlayTestHelper.Hand(spellGame, "BT_035");
			IPlayable nextFelSpell = CardPlayTestHelper.Hand(spellGame, "BT_035");
			CardPlayTestHelper.PlayFromHand(spellGame, "WW_409", spellGame.Player2.Hero);
			Assert.Equal(1, felSpell.Cost);
			Assert.Equal(1, nextFelSpell.Cost);
			CardPlayTestHelper.Play(spellGame, felSpell);
			Assert.Equal(2, nextFelSpell.Cost);

			Game weaponGame = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			IPlayable weapon = CardPlayTestHelper.Hand(weaponGame, "CS2_106");
			IPlayable nextWeapon = CardPlayTestHelper.Hand(weaponGame, "CS2_106");
			IPlayable ordinary = CardPlayTestHelper.Hand(weaponGame, "CS2_182");
			CardPlayTestHelper.PlayFromHand(weaponGame, "WW_409", weaponGame.Player2.Hero);
			Assert.Equal(1, weapon.Cost);
			Assert.Equal(1, nextWeapon.Cost);
			Assert.Equal(4, ordinary.Cost);
			CardPlayTestHelper.Play(weaponGame, weapon);
			Assert.Equal(2, nextWeapon.Cost);
			Assert.Equal(4, ordinary.Cost);
		}

		private static void Excavate(Controller controller, int times)
		{
			IPlayable source = CardPlayTestHelper.Hand(controller.Game, "WW_001", controller);
			for (int i = 0; i < times; i++)
				ExcavateMechanics.Excavate(controller, source);
		}

		private static int ChoiceCost(Game game)
		{
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(choices);
			Assert.Single(choices.Select(card => card.Cost).Distinct());
			int cost = choices[0].Cost;
			Assert.InRange(cost, 1, 6);
			return cost;
		}

		private static void EndTurn(Game game)
		{
			PlayerTask endTurn = game.CurrentPlayer.Options()
				.First(option => option.PlayerTaskType == PlayerTaskType.END_TURN);
			Assert.True(game.Process(endTurn));
		}
	}
}
