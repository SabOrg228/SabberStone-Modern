// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneSilverfish.Adapter;
using SabberStoneSilverfish.Policy;

namespace SabberStoneCoreTest.AI
{
	public class ChoosePolicyFixTest
	{
		private const string BasicAggro = "basic-aggro";
		private const string Silverfish = "silverfish";

		private static Game CreateGame(CardClass player1Class = CardClass.WARRIOR, CardClass player2Class = CardClass.MAGE)
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player2Name = "PlayerB",
				Player1HeroClass = player1Class,
				Player2HeroClass = player2Class,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false,
				SkipMulligan = true,
				Logging = false,
				History = false,
				RandomSeed = 42
			});
			game.StartGame();
			ClearHand(game.Player1);
			ClearHand(game.Player2);
			game.Player1.BaseMana = 10;
			game.Player1.UsedMana = 0;
			game.Player1.TemporaryMana = 0;
			game.Player2.BaseMana = 10;
			game.Player2.UsedMana = 0;
			game.Player2.TemporaryMana = 0;
			return game;
		}

		private static void ClearHand(Controller controller)
		{
			foreach (var card in controller.HandZone.ToList())
				controller.HandZone.Remove(card);
		}

		private static void DisableHeroPower(Controller controller)
		{
			controller.HeroPowerDisabled = true;
		}

		private static IActionPolicy CreatePolicy(string name, SearchLimits limits = null)
		{
			limits = limits ?? new SearchLimits();
			if (name == BasicAggro)
				return new DeterministicSearchPolicy(42, limits, null, "basic-aggro-v1");
			if (name == Silverfish)
				return new SilverfishHeuristicPolicy(42, limits);
			throw new ArgumentException("Unknown policy: " + name, nameof(name));
		}

		private static int[] Offer(Game game, ChoiceAction action, params string[] cardNames)
		{
			Card[] cards = cardNames.Select(name =>
			{
				Card card = Cards.FromName(name);
				Assert.NotNull(card);
				return card;
			}).ToArray();
			Assert.True(Generic.CreateChoiceCards.Invoke(
				game.Player1,
				game.Player1.Hero,
				null,
				ChoiceType.GENERAL,
				action,
				cards,
				null));
			Assert.NotNull(game.Player1.Choice);
			return game.Player1.Choice.Choices.ToArray();
		}

		private static int ChosenEntityId(PolicyDecision decision)
		{
			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Equal(PlayerTaskType.CHOOSE, decision.Action.PlayerTaskType);
			var choose = Assert.IsType<ChooseTask>(decision.Action);
			Assert.Single(choose.Choices);
			return choose.Choices[0];
		}

		private static void AssertActionIsLegal(Game game, PolicyDecision decision)
		{
			Assert.NotNull(decision.Action);
			var legal = game.Player1.Options();
			Assert.Contains(legal, option =>
				ReferenceEquals(option, decision.Action) ||
				string.Equals(PolicyDecision.FormatActionId(option), decision.ActionId, StringComparison.Ordinal));
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void GeneralChoicePrefersNonFirstVisibleValue(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Equal(ids[1], ChosenEntityId(decision));
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			Assert.DoesNotContain("choice_fallback", decision.ReasonCodes);
			Assert.NotEqual("choice_recalculation", decision.TerminationReason);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void GeneralChoicePrefersFirstVisibleValue(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Boulderfist Ogre", "Wisp");

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Equal(ids[0], ChosenEntityId(decision));
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoicePermutationPreservesChosenEntityAndEngineOrder(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			int wispId = ids[0];
			int ogreId = ids[1];
			var policy = CreatePolicy(policyName);

			var first = policy.Decide(game);
			Assert.Equal(ogreId, ChosenEntityId(first));

			game.Player1.Choice.Choices = new List<int> { ogreId, wispId };
			var second = policy.Decide(game);

			Assert.Equal(ogreId, ChosenEntityId(second));
			Assert.Equal(new[] { ogreId, wispId }, game.Player1.Choice.Choices);
			AssertActionIsLegal(game, second);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoiceValueChangesWhenManaStateChanges(string policyName)
		{
			var highMana = CreateGame();
			DisableHeroPower(highMana.Player1);
			int[] highIds = Offer(highMana, ChoiceAction.HAND, "Boulderfist Ogre", "Bloodfen Raptor");
			var highDecision = CreatePolicy(policyName).Decide(highMana);
			Assert.Equal(highIds[0], ChosenEntityId(highDecision));

			var lowMana = CreateGame();
			DisableHeroPower(lowMana.Player1);
			lowMana.Player1.BaseMana = 2;
			lowMana.Player1.UsedMana = 0;
			int[] lowIds = Offer(lowMana, ChoiceAction.HAND, "Boulderfist Ogre", "Bloodfen Raptor");
			var lowDecision = CreatePolicy(policyName).Decide(lowMana);
			Assert.Equal(lowIds[1], ChosenEntityId(lowDecision));
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void DiscoverChoiceSelectsBestVisibleOffer(string policyName)
		{
			var game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
			IPlayable gift = Entity.FromCard(game.Player1, Cards.FromId("GIFT_07"), zone: game.Player1.HandZone);
			PlayerTask play = game.Player1.Options().First(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && ReferenceEquals(option.Source, gift));
			Assert.True(game.Process(play));
			Assert.NotNull(game.Player1.Choice);
			Assert.Equal(ChoiceAction.HAND, game.Player1.Choice.ChoiceAction);
			int[] ids = game.Player1.Choice.Choices.ToArray();
			Assert.Equal(3, ids.Length);
			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var decision = CreatePolicy(policyName).Decide(game);

			int chosen = ChosenEntityId(decision);
			Assert.Equal("EX1_407", game.IdEntityDic[chosen].Card.Id);
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void DredgeChoiceSelectsMostValuableTopCard(string policyName)
		{
			var game = CreateGame();
			Controller p1 = game.Player1;
			while (p1.DeckZone.Count > 0)
				p1.DeckZone.Remove(p1.DeckZone[0]);
			foreach (string name in new[] { "Wisp", "Bloodfen Raptor", "Stormwind Champion" })
				p1.DeckZone.Add(Entity.FromCard(p1, Cards.FromName(name)));

			var dredge = new DredgeTask();
			dredge.Process(in game, in p1, p1.Hero, null);
			Assert.NotNull(p1.Choice);
			Assert.Equal(ChoiceAction.DREDGE, p1.Choice.ChoiceAction);
			int[] ids = p1.Choice.Choices.ToArray();
			Assert.Equal(3, ids.Length);

			var decision = CreatePolicy(policyName).Decide(game);

			int chosen = ChosenEntityId(decision);
			Assert.Equal(ids[2], chosen);
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			Assert.True(game.Process(decision.Action));
			Assert.Equal(chosen, p1.DeckZone.TopCard.Id);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void SameCardIdEntitiesStayDistinctAndResolveByEntityId(string policyName)
		{
			var game = CreateGame();
			Controller p1 = game.Player1;
			Card card = Cards.FromName("Goldshire Footman");
			var weak = (Minion)Entity.FromCard(p1, card, zone: p1.SetasideZone);
			var strong = (Minion)Entity.FromCard(p1, card, zone: p1.SetasideZone);
			weak.AttackDamage = 1;
			weak.BaseHealth = 2;
			strong.AttackDamage = 6;
			strong.BaseHealth = 7;
			Assert.Equal(weak.Card.Id, strong.Card.Id);
			Assert.NotEqual(weak.Id, strong.Id);

			p1.Choice = new Choice(p1)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.HAND,
				SourceId = p1.Hero.Id,
				Choices = new List<int> { weak.Id, strong.Id }
			};

			var decision = CreatePolicy(policyName).Decide(game);

			int chosen = ChosenEntityId(decision);
			Assert.Equal(strong.Id, chosen);
			Assert.True(game.Process(decision.Action));
			Assert.Contains(p1.HandZone, entity => entity.Id == strong.Id && entity is Minion m && m.AttackDamage == 6);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void DuplicateCardEntitiesAreDeterministicAndResolvable(string policyName)
		{
			var game = CreateGame();
			Controller p1 = game.Player1;
			Card card = Cards.FromName("Goldshire Footman");
			var first = Entity.FromCard(p1, card, zone: p1.SetasideZone);
			var second = Entity.FromCard(p1, card, zone: p1.SetasideZone);
			p1.Choice = new Choice(p1)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.HAND,
				SourceId = p1.Hero.Id,
				Choices = new List<int> { first.Id, second.Id }
			};
			var policy = CreatePolicy(policyName);

			var decision = policy.Decide(game);
			int chosen = ChosenEntityId(decision);
			Assert.True(chosen == first.Id || chosen == second.Id);
			Assert.Contains("choice_evaluated", decision.ReasonCodes);

			var repeat = policy.Decide(game);
			Assert.Equal(chosen, ChosenEntityId(repeat));

			p1.Choice.Choices = new List<int> { second.Id, first.Id };
			var permuted = policy.Decide(game);
			Assert.Equal(chosen, ChosenEntityId(permuted));
			Assert.True(game.Process(permuted.Action));
			Assert.Contains(p1.HandZone, entity => entity.Id == chosen);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void SingleChoiceOptionIsEvaluatedAndApplied(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp");

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Equal(ids[0], ChosenEntityId(decision));
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			Assert.True(decision.Score > decision.StateScore - decision.Penalty);
			Assert.True(game.Process(decision.Action));
			Assert.Null(game.Player1.Choice);
			Assert.Contains(game.Player1.HandZone, entity => entity.Id == ids[0]);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoiceAtExactNodeBudgetAndWidthOneStillEvaluatesAllOffers(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var limits = new SearchLimits { MaxNodes = 3, MaxWidth = 1, MaxActionsPerTurn = 1 };

			var decision = CreatePolicy(policyName, limits).Decide(game);

			Assert.Equal(ids[1], ChosenEntityId(decision));
			Assert.True(decision.EvaluatedNodes <= 3);
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			Assert.DoesNotContain("choice_budget_exhausted", decision.ReasonCodes);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoicePartialBudgetMarksIncompleteEvaluation(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			Offer(game, ChoiceAction.HAND, "Wisp", "Bloodfen Raptor", "Boulderfist Ogre");
			var limits = new SearchLimits { MaxNodes = 3, MaxWidth = 1, MaxActionsPerTurn = 1 };

			var decision = CreatePolicy(policyName, limits).Decide(game);

			Assert.NotNull(decision.Action);
			Assert.True(decision.EvaluatedNodes <= 3);
			Assert.Equal("node_budget", decision.TerminationReason);
			Assert.Contains("choice_budget_exhausted", decision.ReasonCodes);
			Assert.DoesNotContain("choice_unevaluated_fallback", decision.ReasonCodes);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoiceNodeBudgetOneIsExplicitFallback(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var limits = new SearchLimits { MaxNodes = 1, MaxWidth = 1, MaxActionsPerTurn = 1 };

			var decision = CreatePolicy(policyName, limits).Decide(game);

			AssertActionIsLegal(game, decision);
			Assert.Equal(1, decision.EvaluatedNodes);
			Assert.Equal("node_budget", decision.TerminationReason);
			Assert.Contains("choice_unevaluated_fallback", decision.ReasonCodes);
			Assert.Contains("choice_budget_exhausted", decision.ReasonCodes);
			Assert.DoesNotContain("choice_evaluated", decision.ReasonCodes);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoiceZeroTimeBudgetIsExplicitFallback(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var limits = new SearchLimits { MaxNodes = 100, MaxWidth = 8, MaxActionsPerTurn = 2, MaxDecisionMilliseconds = 0 };

			var decision = CreatePolicy(policyName, limits).Decide(game);

			AssertActionIsLegal(game, decision);
			Assert.Equal("time_budget", decision.TerminationReason);
			Assert.Contains("choice_unevaluated_fallback", decision.ReasonCodes);
			Assert.Contains("choice_budget_exhausted", decision.ReasonCodes);
			Assert.DoesNotContain("choice_evaluated", decision.ReasonCodes);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChainedChoiceAndFollowingActionUseUpdatedState(string policyName)
		{
			var game = CreateGame();
			Controller p1 = game.Player1;
			DisableHeroPower(p1);
			int[] firstIds = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var nextWeak = Entity.FromCard(p1, Cards.FromName("Goldshire Footman"), zone: p1.SetasideZone);
			var nextStrong = Entity.FromCard(p1, Cards.FromName("Stormwind Champion"), zone: p1.SetasideZone);
			p1.Choice.NextChoice = new Choice(p1)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.HAND,
				SourceId = p1.Hero.Id,
				Choices = new List<int> { nextWeak.Id, nextStrong.Id }
			};

			var first = CreatePolicy(policyName).Decide(game);
			Assert.Equal(firstIds[1], ChosenEntityId(first));
			Assert.True(game.Process(first.Action));
			Assert.NotNull(p1.Choice);
			Assert.Equal(ChoiceAction.HAND, p1.Choice.ChoiceAction);

			var second = CreatePolicy(policyName).Decide(game);
			Assert.Equal(nextStrong.Id, ChosenEntityId(second));
			Assert.True(game.Process(second.Action));
			Assert.Contains(p1.HandZone, entity => entity.Id == nextStrong.Id);

			var following = CreatePolicy(policyName).Decide(game);
			Assert.Null(following.Error);
			Assert.NotNull(following.Action);
			Assert.Equal(PlayerTaskType.PLAY_CARD, following.Action.PlayerTaskType);
			Assert.Contains(following.Action.Source.Card.Name, new[] { "Boulderfist Ogre", "Stormwind Champion" });
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoiceEvaluationLeavesRootGameUnchanged(string policyName)
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var options = game.Player1.Options();
			List<string> optionIds = options.Select(PolicyDecision.FormatActionId).ToList();
			string hash = game.Hash();
			int cloneIndex = game.NextCloneIndex;
			int handCount = game.Player1.HandZone.Count;
			int boardCount = game.Player1.BoardZone.Count;
			int mana = game.Player1.RemainingMana;

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Equal(ids[1], ChosenEntityId(decision));
			Assert.Equal(hash, game.Hash());
			Assert.Equal(cloneIndex, game.NextCloneIndex);
			Assert.Equal(new[] { ids[0], ids[1] }, game.Player1.Choice.Choices);
			Assert.Equal(handCount, game.Player1.HandZone.Count);
			Assert.Equal(boardCount, game.Player1.BoardZone.Count);
			Assert.Equal(mana, game.Player1.RemainingMana);
			Assert.Contains(decision.ActionId, optionIds);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void RepeatedChoiceEvaluationIsDeterministic(string policyName)
		{
			var game1 = CreateGame();
			game1.Player1.BaseMana = 0;
			Offer(game1, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var game2 = CreateGame();
			game2.Player1.BaseMana = 0;
			Offer(game2, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");

			var decision1 = CreatePolicy(policyName).Decide(game1);
			var decision2 = CreatePolicy(policyName).Decide(game2);
			var repeat = CreatePolicy(policyName).Decide(game1);

			Assert.Equal(decision1.ActionId, decision2.ActionId);
			Assert.Equal(decision1.ActionId, repeat.ActionId);
			Assert.Equal(decision1.Score, decision2.Score);
			Assert.Equal(decision1.StateScore, decision2.StateScore);
			Assert.Equal(decision1.Penalty, decision2.Penalty);
			Assert.Equal(decision1.EvaluatedNodes, decision2.EvaluatedNodes);
			Assert.Equal(decision1.TerminationReason, decision2.TerminationReason);
			Assert.Equal(decision1.ReasonCodes.ToArray(), decision2.ReasonCodes.ToArray());
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChoiceInsideSearchBranchIsEvaluated(string policyName)
		{
			var game = CreateGame(CardClass.WARRIOR, CardClass.MAGE);
			DisableHeroPower(game.Player1);
			Entity.FromCard(game.Player1, Cards.FromId("GIFT_07"), zone: game.Player1.HandZone);

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Equal(PlayerTaskType.PLAY_CARD, decision.Action.PlayerTaskType);
			Assert.Equal("GIFT_07", decision.Action.Source.Card.Id);
			Assert.Contains("choice_evaluated", decision.ReasonCodes);
			AssertActionIsLegal(game, decision);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void InvalidChoiceEntityFailsClosed(string policyName)
		{
			var game = CreateGame();
			game.Player1.Choice = new Choice(game.Player1)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.HAND,
				SourceId = game.Player1.Hero.Id,
				Choices = new List<int> { 999999 }
			};

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Null(decision.Action);
			Assert.Equal("simulation_error", decision.TerminationReason);
			Assert.NotNull(decision.Error);
			Assert.Contains("simulation_error", decision.ReasonCodes);
		}

		[Fact]
		public void VisibleChoiceEvaluatorMarksMissingOptionAsFallback()
		{
			var before = new PolicyObservation
			{
				PerspectivePlayerId = 1,
				ActivePlayerId = 1,
				Choice = new PolicyChoiceView
				{
					ChoiceType = ChoiceType.GENERAL,
					ChoiceAction = ChoiceAction.HAND,
					Options = new List<PolicyCardView>()
				}
			};
			var after = new PolicyObservation { PerspectivePlayerId = 1, ActivePlayerId = 1 };
			var action = new ActionKey
			{
				Type = PlayerTaskType.CHOOSE,
				ControllerId = 1,
				ChoiceEntityIds = new List<int> { 123 }
			};

			ChoiceEvaluation evaluation = VisibleChoiceEvaluator.Evaluate(before, action, after);

			Assert.True(evaluation.UsedFallback);
			Assert.Contains("choice_fallback", evaluation.ReasonCodes);
			Assert.Contains("choice_option_missing", evaluation.ReasonCodes);
			Assert.DoesNotContain("choice_evaluated", evaluation.ReasonCodes);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void OrdinaryDecisionDoesNotTakeChoicePath(string policyName)
		{
			var game = CreateGame();
			var boar = (Minion)Entity.FromCard(game.Player1, Cards.FromName("Stonetusk Boar"), zone: game.Player1.BoardZone);
			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Equal(PlayerTaskType.MINION_ATTACK, decision.Action.PlayerTaskType);
			Assert.Same(game.Player2.Hero, decision.Action.Target);
			Assert.DoesNotContain("choice_evaluated", decision.ReasonCodes);
			Assert.DoesNotContain("choice_fallback", decision.ReasonCodes);
			Assert.NotEqual("choice_recalculation", decision.TerminationReason);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void ChooseOneRemainsPlayCardOption(string policyName)
		{
			var game = CreateGame(CardClass.DRUID, CardClass.MAGE);
			DisableHeroPower(game.Player1);
			Entity.FromCard(game.Player1, Cards.FromId("EX1_165"), zone: game.Player1.HandZone);
			var options = game.Player1.Options();
			Assert.Contains(options, option => option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.ChooseOne > 0);

			var decision = CreatePolicy(policyName).Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			AssertActionIsLegal(game, decision);
			Assert.Equal(PlayerTaskType.PLAY_CARD, decision.Action.PlayerTaskType);
			Assert.True(decision.Action.ChooseOne > 0);
			Assert.DoesNotContain("choice_evaluated", decision.ReasonCodes);
		}

		[Theory]
		[InlineData(BasicAggro)]
		[InlineData(Silverfish)]
		public void OldGodAbilityRemainsOrdinaryOption(string policyName)
		{
			var game = CreateGame(CardClass.WARLOCK, CardClass.MAGE);
			var enemy = (Minion)Entity.FromCard(game.Player2, Cards.FromId("EX1_561"), zone: game.Player2.BoardZone);
			enemy.BaseHealth = 30;
			enemy.Health = 30;
			Entity.FromCard(game.Player1, Cards.FromId("BE_013"), zone: game.Player1.BoardZone);
			var options = game.Player1.Options();
			Assert.Contains(options, option => option.PlayerTaskType == PlayerTaskType.OLD_GOD_ABILITY);

			var decision = CreatePolicy(policyName, new SearchLimits
			{
				MaxActionsPerTurn = 2,
				MaxWidth = 4,
				MaxNodes = 100
			}).Decide(game);

			Assert.Null(decision.Error);
			AssertActionIsLegal(game, decision);
			Assert.DoesNotContain("choice_evaluated", decision.ReasonCodes);
		}

		[Fact]
		public void RandomPolicyStillChoosesFromAllChoiceOffers()
		{
			var game = CreateGame();
			game.Player1.BaseMana = 0;
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var legalIds = game.Player1.Options().Select(PolicyDecision.FormatActionId).ToList();
			bool sawNonFirst = false;
			for (int seed = 0; seed < 12; seed++)
			{
				var decision = new RandomPolicy(seed).Decide(game);
				Assert.Null(decision.Error);
				Assert.Contains(decision.ActionId, legalIds);
				Assert.Equal("chosen", decision.TerminationReason);
				Assert.Contains("random_choice", decision.ReasonCodes);
				if (decision.Action is ChooseTask choose && choose.Choices.Single() == ids[1])
					sawNonFirst = true;
			}
			Assert.True(sawNonFirst);
		}

		[Fact]
		public void SilverfishAdapterResolvesChooseOptionEntity()
		{
			var game = CreateGame();
			int[] ids = Offer(game, ChoiceAction.HAND, "Wisp", "Boulderfist Ogre");
			var obs = PolicyObservationFactory.Create(game, game.Player1.Id);
			ActionKey key = ActionKey.From(ChooseTask.Pick(game.Player1, ids[1]));

			var view = SilverfishStateAdapter.AdaptAction(key, obs);

			Assert.NotNull(view);
			Assert.True(view.IsValid);
			Assert.NotNull(view.SourceCardResolution);
			Assert.Equal(Cards.FromName("Boulderfist Ogre").Id, view.SourceCardResolution.CardId);

			ActionKey missing = ActionKey.From(ChooseTask.Pick(game.Player1, 999999));
			var missingView = SilverfishStateAdapter.AdaptAction(missing, obs);
			Assert.NotNull(missingView);
			Assert.True(missingView.IsValid);
			Assert.Null(missingView.SourceCardResolution);
		}
	}
}
