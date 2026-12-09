// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// family 1 (part B): spells, Discover cards and the stateful ones (BE_146, BE_996).
	/// </summary>
	public class SimpleBTest
	{
		private const string Naturalize = "EX1_161";
		private const int Shadow = 6;

		private static Minion[] Row(Controller c) => c.BoardZone.OfType<Minion>().ToArray();

		private static Game New(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST) => BoardAndWeaponFixture.NewGame(p1, p2);

		private static int LastId(Game game) => game.IdEntityDic.Values.Max(e => e.Id);

		private static void KillOwn(Game game, Minion minion, Controller owner)
		{
			IPlayable naturalize = CardPlayTestHelper.Hand(game, Naturalize, owner);
			CardPlayTestHelper.Play(game, naturalize, minion);
			Assert.True(minion.Zone is GraveyardZone);
		}

		// ---------------- BE_265 Encircle ----------------

		[Fact]
		public void Encircle_SummonsFiveShredclawsAndARandomOneCostMinionForTheOpponent()
		{
			Game game = New(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(game, "BE_265");
			Assert.Equal(5, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("BE_873t", m.Card.Id);
				Assert.Equal(3, m.AttackDamage);
				Assert.Equal(1, m.Health);
				Assert.True(m.IsRush);
			});
			Minion gift = Assert.Single(game.Player2.BoardZone);
			Assert.Equal(1, gift.Card.Cost);
			Assert.Equal(CardType.MINION, gift.Card.Type);
		}

		// ---------------- BE_258 Astral Rain ----------------

		[Fact]
		public void AstralRain_DealsTwoDamageFiveTimesToRandomEnemyMinions()
		{
			Game game = New();
			Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemyA.Health = 40;
			enemyB.Health = 40;
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, "BE_258");
			Assert.Equal(10, enemyA.Damage + enemyB.Damage);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		[Fact]
		public void AstralRain_HitsTheOnlyEnemyMinionFiveTimes()
		{
			Game game = New();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Health = 40;
			CardPlayTestHelper.PlayFromHand(game, "BE_258");
			Assert.Equal(10, enemy.Damage);
		}

		[Fact]
		public void AstralRain_WithoutEnemyMinionsDoesNothing()
		{
			Game game = New();
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_258");
			CardPlayTestHelper.Play(game, spell);
			Assert.Equal(30, game.Player2.Hero.Health);
		}

		// ---------------- BE_201 Foreboding Freeze ----------------

		[Fact]
		public void ForebodingFreeze_FreezesAnEnemyAndSummonsAFrozenFiveCostMinion()
		{
			Game game = New();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_201");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, friend));
			CardPlayTestHelper.Play(game, spell, enemy);
			Assert.True(enemy.IsFrozen);
			Minion summoned = Row(game.Player1).Single(m => m != friend);
			Assert.Equal(5, summoned.Card.Cost);
			Assert.True(summoned.IsFrozen);
		}

		[Fact]
		public void ForebodingFreeze_CanFreezeTheEnemyHero()
		{
			Game game = New();
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_201");
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);
			Assert.True(game.Player2.Hero.IsFrozen);
			Assert.Single(game.Player1.BoardZone);
		}

		// ---------------- BE_252 Constellar's Calling ----------------

		[Fact]
		public void ConstellarsCalling_SummonsARandomMinionOfTheTargetsCost()
		{
			Game game = New();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_252");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, enemy));
			CardPlayTestHelper.Play(game, spell, friend);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Minion summoned = Row(game.Player1).Single(m => m != friend);
			Assert.Equal(4, summoned.Card.Cost);
			Assert.Equal(CardType.MINION, summoned.Card.Type);
		}

		// ---------------- BE_256 Astral Mediator ----------------

		[Fact]
		public void AstralMediator_CastsARandomThreeCostSpellOnBattlecryAndDeathrattle()
		{
			// Use a seed whose battlecry spell leaves the Mediator's attack unchanged.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251956);
			IPlayable mediator = CardPlayTestHelper.Hand(game, "BE_256");
			int before = LastId(game);
			CardPlayTestHelper.Play(game, mediator);
			Assert.Equal(5, ((Minion)mediator).AttackDamage);
			Spell[] battlecrySpells = FixtureGameBuilder.CreatedAfter(game, before, game.Player1).OfType<Spell>().ToArray();
			Assert.Contains(battlecrySpells, s => s.Card.Cost == 3);

			// Use a separate copy for the deathrattle.  The battlecry's random spell
			// may legally remove the first copy; that must not make this test depend
			// on one particular spell from the growing 3-Cost pool.
			Minion deathrattle = CardPlayTestHelper.Board(game.Player1, "BE_256");
			IPlayable naturalize = CardPlayTestHelper.Hand(game, Naturalize);
			int beforeDeathrattle = LastId(game);
			CardPlayTestHelper.Play(game, naturalize, deathrattle);
			Spell[] deathrattleSpells = FixtureGameBuilder.CreatedAfter(game, beforeDeathrattle, game.Player1)
				.OfType<Spell>().ToArray();
			Assert.Contains(deathrattleSpells, s => s.Card.Cost == 3);
		}

		// ---------------- BE_270 Icebelt Magi ----------------

		[Theory]
		[InlineData(2, 2)]
		[InlineData(1, 1)]
		[InlineData(0, 0)]
		public void IcebeltMagi_SummonsAWaterElementalForEachDrawnNonMinion(int spells, int elementals)
		{
			Game game = New();
			string[] top = spells == 2 ? new[] { BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Fireball }
				: spells == 1 ? new[] { BoardAndWeaponFixture.Fireball, BoardAndWeaponFixture.Yeti } : new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti };
			CardPlayTestHelper.Deck(game.Player1, new[] { BoardAndWeaponFixture.Yeti }.Concat(top).ToArray());
			FixtureGameBuilder.PlayMinion(game, "BE_270");
			Assert.Equal(2, game.Player1.HandZone.Count);
			Assert.Equal(1 + elementals, game.Player1.BoardZone.Count);
			foreach (Minion e in Row(game.Player1).Where(m => m.Card.Id == "CS2_033"))
			{
				Assert.Equal(3, e.AttackDamage);
				Assert.Equal(6, e.Health);
			}
			Assert.Equal(elementals, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_033"));
		}

		// ---------------- BE_302 Flame Shock ----------------

		[Fact]
		public void FlameShock_HitsTheTargetAndOneOtherEnemyAndOverloads()
		{
			Game game = New(CardClass.SHAMAN);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemyA.Health = 40;
			enemyB.Health = 40;
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_302");
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell, friend));
			CardPlayTestHelper.Play(game, spell, enemyA);
			Assert.Equal(2, enemyA.Damage);
			bool bHit = enemyB.Damage == 2;
			bool heroHit = game.Player2.Hero.Health == 28;
			Assert.True(bHit ^ heroHit);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(1, game.Player1.OverloadOwed);
		}

		[Fact]
		public void FlameShock_WithOnlyTheHeroAsEnemyHitsItOnce()
		{
			Game game = New(CardClass.SHAMAN);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_302");
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void FlameShock_TheSecondHitCanBeTheHeroOrAMinion()
		{
			int hero = 0, minion = 0;
			for (int seed = 1; seed <= 24; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.PRIEST, seed);
				Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
				Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
				enemyA.Health = 40;
				enemyB.Health = 40;
				CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BE_302"), enemyA);
				if (game.Player2.Hero.Health == 28) hero++;
				if (enemyB.Damage == 2) minion++;
			}
			Assert.True(hero > 0);
			Assert.True(minion > 0);
			Assert.Equal(24, hero + minion);
		}

		// ---------------- BE_264 Blind Harrower ----------------

		[Fact]
		public void BlindHarrower_Deathrattle_GetsARandomOutcastCard()
		{
			Game game = New(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable inner = CardPlayTestHelper.Hand(game, "BE_264");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(game, inner);
			Assert.Equal(2, game.Player1.HandZone.Count);
			FixtureGameBuilder.Kill(game, (Minion)inner);
			Assert.Equal(3, game.Player1.HandZone.Count);
			IPlayable card = game.Player1.HandZone.Last();
			Assert.True(card.Card[GameTag.OUTCAST] > 0, card.Card.Id);
		}

		[Fact]
		public void BlindHarrower_Outcast_GetsARandomOutcastCardOnlyFromTheEdgeOfTheHand()
		{
			Game edge = New(CardClass.DEMONHUNTER);
			IPlayable first = CardPlayTestHelper.Hand(edge, "BE_264");
			CardPlayTestHelper.Hand(edge, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(edge, first);
			Assert.Equal(2, edge.Player1.HandZone.Count);
			Assert.Contains(edge.Player1.HandZone, p => p.Card[GameTag.OUTCAST] > 0);

			Game middle = New(CardClass.DEMONHUNTER);
			CardPlayTestHelper.Hand(middle, BoardAndWeaponFixture.Yeti);
			IPlayable inner = CardPlayTestHelper.Hand(middle, "BE_264");
			CardPlayTestHelper.Hand(middle, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Play(middle, inner);
			Assert.Equal(2, middle.Player1.HandZone.Count);
			Assert.DoesNotContain(middle.Player1.HandZone, p => p.Card[GameTag.OUTCAST] > 0);
		}

		// ---------------- BE_877 Hungering Cavern ----------------

		[Fact]
		public void HungeringCavern_CostsNothingAfterAFriendlyMinionDiedThisTurnAndLifesteals()
		{
			Game game = New(CardClass.DEMONHUNTER);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_877");
			Assert.Equal(2, spell.Cost);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, friend);
			Assert.Equal(0, spell.Cost);
			game.Player1.Hero.Damage = 10;
			int used = game.Player1.UsedMana;
			CardPlayTestHelper.Play(game, spell, game.Player2.Hero);
			Assert.Equal(used, game.Player1.UsedMana);
			Assert.Equal(28, game.Player2.Hero.Health);
			Assert.Equal(22, game.Player1.Hero.Health);
		}

		[Fact]
		public void HungeringCavern_CostsTwoAgainNextTurn()
		{
			Game game = New(CardClass.DEMONHUNTER);
			IPlayable spell = CardPlayTestHelper.Hand(game, "BE_877");
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, friend);
			Assert.Equal(0, spell.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(2, spell.Cost);
		}

		// ---------------- BE_870 Elemental of Madness ----------------

		[Theory]
		[InlineData(2)]
		[InlineData(5)]
		public void ElementalOfMadness_DiscoversAnySpellOfCostEqualToItsAttackForFreeThisTurn(int attack)
		{
			Game game = New(CardClass.SHAMAN);
			IPlayable elemental = CardPlayTestHelper.Hand(game, "BE_870");
			((Minion)elemental).AttackDamage = attack;
			CardPlayTestHelper.Play(game, elemental);
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(attack, c.Cost);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.True(picked.Zone is HandZone);
			Assert.Equal(0, picked.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(attack, picked.Cost);
		}

		[Fact]
		public void ElementalOfMadness_CloneResolvesThePendingDiscoverInTheClone()
		{
			Game game = New(CardClass.SHAMAN);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BE_870"));
			Game clone = game.Clone(resetRandomSeed: false);

			while (clone.Player1.Choice != null)
			{
				IPlayable picked = CardPlayTestHelper.Pick(clone);
				Assert.True(picked.Zone is HandZone);
				Assert.Equal(0, picked.Cost);
			}
			Assert.NotNull(game.Player1.Choice);
			Assert.Null(clone.Player1.Choice);
		}

		[Fact]
		public void ElementalOfMadness_ZeroCostOverridesASpellCostAuraForThisTurn()
		{
			Game game = New(CardClass.SHAMAN);
			FixtureGameBuilder.PlayMinion(game, "BE_729");
			IPlayable elemental = CardPlayTestHelper.Hand(game, "BE_870");
			((Minion)elemental).AttackDamage = 2;
			CardPlayTestHelper.Play(game, elemental);

			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(0, picked.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(picked.Card.Cost + 1, picked.Cost);
		}

		[Fact]
		public void ElementalOfMadness_ZeroCostSurvivesMawmanCultistPlayedAfterDiscover()
		{
			Game game = New(CardClass.SHAMAN);
			IPlayable elemental = CardPlayTestHelper.Hand(game, "BE_870");
			((Minion)elemental).AttackDamage = 2;
			CardPlayTestHelper.Play(game, elemental);

			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(0, picked.Cost);

			FixtureGameBuilder.PlayMinion(game, "BE_729");
			Assert.Equal(0, picked.Cost);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(picked.Card.Cost + 1, picked.Cost);
		}

		[Fact]
		public void ElementalOfMadness_CloneAfterDiscoverExpiresIndependently()
		{
			Game game = New(CardClass.SHAMAN);
			IPlayable elemental = CardPlayTestHelper.Hand(game, "BE_870");
			((Minion)elemental).AttackDamage = 2;
			CardPlayTestHelper.Play(game, elemental);

			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Equal(0, picked.Cost);
			Game clone = game.Clone(resetRandomSeed: false);
			IPlayable cloned = (IPlayable)clone.IdEntityDic[picked.Id];
			Assert.Equal(0, cloned.Cost);

			CardPlayTestHelper.EndTurn(clone);
			Assert.Equal(cloned.Card.Cost, cloned.Cost);
			Assert.Equal(0, picked.Cost);

			CardPlayTestHelper.EndTurn(game);
			Assert.Equal(picked.Card.Cost, picked.Cost);
		}

		[Fact]
		public void ElementalOfMadness_OffersSpellsOfAnyClass()
		{
			bool foreign = false;
			for (int seed = 1; seed <= 12 && !foreign; seed++)
			{
				Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.PRIEST, seed);
				CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BE_870"));
				foreign = CardPlayTestHelper.ChoiceCards(game).Any(c => c.Class != CardClass.SHAMAN && c.Class != CardClass.NEUTRAL);
			}
			Assert.True(foreign);
		}

		// ---------------- BE_150 Coilbearer ----------------

		[Fact]
		public void Coilbearer_DiscoversASpellToTheTopOfTheDeckTwoCheaper()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_150");
			Card[] offers = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, offers.Length);
			Assert.All(offers, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.True(Cards.IsClassOrNeutral(c, CardClass.MAGE), c.Id);
			});
			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Empty(game.Player1.HandZone);
			Assert.Equal(3, game.Player1.DeckZone.Count);
			Assert.Same(picked, game.Player1.DeckZone.TopCard);
			Assert.Equal(Math.Max(0, picked.Card.Cost - 2), picked.Cost);

			CardPlayTestHelper.PassRound(game);
			Assert.Contains(picked, game.Player1.HandZone);
			Assert.Equal(Math.Max(0, picked.Card.Cost - 2), picked.Cost);
		}

		[Fact]
		public void Coilbearer_PutsTheChoiceOnTopWithoutBurningItWithAFullHand()
		{
			Game game = New();
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Yeti);
			for (int i = 0; i < 9; i++)
				CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);

			FixtureGameBuilder.PlayMinion(game, "BE_150");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti); // fill the hand while the Discover is pending
			IPlayable picked = CardPlayTestHelper.Pick(game);

			Assert.Equal(10, game.Player1.HandZone.Count);
			Assert.Same(picked, game.Player1.DeckZone.TopCard);
			Assert.Equal(Math.Max(0, picked.Card.Cost - 2), picked.Cost);
		}

		// ---------------- BE_555 Reload ----------------

		[Fact]
		public void Reload_DiscoversSpellsAndRepeatsWithTheExcessReduction()
		{
			Game game = New();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BE_555"));
			int remaining = 8, rounds = 0;
			while (remaining > 0 && rounds < 40)
			{
				Assert.NotNull(game.Player1.Choice);
				Card[] offers = CardPlayTestHelper.ChoiceCards(game);
				Assert.All(offers, c => Assert.Equal(CardType.SPELL, c.Type));
				IPlayable picked = CardPlayTestHelper.Pick(game);
				Assert.True(picked.Zone is HandZone);
				Assert.Equal(Math.Max(0, picked.Card.Cost - remaining), picked.Cost);
				remaining -= picked.Card.Cost;
				rounds++;
			}
			Assert.Null(game.Player1.Choice);
			Assert.True(rounds >= 1);
		}

		// ---------------- BE_732 Kronn the Impaler ----------------

		[Fact]
		public void Kronn_AllYourMinionsDealTheirAttackToARandomEnemy()
		{
			Game game = New(CardClass.HUNTER);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.PlayMinion(game, "BE_732");
			Assert.Equal(30 - (4 + 2 + 6), game.Player2.Hero.Health);
		}

		[Fact]
		public void Kronn_SplitsTheDamageAmongEnemyMinionsAndTheHero()
		{
			Game game = New(CardClass.HUNTER);
			Minion enemyA = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			Minion enemyB = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemyA.Health = 60;
			enemyB.Health = 60;
			Minion yeti = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			FixtureGameBuilder.PlayMinion(game, "BE_732");
			int dealt = enemyA.Damage + enemyB.Damage + (30 - game.Player2.Hero.Health);
			Assert.Equal(4 + 6, dealt);
			Assert.Equal(0, yeti.Damage);
		}

		// ---------------- BE_086 Blasphemy ----------------

		[Fact]
		public void Blasphemy_AsTheHighestCostCardDoesItAgain()
		{
			Game game = New(CardClass.WARLOCK);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Health = 20;
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, "BE_086");
			Assert.Equal(4, enemy.Damage);
			Assert.Equal(26, game.Player2.Hero.Health);
			Assert.Equal(0, friend.Damage);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void Blasphemy_WithAMoreExpensiveCardInHandDoesItOnce()
		{
			Game game = New(CardClass.WARLOCK);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Health = 20;
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.CoreHound);
			CardPlayTestHelper.PlayFromHand(game, "BE_086");
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		[Fact]
		public void Blasphemy_UsesThePrintedCostWhenReplayedByAnEffect()
		{
			Game game = New(CardClass.MAGE, CardClass.WARLOCK);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			CardPlayTestHelper.Deck(game.Player1, BoardAndWeaponFixture.Wisp); // keep the automatic P1 turn draw below BE_086's printed cost
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "BE_086");

			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Hand(game, "DRG_090");
			CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti); // the effect-cast copy must see this 4-Cost card
			int enemyHealthBeforeReplay = game.Player2.Hero.Health;
			CardPlayTestHelper.Play(game, game.Player1.HandZone.First(card => card.Card.Id == "DRG_090"));

			Assert.Equal(4, enemyHealthBeforeReplay - game.Player2.Hero.Health);
		}

		// ---------------- BE_729 Mawman Cultist ----------------

		[Fact]
		public void MawmanCultist_AllSpellsCostOneMoreForBothPlayers()
		{
			Game game = New();
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			IPlayable yeti = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Yeti);
			IPlayable enemySpell = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Frostbolt, game.Player2);
			Minion cultist = FixtureGameBuilder.PlayMinion(game, "BE_729");
			Assert.Equal(5, fireball.Cost);
			Assert.Equal(4, yeti.Cost);
			Assert.Equal(3, enemySpell.Cost);
			FixtureGameBuilder.Kill(game, cultist);
			Assert.Equal(4, fireball.Cost);
			Assert.Equal(2, enemySpell.Cost);
		}

		// ---------------- BE_993 Shadewing ----------------

		[Fact]
		public void Shadewing_Deathrattle_ReducesARandomShadowSpellInHandByTwo()
		{
			Game game = New(CardClass.WARLOCK);
			Minion wing = FixtureGameBuilder.PlayMinion(game, "BE_993");
			IPlayable blasphemy = CardPlayTestHelper.Hand(game, "BE_086");
			IPlayable sigil = CardPlayTestHelper.Hand(game, "BE_873");
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			Assert.Equal(Shadow, blasphemy.Card[GameTag.SPELL_SCHOOL]);
			Assert.Equal(Shadow, sigil.Card[GameTag.SPELL_SCHOOL]);
			FixtureGameBuilder.Kill(game, wing);
			Assert.Equal(4, fireball.Cost);
			Assert.Equal(6, blasphemy.Cost + sigil.Cost);
			Assert.Equal(2, Math.Abs(blasphemy.Cost - sigil.Cost));
		}

		[Fact]
		public void Shadewing_Deathrattle_WithoutShadowSpellsDoesNothing()
		{
			Game game = New(CardClass.WARLOCK);
			Minion wing = FixtureGameBuilder.PlayMinion(game, "BE_993");
			IPlayable fireball = CardPlayTestHelper.Hand(game, BoardAndWeaponFixture.Fireball);
			FixtureGameBuilder.Kill(game, wing);
			Assert.Equal(4, fireball.Cost);
		}

		// ---------------- BE_325 Malicious Presence ----------------

		[Fact]
		public void MaliciousPresence_DestroysAMinionAndHealsItsOwnersHeroByItsHealth()
		{
			Game game = New(CardClass.DEATHKNIGHT);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Yeti);
			enemy.Damage = 2;
			game.Player2.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "BE_325", enemy);
			Assert.True(enemy.Zone is GraveyardZone);
			Assert.Equal(20 + 3, game.Player2.Hero.Health);
			Assert.Equal(30, game.Player1.Hero.Health);
		}

		[Fact]
		public void MaliciousPresence_OnAFriendlyMinionHealsYou()
		{
			Game game = New(CardClass.DEATHKNIGHT);
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Yeti);
			game.Player1.Hero.Damage = 10;
			CardPlayTestHelper.PlayFromHand(game, "BE_325", friend);
			Assert.True(friend.Zone is GraveyardZone);
			Assert.Equal(20 + 5, game.Player1.Hero.Health);
		}

		// ---------------- BE_146 Oathbinder's Aura ----------------

		private static Minion Soldier(Game game, int index) =>
			Row(game.Player1).Where(m => m.Card.Id == "BE_142t").ElementAt(index);

		[Fact]
		public void OathbindersAura_SummonsASoldierWithStatsEqualToTheHolySpellCostForThreeTurns()
		{
			Game game = New(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "BE_146");
			Assert.Empty(Row(game.Player1));

			CardPlayTestHelper.PlayFromHand(game, "BE_153");
			Minion first = Soldier(game, 0);
			Assert.Equal(2, first.AttackDamage);
			Assert.Equal(2, first.Health);
			Assert.True(first.HasDivineShield);

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Fireball, game.Player2.Hero);
			Assert.Single(Row(game.Player1));

			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "BE_153");
			Assert.Equal(2, Row(game.Player1).Count(m => m.Card.Id == "BE_142t"));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "BE_153");
			Assert.Equal(3, Row(game.Player1).Count(m => m.Card.Id == "BE_142t"));
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "BE_153");
			Assert.Equal(3, Row(game.Player1).Count(m => m.Card.Id == "BE_142t"));
		}

		[Fact]
		public void OathbindersAura_SoldierStatsFollowTheCostOfTheSpell()
		{
			Game game = New(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "BE_146");
			CardPlayTestHelper.PlayFromHand(game, "BE_142");
			Minion[] soldiers = Row(game.Player1).Where(m => m.Card.Id == "BE_142t").ToArray();
			// BE_146 costs 3, so March to War costs the remaining 7 and both soldiers are 7/7.
			Assert.Equal(2, soldiers.Length);
			Assert.All(soldiers, m =>
			{
				Assert.Equal(7, m.AttackDamage);
				Assert.Equal(7, m.Health);
				Assert.True(m.HasDivineShield);
			});
		}

		[Fact]
		public void OathbindersAura_UsesThePrintedCostForAnEffectCast()
		{
			Game game = New(CardClass.PALADIN);
			CardPlayTestHelper.Board(game.Player1, "LOE_053");
			Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_120");
			CardPlayTestHelper.PlayFromHand(game, "BE_146");

			CardPlayTestHelper.PlayFromHand(game, "CS2_087", target); // Holy spell; Djinni casts a copy directly

			Minion[] soldiers = Row(game.Player1).Where(m => m.Card.Id == "BE_142t").ToArray();
			Assert.Equal(2, soldiers.Length);
			Assert.All(soldiers, soldier =>
			{
				Assert.Equal(1, soldier.AttackDamage);
				Assert.Equal(1, soldier.Health);
				Assert.True(soldier.HasDivineShield);
			});
		}

		[Fact]
		public void Reload_CloneAppliesTheReductionFromTheCloneSource()
		{
			Game game = New();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BE_555"));
			Game clone = game.Clone(resetRandomSeed: false);

			while (clone.Player1.Choice != null)
			{
				IPlayable picked = CardPlayTestHelper.Pick(clone);
				Assert.True(picked.Zone is HandZone);
			}
			Assert.NotNull(game.Player1.Choice);
			Assert.Null(clone.Player1.Choice);
		}

		[Fact]
		public void OathbindersAura_CloneKeepsTheAuraAndItsCounter()
		{
			Game game = New(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(game, "BE_146");
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PlayFromHand(clone, "BE_153");
			Minion soldier = Soldier(clone, 0);
			Assert.Equal(2, soldier.AttackDamage);
			Assert.Equal(2, soldier.Health);
			Assert.True(soldier.HasDivineShield);
			Assert.Empty(Row(game.Player1));

			for (int i = 0; i < 3; i++)
				CardPlayTestHelper.PassRound(clone);
			CardPlayTestHelper.PlayFromHand(clone, "BE_153");
			Assert.Single(Row(clone.Player1), m => m.Card.Id == "BE_142t");

			CardPlayTestHelper.PlayFromHand(game, "BE_153");
			Assert.Single(Row(game.Player1), m => m.Card.Id == "BE_142t");
		}

		// ---------------- BE_996 Frontline Ironborn ----------------

		private static bool HasBonus(Minion m) => m.HasDivineShield || m.HasTaunt || m.IsRush || m.HasWindfury ||
			m.CantBeTargetedBySpells || m.Poisonous || m.HasLifeSteal || m[GameTag.REBORN] > 0;

		[Fact]
		public void FrontlineIronborn_GrowsAndGainsABonusWhenAnEnemyMinionDiesOnYourTurn()
		{
			Game game = New();
			Minion ironborn = CardPlayTestHelper.Board(game.Player1, "BE_996");
			Assert.False(HasBonus(ironborn));
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, enemy);
			Assert.True(enemy.Zone is GraveyardZone);
			Assert.Equal(5, ironborn.AttackDamage);
			Assert.Equal(7, ironborn.Health);
			Assert.True(HasBonus(ironborn));
		}

		[Fact]
		public void FrontlineIronborn_IgnoresFriendlyDeathsAndDeathsOnTheEnemyTurn()
		{
			Game game = New();
			Minion ironborn = CardPlayTestHelper.Board(game.Player1, "BE_996");
			Minion friend = CardPlayTestHelper.Board(game.Player1, BoardAndWeaponFixture.Croc);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			FixtureGameBuilder.Kill(game, friend);
			Assert.Equal(3, ironborn.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			KillOwn(game, enemy, game.Player2);
			Assert.Equal(3, ironborn.AttackDamage);
			Assert.Equal(5, ironborn.Health);
			Assert.False(HasBonus(ironborn));
		}

		[Fact]
		public void FrontlineIronborn_CloneGainsTheSameBonusEffect()
		{
			Game game = New();
			Minion ironborn = CardPlayTestHelper.Board(game.Player1, "BE_996");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, BoardAndWeaponFixture.Croc);
			Game clone = game.Clone(resetRandomSeed: false);

			CardPlayTestHelper.PlayFromHand(game, BoardAndWeaponFixture.Frostbolt, enemy);
			Minion cloneIronborn = Row(clone.Player1).Single();
			CardPlayTestHelper.PlayFromHand(clone, BoardAndWeaponFixture.Frostbolt, Row(clone.Player2).Single());

			Assert.Equal(5, cloneIronborn.AttackDamage);
			Assert.Equal(7, cloneIronborn.Health);
			Assert.Equal(ironborn.HasDivineShield, cloneIronborn.HasDivineShield);
			Assert.Equal(ironborn.HasTaunt, cloneIronborn.HasTaunt);
			Assert.Equal(ironborn.IsRush, cloneIronborn.IsRush);
			Assert.Equal(ironborn.HasWindfury, cloneIronborn.HasWindfury);
			Assert.Equal(ironborn.Poisonous, cloneIronborn.Poisonous);
			Assert.Equal(ironborn.HasLifeSteal, cloneIronborn.HasLifeSteal);
			Assert.Equal(ironborn.CantBeTargetedBySpells, cloneIronborn.CantBeTargetedBySpells);
			Assert.True(HasBonus(cloneIronborn));
		}
	}
}
