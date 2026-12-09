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
	/// start/end of turn, summon, damage, draw and hero-attack triggers.
	/// The trigger owner is placed as fixture; the event is always produced by a public action.
	/// </summary>
	public sealed class FacelessLackeyTriggerTest
	{
		private static readonly string[] Lackeys =
			{ "DAL_613", "DAL_614", "DAL_615", "DAL_739", "DAL_741", "ULD_616", "DRG_052" };

		[Fact]
		public void DRG_023_Skybarge_Pings_Random_Enemy_After_Pirate_Summon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "DRG_023");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(30, game.Player2.Hero.Health);
			CardPlayTestHelper.PlayFromHand(game, "CS2_146");
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void DRG_025_Ancharrr_Draws_Pirate_After_Hero_Attack()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, "CS2_146", "CS2_120", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "DRG_025");
			Assert.Equal("DRG_025", game.Player1.Hero.Weapon?.Card.Id);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_146"));
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_120"));
		}

		[Fact]
		public void DRG_057_Hot_Air_Balloon_Gains_Health_On_Own_Turn_Start()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion balloon = CardPlayTestHelper.Board(game.Player1, "DRG_057");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, balloon.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, balloon.Health);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(4, balloon.Health);
			Assert.Equal(1, balloon.AttackDamage);
		}

		[Fact]
		public void DRG_078_Depth_Charge_Hits_All_Minions_On_Own_Turn_Start()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion charge = CardPlayTestHelper.Board(game.Player1, "DRG_078");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(7, ogre.Health);
			CardPlayTestHelper.EndTurn(game);
			Assert.DoesNotContain(croc, game.Player1.BoardZone);
			Assert.DoesNotContain(charge, game.Player1.BoardZone);
			Assert.Equal(2, ogre.Health);
		}

		[Fact]
		public void DRG_091_Shuma_Fills_Board_With_Tentacles_At_End_Of_Turn()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.PlayFromHand(game, "DRG_091");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(6, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_091t"));
			Minion tentacle = game.Player1.BoardZone.First(m => m.Card.Id == "DRG_091t");
			Assert.Equal(1, tentacle.AttackDamage);
			Assert.Equal(1, tentacle.Health);
		}

		[Fact]
		public void DRG_092_Transmogrifier_Turns_Own_Draws_Into_Legendary_Minions()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "DRG_092");
			CardPlayTestHelper.Deck(game.Player1, "CS2_120", "CS2_120", "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.MINION, p.Card.Type);
				Assert.Equal(Rarity.LEGENDARY, p.Card.Rarity);
			});

			Card opponentTop = game.Player2.DeckZone.TopCard.Card;
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(opponentTop, game.Player2.HandZone.Last().Card);
		}

		[Fact]
		public void DRG_209_Zzeraku_Summons_Drake_Only_When_Hero_Loses_Health()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "DRG_209");
			game.Player1.Hero.Armor = 10;
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero); // fully absorbed by armor
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_209t"));
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero); // 4 armor, 2 damage
			Minion drake = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "DRG_209t");
			Assert.Equal(6, drake.AttackDamage);
			Assert.Equal(6, drake.Health);
		}

		[Fact]
		public void GVG_016_Fel_Reaver_Mills_Three_When_Opponent_Plays_A_Card()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "GVG_016");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231"); // own play: nothing
			int deck = game.Player1.DeckZone.Count;
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(deck - 3, game.Player1.DeckZone.Count);
		}

		[Fact]
		public void GVG_025_One_Eyed_Cheat_Gains_Stealth_On_Pirate_Summon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			Minion cheat = CardPlayTestHelper.Board(game.Player1, "GVG_025");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.False(cheat.HasStealth);
			CardPlayTestHelper.PlayFromHand(game, "CS2_146");
			Assert.True(cheat.HasStealth);
		}

		[Fact]
		public void GVG_049_Gahzrilla_Doubles_Attack_Each_Time_It_Takes_Damage()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Minion gahz = CardPlayTestHelper.Board(game.Player1, "GVG_049");
			CardPlayTestHelper.PlayFromHand(game, "CS2_008", gahz);
			Assert.Equal(12, gahz.AttackDamage);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", gahz);
			Assert.Equal(24, gahz.AttackDamage);
			Assert.Equal(2, gahz.Health);
		}

		[Fact]
		public void GVG_111_Mimirons_Head_Forms_Voltron_From_Three_Mechs()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "GVG_111");
			CardPlayTestHelper.Board(game.Player1, "GVG_093");
			CardPlayTestHelper.Board(game.Player1, "GVG_093");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PassRound(game);

			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Contains(croc, game.Player1.BoardZone);
			Minion voltron = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "GVG_111t");
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Attack(game, voltron, game.Player2.Hero); // Charge + Mega-Windfury
			Assert.Equal(30 - 16, game.Player2.Hero.Health);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == voltron);
		}

		[Fact]
		public void GVG_111_Mimirons_Head_Needs_Three_Mechs()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion head = CardPlayTestHelper.Board(game.Player1, "GVG_111");
			CardPlayTestHelper.Board(game.Player1, "GVG_093");
			CardPlayTestHelper.PassRound(game);
			Assert.Contains(head, game.Player1.BoardZone);
			Assert.Equal(2, game.Player1.BoardZone.Count);
		}

		[Fact]
		public void LOE_009_Obsidian_Destroyer_Summons_Taunt_Scarab_At_End_Of_Turn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "LOE_009");
			CardPlayTestHelper.EndTurn(game);
			Minion scarab = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "LOE_009t");
			Assert.True(scarab.HasTaunt);
			Assert.Equal(1, scarab.AttackDamage);
			Assert.Equal(1, scarab.Health);
		}

		[Fact]
		public void LOE_053_Djinni_Copies_Spells_Cast_On_Other_Friendly_Minions()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion djinni = CardPlayTestHelper.Board(game.Player1, "LOE_053");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");

			CardPlayTestHelper.PlayFromHand(game, "CS2_087", croc); // Blessing of Might (1 mana, +3 Attack)
			Assert.Equal(5, croc.AttackDamage);
			Assert.Equal(7, djinni.AttackDamage);

			CardPlayTestHelper.PlayFromHand(game, "CS2_087", djinni);
			Assert.Equal(10, djinni.AttackDamage);
			Assert.Equal(5, croc.AttackDamage);

			CardPlayTestHelper.PlayFromHand(game, "CS2_087", enemy);
			Assert.Equal(10, djinni.AttackDamage);
		}

		[Fact]
		public void ULD_133_Crystal_Merchant_Draws_With_Unspent_Mana()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(game.Player1, "ULD_133");
			CardPlayTestHelper.EndTurn(game);
			Assert.Single(game.Player1.HandZone);
		}

		[Fact]
		public void ULD_133_Crystal_Merchant_Does_Not_Draw_With_All_Mana_Spent()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Board(game.Player1, "ULD_133");
			CardPlayTestHelper.PlayFromHand(game, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "CS2_119");
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void ULD_167_Diseased_Vulture_Summons_Three_Cost_Minion_On_Own_Turn_Only()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Board(game.Player1, "ULD_167");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero); // enemy turn
			Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal(3, game.Player1.BoardZone[1].Card.Cost);
		}

		[Fact]
		public void ULD_180_Sunstruck_Henchman_Sometimes_Falls_Asleep()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion henchman = CardPlayTestHelper.Board(game.Player1, "ULD_180");
			bool asleep = false, awake = false;
			for (int i = 0; i < 12; i++)
			{
				CardPlayTestHelper.PassRound(game);
				bool canAttack = game.CurrentPlayer.Options().Any(o =>
					o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == henchman);
				asleep |= !canAttack;
				awake |= canAttack;
			}
			Assert.True(asleep);
			Assert.True(awake);
		}

		[Fact]
		public void ULD_182_Spitting_Camel_Damages_Another_Friendly_Minion()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion camel = CardPlayTestHelper.Board(game.Player1, "ULD_182");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(2, croc.Health);
			Assert.Equal(4, camel.Health);
		}

		[Fact]
		public void ULD_198_Conjured_Mirage_Shuffles_Itself_Into_Deck()
		{
			Game game = CardPlayTestHelper.NewGame();
			// The random FillDecks deck may hold another Conjured Mirage (pool shift of ): explicit empty deck and hand.
			CardPlayTestHelper.ClearDeck(game.Player1);
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Board(game.Player1, "ULD_198");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "ULD_198"));
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "ULD_198"));
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, "ULD_198") + CardPlayTestHelper.Count(game.Player1.HandZone, "ULD_198"));
		}

		[Fact]
		public void ULD_217_Micro_Mummy_Buffs_Another_Friendly_Minion()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Minion mummy = CardPlayTestHelper.Board(game.Player1, "ULD_217");
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(3, croc.AttackDamage);
			Assert.Equal(1, mummy.AttackDamage);
		}

		[Fact]
		public void ULD_262_High_Priest_Amet_Sets_Health_Of_Friendly_Summons()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "ULD_262");
			var croc = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Equal(7, croc.Health);
			Assert.Equal(2, croc.AttackDamage);

			CardPlayTestHelper.EndTurn(game);
			var enemy = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Equal(3, enemy.Health);
		}

		[Fact]
		public void ULD_276_Evil_Totem_Adds_Lackey_At_End_Of_Turn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Board(game.Player1, "ULD_276");
			CardPlayTestHelper.EndTurn(game);
			IPlayable lackey = Assert.Single(game.Player1.HandZone);
			Assert.Contains(lackey.Card.Id, Lackeys);
		}

		[Fact]
		public void ULD_329_Dune_Sculptor_Adds_Mage_Minion_After_Spell()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "ULD_329");
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			IPlayable added = Assert.Single(game.Player1.HandZone);
			Assert.Equal(CardType.MINION, added.Card.Type);
			Assert.Equal(CardClass.MAGE, added.Card.Class);
		}

		[Fact]
		public void ULD_702_Mortuary_Machine_Gives_Reborn_To_Enemy_Plays()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "ULD_702");
			var own = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Equal(0, own[GameTag.REBORN]);
			CardPlayTestHelper.EndTurn(game);
			var enemy = (Minion)CardPlayTestHelper.PlayFromHand(game, "CS2_120");
			Assert.Equal(1, enemy[GameTag.REBORN]);
		}

		[Fact]
		public void ULD_703_Desert_Obelisk_Three_Copies_Each_Deal_Five()
		{
			Game game = CardPlayTestHelper.NewGame();
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.Board(game.Player1, "ULD_703");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(30 - 15, game.Player2.Hero.Health);
		}

		[Fact]
		public void ULD_703_Desert_Obelisk_Two_Copies_Do_Nothing()
		{
			Game game = CardPlayTestHelper.NewGame();
			CardPlayTestHelper.Board(game.Player1, "ULD_703");
			CardPlayTestHelper.Board(game.Player1, "ULD_703");
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void ULD_708_Livewire_Lance_Adds_Lackey_After_Hero_Attack()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.PlayFromHand(game, "ULD_708");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			IPlayable lackey = Assert.Single(game.Player1.HandZone);
			Assert.Contains(lackey.Card.Id, Lackeys);
		}

		[Fact]
		public void TRL_535_Snapjaw_Shellfighter_Takes_Damage_For_Adjacent_Minions()
		{
			Game game = CardPlayTestHelper.NewGame();
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion snapjaw = CardPlayTestHelper.Board(game.Player1, "TRL_535");
			CardPlayTestHelper.Board(game.Player1, "CS2_200");
			Minion wisp = CardPlayTestHelper.Board(game.Player1, "CS2_231");

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", croc);
			Assert.Equal(3, croc.Health);
			Assert.Equal(2, snapjaw.Health);

			CardPlayTestHelper.PlayFromHand(game, "CS2_008", wisp); // not adjacent
			Assert.DoesNotContain(wisp, game.Player1.BoardZone);
			Assert.Equal(2, snapjaw.Health);
		}
	}
}
