// SPDX-License-Identifier: AGPL-3.0-or-later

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
	/// Prepare. A second action over a card in hand (BlockType DECK_ACTION in the replays, like Forge):
	/// the player pays min(remaining mana, cost - 1) with a minimum of 1, the card gets a discount of paid + 1, and it
	/// can't be played for the rest of that turn. Prepare is not a played card. A card can be prepared once. The mark is
	/// read from the entity (Wanted Poster gives it). Jailbird in hand follows with the same discount.
	/// Every effect goes through Options() -> PREPARE / PLAY_CARD -> Game.Process.
	/// </summary>
	public class PrepareTest
	{
		private const string Auctioneer = "JAIL_718";   // 9 mana 4/4, whenever you cast a spell, draw a card
		private const string Improviser = "JAIL_321";   // 5 mana 4/4, battlecry: if you cast a spell this turn, cast two Mage secrets
		private const string Poster = "CAP_407";        // 2 mana spell, discover a 5+ cost minion, give it Prepare
		private const string Hound = "JAIL_435";        // 7 mana 4/12 Beast, battlecry: force enemy minions to attack this
		private const string Sawbones = "JAIL_444";     // 5 mana 5/3, battlecry: destroy your other minions, draw and refresh for each
		private const string Jailbird = "JAIL_453";     // 5 mana 3/4 Taunt, follows your Prepare
		private const string CodeViolet = "JAIL_735";   // 7 mana spell, summon an 8-cost minion (twice after 3 other spells)
		private const string HoldThemOff = "JAIL_913";  // 5 mana spell, +5/+5 and Lifesteal to a minion
		private const string Smuggler = "JAIL_998";     // 3 mana 2/2, battlecry: friendly minion +2 Attack and Rush

		private static PlayerTask PrepareOption(Game game, IPlayable card) =>
			game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.PREPARE && ReferenceEquals(o.Source, card));

		private static void Prepare(Game game, IPlayable card)
		{
			PlayerTask task = PrepareOption(game, card);
			Assert.True(task != null, $"no PREPARE option for {card.Card.Id}");
			Assert.True(game.Process(task));
		}

		private static void SetMana(Game game, int remaining) =>
			game.Player1.UsedMana = game.Player1.BaseMana - remaining;

		private static Game NewGame(CardClass cls = CardClass.MAGE)
		{
			Game game = MinionPlayFixture.NewGame(cls);
			SetMana(game, 10);
			return game;
		}

		// ---------------- subsystem ----------------

		[Fact]
		public void Prepare_IsASecondOptionOverTheCard_NotAPlay()
		{
			Game game = NewGame();
			IPlayable smuggler = CardPlayTestHelper.Hand(game, Smuggler);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, smuggler));
			Assert.NotNull(PrepareOption(game, smuggler));
			Assert.Single(game.Player1.Options(), o => o.PlayerTaskType == PlayerTaskType.PREPARE);
		}

		[Fact]
		public void Prepare_CardWithoutPrepare_HasNoOption()
		{
			Game game = NewGame();
			IPlayable yeti = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			Assert.Null(PrepareOption(game, yeti));
		}

		[Theory]
		//          card         mana  paid  cost after
		[InlineData(Smuggler,    10,   2,    0)]   // cost 3: paid 2, discount 3 (replay)
		[InlineData(HoldThemOff, 10,   4,    0)]   // cost 5: paid 4, discount 5 (replay)
		[InlineData(Hound,       10,   6,    0)]   // cost 7: paid 6, discount 7 (replay)
		[InlineData(Auctioneer,  4,    4,    4)]   // cost 9, mana 4: paid 4, discount 5 (replay)
		[InlineData(Sawbones,    1,    1,    3)]   // cost 5, mana 1: paid 1, discount 2 (replay: 7 -> 5)
		[InlineData(Sawbones,    3,    3,    1)]
		[InlineData(Sawbones,    10,   4,    0)]
		public void Prepare_PaysMinOfManaAndCostMinusOne_AndDiscountsByPaidPlusOne(string id, int mana, int paid, int costAfter)
		{
			Game game = NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, id);
			SetMana(game, mana);
			int spent = game.Player1.TotalManaSpentThisGame;

			Prepare(game, card);

			Assert.Equal(mana - paid, game.Player1.RemainingMana);
			Assert.Equal(spent + paid, game.Player1.TotalManaSpentThisGame);
			Assert.Equal(costAfter, card.Cost);
		}

		[Fact]
		public void Prepare_NeedsAtLeastOneMana()
		{
			Game game = NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, Smuggler);
			SetMana(game, 0);
			Assert.Null(PrepareOption(game, card));
			SetMana(game, 1);
			Assert.NotNull(PrepareOption(game, card));
		}

		[Fact]
		public void Prepare_CostOneCard_PaysOne_DiscountsTwo()
		{
			Game game = NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, Smuggler);
			card.Cost = 1;
			Prepare(game, card);
			Assert.Equal(9, game.Player1.RemainingMana);
			Assert.Equal(0, card.Cost);
		}

		[Fact]
		public void Prepare_IsNotAPlayedCard()
		{
			Game game = NewGame();
			IPlayable card = CardPlayTestHelper.Hand(game, Smuggler);
			int played = game.Player1.NumCardsPlayedThisTurn;
			int history = game.Player1.CardsPlayedThisTurn.Count;
			Prepare(game, card);
			Assert.Equal(played, game.Player1.NumCardsPlayedThisTurn);
			Assert.Equal(history, game.Player1.CardsPlayedThisTurn.Count);
			Assert.Same(game.Player1.HandZone, card.Zone);
		}

		[Fact]
		public void Prepare_TheCardCantBePlayedThisTurn_ButNextTurnAtTheReducedCost()
		{
			Game game = NewGame();
			IPlayable smuggler = CardPlayTestHelper.Hand(game, Smuggler);
			Prepare(game, smuggler);
			Assert.Equal(0, smuggler.Cost);
			Assert.Null(CardPlayTestHelper.PlayOption(game, smuggler));
			Assert.False(smuggler.IsPlayableByPlayer);

			CardPlayTestHelper.PassRound(game);

			Assert.NotNull(CardPlayTestHelper.PlayOption(game, smuggler));
			Assert.True(smuggler.IsPlayableByPlayer);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, smuggler);
			Assert.Same(game.Player1.BoardZone, smuggler.Zone);
			Assert.Equal(mana, game.Player1.RemainingMana);
		}

		[Fact]
		public void Prepare_PartialDiscount_NextTurnPaysTheRest()
		{
			Game game = NewGame();
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 1);
			Prepare(game, bones);
			Assert.Equal(3, bones.Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(3, bones.Cost);
			int mana = game.Player1.RemainingMana;
			CardPlayTestHelper.Play(game, bones);
			Assert.Equal(mana - 3, game.Player1.RemainingMana);
		}

		[Fact]
		public void Prepare_OnlyOncePerCard()
		{
			Game game = NewGame();
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 1);
			Prepare(game, bones);
			SetMana(game, 10);
			Assert.Null(PrepareOption(game, bones));
			CardPlayTestHelper.PassRound(game);
			Assert.Null(PrepareOption(game, bones));
		}

		[Fact]
		public void Prepare_OtherCardsOfTheHandStayPlayable()
		{
			Game game = NewGame();
			IPlayable smuggler = CardPlayTestHelper.Hand(game, Smuggler);
			IPlayable yeti = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			Prepare(game, smuggler);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, yeti));
		}

		[Fact]
		public void Prepare_OnlyOnYourOwnTurn()
		{
			Game game = NewGame();
			IPlayable theirs = CardPlayTestHelper.Hand(game, Smuggler, game.Player2);
			Assert.Null(PrepareOption(game, theirs));
			Assert.Empty(game.Player2.Options());
		}

		[Fact]
		public void Prepare_State_SurvivesCloning()
		{
			Game game = NewGame();
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 3);
			Prepare(game, bones);

			Game clone = game.Clone();
			IPlayable cloned = clone.IdEntityDic[bones.Id];
			Assert.Equal(1, cloned.Cost);
			Assert.Equal(game.Player1.RemainingMana, clone.Player1.RemainingMana);
			Assert.Null(CardPlayTestHelper.PlayOption(clone, cloned));
			Assert.Null(PrepareOption(clone, cloned));

			CardPlayTestHelper.PassRound(clone);
			Assert.NotNull(CardPlayTestHelper.PlayOption(clone, cloned));
			Assert.Null(CardPlayTestHelper.PlayOption(game, bones));
		}

		[Fact]
		public void Prepare_Option_ProcessedOnAClone_LeavesTheOriginalAlone()
		{
			Game game = NewGame();
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 3);

			Game clone = game.Clone();
			IPlayable cloned = clone.IdEntityDic[bones.Id];
			Prepare(clone, cloned);

			Assert.Equal(1, cloned.Cost);
			Assert.Equal(0, clone.Player1.RemainingMana);
			Assert.Equal(5, bones.Cost);
			Assert.Equal(3, game.Player1.RemainingMana);
			Assert.NotNull(PrepareOption(game, bones));
		}

		// An option built on the original game can be processed on its clone (Game.Process rebinds by entity id).
		[Fact]
		public void Prepare_Option_OfTheOriginal_CanBeProcessedOnTheClone()
		{
			Game game = NewGame();
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 3);
			PlayerTask task = PrepareOption(game, bones);
			Game clone = game.Clone();
			Assert.True(clone.Process(task));
			Assert.Equal(1, clone.IdEntityDic[bones.Id].Cost);
			Assert.Equal(5, bones.Cost);
		}

		[Fact]
		public void Prepare_OptionsPrintWithoutThrowing()
		{
			Game game = NewGame();
			IPlayable smuggler = CardPlayTestHelper.Hand(game, Smuggler);
			PlayerTask prepare = PrepareOption(game, smuggler);
			Assert.StartsWith("[PREPARE]", prepare.ToString());
			Assert.Contains("prepare", prepare.FullPrint());
		}

		// Existing defect: PlayerTask.ToString() had no case for FORGE and threw.
		[Fact]
		public void Forge_OptionPrintsWithoutThrowing()
		{
			Game game = NewGame();
			IPlayable forgeable = CardPlayTestHelper.Hand(game, "TTN_042");
			PlayerTask forge = game.Player1.Options().Single(o =>
				o.PlayerTaskType == PlayerTaskType.FORGE && ReferenceEquals(o.Source, forgeable));
			Assert.StartsWith("[FORGE]", forge.ToString());
		}

		// ---------------- Jailbird ----------------

		[Fact]
		public void Jailbird_HoldingIt_ReducesItsCostByTheSameAmount()
		{
			Game game = NewGame();
			IPlayable bird = CardPlayTestHelper.Hand(game, Jailbird);
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 1);
			Prepare(game, bones);   // discount 2
			Assert.Equal(3, bones.Cost);
			Assert.Equal(3, bird.Cost);
		}

		[Fact]
		public void Jailbird_FullDiscount_MakesItFree()
		{
			Game game = NewGame();
			IPlayable bird = CardPlayTestHelper.Hand(game, Jailbird);
			IPlayable hound = CardPlayTestHelper.Hand(game, Hound);
			Prepare(game, hound);   // discount 7
			Assert.Equal(0, bird.Cost);
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, bird));   // Jailbird itself was not prepared: playable now
		}

		[Fact]
		public void Jailbird_EveryCopyInHandFollows_OtherCardsDont()
		{
			Game game = NewGame();
			IPlayable bird1 = CardPlayTestHelper.Hand(game, Jailbird);
			IPlayable bird2 = CardPlayTestHelper.Hand(game, Jailbird);
			IPlayable yeti = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 1);
			Prepare(game, bones);
			Assert.Equal(3, bird1.Cost);
			Assert.Equal(3, bird2.Cost);
			Assert.Equal(4, yeti.Cost);
		}

		[Fact]
		public void Jailbird_OnTheBoard_DoesNotFollow()
		{
			Game game = NewGame();
			Minion bird = CardPlayTestHelper.Board(game.Player1, Jailbird);
			IPlayable bones = CardPlayTestHelper.Hand(game, Sawbones);
			SetMana(game, 1);
			Prepare(game, bones);
			Assert.Equal(5, bird.Card.Cost);
			Assert.Equal(5, bird.Cost);
		}

		[Fact]
		public void Jailbird_IsATauntMinion()
		{
			Game game = NewGame();
			Minion bird = FixtureGameBuilder.PlayMinion(game, Jailbird);
			Assert.True(bird.HasTaunt);
			Assert.Equal(3, bird.AttackDamage);
			Assert.Equal(4, bird.Health);
		}

		// ---------------- JAIL_718 Black Market Auctioneer ----------------

		[Fact]
		public void Auctioneer_WheneverYouCastASpell_DrawsACard()
		{
			Game game = NewGame();
			FixtureGameBuilder.PlayMinion(game, Auctioneer);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Auctioneer_PlayingAMinion_DrawsNothing()
		{
			Game game = NewGame();
			FixtureGameBuilder.PlayMinion(game, Auctioneer);
			int hand = game.Player1.HandZone.Count;
			FixtureGameBuilder.PlayMinion(game, MinionPlayFixture.Raider);
			Assert.Equal(hand, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Auctioneer_TheOpponentsSpells_DrawNothing()
		{
			Game game = NewGame();
			FixtureGameBuilder.PlayMinion(game, Auctioneer);
			CardPlayTestHelper.EndTurn(game);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player1.Hero);
			Assert.Equal(hand, game.Player1.HandZone.Count);
		}

		[Fact]
		public void Auctioneer_PreparedThenPlayed_NextTurn()
		{
			Game game = NewGame();
			IPlayable auctioneer = CardPlayTestHelper.Hand(game, Auctioneer);
			Prepare(game, auctioneer);   // pays 8, discount 9
			Assert.Equal(0, auctioneer.Cost);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.Play(game, auctioneer);
			int hand = game.Player1.HandZone.Count;
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			Assert.Equal(hand + 1, game.Player1.HandZone.Count);
		}

		// ---------------- JAIL_321 Tricksy Improviser ----------------

		private static Card[] MageSecrets(int n) =>
			Cards.AllWild.Where(c => c.Class == CardClass.MAGE && c.IsSecret && c.Implemented && c.Type == CardType.SPELL)
				.Take(n).ToArray();

		[Fact]
		public void Improviser_AfterCastingASpell_CastsTwoRandomMageSecrets()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			FixtureGameBuilder.PlayMinion(game, Improviser);
			Spell[] secrets = game.Player1.SecretZone.ToArray();
			Assert.Equal(2, secrets.Length);
			Assert.All(secrets, s => Assert.True(s.Card.IsSecret && s.Card.Class == CardClass.MAGE));
			Assert.NotEqual(secrets[0].Card.Id, secrets[1].Card.Id);
		}

		[Fact]
		public void Improviser_NoSpellThisTurn_CastsNothing()
		{
			Game game = NewGame();
			FixtureGameBuilder.PlayMinion(game, Improviser);
			Assert.Equal(0, game.Player1.SecretZone.Count);
		}

		[Fact]
		public void Improviser_SpellCastLastTurn_DoesNotCount()
		{
			Game game = NewGame();
			CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			FixtureGameBuilder.PlayMinion(game, Improviser);
			Assert.Equal(0, game.Player1.SecretZone.Count);
		}

		[Theory]
		[InlineData(4, 5)]   // room for one: the second cast is skipped
		[InlineData(5, 5)]   // full zone: nothing is cast
		public void Improviser_FullSecretZone_CastsOnlyWhatFits(int before, int after)
		{
			Game game = NewGame();
			foreach (Card secret in MageSecrets(before))
			{
				game.Player1.UsedMana = 0;
				CardPlayTestHelper.PlayFromHand(game, secret.Id);
			}
			Assert.Equal(before, game.Player1.SecretZone.Count);
			game.Player1.UsedMana = 0;
			FixtureGameBuilder.PlayMinion(game, Improviser);
			Assert.Equal(after, game.Player1.SecretZone.Count);
		}

		// ---------------- CAP_407 Wanted Poster ----------------

		[Fact]
		public void WantedPoster_DiscoversAMinionThatCostsFiveOrMore_AndGivesItPrepare()
		{
			Game game = NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, Poster));
			Card[] choices = CardPlayTestHelper.ChoiceCards(game);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c =>
			{
				Assert.Equal(CardType.MINION, c.Type);
				Assert.True(c.Cost >= 5, $"{c.Id} costs {c.Cost}");
			});
			Assert.Equal(3, choices.Select(c => c.Id).Distinct().Count());

			IPlayable picked = CardPlayTestHelper.Pick(game);
			Assert.Same(game.Player1.HandZone, picked.Zone);
			Assert.NotNull(PrepareOption(game, picked));
		}

		[Fact]
		public void WantedPoster_TheGivenPrepare_FollowsTheFormula()
		{
			Game game = NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, Poster));
			IPlayable picked = CardPlayTestHelper.Pick(game);
			int cost = picked.Cost;
			SetMana(game, 10);
			Prepare(game, picked);
			int paid = System.Math.Min(10, cost - 1);
			Assert.Equal(10 - paid, game.Player1.RemainingMana);
			Assert.Equal(System.Math.Max(0, cost - (paid + 1)), picked.Cost);
			Assert.Null(CardPlayTestHelper.PlayOption(game, picked));
		}

		[Fact]
		public void WantedPoster_OtherCardsOfTheHand_GetNoPrepare()
		{
			Game game = NewGame();
			IPlayable yeti = CardPlayTestHelper.Hand(game, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, Poster));
			CardPlayTestHelper.Pick(game);
			Assert.Null(PrepareOption(game, yeti));
		}

		// ---------------- JAIL_435 Rampaging Hound ----------------

		[Fact]
		public void Hound_Battlecry_ForcesAllEnemyMinionsToAttackIt()
		{
			Game game = NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);       // 4/5
			Minion raider = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);   // 2/1
			Minion hound = FixtureGameBuilder.PlayMinion(game, Hound);
			Assert.Equal(4 + 2, hound.Damage);
			Assert.Equal(4, yeti.Damage);
			Assert.True(raider.Zone is GraveyardZone);
			Assert.Same(game.Player1.BoardZone, hound.Zone);
		}

		[Fact]
		public void Hound_NoEnemyMinions_NothingHappens()
		{
			Game game = NewGame();
			Minion hound = FixtureGameBuilder.PlayMinion(game, Hound);
			Assert.Equal(0, hound.Damage);
			Assert.Equal(0, game.Player2.Hero.Damage);
		}

		[Fact]
		public void Hound_FriendlyMinionsDontAttack()
		{
			Game game = NewGame();
			Minion mine = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			FixtureGameBuilder.PlayMinion(game, Hound);
			Assert.Equal(0, mine.Damage);
		}

		// ---------------- JAIL_444 Sawbones ----------------

		[Fact]
		public void Sawbones_Battlecry_DestroysOtherFriendlyMinions_DrawsAndRefreshesForEach()
		{
			Game game = NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			Minion raider = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			int hand = game.Player1.HandZone.Count;
			Minion bones = FixtureGameBuilder.PlayMinion(game, Sawbones);
			Assert.True(yeti.Zone is GraveyardZone);
			Assert.True(raider.Zone is GraveyardZone);
			Assert.Same(game.Player1.BoardZone, bones.Zone);
			Assert.Same(game.Player2.BoardZone, enemy.Zone);
			Assert.Equal(1, game.Player1.BoardZone.Count);
			Assert.Equal(hand + 2, game.Player1.HandZone.Count);
			Assert.Equal(10 - 5 + 2, game.Player1.RemainingMana);
		}

		[Fact]
		public void Sawbones_NoOtherMinions_DrawsNothing()
		{
			Game game = NewGame();
			int hand = game.Player1.HandZone.Count;
			FixtureGameBuilder.PlayMinion(game, Sawbones);
			Assert.Equal(hand, game.Player1.HandZone.Count);
			Assert.Equal(10 - 5, game.Player1.RemainingMana);
		}

		[Fact]
		public void Sawbones_DestroyedMinionsDeathrattlesTrigger()
		{
			Game game = NewGame();
			CardPlayTestHelper.Board(game.Player1, "EX1_534");   // Savannah Highmane: Deathrattle: summon two 2/2 Hyenas
			FixtureGameBuilder.PlayMinion(game, Sawbones);
			Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "EX1_534t"));
		}

		// ---------------- JAIL_735 Code Violet ----------------

		private static void CastMoonfires(Game game, int n)
		{
			for (int i = 0; i < n; i++)
				CardPlayTestHelper.PlayFromHand(game, MinionPlayFixture.Moonfire, game.Player2.Hero);
		}

		private static int EightCost(Game game) => game.Player1.BoardZone.Count(m => m.Card.Cost == 8);

		[Fact]
		public void CodeViolet_SummonsAnEightCostMinion()
		{
			Game game = NewGame();
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, CodeViolet));
			Assert.Equal(1, EightCost(game));
		}

		[Theory]
		[InlineData(0, 1)]
		[InlineData(2, 1)]
		[InlineData(3, 2)]
		[InlineData(4, 2)]
		public void CodeViolet_ThreeOtherSpellsThisTurn_SummonsAgain(int others, int expected)
		{
			Game game = NewGame();
			CastMoonfires(game, others);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, CodeViolet));
			Assert.Equal(expected, EightCost(game));
		}

		[Fact]
		public void CodeViolet_SpellsOfTheLastTurnDontCount()
		{
			Game game = NewGame();
			CastMoonfires(game, 3);
			CardPlayTestHelper.PassRound(game);
			CastMoonfires(game, 2);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, CodeViolet));
			Assert.Equal(1, EightCost(game));
		}

		[Fact]
		public void CodeViolet_FullBoard_SummonsNothingMore()
		{
			Game game = NewGame();
			for (int i = 0; i < 7; i++)
				CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Raider);
			CardPlayTestHelper.Play(game, CardPlayTestHelper.Hand(game, CodeViolet));
			Assert.Equal(7, game.Player1.BoardZone.Count);
		}

		// ---------------- JAIL_913 Hold Them Off! ----------------

		[Fact]
		public void HoldThemOff_GivesAMinionPlusFivePlusFiveAndLifesteal()
		{
			Game game = NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, HoldThemOff, yeti);
			Assert.Equal(9, yeti.AttackDamage);
			Assert.Equal(10, yeti.Health);
			Assert.True(yeti.HasLifeSteal);
		}

		[Fact]
		public void HoldThemOff_CanTargetAnEnemyMinion()
		{
			Game game = NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Raider);
			CardPlayTestHelper.PlayFromHand(game, HoldThemOff, enemy);
			Assert.Equal(7, enemy.AttackDamage);
			Assert.True(enemy.HasLifeSteal);
		}

		[Fact]
		public void HoldThemOff_NeedsAMinionTarget()
		{
			Game game = NewGame();
			IPlayable spell = CardPlayTestHelper.Hand(game, HoldThemOff);
			Assert.Null(CardPlayTestHelper.PlayOption(game, spell));
			Assert.NotNull(PrepareOption(game, spell));
		}

		// ---------------- JAIL_998 Defias Smuggler ----------------

		[Fact]
		public void Smuggler_Battlecry_GivesAFriendlyMinionPlusTwoAttackAndRush()
		{
			Game game = NewGame();
			Minion yeti = CardPlayTestHelper.Board(game.Player1, MinionPlayFixture.Yeti);
			CardPlayTestHelper.PlayFromHand(game, Smuggler, yeti);
			Assert.Equal(6, yeti.AttackDamage);
			Assert.True(yeti.IsRush);
		}

		[Fact]
		public void Smuggler_CantTargetAnEnemyMinion()
		{
			Game game = NewGame();
			Minion enemy = CardPlayTestHelper.Board(game.Player2, MinionPlayFixture.Yeti);
			IPlayable smuggler = CardPlayTestHelper.Hand(game, Smuggler);
			Assert.Null(CardPlayTestHelper.PlayOption(game, smuggler, enemy));
			Assert.NotNull(CardPlayTestHelper.PlayOption(game, smuggler));
		}

		[Fact]
		public void Smuggler_NoOtherMinion_PlaysWithoutTarget()
		{
			Game game = NewGame();
			Minion smuggler = FixtureGameBuilder.PlayMinion(game, Smuggler);
			Assert.Equal(2, smuggler.AttackDamage);
			Assert.False(smuggler.IsRush);
		}
	}
}
