// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class SkyGenralKraggTest
	{
		[Fact]
		public void SkyGenralKragg_SummonsSharkbaitAfterQuest()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "UNG_954");
			CardPlayTestHelper.PlayFromHand(g, "YOD_038");
			Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "YOD_038t");
		}

		[Fact]
		public void SkyGenralKragg_DoesNotSummonWithoutQuest()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "YOD_038");
			Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "YOD_038t");
		}

		[Fact]
		public void TwistedFrostwing_DeathrattleUsesItsAttack()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion wing = (Minion)CardPlayTestHelper.PlayFromHand(g, "YOG_506");
			wing.AttackDamage = 5;
			FixtureGameBuilder.Kill(g, wing);
			Minion token = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "YOG_506t");
			Assert.Equal(5, token.AttackDamage);
			Assert.Equal(5, token.Health);
		}

		[Fact]
		public void KeepersStrength_BuffsTargetAndDamagesOtherMinions()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
			Minion friendly = CardPlayTestHelper.Board(g.Player1, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "YOG_509", target);
			Assert.Equal(target.Card.ATK + 2, target.AttackDamage);
			Assert.Equal(target.Card.Health + 2, target.Health);
			Assert.Equal(target.AttackDamage, friendly.Damage);
			Assert.Equal(target.AttackDamage, enemy.Damage);
		}

		[Fact]
		public void EyeOfChaos_AddsTwoChaoticTendrils()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "YOG_515");
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "YOG_514"));
		}

		[Fact]
		public void InfestedWatcher_DeathrattleAddsTwoChaoticTendrils()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion watcher = (Minion)CardPlayTestHelper.PlayFromHand(g, "YOG_523");
			FixtureGameBuilder.Kill(g, watcher);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "YOG_514"));
		}

		[Fact]
		public void EnvoyRustwix_DeathrattleShufflesThreePrimeLegendaries()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.ClearDeck(g.Player1);
			Minion rustwix = (Minion)CardPlayTestHelper.PlayFromHand(g, "YOP_004");
			FixtureGameBuilder.Kill(g, rustwix);
			string[] primes = { "BT_019t", "BT_028t", "BT_109t", "BT_123t", "BT_136t", "BT_197t", "BT_210t", "BT_309t" };
			Assert.Equal(3, g.Player1.DeckZone.Count);
			Assert.All(g.Player1.DeckZone, card => Assert.Contains(card.Card.Id, primes));
		}

		[Fact]
		public void Barricade_SummonsTwoGuardsWhenAlone()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "YOP_005");
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, "YOP_005t"));
		}

		[Fact]
		public void Barricade_SummonsOnlyOneGuardWhenAnotherMinionExists()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Board(g.Player1, "CS2_168");
			CardPlayTestHelper.PlayFromHand(g, "YOP_005");
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "YOP_005t"));
		}

		[Fact]
		public void IcehoofProtector_FreezesCharactersItDamages()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion icehoof = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_133");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Attack(g, icehoof, enemy);
			Assert.Equal(1, enemy[GameTag.FROZEN]);
		}

		[Fact]
		public void KoboldTaskmaster_AddsTwoArmorScraps()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
			CardPlayTestHelper.PlayFromHand(g, "AV_136");
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.HandZone, "AV_136t"));
			CardPlayTestHelper.PlayFromHand(g, "AV_136t", target);
			Assert.Equal(target.Card.Health + 2, target.Health);
		}

		[Fact]
		public void AbominableLieutenant_EatsAnEnemyAtTurnEnd()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion lieutenant = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_139");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.EndTurn(g);
			Assert.True(enemy.ToBeDestroyed || !g.Player2.BoardZone.Contains(enemy));
			Assert.Equal(lieutenant.Card.ATK + enemy.Card.ATK, lieutenant.AttackDamage);
			Assert.Equal(lieutenant.Card.Health + enemy.Card.Health, lieutenant.Health);
		}

		[Fact]
		public void CaptainGalvangar_UsesArmorGainedThisGame()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.WARRIOR);
			Minion attacker = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			for (int i = 0; i < 8; i++)
			{
				CardPlayTestHelper.UseHeroPower(g);
				CardPlayTestHelper.PassRound(g);
			}
			Assert.Equal(16, g.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.Attack(g, attacker, g.Player1.Hero);
			Assert.Equal(12, g.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(g);
			Minion galvangar = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_145");
			Assert.Equal(9, galvangar.AttackDamage);
			Assert.Equal(9, galvangar.Health);
			Assert.Equal(1, galvangar[GameTag.CHARGE]);
		}

		[Fact]
		public void Pathmaker_CastsTheOtherLastChooseOneOption()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.DRUID);
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "EX1_154", enemy, 1);
			Assert.Equal(1, g.Player1.PlayHistory.Last().SubOption);
			int enemyDamage = enemy.Damage;
			Assert.Equal(3, enemyDamage);
			int deckCount = g.Player1.DeckZone.Count;
			Minion pathmaker = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_210");
			Spell replay = g.Player1.GraveyardZone.OfType<Spell>().Last(spell => spell.Card.Id == "EX1_154");
			Assert.Equal("EX1_154", replay.Card.Id);
			Assert.Contains(replay.CardTarget, new[] { enemy.Id, pathmaker.Id });
			Assert.Equal(replay.CardTarget == enemy.Id ? 4 : 3, enemy.Damage);
			Assert.Equal(replay.CardTarget == pathmaker.Id ? 1 : 0, pathmaker.Damage);
			Assert.Equal(deckCount - 1, g.Player1.DeckZone.Count);
			Assert.Contains(g.Player1.PlayHistory, entry => entry.SourceCard.Id == "EX1_154");
		}

		[Fact]
		public void RuneOfTheArchmage_CastsMageSpellsAtEnemies()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			int historyStart = g.PowerHistory.Full.Count;
			CardPlayTestHelper.PlayFromHand(g, "AV_283");
			PowerHistoryEntity[] generated = g.PowerHistory.Full
				.Skip(historyStart)
				.OfType<PowerHistoryFullEntity>()
				.Select(entry => entry.Entity)
				.Where(entity => entity.Name != "AV_283" && !string.IsNullOrEmpty(entity.Name))
				.Where(entity => Cards.FromId(entity.Name) != null && Cards.FromId(entity.Name).Type == CardType.SPELL)
				.ToArray();
			Assert.NotEmpty(generated);
			Assert.Contains(generated, entity => Cards.FromId(entity.Name).Class == CardClass.MAGE);
			int[] generatedIds = generated.Select(entity => entity.Id).ToArray();
			PowerHistoryBlockStart[] casts = g.PowerHistory.Full
				.Skip(historyStart)
				.OfType<PowerHistoryBlockStart>()
				.Where(block => block.BlockType == BlockType.POWER && generatedIds.Contains(block.Source))
				.ToArray();
			Assert.NotEmpty(casts);
			Assert.All(casts.Where(block => block.Target != 0), block =>
				Assert.NotEqual(g.Player1, g.IdEntityDic[block.Target].Controller));
			Assert.All(generated, entity => Assert.Equal(CardClass.MAGE, Cards.FromId(entity.Name).Class));
			int spent = 0;
			int overshoot = 0;
			foreach (PowerHistoryEntity entity in generated)
			{
				int cost = Cards.FromId(entity.Name).Cost;
				if (spent < 20 && spent + cost > 20)
					overshoot++;
				spent += cost;
			}
			Assert.True(spent >= 20);
			Assert.InRange(overshoot, 0, 1);
		}

		[Fact]
		public void Bless_SetsAttackAfterAddingHealth()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Minion target = CardPlayTestHelper.Board(g.Player1, "CS2_168");
			CardPlayTestHelper.PlayFromHand(g, "AV_329", target);
			Assert.Equal(target.Card.Health + 2, target.Health);
			Assert.Equal(target.Health, target.AttackDamage);
		}

		[Fact]
		public void TemplarCaptain_SummonsDefenderAfterAttacking()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Minion captain = (Minion)CardPlayTestHelper.PlayFromHand(g, "AV_339");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.Attack(g, captain, enemy);
			Minion defender = Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "AV_342t");
			Assert.Equal(5, defender.AttackDamage);
			Assert.Equal(5, defender.Health);
			Assert.Equal(1, defender[GameTag.TAUNT]);
		}

		[Fact]
		public void CavalryHorn_DeathrattleSummonsLowestCostMinionInHand()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.Hand(g, "CS2_168");
			CardPlayTestHelper.Hand(g, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "AV_341");
			CardPlayTestHelper.PlayFromHand(g, "CS2_106");
			Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "CS2_168");
		}

		[Fact]
		public void Saidan_DoublesStatsGainedWhereverItIs()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.PALADIN);
			Minion handSaidan = (Minion)CardPlayTestHelper.Hand(g, "AV_345");
			Minion deckSaidan = (Minion)CardPlayTestHelper.Deck(g.Player1, "AV_345").Single();
			Minion boardSaidan = CardPlayTestHelper.Board(g.Player1, "AV_345");
			int handAttack = handSaidan.AttackDamage;
			int handHealth = handSaidan.Health;
			int deckAttack = deckSaidan.AttackDamage;
			int deckHealth = deckSaidan.Health;
			int boardAttack = boardSaidan.AttackDamage;
			int boardHealth = boardSaidan.Health;
			CardPlayTestHelper.PlayFromHand(g, "VAC_408");
			int choice = Array.FindIndex(CardPlayTestHelper.ChoiceCards(g), card => card.Id == "AV_345");
			Assert.True(choice >= 0, "Birdwatching did not offer Saidan from the deck");
			CardPlayTestHelper.Pick(g, choice);
			Assert.Equal(handAttack + 4, handSaidan.AttackDamage);
			Assert.Equal(handHealth + 2, handSaidan.Health);
			Assert.Equal(deckAttack + 4, deckSaidan.AttackDamage);
			Assert.Equal(deckHealth + 2, deckSaidan.Health);
			Assert.Equal(boardAttack + 4, boardSaidan.AttackDamage);
			Assert.Equal(boardHealth + 2, boardSaidan.Health);
		}

		[Fact]
		public void SnowfallGraveyard_DoublesDeathrattleForThreeTurns()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "AV_400");
			Minion wing = (Minion)CardPlayTestHelper.PlayFromHand(g, "YOG_506");
			FixtureGameBuilder.Kill(g, wing);
			Assert.Equal(2, CardPlayTestHelper.Count(g.Player1.BoardZone, "YOG_506t"));
		}

		[Fact]
		public void SnowfallGraveyard_ExpiresAfterThreeOwnerTurns()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "AV_400");
			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PassRound(g);
			Minion wing = (Minion)CardPlayTestHelper.PlayFromHand(g, "YOG_506");
			FixtureGameBuilder.Kill(g, wing);
			Assert.Equal(1, CardPlayTestHelper.Count(g.Player1.BoardZone, "YOG_506t"));
		}

		[Fact]
		public void StormpikeQuartermaster_BuffsRandomMinionInHandAfterSpell()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.MAGE);
			Minion held = (Minion)CardPlayTestHelper.Hand(g, "CS2_168");
			int attack = held.AttackDamage;
			int health = held.Health;
			CardPlayTestHelper.PlayFromHand(g, "AV_401");
			CardPlayTestHelper.PlayFromHand(g, "CS2_029", g.Player2.Hero);
			Assert.Equal(attack + 1, held.AttackDamage);
			Assert.Equal(health + 1, held.Health);
		}

		[Fact]
		public void ChainLightning_UsesRankThreeAtTenMana()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			Minion target = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Minion adjacent = CardPlayTestHelper.Board(g.Player2, "CS2_168");
			CardPlayTestHelper.PlayFromHand(g, "BAR_044", target);
			Assert.Equal(4, target.Damage);
			Assert.Equal(4, adjacent.Damage);
		}

		[Fact]
		public void AridStormer_GainsRushAndWindfuryAfterElementalLastTurn()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.PlayFromHand(g, "CS2_033");
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.EndTurn(g);
			Minion stormer = (Minion)CardPlayTestHelper.PlayFromHand(g, "BAR_045");
			Assert.Equal(1, stormer[GameTag.RUSH]);
			Assert.Equal(1, stormer[GameTag.WINDFURY]);
		}

		[Fact]
		public void RatchetPrivateer_BuffsTheEquippedWeapon()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(g, "CS2_106");
			int attack = g.Player1.Hero.Weapon.AttackDamage;
			CardPlayTestHelper.PlayFromHand(g, "BAR_061");
			Assert.Equal(attack + 1, g.Player1.Hero.Weapon.AttackDamage);
		}

		[Fact]
		public void FieldContact_DrawsAfterBattlecry()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Deck(g.Player1, "CS2_168");
			CardPlayTestHelper.PlayFromHand(g, "BAR_317");
			CardPlayTestHelper.PlayFromHand(g, "AV_136");
			Assert.Equal(0, g.Player1.DeckZone.Count);
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == "CS2_168");
		}

		[Fact]
		public void Razorboar_DeathrattleSummonsCheapDeathrattleFromHand()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Hand(g, "BAR_325");
			Minion boar = (Minion)CardPlayTestHelper.PlayFromHand(g, "BAR_325");
			FixtureGameBuilder.Kill(g, boar);
			Assert.Single(g.Player1.BoardZone, m => m.Card.Id == "BAR_325");
		}

		[Fact]
		public void DeathSpeakerBlackthorn_SummonsThreeDeathrattleMinionsFromDeck()
		{
			Game g = CardPlayTestHelper.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.Deck(g.Player1, "BAR_325", "BAR_325", "BAR_325");
			CardPlayTestHelper.PlayFromHand(g, "BAR_329");
			Assert.Equal(3, CardPlayTestHelper.Count(g.Player1.BoardZone, "BAR_325"));
		}
	}
}
