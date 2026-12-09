// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Fixture for explicit decks (no DeckZone.Fill), empty hands, 10 mana, Wild format
	/// (Ashes of Outland is Wild-only, so random pools are the Wild ones).
	/// </summary>
	internal static class FixtureGameBuilder
	{
		internal static Game NewGame(CardClass p1 = CardClass.MAGE, CardClass p2 = CardClass.PRIEST, int seed = 251952)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = seed,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = p1,
				Player2HeroClass = p2,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			game.Player2.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			CardPlayTestHelper.Clear(game.Player2.HandZone);
			return game;
		}

		/// <summary>Kills a friendly minion through Naturalize played from hand.</summary>
		internal static void Kill(Game game, Minion minion)
		{
			IPlayable naturalize = CardPlayTestHelper.Hand(game, "EX1_161");
			CardPlayTestHelper.Play(game, naturalize, minion);
			Assert.True(minion.Zone is SabberStoneCore.Model.Zones.GraveyardZone);
		}

		internal static Minion PlayMinion(Game game, string id, int chooseOne = 0)
		{
			var minion = (Minion)CardPlayTestHelper.PlayFromHand(game, id, null, chooseOne);
			return minion;
		}

		/// <summary>Entities created after <paramref name="lastId"/> owned by <paramref name="c"/>.</summary>
		internal static List<IPlayable> CreatedAfter(Game game, int lastId, Controller c) =>
			game.IdEntityDic.Values.OfType<IPlayable>()
				.Where(p => p.Id > lastId && p.Controller == c).ToList();
	}

	/// <summary>
	/// the nine Prime legendaries of Ashes of Outland and their Prime tokens.
	/// </summary>
	public class PrimeTest
	{
		// ------------------------------------------------------------------
		// Roots: stats, keywords and the shared Deathrattle
		// ------------------------------------------------------------------

		[Theory]
		[InlineData("BT_019", "BT_019t", CardClass.PALADIN)]
		[InlineData("BT_028", "BT_028t", CardClass.MAGE)]
		[InlineData("BT_109", "BT_109t", CardClass.SHAMAN)]
		[InlineData("BT_123", "BT_123t", CardClass.WARRIOR)]
		[InlineData("BT_136", "BT_136t", CardClass.DRUID)]
		[InlineData("BT_197", "BT_197t", CardClass.PRIEST)]
		[InlineData("BT_210", "BT_210t", CardClass.HUNTER)]
		[InlineData("BT_309", "BT_309t", CardClass.WARLOCK)]
		[InlineData("BT_713", "BT_713t", CardClass.ROGUE)]
		public void Root_Deathrattle_ShufflesItsPrimeIntoOwnDeck(string rootId, string primeId, CardClass cls)
		{
			Game game = FixtureGameBuilder.NewGame(cls, CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182");
			CardPlayTestHelper.Deck(game.Player2, "CS2_182");
			Minion root = FixtureGameBuilder.PlayMinion(game, rootId);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.EndTurn(game);
			int deck = game.Player1.DeckZone.Count;

			if (root.HasDivineShield)
			{
				IPlayable bolt = CardPlayTestHelper.Hand(game, "CS2_024");
				CardPlayTestHelper.Play(game, bolt, root);
			}
			FixtureGameBuilder.Kill(game, root);

			Assert.Equal(deck + 1, game.Player1.DeckZone.Count);
			Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.DeckZone, primeId));
			Assert.Equal(0, CardPlayTestHelper.Count(game.Player2.DeckZone, primeId));
		}

		[Theory]
		//          id        cost atk hp  taunt  shield stealth rush   lifesteal spd
		[InlineData("BT_019", 2, 2, 1, false, true, false, false, false, 0)]
		[InlineData("BT_028", 2, 3, 2, false, false, false, false, false, 1)]
		[InlineData("BT_109", 3, 4, 3, false, false, false, false, false, 1)]
		[InlineData("BT_123", 4, 4, 4, false, false, false, true, false, 0)]
		[InlineData("BT_136", 3, 3, 4, true, false, false, false, false, 0)]
		[InlineData("BT_197", 1, 1, 3, false, false, false, false, true, 0)]
		[InlineData("BT_210", 3, 2, 4, false, false, false, true, false, 0)]
		[InlineData("BT_309", 2, 3, 2, false, false, false, false, false, 0)]
		[InlineData("BT_713", 3, 3, 4, false, false, true, false, false, 0)]
		public void Root_PlayedFromHand_Has251952StatsAndKeywords(string id, int cost, int atk, int hp,
			bool taunt, bool shield, bool stealth, bool rush, bool lifesteal, int spellDamage)
		{
			Game game = FixtureGameBuilder.NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, id);
			Assert.Equal(cost, card.Cost);
			CardPlayTestHelper.Play(game, card);
			var minion = (Minion)card;
			Assert.Equal(atk, minion.AttackDamage);
			Assert.Equal(hp, minion.Health);
			Assert.Equal(taunt, minion.HasTaunt);
			Assert.Equal(shield, minion.HasDivineShield);
			Assert.Equal(stealth, minion.HasStealth);
			Assert.Equal(rush, minion.IsRush);
			Assert.Equal(lifesteal, minion.HasLifeSteal);
			Assert.Equal(spellDamage, game.Player1.CurrentSpellPower);
			Assert.Equal(10 - cost, game.Player1.RemainingMana);
		}

		[Fact]
		public void Kanrethad_BT_309_DemonsInHandCostOneLess_WhileOnBoard()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			IPlayable voidwalker = CardPlayTestHelper.Hand(game, "CS2_065");
			IPlayable infernal = CardPlayTestHelper.Hand(game, "CS2_064");
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");
			Assert.Equal(1, voidwalker.Cost);
			Assert.Equal(6, infernal.Cost);

			Minion kanrethad = FixtureGameBuilder.PlayMinion(game, "BT_309");
			Assert.Equal(0, voidwalker.Cost);
			Assert.Equal(5, infernal.Cost);
			Assert.Equal(4, fireball.Cost);

			FixtureGameBuilder.Kill(game, kanrethad);
			Assert.Equal(1, voidwalker.Cost);
			Assert.Equal(6, infernal.Cost);
		}

		// ------------------------------------------------------------------
		// Prime tokens
		// ------------------------------------------------------------------

		[Fact]
		public void MurgurglePrime_BT_019t_SummonsFourRandomMurlocsWithDivineShield()
		{
			// Keep the full Wild Murloc pool. Seed 0 selects no board-aura Murloc, so the
			// exact 6 Attack body assertion is independent of a random Warleader buff.
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE, seed: 0);
			IPlayable prime = CardPlayTestHelper.Hand(game, "BT_019t");
			Assert.Equal(8, prime.Cost);
			CardPlayTestHelper.Play(game, prime);

			var murgurgle = (Minion)prime;
			Assert.True(murgurgle.HasDivineShield);
			Assert.Equal(6, murgurgle.AttackDamage);
			Assert.True(murgurgle.Card.IsRace(Race.MURLOC));
			Assert.True(murgurgle.Card.IsRace(Race.MECHANICAL));
			List<Minion> others = game.Player1.BoardZone.Where(m => m != murgurgle).ToList();
			Assert.Equal(4, others.Count);
			Assert.All(others, m =>
			{
				Assert.True(m.Card.IsRace(Race.MURLOC), m.Card.Id);
				Assert.True(m.Card.Collectible, m.Card.Id);
				Assert.True(m.HasDivineShield, m.Card.Id);
			});
		}

		[Fact]
		public void MurgurglePrime_BT_019t_SummonsOnlyWhatFits()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_182");
			FixtureGameBuilder.PlayMinion(game, "BT_019t");
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.True(game.Player1.BoardZone[6].Card.IsRace(Race.MURLOC));
			Assert.True(game.Player1.BoardZone[6].HasDivineShield);
		}

		[Fact]
		public void SolarianPrime_BT_028t_CastsFiveRandomMageSpells_TargetingEnemies()
		{
			// Seed 251953 now casts Flame Lance after the enemy minions die, so its
			// friendly fallback is legal. Keep a seed with a valid enemy-target example.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE, CardClass.PRIEST, 251954);
			CardPlayTestHelper.Board(game.Player1, "CS2_186");
			CardPlayTestHelper.Board(game.Player2, "CS2_186");
			CardPlayTestHelper.Board(game.Player2, "CS2_186");
			int lastId = game.IdEntityDic.Values.Max(p => p.Id);

			IPlayable prime = CardPlayTestHelper.Hand(game, "BT_028t");
			Assert.Equal(7, prime.Cost);
			CardPlayTestHelper.Play(game, prime);
			Assert.Equal(1, prime.Card.SpellPower);

			// a cast Discover spell (Hidden Objects joined the random Mage pool) leaves its unpicked
			// options in SETASIDE; they were never cast.
			List<IPlayable> cast = FixtureGameBuilder.CreatedAfter(game, lastId, game.Player1)
				.Where(p => p.Card.Type == CardType.SPELL && p.Card.Collectible
				            && p.Zone != game.Player1.HandZone && p.Zone != game.Player1.DeckZone
				            && p.Zone != game.Player1.SetasideZone)
				.ToList();
			Assert.Equal(5, cast.Count);
			Assert.All(cast, s => Assert.Equal(CardClass.MAGE, s.Card.Class));
			// the batch grew the Mage pool, and the seed's five spells (TOY_374, VAN_EX1_289, BT_003,
			// GIFT_02, TRL_400) need no target. Cast the Prime again on later turns until a targeted spell shows up.
			for (int i = 0; i < 5 && !cast.Any(s => s.CardTarget > 0); i++)
			{
				CardPlayTestHelper.PassRound(game);
				lastId = game.IdEntityDic.Values.Max(p => p.Id);
				CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, "BT_028t"));
				cast.AddRange(FixtureGameBuilder.CreatedAfter(game, lastId, game.Player1)
					.Where(p => p.Card.Type == CardType.SPELL && p.Card.Collectible
					            && p.Zone != game.Player1.HandZone && p.Zone != game.Player1.DeckZone
					            && p.Zone != game.Player1.SetasideZone));
			}
			Assert.Contains(cast, s => s.CardTarget > 0);
			foreach (IPlayable spell in cast.Where(s => s.CardTarget > 0))
			{
				var target = (ICharacter)game.IdEntityDic[spell.CardTarget];
				TargetingType t = spell.Card.TargetingType;
				bool canHitEnemy = t == TargetingType.All || t == TargetingType.AllMinions || t == TargetingType.Heroes
				                   || t == TargetingType.EnemyCharacters || t == TargetingType.EnemyMinions;
				if (canHitEnemy)
					Assert.True(target.Controller == game.Player2, $"{spell.Card.Id} targeted a friendly {target.Card.Id}");
			}
		}

		[Fact]
		public void VashjPrime_BT_109t_DrawsThreeSpellsAndReducesTheirCostByThree()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.SHAMAN, CardClass.MAGE);
			// last id is drawn first: minions on top so a plain draw would take them
			CardPlayTestHelper.Deck(game.Player1, "CS2_029", "CS2_024", "CS2_023", "CS2_022", "CS2_186", "CS2_186", "CS2_186");

			IPlayable prime = CardPlayTestHelper.Hand(game, "BT_109t");
			Assert.Equal(7, prime.Cost);
			CardPlayTestHelper.Play(game, prime);
			Assert.Equal(1, game.Player1.CurrentSpellPower);

			List<IPlayable> hand = game.Player1.HandZone.ToList();
			Assert.Equal(3, hand.Count);
			Assert.All(hand, p => Assert.Equal(CardType.SPELL, p.Card.Type));
			Assert.All(hand, p => Assert.Equal(System.Math.Max(0, p.Card.Cost - 3), p.Cost));
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "CS2_186"));
			Assert.Equal(4, game.Player1.DeckZone.Count);

			// the reduction is an enchantment, it stays after the turn passes
			CardPlayTestHelper.PassRound(game);
			Assert.All(hand.Where(p => p.Zone == game.Player1.HandZone),
				p => Assert.Equal(System.Math.Max(0, p.Card.Cost - 3), p.Cost));
		}

		[Fact]
		public void KargathPrime_BT_123t_GainsTenArmorOnlyWhenItAttacksAndKillsAMinion()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion squire = CardPlayTestHelper.Board(game.Player2, "EX1_008"); // 1/1 Divine Shield
			Minion raider = CardPlayTestHelper.Board(game.Player2, "CS2_168"); // 2/1

			Minion kargath = FixtureGameBuilder.PlayMinion(game, "BT_123t");
			Assert.Equal(10, kargath.AttackDamage);
			Assert.Equal(10, kargath.Health);

			// Rush: attacks a minion the turn it is played; shield absorbs, nothing dies
			CardPlayTestHelper.Attack(game, kargath, squire);
			Assert.Equal(0, game.Player1.Hero.Armor);

			// defending and killing is not attacking
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.Attack(game, raider, kargath);
			Assert.Equal(0, game.Player1.Hero.Armor);
			CardPlayTestHelper.EndTurn(game);

			CardPlayTestHelper.Attack(game, kargath, squire);
			Assert.Equal(10, game.Player1.Hero.Armor);
		}

		[Fact]
		public void KargathPrime_BT_123t_AttackingHeroGivesNoArmor()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARRIOR, CardClass.MAGE);
			Minion kargath = FixtureGameBuilder.PlayMinion(game, "BT_123t");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, kargath, game.Player2.Hero);
			Assert.Equal(0, game.Player1.Hero.Armor);
		}

		[Theory]
		[InlineData(1, "BT_136tt")]
		[InlineData(2, "BT_136tt2")]
		public void MsshifnPrime_BT_136t_ChooseOneSummonsFungalGiant(int choice, string fungalId)
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_182");
			IPlayable prime = CardPlayTestHelper.Hand(game, "BT_136t");
			Assert.Equal(10, prime.Cost);
			CardPlayTestHelper.Play(game, prime, null, choice);

			var msshifn = (Minion)prime;
			Assert.True(msshifn.HasTaunt);
			Assert.Equal(9, msshifn.AttackDamage);
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Minion fungal = game.Player1.BoardZone[1];
			Assert.Equal(fungalId, fungal.Card.Id);
			Assert.Equal(9, fungal.AttackDamage);
			Assert.Equal(9, fungal.Health);
			Assert.Equal(choice == 1, fungal.HasTaunt);
			Assert.Equal(choice == 2, fungal.IsRush);
			if (choice == 2)
			{
				CardPlayTestHelper.Attack(game, fungal, target);
				Assert.Empty(game.Player2.BoardZone);
			}
		}

		[Fact]
		public void MsshifnPrime_BT_136t_WithFandral_SummonsOneGargantuan()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.DRUID, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "OG_044");
			FixtureGameBuilder.PlayMinion(game, "BT_136t");
			List<Minion> fungals = game.Player1.BoardZone.Where(m => m.Card.Id.StartsWith("BT_136tt")).ToList();
			Assert.Single(fungals);
			Assert.Equal("BT_136tt3", fungals[0].Card.Id);
			Assert.True(fungals[0].HasTaunt);
			Assert.True(fungals[0].IsRush);
		}

		[Fact]
		public void ReliquaryPrime_BT_197t_ElusiveOnlyOnOpponentsTurn()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST, CardClass.MAGE);
			Minion reliquary = FixtureGameBuilder.PlayMinion(game, "BT_197t");
			Assert.True(reliquary.HasTaunt);
			Assert.True(reliquary.HasLifeSteal);
			Assert.Equal(6, reliquary.AttackDamage);
			Assert.Equal(8, reliquary.Health);

			// own turn: own spell can target it
			IPlayable shield = CardPlayTestHelper.Hand(game, "CS2_004");
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, shield, reliquary));

			// opponent's turn: neither spells nor hero powers
			CardPlayTestHelper.EndTurn(game);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			Assert.Null(CardPlayTestHelper.PlayOption(game, fireball, reliquary));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, fireball, game.Player1.Hero));
			Assert.DoesNotContain(CardPlayTestHelper.HeroPowerOptions(game), o => ReferenceEquals(o.Target, reliquary));
			Assert.Contains(CardPlayTestHelper.HeroPowerOptions(game), o => ReferenceEquals(o.Target, game.Player1.Hero));

			// back to owner: targetable again
			CardPlayTestHelper.EndTurn(game);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, shield, reliquary));
		}

		[Fact]
		public void ZixorPrime_BT_210t_SummonsThreeCopiesOfItself()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			Minion target = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			IPlayable prime = CardPlayTestHelper.Hand(game, "BT_210t");
			Assert.Equal(8, prime.Cost);
			CardPlayTestHelper.Play(game, prime);

			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, m =>
			{
				Assert.Equal("BT_210t", m.Card.Id);
				Assert.Equal(4, m.AttackDamage);
				Assert.Equal(4, m.Health);
				Assert.True(m.IsRush);
			});
			Assert.True(game.Player1.BoardZone[3].Card.IsRace(Race.BEAST));
			CardPlayTestHelper.Attack(game, game.Player1.BoardZone[3], target);
			Assert.Equal(0, game.Player2.BoardZone.Count);
		}

		[Fact]
		public void KanrethadPrime_BT_309t_SummonsFriendlyDemonsThatDied()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			CardPlayTestHelper.Board(game.Player1, "CS2_065"); // Voidwalker 1/3 Demon
			CardPlayTestHelper.Board(game.Player1, "EX1_319"); // Flame Imp 3/2 Demon
			CardPlayTestHelper.Board(game.Player1, "CS2_168"); // Murloc Raider, not a Demon
			CardPlayTestHelper.Board(game.Player2, "CS2_065"); // enemy Demon
			CardPlayTestHelper.PlayFromHand(game, "CS2_062"); // Hellfire: 3 to all
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			CardPlayTestHelper.PassRound(game);

			IPlayable prime = CardPlayTestHelper.Hand(game, "BT_309t");
			Assert.Equal(8, prime.Cost);
			CardPlayTestHelper.Play(game, prime);

			List<string> summoned = game.Player1.BoardZone.Where(m => m != prime).Select(m => m.Card.Id).OrderBy(i => i).ToList();
			Assert.Equal(new[] { "CS2_065", "EX1_319" }, summoned);
			Assert.All(game.Player1.BoardZone.Where(m => m != prime), m => Assert.Equal(m.Card.Health, m.Health));
		}

		[Fact]
		public void KanrethadPrime_BT_309t_SummonsAtMostThree()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK, CardClass.MAGE);
			for (int i = 0; i < 5; i++)
				CardPlayTestHelper.Board(game.Player1, "CS2_065");
			CardPlayTestHelper.PlayFromHand(game, "CS2_062");
			Assert.Empty(game.Player1.BoardZone);
			CardPlayTestHelper.PassRound(game);

			Minion prime = FixtureGameBuilder.PlayMinion(game, "BT_309t");
			Assert.True(prime.Card.IsRace(Race.DEMON));
			Assert.Equal(4, game.Player1.BoardZone.Count);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.BoardZone, "CS2_065"));
		}

		[Fact]
		public void AkamaPrime_BT_713t_StaysStealthedAfterAttacking()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			Minion akama = FixtureGameBuilder.PlayMinion(game, "BT_713t");
			Assert.Equal(6, akama.AttackDamage);
			Assert.Equal(5, akama.Health);
			Assert.True(akama.HasStealth);
			CardPlayTestHelper.PassRound(game);

			CardPlayTestHelper.Attack(game, akama, game.Player2.Hero);
			Assert.Equal(30 - 6, game.Player2.Hero.Health);
			Assert.True(akama.HasStealth);

			CardPlayTestHelper.EndTurn(game);
			IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
			Assert.Null(CardPlayTestHelper.PlayOption(game, fireball, akama));
		}

		[Fact]
		public void Akama_BT_713_LosesStealthWhenAttacking()
		{
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE, CardClass.MAGE);
			Minion akama = FixtureGameBuilder.PlayMinion(game, "BT_713");
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Attack(game, akama, game.Player2.Hero);
			Assert.False(akama.HasStealth);
		}

		[Fact]
		public void PrimeTokens_AreNotCollectible_AndRootsAreWildOnly()
		{
			foreach (string id in new[] { "BT_019t", "BT_028t", "BT_109t", "BT_123t", "BT_136t", "BT_197t", "BT_210t", "BT_309t", "BT_713t" })
				Assert.False(Cards.FromId(id).Collectible, id);
			foreach (string id in new[] { "BT_019", "BT_028", "BT_109", "BT_123", "BT_136", "BT_197", "BT_210", "BT_309", "BT_713" })
			{
				Assert.Contains(Cards.AllWild, c => c.Id == id);
				Assert.DoesNotContain(Cards.AllStandard, c => c.Id == id);
			}
		}
	}
}
