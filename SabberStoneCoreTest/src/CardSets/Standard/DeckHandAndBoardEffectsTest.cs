// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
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
	/// fourteen cards whose /blocker the review of 08.11 refuted. Every effect goes through the
	/// public path: Options() -> PLAY_CARD / attack -> Game.Process.
	/// </summary>
	public class DeckHandAndBoardEffectsTest
	{
		private const string Grandmother = "KAR_005";   // 1/1 Beast
		private const string Tiger = "EX1_028";         // 5/5 Beast, Stealth
		private const string Highmane = "EX1_534";      // 7/5 Beast
		private const string LightningBolt = "EX1_238"; // Nature, 3 damage
		private const string ArcaneIntellect = "CS2_023";
		private const string Polymorph = "CS2_022";
		private const string Hex = "EX1_246";
		private const string GoldenMonkey = "LOE_019t2";
		private const string FlameJuggler = "AT_094";   // Draenei, Battlecry: 1 damage to a random enemy
		private const string SelflessHero = "OG_221";   // Draenei, Deathrattle: random friendly minion gets Divine Shield
		private const string Pyroblast = "EX1_279";

		private static void Refill(Game g) => g.CurrentPlayer.UsedMana = 0;

		private static void PlayAnyTarget(Game g, IPlayable card)
		{
			PlayerTask task = g.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(o.Source, card));
			Assert.True(task != null, $"no PLAY_CARD option for {card.Card.Id}");
			Assert.True(g.Process(task));
		}

		// ---------------- EDR_525 Barbed Thorn ----------------

		[Fact]
		public void BarbedThorn_ExtraEyes_MakesTheWeaponPoisonousForThisTurnOnly()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "EDR_525", null, 1);
			Assert.True(g.Player1.Hero.Weapon.Poisonous);
			CardPlayTestHelper.Attack(g, g.Player1.Hero, yeti);
			Assert.Equal(Zone.GRAVEYARD, yeti.Zone.Type);
			CardPlayTestHelper.PassRound(g);
			Assert.False(g.Player1.Hero.Weapon.Poisonous);
		}

		[Fact]
		public void BarbedThorn_ExtraThorns_DeathrattleDamagesAllEnemiesForExactlyTwo()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "EDR_525", null, 2);
			Assert.False(g.Player1.Hero.Weapon.Poisonous);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Ooze); // destroys the enemy weapon
			Assert.Null(g.Player1.Hero.Weapon);
			Assert.Equal(3, yeti.Health);
			Assert.Equal(30 - 2, g.Player2.Hero.Health);
			Assert.Equal(30, g.Player1.Hero.Health);
		}

		// ---------------- CATA_481 Iso'rath ----------------

		[Fact]
		public void Isorath_DevoursTwoHandCardsGoesDormantAndReturnsThemOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.ClearDeck(g.Player2); // Naturalize gives the enemy two draws
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Yeti, g.Player2);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Croc, g.Player2);
			CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Raptor, g.Player2);
			Minion iso = FixtureGameBuilder.PlayMinion(g, "CATA_481");
			Assert.Equal(1, g.Player2.HandZone.Count);
			Assert.Equal(1, iso[GameTag.DORMANT]);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(1, iso[GameTag.DORMANT]);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(0, iso[GameTag.DORMANT]);
			int handBefore = g.Player2.HandZone.Count;
			FixtureGameBuilder.Kill(g, iso);
			Assert.Equal(handBefore + 2, g.Player2.HandZone.Count);
			foreach (string id in new[] { BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Croc, BoardAndWeaponFixture.Raptor })
				Assert.True(g.Player2.HandZone.Any(p => p.Card.Id == id), id);
		}

		[Fact]
		public void Isorath_WithAnEmptyEnemyHandStillGoesDormant()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.ROGUE);
			CardPlayTestHelper.Clear(g.Player2.HandZone);
			Minion iso = FixtureGameBuilder.PlayMinion(g, "CATA_481");
			Assert.Equal(1, iso[GameTag.DORMANT]);
			Assert.Equal(0, g.Player2.HandZone.Count);
		}

		// ---------------- TOY_822 Silk Stitching ----------------

		[Fact]
		public void SilkStitching_TheChosenMinionCastsTheDiscoveredSpellWhenItDies()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEATHKNIGHT);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TOY_822", yeti);
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.True(c.Type == CardType.SPELL && c.Cost <= 4));
			Card picked = offered[0];
			Assert.Equal(picked.Id, CardPlayTestHelper.Pick(g, 0).Card.Id);
			Assert.Contains(yeti.AppliedEnchantments, e => e.Card.Id == "TOY_822e");
			Assert.Equal(0, g.Player1.HandZone.Count(p => p.Card.Id == picked.Id));
			int last = g.IdEntityDic.Values.OfType<IPlayable>().Max(p => p.Id);
			FixtureGameBuilder.Kill(g, yeti);
			Assert.Contains(g.IdEntityDic.Values.OfType<Spell>(), sp => sp.Id > last && sp.Card.Id == picked.Id);
		}

		// ---------------- CATA_563 Crackling Cloudstrider ----------------

		[Fact]
		public void CracklingCloudstrider_AbsorbsASpellThatCostsFourOrLessAndCastsItOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			IPlayable intellect = CardPlayTestHelper.Hand(g, ArcaneIntellect);
			IPlayable fireball = CardPlayTestHelper.Hand(g, BoardAndWeaponFixture.Fireball);
			CardPlayTestHelper.Hand(g, Pyroblast);
			CardPlayTestHelper.PlayFromHand(g, "CATA_563");
			Assert.Equal(new[] { BoardAndWeaponFixture.Fireball, ArcaneIntellect }.OrderBy(i => i).ToArray(),
				CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).OrderBy(i => i).ToArray());
			IPlayable absorbed = g.IdEntityDic[g.Player1.Choice.Choices.First(id => g.IdEntityDic[id].Card.Id == ArcaneIntellect)];
			Assert.True(g.Process(ChooseTask.Pick(g.Player1, absorbed.Id)));
			Assert.Equal(new[] { BoardAndWeaponFixture.Fireball, Pyroblast }.OrderBy(i => i).ToArray(),
				g.Player1.HandZone.Select(p => p.Card.Id).OrderBy(i => i).ToArray());
			Minion strider = g.Player1.BoardZone.Single(m => m.Card.Id == "CATA_563");
			Assert.Contains(strider.AppliedEnchantments, e => e.Card.Id == "CATA_563e2");
			FixtureGameBuilder.Kill(g, strider);
			Assert.Equal(4, g.Player1.HandZone.Count); // Arcane Intellect drew two cards
		}

		// ---------------- GDB_136 Exarch Hataaru ----------------

		[Fact]
		public void ExarchHataaru_ThePlayedPickRepeatsTheDiscoverWithCostMinusOne()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "GDB_136");
			Card[] first = CardPlayTestHelper.ChoiceCards(g);
			Assert.All(first, c => Assert.Equal(CardType.SPELL, c.Type));
			IPlayable pick = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(Math.Max(0, pick.Card.Cost - 1), pick.Cost);
			Assert.Null(g.Player1.Choice);
			PlayAnyTarget(g, pick);
			Assert.NotNull(g.Player1.Choice);
			Card[] second = CardPlayTestHelper.ChoiceCards(g);
			Assert.All(second, c => Assert.Equal(CardType.SPELL, c.Type));
			Assert.Equal(3, second.Length);
			IPlayable pick2 = CardPlayTestHelper.Pick(g, 0);
			// registrations shift the pool: the second pick is now TTN_085, which costs (1) less per spell
			// school cast (the first pick, Mirror Entity, is Arcane). A fresh copy in hand carries the same hand effects
			// without the Discover reduction.
			IPlayable reference = CardPlayTestHelper.Hand(g, pick2.Card.Id);
			Assert.Equal(Math.Max(0, reference.Cost - 1), pick2.Cost);
		}

		[Fact]
		public void ExarchHataaru_APickNotPlayedThisTurnDoesNotRepeat()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "GDB_136");
			IPlayable pick = CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.PassRound(g);
			Assert.Null(g.Player1.Choice);
			PlayAnyTarget(g, pick);
			Assert.Null(g.Player1.Choice);
		}

		// ---------------- TLC_442 Submerged Map ----------------

		[Fact]
		public void SubmergedMap_PlayingTheMurlocOffersTheOtherTwo()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			CardPlayTestHelper.PlayFromHand(g, "TLC_442");
			Card[] offered = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.True(c.Type == CardType.MINION && c.IsRace(Race.MURLOC)));
			IPlayable pick = CardPlayTestHelper.Pick(g, 0);
			PlayAnyTarget(g, pick);
			Assert.NotNull(g.Player1.Choice);
			Assert.Equal(offered.Skip(1).Select(c => c.Id).OrderBy(i => i).ToArray(),
				CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).OrderBy(i => i).ToArray());
		}

		// ---------------- TIME_214 Flux Revenant ----------------

		[Fact]
		public void FluxRevenant_OwnNatureSpellGivesPlusTwoPlusOneInsteadOfDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion rev = CardPlayTestHelper.Board(g.Player1, "TIME_214");
			Assert.Equal(1, rev.AttackDamage);
			Assert.Equal(4, rev.Health);
			CardPlayTestHelper.PlayFromHand(g, LightningBolt, rev);
			Assert.Equal(3, rev.AttackDamage);
			Assert.Equal(5, rev.Health);
			Assert.Equal(0, rev.Damage);
		}

		[Fact]
		public void FluxRevenant_OtherSchoolsAndTheEnemysNatureSpellsStillDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion rev = CardPlayTestHelper.Board(g.Player1, "TIME_214");
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, rev);   // Arcane
			Assert.Equal(1, rev.Damage);
			Assert.Equal(1, rev.AttackDamage);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, LightningBolt, rev);  // the opponent's Nature spell
			Assert.Equal(4, rev.Damage);
			Assert.Equal(1, rev.AttackDamage);
		}

		// ---------------- EDR_529 Plucky Podling ----------------

		[Fact]
		public void PluckyPodling_PolymorphTurnsItIntoAMinionThatCostsTwoMoreThanTheSheep()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion podling = CardPlayTestHelper.Board(g.Player1, "EDR_529");
			CardPlayTestHelper.PlayFromHand(g, Polymorph, podling);
			Minion now = g.Player1.BoardZone.Single();
			Assert.NotEqual("EDR_529", now.Card.Id);
			Assert.Equal(CardType.MINION, now.Card.Type);
			Assert.Equal(1 + 2, now.Card.Cost);
		}

		[Fact]
		public void PluckyPodling_HexTurnsItIntoAMinionThatCostsTwoMoreThanTheFrog()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion podling = CardPlayTestHelper.Board(g.Player1, "EDR_529");
			CardPlayTestHelper.PlayFromHand(g, Hex, podling);
			Minion now = g.Player1.BoardZone.Single();
			Assert.NotEqual("EDR_529", now.Card.Id);
			Assert.Equal(0 + 2, now.Card.Cost);
		}

		[Fact]
		public void PluckyPodling_HandTransformPathAlsoCostsTwoMore()
		{
			Game control = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(control, BoardAndWeaponFixture.Raider);
			CardPlayTestHelper.PlayFromHand(control, GoldenMonkey);
			Card legend = control.Player1.HandZone.Single().Card;

			Game g = BoardAndWeaponFixture.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Hand(g, "EDR_529");
			CardPlayTestHelper.PlayFromHand(g, GoldenMonkey);
			Card now = g.Player1.HandZone.Single().Card;
			Assert.NotEqual("EDR_529", now.Id);
			Assert.Equal(CardType.MINION, now.Type);
			Assert.Equal(legend.Cost + 2, now.Cost);
		}

		[Fact]
		public void PluckyPodling_AnotherMinionTransformsNormally()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, Polymorph, yeti);
			Assert.Equal(1, g.Player1.BoardZone.Single().Card.Cost);
		}

		// ---------------- TIME_209 Muradin, High King ----------------

		[Fact]
		public void Muradin_TakesTheHammerFromTheDeckAndReturnsItToHandOnDeath()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			var deck = CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, "TIME_209t2", "TIME_209t");
			IPlayable hammer = deck[2];
			Minion muradin = FixtureGameBuilder.PlayMinion(g, "TIME_209");
			Assert.Equal(3 + 3, muradin.AttackDamage);
			Assert.Equal(2 + 4, muradin.Health);
			Assert.DoesNotContain(g.Player1.DeckZone, p => p.Card.Id == "TIME_209t");
			Assert.Equal(Zone.SETASIDE, hammer.Zone.Type);
			FixtureGameBuilder.Kill(g, muradin);
			Assert.Same(hammer, g.Player1.HandZone.Single(p => p.Card.Id == "TIME_209t"));
		}

		[Fact]
		public void Muradin_WithoutTheHammerInTheDeckStaysThreeTwo()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, "TIME_209t2");
			Minion muradin = FixtureGameBuilder.PlayMinion(g, "TIME_209");
			Assert.Equal(3, muradin.AttackDamage);
			Assert.Equal(2, muradin.Health);
			FixtureGameBuilder.Kill(g, muradin);
			Assert.DoesNotContain(g.Player1.HandZone, p => p.Card.Id == "TIME_209t");
		}

		[Fact]
		public void Muradin_FabledCardBringsItsBundleIntoTheDeck()
		{
			var g = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.SHAMAN,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = Enumerable.Repeat(Cards.FromId("TIME_209"), 1)
					.Concat(Enumerable.Repeat(Cards.FromId(BoardAndWeaponFixture.Yeti), 29)).ToList(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				FormatType = FormatType.FT_WILD,
				Logging = false
			});
			g.StartGame();
			Assert.Contains(g.Player1.DeckZone.Concat(g.Player1.HandZone), p => p.Card.Id == "TIME_209t");
			Assert.Contains(g.Player1.DeckZone.Concat(g.Player1.HandZone), p => p.Card.Id == "TIME_209t2");
		}

		[Fact]
		public void HighKingsHammer_DeathrattleShufflesItBackWithTwoMoreAttack()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(g, "TIME_209t");
			Assert.Equal(3, g.Player1.Hero.Weapon.AttackDamage);
			CardPlayTestHelper.EndTurn(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Ooze);
			Assert.Null(g.Player1.Hero.Weapon);
			IPlayable again = g.Player1.DeckZone.Single(p => p.Card.Id == "TIME_209t");
			Assert.Equal(5, ((Weapon)again).AttackDamage);
		}

		[Fact]
		public void AvatarForm_GivesTwoAttackAndTwoDamageToAllEnemiesAfterAttackingThisTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.SHAMAN);
			Minion yeti = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Yeti);
			Minion croc = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Croc);
			CardPlayTestHelper.PlayFromHand(g, "TIME_209t2", yeti);
			Assert.Equal(6, yeti.AttackDamage);
			CardPlayTestHelper.Attack(g, yeti, g.Player2.Hero);
			Assert.Equal(30 - 6 - 2, g.Player2.Hero.Health);
			Assert.Equal(1, croc.Health);
			CardPlayTestHelper.PassRound(g);
			Assert.Equal(4, yeti.AttackDamage);
		}

		// ---------------- GDB_131 Velen, Leader of the Exiled ----------------

		[Fact]
		public void Velen_DeathrattleTriggersBattlecriesAndDeathrattlesOfOtherPlayedDraenei()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			FixtureGameBuilder.PlayMinion(g, FlameJuggler);
			Assert.Equal(29, g.Player2.Hero.Health);
			FixtureGameBuilder.PlayMinion(g, SelflessHero);
			FixtureGameBuilder.PlayMinion(g, BoardAndWeaponFixture.Yeti);   // not a Draenei
			Refill(g);
			Minion velen = FixtureGameBuilder.PlayMinion(g, "GDB_131");
			Assert.DoesNotContain(g.Player1.BoardZone, m => m.HasDivineShield);
			FixtureGameBuilder.Kill(g, velen);
			Assert.Equal(28, g.Player2.Hero.Health);   // Flame Juggler's Battlecry again
			Assert.Equal(1, g.Player1.BoardZone.Count(m => m.HasDivineShield)); // Selfless Hero's Deathrattle
		}

		[Fact]
		public void Velen_AnotherVelenInTheHistoryDoesNotLoopForever()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion first = FixtureGameBuilder.PlayMinion(g, "GDB_131");
			Refill(g);
			Minion second = FixtureGameBuilder.PlayMinion(g, "GDB_131");
			FixtureGameBuilder.Kill(g, second);
			Assert.Equal(Zone.GRAVEYARD, second.Zone.Type);
			Assert.Equal(Zone.PLAY, first.Zone.Type);
		}

		[Fact]
		public void Velen_WithoutOtherDraeneiDoesNothing()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.PALADIN);
			Minion velen = FixtureGameBuilder.PlayMinion(g, "GDB_131");
			FixtureGameBuilder.Kill(g, velen);
			Assert.Equal(30, g.Player2.Hero.Health);
		}

		// ---------------- TLC_631 Unleash the Colossus ----------------

		[Fact]
		public void UnleashTheColossus_CountsExactlyTwoDamageToEnemiesOnYourTurn()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TLC_631");
			Spell quest = g.Player1.SecretZone.Quest;
			Assert.Equal(0, quest.QuestProgress);
			Minion croc = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc);      // 2 Attack
			Minion raptor = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Raptor);  // 3 Attack
			CardPlayTestHelper.Attack(g, croc, g.Player2.Hero);
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.Attack(g, raptor, g.Player2.Hero);
			Assert.Equal(1, quest.QuestProgress);
		}

		[Fact]
		public void UnleashTheColossus_TwelveHitsGiveTheColossusWhichDoublesEveryExactlyTwoDamage()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TLC_631");
			Minion[] crocs = Enumerable.Range(0, 6).Select(_ => CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Croc)).ToArray();
			foreach (Minion croc in crocs)
				CardPlayTestHelper.Attack(g, croc, g.Player2.Hero);
			Assert.Equal(6, g.Player1.SecretZone.Quest.QuestProgress);
			CardPlayTestHelper.PassRound(g);
			foreach (Minion croc in crocs)
				CardPlayTestHelper.Attack(g, croc, g.Player2.Hero);
			Assert.Null(g.Player1.SecretZone.Quest);
			Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TLC_631t");
			CardPlayTestHelper.PlayFromHand(g, "TLC_631t");
			int before = g.Player2.Hero.Health;
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.Attack(g, crocs[0], g.Player2.Hero);
			Assert.Equal(before - 4, g.Player2.Hero.Health);   // 2 + 2 more, the extra damage does not repeat
			Minion yeti = CardPlayTestHelper.Board(g.Player2, BoardAndWeaponFixture.Yeti);
			CardPlayTestHelper.Attack(g, crocs[1], yeti);
			Assert.Equal(4, yeti.Damage);
			Minion raptor = CardPlayTestHelper.Board(g.Player1, BoardAndWeaponFixture.Raptor);
			int heroBefore = g.Player2.Hero.Health;
			CardPlayTestHelper.Attack(g, raptor, g.Player2.Hero);
			Assert.Equal(heroBefore - 3, g.Player2.Hero.Health);
		}

		// ---------------- TLC_830 The Food Chain ----------------

		[Fact]
		public void TheFoodChain_NeedsABeastOfEachOfTheFourAttacksAndRewardsShokk()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TLC_830");
			Spell quest = g.Player1.SecretZone.Quest;
			CardPlayTestHelper.PlayFromHand(g, Grandmother);
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(g, Grandmother);   // the same Attack again
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Yeti);      // not a Beast
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Croc);      // 2 Attack
			Assert.Equal(1, quest.QuestProgress);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Raptor);
			Assert.Equal(2, quest.QuestProgress);
			CardPlayTestHelper.PassRound(g);
			CardPlayTestHelper.PlayFromHand(g, Tiger);
			Assert.Equal(3, quest.QuestProgress);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, Highmane);
			Assert.Null(g.Player1.SecretZone.Quest);
			Assert.Single(g.Player1.HandZone, p => p.Card.Id == "TLC_830t");
		}

		[Fact]
		public void Shokk_DiscoversAnyEightSixAndFourAttackBeastsForTwoMana()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(g, "TLC_830t");
			foreach (int attack in new[] { 8, 6, 4 })
			{
				Card[] offered = CardPlayTestHelper.ChoiceCards(g);
				Assert.All(offered, c => Assert.True(c.Type == CardType.MINION && c.IsRace(Race.BEAST) && c.ATK == attack));
				IPlayable pick = CardPlayTestHelper.Pick(g, 0);
				Assert.Equal(2, pick.Cost);
			}
			Assert.Null(g.Player1.Choice);
			Assert.Equal(3, g.Player1.HandZone.Count);
		}

		// ---------------- SW_450 Sorcerer's Gambit ----------------

		[Fact]
		public void SorcerersGambit_ThreeSchoolsAreThreeStepsAndEachSchoolCountsOnce()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.Deck(g.Player1, BoardAndWeaponFixture.Yeti, BoardAndWeaponFixture.Moonfire);
			CardPlayTestHelper.PlayFromHand(g, "SW_450");
			Spell stage = g.Player1.SecretZone.Quest;
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
			Assert.Equal(1, stage.QuestProgress);
			Refill(g);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Frostbolt, g.Player2.Hero);
			Assert.Equal(2, stage.QuestProgress);
			CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);   // Arcane completes the stage
			Assert.Equal("SW_450t", g.Player1.SecretZone.Quest.Card.Id);
			Assert.Contains(g.Player1.HandZone, p => p.Card.Id == BoardAndWeaponFixture.Moonfire);
		}

		[Fact]
		public void SorcerersGambit_AllThreeStagesEndWithSpellDamagePlusThree()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "SW_450");
			for (int stage = 0; stage < 3; stage++)
			{
				CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Frostbolt, g.Player2.Hero);
				CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Moonfire, g.Player2.Hero);
				CardPlayTestHelper.PlayFromHand(g, BoardAndWeaponFixture.Fireball, g.Player2.Hero);
				if (stage == 1)
					CardPlayTestHelper.Pick(g, 0);   // Stall for Time: Discover a spell
				CardPlayTestHelper.PassRound(g);
				if (g.Player1.Choice != null)
					CardPlayTestHelper.Pick(g, 0);
			}
			Assert.Null(g.Player1.SecretZone.Quest);
			IPlayable dawngrasp = g.Player1.HandZone.Single(p => p.Card.Id == "SW_450t4");
			CardPlayTestHelper.Play(g, dawngrasp);
			Assert.Equal(3, g.Player1.CurrentSpellPower);
		}

		// ---------------- EDR_517 Q'onzu ----------------

		[Fact]
		public void Qonzu_KeepTheDiscoveredSpell()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "EDR_517");
			Card[] spells = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, spells.Length);
			Assert.All(spells, c => Assert.Equal(CardType.SPELL, c.Type));
			IPlayable pick = CardPlayTestHelper.Pick(g, 0);
			Assert.Equal(new[] { "EDR_517A", "EDR_517B" }, CardPlayTestHelper.ChoiceCards(g).Select(c => c.Id).ToArray());
			CardPlayTestHelper.Pick(g, 0);
			Assert.Null(g.Player1.Choice);
			Assert.Same(g.Player1.HandZone, pick.Zone);
			Assert.Equal(1, g.Player1.HandZone.Count);
		}

		[Fact]
		public void Qonzu_PutTheDiscoveredSpellOnTopOfTheOpponentsDeck()
		{
			Game g = BoardAndWeaponFixture.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(g, "EDR_517");
			IPlayable pick = CardPlayTestHelper.Pick(g, 0);
			CardPlayTestHelper.Pick(g, 1);
			Assert.Equal(0, g.Player1.HandZone.Count);
			Assert.Same(pick, g.Player2.DeckZone.TopCard);
			Assert.Same(g.Player2, pick.Controller);
		}
	}
}
