// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// Deterministic fixtures for engine regressions. Each action comes from Options()
	/// and runs through Game.Process().
	/// </summary>
	public class CobaltSpellkinFuzzDefectsTest
	{
		private const string Yeti = "CS2_182";   // 4/5
		private const string Raptor = "CS2_172"; // Bloodfen Raptor 3/2

		private static List<Card> Deck(params (string id, int count)[] parts) =>
			parts.SelectMany(p => Enumerable.Repeat(Cards.FromId(p.id), p.count)).ToList();

		// ---------------- F8: DRG_075 Cobalt Spellkin ----------------

		[Fact]
		public void CobaltSpellkin_AsNeutralRagnaros_GetsOneCostSpellsOfThePlayersClass()
		{
			// Regression: Majordomo's Ragnaros (BRM_027h) is a NEUTRAL hero; Cards.Standard has no NEUTRAL key.
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			game.Player1.AddHeroAndPower(Cards.FromId("BRM_027h"));
			Assert.Equal(CardClass.NEUTRAL, game.Player1.HeroClass);

			CardPlayTestHelper.PlayFromHand(game, "DRG_075");

			Card[] got = game.Player1.HandZone.Select(p => p.Card).ToArray();
			Assert.Equal(2, got.Length);
			Assert.All(got, c =>
			{
				Assert.Equal(CardType.SPELL, c.Type);
				Assert.Equal(1, c.Cost);
				Assert.Equal(CardClass.ROGUE, c.Class);
			});
		}

		[Fact]
		public void CobaltSpellkin_InWild_TakesTheWildPool()
		{
			// The Wild game took Cards.Standard: Wild-only one-cost Rogue spells never came.
			var seen = new HashSet<Card>();
			for (int seed = 1; seed <= 30; seed++)
			{
				var game = new Game(new GameConfig
				{
					RandomSeed = seed,
					StartPlayer = 1,
					FormatType = FormatType.FT_WILD,
					Player1HeroClass = CardClass.ROGUE,
					Player2HeroClass = CardClass.MAGE,
					Player1Deck = TestUtils.VanillaDeck(),
					Player2Deck = TestUtils.VanillaDeck(),
					Shuffle = false,
					Logging = false
				});
				game.StartGame();
				game.Player1.BaseMana = 10;
				CardPlayTestHelper.Clear(game.Player1.HandZone);
				CardPlayTestHelper.PlayFromHand(game, "DRG_075");
				foreach (IPlayable p in game.Player1.HandZone)
					seen.Add(p.Card);
			}

			Assert.All(seen, c => Assert.True(c.Type == CardType.SPELL && c.Cost == 1 && c.Class == CardClass.ROGUE, c.Id));
			Assert.Contains(seen, c => !Cards.AllStandard.Contains(c));
		}

		// ---------------- F8: Rewind after ETC_541 Tony, King of Piracy ----------------

		/// <summary>A Rogue disguised by Maestra (SW_050e on the player, created by the Maestra in the deck).</summary>
		private static Game MaestraGame()
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = CardClass.ROGUE,
				Player2HeroClass = CardClass.MAGE,
				Player1Deck = Deck((Yeti, 29), (DeckRules.Maestra, 1)),
				Player2Deck = Deck((Raptor, 30)),
				Shuffle = false,
				SkipMulligan = true,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Clear(game.Player1.HandZone);
			Assert.NotEqual(CardClass.ROGUE, game.Player1.HeroClass);
			return game;
		}

		[Fact]
		public void Tony_ReplacedDeckGoesToSetaside()
		{
			// Tony took the old deck out of DeckZone into no zone at all; a clone does not carry such entities.
			Game game = MaestraGame();
			Controller p1 = game.Player1;
			List<IPlayable> oldDeck = p1.DeckZone.ToList();
			Assert.Contains(oldDeck, p => p.Card.Id == DeckRules.Maestra);

			CardPlayTestHelper.PlayFromHand(game, "ETC_541");

			Assert.Equal(game.Player2.DeckZone.Count, p1.DeckZone.Count);
			Assert.All(p1.DeckZone, p => Assert.Equal(Raptor, p.Card.Id));
			Assert.All(oldDeck, p => Assert.Equal(Zone.SETASIDE, p.Zone?.Type));
		}

		[Fact]
		public void Tony_ThenARewindCard_RewindRestoresTheGame()
		{
			// Regression: the Rewind snapshot (a clone) lost the Maestra Tony had left in no zone, and restoring
			// it threw on the Disguise enchantment (SW_050e) whose creator is that Maestra.
			Game game = MaestraGame();
			Controller p1 = game.Player1;
			CardPlayTestHelper.PlayFromHand(game, "ETC_541");

			p1.UsedMana = 0;
			CardPlayTestHelper.PlayFromHand(game, "TIME_004"); // Conflux Crasher, Rewind
			Assert.Equal(RewindMechanics.RewindId, CardPlayTestHelper.Pick(game, 1).Card.Id);

			Assert.Null(p1.Choice);
			Assert.Equal(7, game.Player2.Hero.Damage);
			Assert.Equal(2, p1.BoardZone.Count);
			Assert.NotEqual(CardClass.ROGUE, p1.HeroClass);
			Assert.Contains(p1.AppliedEnchantments, e => e.Card.Id == "SW_050e");
		}

		// ---------------- F4: Location is not a minion ----------------

		[Fact]
		public void GlindaCrowskin_GivesEchoToMinionsInHand_NotToALocation()
		{
			// Regression: the aura (HAND, SelfCondition.IsMinion) reached a location in hand and AuraEffects threw.
			// The client: EntityBase.IsMinion() is CARDTYPE == MINION, a location is CARDTYPE 39.
			Game game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			IPlayable location = CardPlayTestHelper.Hand(game, "REV_290");
			IPlayable yeti = CardPlayTestHelper.Hand(game, Yeti);

			CardPlayTestHelper.PlayFromHand(game, "GIL_618");

			Assert.Equal(1, yeti[GameTag.ECHO]);
			Assert.Equal(0, location[GameTag.ECHO]);
		}

		// ---------------- F4: GDB_457 Lightspeed targets a minion ----------------

		[Fact]
		public void Lightspeed_OffersMinionsOnly_AndGivesPlusOnePlusTwoAndRush()
		{
			// Regression: Lightspeed was castable on a hero; Rush on the hero read past its AuraEffects.
			Game game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			Minion yeti = CardPlayTestHelper.Board(game.Player1, Yeti);
			IPlayable lightspeed = CardPlayTestHelper.Hand(game, "GDB_457");

			List<PlayerTask> options = game.Player1.Options()
				.Where(o => o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, lightspeed)).ToList();
			Assert.NotEmpty(options);
			Assert.All(options, o => Assert.IsAssignableFrom<Minion>(o.Target));

			CardPlayTestHelper.Play(game, lightspeed, yeti);
			Assert.Equal(5, yeti.AttackDamage);
			Assert.Equal(7, yeti.Health);
			Assert.True(yeti.IsRush);
		}

		// ---------------- F4: AuraEffects of a weapon read as a minion's ----------------

		[Fact]
		public void Doomerang_WeaponUnderAnAura_ReturnsToHand()
		{
			// Regression: the weapon came back to hand and ShowEntity read HEALTH from the weapon's AuraEffects
			// (three slots); Runeforge Haunter's Immune aura gives the weapon its AuraEffects here.
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.UseHeroPower(game);
			Weapon dagger = game.Player1.Hero.Weapon;
			Assert.NotNull(dagger);
			CardPlayTestHelper.Board(game.Player1, "ICC_240");
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Yeti);

			CardPlayTestHelper.PlayFromHand(game, "ICC_233", enemy);

			Assert.Equal(1, enemy.Damage);
			Assert.Null(game.Player1.Hero.Weapon);
			Assert.Contains(dagger, game.Player1.HandZone);
		}

		// ---------------- F1: Trade has a death phase ----------------

		[Fact]
		public void Trade_DrawingFlameLeviathan_KillsTheMinionsItDamages()
		{
			// Regression: Generic.TradeCard had no death phase, minions at 0 Health stayed on the board.
			Game game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(game.Player1, Yeti, "GVG_007"); // Flame Leviathan on top
			Minion raptor = CardPlayTestHelper.Board(game.Player1, Raptor);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, Raptor);
			IPlayable shopkeep = CardPlayTestHelper.Hand(game, "SW_055");

			PlayerTask trade = game.Player1.Options()
				.Single(o => o.PlayerTaskType == PlayerTaskType.TRADE && ReferenceEquals(o.Source, shopkeep));
			Assert.True(game.Process(trade));

			Assert.IsType<GraveyardZone>(raptor.Zone);
			Assert.IsType<GraveyardZone>(enemy.Zone);
			Assert.Empty(game.Player1.BoardZone);
			Assert.Empty(game.Player2.BoardZone);
			Assert.Equal(28, game.Player2.Hero.Health);
		}

		// ---------------- F5: a quest or secret cast by an effect ----------------

		[Fact]
		public void Tess_ReplaysAQuest_WhileAQuestIsActive_TheReplayFizzles()
		{
			// Regression: Tess cast a second quest, SecretZone.Add threw "Another quest is already in play".
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			IPlayable quest = CardPlayTestHelper.PlayFromHand(game, "UNG_028");
			Assert.Same(quest, game.Player1.SecretZone.Quest);

			CardPlayTestHelper.PlayFromHand(game, "GIL_598");

			Assert.Same(quest, game.Player1.SecretZone.Quest);
			Assert.Single(game.Player1.BoardZone);
			Assert.Single(game.Player1.GraveyardZone, p => p.Card.Id == "UNG_028");
		}

		[Fact]
		public void Tess_ReplaysASecret_IntoAFullSecretZone_TheReplayFizzles()
		{
			// Regression (Puzzle Box): a random cast into a full SecretZone threw "Secret/quest zone is full";
			// both go through Generic.CastSpell.
			Game game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.PlayFromHand(game, "EX1_287");
			foreach (string id in new[] { "EX1_289", "EX1_294", "EX1_295", "EX1_594" })
				game.Player1.SecretZone.Add((Spell)Entity.FromCard(game.Player1, Cards.FromId(id)));
			Assert.True(game.Player1.SecretZone.IsFull);

			CardPlayTestHelper.PlayFromHand(game, "GIL_598");

			Assert.Equal(5, game.Player1.SecretZone.Count);
			Assert.Single(game.Player1.SecretZone, p => p.Card.Id == "EX1_287");
			Assert.Single(game.Player1.GraveyardZone, p => p.Card.Id == "EX1_287");
		}
	}
}
