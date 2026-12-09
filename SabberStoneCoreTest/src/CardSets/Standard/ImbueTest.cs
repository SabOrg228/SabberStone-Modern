// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Imbue. Player tag 3527 counts imbues; the first one replaces the hero power with the class
	/// Blessing, whose @ is the count (replays: Blessing of the Wisp at 4 summons 4 Wisps).
	/// </summary>
	public class ImbueTest
	{
		private static int Imbues(Game game) => game.Player1[GameTag.IMBUE_COUNT];

		private static void Imbue(Game game, int times)
		{
			for (int i = 0; i < times; i++)
			{
				FixtureGameBuilder.PlayMinion(game, "EDR_852");
				game.Player1.UsedMana = 0;
			}
			CardPlayTestHelper.Clear(game.Player1.BoardZone);
		}

		private static void FreshHeroPower(Game game)
		{
			game.Player1.Hero.HeroPower.IsExhausted = false;
			game.Player1.UsedMana = 0;
		}

		// ---------------- subsystem ----------------

		[Fact]
		public void FirstImbue_ReplacesTheHeroPowerWithTheClassBlessing_NextOnlyCount()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "EDR_852");
			Assert.Equal(1, Imbues(game));
			HeroPower blessing = game.Player1.Hero.HeroPower;
			Assert.Equal("EDR_851p", blessing.Card.Id);
			FixtureGameBuilder.PlayMinion(game, "EDR_852");
			Assert.Equal(2, Imbues(game));
			Assert.Same(blessing, game.Player1.Hero.HeroPower);
		}

		[Fact]
		public void Imbue_ClassWithoutABlessing_OnlyCounts()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.WARRIOR);
			string power = game.Player1.Hero.HeroPower.Card.Id;
			FixtureGameBuilder.PlayMinion(game, "EDR_852");
			Assert.Equal(1, Imbues(game));
			Assert.Equal(power, game.Player1.Hero.HeroPower.Card.Id);
		}

		[Theory]
		[InlineData(CardClass.DRUID, "EDR_847p")]
		[InlineData(CardClass.HUNTER, "EDR_850p")]
		[InlineData(CardClass.MAGE, "EDR_851p")]
		[InlineData(CardClass.PALADIN, "EDR_445p")]
		[InlineData(CardClass.PRIEST, "EDR_449p")]
		[InlineData(CardClass.SHAMAN, "EDR_448p")]
		[InlineData(CardClass.ROGUE, "END_000p")]
		[InlineData(CardClass.DEATHKNIGHT, "END_003p")]
		public void Imbue_GivesTheClassBlessing(CardClass cls, string blessing)
		{
			Game game = LocationAndEnchantFixture.NewGame(cls);
			FixtureGameBuilder.PlayMinion(game, "EDR_852");
			Assert.Equal(blessing, game.Player1.Hero.HeroPower.Card.Id);
		}

		// ---------------- Blessings ----------------

		[Theory]
		[InlineData(1)]
		[InlineData(3)]
		public void BlessingOfTheWisp_SummonsWisps_AndSplitsDamageAmongEnemies(int level)
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			Imbue(game, level);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(level, game.Player1.BoardZone.Count(m => m.Card.Id == "EDR_851t"));
			Assert.Equal(level, game.Player2.Hero.Damage);
		}

		[Fact]
		public void BlessingOfTheDragon_ShufflesTwoPortals_ThatSummonDragonsOfTheLevelCostWhenDrawn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.ClearDeck(game.Player1);
			Imbue(game, 4);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "EDR_445pt3"));
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			List<Minion> dragons = game.Player1.BoardZone.ToList();
			Assert.Equal(2, dragons.Count);
			Assert.All(dragons, d =>
			{
				Assert.True(d.Card.IsRace(Race.DRAGON));
				Assert.Equal(4, d.Card.Cost);
			});
		}

		[Fact]
		public void BlessingOfTheWind_TransformsAFriendlyMinionIntoOneThatCostsLevelMore()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.SHAMAN);
			Imbue(game, 2);
			Minion croc = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Croc);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game, croc);
			Minion result = Assert.Single(game.Player1.BoardZone);
			Assert.NotEqual(MinionPlayFixture.Croc, result.Card.Id);
			Assert.Equal(4, result.Card.Cost);
		}

		[Fact]
		public void BlessingOfTheWolf_GivesABeastInHandAttack_AndCostReduction()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.HUNTER);
			Imbue(game, 2);
			IPlayable beast = CardPlayTestHelper.Hand(game, "CS2_172");  // Bloodfen Raptor 3/2, 2 mana, Beast
			IPlayable other = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(5, ((Minion)beast).AttackDamage);
			Assert.Equal(0, beast.Cost);
			Assert.Equal(4, other.Cost);
		}

		[Fact]
		public void BlessingOfTheGolem_SummonsALevelByLevelPlantGolem()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DRUID);
			Imbue(game, 3);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game);
			Minion golem = Assert.Single(game.Player1.BoardZone);
			Assert.StartsWith("EDR_847pt", golem.Card.Id);
			Assert.Equal(3, golem.AttackDamage);
			Assert.Equal(3, golem.Health);
		}

		[Fact]
		public void BlessingOfTheMoon_ChoosesAPlayablePriestCard_ThatCostsLevelLess_AndIsTemporary()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			Imbue(game, 2);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game);
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.NotEmpty(choices);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardClass.PRIEST, c.Class);
				Assert.True(c.Type == CardType.MINION || c.Type == CardType.SPELL);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 2), picked.Cost);
			Assert.True(LocationAndEnchantFixture.IsTemporary(picked));
		}

		[Fact]
		public void BlessingOfTheBronze_GetsAMinionFromAnotherClass_CostingLevelLess()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			Imbue(game, 2);
			FreshHeroPower(game);
			CardPlayTestHelper.UseHeroPower(game);
			IPlayable got = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.NotEqual(CardClass.ROGUE, got.Card.Class);
			Assert.NotEqual(CardClass.NEUTRAL, got.Card.Class);
			Assert.Equal(System.Math.Max(0, got.Card.Cost - 2), got.Cost);
		}

		[Fact]
		public void BlessingOfTheInfinite_FirstUndeadEachTurnGainsLevelAttack()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DEATHKNIGHT);
			Imbue(game, 2);
			Minion first = FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Yeti);   // not Undead: control
			Assert.Equal(4, first.AttackDamage);
			Minion raptor = FixtureGameBuilder.PlayMinion(game, "TLC_432");   // Dread Raptor 3/4, Undead
			Assert.Equal(5, raptor.AttackDamage);
			game.Player1.UsedMana = 0;
			Minion second = FixtureGameBuilder.PlayMinion(game, "TLC_432");
			Assert.Equal(3, second.AttackDamage);
		}

		// ---------------- cards ----------------

		[Fact]
		public void SpiritGatherer_GetsAWisp_AndImbues()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "EDR_871");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "EDR_851t"));
			Assert.Equal(1, Imbues(game));
		}

		[Fact]
		public void Wisprider_ImbuesThenTriggersTheHeroPower()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.MAGE);
			Imbue(game, 1);
			FixtureGameBuilder.PlayMinion(game, "EDR_519");
			Assert.Equal(2, Imbues(game));
			Assert.Equal(2, game.Player1.BoardZone.Count(m => m.Card.Id == "EDR_851t"));
			Assert.Equal(2, game.Player2.Hero.Damage);
		}

		[Theory]
		[InlineData("EDR_800")]
		[InlineData("EDR_852")]
		[InlineData("EDR_449")]
		public void ImbueMinions_Imbue(string id)
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, id);
			Assert.Equal(1, Imbues(game));
		}

		[Fact]
		public void FlutterwingGuardian_HasTauntAndDivineShield()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			Minion m = FixtureGameBuilder.PlayMinion(game, "EDR_800");
			Assert.True(m.HasTaunt);
			Assert.True(m.HasDivineShield);
		}

		[Fact]
		public void JaggedEdgeOfTime_Imbues()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "END_001");
			Assert.NotNull(game.Player1.Hero.Weapon);
			Assert.Equal(1, Imbues(game));
		}

		[Fact]
		public void AegisOfLight_SummonsARandomTwoCostTauntMinion_AndImbues()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "EDR_264");
			Minion m = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(2, m.Card.Cost);
			Assert.True(m.HasTaunt);
			Assert.Equal(1, Imbues(game));
		}

		[Fact]
		public void KaldoreiPriestess_EnemyMinionsMinusTwoAttackUntilYourNextTurn()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.PRIEST);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "EDR_970");
			Assert.Equal(2, enemy.AttackDamage);
			Assert.Equal(1, Imbues(game));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, enemy.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, enemy.AttackDamage);
		}

		[Theory]
		[InlineData(1, 0)]
		[InlineData(2, 2)]
		public void PetalPicker_DrawsTwoIfImbuedTwice(int imbues, int draws)
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti, MinionPlayFixture.Yeti);
			Imbue(game, imbues);
			FixtureGameBuilder.PlayMinion(game, "FIR_921");
			Assert.Equal(draws, game.Player1.HandZone.Count);
		}

		[Fact]
		public void ResplendentDreamweaver_ImbuedTwice_DealsFourToAMinion()
		{
			Game game = LocationAndEnchantFixture.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable early = CardPlayTestHelper.Hand(game, "EDR_860");
			Assert.Null(CardPlayTestHelper.PlayOption(game, early, enemy));
			Imbue(game, 2);
			CardPlayTestHelper.Play(game, early, enemy);
			Assert.Equal(4, enemy.Damage);
		}
	}
}
