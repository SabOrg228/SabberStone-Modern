// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Public-path checks for the Lich King snapshot rows: Controller.Options(),
	/// a legal PlayerTask, Game.Process(), then exact observable state.
	/// </summary>
	public class LichTest
	{
		[Fact]
		public void BlazingPower_RLK605_AppliesBaseBuffWithoutDamagedCharacters()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			IPlayable spell = CardPlayTestHelper.Hand(game, "RLK_605");

			CardPlayTestHelper.Play(game, spell, target);

			Assert.Equal(5, target.AttackDamage);
			Assert.Equal(6, target.Health);
		}

		[Fact]
		public void BlazingPower_RLK605_RepeatsForEachDamagedFriendlyCharacter()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.PRIEST);
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			Minion damaged = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			damaged.Damage = 1;
			game.Player1.Hero.Damage = 2;
			IPlayable spell = CardPlayTestHelper.Hand(game, "RLK_605");

			CardPlayTestHelper.Play(game, spell, target);

			Assert.Equal(7, target.AttackDamage);
			Assert.Equal(8, target.Health);
		}

		[Fact]
		public void UnendingSwarm_RLK652_ResurrectsAllDeadMinionsCostingTwoOrLess()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			Minion first = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion second = CardPlayTestHelper.Board(game.Player1, "CS2_231");
			Minion expensive = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			FixtureGameBuilder.Kill(game, first);
			FixtureGameBuilder.Kill(game, second);
			FixtureGameBuilder.Kill(game, expensive);

			CardPlayTestHelper.PlayFromHand(game, "RLK_652");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_231"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_182"));
		}

		[Fact]
		public void Underking_RLK657_GainsArmorOnBattlecryAndDeathrattle()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			Minion underking = FixtureGameBuilder.PlayMinion(game, "RLK_657");
			Assert.Equal(6, game.Player1.Hero.Armor);

			FixtureGameBuilder.Kill(game, underking);

			Assert.Equal(12, game.Player1.Hero.Armor);
		}

		[Fact]
		public void ElderNadox_RLK658_DestroysFriendlyUndeadAndSharesItsAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			Minion undead = CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062");
			IPlayable nadox = CardPlayTestHelper.Hand(game, "RLK_658");

			CardPlayTestHelper.Play(game, nadox, undead);

			Assert.IsType<GraveyardZone>(undead.Zone);
			Assert.Equal(6, ((Minion)nadox).AttackDamage);
		}

		[Fact]
		public void AnubRekhan_RLK659_UsesArmorForTheNextMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.PRIEST);
			CardPlayTestHelper.PlayFromHand(game, "RLK_659");
			IPlayable minion = CardPlayTestHelper.Hand(game, "CS2_182");

			Assert.True(minion.IsPlayableByPlayer);
			CardPlayTestHelper.Play(game, minion);

			Assert.Equal(2, game.Player1.RemainingMana);
			Assert.Equal(1, game.Player1.Hero.Armor);
		}

		[Fact]
		public void SanctumSpellbender_RLK677_RedirectsOpponentSpellTarget()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.MAGE);
			Minion spellbender = CardPlayTestHelper.Board(game.Player1, "RLK_677");
			Minion original = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.EndTurn(game);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);

			CardPlayTestHelper.Play(game, fireball, original);

			Assert.Equal(6, spellbender.Damage);
			Assert.Equal(0, original.Damage);
		}

		[Fact]
		public void Breakdance_RedirectedBySanctumSpellbender_ReturnsItToItsControllersHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.ROGUE);
			Minion spellbender = CardPlayTestHelper.Board(game.Player1, "RLK_677");
			CardPlayTestHelper.EndTurn(game);
			Minion original = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable breakdance = CardPlayTestHelper.Hand(game, "ETC_076", game.Player2);

			CardPlayTestHelper.Play(game, breakdance, original);

			Assert.Same(game.Player1.HandZone, spellbender.Zone);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Same(game.Player2.BoardZone, original.Zone);
			Minion dancer = Assert.Single(game.Player2.BoardZone, minion => minion.Card.Id == "ETC_076t");
			Assert.Equal((3, 6), (dancer.AttackDamage, dancer.Health));
			Assert.True(dancer.IsRush);
		}

		[Fact]
		public void Bonecaller_RLK813_ResurrectsFriendlyUndeadFromGraveyard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion bonecaller = FixtureGameBuilder.PlayMinion(game, "RLK_813");
			Minion undead = CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062");
			FixtureGameBuilder.Kill(game, undead);

			FixtureGameBuilder.Kill(game, bonecaller);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CORE_RLK_062"));
		}

		[Fact]
		public void EversongPortal_RLK819_SpellDamageAddsAnAdditionalLynx()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "CS2_142");

			CardPlayTestHelper.PlayFromHand(game, "RLK_819");

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_819t"));
		}

		[Fact]
		public void ScourgeTamer_RLK821_CompletesNativeZombeastChoices()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "RLK_821");
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(ChoiceAction.BUILDABEAST, game.Player1.Choice.ChoiceAction);

			CardPlayTestHelper.Pick(game);
			Assert.NotNull(game.Player1.Choice);
			CardPlayTestHelper.Pick(game);

			Assert.Contains(game.Player1.HandZone, p => p.Card.Name == "Zombeast");
		}

		[Fact]
		public void HauntingNightmare_RLK822_HauntsAHandCardAndSummonsSoldier()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion nightmare = FixtureGameBuilder.PlayMinion(game, "RLK_822");
			IPlayable haunted = CardPlayTestHelper.Hand(game, "CS2_182");
			FixtureGameBuilder.Kill(game, nightmare);

			Assert.Contains(haunted.AppliedEnchantments, e => e.Card.Id == "RLK_822e2");
			CardPlayTestHelper.Play(game, haunted);

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_822t"));
		}

		[Fact]
		public void ArmsDealer_RLK824_BuffsSummonedUndead()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "RLK_824");
			Minion undead = (Minion)CardPlayTestHelper.Hand(game, "CORE_RLK_062");

			CardPlayTestHelper.Play(game, undead);

			Assert.Equal(2, undead.AttackDamage);
		}

		[Fact]
		public void Shockspitter_RLK825_DealsBaseDamageToAnEnemy()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable shockspitter = CardPlayTestHelper.Hand(game, "RLK_825");

			CardPlayTestHelper.Play(game, shockspitter, enemy);

			Assert.Equal(1, enemy.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Shockspitter_RLK825_AddsOneDamagePerPreviousHeroAttack()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);

			IPlayable shockspitter = CardPlayTestHelper.Hand(game, "RLK_825");
			CardPlayTestHelper.Play(game, shockspitter, game.Player2.Hero);

			Assert.Equal(1, game.Player1.NumHeroAttacksThisGame);
			Assert.Equal(5, game.Player2.Hero.Damage);
		}

		[Fact]
		public void SilvermoonFarstrider_RLK826_BuffsArcaneSpellsInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			IPlayable arcane = CardPlayTestHelper.Hand(game, "CS2_023");

			FixtureGameBuilder.PlayMinion(game, "RLK_826");

			Assert.Equal(1, arcane[GameTag.SPELLPOWER]);
		}

		[Fact]
		public void KeeneyeSpotter_RLK827_SetsAttackedEnemyMinionHealthToOne()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "RLK_827");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "CS2_106");

			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);

			Assert.IsType<GraveyardZone>(enemy.Zone);
		}

		[Fact]
		public void HighCultistBasaleph_RLK832_ResurrectsUndeadAfterDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion oldUndead = CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062");
			FixtureGameBuilder.Kill(game, oldUndead);
			CardPlayTestHelper.PassRound(game);
			Minion recentUndead = CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062");
			FixtureGameBuilder.Kill(game, recentUndead);

			FixtureGameBuilder.PlayMinion(game, "RLK_832");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "CORE_RLK_062"));
		}

		[Fact]
		public void FromDeOtherSide_RLK911_CopiesHandMinionsAttacksAndDestroysCopies()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "CS2_182");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_231");

			CardPlayTestHelper.PlayFromHand(game, "RLK_911");

			Assert.IsType<GraveyardZone>(enemy.Zone);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_182"));
		}

		[Fact]
		public void ScourgeTroll_RLK912_TriggersAnAttachedDeathrattleTwice()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			Minion troll = FixtureGameBuilder.PlayMinion(game, "RLK_912");
			IPlayable deathrattle = CardPlayTestHelper.Hand(game, "RLK_867");
			CardPlayTestHelper.Play(game, deathrattle, troll);

			FixtureGameBuilder.Kill(game, troll);

			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_018t"));
		}

		[Fact]
		public void DaringDrake_RLK916_BuffsItselfWhileHoldingADragon()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			CardPlayTestHelper.Hand(game, "EX1_561");

			Minion drake = FixtureGameBuilder.PlayMinion(game, "RLK_916");

			Assert.Equal(5, drake.AttackDamage);
			Assert.Equal(5, drake.Health);
		}

		[Fact]
		public void BloodCrusader_RLK927_MakesNextPaladinMinionCostHealth()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			FixtureGameBuilder.PlayMinion(game, "RLK_927");
			IPlayable paladin = CardPlayTestHelper.Hand(game, "EX1_383");

			Assert.True(paladin.CostsHealth);
			CardPlayTestHelper.Play(game, paladin);

			Assert.Equal(8, game.Player1.Hero.Damage);
			Assert.Equal(4, game.Player1.RemainingMana);
		}

		[Fact]
		public void TranslocationInstructor_RLK950_SwapsEnemyMinionWithItsDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player2, "CS2_182", "CS2_029");
			Minion selected = CardPlayTestHelper.Board(game.Player2, "CORE_RLK_062");
			selected.AttackDamage = 5;
			IPlayable instructor = CardPlayTestHelper.Hand(game, "RLK_950");

			CardPlayTestHelper.Play(game, instructor, selected);

			Assert.Same(game.Player2.DeckZone, selected.Zone);
			Assert.Equal(selected.Card.ATK, selected.AttackDamage);
			Assert.Equal("CS2_029", game.Player2.DeckZone.TopCard.Card.Id);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player2.BoardZone, "CS2_182"));
			Assert.Contains(game.Player2.DeckZone, p => p.Card.Id == "CORE_RLK_062");
		}

		[Fact]
		public void NerubianFlyer_RLK956_SummonsAfterFriendlyUndeadDeath()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			Minion undead = CardPlayTestHelper.Board(game.Player1, "CORE_RLK_062");
			FixtureGameBuilder.Kill(game, undead);

			FixtureGameBuilder.PlayMinion(game, "RLK_956");

			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_956t"));
		}
	}
}
