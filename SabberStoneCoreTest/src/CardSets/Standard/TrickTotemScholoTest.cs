// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class TrickTotemScholoTest
	{
		[Fact]
		public void TrickTotem_SCH_537_CastsAThreeCostOrLessSpellAtTurnEnd()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			IPlayable totemCard = CardPlayTestHelper.Hand(game, "SCH_537");
			Assert.Equal(2, totemCard.Cost);
			CardPlayTestHelper.Play(game, totemCard);
			Assert.Equal(8, game.Player1.RemainingMana);
			CardPlayTestHelper.Board(game.Player2, "CS2_182");
			int lastId = game.IdEntityDic.Values.Max(p => p.Id);
			int resolvedSpells = game.Player1[(GameTag)90934];

			CardPlayTestHelper.EndTurn(game);

			Assert.Equal(resolvedSpells + 1, game.Player1[(GameTag)90934]);
			Assert.Contains(FixtureGameBuilder.CreatedAfter(game, lastId, game.Player1).OfType<Spell>(), spell =>
				spell.Card.Cost <= 3 && ReferenceEquals(spell.Zone, game.Player1.GraveyardZone));
		}

		[Fact]
		public void ProfessorSlate_SCH_539_PoisonsOnlyItsControllersSpellDamageToMinions()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion slate = FixtureGameBuilder.PlayMinion(game, "SCH_539");
			Assert.Equal(3, slate.Card.Cost);
			Assert.Equal(7, game.Player1.RemainingMana);
			Minion poisoned = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			poisoned.Health = 20;

			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			Assert.Equal(4, fireball.Cost);
			CardPlayTestHelper.Play(game, fireball, poisoned);

			Assert.Same(game.Player2.GraveyardZone, poisoned.Zone);
			Assert.Equal(3, game.Player1.RemainingMana);

			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			Assert.Equal(2, frostbolt.Cost);
			CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);

			Assert.Equal(27, game.Player2.Hero.Health);
			Assert.Equal(1, game.Player1.RemainingMana);
		}

		[Fact]
		public void ProfessorSlate_SCH_539_DoesNotPoisonDivineShieldOrMinionDamage()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			FixtureGameBuilder.PlayMinion(game, "SCH_539");
			Minion shielded = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			shielded.Health = 20;
			shielded.HasDivineShield = true;
			Minion nonSpellTarget = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			nonSpellTarget.Health = 20;
			Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");

			IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");
			Assert.Equal(2, frostbolt.Cost);
			CardPlayTestHelper.Play(game, frostbolt, shielded);
			Assert.False(shielded.HasDivineShield);
			Assert.Equal(20, shielded.Health);
			Assert.Same(game.Player2.BoardZone, shielded.Zone);

			CardPlayTestHelper.Attack(game, attacker, nonSpellTarget);
			Assert.Equal(16, nonSpellTarget.Health);
			Assert.Same(game.Player2.BoardZone, nonSpellTarget.Zone);
		}

		[Fact]
		public void ProfessorSlate_SCH_539_SilenceInACloneDoesNotChangeTheOriginal()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST);
			Minion slate = FixtureGameBuilder.PlayMinion(game, "SCH_539");
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			target.Health = 20;

			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloneSlate = (Minion)clone.IdEntityDic[slate.Id];
			Minion cloneTarget = (Minion)clone.IdEntityDic[target.Id];
			cloneSlate.IsSilenced = true;
			CardPlayTestHelper.PlayFromHand(clone, "CS2_029", cloneTarget);

			Assert.Equal(14, cloneTarget.Health);
			Assert.Same(clone.Player2.BoardZone, cloneTarget.Zone);
			Assert.Equal(20, target.Health);

			CardPlayTestHelper.PlayFromHand(game, "CS2_029", target);
			Assert.Same(game.Player2.GraveyardZone, target.Zone);
		}

		[Fact]
		public void LakeThresher_SCH_605_CleavesBothNeighborsWhenAttacking()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion center = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion thresher = FixtureGameBuilder.PlayMinion(game, "SCH_605");
			Assert.Equal(5, thresher.Card.Cost);
			Assert.Equal(5, game.Player1.RemainingMana);
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Attack(game, thresher, center);

			Assert.Equal(1, left.Health);
			Assert.Equal(1, center.Health);
			Assert.Equal(1, right.Health);
			Assert.Equal(2, thresher.Health);
		}

		[Fact]
		public void LakeThresher_SCH_605_SilenceDisablesTheCleave()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion left = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion center = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion right = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			Minion thresher = FixtureGameBuilder.PlayMinion(game, "SCH_605");
			thresher.IsSilenced = true;
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Attack(game, thresher, center);

			Assert.Equal(5, left.Health);
			Assert.Equal(1, center.Health);
			Assert.Equal(5, right.Health);
			Assert.Equal(2, thresher.Health);
		}

		[Fact]
		public void ShandoWildclaw_SCH_607_TransformsIntoAFriendlyBeast()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			Minion otherFriendlyBeast = CardPlayTestHelper.Board(game.Player1, "CS2_171");
			Minion friendlyBeast = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			Minion enemyBeast = CardPlayTestHelper.Board(game.Player2, "EX1_534");
			IPlayable shandoCard = CardPlayTestHelper.Hand(game, "SCH_607");
			Assert.Equal(3, shandoCard.Cost);
			CardPlayTestHelper.Play(game, shandoCard, friendlyBeast, ChoiceIndex("SCH_607", "SCH_607a"));
			Minion shando = (Minion)shandoCard;

			Assert.Equal(7, game.Player1.RemainingMana);
			Assert.True(shando.Card.IsRace(Race.BEAST));
			Assert.Equal(2, shando.AttackDamage);
			Assert.Equal(3, shando.Health);
			Assert.Equal(1, otherFriendlyBeast.AttackDamage);
			Assert.Equal(1, otherFriendlyBeast.Health);
			Assert.Equal(7, enemyBeast.AttackDamage);
			Assert.Equal(5, enemyBeast.Health);
		}

		[Fact]
		public void ShandoWildclaw_SCH_607_BuffsOnlyBeastsInItsOwnersDeck()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_171", "CS2_182");
			Minion beast = game.Player1.DeckZone.OfType<Minion>().Single(m => m.Card.Id == "CS2_171");
			Minion nonBeast = game.Player1.DeckZone.OfType<Minion>().Single(m => m.Card.Id == "CS2_182");
			IPlayable shandoCard = CardPlayTestHelper.Hand(game, "SCH_607");
			Assert.Equal(3, shandoCard.Cost);
			CardPlayTestHelper.Play(game, shandoCard, chooseOne: ChoiceIndex("SCH_607", "SCH_607b"));

			Assert.Equal(7, game.Player1.RemainingMana);
			Assert.Equal(2, beast.AttackDamage);
			Assert.Equal(2, beast.Health);
			Assert.Equal(4, nonBeast.AttackDamage);
			Assert.Equal(5, nonBeast.Health);
		}

		[Fact]
		public void RunicCarvings_SCH_612_NormalChoiceSummonsFourNonRushTotemsWithoutOverload()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			IPlayable carvings = CardPlayTestHelper.Hand(game, "SCH_612");
			Assert.Equal(6, carvings.Cost);
			CardPlayTestHelper.Play(game, carvings, chooseOne: ChoiceIndex("SCH_612", "SCH_612a"));

			Minion[] tokens = game.Player1.BoardZone.Where(m => m.Card.Id == "SCH_612t").ToArray();
			Assert.Equal(4, tokens.Length);
			Assert.All(tokens, token =>
			{
				Assert.Equal(2, token.AttackDamage);
				Assert.Equal(2, token.Health);
				Assert.False(token.IsRush);
			});
			Assert.Equal(4, game.Player1.RemainingMana);
			Assert.Equal(0, game.Player1.OverloadOwed);
		}

		[Fact]
		public void RunicCarvings_SCH_612_RushChoiceSummonsRushAndOwesTwoOverload()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable carvings = CardPlayTestHelper.Hand(game, "SCH_612");
			Assert.Equal(6, carvings.Cost);
			CardPlayTestHelper.Play(game, carvings, chooseOne: ChoiceIndex("SCH_612", "SCH_612b"));

			Minion[] tokens = game.Player1.BoardZone.Where(m => m.Card.Id == "SCH_612t").ToArray();
			Assert.Equal(4, tokens.Length);
			Assert.All(tokens, token =>
			{
				Assert.Equal(2, token.AttackDamage);
				Assert.Equal(2, token.Health);
				Assert.True(token.IsRush);
			});
			Assert.Equal(4, game.Player1.RemainingMana);
			Assert.Equal(2, game.Player1.OverloadOwed);
			Assert.DoesNotContain(game.CurrentPlayer.Options(), o =>
				o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(o.Source, tokens[0]) && ReferenceEquals(o.Target, game.Player2.Hero));

			CardPlayTestHelper.Attack(game, tokens[0], target);

			Assert.Equal(3, target.Health);
			Assert.Same(game.Player1.GraveyardZone, tokens[0].Zone);
		}

		[Fact]
		public void RunicCarvings_SCH_612_FandralGetsBothChoicesAndStillOwesOverload()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "OG_044");
			IPlayable carvings = CardPlayTestHelper.Hand(game, "SCH_612");
			Assert.Equal(6, carvings.Cost);
			CardPlayTestHelper.Play(game, carvings);

			Minion[] tokens = game.Player1.BoardZone.Where(m => m.Card.Id == "SCH_612t").ToArray();
			Assert.Equal(6, tokens.Length);
			Assert.Equal(2, tokens.Count(token => token.IsRush));
			Assert.Equal(4, tokens.Count(token => !token.IsRush));
			Assert.All(tokens, token =>
			{
				Assert.Equal(2, token.AttackDamage);
				Assert.Equal(2, token.Health);
			});
			Assert.Equal(2, game.Player1.OverloadOwed);
		}

		[Fact]
		public void Groundskeeper_SCH_613_HealsFiveOnlyWithASpellCostingFiveOrMoreInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			game.Player1.Hero.Health = 20;
			Minion healTarget = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			healTarget.Damage = 5;
			IPlayable blizzard = CardPlayTestHelper.Hand(game, "CS2_028");
			Assert.Equal(6, blizzard.Cost);
			IPlayable groundskeeperCard = CardPlayTestHelper.Hand(game, "SCH_613");
			Assert.Equal(4, groundskeeperCard.Cost);
			CardPlayTestHelper.Play(game, groundskeeperCard, healTarget);
			Minion groundskeeper = (Minion)groundskeeperCard;

			Assert.Equal(7, healTarget.Health);
			Assert.Equal(20, game.Player1.Hero.Health);
			Assert.Equal(4, groundskeeper.AttackDamage);
			Assert.Equal(5, groundskeeper.Health);
			Assert.True(groundskeeper.HasTaunt);
			Assert.Equal(6, game.Player1.RemainingMana);

			Game noExpensiveSpell = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			noExpensiveSpell.Player1.Hero.Health = 20;
			IPlayable fireball = CardPlayTestHelper.Hand(noExpensiveSpell, "CS2_029");
			Assert.Equal(4, fireball.Cost);
			IPlayable inactive = CardPlayTestHelper.Hand(noExpensiveSpell, "SCH_613");
			Assert.Null(CardPlayTestHelper.PlayOption(noExpensiveSpell, inactive, noExpensiveSpell.Player1.Hero));
			CardPlayTestHelper.Play(noExpensiveSpell, inactive);
			Minion unsupported = (Minion)inactive;

			Assert.Equal(20, noExpensiveSpell.Player1.Hero.Health);
			Assert.Equal(4, unsupported.AttackDamage);
			Assert.Equal(5, unsupported.Health);
			Assert.True(unsupported.HasTaunt);
			Assert.Equal(6, noExpensiveSpell.Player1.RemainingMana);
		}

		[Fact]
		public void BloodHerald_SCH_618_GainsOneOneOnlyForFriendlyDeathsWhileInHand()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER, CardClass.MAGE);
			IPlayable heraldCard = CardPlayTestHelper.Hand(game, "SCH_618");
			Assert.Equal(5, heraldCard.Cost);
			Minion herald = (Minion)heraldCard;
			Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

			FixtureGameBuilder.Kill(game, enemy);

			Assert.Equal(1, herald.AttackDamage);
			Assert.Equal(1, herald.Health);

			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));
			Assert.Equal(2, herald.AttackDamage);
			Assert.Equal(2, herald.Health);
			CardPlayTestHelper.Play(game, heraldCard);
			Assert.Equal(3, game.Player1.RemainingMana);

			FixtureGameBuilder.Kill(game, CardPlayTestHelper.Board(game.Player1, "CS2_182"));

			Assert.Equal(2, herald.AttackDamage);
			Assert.Equal(2, herald.Health);
		}

		private static int ChoiceIndex(string parentId, string optionId)
		{
			Card parent = Cards.FromId(parentId);
			string[] options = parent.Entourage;
			if (options == null || options.Length != 2)
				options = new[] { parentId + "a", parentId + "b" };
			Assert.Contains(optionId, options);
			return Array.IndexOf(options, optionId) + 1;
		}
	}
}
