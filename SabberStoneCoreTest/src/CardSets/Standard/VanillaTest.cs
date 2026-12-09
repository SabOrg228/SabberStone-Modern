// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// B: Vanilla (VAN_) cards with their pre-rebalance behavior, and exact Core/WON reprints.
	/// VAN_CS2_009/097, VAN_EX1_134/609, VAN_CS2_042 and VAN_NEW1_008 are covered in NumericDriftTest.
	/// </summary>
	public class VanillaTest
	{
		[Theory]
		[InlineData("VAN_CS2_009", 2, -1, -1)] // Mark of the Wild
		[InlineData("VAN_CS2_038", 2, -1, -1)] // Ancestral Spirit
		[InlineData("VAN_CS2_088", 7, 5, 6)] // Guardian of Kings
		[InlineData("VAN_CS2_097", 4, 4, 2)] // Truesilver Champion
		[InlineData("VAN_CS2_221", 5, 4, 6)] // Spiteful Smith
		[InlineData("VAN_CS2_233", 2, -1, -1)] // Blade Flurry
		[InlineData("VAN_DS1_184", 1, -1, -1)] // Tracking
		[InlineData("VAN_EX1_002", 6, 4, 5)] // The Black Knight
		[InlineData("VAN_EX1_005", 3, 4, 2)] // Big Game Hunter
		[InlineData("VAN_EX1_009", 1, 1, 1)] // Angry Chicken
		[InlineData("VAN_EX1_045", 2, 4, 5)] // Ancient Watcher
		[InlineData("VAN_EX1_085", 3, 3, 3)] // Mind Control Tech
		[InlineData("VAN_EX1_103", 3, 2, 3)] // Coldlight Seer
		[InlineData("VAN_EX1_134", 3, 3, 3)] // SI:7 Agent
		[InlineData("VAN_EX1_145", 0, -1, -1)] // Preparation
		[InlineData("VAN_EX1_165", 5, 4, 4)] // Druid of the Claw
		[InlineData("VAN_EX1_169", 0, -1, -1)] // Innervate
		[InlineData("VAN_EX1_170", 3, 2, 3)] // Emperor Cobra
		[InlineData("VAN_EX1_258", 3, 2, 4)] // Unbound Elemental
		[InlineData("VAN_EX1_277", 1, -1, -1)] // Arcane Missiles
		[InlineData("VAN_EX1_289", 3, -1, -1)] // Ice Barrier
		[InlineData("VAN_EX1_294", 3, -1, -1)] // Mirror Entity
		[InlineData("VAN_EX1_312", 8, -1, -1)] // Twisting Nether
		[InlineData("VAN_EX1_323", 9, 3, 15)] // Lord Jaraxxus
		[InlineData("VAN_EX1_365", 5, -1, -1)] // Holy Wrath
		[InlineData("VAN_EX1_384", 6, -1, -1)] // Avenging Wrath
		[InlineData("VAN_EX1_390", 3, 2, 3)] // Tauren Warrior
		[InlineData("VAN_EX1_393", 2, 2, 3)] // Amani Berserker
		[InlineData("VAN_EX1_412", 3, 3, 3)] // Raging Worgen
		[InlineData("VAN_EX1_414", 8, 4, 9)] // Grommash Hellscream
		[InlineData("VAN_EX1_509", 1, 1, 2)] // Murloc Tidecaller
		[InlineData("VAN_EX1_522", 2, 1, 1)] // Patient Assassin
		[InlineData("VAN_EX1_536", 3, 3, 2)] // Eaglehorn Bow
		[InlineData("VAN_EX1_549", 1, -1, -1)] // Bestial Wrath
		[InlineData("VAN_EX1_571", 6, -1, -1)] // Force of Nature
		[InlineData("VAN_EX1_572", 9, 4, 12)] // Ysera
		[InlineData("VAN_EX1_609", 2, -1, -1)] // Snipe
		[InlineData("VAN_EX1_613", 3, 2, 2)] // Edwin VanCleef
		[InlineData("VAN_EX1_614", 6, 7, 5)] // Illidan Stormrage
		[InlineData("VAN_EX1_620", 20, 8, 8)] // Molten Giant
		[InlineData("VAN_EX1_625", 3, -1, -1)] // Shadowform
		[InlineData("VAN_NEW1_003", 0, -1, -1)] // Sacrificial Pact
		[InlineData("VAN_NEW1_008", 7, 5, 5)] // Ancient of Lore
		[InlineData("VAN_NEW1_014", 4, 4, 4)] // Master of Disguise
		[InlineData("CORE_AT_037", 1, -1, -1)] // Living Roots
		[InlineData("CORE_OG_047", 3, -1, -1)] // Feral Rage
		[InlineData("Core_LOE_115", 1, -1, -1)] // Raven Idol
		[InlineData("WON_302", 4, 3, 4)] // Mire Keeper
		public void Registered_WithSnapshotStats(string id, int cost, int atk, int health)
		{
			Card card = Cards.FromId(id);
			Assert.NotNull(card);
			Assert.True(card.Implemented, id);
			Assert.True(card.Collectible, id);
			Assert.Equal(cost, card.Cost);
			if (atk < 0)
				return;
			Assert.Equal(atk, card.ATK);
			Assert.Equal(health, card.Type == CardType.WEAPON ? card[GameTag.DURABILITY] : card.Health);
		}

		[Fact]
		public void AncestralSpirit_Resummons()
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_038", wisp);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", wisp);
			Assert.True(wisp.IsDead);
			Assert.Equal("CS2_231", game.Player1.BoardZone.Single().Card.Id);
		}

		[Fact]
		public void GuardianOfKings_NoTaunt()
		{
			Game game = GolemStatFixture.NewGame(CardClass.PALADIN);
			game.Player1.Hero.Damage = 10;
			var guardian = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_088");
			Assert.Equal(26, game.Player1.Hero.Health);
			Assert.False(guardian.HasTaunt);
		}

		[Fact]
		public void SpitefulSmith_EnrageWeapon()
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106"); // Fiery War Axe 3/2
			Minion smith = CardPlayTestHelper.Board(game.Player1, "VAN_CS2_221");
			Assert.Equal(3, game.Player1.Hero.Weapon.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", smith);
			Assert.Equal(5, game.Player1.Hero.Weapon.AttackDamage);
		}

		[Fact]
		public void BladeFlurry_HitsEnemyHeroToo()
		{
			Game game = GolemStatFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			Minion golem = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "VAN_CS2_233");
			Assert.Equal(4, golem.Health);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Null(game.Player1.Hero.Weapon);
		}

		[Fact]
		public void Tracking_DrawsOneOfTop3_DiscardsRest()
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER);
			int deck = game.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "VAN_DS1_184");
			Assert.Equal(3, CardPlayTestHelper.ChoiceCards(game).Length);
			CardPlayTestHelper.Pick(game);
			Assert.Single(game.Player1.HandZone);
			Assert.Equal(deck - 3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void BlackKnight_DestroysTaunt_NotTradeable()
		{
			Game game = GolemStatFixture.NewGame();
			Minion senjin = CardPlayTestHelper.Board(game.Player2, "CS2_179");
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_002", senjin);
			Assert.True(senjin.IsDead);
			Assert.Equal(0, Cards.FromId("VAN_EX1_002")[GameTag.TRADEABLE]);
		}

		[Fact]
		public void BigGameHunter_Costs3()
		{
			Game game = GolemStatFixture.NewGame();
			Minion matriarch = CardPlayTestHelper.Board(game.Player2, "UNG_957t1");
			IPlayable bgh = CardPlayTestHelper.Hand(game, "VAN_EX1_005");
			Assert.Equal(3, bgh.Cost);
			CardPlayTestHelper.Play(game, bgh, matriarch);
			Assert.True(matriarch.IsDead);
		}

		[Fact]
		public void AngryChicken_Enrage5()
		{
			Game game = GolemStatFixture.NewGame(CardClass.PALADIN);
			Minion chicken = CardPlayTestHelper.Board(game.Player1, "VAN_EX1_009");
			CardPlayTestHelper.PlayFromHand(game, "CS2_092", chicken); // Blessing of Kings +4/+4
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", chicken);
			Assert.Equal(10, chicken.AttackDamage);
		}

		[Fact]
		public void AncientWatcher_CantAttack()
		{
			Game game = GolemStatFixture.NewGame();
			Minion watcher = CardPlayTestHelper.Board(game.Player1, "VAN_EX1_045");
			Assert.DoesNotContain(game.Player1.Options(), o => ReferenceEquals(o.Source, watcher));
		}

		[Fact]
		public void MindControlTech_StealsWithFour()
		{
			Game game = GolemStatFixture.NewGame();
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Board(game.Player2, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_085");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player2.BoardZone.Count);
		}

		[Fact]
		public void ColdlightSeer_AllOtherMurlocs()
		{
			Game game = GolemStatFixture.NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_168"), theirs = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_103");
			Assert.Equal(mine.Card.Health + 2, mine.Health);
			Assert.Equal(theirs.Card.Health + 2, theirs.Health);
		}

		[Fact]
		public void Preparation_Minus3()
		{
			Game game = GolemStatFixture.NewGame(CardClass.ROGUE);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_145");
			Assert.Equal(1, fireball.Cost);
		}

		[Theory]
		[InlineData(1, "VAN_EX1_165t1", 4, 4)]
		[InlineData(2, "VAN_EX1_165t2", 4, 6)]
		public void DruidOfTheClaw_Forms(int choice, string form, int atk, int health)
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_165", chooseOne: choice);
			Minion druid = game.Player1.BoardZone.Single();
			Assert.Equal(form, druid.Card.Id);
			Assert.Equal(atk, druid.AttackDamage);
			Assert.Equal(health, druid.Health);
			Assert.Equal(choice == 1, druid.HasCharge);
			Assert.Equal(choice == 2, druid.HasTaunt);
		}

		[Fact]
		public void Innervate_Gives2()
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 5;
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_169");
			Assert.Equal(7, game.Player1.RemainingMana);
		}

		[Theory]
		[InlineData("VAN_EX1_170")]
		[InlineData("VAN_EX1_522")]
		public void DestroyAnyMinionDamaged(string id)
		{
			Game game = GolemStatFixture.NewGame();
			Minion snake = CardPlayTestHelper.Board(game.Player1, id);
			Minion golem = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.Attack(game, snake, golem);
			Assert.True(golem.IsDead);
		}

		[Fact]
		public void UnboundElemental_OverloadCard()
		{
			Game game = GolemStatFixture.NewGame(CardClass.SHAMAN);
			Minion elemental = CardPlayTestHelper.Board(game.Player1, "VAN_EX1_258");
			CardPlayTestHelper.PlayFromHand(game, "EX1_238", game.Player2.Hero); // Lightning Bolt
			Assert.Equal(3, elemental.AttackDamage);
			Assert.Equal(5, elemental.Health);
		}

		[Theory]
		[InlineData("VAN_EX1_277", 27)]
		[InlineData("VAN_EX1_384", 22)]
		public void RandomSplitToEnemies(string id, int health)
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(health, game.Player2.Hero.Health);
		}

		[Fact]
		public void IceBarrier_ArmorWhenAttacked()
		{
			Game game = GolemStatFixture.NewGame();
			Minion golem = GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_289");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, golem, game.Player1.Hero);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Equal(1, game.Player1.Hero.Armor);
		}

		[Fact]
		public void MirrorEntity_CopiesBeforeBattlecry()
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_294");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Hand(game, "CS2_231", game.Player2);
			CardPlayTestHelper.Hand(game, "CS2_231", game.Player2);
			var drake = (Minion)CardPlayTestHelper.PlayFromHand(game, "EX1_043"); // Twilight Drake: +1 Health per card in hand
			Minion copy = game.Player1.BoardZone.Single();
			Assert.Equal("EX1_043", copy.Card.Id);
			Assert.True(drake.Health > copy.Health);
			Assert.Equal(copy.Card.Health, copy.Health);
		}

		[Fact]
		public void TwistingNether_DestroysAllMinions()
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "CS2_231");
			GolemStatFixture.Golem(game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_312");
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
		}

		[Fact]
		public void LordJaraxxus_ReplacesHero()
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_323");
			Assert.Equal("EX1_323h", game.Player1.Hero.Card.Id);
			Assert.Equal(15, game.Player1.Hero.Health);
		}

		[Fact]
		public void HolyWrath_DamageEqualsDrawnCost()
		{
			Game game = GolemStatFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_186");
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_365", game.Player2.Hero);
			Assert.Equal(23, game.Player2.Hero.Health);
		}

		[Theory]
		[InlineData("VAN_EX1_390", 3)]
		[InlineData("VAN_EX1_393", 3)]
		[InlineData("VAN_EX1_412", 1)]
		[InlineData("VAN_EX1_414", 6)]
		public void Enrage(string id, int bonus)
		{
			Game game = GolemStatFixture.NewGame();
			Minion m = CardPlayTestHelper.Board(game.Player1, id);
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", m);
			Assert.Equal(m.Card.ATK + bonus, m.AttackDamage);
			if (id == "VAN_EX1_412")
				Assert.True(m.HasWindfury);
		}

		[Fact]
		public void MurlocTidecaller_AnyMurloc()
		{
			Game game = GolemStatFixture.NewGame();
			Minion tidecaller = CardPlayTestHelper.Board(game.Player1, "VAN_EX1_509");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_168");
			Assert.Equal(2, tidecaller.AttackDamage);
		}

		[Fact]
		public void EaglehornBow_AnySecret()
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER, CardClass.HUNTER);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "EX1_609"); // opponent's Snipe
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_536");
			CardPlayTestHelper.PlayFromHand(game, "CS2_186");
			Assert.Equal(3, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void BestialWrath_AnyBeast()
		{
			Game game = GolemStatFixture.NewGame(CardClass.HUNTER);
			Minion croc = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_549", croc);
			Assert.Equal(croc.Card.ATK + 2, croc.AttackDamage);
			Assert.True(croc.IsImmune);
		}

		[Fact]
		public void ForceOfNature_ChargingTreantsDie()
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_571");
			Assert.Equal(3, game.Player1.BoardZone.Count);
			Minion treant = game.Player1.BoardZone[0];
			Assert.Equal("VAN_EX1_tk9b", treant.Card.Id);
			CardPlayTestHelper.Attack(game, treant, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
		}

		[Fact]
		public void Ysera_DreamCardAtEndOfTurn()
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "VAN_EX1_572");
			CardPlayTestHelper.EndTurn(game);
			Assert.Contains(game.Player1.HandZone, p => p.Card.Id.StartsWith("DREAM_") || p.Card.Id.StartsWith("VAN_DREAM_"));
		}

		[Fact]
		public void Edwin_TwoPerCardPlayed()
		{
			Game game = GolemStatFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			var edwin = (Minion)CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_613");
			Assert.Equal(6, edwin.AttackDamage);
			Assert.Equal(6, edwin.Health);
		}

		[Fact]
		public void Illidan_FlameOnCardPlayed()
		{
			Game game = GolemStatFixture.NewGame();
			CardPlayTestHelper.Board(game.Player1, "VAN_EX1_614");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "EX1_614t");
		}

		[Fact]
		public void MoltenGiant_DamageTaken()
		{
			Game game = GolemStatFixture.NewGame();
			game.Player1.Hero.Damage = 15;
			Assert.Equal(5, CardPlayTestHelper.Hand(game, "VAN_EX1_620").Cost);
		}

		[Fact]
		public void Shadowform_MindSpike()
		{
			Game game = GolemStatFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "VAN_EX1_625");
			Assert.Equal("EX1_625t", game.Player1.Hero.HeroPower.Card.Id);
		}

		[Fact]
		public void SacrificialPact_AnyDemon()
		{
			Game game = GolemStatFixture.NewGame(CardClass.WARLOCK);
			game.Player1.Hero.Damage = 10;
			Minion voidwalker = CardPlayTestHelper.Board(game.Player2, "CS2_065");
			CardPlayTestHelper.PlayFromHand(game, "VAN_NEW1_003", voidwalker);
			Assert.True(voidwalker.IsDead);
			Assert.Equal(25, game.Player1.Hero.Health);
		}

		[Fact]
		public void MasterOfDisguise_PermanentStealth()
		{
			Game game = GolemStatFixture.NewGame(CardClass.ROGUE);
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			CardPlayTestHelper.PlayFromHand(game, "VAN_NEW1_014", wisp);
			Assert.True(wisp.HasStealth);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PassRound(game);
			Assert.True(wisp.HasStealth);
		}

		[Fact]
		public void LivingRoots_Core()
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CORE_AT_037", game.Player2.Hero, chooseOne: 1);
			Assert.Equal(28, game.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, "CORE_AT_037", chooseOne: 2);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "AT_037t"));
		}

		[Fact]
		public void FeralRage_Core()
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "CORE_OG_047", chooseOne: 1);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "CORE_OG_047", chooseOne: 2);
			Assert.Equal(8, game.Player1.Hero.Armor);
		}

		[Theory]
		[InlineData(1, CardType.MINION)]
		[InlineData(2, CardType.SPELL)]
		public void RavenIdol_Core(int choice, CardType type)
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "Core_LOE_115", chooseOne: choice);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), c => Assert.Equal(type, c.Type));
		}

		[Fact]
		public void MireKeeper_Won()
		{
			Game game = GolemStatFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 9;
			CardPlayTestHelper.PlayFromHand(game, "WON_302", chooseOne: 1);
			Assert.Contains(game.Player1.BoardZone, m => m.Card.Id == "OG_202c");
			CardPlayTestHelper.PlayFromHand(game, "WON_302", chooseOne: 2);
			Assert.Equal(10, game.Player1.BaseMana);
		}
	}
}
