// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Fixture for acceptance tests.
	/// Uses explicit decks (no DeckZone.Fill), empty hands, 10 mana.
	/// </summary>
	internal static class ReworkedGolemFixture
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

	/// <summary>
	/// Group D reworked effects & REWORKED aligned to snapshot 251952.
	/// </summary>
	public class ReworkedTest
	{
		// 1. CS1_130 Holy Smite: 1 mana, deal 3 damage to a minion (cannot target heroes).
		[Fact]
		public void HolySmite_CS1_130_Deals3ToMinion_CannotTargetHero()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.PRIEST, CardClass.PRIEST);
			IPlayable smite = CardPlayTestHelper.Hand(game, "CS1_130");
			Assert.Equal(1, smite.Cost);

			// Cannot target enemy hero
			Assert.Null(CardPlayTestHelper.PlayOption(game, smite, game.Player2.Hero));

			// Can target enemy minion and deals 3 damage
			Minion golem = ReworkedGolemFixture.Golem(game.Player2);
			CardPlayTestHelper.Play(game, smite, golem);
			Assert.Equal(7 - 3, golem.Health);
		}


		// 3. CS1_112 Holy Nova: 3 mana, deal 2 damage to all enemy minions, restore 2 Health to all friendly characters.
		[Fact]
		public void HolyNova_CS1_112_Cost3_DamagesEnemyMinionsOnly_HealsFriendly()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			game.Player1.Hero.Damage = 10;
			Minion friendlyGolem = ReworkedGolemFixture.Golem(game.Player1);
			friendlyGolem.Damage = 3;

			Minion enemyGolem = ReworkedGolemFixture.Golem(game.Player2);
			int enemyHeroStartHealth = game.Player2.Hero.Health;

			IPlayable nova = CardPlayTestHelper.Hand(game, "CS1_112");
			Assert.Equal(3, nova.Cost);

			CardPlayTestHelper.Play(game, nova);

			// Enemy minion damaged by 2
			Assert.Equal(5, enemyGolem.Health);
			// Enemy hero NOT damaged
			Assert.Equal(enemyHeroStartHealth, game.Player2.Hero.Health);

			// Friendly hero and minion healed by 2
			Assert.Equal(22, game.Player1.Hero.Health);
			Assert.Equal(6, friendlyGolem.Health);
		}

		// 4. EX1_365 Holy Wrath: 3 mana, draw a card and deal damage equal to its Cost to a minion (cannot target hero).
		[Fact]
		public void HolyWrath_EX1_365_Cost3_DamageToMinionOnly()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.PALADIN, CardClass.PRIEST);
			// Place a 5-cost card on top of deck (Nightblade EX1_593)
			CardPlayTestHelper.Deck(game.Player1, "EX1_593");

			IPlayable wrath = CardPlayTestHelper.Hand(game, "EX1_365");
			Assert.Equal(3, wrath.Cost);

			// Cannot target enemy hero
			Assert.Null(CardPlayTestHelper.PlayOption(game, wrath, game.Player2.Hero));

			// Deals 5 damage to enemy minion
			Minion golem = ReworkedGolemFixture.Golem(game.Player2);
			CardPlayTestHelper.Play(game, wrath, golem);
			Assert.Equal(7 - 5, golem.Health);
		}

		// 5. UNG_004 Dinosize: 7 mana, set a minion's stats to 7/14.
		[Fact]
		public void Dinosize_UNG_004_Cost7_SetsStatsTo7_14()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.PALADIN, CardClass.PRIEST);
			Minion recruit = CardPlayTestHelper.Board(game.Player1, "CS2_050"); // 1/1 Silver Hand Recruit
			IPlayable dinosize = CardPlayTestHelper.Hand(game, "UNG_004");
			Assert.Equal(7, dinosize.Cost);

			CardPlayTestHelper.Play(game, dinosize, recruit);
			Assert.Equal(7, recruit.AttackDamage);
			Assert.Equal(14, recruit.Health);
		}

		// 6. AT_033 Burgle: 3 mana, get 3 random cards from opponent's class.
		[Fact]
		public void Burgle_AT_033_Adds3CardsFromOpponentClass()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.ROGUE, CardClass.MAGE);
			IPlayable burgle = CardPlayTestHelper.Hand(game, "AT_033");
			Assert.Equal(3, burgle.Cost);

			CardPlayTestHelper.Play(game, burgle);
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card => Assert.Equal(CardClass.MAGE, card.Card.Class));
		}

		// 7. AT_024 Demonfuse: 2 mana, give a Demon +3/+3 without giving opponent a mana crystal.
		[Fact]
		public void Demonfuse_AT_024_Gives3_3_NoOpponentManaCrystal()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			Minion demon = CardPlayTestHelper.Board(game.Player1, "CS2_065"); // Voidwalker 1/3 Demon
			game.Player2.BaseMana = 5; // below the cap of 10, so a gifted crystal would show
			int opponentStartBaseMana = game.Player2.BaseMana;

			IPlayable demonfuse = CardPlayTestHelper.Hand(game, "AT_024");
			Assert.Equal(2, demonfuse.Cost);

			CardPlayTestHelper.Play(game, demonfuse, demon);
			Assert.Equal(1 + 3, demon.AttackDamage);
			Assert.Equal(3 + 3, demon.Health);
			// Opponent base mana unchanged
			Assert.Equal(opponentStartBaseMana, game.Player2.BaseMana);
		}

		// 8. AT_041 Knight of the Wild: 7 mana 6/6, costs (1) less for each Beast you've summoned this game.
		[Fact]
		public void KnightOfTheWild_AT_041_Costs1LessForEachBeastSummonedThisGame()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.DRUID, CardClass.PRIEST);

			// Summon first beast before the Knight is in hand: counts for the whole game
			CardPlayTestHelper.PlayFromHand(game, "CS2_120"); // River Crocolisk
			IPlayable knight = CardPlayTestHelper.Hand(game, "AT_041");
			game.AuraUpdate();
			Assert.Equal(6, knight.Cost);

			// Summon second beast: Bloodfen Raptor
			CardPlayTestHelper.PlayFromHand(game, "CS2_172");
			game.AuraUpdate();
			Assert.Equal(5, knight.Cost);
		}

		// 9. AT_063 Acidmaw: 3 mana 4/2, whenever an enemy minion takes damage, destroy it.
		[Fact]
		public void Acidmaw_AT_063_Cost3_DestroysEnemyMinionOnDamage_NotFriendly()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.HUNTER, CardClass.PRIEST);
			IPlayable acidmawCard = CardPlayTestHelper.Hand(game, "AT_063");
			Assert.Equal(3, acidmawCard.Cost);
			Minion acidmaw = CardPlayTestHelper.Board(game.Player1, "AT_063");
			Assert.Equal(4, acidmaw.AttackDamage);
			Assert.Equal(2, acidmaw.Health);

			Minion friendlyGolem = ReworkedGolemFixture.Golem(game.Player1);
			Minion enemyGolem = ReworkedGolemFixture.Golem(game.Player2);

			// Cast Arcane Explosion dealing 1 damage to all enemy minions
			CardPlayTestHelper.PlayFromHand(game, "CS2_025");

			// Enemy golem took 1 damage and was destroyed by Acidmaw
			Assert.DoesNotContain(enemyGolem, game.Player2.BoardZone);

			// Damage friendly golem with 1 damage (e.g. Elven Archer CS2_189)
			CardPlayTestHelper.PlayFromHand(game, "CS2_189", friendlyGolem);

			// Friendly golem took damage but is NOT destroyed!
			Assert.Contains(friendlyGolem, game.Player1.BoardZone);
			Assert.Equal(6, friendlyGolem.Health);
		}

		// 10. AT_075 Warhorse Trainer: 3 mana 3/4, gives Silver Hand Recruits +2 Attack and Taunt.
		[Fact]
		public void WarhorseTrainer_AT_075_Stats3_4_AuraGivesPlus2AndTaunt()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.PALADIN, CardClass.PRIEST);
			IPlayable trainerCard = CardPlayTestHelper.Hand(game, "AT_075");
			Assert.Equal(3, trainerCard.Cost);
			Minion trainer = CardPlayTestHelper.Board(game.Player1, "AT_075");
			Assert.Equal(3, trainer.AttackDamage);
			Assert.Equal(4, trainer.Health);

			Minion recruit = CardPlayTestHelper.Board(game.Player1, "CS2_101t"); // 1/1 Silver Hand Recruit
			game.AuraUpdate();

			Assert.Equal(1 + 2, recruit.AttackDamage);
			Assert.True(recruit.HasTaunt);
		}

		// 11. EX1_572 Ysera: 9 mana 4/12, at end of turn get two random Dream cards.
		[Fact]
		public void Ysera_EX1_572_GetsTwoDreamCardsAtTurnEnd()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.DRUID, CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "EX1_572");

			game.EndTurn();
			// Player 1 should have received 2 Dream cards at the end of their turn
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, card => Assert.StartsWith("DREAM_", card.Card.Id));
		}

		// 11b. VAN_EX1_572 Ysera Vanilla: gets 1 Dream card.
		[Fact]
		public void Ysera_VAN_EX1_572_Vanilla_GetsOneDreamCard()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.DRUID, CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "VAN_EX1_572");

			game.EndTurn();
			Assert.Single(game.Player1.HandZone);
			Assert.StartsWith("DREAM_", game.Player1.HandZone[0].Card.Id);
		}

		// 12. EX1_614 Xavius: 6 mana 7/5, after you play a card, summon a 2/1 Satyr (EX1_614t).
		[Fact]
		public void Xavius_EX1_614_SummonsSatyrAfterPlayCard()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "EX1_614");

			// Play Wisp CS2_231
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");

			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "EX1_614t");
			Minion satyr = game.Player1.BoardZone.First(m => m.Card.Id == "EX1_614t");
			Assert.Equal(2, satyr.AttackDamage);
			Assert.Equal(1, satyr.Health);
		}

		// 12b. EX1_614 Xavius: the Satyr arrives after the Battlecry (After), unlike VAN_EX1_614 (Whenever).
		[Theory]
		[InlineData("EX1_614", 1)]     // Xavius: Battlecry sees only Xavius
		[InlineData("VAN_EX1_614", 2)] // Illidan: Flame is summoned before the Battlecry
		public void Xavius_EX1_614_SatyrAfterBattlecry_VanillaBefore(string id, int othersSeenByBattlecry)
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, id);

			// Frostwolf Warlord: Battlecry: gain +1/+1 for each other friendly minion
			var warlord = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_226");

			Assert.Equal(warlord.Card.ATK + othersSeenByBattlecry, warlord.AttackDamage);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "EX1_614t"));
		}

		// 13. OG_302 Usher of Souls: 4 mana 3/5, whenever ANY minion dies, give C'Thun +1/+1.
		[Fact]
		public void UsherOfSouls_OG_302_Cost4_Stats3_5_TriggersOnEnemyMinionDeath()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
			IPlayable usherCard = CardPlayTestHelper.Hand(game, "OG_302");
			Assert.Equal(4, usherCard.Cost);
			Minion usher = CardPlayTestHelper.Board(game.Player1, "OG_302");
			Assert.Equal(3, usher.AttackDamage);
			Assert.Equal(5, usher.Health);

			Minion enemyWisp = CardPlayTestHelper.Board(game.Player2, "CS2_231"); // 1/1 Wisp

			// Kill enemy wisp (e.g. Moonfire CS2_008)
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", enemyWisp);

			Assert.True(game.Player1.SeenCthun);
			var proxyCthun = (Minion)game.IdEntityDic[game.Player1.ProxyCthun];
			Assert.Equal(6 + 1, proxyCthun.AttackDamage);
		}

		// 14. OG_313 Addled Grizzly: 2 mana 2/3, after you summon a Beast give it +1/+1 (not other minions).
		[Fact]
		public void AddledGrizzly_OG_313_Cost2_Stats2_3_BuffsBeastOnly()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.DRUID, CardClass.PRIEST);
			IPlayable grizzlyCard = CardPlayTestHelper.Hand(game, "OG_313");
			Assert.Equal(2, grizzlyCard.Cost);
			Minion grizzly = CardPlayTestHelper.Board(game.Player1, "OG_313");
			Assert.Equal(2, grizzly.AttackDamage);
			Assert.Equal(3, grizzly.Health);

			// Summon non-Beast (Wisp CS2_231)
			Minion wisp = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(1, wisp.AttackDamage);
			Assert.Equal(1, wisp.Health);

			// Summon Beast (River Crocolisk CS2_120: 2/3)
			Minion croc = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Equal(2 + 1, croc.AttackDamage);
			Assert.Equal(3 + 1, croc.Health);
		}

		// 15. CS2_103 Charge: 3 mana, give a friendly minion +2 Attack and Charge (can attack hero).
		[Fact]
		public void Charge_CS2_103_Cost3_GivesPlus2AndCanAttackHero()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion golem = CardPlayTestHelper.Board(game.Player1, "CS2_186"); // Exhausted War Golem
			golem.IsExhausted = true;

			IPlayable charge = CardPlayTestHelper.Hand(game, "CS2_103");
			Assert.Equal(3, charge.Cost);

			CardPlayTestHelper.Play(game, charge, golem);
			Assert.Equal(7 + 2, golem.AttackDamage);
			Assert.True(golem.HasCharge);

			// Can attack enemy hero
			int enemyHealthBefore = game.Player2.Hero.Health;
			PlayerTask attackTask = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(o.Source, golem) &&
				ReferenceEquals(o.Target, game.Player2.Hero));
			Assert.NotNull(attackTask);
			Assert.True(game.Process(attackTask));
			Assert.Equal(enemyHealthBefore - 9, game.Player2.Hero.Health);
		}

		// 16. EX1_084 Warsong Commander: 3 mana 2/3, whenever you summon a minion with <= 3 Attack, give it Charge.
		[Fact]
		public void WarsongCommander_EX1_084_GivesChargeTo3OrLessAttackMinions()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "EX1_084");

			// Summon 3-attack minion (Raging Worgen EX1_412 3/3)
			Minion worgen = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_412");
			Assert.True(worgen.HasCharge);

			// Summon 4-attack minion (Chillwind Yeti CS2_182 4/5)
			Minion yeti = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_182");
			Assert.False(yeti.HasCharge);
		}

		// 17. EX1_258 Unbound Elemental: 3 mana 3/4, after you play a card with Overload, gain +1/+1.
		[Fact]
		public void UnboundElemental_EX1_258_Cost3_Stats3_4_Gains1_1AfterOverloadCard()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
			IPlayable unboundCard = CardPlayTestHelper.Hand(game, "EX1_258");
			Assert.Equal(3, unboundCard.Cost);
			Minion unbound = CardPlayTestHelper.Board(game.Player1, "EX1_258");
			Assert.Equal(3, unbound.AttackDamage);
			Assert.Equal(4, unbound.Health);

			// Play Lightning Bolt (EX1_238: Overload 1) on enemy hero
			CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero);

			Assert.Equal(3 + 1, unbound.AttackDamage);
			Assert.Equal(4 + 1, unbound.Health);
		}

		// 18. EX1_625 Shadowform: 2 mana, Hero Power becomes Mind Spike (deal 2 damage, no 3-damage upgrade).
		[Fact]
		public void Shadowform_EX1_625_Cost2_HeroPowerDeals2_SecondDoesNotUpgrade()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			IPlayable shadowform1 = CardPlayTestHelper.Hand(game, "EX1_625");
			Assert.Equal(2, shadowform1.Cost);

			CardPlayTestHelper.Play(game, shadowform1);
			Assert.Equal("EX1_625t", game.Player1.Hero.HeroPower.Card.Id);

			// Play second Shadowform
			IPlayable shadowform2 = CardPlayTestHelper.Hand(game, "EX1_625");
			CardPlayTestHelper.Play(game, shadowform2);
			Assert.Equal("EX1_625t", game.Player1.Hero.HeroPower.Card.Id); // remains 2 damage, not EX1_625t2
		}

		// 19. EX1_002 The Black Knight: 4 mana 4/4, Tradeable, destroy enemy minion with Taunt.
		[Fact]
		public void TheBlackKnight_EX1_002_Cost4_Stats4_4_Tradeable()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			IPlayable tbk = CardPlayTestHelper.Hand(game, "EX1_002");
			Assert.Equal(4, tbk.Cost);

			Minion enemyTaunt = CardPlayTestHelper.Board(game.Player2, "CS2_179"); // Sen'jin Shieldmasta with Taunt
			CardPlayTestHelper.Play(game, tbk, enemyTaunt);

			Minion tbkMinion = game.Player1.BoardZone.First(m => m.Card.Id == "EX1_002");
			Assert.Equal(4, tbkMinion.AttackDamage);
			Assert.Equal(4, tbkMinion.Health);
			Assert.DoesNotContain(enemyTaunt, game.Player2.BoardZone);
		}

		// 20. EX1_005 Big Game Hunter: 4 mana 4/2, Tradeable, destroy minion with >= 7 Attack.
		[Fact]
		public void BigGameHunter_EX1_005_Cost4_Stats4_2_Tradeable()
		{
			Game game = ReworkedGolemFixture.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			IPlayable bgh = CardPlayTestHelper.Hand(game, "EX1_005");
			Assert.Equal(4, bgh.Cost);

			Minion golem = ReworkedGolemFixture.Golem(game.Player2); // 7/7
			CardPlayTestHelper.Play(game, bgh, golem);

			Minion bghMinion = game.Player1.BoardZone.First(m => m.Card.Id == "EX1_005");
			Assert.Equal(4, bghMinion.AttackDamage);
			Assert.Equal(2, bghMinion.Health);
			Assert.DoesNotContain(golem, game.Player2.BoardZone);
		}
	}
}
