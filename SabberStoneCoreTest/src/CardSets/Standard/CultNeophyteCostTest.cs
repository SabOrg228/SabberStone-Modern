// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// next-turn spell taxes (Cult Neophyte, Speaker Stomper, Mana Burn) and the cost-reduction family
	/// (Table Flip, Prismatic Beam, For Glory!, Light of the Phoenix, Shield Shatter, Irebound Brute, Anetheron,
	/// Medivh's Triumph, Tent Trasher, Remnant of Rage).
	/// </summary>
	public class CultNeophyteCostTest
	{
		// ---------------- CORE_SCH_713 Cult Neophyte ----------------

		[Fact]
		public void CultNeophyte_OpponentSpellsCostOneMoreOnTheirNextTurn()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			IPlayable yeti = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
			var neophyte = (Minion)CardPlayTestHelper.PlayFromHand(game, "CORE_SCH_713");
			Assert.Equal(3, neophyte.AttackDamage);
			Assert.Equal(2, neophyte.Health);
			CardPlayTestHelper.EndTurn(game);
			game.AuraUpdate();
			Assert.Equal(5, fireball.Cost);
			game.AuraUpdate();
			Assert.Equal(4, yeti.Cost);
			CardPlayTestHelper.EndTurn(game);
			game.AuraUpdate();
			Assert.Equal(4, fireball.Cost);
		}

		[Fact]
		public void CultNeophyte_DoesNotTaxYourOwnSpells()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			CardPlayTestHelper.PlayFromHand(game, "CORE_SCH_713");
			game.AuraUpdate();
			Assert.Equal(4, fireball.Cost);
		}

		// ---------------- JAM_034 Speaker Stomper ----------------

		[Fact]
		public void SpeakerStomper_OpponentSpellsCostTwoMoreOnTheirNextTurn()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			IPlayable card = CardPlayTestHelper.Hand(game, "JAM_034");
			game.AuraUpdate();
			Assert.Equal(4, card.Cost);
			CardPlayTestHelper.Play(game, card);
			var stomper = (Minion)card;
			Assert.Equal(4, stomper.AttackDamage);
			Assert.Equal(4, stomper.Health);
			CardPlayTestHelper.EndTurn(game);
			game.AuraUpdate();
			Assert.Equal(6, fireball.Cost);
			CardPlayTestHelper.EndTurn(game);
			game.AuraUpdate();
			Assert.Equal(4, fireball.Cost);
		}

		// ---------------- BT_753 Mana Burn ----------------

		[Fact]
		public void ManaBurn_OpponentStartsTheirNextTurnWithTwoFewerManaCrystals()
		{
			Game game = DiscardFixture.NewGame(CardClass.PRIEST, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "BT_753");
			game.AuraUpdate();
			Assert.Equal(1, card.Cost);
			CardPlayTestHelper.Play(game, card);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(game.Player2, game.CurrentPlayer);
			Assert.Equal(game.Player2.BaseMana - 2, game.Player2.RemainingMana);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(game.Player2.BaseMana, game.Player2.RemainingMana);
		}

		// ---------------- TOY_883 Table Flip ----------------

		[Fact]
		public void TableFlip_CostsOneLessForEachOtherCardInHand_AndDamagesEnemyMinions()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable card = CardPlayTestHelper.Hand(game, "TOY_883");
			game.AuraUpdate();
			Assert.Equal(10, card.Cost);
			for (int i = 0; i < 4; i++)
				CardPlayTestHelper.Hand(game, "CS2_231");
			game.AuraUpdate();
			Assert.Equal(6, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- WW_336 Prismatic Beam ----------------

		[Fact]
		public void PrismaticBeam_CostsOneLessForEachEnemyMinion_AndHitsAllEnemies()
		{
			Game game = DiscardFixture.NewGame(CardClass.MAGE, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "WW_336");
			game.AuraUpdate();
			Assert.Equal(7, card.Cost);
			Minion a = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion b = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			game.AuraUpdate();
			Assert.Equal(5, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(3, a.Damage);
			Assert.Equal(3, b.Damage);
			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(0, mine.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		// ---------------- TIME_715 For Glory! ----------------

		[Fact]
		public void ForGlory_CostsOneLessForEachOpponentMinion_AndDrawsTwo()
		{
			Game game = DiscardFixture.NewGame(CardClass.PALADIN, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 4);
			IPlayable card = CardPlayTestHelper.Hand(game, "TIME_715");
			game.AuraUpdate();
			Assert.Equal(5, card.Cost);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			game.AuraUpdate();
			Assert.Equal(3, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- RLK_603 Light of the Phoenix ----------------

		[Fact]
		public void LightOfThePhoenix_CostsOneLessForEachDamagedFriendlyCharacter()
		{
			Game game = DiscardFixture.NewGame(CardClass.PALADIN, CardClass.MAGE);
			DiscardFixture.FillDeck(game.Player1, 4);
			IPlayable card = CardPlayTestHelper.Hand(game, "RLK_603");
			game.AuraUpdate();
			Assert.Equal(4, card.Cost);
			Minion hurt = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.Board(game.Player1, "CS2_182");
			hurt.Damage = 1;
			game.Player1.Hero.Damage = 2;
			game.Player2.Hero.Damage = 5;
			Minion enemyHurt = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			enemyHurt.Damage = 1;
			game.AuraUpdate();
			Assert.Equal(2, card.Cost);
			CardPlayTestHelper.Play(game, card);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}

		// ---------------- AV_108 Shield Shatter ----------------

		[Fact]
		public void ShieldShatter_CostsOneLessForEachArmor_AndHitsAllMinions()
		{
			Game game = DiscardFixture.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "AV_108");
			game.AuraUpdate();
			Assert.Equal(10, card.Cost);
			game.Player1.Hero.Armor = 4;
			game.AuraUpdate();
			Assert.Equal(6, card.Cost);
			Minion mine = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion theirs = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.Play(game, card);
			Assert.True(mine.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.True(theirs.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- SW_037 Irebound Brute ----------------

		[Fact]
		public void IreboundBrute_CostsOneLessForEachCardDrawnThisTurn()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 6);
			game.Player1.NumCardsDrawnThisTurn = 0; // the turn draw counts too; isolate the effect
			IPlayable brute = CardPlayTestHelper.Hand(game, "SW_037");
			game.AuraUpdate();
			Assert.Equal(7, brute.Cost);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "CS2_023")); // Arcane Intellect draws two
			game.AuraUpdate();
			Assert.Equal(5, brute.Cost);
			CardPlayTestHelper.Play(game, brute);
			var minion = (Minion)brute;
			Assert.Equal(6, minion.AttackDamage);
			Assert.Equal(7, minion.Health);
			Assert.True(minion.HasTaunt);
			Assert.True(minion.IsRace(Race.DEMON));
		}

		// ---------------- SW_092 Anetheron ----------------

		[Fact]
		public void Anetheron_CostsOneWhileYourHandIsFull()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable anetheron = CardPlayTestHelper.Hand(game, "SW_092");
			game.AuraUpdate();
			Assert.Equal(6, anetheron.Cost);
			for (int i = 0; i < 8; i++)
				CardPlayTestHelper.Hand(game, "CS2_231");
			game.AuraUpdate();
			Assert.Equal(6, anetheron.Cost);
			CardPlayTestHelper.Hand(game, "CS2_231");
			Assert.True(game.Player1.HandZone.IsFull);
			game.AuraUpdate();
			Assert.Equal(1, anetheron.Cost);
			CardPlayTestHelper.Play(game, anetheron);
			var minion = (Minion)anetheron;
			Assert.Equal(8, minion.AttackDamage);
			Assert.Equal(6, minion.Health);
		}

		// ---------------- CATA_308 Medivh's Triumph ----------------

		[Fact]
		public void MedivhsTriumph_CostsOneWhileYouControlALegendaryCard()
		{
			Game game = DiscardFixture.NewGame(CardClass.MAGE, CardClass.MAGE);
			IPlayable card = CardPlayTestHelper.Hand(game, "CATA_308");
			game.AuraUpdate();
			Assert.Equal(5, card.Cost);
			CardPlayTestHelper.Board(game.Player2, "EX1_016"); // an enemy Legendary does not count
			game.AuraUpdate();
			Assert.Equal(5, card.Cost);
			CardPlayTestHelper.Board(game.Player1, "EX1_016");
			game.AuraUpdate();
			Assert.Equal(1, card.Cost);
			Minion yeti = CardPlayTestHelper.Board(game.Player2, "CS2_172");
			CardPlayTestHelper.Play(game, card);
			Assert.True(yeti.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
		}

		// ---------------- DMF_528 Tent Trasher ----------------

		[Fact]
		public void TentTrasher_CostsOneLessForEachFriendlyMinionWithAUniqueMinionType()
		{
			Game game = DiscardFixture.NewGame();
			IPlayable trasher = CardPlayTestHelper.Hand(game, "DMF_528");
			game.AuraUpdate();
			Assert.Equal(5, trasher.Cost);
			CardPlayTestHelper.Board(game.Player1, "CS2_172"); // Beast
			game.AuraUpdate();
			Assert.Equal(4, trasher.Cost);
			CardPlayTestHelper.Board(game.Player1, "EX1_506"); // Murloc
			CardPlayTestHelper.Board(game.Player1, "GVG_078"); // Mech
			game.AuraUpdate();
			Assert.Equal(2, trasher.Cost);
			CardPlayTestHelper.Board(game.Player1, "CS2_182"); // no type
			game.AuraUpdate();
			Assert.Equal(2, trasher.Cost);
			CardPlayTestHelper.Play(game, trasher);
			var minion = (Minion)trasher;
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(5, minion.Health);
			Assert.True(minion.IsRush);
		}

		// ---------------- END_004 Remnant of Rage ----------------

		[Fact]
		public void RemnantOfRage_CostsOneLessForEachMinionThatDiedThisTurn_AndDrawsTwo()
		{
			Game game = DiscardFixture.NewGame();
			DiscardFixture.FillDeck(game.Player1, 4);
			IPlayable remnant = CardPlayTestHelper.Hand(game, "END_004");
			game.AuraUpdate();
			Assert.Equal(7, remnant.Cost);
			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			game.AuraUpdate();
			Assert.Equal(6, remnant.Cost);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "EX1_161"), CardPlayTestHelper.Board(game.Player2, "CS2_182"));
			game.AuraUpdate();
			Assert.Equal(5, remnant.Cost);
			CardPlayTestHelper.Play(game, remnant);
			var minion = (Minion)remnant;
			Assert.Equal(5, minion.AttackDamage);
			Assert.Equal(4, minion.Health);
			Assert.Equal(2, game.Player1.HandZone.Count);
		}
	}
}
