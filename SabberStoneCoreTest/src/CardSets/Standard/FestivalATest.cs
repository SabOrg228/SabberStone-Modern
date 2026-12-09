// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class FestivalATest
	{
		[Fact]
		public void RowdyFan_GivesTheChosenMinionFourAttackUntilItDies()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion fan = (Minion)CardPlayTestHelper.Hand(game, "ETC_107");

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fan, friendly));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fan, enemy));
			CardPlayTestHelper.Play(game, fan, friendly);

			Assert.Equal((1, 5), (fan.AttackDamage, fan.Health));
			Assert.Equal(8, friendly.AttackDamage);
			Assert.Equal(4, enemy.AttackDamage);

			FixtureGameBuilder.Kill(game, fan);

			Assert.Equal(4, friendly.AttackDamage);
		}

		[Fact]
		public void ObsessiveFan_GivesTheChosenMinionStealthUntilItDies()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion fan = (Minion)CardPlayTestHelper.Hand(game, "ETC_108");

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fan, friendly));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fan, enemy));
			CardPlayTestHelper.Play(game, fan, enemy);

			Assert.Equal(1, enemy[GameTag.STEALTH]);
			Assert.Equal(0, friendly[GameTag.STEALTH]);

			FixtureGameBuilder.Kill(game, fan);

			Assert.Equal(0, enemy[GameTag.STEALTH]);
		}

		[Theory]
		[InlineData("ETC_107")]
		[InlineData("ETC_108")]
		public void Fan_BattlecryCanResolveWithoutAnyMinionTargets(string cardId)
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable fan = CardPlayTestHelper.Hand(game, cardId);

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fan));
			CardPlayTestHelper.Play(game, fan);

			Minion played = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(cardId, played.Card.Id);
			Assert.Equal(cardId == "ETC_107" ? 1 : 2, played.AttackDamage);
			Assert.Equal(0, played[GameTag.STEALTH]);
		}

		[Fact]
		public void RowdyFan_RemovesItsBuffWhenReturnedToHand()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion fan = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_107", target);
			Assert.Equal(8, target.AttackDamage);

			CardPlayTestHelper.PlayFromHand(game, "EX1_049", fan);

			Assert.Equal(4, target.AttackDamage);
			Assert.Contains(game.Player1.HandZone, card => card.Id == fan.Id);
		}

		[Fact]
		public void RowdyFan_LosesItsAuraWhenSilencedInTheClone()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion fan = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_107", target);
			Game clone = game.Clone(resetRandomSeed: false);
			Minion copy = (Minion)clone.IdEntityDic[target.Id];
			Assert.Equal(8, copy.AttackDamage);

			CardPlayTestHelper.PlayFromHand(clone, "CS2_203", (Minion)clone.IdEntityDic[fan.Id]);

			Assert.Equal(4, copy.AttackDamage);
			Assert.Equal(8, target.AttackDamage);
		}

		[Fact]
		public void ObsessiveFan_LeavingPlayDoesNotRemovePrintedStealth()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion target = CardPlayTestHelper.Board(game.Player1, "EX1_010");
			Assert.True(target.HasStealth);
			Minion fan = (Minion)CardPlayTestHelper.PlayFromHand(game, "ETC_108", target);

			FixtureGameBuilder.Kill(game, fan);

			Assert.True(target.HasStealth);
		}

		[Fact]
		public void MerchSeller_PutsASpellOnTopOfTheOpponentsDeckAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "ETC_111");

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(CardType.SPELL, Assert.Single(game.Player2.HandZone).Card.Type);
			Assert.Single(game.Player2.DeckZone, card => card.Card.Id == "CS2_182");
		}

		[Fact]
		public void RushTheStage_DrawsTwoRushMinionsAndReducesTheirCostsByOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Deck(game.Player1, "ETC_073", "ETC_073", "CS2_182");

			CardPlayTestHelper.PlayFromHand(game, "ETC_200");

			IPlayable[] drawn = game.Player1.HandZone.ToArray();
			Assert.Equal(2, drawn.Length);
			Assert.All(drawn, card =>
			{
				Assert.Equal("ETC_073", card.Card.Id);
				Assert.Equal(3, card.Card.Cost);
				Assert.Equal(2, card.Cost);
				Assert.Equal(1, card.Card[GameTag.RUSH]);
			});
			Assert.Single(game.Player1.DeckZone, card => card.Card.Id == "CS2_182");
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Fact]
		public void HarmonicPop_DealsThreeAndSummonsASixSix()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");

			CardPlayTestHelper.PlayFromHand(game, "ETC_314");

			Assert.Equal(3, friendly.Damage);
			Assert.Equal(3, enemy.Damage);
			Minion popstar = Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "ETC_314t2");
			Assert.Equal((6, 6), (popstar.AttackDamage, popstar.Health));
			Assert.Equal(4, game.Player1.RemainingMana);
		}

		[Fact]
		public void HarmonicPop_OnTheOpponentsTurnDealsSixAndSummonsAThreeThree()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.PRIEST);
			IPlayable spell = CardPlayTestHelper.Hand(game, "ETC_314", game.Player2);
			CardPlayTestHelper.EndTurn(game);
			Minion friendly = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");

			Assert.Equal("ETC_314t", game.IdEntityDic[spell.Id].Card.Id);
			CardPlayTestHelper.Play(game, (IPlayable)game.IdEntityDic[spell.Id]);

			Assert.Equal(6, friendly.Damage);
			Assert.Equal(6, enemy.Damage);
			Minion popstar = Assert.Single(game.Player2.BoardZone, minion => minion.Card.Id == "ETC_314t2");
			Assert.Equal((3, 3), (popstar.AttackDamage, popstar.Health));
		}

		[Fact]
		public void LeadDancer_DeathrattleSummonsTheOnlyDeckMinionWithLessAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN);
			var deck = CardPlayTestHelper.Deck(game.Player1, "CS2_231", "CS2_182");
			IPlayable eligible = deck[0];
			IPlayable equalAttack = deck[1];
			Minion dancer = FixtureGameBuilder.PlayMinion(game, "ETC_328");
			Assert.Equal(4, dancer.AttackDamage);

			FixtureGameBuilder.Kill(game, dancer);

			Assert.IsType<GraveyardZone>(dancer.Zone);
			Assert.Same(eligible, Assert.Single(game.Player1.BoardZone));
			Assert.Same(equalAttack, Assert.Single(game.Player1.DeckZone));
		}

		[Fact]
		public void StarlightGroove_RefreshesTheHerosShieldForEachHolySpell()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");

			CardPlayTestHelper.PlayFromHand(game, "ETC_330");
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, enemy, game.Player1.Hero);
			Assert.Equal(0, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.Equal(30, game.Player1.Hero.Health);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS1_130", enemy);
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.Equal(3, enemy.Damage);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, enemy, game.Player1.Hero);
			Assert.Equal(0, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.Equal(30, game.Player1.Hero.Health);

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS1_130", enemy);
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.Equal(6, enemy.Damage);
		}

		[Fact]
		public void Dreamboat_HealsOtherFriendlyMinionsAndCountsOnlyActualOverheal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion oneMissing = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion exactlyThreeMissing = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion stillDamaged = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			oneMissing.Damage = 1;
			exactlyThreeMissing.Damage = 3;
			stillDamaged.Damage = 4;

			Minion dreamboat = FixtureGameBuilder.PlayMinion(game, "ETC_332");

			Assert.Equal(0, oneMissing.Damage);
			Assert.Equal(0, exactlyThreeMissing.Damage);
			Assert.Equal(1, stillDamaged.Damage);
			Assert.Equal((2, 3), (dreamboat.AttackDamage, dreamboat.Health));
		}

		[Fact]
		public void Dreamboat_CountsOverhealAfterHealingIsDoubled()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			minion.Damage = 3;
			game.Player1.ControllerAuraEffects[GameTag.ALL_HEALING_DOUBLE] = 1;

			Minion dreamboat = FixtureGameBuilder.PlayMinion(game, "ETC_332");

			Assert.Equal(0, minion.Damage);
			Assert.Equal((2, 3), (dreamboat.AttackDamage, dreamboat.Health));
		}

		[Fact]
		public void Dreamboat_DoesNotGainStatsWhenHealingIsConvertedToDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			game.Player1.RestoreToDamage = true;

			Minion dreamboat = FixtureGameBuilder.PlayMinion(game, "ETC_332");

			Assert.Equal(3, minion.Damage);
			Assert.Equal((1, 2), (dreamboat.AttackDamage, dreamboat.Health));
		}

		[Fact]
		public void Dreamboat_DoesNotGainStatsWhenAnEnemyMinionBlocksHealing()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion minion = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			minion.Damage = 1;
			CardPlayTestHelper.Board(game.Player2, "LEG_RLK_115");

			Minion dreamboat = FixtureGameBuilder.PlayMinion(game, "ETC_332");

			Assert.Equal(1, minion.Damage);
			Assert.Equal((1, 2), (dreamboat.AttackDamage, dreamboat.Health));
		}

		[Fact]
		public void Freebird_CountsEarlierCopiesPlayedEvenAfterTheyDie()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion first = FixtureGameBuilder.PlayMinion(game, "ETC_336");
			Assert.Equal((2, 2), (first.AttackDamage, first.Health));
			Assert.Equal(1, first[GameTag.CHARGE]);

			FixtureGameBuilder.Kill(game, first);
			Minion second = FixtureGameBuilder.PlayMinion(game, "ETC_336");

			Assert.Equal((3, 3), (second.AttackDamage, second.Health));
			Assert.Equal(1, second[GameTag.CHARGE]);
		}

		[Fact]
		public void Freebird_CountsEarlierPlayWhenTheSameEntityWasBouncedAndReplayed()
		{
			Game game = FixtureGameBuilder.NewGame();
			Minion freebird = FixtureGameBuilder.PlayMinion(game, "ETC_336");
			Assert.Equal((2, 2), (freebird.AttackDamage, freebird.Health));

			CardPlayTestHelper.PlayFromHand(game, "EX1_049", freebird);
			CardPlayTestHelper.Play(game, freebird);

			Assert.Equal((3, 3), (freebird.AttackDamage, freebird.Health));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void SaxophoneSoloist_AddsOneCopyOnlyWhenItHasNoOtherFriendlyMinions(bool hasOtherMinion)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			if (hasOtherMinion)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");

			Minion soloist = FixtureGameBuilder.PlayMinion(game, "ETC_358");

			Assert.Equal((1, 2), (soloist.AttackDamage, soloist.Health));
			Assert.Equal(hasOtherMinion ? 0 : 1,
				game.Player1.HandZone.Count(card => card.Card.Id == "ETC_358"));
		}

		[Fact]
		public void PackTheHouse_SummonsMinionsAtEachPrintedCostAndOverloadsTwo()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);

			CardPlayTestHelper.PlayFromHand(game, "ETC_370");

			foreach (int cost in new[] { 3, 4, 5, 6 })
				Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Cost == cost);
			Assert.Equal(3, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.OverloadOwed);
		}

		[Fact]
		public void HarmonicMood_GivesTwoAttackAndFourArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID);

			CardPlayTestHelper.PlayFromHand(game, "ETC_379");

			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			Assert.Equal(4, game.Player1.Hero.Armor);

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(0, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void HarmonicMood_OnTheOpponentsTurnGivesFourAttackAndTwoArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.DRUID);
			IPlayable spell = CardPlayTestHelper.Hand(game, "ETC_379", game.Player2);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Play(game, spell);

			Assert.Equal(4, game.Player2.Hero.AttackDamage);
			Assert.Equal(2, game.Player2.Hero.Armor);

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(0, game.Player2.Hero.AttackDamage);
		}

		[Fact]
		public void Halveria_BuffsFriendlyMinionsOnlyAfterAFriendlyRushMinionAttacks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			Minion nonRush = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion rush = CardPlayTestHelper.Board(game.Player1, "ETC_073");
			FixtureGameBuilder.PlayMinion(game, "ETC_399");
			Minion firstDummy = CardPlayTestHelper.Board(game.Player2, "GVG_093");

			CardPlayTestHelper.Attack(game, nonRush, firstDummy);
			Assert.Equal(4, nonRush.AttackDamage);
			Assert.Equal(1, rush.AttackDamage);

			Minion secondDummy = CardPlayTestHelper.Board(game.Player2, "GVG_093");
			CardPlayTestHelper.Attack(game, rush, secondDummy);

			Assert.Equal(5, nonRush.AttackDamage);
			Assert.Equal(2, rush.AttackDamage);
			Assert.Equal(5, Assert.Single(game.Player1.BoardZone, minion => minion.Card.Id == "ETC_399").AttackDamage);
		}

		[Fact]
		public void InstrumentSmasher_EquipsADemonHunterWeaponWhenItsWeaponBreaks()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			FixtureGameBuilder.PlayMinion(game, "ETC_400");
			CardPlayTestHelper.PlayFromHand(game, "BT_922");
			IPlayable originalWeapon = game.Player1.Hero.Weapon;
			Assert.Equal("BT_922", originalWeapon.Card.Id);

			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Same(originalWeapon, game.Player1.Hero.Weapon);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			IPlayable replacement = game.Player1.Hero.Weapon;
			Assert.NotNull(replacement);
			Assert.NotSame(originalWeapon, replacement);
			Assert.Equal(CardType.WEAPON, replacement.Card.Type);
			Assert.True(Cards.IsClassCard(replacement.Card, CardClass.DEMONHUNTER));
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void PowerSlider_GainsOneOneForEachDifferentPreviouslyPlayedMinionType()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "CS2_171");
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "CS2_182");

			Minion slider = FixtureGameBuilder.PlayMinion(game, "ETC_408");

			Assert.Equal((4, 5), (slider.AttackDamage, slider.Health));
			Assert.Equal(1, slider[GameTag.RUSH]);
			Assert.Equal(0, game.Player1.RemainingMana);
		}
	}
}
