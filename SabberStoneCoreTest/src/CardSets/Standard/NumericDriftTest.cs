// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// fixture: explicit decks (no DeckZone.Fill), empty hands, 10 mana.
	/// Actions go through Controller.Options() -> Game.Process() via the CardPlayTestHelper helpers.
	/// </summary>
	internal static class GolemStatFixture
	{
		internal static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = p1,
				Player2HeroClass = p2,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		internal static Minion Golem(Controller c) => CardPlayTestHelper.Board(c, "CS2_186"); // War Golem 7/7
	}

	/// <summary>A: numbers in effects aligned to snapshot 251952; Vanilla copies keep the old ones.</summary>
	public class NumericDriftTest
	{
		[Theory]
		[InlineData("BRM_034")]
		[InlineData("WON_329")]
		public void BlackwingCorruptor_Deals5WithDragon(string id)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.Hand(game, "EX1_043"); // Twilight Drake, Dragon
			CardPlayTestHelper.PlayFromHand(game, id, game.Player2.Hero);
			Assert.Equal(25, game.Player2.Hero.Health);
		}

		[Fact]
		public void RapidFire_Deals2_TwinspellToo()
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "DAL_373", game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			IPlayable copy = game.Player1.HandZone.Single(p => p.Card.Id == "DAL_373ts");
			CardPlayTestHelper.Play(game, copy, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("DRG_403")]
		[InlineData("CORE_DRG_403")]
		public void BlowtorchSaboteur_NextHeroPowerCosts2More(string id)
		{
			Game game = GolemStatFixture.NewGame();
			var saboteur = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(3, saboteur.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, game.Player2.Hero.HeroPower.Cost);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, game.Player2.Hero.HeroPower.Cost);
		}

		[Theory]
		[InlineData("EX1_134", 27)]
		[InlineData("CORE_EX1_134", 27)]
		[InlineData("VAN_EX1_134", 28)]
		public void SI7Agent_Combo(string id, int health)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, id, game.Player2.Hero);
			Assert.Equal(health, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("EX1_248", 1)]
		[InlineData("EX1_250", 2)]
		[InlineData("EX1_259", 1)]
		[InlineData("CORE_EX1_259", 1)]
		[InlineData("AT_051", 2)]
		[InlineData("AT_053", 1)]
		[InlineData("UNG_025", 1)]
		public void Overload(string id, int overload)
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(overload, game.Player1.OverloadOwed);
		}

		[Theory]
		[InlineData("EX1_259")]
		[InlineData("CORE_EX1_259")]
		public void LightningStorm_Deals3ToEachEnemyMinion(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			Minion[] golems = { GolemStatFixture.Golem(game.Player2), GolemStatFixture.Golem(game.Player2), GolemStatFixture.Golem(game.Player2) };
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.All(golems, g => Assert.Equal(4, g.Health));
		}

		[Theory]
		[InlineData("EX1_320")]
		[InlineData("VAN_EX1_320")]
		[InlineData("WON_323")]
		public void BaneOfDoom_Deals3(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			Minion golem = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, id, golem);
			Assert.Equal(4, golem.Health);
		}

		[Theory]
		[InlineData("EX1_609", 1)]
		[InlineData("WON_018", 1)]
		[InlineData("VAN_EX1_609", 3)]
		public void Snipe(string id, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.EndTurn(game);
			var golem = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_186");
			Assert.Equal(health, golem.Health);
		}

		[Fact]
		public void KabalLackey_NextSecretCosts1()
		{
			Game game = GolemStatFixture.NewGame();
			IPlayable counterspell = CardPlayTestHelper.Hand(game, "EX1_287");
			CardPlayTestHelper.PlayFromHand(game, "CFM_066");
			Assert.Equal(1, counterspell.Cost);
		}

		[Theory]
		[InlineData("CFM_816")]
		[InlineData("WON_300")]
		public void VirmenSensei_Gives3_3(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER);
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, id, croc);
			Assert.Equal(croc.Card.ATK + 3, croc.AttackDamage);
			Assert.Equal(croc.Card.Health + 3, croc.Health);
		}

		[Fact]
		public void RottenApplebaum_Restores6()
		{
			Game game = GolemStatFixture.NewGame();
			game.Player1.Hero.Damage = 10;
			Minion applebaum = CardPlayTestHelper.Board(game.Player1, "GIL_667");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", applebaum);
			Assert.True(applebaum.IsDead);
			Assert.Equal(26, game.Player1.Hero.Health);
		}

		[Theory]
		[InlineData("GVG_004")]
		[InlineData("WON_035")]
		public void GoblinBlastmage_Deals6(string id)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "GVG_006"); // Mechwarper, Mech
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("GVG_011")]
		[InlineData("WON_314")]
		public void Shrinkmeister_Minus3(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.PRIEST);
			Minion golem = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, id, golem);
			Assert.Equal(4, golem.AttackDamage);
		}

		[Theory]
		[InlineData("ICC_055")]
		[InlineData("CORE_ICC_055")]
		public void DrainSoul_Deals3Lifesteal(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			Minion golem = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, id, golem);
			Assert.Equal(4, golem.Health);
			Assert.Equal(23, game.Player1.Hero.Health);
		}

		[Fact]
		public void FirelandsPortal_Deals6_Summons6Cost()
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "KAR_076", game.Player2.Hero);
			Assert.Equal(24, game.Player2.Hero.Health);
			Assert.Equal(6, game.Player1.BoardZone.Single().Card.Cost);
		}

		[Theory]
		[InlineData("CS2_009", 3, 4)]
		[InlineData("CORE_CS2_009", 3, 4)]
		[InlineData("VAN_CS2_009", 3, 3)]
		public void MarkOfTheWild(string id, int atk, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, id, wisp);
			Assert.Equal(atk, wisp.AttackDamage);
			Assert.Equal(health, wisp.Health);
			Assert.True(wisp.HasTaunt);
		}

		[Theory]
		[InlineData("CS2_042", 26)]
		[InlineData("VAN_CS2_042", 27)]
		public void FireElemental(string id, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, id, game.Player2.Hero);
			Assert.Equal(health, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("CS2_097", 23)]
		[InlineData("VAN_CS2_097", 22)]
		public void TruesilverChampion(string id, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(health, game.Player1.Hero.Health);
		}

		[Fact]
		public void DarkPact_Restores8()
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_017", wisp);
			Assert.True(wisp.IsDead);
			Assert.Equal(28, game.Player1.Hero.Health);
		}

		[Fact]
		public void Undertaker_Gains1_1()
		{
			Game game = GolemStatFixture.NewGame();
			Minion undertaker = CardPlayTestHelper.Board(game.Player1, "FP1_028");
			CardPlayTestHelper.PlayFromHand(game, "EX1_029"); // Leper Gnome, Deathrattle
			Assert.Equal(undertaker.Card.ATK + 1, undertaker.AttackDamage);
			Assert.Equal(undertaker.Card.Health + 1, undertaker.Health);
		}

		[Fact]
		public void SpreadingMadness_Deals13()
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "OG_116");
			Assert.Equal(60 - 13, game.Player1.Hero.Health + game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("OG_283", 9, false)]
		[InlineData("WON_125", 9, false)]
		[InlineData("OG_284", 7, true)]
		[InlineData("WON_124", 7, true)]
		[InlineData("OG_293", 10, false)]
		[InlineData("WON_304", 10, false)]
		public void CthunBuffs(string id, int stats, bool taunt)
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, id);
			var cthun = (Minion)game.IdEntityDic[game.Player1.ProxyCthun];
			Assert.Equal(stats, cthun.AttackDamage);
			Assert.Equal(stats, cthun.Health);
			Assert.Equal(taunt, cthun.HasTaunt);
		}

		[Theory]
		[InlineData("OG_311")]
		[InlineData("WON_333")]
		public void ALightInTheDarkness_PaladinMinionPlus2(string id)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, id);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.All(offers, c => Assert.True(c.Class == CardClass.PALADIN && c.Type == CardType.MINION, c.Id));
			var picked = (Minion)CardPlayTestHelper.Pick(game);
			Assert.Equal(picked.Card.ATK + 2, picked.AttackDamage);
			Assert.Equal(picked.Card.Health + 2, picked.Health);
		}

		[Theory]
		[InlineData("AT_001")]
		[InlineData("WON_341")]
		public void FlameLance_Deals25(string id)
		{
			Game game = GolemStatFixture.NewGame();
			Minion matriarch = CardPlayTestHelper.Board(game.Player2, "UNG_957t1"); // 8/12
			CardPlayTestHelper.PlayFromHand(game, id, matriarch);
			Assert.True(matriarch.IsDead);
		}

		[Theory]
		[InlineData("AT_006")]
		[InlineData("WON_029")]
		public void DalaranAspirant_SpellDamage1(string id)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero); // Moonfire
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("AT_015")]
		[InlineData("WON_342")]
		public void Convert_Costs3_CopyCosts1(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.PRIEST);
			Minion golem = GolemStatFixture.Golem(game.Player2);
			IPlayable convert = CardPlayTestHelper.Hand(game, id);
			Assert.Equal(3, convert.Cost);
			CardPlayTestHelper.Play(game, convert, golem);
			IPlayable copy = game.Player1.HandZone.Single();
			Assert.Equal("CS2_186", copy.Card.Id);
			Assert.Equal(1, copy.Cost);
		}

		[Theory]
		[InlineData("AT_021")]
		[InlineData("WON_099")]
		public void TinyKnightOfEvil_Gains2_1(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			Minion knight = CardPlayTestHelper.Board(game.Player1, id);
			CardPlayTestHelper.Hand(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "EX1_308", game.Player2.Hero); // Soulfire discards the Wisp
			Assert.Equal(knight.Card.ATK + 2, knight.AttackDamage);
			Assert.Equal(knight.Card.Health + 1, knight.Health);
		}

		[Theory]
		[InlineData("AT_028")]
		[InlineData("WON_316")]
		public void ShadoPanRider_Combo4(string id)
		{
			Game game = GolemStatFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			var rider = (Minion)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(rider.Card.ATK + 4, rider.AttackDamage);
		}

		[Theory]
		[InlineData("AT_048", "CS2_186", "CS2_231", 26)]
		[InlineData("WON_320", "CS2_186", "CS2_231", 26)]
		[InlineData("AT_048", "CS2_231", "CS2_186", 18)]
		public void HealingWave_8Or16(string id, string mine, string theirs, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, mine);
			CardPlayTestHelper.Deck(game.Player2, theirs);
			game.Player1.Hero.Damage = 20;
			CardPlayTestHelper.PlayFromHand(game, id, game.Player1.Hero);
			Assert.Equal(health, game.Player1.Hero.Health);
		}

		[Theory]
		[InlineData("UNG_057", 2)]
		[InlineData("UNG_058", 1)]
		public void Razorpetal_Deals2(string id, int petals)
		{
			Game game = GolemStatFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(petals, CardPlayTestHelper.Count(game.Player1.HandZone, "UNG_057t1"));
			CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == "UNG_057t1"), game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("UNG_910", 4, 6)]
		[InlineData("UNG_955", 0, 3)]
		public void TargetAndAdjacent(string id, int middle, int sides)
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			Minion left = GolemStatFixture.Golem(game.Player2), mid = GolemStatFixture.Golem(game.Player2), right = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, id, mid);
			Assert.Equal(middle, mid.IsDead ? 0 : mid.Health);
			Assert.Equal(sides, left.Health);
			Assert.Equal(sides, right.Health);
		}

		[Theory]
		[InlineData("UNG_028", 8)]
		[InlineData("UNG_116", 4)]
		[InlineData("UNG_940", 6)]
		[InlineData("UNG_942", 8)]
		[InlineData("UNG_954", 5)]
		public void QuestTotals(string id, int total)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(total, game.Player1.SecretZone.Quest.QuestTotalProgress);
		}

		[Theory]
		[InlineData("NEW1_008", 7, 7, 27)]
		[InlineData("VAN_NEW1_008", 5, 5, 25)]
		public void AncientOfLore(string id, int atk, int health, int healed)
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			int deck = game.Player1.DeckZone.Count;
			var draw = (Minion)CardPlayTestHelper.PlayFromHand(game, id, chooseOne: 1);
			Assert.Equal(atk, draw.AttackDamage);
			Assert.Equal(health, draw.Health);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(deck - 2, game.Player1.DeckZone.Count);

			game = GolemStatFixture.NewGame(CardClass.DRUID);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, id, game.Player1.Hero, chooseOne: 2);
			Assert.Equal(healed, game.Player1.Hero.Health);
		}

		[Fact]
		public void StreetTrickster_SpellDamage2()
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "CFM_039");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", game.Player2.Hero);
			Assert.Equal(27, game.Player2.Hero.Health);
		}

		[Fact]
		public void Pyros_ReturnsCosting4()
		{
			Game game = GolemStatFixture.NewGame();
			Minion pyros = CardPlayTestHelper.Board(game.Player1, "UNG_027");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", pyros);
			IPlayable back = game.Player1.HandZone.Single();
			Assert.Equal("UNG_027t2", back.Card.Id);
			Assert.Equal(4, back.Cost);
		}

		[Theory]
		[InlineData("UNG_914", "UNG_914t1", 4, 5)]
		[InlineData("UNG_957", "UNG_957t1", 8, 12)]
		public void Hatchlings_ShuffleSnapshotTokens(string id, string token, int atk, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER);
			Minion hatchling = CardPlayTestHelper.Board(game.Player1, id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", hatchling);
			if (!hatchling.IsDead)
				CardPlayTestHelper.PlayFromHand(game, "CS2_029", hatchling);
			var shuffled = (Minion)game.Player1.DeckZone.Single(p => p.Card.Id == token);
			Assert.Equal(atk, shuffled.AttackDamage);
			Assert.Equal(health, shuffled.Health);
		}
	}
}
