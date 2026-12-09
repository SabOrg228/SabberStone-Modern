// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>spells (damage, draw, summon, transform). Fixture: BoardAndWeaponFixture (Wild, explicit decks, 10 mana).</summary>
	public class SpellsTest
	{
		private const string ThreeCost = "CS2_122"; // Raid Leader 2/2, 3 mana

		[Fact]
		public void DragonscaleArmaments_DrawsOneStartedSpellAndOneNot()
		{
			// the initial deck holds Frostbolt; Fireball is shuffled in later and "did not start" in the deck
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN, CardClass.PRIEST,
				Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 25).Concat(Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Frostbolt), 5)).ToList());
			game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId(BoardAndWeaponFixture.Fireball)));
			CardPlayTestHelper.PlayFromHand(game, "EDR_251");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Fireball);
		}

		[Fact]
		public void DeadlyBribe_DestroysMinionAndGivesTheOpponentACoin()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_EVENT_402", target);
			Assert.True(target.Zone is GraveyardZone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.HandZone, BoardAndWeaponFixture.Coin));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
		}

		[Fact]
		public void DeadlyBribe_Combo_YouGetACoinToo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Wisp);
			CardPlayTestHelper.PlayFromHand(game, "CATA_EVENT_402", target);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Coin));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.HandZone, BoardAndWeaponFixture.Coin));
		}

		[Fact]
		public void ArrivalOfTheTitans_DrawsTwoSpellsRefreshesManaAndForbidsMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_EVENT_101");
			Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Type == CardType.SPELL));
			Assert.Equal(10, game.Player1.RemainingMana);
			Assert.Null(CardPlayTestHelper.PlayOption(game, yeti));
			IPlayable spell = game.Player1.HandZone.First(p => p.Card.Type == CardType.SPELL);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, spell, game.Player2.Hero));
		}

		[Fact]
		public void TunnelingGeomancer_IsANeutralTwoThree_WithSpellDamage()
		{
			// Prepare: the spell-damage aura is a bonus of the card (checked through the public play)
			Game game = BoardAndWeaponFixture.NewGame();
			Minion m = FixtureGameBuilder.PlayMinion(game, "CATA_EVENT_401");
			Assert.Equal(2, m.AttackDamage);
			Assert.Equal(3, m.Health);
			Assert.True(m[GameTag.SPELLPOWER] > 0);
		}

		[Fact]
		public void SpellweaversBrilliance_CostsLessForSpellDamageDealtThisTurn_AndSummonsASixSixDragon()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			IPlayable brilliance = CardPlayTestHelper.Hand(game, "CATA_452");
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.Equal(7, brilliance.Cost);
			CardPlayTestHelper.Play(game, brilliance);
			Minion dragon = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(6, dragon.AttackDamage);
			Assert.Equal(6, dragon.Health);
			Assert.True(dragon.Card.IsRace(Race.DRAGON));
		}

		[Fact]
		public void Shellnado_SpendsArmorAndDamagesAllMinionsOnceForEach()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			game.Player1.Hero.Armor = 3;
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_601");
			Assert.Equal(0, game.Player1.Hero.Armor);
			Assert.Equal(3, mine.Damage);
			Assert.Equal(3, theirs.Damage);
		}

		[Fact]
		public void SoulrestCeremony_GivesPlusOneAttackAndRush_ThenMinionsDieAtTheEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion a = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "DINO_417");
			Assert.Equal(5, a.AttackDamage);
			Assert.Equal(3, b.AttackDamage);
			Assert.True(a[GameTag.RUSH] > 0);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(a.Zone is GraveyardZone);
			Assert.True(b.Zone is GraveyardZone);
		}

		[Fact]
		public void SylvanassTriumph_DealsThree_AndHitsAllEnemiesOnTheSecondCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_557", first);
			Assert.Equal(3, first.Damage);
			Assert.Equal(0, second.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
			CardPlayTestHelper.PlayFromHand(game, "CATA_557", second);
			Assert.Equal(6, first.Damage);
			Assert.Equal(3, second.Damage);
			Assert.Equal(3, game.Player2.Hero.Damage);
		}

		[Fact]
		public void DevouringPlague_SplitsFourDamageAmongEnemyMinionsWithLifesteal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			Minion a = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion b = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CORE_BAR_311");
			Assert.Equal(4, a.Damage + b.Damage);
			Assert.Equal(6, game.Player1.Hero.Damage);
		}

		[Fact]
		public void Whirlpool_DestroysAllMinionsAndEveryCopyInHandsAndDecks()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Deck(game.Player2, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "TSC_209");
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Yeti));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Croc));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player2.DeckZone, BoardAndWeaponFixture.Yeti));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.DeckZone, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void Initiation_KillingTheMinionSummonsACopyForYou()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CORE_SCH_512", target);
			Assert.True(target.Zone is GraveyardZone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void Initiation_SurvivingMinionGivesNoCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "CORE_SCH_512", target);
			Assert.Equal(4, target.Damage);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void Typhoon_ShufflesEveryMinionIntoARandomPlayersDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Raptor);
			int decks = game.Player1.DeckZone.Count + game.Player2.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "EDR_232");
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(decks + 3, game.Player1.DeckZone.Count + game.Player2.DeckZone.Count);
		}

		[Fact]
		public void Typhoon_ShufflesTheMinionItself_SoItsEndOfTurnEnchantmentIsGone()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.BaseMana = 11;
			Minion totem = CardPlayTestHelper.Board(game.Player2, "NEW1_009");
			CardPlayTestHelper.PlayFromHand(game, "CFM_603", totem);
			Assert.Same(game.Player1, totem.Controller);
			Assert.True(totem.HasCharge);

			CardPlayTestHelper.PlayFromHand(game, "EDR_232");

			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Contains(game.Player1.DeckZone.Concat(game.Player2.DeckZone),
				p => ReferenceEquals(p, totem));
			CardPlayTestHelper.EndTurn(game);
			Assert.False(totem.HasCharge);
		}

		[Fact]
		public void BurstingShot_DealsTwoToThreeDifferentEnemies()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion[] enemies = { CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound), CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound),
				CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound), CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound) };
			CardPlayTestHelper.PlayFromHand(game, "FIR_909");
			int[] damages = enemies.Select(e => e.Damage).Append(game.Player2.Hero.Damage).ToArray();
			Assert.Equal(3, damages.Count(d => d == 2));
			Assert.Equal(6, damages.Sum());
		}

		[Fact]
		public void WaveOfTar_DamagesEnemyMinions_AndRaisesTheirCostNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable inHand = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "TLC_439");
			Assert.Equal(2, enemy.Damage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(6, inHand.Cost);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, inHand.Cost);
		}

		[Fact]
		public void RenewingFlames_HitsTheLowestHealthEnemyTwice()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion low = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Minion mid = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion high = CardPlayTestHelper.Board(game.Player2, "CS2_186");   // War Golem 7/7: no tie with the Yeti's 5 Health
			CardPlayTestHelper.PlayFromHand(game, "EDR_255");
			Assert.True(low.Zone is GraveyardZone);
			Assert.True(mid.Zone is GraveyardZone);
			Assert.Equal(0, high.Damage);
		}

		[Fact]
		public void PantherMask_SetsStatsToFiveFourGivesStealthAndDrawsTwo()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "DINO_432", target);
			Assert.Equal(5, target.AttackDamage);
			Assert.Equal(4, target.Health);
			Assert.True(target.HasStealth);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void StellarBalance_GetsMoonfireAndStarfireWithSpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "EDR_874");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Name == "Moonfire" && p[GameTag.SPELLPOWER] >= 1);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Name == "Starfire" && p[GameTag.SPELLPOWER] >= 1);
		}

		[Fact]
		public void Overheat_BuffsMinions_AndDiscardingANatureSpellBuffsMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion minion = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "FIR_906");
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
			CardPlayTestHelper.Hand(game, "CS2_013");
			CardPlayTestHelper.PlayFromHand(game, "FIR_906");
			Assert.Equal(7, minion.AttackDamage);
			Assert.Equal(8, minion.Health);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_013"));
		}

		[Fact]
		public void ScorchingWinds_DiscardingAFireSpellDealsThreeMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion first = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion second = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "FIR_910", first);
			Assert.Equal(3, first.Damage);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.PlayFromHand(game, "FIR_910", second);
			Assert.Equal(6, second.Damage);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Fireball));
		}

		[Fact]
		public void FrontLines_SummonsFromBothDecksUntilABoardIsFull()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, Enumerable.Repeat(BoardAndWeaponFixture.Croc, 10).ToArray());
			CardPlayTestHelper.Deck(game.Player2, Enumerable.Repeat(BoardAndWeaponFixture.Raptor, 10).ToArray());
			CardPlayTestHelper.PlayFromHand(game, "TID_949");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(BoardAndWeaponFixture.Croc, m.Card.Id));
			Assert.Equal(7, game.Player2.BoardZone.Count);
			Assert.All(game.Player2.BoardZone, m => Assert.Equal(BoardAndWeaponFixture.Raptor, m.Card.Id));
		}

		[Fact]
		public void Ascendance_TransformsFriendlyMinionsIntoMoreExpensiveOnesThatSummonTheOriginal()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "CATA_567");
			Minion changed = game.Player1.BoardZone.OfType<Minion>().Single();
			Assert.NotEqual(BoardAndWeaponFixture.Croc, changed.Card.Id);
			Assert.Equal(3, changed.Card.Cost);
			FixtureGameBuilder.Kill(game, changed);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Croc));
		}

		[Fact]
		public void TributeDance_ChoosesAMinionThenATemplateToTransformItInto()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion template = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "DINO_414", mine);
			if (game.Player1.Choice != null)
				CardPlayTestHelper.Pick(game);
			Assert.Equal(BoardAndWeaponFixture.Yeti, game.Player1.BoardZone.OfType<Minion>().Single().Card.Id);
		}

		[Fact]
		public void Cryosleep_DealsFourAndDrawsOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "TLC_440", target);
			Assert.Equal(4, target.Damage);
			Assert.Equal(1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Cryosleep_Kindred_DrawsAnother()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion target = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(game, "TLC_440", target);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		[Fact]
		public void GravedawnVoidbulb_SummonsATauntFourCostMinion_KindredDoesItAgain()
		{
			Game plain = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(plain, "TLC_815");
			Minion one = Assert.Single(plain.Player1.BoardZone);
			Assert.Equal(4, one.Card.Cost);
			Assert.True(one.HasTaunt);

			Game kin = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion bait = CardPlayTestHelper.Board(kin.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(kin, "CS2_234", bait);
			CardPlayTestHelper.PassRound(kin);
			CardPlayTestHelper.Clear(kin.Player1.HandZone);
			CardPlayTestHelper.PlayFromHand(kin, "TLC_815");
			Assert.Equal(2, kin.Player1.BoardZone.Count);
			Assert.All(kin.Player1.BoardZone, m => Assert.True(m.Card.Cost == 4 && m.HasTaunt));
		}

		[Fact]
		public void Hybridization_DrawsOneMinionOfEachCostFromOneToFour()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, ThreeCost, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "TLC_236");
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Equal(new[] { 1, 2, 3, 4 }, game.Player1.HandZone.Select(p => p.Cost).OrderBy(c => c).ToArray());
		}

		[Fact]
		public void Hybridization_Kindred_TheyCostOneLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CS2_013");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, ThreeCost, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, "TLC_236");
			Assert.Equal(new[] { 0, 1, 2, 3 }, game.Player1.HandZone.Select(p => p.Cost).OrderBy(c => c).ToArray());
		}

		[Fact]
		public void Runeforging_DrawsAWeaponAndSpendsACorpseToDiscountIt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			game.Player1.GainCorpses(2);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.WarAxe, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "LEG_RLK_715");
			IPlayable axe = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.WarAxe, axe.Card.Id);
			Assert.Equal(1, axe.Cost);
			Assert.Equal(1, game.Player1.Corpses);
		}

		[Fact]
		public void Runeforging_WithoutCorpsesTheWeaponKeepsItsCost()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.WarAxe, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "LEG_RLK_715");
			Assert.Equal(2, Assert.Single(game.Player1.HandZone).Cost);
		}

		[Fact]
		public void SearingReflection_DrawsAMinionAndSummonsAnEightEightDivineShieldCopy()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "FIR_941");
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, BoardAndWeaponFixture.Croc));
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(BoardAndWeaponFixture.Croc, copy.Card.Id);
			Assert.Equal(8, copy.AttackDamage);
			Assert.Equal(8, copy.Health);
			Assert.True(copy.HasDivineShield);
		}

		[Fact]
		public void FungalFortunes_DrawsThreeAndDiscardsTheMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "BT_128");
			IPlayable kept = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Fireball, kept.Card.Id);
		}

		[Fact]
		public void Germination_SummonsATauntCopyOfAFriendlyMinion()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			Minion original = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "BT_129", original);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, BoardAndWeaponFixture.Croc));
			Assert.Contains(game.Player1.BoardZone, m => m != original && m.HasTaunt);
			Assert.False(original.HasTaunt);
		}

		[Fact]
		public void SavoryDeviateDelight_TransformsAMinionInEachHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			IPlayable mine = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable theirs = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti, game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "WC_017");
			Assert.NotEqual(BoardAndWeaponFixture.Yeti, game.Player1.HandZone.Single().Card.Id);
			Assert.NotEqual(BoardAndWeaponFixture.Yeti, game.Player2.HandZone.Single().Card.Id);
			Assert.All(new[] { game.Player1.HandZone.Single(), game.Player2.HandZone.Single() },
				p => Assert.True(p.Card.IsRace(Race.PIRATE) || p.Card[GameTag.STEALTH] > 0));
		}

		[Fact]
		public void MuckPools_TransformsAFriendlyMinionIntoOneCostingOneMore()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion croc = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Location pools = LocationAndEnchantFixture.PlayLocation(game, "REV_923");
			LocationAndEnchantFixture.Activate(game, pools, croc);
			Minion changed = Assert.Single(game.Player1.BoardZone, m => !(m is Location));
			Assert.Equal(3, changed.Card.Cost);
			Assert.NotEqual(BoardAndWeaponFixture.Croc, changed.Card.Id);
		}

		[Fact]
		public void MuckPools_OnlyFriendlyMinionsAreTargets()
		{
			// Regression: the default Location rule offered enemy minions and the transform corrupted both boards
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Location pools = LocationAndEnchantFixture.PlayLocation(game, "REV_923");
			var targets = game.Player1.Options().Where(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && ReferenceEquals(o.Source, pools))
				.Select(o => o.Target).ToList();
			Assert.Contains(mine, targets);
			Assert.DoesNotContain(enemy, targets);
			Assert.DoesNotContain(pools, targets);
		}

		[Fact]
		public void Floopy_IgnoresPlayedLocations()
		{
			// Regression: Floopy turned into a Location, whose copy in the graveyard kept a live trigger (clone-hash)
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Hand(game, "BOT_434");
			LocationAndEnchantFixture.PlayLocation(game, "VAC_517");
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id == "BOT_434");
		}

		[Fact]
		public void SoulImmolation_ReplacesTheHeroPowerWithCollapsingStar()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_EVENT_101");
			Assert.Equal("JAIL_EVENT_101hp", game.Player1.Hero.HeroPower.Card.Id);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, enemy.Damage + game.Player2.Hero.Damage);
		}
	}
}
