// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// family E: cost, last turn, counters (Earthen Roar, Mossbinding, Chrono-Lord Epoch,
	/// Unearthed Artifacts, Torrent, Forensic Duster, Incensed Matriarch, Metamorfin, Gladesong Siren,
	/// Fistful of Corpses, Chaos Strike, Cower in Fear, Pebbly Page).
	/// Public path: Options() -> Game.Process(); explicit decks, empty hands, 10 mana (FixtureGameBuilder fixture).
	/// </summary>
	public class CostHistoryTest
	{
		private const string Yeti = "CS2_182";            // Chillwind Yeti 4/5
		private const string Coin = "GAME_005";
		private const string AzureDrake = "EX1_284";      // Dragon
		private const string LightningBolt = "EX1_238";   // Shaman, 1 mana, 3 damage
		private const string Moonfire = "CS2_008";        // 1 damage
		private const string HolySmite = "CS1_130";       // Holy, 1 mana, 2 damage to a minion
		private const string ShadowWordPain = "CS2_234"; // Shadow, 2 mana, destroys a minion with 3 or less Attack
		private const string MurlocRaider = "CS2_168";   // 2/1
		private const string FeralSpirit = "EX1_248";     // Overload card, two 2/3 Taunt wolves
		private const string LavaBurst = "EX1_241";       // Shaman, Overload (2), 5 damage
		private const string IronfurGrizzly = "CS2_125";  // Beast 3 mana 3/3 Taunt

		private static int Cost(Game g, IPlayable p)
		{
			g.AuraUpdate();
			return p.Cost;
		}

		private static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST)
		{
			Game g = FixtureGameBuilder.NewGame(p1, p2);
			CardPlayTestHelper.Deck(g.Player1, Enumerable.Repeat(Yeti, 20).ToArray());
			CardPlayTestHelper.Deck(g.Player2, Enumerable.Repeat(Yeti, 20).ToArray());
			return g;
		}

		private static Minion Board(Game g, string id, Controller c = null) => CardPlayTestHelper.Board(c ?? g.CurrentPlayer, id);

		// ---------------- CATA_554 Earthen Roar ----------------

		[Fact]
		public void EarthenRoar_SetsTheHealthOfAnEnemyMinionToOne_AndHealsItsDamage()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion target = Board(g, Yeti, g.Player2);
			Minion other = Board(g, Yeti, g.Player2);
			target.Damage = 3;
			CardPlayTestHelper.PlayFromHand(g, "CATA_554", target);
			Assert.Equal(1, target.Health);
			Assert.Equal(0, target.Damage);
			Assert.Equal(5, other.Health);
			Assert.Null(g.Player1.Choice);
		}

		[Fact]
		public void EarthenRoar_HoldingADragon_PicksAnotherEnemyMinion()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion first = Board(g, Yeti, g.Player2);
			Minion second = Board(g, Yeti, g.Player2);
			Minion third = Board(g, Yeti, g.Player2);
			Minion friend = Board(g, Yeti, g.Player1);
			CardPlayTestHelper.Hand(g, AzureDrake);
			CardPlayTestHelper.PlayFromHand(g, "CATA_554", first);
			Assert.Equal(1, first.Health);
			Assert.NotNull(g.Player1.Choice);
			Assert.Equal(new[] { second.Id, third.Id }.OrderBy(i => i), g.Player1.Choice.Choices.OrderBy(i => i));
			CardPlayTestHelper.Pick(g, g.Player1.Choice.Choices.IndexOf(third.Id));
			Assert.Equal(1, third.Health);
			Assert.Equal(5, second.Health);
			Assert.Equal(5, friend.Health);
			Assert.Null(g.Player1.Choice);
		}

		[Fact]
		public void EarthenRoar_HoldingADragonButNoOtherEnemyMinion_DoesNotAskForASecondTarget()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion only = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.Hand(g, AzureDrake);
			CardPlayTestHelper.PlayFromHand(g, "CATA_554", only);
			Assert.Equal(1, only.Health);
			Assert.Null(g.Player1.Choice);
		}

		// ---------------- CATA_135 Mossbinding ----------------

		[Fact]
		public void Mossbinding_SpendsAllManaAndBuffsBothGolemsByIt()
		{
			Game g = NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(g, "CATA_135");
			Assert.Equal(0, g.Player1.RemainingMana);
			Assert.Equal(2, g.Player1.BoardZone.Count);
			foreach (Minion golem in g.Player1.BoardZone)
			{
				Assert.Equal("CATA_135t", golem.Card.Id);
				Assert.Equal(9, golem.AttackDamage);
				Assert.Equal(10, golem.Health);
			}
		}

		[Fact]
		public void Mossbinding_BonusIsTheManaLeftAfterPayingForTheCard_IncludingTemporaryMana()
		{
			Game g = NewGame(CardClass.DRUID);
			g.Player1.BaseMana = 8;
			CardPlayTestHelper.PlayFromHand(g, Coin);
			FixtureGameBuilder.PlayMinion(g, Yeti);
			Assert.Equal(5, g.Player1.RemainingMana);
			CardPlayTestHelper.PlayFromHand(g, "CATA_135");
			// 8 + 1 (Coin) - 4 (Yeti) - 2 (Mossbinding) = 3 spent by the spell.
			Assert.Equal(0, g.Player1.RemainingMana);
			Minion golem = g.Player1.BoardZone.First(m => m.Card.Id == "CATA_135t");
			Assert.Equal(1 + 3, golem.AttackDamage);
			Assert.Equal(2 + 3, golem.Health);
		}

		// ---------------- TIME_714 Chrono-Lord Epoch ----------------

		[Fact]
		public void ChronoLordEpoch_DestroysTheMinionsTheOpponentPlayedLastTurn()
		{
			Game g = NewGame(CardClass.WARRIOR);
			Minion summoned = Board(g, Yeti, g.Player2);
			Minion mine = Board(g, Yeti, g.Player1);
			CardPlayTestHelper.EndTurn(g);
			Minion playedA = FixtureGameBuilder.PlayMinion(g, Yeti);
			Minion playedB = FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "TIME_714");
			Assert.True(playedA.Zone is GraveyardZone);
			Assert.True(playedB.Zone is GraveyardZone);
			Assert.True(summoned.Zone is BoardZone);
			Assert.True(mine.Zone is BoardZone);
			Assert.Equal(2, g.Player1.BoardZone.Count);
		}

		[Fact]
		public void ChronoLordEpoch_IgnoresMinionsPlayedTwoTurnsAgo()
		{
			Game g = NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.EndTurn(g);
			Minion old = FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, "TIME_714");
			Assert.True(old.Zone is BoardZone);
		}

		// ---------------- TLC_462 Unearthed Artifacts ----------------

		[Fact]
		public void UnearthedArtifacts_SummonsARandomTwoCostMinion()
		{
			Game g = NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "TLC_462");
			Assert.Equal(1, g.Player1.BoardZone.Count);
			Assert.Equal(2, g.Player1.BoardZone[0].Card.Cost);
		}

		[Fact]
		public void UnearthedArtifacts_AfterADiscoverThisTurn_SummonsAFourCostMinion()
		{
			Game g = NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(g, "LOE_029"); // Jeweled Scarab: Discover a 3-Cost card
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.PlayFromHand(g, "TLC_462");
			Minion summoned = g.Player1.BoardZone.Last();
			Assert.Equal(2, g.Player1.BoardZone.Count);
			Assert.Equal(4, summoned.Card.Cost);
		}

		[Fact]
		public void UnearthedArtifacts_DiscoverOfAnEarlierTurnDoesNotCount()
		{
			Game g = NewGame(CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(g, "LOE_029");
			CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, "TLC_462");
			Assert.Equal(2, g.Player1.BoardZone.Last().Card.Cost);
		}

		// ---------------- BT_110 Torrent ----------------

		[Fact]
		public void Torrent_CostsFourAndDealsEight()
		{
			Game g = NewGame(CardClass.SHAMAN);
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable torrent = CardPlayTestHelper.Hand(g, "BT_110");
			Assert.Equal(4, Cost(g, torrent));
			CardPlayTestHelper.Play(g, torrent, enemy);
			Assert.Equal(4, g.Player1.UsedMana);
			Assert.True(enemy.Zone is GraveyardZone);
		}

		[Fact]
		public void Torrent_AfterASpellLastTurn_CostsOne_ButNotAfterAMinionOrASpellThisTurn()
		{
			Game g = NewGame(CardClass.SHAMAN);
			IPlayable torrent = CardPlayTestHelper.Hand(g, "BT_110");
			CardPlayTestHelper.PlayFromHand(g, LightningBolt, g.Player2.Hero);
			Assert.Equal(4, Cost(g, torrent));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, g.Turn);
			Assert.Equal(1, Cost(g, torrent));
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.Play(g, torrent, enemy);
			Assert.Equal(1, g.Player1.UsedMana);
			Assert.True(enemy.Zone is GraveyardZone);

			CardPlayTestHelper.PassRound(g);
			IPlayable second = CardPlayTestHelper.Hand(g, "BT_110");
			Assert.Equal(1, Cost(g, second));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4, Cost(g, second));
		}

		[Fact]
		public void Torrent_MinionLastTurn_OrASpellOnlyTheOpponentCast_StillCostsFour()
		{
			Game g = NewGame(CardClass.SHAMAN);
			IPlayable torrent = CardPlayTestHelper.Hand(g, "BT_110");
			FixtureGameBuilder.PlayMinion(g, Yeti);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player1.Hero);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(4, Cost(g, torrent));
		}

		// ---------------- REV_378 Forensic Duster ----------------

		[Fact]
		public void ForensicDuster_OpponentMinionsCostOneMoreOnlyDuringTheirNextTurn()
		{
			Game g = NewGame(CardClass.ROGUE);
			IPlayable enemyMinion = CardPlayTestHelper.Hand(g, Yeti, g.Player2);
			IPlayable enemySpell = CardPlayTestHelper.Hand(g, Moonfire, g.Player2);
			IPlayable ownMinion = CardPlayTestHelper.Hand(g, Yeti, g.Player1);
			CardPlayTestHelper.PlayFromHand(g, "REV_378");
			Assert.Equal(4, Cost(g, ownMinion));
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(5, Cost(g, enemyMinion));
			Assert.Equal(0, Cost(g, enemySpell));
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(4, Cost(g, enemyMinion));
		}

		// ---------------- CATA_305 Incensed Matriarch ----------------

		[Fact]
		public void IncensedMatriarch_AtFullHealth_GainsThreeHealthAtTheEndOfEachOfItsOwnersTurns()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion matriarch = FixtureGameBuilder.PlayMinion(g, "CATA_305");
			Assert.Equal(3, matriarch.Health);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(6, matriarch.Health);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(9, matriarch.Health);
		}

		[Fact]
		public void IncensedMatriarch_WhenDamaged_GainsNothing()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion matriarch = FixtureGameBuilder.PlayMinion(g, "CATA_305");
			CardPlayTestHelper.PlayFromHand(g, Moonfire, matriarch);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(2, matriarch.Health);
			Assert.Equal(1, matriarch.Damage);
		}

		// ---------------- SW_451 Metamorfin ----------------

		[Fact]
		public void Metamorfin_AfterAFelSpellThisTurn_GainsTwoTwo()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "CORE_BT_035");
			Minion metamorfin = FixtureGameBuilder.PlayMinion(g, "SW_451");
			Assert.Equal(3, metamorfin.AttackDamage);
			Assert.Equal(4, metamorfin.Health);
		}

		[Fact]
		public void Metamorfin_WithoutAFelSpellThisTurn_IsOneTwo()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, Moonfire, g.Player2.Hero);
			Minion plain = FixtureGameBuilder.PlayMinion(g, "SW_451");
			Assert.Equal(1, plain.AttackDamage);
			Assert.Equal(2, plain.Health);
			CardPlayTestHelper.PlayFromHand(g, "CORE_BT_035");
			CardPlayTestHelper.PassRound(g);
			Minion later = FixtureGameBuilder.PlayMinion(g, "SW_451");
			Assert.Equal(1, later.AttackDamage);
			Assert.Equal(2, later.Health);
		}

		// ---------------- TLC_819 Gladesong Siren ----------------

		[Fact]
		public void GladesongSiren_CostsOneAfterBothAHolyAndAShadowSpellThisTurn()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion enemy = Board(g, Yeti, g.Player2);
			Minion weak = Board(g, MurlocRaider, g.Player2);
			IPlayable siren = CardPlayTestHelper.Hand(g, "TLC_819");
			Assert.Equal(6, Cost(g, siren));
			CardPlayTestHelper.PlayFromHand(g, HolySmite, enemy);
			Assert.Equal(6, Cost(g, siren));
			CardPlayTestHelper.PlayFromHand(g, ShadowWordPain, weak);
			Assert.Equal(1, Cost(g, siren));
			int used = g.Player1.UsedMana;
			CardPlayTestHelper.Play(g, siren);
			Assert.Equal(used + 1, g.Player1.UsedMana);
		}

		[Fact]
		public void GladesongSiren_OnlyOneSchool_OrAnotherTurn_StillCostsSix()
		{
			Game g = NewGame(CardClass.PRIEST);
			Minion weak = Board(g, MurlocRaider, g.Player2);
			IPlayable siren = CardPlayTestHelper.Hand(g, "TLC_819");
			CardPlayTestHelper.PlayFromHand(g, ShadowWordPain, weak);
			Assert.Equal(6, Cost(g, siren));
			CardPlayTestHelper.PassRound(g);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, HolySmite, enemy);
			Assert.Equal(6, Cost(g, siren));
		}

		// ---------------- WW_354 Fistful of Corpses ----------------

		[Fact]
		public void FistfulOfCorpses_DealsDamageEqualToYourCorpses_WithoutSpendingThem()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(5);
			Minion enemy = Board(g, Yeti, g.Player2);
			Minion other = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "WW_354", enemy);
			Assert.Equal(5, enemy.Damage);
			Assert.Equal(0, other.Damage);
			Assert.Equal(5, g.Player1.Corpses);
		}

		[Fact]
		public void FistfulOfCorpses_DamageFollowsTheCorpseCount()
		{
			Game g = NewGame(CardClass.DEATHKNIGHT);
			g.Player1.GainCorpses(3);
			Minion enemy = Board(g, Yeti, g.Player2);
			CardPlayTestHelper.PlayFromHand(g, "WW_354", enemy);
			Assert.Equal(3, enemy.Damage);
		}

		// ---------------- CORE_BT_035 Chaos Strike ----------------

		[Fact]
		public void ChaosStrike_GivesTheHeroTwoAttackThisTurn_AndDrawsACard()
		{
			Game g = NewGame(CardClass.DEMONHUNTER);
			int deck = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "CORE_BT_035");
			Assert.Equal(2, g.Player1.Hero.AttackDamage);
			Assert.Equal(1, g.Player1.HandZone.Count);
			Assert.Equal(deck - 1, g.Player1.DeckZone.Count);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, g.Player2.Hero);
			Assert.Equal(28, g.Player2.Hero.Health);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(0, g.Player1.Hero.AttackDamage);
		}

		// ---------------- TLC_823 Cower in Fear ----------------

		[Fact]
		public void CowerInFear_DealsThree_AndTheNextBeastThisTurnCostsTwoLess()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable first = CardPlayTestHelper.Hand(g, IronfurGrizzly);
			IPlayable second = CardPlayTestHelper.Hand(g, IronfurGrizzly);
			IPlayable nonBeast = CardPlayTestHelper.Hand(g, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TLC_823", enemy);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(1, Cost(g, first));
			Assert.Equal(4, Cost(g, nonBeast));
			int used = g.Player1.UsedMana;
			CardPlayTestHelper.Play(g, first);
			Assert.Equal(used + 1, g.Player1.UsedMana);
			Assert.Equal(3, Cost(g, second));
		}

		[Fact]
		public void CowerInFear_DiscountEndsWithTheTurn()
		{
			Game g = NewGame(CardClass.HUNTER);
			Minion enemy = Board(g, Yeti, g.Player2);
			IPlayable beast = CardPlayTestHelper.Hand(g, IronfurGrizzly);
			CardPlayTestHelper.PlayFromHand(g, "TLC_823", enemy);
			Assert.Equal(1, Cost(g, beast));
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(3, Cost(g, beast));
		}

		// ---------------- WON_090 Pebbly Page ----------------

		[Fact]
		public void PebblyPage_DrawsAnOverloadCardFromTheDeck()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(g.Player1, FeralSpirit, Yeti, Yeti);
			CardPlayTestHelper.PlayFromHand(g, "WON_090");
			Assert.Equal(1, g.Player1.HandZone.Count);
			Assert.Equal(FeralSpirit, g.Player1.HandZone[0].Card.Id);
			Assert.Equal(2, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void PebblyPage_WithoutAnOverloadCardInTheDeck_DrawsNothing()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "WON_090");
			Assert.Equal(0, g.Player1.HandZone.Count);
			Assert.Equal(20, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void PebblyPage_ReleasesTheOverloadedManaOfThisTurn()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, LavaBurst, g.Player2.Hero);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(2, g.Player1.OverloadLocked);
			Assert.Equal(8, g.Player1.RemainingMana);
			CardPlayTestHelper.PlayFromHand(g, "WON_090");
			Assert.Equal(0, g.Player1.OverloadLocked);
			Assert.Equal(8, g.Player1.RemainingMana);
		}

		[Fact]
		public void PebblyPage_OverloadPlayedLaterThisTurnIsNotOwed()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "WON_090");
			CardPlayTestHelper.PlayFromHand(g, LavaBurst, g.Player2.Hero);
			Assert.Equal(0, g.Player1.OverloadOwed);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, g.Player1.OverloadLocked);
		}

		[Fact]
		public void PebblyPage_Control_WithoutThePageTheOverloadIsOwed()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, LavaBurst, g.Player2.Hero);
			Assert.Equal(2, g.Player1.OverloadOwed);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(2, g.Player1.OverloadLocked);
		}

		[Fact]
		public void PebblyPage_EffectEndsWithTheTurn()
		{
			Game g = NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "WON_090");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, LavaBurst, g.Player2.Hero);
			Assert.Equal(2, g.Player1.OverloadOwed);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(2, g.Player1.OverloadLocked);
		}
	}
}
