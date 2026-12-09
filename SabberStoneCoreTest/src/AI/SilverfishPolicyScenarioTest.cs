// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Score;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Adapter;
using SabberStoneSilverfish.Compatibility;
using SabberStoneSilverfish.Oracle;
using SabberStoneSilverfish.Policy;

namespace SabberStoneCoreTest.AI
{
	public class SilverfishPolicyScenarioTest
	{
		private const string CoinId = "GAME_005";
		private const string SilenceId = "EX1_332";

		private static Game CreateControlledGame()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player2Name = "PlayerB",
				Player1HeroClass = CardClass.PALADIN,
				Player2HeroClass = CardClass.PALADIN,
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

		private static IPlayable AddHand(Controller controller, string cardName)
		{
			return Entity.FromCard(controller, Cards.FromName(cardName), zone: controller.HandZone);
		}

		private static IPlayable AddHandById(Controller controller, string cardId)
		{
			return Entity.FromCard(controller, Cards.FromId(cardId), zone: controller.HandZone);
		}

		private static Minion AddBoard(Controller controller, string cardName)
		{
			return (Minion)Entity.FromCard(controller, Cards.FromName(cardName), zone: controller.BoardZone);
		}

		private static SilverfishHeuristicPolicy CreatePolicy(long seed = 42)
		{
			return new SilverfishHeuristicPolicy(seed, new SearchLimits
			{
				MaxActionsPerTurn = 10,
				MaxWidth = 32,
				MaxNodes = 5000,
				MaxDecisionMilliseconds = null
			});
		}

		private static PenaltyResult EvaluateOracle(Game game, ActionKey actionKey)
		{
			var obs = PolicyObservationFactory.Create(game, game.CurrentPlayer.Id);
			var oracle = new SilverfishPenaltyOracle();
			var before = SilverfishStateAdapter.Adapt(obs);
			var action = SilverfishActionAdapter.Adapt(actionKey, obs);
			return oracle.EvaluateAction(before, action, before);
		}

		[Fact]
		public void ChargeMinionAttacksBeforeEndTurn()
		{
			var game = CreateControlledGame();
			var boar = AddBoard(game.Player1, "Stonetusk Boar");
			Assert.False(boar.IsExhausted);

			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var decision = CreatePolicy().Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Equal(PlayerTaskType.MINION_ATTACK, decision.Action.PlayerTaskType);
			Assert.Same(game.Player2.Hero, decision.Action.Target);
		}

		[Fact]
		public void CoinWithoutEnabledFollowupIsPenalized()
		{
			var game = CreateControlledGame();
			AddHandById(game.Player1, CoinId);
			AddHand(game.Player1, "Stormwind Champion");
			game.Player1.BaseMana = 1;
			game.Player1.UsedMana = 0;

			var coin = game.Player1.HandZone.First(c => c.Card.Id == CoinId);
			var coinKey = ActionKey.From(PlayCardTask.Any(game.Player1, coin, null, -1, 0, false));

			var result = EvaluateOracle(game, coinKey);

			Assert.Contains("coin_without_followup", result.ReasonCodes);
			Assert.True(result.Value >= 50);

			var decision = CreatePolicy().Decide(game);
			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Equal(PlayerTaskType.END_TURN, decision.Action.PlayerTaskType);
		}

		[Fact]
		public void CoinThatEnablesCardPlayIsNotBlanketPenalized()
		{
			var game = CreateControlledGame();
			AddHandById(game.Player1, CoinId);
			AddHand(game.Player1, "Bloodfen Raptor");
			game.Player1.BaseMana = 1;
			game.Player1.UsedMana = 0;

			var coin = game.Player1.HandZone.First(c => c.Card.Id == CoinId);
			var coinKey = ActionKey.From(PlayCardTask.Any(game.Player1, coin, null, -1, 0, false));

			var result = EvaluateOracle(game, coinKey);

			Assert.DoesNotContain("coin_without_followup", result.ReasonCodes);
			Assert.True(result.Value < 50);
		}

		[Fact]
		public void FriendlySilenceOnPositiveMinionIsPenalized()
		{
			var game = CreateControlledGame();
			var footman = AddBoard(game.Player1, "Goldshire Footman");
			AddHand(game.Player1, "Silence");
			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var silence = game.Player1.HandZone.First(c => c.Card.Id == SilenceId);
			var silenceKey = ActionKey.From(PlayCardTask.Any(game.Player1, silence, footman, -1, 0, false));

			var result = EvaluateOracle(game, silenceKey);

			Assert.Contains("friendly_silence_positive_minion", result.ReasonCodes);
			Assert.True(result.Value >= 500);

			var decision = CreatePolicy().Decide(game);
			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.NotEqual(PlayerTaskType.PLAY_CARD, decision.Action.PlayerTaskType);
		}

		[Fact]
		public void FriendlySilenceRemovingNegativeEffectIsAllowed()
		{
			var game = CreateControlledGame();
			// FP1_001 (Zombie Chow) is present in OwnNeedSilenceDatabase for this ruleset:
			// silencing its negative deathrattle is beneficial.
			var chow = AddBoard(game.Player1, "Zombie Chow");
			AddHand(game.Player1, "Silence");
			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var silence = game.Player1.HandZone.First(c => c.Card.Id == SilenceId);
			var silenceKey = ActionKey.From(PlayCardTask.Any(game.Player1, silence, chow, -1, 0, false));

			var result = EvaluateOracle(game, silenceKey);

			Assert.Contains("silence_beneficial_target", result.ReasonCodes);
			Assert.True(result.Value < 500);

			var decision = CreatePolicy().Decide(game);
			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Equal(PlayerTaskType.PLAY_CARD, decision.Action.PlayerTaskType);
			Assert.Equal(SilenceId, decision.Action.Source.Card.Id);
		}

		[Fact]
		public void OraclePenaltyFlipsDecisionVersusNeutralEvaluator()
		{
			// Same position evaluated two ways: the neutral search (no candidate evaluator)
			// prefers END_TURN, while the Silverfish beneficial-silence penalty (-5) flips the
			// decision to PLAY_CARD. This is the end-to-end proof that the oracle actually
			// changes the chosen action, not just its reason codes.
			var build = new Func<Game>(() =>
			{
				var g = CreateControlledGame();
				AddBoard(g.Player1, "Zombie Chow");
				AddHand(g.Player1, "Silence");
				g.Player1.BaseMana = 0;
				g.Player1.UsedMana = 0;
				return g;
			});

			var neutral = new DeterministicSearchPolicy(42, new SearchLimits
			{
				MaxActionsPerTurn = 10,
				MaxWidth = 32,
				MaxNodes = 5000,
				MaxDecisionMilliseconds = null
			}).Decide(build());

			var silverfish = CreatePolicy(42).Decide(build());

			Assert.Null(neutral.Error);
			Assert.Null(silverfish.Error);
			Assert.NotNull(neutral.Action);
			Assert.NotNull(silverfish.Action);
			Assert.NotEqual(neutral.Action.PlayerTaskType, silverfish.Action.PlayerTaskType);
			Assert.Equal(PlayerTaskType.PLAY_CARD, silverfish.Action.PlayerTaskType);
		}

		[Fact]
		public void ObviousLethalBeatsBoardDevelopment()
		{
			var game = CreateControlledGame();
			AddBoard(game.Player1, "Stonetusk Boar");
			AddBoard(game.Player1, "Stonetusk Boar");
			game.Player2.Hero.Damage = game.Player2.Hero.Health - 2;

			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var decision = CreatePolicy().Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.True(decision.StateScore >= VisibleStateScore.WinScore || decision.Score >= VisibleStateScore.WinScore);
			Assert.Equal(PlayerTaskType.MINION_ATTACK, decision.Action.PlayerTaskType);
			Assert.Same(game.Player2.Hero, decision.Action.Target);
		}

		[Fact]
		public void TauntPreventsIllegalFaceAttackThroughCoreOptions()
		{
			var game = CreateControlledGame();
			AddBoard(game.Player2, "Goldshire Footman");
			AddBoard(game.Player1, "Stonetusk Boar");

			game.Player1.BaseMana = 0;
			game.Player1.UsedMana = 0;

			var options = game.Player1.Options();
			Assert.DoesNotContain(options,
				t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && ReferenceEquals(t.Target, game.Player2.Hero));

			var decision = CreatePolicy().Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			if (decision.Action.PlayerTaskType == PlayerTaskType.MINION_ATTACK)
				Assert.NotSame(game.Player2.Hero, decision.Action.Target);
		}

		[Fact]
		public void UnknownCardStillProducesLegalDecision()
		{
			var game = CreateControlledGame();
			AddBoard(game.Player1, "Stonetusk Boar");
			AddHand(game.Player1, "Blessing of Might");

			var options = game.Player1.Options();
			var optionIds = options.Select(PolicyDecision.FormatActionId).ToList();

			var unknownAction = new ActionKey
			{
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = game.Player1.Id,
				SourceEntityId = 999999,
				TargetEntityId = 0
			};

			var unknownObs = PolicyObservationFactory.Create(game, game.Player1.Id);
			var oracle = new SilverfishPenaltyOracle();
			var before = SilverfishStateAdapter.Adapt(unknownObs);
			var unknownView = new SilverfishActionView
			{
				ActionKey = unknownAction,
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = game.Player1.Id,
				SourceEntityId = 999999,
				TargetEntityId = 0,
				SourceCardResolution = SilverfishCardResolver.Resolve("CUSTOM_UNKNOWN_999"),
				IsValid = true
			};
			var unknownResult = oracle.EvaluateAction(before, unknownView, before);
			Assert.True(unknownResult.UsedGenericFallback);

			var decision = CreatePolicy().Decide(game);

			Assert.Null(decision.Error);
			Assert.NotNull(decision.Action);
			Assert.Contains(PolicyDecision.FormatActionId(decision.Action), optionIds);
		}

		[Fact]
		public void SameSeedProducesSameDecisionAndReasons()
		{
			var game1 = CreateControlledGame();
			AddBoard(game1.Player1, "Stonetusk Boar");
			AddHand(game1.Player1, "Goldshire Footman");
			game1.Player1.BaseMana = 2;
			game1.Player1.UsedMana = 0;

			var game2 = CreateControlledGame();
			AddBoard(game2.Player1, "Stonetusk Boar");
			AddHand(game2.Player1, "Goldshire Footman");
			game2.Player1.BaseMana = 2;
			game2.Player1.UsedMana = 0;

			var decision1 = CreatePolicy(777).Decide(game1);
			var decision2 = CreatePolicy(777).Decide(game2);

			Assert.Equal("silverfish-local-v1", decision1.PolicyId);
			Assert.Null(decision1.Error);
			Assert.NotNull(decision1.Action);
			Assert.Equal(decision1.ActionId, decision2.ActionId);
			Assert.Equal(decision1.Score, decision2.Score);
			Assert.Equal(decision1.StateScore, decision2.StateScore);
			Assert.Equal(decision1.Penalty, decision2.Penalty);
			Assert.Equal(decision1.TerminationReason, decision2.TerminationReason);
			Assert.Equal(decision1.ReasonCodes.ToArray(), decision2.ReasonCodes.ToArray());
		}
	}
}
