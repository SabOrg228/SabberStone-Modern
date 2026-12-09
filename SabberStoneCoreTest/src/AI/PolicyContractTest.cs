// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.AI
{
	public class PolicyContractTest
	{
		public static List<Card> CreateBasicPaladinDeck()
		{
			return new List<Card>
			{
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Blessing of Might"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Gnomish Inventor"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Goldshire Footman"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hammer of Wrath"),
				Cards.FromName("Hand of Protection"),
				Cards.FromName("Hand of Protection"),
				Cards.FromId("VAN_CS2_089"),
				Cards.FromId("VAN_CS2_089"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Ironforge Rifleman"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Light's Justice"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Lord of the Arena"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Nightblade"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Raid Leader"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stonetusk Boar"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormpike Commando"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Champion"),
				Cards.FromName("Stormwind Knight"),
				Cards.FromName("Stormwind Knight")
			};
		}

		public static Game CreateTestGame(long seed)
		{
			var config = new GameConfig
			{
				StartPlayer = 1,
				Player1Name = "PlayerA",
				Player1HeroClass = CardClass.PALADIN,
				Player1Deck = CreateBasicPaladinDeck(),
				Player2Name = "PlayerB",
				Player2HeroClass = CardClass.PALADIN,
				Player2Deck = CreateBasicPaladinDeck(),
				FillDecks = false,
				Shuffle = true,
				SkipMulligan = false,
				Logging = false,
				History = false,
				RandomSeed = seed
			};

			var game = new Game(config);
			game.StartGame();
			game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
			game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
			game.MainReady();
			return game;
		}

		[Fact]
		public void RandomPolicyReturnsCurrentLegalAction()
		{
			var game = CreateTestGame(42);
			var policy = new RandomPolicy(42);

			var options = game.CurrentPlayer.Options();
			Assert.NotEmpty(options);

			var decision = policy.Decide(game);
			Assert.NotNull(decision);
			Assert.NotNull(decision.Action);
			Assert.False(string.IsNullOrEmpty(decision.ActionId));

			var optionActionIds = options.Select(PolicyDecision.FormatActionId).ToList();
			Assert.Contains(decision.ActionId, optionActionIds);
		}

		[Fact]
		public void RandomPolicySameSeedProducesSameTrace()
		{
			var game1 = CreateTestGame(123);
			var game2 = CreateTestGame(123);

			var policy1 = new RandomPolicy(123);
			var policy2 = new RandomPolicy(123);

			for (int i = 0; i < 20; i++)
			{
				if (game1.State == State.COMPLETE || game2.State == State.COMPLETE)
					break;

				var d1 = policy1.Decide(game1);
				var d2 = policy2.Decide(game2);

				Assert.NotNull(d1.Action);
				Assert.NotNull(d2.Action);
				Assert.Equal(d1.PolicyId, d2.PolicyId);
				Assert.Equal(d1.ActionId, d2.ActionId);

				game1.Process(d1.Action);
				game2.Process(d2.Action);

				Assert.Equal(game1.Turn, game2.Turn);
				Assert.Equal(game1.Player1.Hero.Health, game2.Player1.Hero.Health);
				Assert.Equal(game1.Player2.Hero.Health, game2.Player2.Hero.Health);
			}
		}

		[Fact]
		public void HeadlessDefaultPolicyPreservesSeed42Baseline()
		{
			var game = CreateTestGame(42);
			var policy = new RandomPolicy(42);

			int actions = 0;
			const int maxActions = 2000;
			while (game.State != State.COMPLETE && actions < maxActions)
			{
				var decision = policy.Decide(game);
				if (decision?.Action == null)
					break;

				game.Process(decision.Action);
				actions++;
			}

			Assert.Equal(State.COMPLETE, game.State);
			Assert.Equal(27, game.Turn);
			Assert.Equal(89, actions);
			Assert.Equal(PlayState.WON, game.Player1.PlayState);
			Assert.Equal(PlayState.LOST, game.Player2.PlayState);
			Assert.Equal(27, game.Player1.Hero.Health);
			Assert.Equal(0, game.Player2.Hero.Health);
		}

		[Fact]
		public void PolicyDecisionHasStablePolicyIdAndActionId()
		{
			var game = CreateTestGame(42);
			var policy = new RandomPolicy(42, "random_v1");

			Assert.Equal("random_v1", policy.PolicyId);

			var decision = policy.Decide(game);
			Assert.NotNull(decision);
			Assert.Equal("random_v1", decision.PolicyId);
			Assert.StartsWith("v1|", decision.ActionId);

			// Check canonical format: v1|type|controllerId|sourceId|targetId|chooseOne|zonePosition|skipPrePhase|choiceIds
			string[] parts = decision.ActionId.Split('|');
			Assert.Equal(9, parts.Length);
			Assert.Equal("v1", parts[0]);

			// Deterministic: formatting the same task twice gives identical ActionId
			string formatted1 = PolicyDecision.FormatActionId(decision.Action);
			string formatted2 = PolicyDecision.FormatActionId(decision.Action);
			Assert.Equal(formatted1, formatted2);
			Assert.Equal(decision.ActionId, formatted1);

			// Format of synthetic tasks
			var endTurn = EndTurnTask.Any(game.Player1);
			string endTurnId = PolicyDecision.FormatActionId(endTurn);
			Assert.Equal($"v1|END_TURN|{game.Player1.Id}|0|0|0|0|false|", endTurnId);

			var choose = ChooseTask.Mulligan(game.Player1, new List<int> { 20, 10 });
			string chooseId = PolicyDecision.FormatActionId(choose);
			Assert.Equal($"v1|CHOOSE|{game.Player1.Id}|0|0|0|0|false|10,20", chooseId);
		}

		[Fact]
		public void PolicyDoesNotMutateGameBeforeActionIsProcessed()
		{
			var game = CreateTestGame(99);
			var policy = new RandomPolicy(99);

			int beforeTurn = game.Turn;
			State beforeState = game.State;
			int beforeCurrentPlayerId = game.CurrentPlayer.Id;
			int beforeMana = game.CurrentPlayer.RemainingMana;
			int beforeHandCount = game.CurrentPlayer.HandZone.Count;
			int beforeBoardCount = game.CurrentPlayer.BoardZone.Count;
			int beforeHeroHealth = game.CurrentPlayer.Hero.Health;
			int beforeCloneIndex = game.NextCloneIndex;
			int beforeP1Health = game.Player1.Hero.Health;
			int beforeP2Health = game.Player2.Hero.Health;

			var decision = policy.Decide(game);

			Assert.NotNull(decision);
			Assert.NotNull(decision.Action);
			Assert.Equal(beforeTurn, game.Turn);
			Assert.Equal(beforeState, game.State);
			Assert.Equal(beforeCurrentPlayerId, game.CurrentPlayer.Id);
			Assert.Equal(beforeMana, game.CurrentPlayer.RemainingMana);
			Assert.Equal(beforeHandCount, game.CurrentPlayer.HandZone.Count);
			Assert.Equal(beforeBoardCount, game.CurrentPlayer.BoardZone.Count);
			Assert.Equal(beforeHeroHealth, game.CurrentPlayer.Hero.Health);
			Assert.Equal(beforeCloneIndex, game.NextCloneIndex);
			Assert.Equal(beforeP1Health, game.Player1.Hero.Health);
			Assert.Equal(beforeP2Health, game.Player2.Hero.Health);
		}

		[Fact]
		public void TwoBatchesWithSameSeedSequenceProduceSameActionTraces()
		{
			List<List<string>> RunBatch(long baseSeed, int count)
			{
				var batchTraces = new List<List<string>>();
				for (int i = 0; i < count; i++)
				{
					long seed = baseSeed + i;
					var game = CreateTestGame(seed);
					var policy = new RandomPolicy(seed);
					var traces = new List<string>();

					int actions = 0;
					while (game.State != State.COMPLETE && actions < 500)
					{
						var decision = policy.Decide(game);
						if (decision?.Action == null)
							break;

						traces.Add(decision.ActionId);
						game.Process(decision.Action);
						actions++;
					}

					batchTraces.Add(traces);
				}
				return batchTraces;
			}

			var batch1 = RunBatch(101, 3);
			var batch2 = RunBatch(101, 3);

			Assert.Equal(batch1.Count, batch2.Count);
			for (int i = 0; i < batch1.Count; i++)
			{
				Assert.NotEmpty(batch1[i]);
				Assert.Equal(batch1[i].Count, batch2[i].Count);
				Assert.Equal(batch1[i], batch2[i]);
			}
		}
	}
}
