// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Dragons sidequests and Uldum quests with their reward hero powers.
	/// Long quests start through the public path, record at least one real step, may have the
	/// progress counter preset as fixture, and must complete on a real final step.
	/// </summary>
	public sealed class UldumQuestTest
	{
		private static Spell PlayQuest(Game game, string id)
		{
			var quest = (Spell)CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Contains(quest, game.CurrentPlayer.SecretZone.Concat(new[] { game.CurrentPlayer.SecretZone.Quest }));
			Assert.Equal(0, quest.QuestProgress);
			return quest;
		}

		private static void AssertCompleted(Game game, Spell quest)
		{
			Assert.DoesNotContain(quest, game.Player1.SecretZone);
			Assert.NotSame(quest, game.Player1.SecretZone.Quest);
			Assert.Contains(quest, game.Player1.GraveyardZone);
		}

		// ---------------------------------------------------------------- sidequests

		[Fact]
		public void DRG_008_Righteous_Cause_Five_Summons_Buff_Board()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game, "DRG_008");
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(4, quest.QuestProgress);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(1, m.AttackDamage));

			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			AssertCompleted(game, quest);
			Assert.Equal(5, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m => { Assert.Equal(2, m.AttackDamage); Assert.Equal(2, m.Health); });
		}

		[Fact]
		public void DRG_051_Strength_In_Numbers_Counts_Mana_Spent_On_Minions()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, "CS2_120");
			Spell quest = PlayQuest(game, "DRG_051");

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero); // spell: no progress
			Assert.Equal(0, quest.QuestProgress);

			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_200"); // 6 mana
			Assert.Equal(6, quest.QuestProgress);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_120"));

			game.Player1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "CS2_119"); // 4 mana -> 10
			AssertCompleted(game, quest);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_120"));
			Assert.Empty(game.Player1.DeckZone);
		}

		[Fact]
		public void DRG_251_Clear_The_Way_Three_Rush_Summons_Give_Gryphon()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Spell quest = PlayQuest(game, "DRG_251");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231"); // no Rush
			Assert.Equal(0, quest.QuestProgress);
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PlayFromHand(game, "LEG_CS3_037");

			AssertCompleted(game, quest);
			Minion gryphon = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "DRG_251t");
			Assert.Equal(4, gryphon.AttackDamage);
			Assert.Equal(4, gryphon.Health);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			CardPlayTestHelper.Attack(game, gryphon, enemy); // Rush: attacks a minion the turn it arrives
			Assert.DoesNotContain(enemy, game.Player2.BoardZone);
		}

		[Fact]
		public void DRG_255_Toxic_Reinforcements_Three_Hero_Powers_Give_Leper_Gnomes()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Spell quest = PlayQuest(game, "DRG_255");
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game);

			AssertCompleted(game, quest);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_255t2"));

			int enemyHealth = game.Player2.Hero.Health;
			Minion gnome = game.Player1.BoardZone.First(m => m.Card.Id == "DRG_255t2");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", gnome);
			Assert.Equal(enemyHealth - 2, game.Player2.Hero.Health); // Leper Gnome deathrattle
		}

		[Fact]
		public void DRG_258_Sanctuary_Completes_After_An_Undamaged_Enemy_Turn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game, "DRG_258");
			CardPlayTestHelper.PassRound(game);

			AssertCompleted(game, quest);
			Minion champion = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "DRG_258t");
			Assert.Equal(3, champion.AttackDamage);
			Assert.Equal(6, champion.Health);
			Assert.True(champion.HasTaunt);
		}

		[Fact]
		public void DRG_258_Sanctuary_Waits_When_Hero_Was_Damaged_On_Enemy_Turn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Spell quest = PlayQuest(game, "DRG_258");
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.Hero);
			CardPlayTestHelper.EndTurn(game);

			Assert.Contains(quest, game.Player1.SecretZone);
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_258t"));

			CardPlayTestHelper.PassRound(game); // the next enemy turn deals nothing
			AssertCompleted(game, quest);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "DRG_258t"));
		}

		[Fact]
		public void DRG_324_Elemental_Allies_Two_Turns_In_A_Row_Draws_Three_Spells()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_029", "CS2_029", "CS2_120", "CS2_120", "CS2_120");
			Spell quest = PlayQuest(game, "DRG_324");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_117");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_117");
			Assert.Equal(1, quest.QuestProgress); // once per turn

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "LOOT_117");
			AssertCompleted(game, quest);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
			Assert.All(game.Player1.DeckZone, p => Assert.Equal("CS2_120", p.Card.Id));
		}

		[Fact]
		public void DRG_324_Elemental_Allies_Resets_After_A_Turn_Without_Elemental()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Spell quest = PlayQuest(game, "DRG_324");
			CardPlayTestHelper.PlayFromHand(game, "LOOT_117");
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game); // own turn passed without an Elemental
			Assert.Equal(0, quest.QuestProgress);
			Assert.Contains(quest, game.Player1.SecretZone);
		}

		// ---------------------------------------------------------------- Uldum quests

		[Fact]
		public void ULD_131_Untapped_Potential_Rewards_Passive_Choose_Both()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Spell quest = PlayQuest(game, "ULD_131");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, quest.QuestProgress);
			CardPlayTestHelper.PassRound(game);

			AssertCompleted(game, quest);
			Assert.Equal("ULD_131p", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game)); // passive
			Assert.True(game.Player1.ChooseBoth);

			Minion ogre = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, "EX1_154", ogre); // Wrath: 3 damage + 1 damage and draw
			Assert.Equal(3, ogre.Health);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void ULD_131_Untapped_Potential_Ignores_Turns_Ending_With_No_Mana()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Spell quest = PlayQuest(game, "ULD_131");
			CardPlayTestHelper.PlayFromHand(game, "CS2_200");
			// Fiery War Axe costs 2 in 251952 and left 1 mana unspent; Harvest Golem costs 3.
			CardPlayTestHelper.PlayFromHand(game, "EX1_556"); // 1 + 6 + 3 = 10
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(0, quest.QuestProgress);
		}

		[Fact]
		public void ULD_140_Supreme_Archaeology_Rewards_Free_Draw_Hero_Power()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_200", "CS2_120", "CS2_120", "CS2_120", "CS2_120");
			Spell quest = PlayQuest(game, "ULD_140");
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");
			Assert.Equal(2, quest.QuestProgress);
			quest.QuestProgress = 18;
			CardPlayTestHelper.PlayFromHand(game, "CS2_023");

			AssertCompleted(game, quest);
			Assert.Equal("ULD_140p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game);
			IPlayable ogre = Assert.Single(game.Player1.HandZone, p => p.Card.Id == "CS2_200");
			Assert.Equal(0, ogre.Cost);
		}

		[Fact]
		public void ULD_155_Unseal_The_Vault_Rewards_Plus_Two_Attack_Hero_Power()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			Spell quest = PlayQuest(game, "ULD_155");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");
			Assert.Equal(1, quest.QuestProgress);
			quest.QuestProgress = 19;
			CardPlayTestHelper.PlayFromHand(game, "CS2_231");

			AssertCompleted(game, quest);
			Assert.Equal("ULD_155p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.All(game.Player1.BoardZone, m => Assert.Equal(3, m.AttackDamage));
		}

		[Fact]
		public void ULD_291_Corrupt_The_Waters_Rewards_Double_Battlecries_This_Turn()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			Spell quest = PlayQuest(game, "ULD_291");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231"); // no Battlecry
			Assert.Equal(0, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(game, "UNG_809");
			Assert.Equal(1, quest.QuestProgress);
			quest.QuestProgress = 5;
			CardPlayTestHelper.PlayFromHand(game, "UNG_809");

			AssertCompleted(game, quest);
			Assert.Equal("ULD_291p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game);
			int flames = CardPlayTestHelper.Count(game.Player1.HandZone, "UNG_809t1");
			CardPlayTestHelper.PlayFromHand(game, "UNG_809");
			Assert.Equal(flames + 2, CardPlayTestHelper.Count(game.Player1.HandZone, "UNG_809t1"));

			CardPlayTestHelper.PassRound(game);
			flames = CardPlayTestHelper.Count(game.Player1.HandZone, "UNG_809t1");
			CardPlayTestHelper.PlayFromHand(game, "UNG_809");
			Assert.Equal(flames + 1, CardPlayTestHelper.Count(game.Player1.HandZone, "UNG_809t1"));
		}

		[Fact]
		public void ULD_326_Bazaar_Burglary_Rewards_Immune_Attacking_Blade()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			Spell quest = PlayQuest(game, "ULD_326");
			CardPlayTestHelper.PassRound(game); // own-class draw does not count
			Assert.Equal(0, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(game, "AT_033");
			Assert.Equal(3, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(game, "AT_033");

			AssertCompleted(game, quest);
			Assert.Equal("ULD_326p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal("ULD_326t", game.Player1.Hero.Weapon?.Card.Id);
			Assert.Equal(3, game.Player1.Hero.AttackDamage);

			Minion croc = CardPlayTestHelper.Board(game.Player2, "CS2_120");
			int health = game.Player1.Hero.Health;
			CardPlayTestHelper.Attack(game, game.Player1.Hero, croc);
			Assert.Equal(health, game.Player1.Hero.Health);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
		}

		[Fact]
		public void ULD_431_Making_Mummies_Rewards_Two_Two_Copy_Hero_Power()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Spell quest = PlayQuest(game, "ULD_431");
			CardPlayTestHelper.PlayFromHand(game, "CS2_231"); // no Reborn
			Assert.Equal(0, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(game, "ULD_723");
			Assert.Equal(1, quest.QuestProgress);
			quest.QuestProgress = 4;
			CardPlayTestHelper.PlayFromHand(game, "ULD_723");

			AssertCompleted(game, quest);
			Assert.Equal("ULD_431p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game, croc);
			Minion copy = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "CS2_120" && m != croc);
			Assert.Equal(2, copy.AttackDamage);
			Assert.Equal(2, copy.Health);
		}

		[Fact]
		public void ULD_433_Raid_The_Sky_Temple_Rewards_Discounted_Mage_Spell()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Spell quest = PlayQuest(game, "ULD_433"); // the quest itself is not counted
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");
			Assert.Equal(1, quest.QuestProgress);
			quest.QuestProgress = 9;
			CardPlayTestHelper.PlayFromHand(game, "EX1_277");

			AssertCompleted(game, quest);
			Assert.Equal("ULD_433p", game.Player1.Hero.HeroPower.Card.Id);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
			IPlayable spell = game.Player1.HandZone.Last();
			Assert.Equal(CardType.SPELL, spell.Card.Type);
			Assert.Equal(CardClass.MAGE, spell.Card.Class);
			Assert.Equal(System.Math.Max(0, spell.Card.Cost - 2), spell.Cost);
		}

		[Fact]
		public void ULD_711_Hack_The_System_Rewards_Golem_Power_Refreshed_By_Hero_Attack()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			Spell quest = PlayQuest(game, "ULD_711");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(1, quest.QuestProgress);
			quest.QuestProgress = 4;
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			AssertCompleted(game, quest);
			Assert.Equal("ULD_711p3", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.UseHeroPower(game);
			Minion golem = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "ULD_711t");
			Assert.Equal(4, golem.AttackDamage);
			Assert.Equal(3, golem.Health);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Empty(CardPlayTestHelper.HeroPowerOptions(game));
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			CardPlayTestHelper.UseHeroPower(game); // refreshed by the hero attack
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "ULD_711t"));
		}

		[Fact]
		public void ULD_724_Activate_The_Obelisk_Counts_Restored_Health()
		{
			Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			Spell quest = PlayQuest(game, "ULD_724");
			CardPlayTestHelper.UseHeroPower(game, game.Player1.Hero); // Lesser Heal: 2
			Assert.Equal(2, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero); // restores the remaining 8
			Assert.Equal(10, quest.QuestProgress);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "CS2_007", game.Player1.Hero);

			AssertCompleted(game, quest);
			Assert.Equal("ULD_724p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.PassRound(game);
			Minion croc = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			croc.Damage = 2;
			CardPlayTestHelper.UseHeroPower(game, croc);
			Assert.Equal(5, croc.AttackDamage);
			Assert.Equal(6, croc.Health);
		}
	}
}
