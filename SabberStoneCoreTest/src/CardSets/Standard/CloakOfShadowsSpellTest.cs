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
	/// Draw, generate, summon and buff spells.
	/// </summary>
	public class CloakOfShadowsSpellTest
	{
		// ---------------- DMF_512 Cloak of Shadows ----------------

		[Fact]
		public void CloakOfShadows_HeroStealthUntilYourNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "DMF_512");
			Assert.True(game.Player1.Hero.HasStealth);
			CardPlayTestHelper.EndTurn(game);
			Assert.True(game.Player1.Hero.HasStealth);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(game.Player1.Hero.HasStealth);
		}

		// ---------------- TLC_222 Flight of the Firehawk ----------------

		[Fact]
		public void FlightOfTheFirehawk_DrawsTwoMinionsOfDifferentTypes_WithPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor, BoardAndWeaponFixture.Raider, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TLC_222");
			Minion[] drawn = game.Player1.HandZone.Cast<Minion>().ToArray();
			Assert.Equal(2, drawn.Length);
			Minion murloc = Assert.Single(drawn, m => m.Card.Id == BoardAndWeaponFixture.Raider);
			Assert.Equal(3, murloc.AttackDamage);
			Assert.Equal(2, murloc.Health);
			Minion beast = Assert.Single(drawn, m => m.Card.IsRace(Race.BEAST));
			Assert.Equal(beast.Card.ATK + 1, beast.AttackDamage);
			Assert.Equal(beast.Card.Health + 1, beast.Health);
			Assert.Contains(game.Player1.DeckZone, p => p.Card.Id == BoardAndWeaponFixture.Yeti);
		}

		// ---------------- CORE_TID_931 Jackpot! ----------------

		[Fact]
		public void Jackpot_AddsTwoExpensiveSpellsFromOtherClasses()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "CORE_TID_931");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.Equal(CardType.SPELL, p.Card.Type);
				Assert.True(p.Card.Cost >= 5);
				Assert.NotEqual(CardClass.ROGUE, p.Card.Class);
				Assert.NotEqual(CardClass.NEUTRAL, p.Card.Class);
			});
		}

		// ---------------- CATA_136 Azshara's Triumph ----------------

		[Fact]
		public void AzsharasTriumph_ShufflesFiveBigMinionsWithDoubledStats()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CATA_136");
			Minion[] added = game.Player1.DeckZone.Where(p => p.Card.Id != BoardAndWeaponFixture.Yeti).Cast<Minion>().ToArray();
			Assert.Equal(5, added.Length);
			Assert.All(added, m =>
			{
				Assert.True(m.Card.Cost >= 8);
				Assert.Equal(m.Card.ATK * 2, m.AttackDamage);
				Assert.Equal(m.Card.Health * 2, m.Health);
			});
		}

		// ---------------- TLC_902 Infestation ----------------

		[Fact]
		public void Infestation_GetsTwoStingers_ThatDealTwoAndSummonARushGrub()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TLC_902");
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "TLC_630t"));
			IPlayable stinger = game.Player1.HandZone.First();
			Assert.Equal(1, stinger.Cost);
			CardPlayTestHelper.Play(game, stinger, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
			Minion grub = Assert.Single(game.Player1.BoardZone);
			Assert.Equal("TLC_903t", grub.Card.Id);
			Assert.True(grub.IsRush);
		}

		// ---------------- AV_710 Reconnaissance ----------------

		[Fact]
		public void Reconnaissance_DiscoversADeathrattleMinionFromAnotherClass_CostingTwoLess()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "AV_710");
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.True(c.Deathrattle);
				Assert.NotEqual(CardClass.ROGUE, c.Class);
				Assert.NotEqual(CardClass.NEUTRAL, c.Class);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(System.Math.Max(0, picked.Card.Cost - 2), picked.Cost);
		}

		// ---------------- JAIL_941 Holy Embrace ----------------

		[Fact]
		public void HolyEmbrace_RestoresFour_AndGetsADarkEmbrace()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "JAIL_941"), game.Player1.Hero);
			Assert.Equal(24, game.Player1.Hero.Health);
			IPlayable dark = Assert.Single(game.Player1.HandZone);
			Assert.Equal("JAIL_941t", dark.Card.Id);
			CardPlayTestHelper.Play(game, dark, game.Player2.Hero);
			Assert.Equal(26, game.Player2.Hero.Health);
		}

		// ---------------- WW_368 Crop Rotation ----------------

		[Fact]
		public void CropRotation_SummonsFourRushUndead_ThatDieAtEndOfTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.PlayFromHand(game, "WW_368");
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("WW_368t", m.Card.Id);
				Assert.True(m.IsRush);
				Assert.True(m.Card.IsRace(Race.UNDEAD));
			});
			CardPlayTestHelper.EndTurn(game);
			Assert.Empty(game.Player1.BoardZone);
		}

		// ---------------- WW_821 Dragon Tales ----------------

		[Theory]
		[InlineData(1, true)]
		[InlineData(2, false)]
		public void DragonTales_GetsTwoDragonsByCost(int choice, bool cheap)
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "WW_821"), null, choice);
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.All(game.Player1.HandZone, p =>
			{
				Assert.True(p.Card.IsRace(Race.DRAGON));
				Assert.Equal(cheap, p.Card.Cost <= 5);
			});
		}

		// ---------------- BAR_841 Bulk Up ----------------

		[Fact]
		public void BulkUp_BuffsATauntMinionInHand_AndCopiesIt()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			var senjin = (Minion)CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Senjin);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BAR_841");
			Minion[] senjins = game.Player1.HandZone.Where(p => p.Card.Id == BoardAndWeaponFixture.Senjin).Cast<Minion>().ToArray();
			Assert.Equal(2, senjins.Length);
			Assert.All(senjins, m =>
			{
				Assert.Equal(4, m.AttackDamage);
				Assert.Equal(6, m.Health);
			});
			Assert.Contains(senjin, senjins);
		}

		// ---------------- BT_124 Corsair Cache ----------------

		[Fact]
		public void CorsairCache_DrawsAWeapon_WithPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.WarAxe, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BT_124");
			var axe = (Weapon)Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.WarAxe, axe.Card.Id);
			Assert.Equal(4, axe.AttackDamage);
			Assert.Equal(3, axe.Durability);
		}

		// ---------------- CATA_569 Ceremonial Clash ----------------

		[Fact]
		public void CeremonialClash_SummonsAThreeTwoAndOneCostMinion_OverloadOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(game, "CATA_569");
			int[] costs = game.Player1.BoardZone.Select(m => m.Card.Cost).OrderBy(c => c).ToArray();
			Assert.Equal(new[] { 1, 2, 3 }, costs);
			Assert.Equal(1, game.Player1.OverloadOwed);
		}

		// ---------------- DMF_055 Idol of Y'Shaarj ----------------

		[Fact]
		public void IdolOfYShaarj_SummonsATenTenCopyOfAMinionInDeck()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Frostbolt);
			CardPlayTestHelper.PlayFromHand(game, "DMF_055");
			Minion copy = Assert.Single(game.Player1.BoardZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
			Assert.Equal(10, copy.AttackDamage);
			Assert.Equal(10, copy.Health);
			Assert.Equal(2, game.Player1.DeckZone.Count);
		}

		// ---------------- EDR_531 Siphoning Growth ----------------

		[Fact]
		public void SiphoningGrowth_DestroysAFriendlyMinion_GainsEightArmor()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			IPlayable card = CardPlayTestHelper.Hand(game, "EDR_531");
			Assert.False(DrawAndTargetFixture.CanTarget(game, card, theirs));
			CardPlayTestHelper.Play(game, card, mine);
			Assert.True(DrawAndTargetFixture.Dead(mine));
			Assert.Equal(8, game.Player1.Hero.Armor);
		}

		// ---------------- JAIL_315 Mystic Misdirection ----------------

		[Fact]
		public void MysticMisdirection_TransformsAnAttackingEnemyMinionIntoASheep()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_315");
			CardPlayTestHelper.EndTurn(game);
			Minion attacker = game.Player2.BoardZone.First();
			// The cancelled attack makes Game.Process return false, so the option is processed without CardPlayTestHelper.Attack.
			PlayerTask attack = game.CurrentPlayer.Options().First(o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == attacker && o.Target == game.Player1.Hero);
			game.Process(attack);
			Minion sheep = Assert.Single(game.Player2.BoardZone);
			Assert.Equal(1, sheep.AttackDamage);
			Assert.Equal(1, sheep.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
			Assert.Empty(game.Player1.SecretZone);
		}

		// ---------------- JAIL_866 Lethal Recipe ----------------

		[Fact]
		public void LethalRecipe_TenMana_DrawsTwoMinionsWithPlusThreePlusThree()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_866");
			Minion[] drawn = game.Player1.HandZone.Cast<Minion>().ToArray();
			Assert.Equal(2, drawn.Length);
			Assert.Equal(5, drawn.First(m => m.Card.Id == BoardAndWeaponFixture.Croc).AttackDamage);
			Assert.Equal(7, drawn.First(m => m.Card.Id == BoardAndWeaponFixture.Yeti).AttackDamage);
		}

		[Fact]
		public void LethalRecipe_NineMana_NoBuff()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			game.Player1.BaseMana = 9;
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Frostbolt, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "JAIL_866");
			Assert.Equal(2, ((Minion)game.Player1.HandZone.First(p => p.Card.Id == BoardAndWeaponFixture.Croc)).AttackDamage);
		}

		// ---------------- NX2_009 Cold Storage ----------------

		[Fact]
		public void ColdStorage_FreezesAMinion_AndAddsACopyToHand()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "NX2_009"), theirs);
			Assert.True(theirs.IsFrozen);
			IPlayable copy = Assert.Single(game.Player1.HandZone);
			Assert.Equal(BoardAndWeaponFixture.Yeti, copy.Card.Id);
			Assert.Equal(game.Player1, copy.Controller);
		}

		// ---------------- SCH_250 Wave of Apathy ----------------

		[Fact]
		public void WaveOfApathy_EnemyMinionsHaveOneAttackUntilYourNextTurn()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion theirs = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion mine = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SCH_250");
			Assert.Equal(1, theirs.AttackDamage);
			Assert.Equal(4, mine.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(1, theirs.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(4, theirs.AttackDamage);
		}

		// ---------------- SCH_353 Cram Session ----------------

		[Fact]
		public void CramSession_DrawsOne_ImprovedBySpellDamage()
		{
			Game game = BoardAndWeaponFixture.NewGame();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "SCH_353");
			Assert.Single(game.Player1.HandZone);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Kobold);
			CardPlayTestHelper.PlayFromHand(game, "SCH_353");
			Assert.Equal(3, game.Player1.HandZone.Count);
		}

		// ---------------- TOY_354 R.C. Rampage ----------------

		[Fact]
		public void RCRampage_EmptyBoard_SummonsSixHounds()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "TOY_354");
			Minion[] hounds = BoardAndWeaponFixture.BoardOf(game.Player1, "TOY_358t");
			Assert.Equal(6, hounds.Length);
			Assert.All(hounds, h => Assert.Equal(1, h.AttackDamage));
		}

		// Replays (TOY_354): each hound that can't fit puts one TOY_354e (+1/+1) on every summoned hound.
		[Fact]
		public void RCRampage_HoundsThatCantFitBuffTheSummonedOnes()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			Minion[] existing = Enumerable.Range(0, 4).Select(_ => CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc)).ToArray();
			CardPlayTestHelper.PlayFromHand(game, "TOY_354");
			Minion[] hounds = BoardAndWeaponFixture.BoardOf(game.Player1, "TOY_358t");
			Assert.Equal(3, hounds.Length);
			Assert.All(hounds, h =>
			{
				Assert.Equal(4, h.AttackDamage);
				Assert.Equal(4, h.Health);
			});
			Assert.All(existing, m => Assert.Equal(2, m.AttackDamage));
		}

		// ---------------- TOY_716 Flash Sale ----------------

		[Fact]
		public void FlashSale_SummonsAMech_ThenBuffsYourMinions()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "TOY_716");
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Minion mech = Assert.Single(BoardAndWeaponFixture.BoardOf(game.Player1, "CORE_GVG_085"));
			Assert.Equal(2, mech.AttackDamage);
			Assert.Equal(4, mech.Health);
			Assert.True(mech.HasTaunt);
			Assert.True(mech.HasDivineShield);
		}

		// ---------------- WW_816 Take to the Skies ----------------

		[Fact]
		public void TakeToTheSkies_DrawsTwoDragons_WithPlusOnePlusOne()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.DRUID);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Dragon, BoardAndWeaponFixture.SmallDragon, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "WW_816");
			Minion[] drawn = game.Player1.HandZone.Cast<Minion>().ToArray();
			Assert.Equal(2, drawn.Length);
			Assert.Equal(5, drawn.First(m => m.Card.Id == BoardAndWeaponFixture.Dragon).AttackDamage);
			Assert.Equal(4, drawn.First(m => m.Card.Id == BoardAndWeaponFixture.SmallDragon).AttackDamage);
			Assert.Equal(BoardAndWeaponFixture.Yeti, Assert.Single(game.Player1.DeckZone).Card.Id);
		}

		// ---------------- CORE_EX1_197 Shadow Word: Ruin ----------------

		[Fact]
		public void ShadowWordRuin_DestroysAllMinionsWithFiveOrMoreAttack()
		{
			Game game = BoardAndWeaponFixture.NewGame(CardClass.PRIEST);
			Minion hound = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.CoreHound);
			Minion myHound = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.CoreHound);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "CORE_EX1_197");
			Assert.True(DrawAndTargetFixture.Dead(hound));
			Assert.True(DrawAndTargetFixture.Dead(myHound));
			Assert.False(DrawAndTargetFixture.Dead(yeti));
		}
	}
}
