// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// cost modifiers, auras and static rules, including the shared primitives
	/// they need (Steady Shot targeting, per-hit damage cap, hero-power draws, weapon hero powers).
	/// </summary>
	public sealed class StaticTest
	{
		private static List<ICharacter> HeroPowerTargets(Game game) =>
			CardPlayTestHelper.HeroPowerOptions(game).Select(o => o.Target).ToList();

		[Fact]
		public void DRG_007_Stormhammer_Keeps_Durability_While_You_Control_A_Dragon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "NEW1_023");
			CardPlayTestHelper.PlayFromHand(game, "DRG_007");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(2, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void DRG_007_Stormhammer_Loses_Durability_Without_A_Dragon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "DRG_007");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void DRG_033_Candle_Breath_Costs_Three_Less_While_Holding_A_Dragon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			IPlayable breath = CardPlayTestHelper.Hand(game, "DRG_033");
			Assert.Equal(6, breath.Cost);
			CardPlayTestHelper.Hand(game, "NEW1_023");
			game.AuraUpdate(); // direct setup bypasses Process, which refreshes cost auras
			Assert.Equal(3, breath.Cost);

			CardPlayTestHelper.Play(game, breath);
			Assert.Equal(3, game.Player1.UsedMana);
			Assert.Equal(1 + 3, game.Player1.HandZone.Count);
		}

		[Fact]
		public void DRG_109_Mana_Giant_Counts_Played_Cards_That_Did_Not_Start_In_Deck()
		{
			var deck = Enumerable.Repeat(Cards.FromId("CS2_231"), 4).ToList();
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST, deck, clearHand: false);
			IPlayable giant = CardPlayTestHelper.Hand(game, "DRG_109");
			Assert.Equal(8, giant.Cost);

			CardPlayTestHelper.Play(game, game.Player1.HandZone.First(p => p.Card.Id == "CS2_231")); // started in deck
			Assert.Equal(8, giant.Cost);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231"); // generated
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(6, giant.Cost);
		}

		[Fact]
		public void DRG_253_Dwarven_Sharpshooter_Lets_Steady_Shot_Target_Minions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Minion own = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Assert.Equal(new ICharacter[] { null }, HeroPowerTargets(game));

			CardPlayTestHelper.Board(game.Player1, "DRG_253");
			game.AuraUpdate(); // direct setup bypasses Process, which applies controller auras
			List<ICharacter> targets = HeroPowerTargets(game);
			Assert.Contains(enemy, targets);
			Assert.Contains(own, targets);
			Assert.Contains(game.Player2.Hero, targets);
			Assert.DoesNotContain(game.Player1.Hero, targets);

			CardPlayTestHelper.UseHeroPower(game, enemy);
			Assert.Equal(1, enemy.Health);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void GVG_087_Steamwheedle_Sniper_Upgraded_Steady_Shot_Targets_Minions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.Board(game.Player1, "GVG_087");
			CardPlayTestHelper.PlayFromHand(game, "AT_132"); // Justicar: Ballista Shot
			Assert.Equal("AT_132_HUNTER", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Contains(enemy, HeroPowerTargets(game));
			CardPlayTestHelper.UseHeroPower(game, enemy);
			Assert.Equal(4, enemy.Health);
		}

		[Fact]
		public void Steady_Shot_Without_Enabler_Still_Hits_Enemy_Hero()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void DRG_314_Aeroponics_Costs_Two_Less_Per_Treant()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			IPlayable aeroponics = CardPlayTestHelper.Hand(game, "DRG_314");
			CardPlayTestHelper.Board(game.Player1, "EX1_158t");
			CardPlayTestHelper.Board(game.Player1, "EX1_158t");
			CardPlayTestHelper.Board(game.Player2, "EX1_158t"); // enemy Treant does not count
			Assert.Equal(1, aeroponics.Cost);
			CardPlayTestHelper.Play(game, aeroponics);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1, game.Player1.UsedMana);
		}

		[Fact]
		public void GVG_017_Call_Pet_Discounts_Drawn_Beast()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(game.Player1, "CS2_200", "EX1_534");
			CardPlayTestHelper.PlayFromHand(game, "GVG_017");
			IPlayable highmane = Assert.Single(game.Player1.HandZone);
			Assert.Equal("EX1_534", highmane.Card.Id);
			Assert.Equal(2, highmane.Cost);

			CardPlayTestHelper.PlayFromHand(game, "GVG_017");
			IPlayable ogre = game.Player1.HandZone.Single(p => p.Card.Id == "CS2_200");
			Assert.Equal(6, ogre.Cost);
		}

		[Fact]
		public void GVG_088_Ogre_Ninja_Has_Stealth_And_Can_Attack_Wrong_Enemy()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			var ninja = (Minion)CardPlayTestHelper.PlayFromHand(game, "GVG_088");
			Assert.True(ninja.HasStealth);
			ninja.IsExhausted = false;
			Minion declared = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion other = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			game.SetRandomSeed(0); // same roll as ForgetfulFoundationTest success case
			CardPlayTestHelper.Attack(game, ninja, declared);
			Assert.Equal(0, declared.Damage);
			Assert.True(other.Damage > 0 || game.Player2.Hero.Damage > 0);
		}

		[Fact]
		public void GVG_065_Ogre_Brute_Is_Already_Playable_Forgetful()
		{
			Game game = CardPlayTestHelper.NewGame();
			IPlayable brute = CardPlayTestHelper.Hand(game, "GVG_065");
			Assert.True(brute.Card.Implemented);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, brute));
		}

		[Fact]
		public void LOE_119_Animated_Armor_Caps_Each_Hit_To_One_Before_Armor()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "LOE_119");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(29, game.Player1.Hero.Health);

			game.Player1.Hero.Armor = 5;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(4, game.Player1.Hero.Armor);
			Assert.Equal(29, game.Player1.Hero.Health);

			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero); // enemy hero is not protected
			Assert.Equal(24, game.Player2.Hero.Health);
		}

		[Fact]
		public void AT_027_Wilfred_Fizzlebang_Hero_Power_Draws_Cost_Zero()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "AT_027");
			CardPlayTestHelper.Deck(game.Player1, "CS2_200", "CS2_200", "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023"); // ordinary draws keep their cost
			Assert.All(game.Player1.HandZone, p => Assert.Equal(6, p.Cost));

			CardPlayTestHelper.UseHeroPower(game); // Life Tap
			Assert.Equal(3, game.Player1.HandZone.Count);
			Assert.Equal(0, game.Player1.HandZone.Last().Cost);
			Assert.Equal(6, game.Player1.HandZone[0].Cost);
		}

		[Fact]
		public void AT_034_Poisoned_Blade_Gains_Attack_Instead_Of_Being_Replaced()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "AT_034");
			Weapon blade = game.Player1.Hero.Weapon;
			Assert.Equal("AT_034", blade.Card.Id);

			CardPlayTestHelper.UseHeroPower(game); // Dagger Mastery
			Assert.Same(blade, game.Player1.Hero.Weapon);
			Assert.Equal(blade.Card.ATK + 1, blade.AttackDamage);

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Same(blade, game.Player1.Hero.Weapon);
			Assert.Equal(blade.Card.ATK + 2, blade.AttackDamage);
		}

		[Fact]
		public void AT_034_Poisoned_Blade_Gains_Attack_From_Any_Hero_Power()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "AT_034");
			Weapon blade = game.Player1.Hero.Weapon;
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero); // Fireblast
			Assert.Equal(blade.Card.ATK + 1, blade.AttackDamage);
		}

		[Fact]
		public void AT_067_Magnataur_Alpha_Also_Damages_Adjacent_Minions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			Minion alpha = CardPlayTestHelper.Board(game.Player1, "AT_067");
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			Minion far = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.Attack(game, alpha, ogre);

			Assert.Equal(2, ogre.Health);
			Assert.DoesNotContain(left, game.Player2.BoardZone);
			Assert.DoesNotContain(right, game.Player2.BoardZone);
			Assert.Equal(3, far.Health);
		}

		[Fact]
		public void ULD_169_Mogu_Fleshshaper_Costs_Less_Per_Minion_On_Battlefield()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			IPlayable mogu = CardPlayTestHelper.Hand(game, "ULD_169");
			Assert.Equal(9, mogu.Cost);
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.Board(game.Player2, "CS2_120");
			game.AuraUpdate(); // direct setup bypasses Process, which refreshes cost auras
			Assert.Equal(6, mogu.Cost);
		}

		[Fact]
		public void ULD_214_Generous_Mummy_Discounts_Only_Opponent_Cards()
		{
			Game game = CardPlayTestHelper.NewGame();
			IPlayable own = CardPlayTestHelper.Hand(game, "CS2_200");
			IPlayable enemy = CardPlayTestHelper.Hand(game, "CS2_200", game.Player2);
			CardPlayTestHelper.PlayFromHand(game, "ULD_214");
			Assert.Equal(6, own.Cost);
			Assert.Equal(5, enemy.Cost);
		}

		[Fact]
		public void DAL_742_Whirlwind_Tempest_Gives_Windfury_Minions_Mega_Windfury()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "DAL_742");
			Minion hawk = CardPlayTestHelper.Board(game.Player1, "CS2_169");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Attack(game, hawk, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == hawk);

			CardPlayTestHelper.Attack(game, croc, game.Player2.Hero);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == croc);
		}

		[Fact]
		public void Invoke_Warrior_Attack_Bonus_Expires_And_Does_Not_Stack_With_Weapon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PutGalakrondInDeck(game.Player1, "DRG_650");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106"); // 3/2 axe
			CardPlayTestHelper.PlayFromHand(game, "DRG_050"); // Devoted Maniac: Invoke
			Assert.Equal(6, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, game.Player1.Hero.AttackDamage);
		}
	}
}
