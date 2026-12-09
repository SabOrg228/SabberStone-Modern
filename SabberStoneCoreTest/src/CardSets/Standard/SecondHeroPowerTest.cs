// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// the second Hero Power. Blood Doctor Thal'ena (JAIL_446) gives Vampyr's Kiss (JAIL_446hp): "Give a
	/// minion +3 Attack", costs 3 Corpses instead of Mana. Replays (3 and 53 recorded plays): the second power is a
	/// separate entity with its own exhaustion, both powers are used in one turn, the player's activation counters count
	/// both, the enchantment stays. Public path: Options() -> Process.
	/// </summary>
	public class SecondHeroPowerTest
	{
		private const GameTag TemporaryUses = (GameTag)91202;

		private static Game NewGame() => BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);

		private static HeroPowerTask[] Of(Game g, HeroPower power) =>
			g.CurrentPlayer.Options().OfType<HeroPowerTask>().Where(t => ReferenceEquals(t.Power, power)).ToArray();

		private static HeroPowerTask[] Second(Game g) =>
			g.CurrentPlayer.Hero.SecondHeroPower == null
				? new HeroPowerTask[0]
				: Of(g, g.CurrentPlayer.Hero.SecondHeroPower);

		private static void UseSecond(Game g, ICharacter target)
		{
			HeroPowerTask task = Second(g).FirstOrDefault(t => ReferenceEquals(t.Target, target));
			Assert.True(task != null, "no option of the second Hero Power for " + target);
			Assert.True(g.Process(task));
		}

		[Fact]
		public void Battlecry_GivesVampyrsKissAsTheSecondPower_AndKeepsTheHeroPower()
		{
			Game g = NewGame();
			HeroPower own = g.Player1.Hero.HeroPower;
			Assert.Null(g.Player1.Hero.SecondHeroPower);
			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			HeroPower second = g.Player1.Hero.SecondHeroPower;
			Assert.NotNull(second);
			Assert.Equal("JAIL_446hp", second.Card.Id);
			Assert.Equal(3, second.Cost);
			Assert.False(second.IsExhausted);
			Assert.Same(own, g.Player1.Hero.HeroPower);
		}

		[Fact]
		public void VampyrsKiss_IsOfferedForThreeCorpses_AnyMinionButNoHero_WhateverTheMana()
		{
			Game g = NewGame();
			Minion thalena = (Minion)FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Minion mine = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Kobold);
			g.Player1.UsedMana = g.Player1.BaseMana;
			Assert.Equal(0, g.Player1.RemainingMana);

			g.Player1.GainCorpses(2);
			Assert.Empty(Second(g));

			g.Player1.GainCorpses(1);
			HeroPowerTask[] options = Second(g);
			Assert.Equal(3, options.Length);
			Assert.Equal(
				new[] { thalena.Id, mine.Id, theirs.Id }.OrderBy(i => i),
				options.Select(t => t.Target.Id).OrderBy(i => i));
			Assert.DoesNotContain(options, t => t.Target is Hero);
		}

		[Fact]
		public void VampyrsKiss_SpendsThreeCorpsesNotMana_AddsExactlyThreeAttack_AndIsSeparateFromTheHeroPower()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			g.Player1.GainCorpses(7);
			HeroPower second = g.Player1.Hero.SecondHeroPower;
			int mana = g.Player1.RemainingMana;
			int attack = yeti.AttackDamage;

			UseSecond(g, yeti);

			Assert.Equal(attack + 3, yeti.AttackDamage);
			Assert.Equal(4, g.Player1.Corpses);
			Assert.Equal(3, g.Player1.CorpsesSpentThisGame);
			Assert.Equal(mana, g.Player1.RemainingMana);
			Assert.True(second.IsExhausted);
			Assert.Empty(Second(g));
			Assert.False(g.Player1.Hero.HeroPower.IsExhausted);

			// the hero's own Hero Power is still usable this turn, for mana
			HeroPowerTask own = Of(g, g.Player1.Hero.HeroPower).First();
			int ownCost = g.Player1.Hero.HeroPower.Cost;
			Assert.True(g.Process(own));
			Assert.Equal(mana - ownCost, g.Player1.RemainingMana);
			Assert.Equal(2, g.Player1.HeroPowerActivationsThisTurn);
			Assert.Equal(2, g.Player1.NumTimesHeroPowerUsedThisGame);
		}

		[Fact]
		public void VampyrsKiss_RefreshesEachTurn_TheBuffIsPermanent_AndTheBattlecryMinionIsNotNeeded()
		{
			Game g = NewGame();
			Minion thalena = (Minion)FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			g.Player1.GainCorpses(6);
			UseSecond(g, yeti);

			FixtureGameBuilder.Kill(g, thalena);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4 + 3, yeti.AttackDamage);
			Assert.False(g.Player1.Hero.SecondHeroPower.IsExhausted);
			int corpses = g.Player1.Corpses;      // the dead Thal'ena left a Corpse
			Assert.Equal(4, corpses);
			UseSecond(g, yeti);
			Assert.Equal(4 + 6, yeti.AttackDamage);
			Assert.Equal(corpses - 3, g.Player1.Corpses);
			Assert.Empty(Second(g));
		}

		[Fact]
		public void ASecondThalena_DoesNotReplaceOrRefreshTheSecondPower()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			g.Player1.GainCorpses(3);
			HeroPower second = g.Player1.Hero.SecondHeroPower;
			UseSecond(g, yeti);
			Assert.True(second.IsExhausted);

			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Assert.Same(second, g.Player1.Hero.SecondHeroPower);
			Assert.True(second.IsExhausted);
		}

		[Fact]
		public void UsingTheSecondPower_DoesNotConsumeUsesOfATemporaryHeroPower()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "BAR_323");        // Yoink!: a temporary Hero Power for two uses
			CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(2, g.Player1[TemporaryUses]);
			HeroPower temporary = g.Player1.Hero.HeroPower;
			g.Player1.GainCorpses(3);

			UseSecond(g, yeti);

			Assert.Equal(2, g.Player1[TemporaryUses]);
			Assert.Same(temporary, g.Player1.Hero.HeroPower);
		}

		[Fact]
		public void TheSecondPower_IsClonedWithTheGame()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			g.Player1.GainCorpses(3);
			UseSecond(g, yeti);

			Game clone = g.Clone();

			HeroPower copy = clone.Player1.Hero.SecondHeroPower;
			Assert.NotNull(copy);
			Assert.NotSame(g.Player1.Hero.SecondHeroPower, copy);
			Assert.Equal("JAIL_446hp", copy.Card.Id);
			Assert.True(copy.IsExhausted);
			Assert.Equal(g.Hash(), clone.Hash());

			// the copy is independent: refreshing it does not touch the original
			copy.IsExhausted = false;
			Assert.True(g.Player1.Hero.SecondHeroPower.IsExhausted);
		}

		[Fact]
		public void AssembledThalena_GivesTheSecondPowerToo()
		{
			Game g = NewGame();
			CompositionEffectsTest.Play(g, "JAIL_446", "JAIL_446", "JAIL_446");
			Assert.Equal("JAIL_446hp", g.Player1.Hero.SecondHeroPower?.Card.Id);
		}

		[Fact]
		public void ANewHeroCard_TakesTheSecondPowerAway()
		{
			Game g = NewGame();
			FixtureGameBuilder.PlayMinion(g, "JAIL_446");
			g.Player1.GainCorpses(3);
			CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Assert.NotEmpty(Second(g));

			CardPlayTestHelper.PlayFromHand(g, "ICC_828");        // Deathstalker Rexxar

			Assert.Null(g.Player1.Hero.SecondHeroPower);
			Assert.DoesNotContain(g.CurrentPlayer.Options().OfType<HeroPowerTask>(), t => t.Power.Card.Id == "JAIL_446hp");
		}
	}
}
