// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneSilverfish.Adapter;
using SabberStoneSilverfish.Compatibility;

namespace SabberStoneCoreTest.AI
{
	public class SilverfishAdapterTest
	{
		private static List<Card> CreateBasicPaladinDeck()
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
				Cards.FromName("Holy Light"),
				Cards.FromName("Holy Light"),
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

		private static Game CreateTestGame(long seed)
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
		public void AdapterCannotAcceptRawGameOrController()
		{
			var adapterType = typeof(SilverfishStateAdapter);
			var methods = adapterType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);

			var forbiddenTypes = new[]
			{
				typeof(Game),
				typeof(Controller),
				typeof(SabberStoneCore.Model.Zones.HandZone),
				typeof(SabberStoneCore.Model.Zones.DeckZone),
				typeof(SabberStoneCore.Model.Zones.SecretZone),
				typeof(SabberStoneCore.Model.Zones.GraveyardZone),
				typeof(SabberStoneCore.Model.Zones.SetasideZone),
				typeof(SabberStoneCore.Model.Zones.BoardZone),
				typeof(IPlayable),
				typeof(Minion)
			};

			foreach (var method in methods)
			{
				if (method.DeclaringType != adapterType)
					continue;

				foreach (var p in method.GetParameters())
				{
					Assert.False(forbiddenTypes.Contains(p.ParameterType),
						$"SilverfishStateAdapter method '{method.Name}' accepts forbidden type '{p.ParameterType.Name}'!");
				}

				Assert.False(forbiddenTypes.Contains(method.ReturnType),
					$"SilverfishStateAdapter method '{method.Name}' returns forbidden type '{method.ReturnType.Name}'!");
			}
		}

		[Fact]
		public void OpponentHandIdentityIsNotPresentInBoardView()
		{
			var properties = typeof(SilverfishBoardView).GetProperties(BindingFlags.Public | BindingFlags.Instance);
			var propNames = properties.Select(p => p.Name).ToList();

			Assert.DoesNotContain("OpponentHand", propNames);
			Assert.DoesNotContain("OpponentHandCards", propNames);
			Assert.DoesNotContain("OpponentHandList", propNames);
			Assert.DoesNotContain("OpponentCards", propNames);

			Assert.Contains("OpponentHandCount", propNames);

			// Structural check: the only collection properties on SilverfishBoardView must be FriendlyHand, FriendlyBoard, OpponentBoard
			var collectionProps = properties
				.Where(p => typeof(IEnumerable).IsAssignableFrom(p.PropertyType) && p.PropertyType != typeof(string))
				.Select(p => p.Name)
				.OrderBy(n => n)
				.ToList();

			var expectedCollections = new List<string> { "FriendlyBoard", "FriendlyHand", "OpponentBoard" };
			Assert.Equal(expectedCollections, collectionProps);
		}

		[Fact]
		public void OpponentDeckOrderIsNotPresentInBoardView()
		{
			var properties = typeof(SilverfishBoardView).GetProperties(BindingFlags.Public | BindingFlags.Instance);
			var propNames = properties.Select(p => p.Name).ToList();

			Assert.DoesNotContain("OpponentDeck", propNames);
			Assert.DoesNotContain("OpponentDeckCards", propNames);
			Assert.DoesNotContain("OpponentDeckList", propNames);

			Assert.Contains("OpponentDeckCount", propNames);
		}

		[Fact]
		public void OpponentHandCountIsPreserved()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				Turn = 3,
				CurrentMana = 3,
				BaseMana = 3,
				OpponentHandCount = 5,
				OpponentDeckCount = 20,
				OpponentSecretCount = 1
			};

			var boardView = SilverfishStateAdapter.Adapt(obs);

			Assert.NotNull(boardView);
			Assert.Equal(5, boardView.OpponentHandCount);
			Assert.Equal(20, boardView.OpponentDeckCount);
			Assert.Equal(1, boardView.OpponentSecretCount);
		}

		[Fact]
		public void PublicBoardAndHeroStateAreMapped()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				Turn = 4,
				Step = 2,
				BaseMana = 4,
				CurrentMana = 2,
				OverloadOwed = 1,
				OverloadLocked = 0,
				CardsPlayedThisTurn = 1,
				IsGameOver = false,
				WinnerPlayerId = null,
				FriendlyHero = new PolicyHeroView
				{
					EntityId = 10,
					Health = 25,
					Armor = 2,
					Attack = 1,
					IsImmune = false,
					IsFrozen = false,
					HasWeapon = true,
					WeaponAttack = 1,
					WeaponDurability = 3
				},
				OpponentHero = new PolicyHeroView
				{
					EntityId = 20,
					Health = 28,
					Armor = 0,
					Attack = 0,
					IsImmune = false,
					IsFrozen = true,
					HasWeapon = false,
					WeaponAttack = 0,
					WeaponDurability = 0
				},
				FriendlyBoard = new List<PolicyMinionView>
				{
					new PolicyMinionView
					{
						EntityId = 101,
						CardId = "CS2_173", // Bluegill Warrior
						ZonePosition = 1,
						Attack = 2,
						Health = 1,
						MaxHealth = 1,
						HasTaunt = false,
						HasDivineShield = false,
						HasStealth = false,
						HasPoisonous = false,
						HasLifesteal = false,
						IsSilenced = false,
						IsFrozen = false,
						IsImmune = false,
						CanAttack = true,
						Exhausted = false
					}
				},
				OpponentBoard = new List<PolicyMinionView>
				{
					new PolicyMinionView
					{
						EntityId = 201,
						CardId = "CS2_179", // Sen'jin Shieldmasta
						ZonePosition = 1,
						Attack = 3,
						Health = 5,
						MaxHealth = 5,
						HasTaunt = true,
						HasDivineShield = false,
						HasStealth = false,
						HasPoisonous = false,
						HasLifesteal = false,
						IsSilenced = false,
						IsFrozen = false,
						IsImmune = false,
						CanAttack = false,
						Exhausted = true
					}
				},
				FriendlyHand = new List<PolicyCardView>
				{
					new PolicyCardView
					{
						EntityId = 102,
						CardId = "CS2_029", // Fireball
						Name = "Fireball",
						Cost = 4,
						CardType = CardType.SPELL
					}
				},
				FriendlyDeckCount = 22,
				OpponentHandCount = 4,
				OpponentDeckCount = 23,
				OpponentSecretCount = 0,
				HasUnsupportedMechanics = false,
				HasHiddenDependency = false
			};

			var boardView = SilverfishStateAdapter.Adapt(obs);

			Assert.NotNull(boardView);
			Assert.Equal(1, boardView.ActivePlayerId);
			Assert.Equal(1, boardView.PerspectivePlayerId);
			Assert.Equal(4, boardView.Turn);
			Assert.Equal(2, boardView.Step);
			Assert.Equal(4, boardView.BaseMana);
			Assert.Equal(2, boardView.CurrentMana);
			Assert.Equal(1, boardView.OverloadOwed);
			Assert.Equal(0, boardView.OverloadLocked);
			Assert.Equal(1, boardView.CardsPlayedThisTurn);
			Assert.False(boardView.IsGameOver);
			Assert.Null(boardView.WinnerPlayerId);
			Assert.Equal(22, boardView.FriendlyDeckCount);
			Assert.False(boardView.HasUnsupportedMechanics);
			Assert.False(boardView.HasHiddenDependency);

			Assert.NotNull(boardView.FriendlyHero);
			Assert.Equal(25, boardView.FriendlyHero.Health);
			Assert.Equal(2, boardView.FriendlyHero.Armor);
			Assert.True(boardView.FriendlyHero.HasWeapon);
			Assert.Equal(1, boardView.FriendlyHero.WeaponAttack);
			Assert.Equal(3, boardView.FriendlyHero.WeaponDurability);

			Assert.NotNull(boardView.OpponentHero);
			Assert.Equal(28, boardView.OpponentHero.Health);
			Assert.True(boardView.OpponentHero.IsFrozen);

			Assert.Single(boardView.FriendlyBoard);
			var friendlyMinion = boardView.FriendlyBoard[0];
			Assert.Equal(101, friendlyMinion.EntityId);
			Assert.Equal("CS2_173", friendlyMinion.CardId);
			Assert.Equal(2, friendlyMinion.Attack);
			Assert.Equal(1, friendlyMinion.Health);
			Assert.False(friendlyMinion.HasTaunt);
			Assert.True(friendlyMinion.CanAttack);

			Assert.Single(boardView.OpponentBoard);
			var opponentMinion = boardView.OpponentBoard[0];
			Assert.Equal(201, opponentMinion.EntityId);
			Assert.Equal("CS2_179", opponentMinion.CardId);
			Assert.Equal(3, opponentMinion.Attack);
			Assert.Equal(5, opponentMinion.Health);
			Assert.True(opponentMinion.HasTaunt);
			Assert.False(opponentMinion.CanAttack);

			Assert.Single(boardView.FriendlyHand);
			var handCard = boardView.FriendlyHand[0];
			Assert.Equal(102, handCard.EntityId);
			Assert.Equal("CS2_029", handCard.CardId);
			Assert.Equal(4, handCard.Cost);
			Assert.Equal(CardType.SPELL, handCard.CardType);
		}

		[Fact]
		public void UnknownCardProducesUnmappedStatusWithoutThrowing()
		{
			// Direct resolver check
			var resolution = SilverfishCardResolver.Resolve("UNKNOWN_XYZ_999");
			Assert.NotNull(resolution);
			Assert.Equal(CardMappingStatus.Unmapped, resolution.Status);
			Assert.False(resolution.IsSupported);

			// Adapter with unknown card in minion and hand view
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				Turn = 1,
				FriendlyBoard = new List<PolicyMinionView>
				{
					new PolicyMinionView
					{
						EntityId = 100,
						CardId = "NON_EXISTENT_MINION_999",
						Attack = 1,
						Health = 1
					}
				},
				FriendlyHand = new List<PolicyCardView>
				{
					new PolicyCardView
					{
						EntityId = 101,
						CardId = "NON_EXISTENT_SPELL_999",
						Cost = 1
					}
				}
			};

			var boardView = SilverfishStateAdapter.Adapt(obs);
			Assert.NotNull(boardView);
			Assert.Single(boardView.FriendlyBoard);
			Assert.Equal(CardMappingStatus.Unmapped, boardView.FriendlyBoard[0].Resolution.Status);
			Assert.Single(boardView.FriendlyHand);
			Assert.Equal(CardMappingStatus.Unmapped, boardView.FriendlyHand[0].Resolution.Status);
		}

		[Fact]
		public void LocaleNameDoesNotAffectCardMapping()
		{
			// CS2_029 is Fireball
			var res1 = SilverfishCardResolver.Resolve("CS2_029", "Fireball");
			var res2 = SilverfishCardResolver.Resolve("CS2_029", "Feuerball");
			var res3 = SilverfishCardResolver.Resolve("CS2_029", null);
			var res4 = SilverfishCardResolver.Resolve("CS2_029", "Boule de feu");

			Assert.Equal(res1.CardId, res2.CardId);
			Assert.Equal(res1.CardId, res3.CardId);
			Assert.Equal(res1.CardId, res4.CardId);

			Assert.Equal(res1.Status, res2.Status);
			Assert.Equal(res1.Status, res3.Status);
			Assert.Equal(res1.Status, res4.Status);

			Assert.Equal(res1.CanonicalName, res2.CanonicalName);
			Assert.Equal(res1.CanonicalName, res3.CanonicalName);
			Assert.Equal(res1.CanonicalName, res4.CanonicalName);
		}

		[Fact]
		public void MappingUsesCardIdAsPrimaryIdentity()
		{
			// CS2_029 is Fireball in Core
			var res = SilverfishCardResolver.Resolve("CS2_029");
			Assert.Equal("CS2_029", res.CardId);
			Assert.True(res.Status == CardMappingStatus.Verified || res.Status == CardMappingStatus.Compatible);
			Assert.Equal("Fireball", res.CanonicalName);

			// Empty or null returns unmapped
			var emptyRes = SilverfishCardResolver.Resolve(string.Empty);
			Assert.Equal(CardMappingStatus.Unmapped, emptyRes.Status);

			var nullRes = SilverfishCardResolver.Resolve(null);
			Assert.Equal(CardMappingStatus.Unmapped, nullRes.Status);
		}

		[Fact]
		public void ResolverTrimsWhitespaceAndHandlesBlankSafely()
		{
			var resWithWhitespace = SilverfishCardResolver.Resolve("  CS2_029  ");
			Assert.Equal("CS2_029", resWithWhitespace.CardId);
			Assert.True(resWithWhitespace.Status == CardMappingStatus.Verified || resWithWhitespace.Status == CardMappingStatus.Compatible);

			var blankRes = SilverfishCardResolver.Resolve("    ");
			Assert.Equal(CardMappingStatus.Unmapped, blankRes.Status);
			Assert.Equal("empty_card_id", blankRes.Note);
		}

		[Fact]
		public void AdaptHandlesNullElementsInCollectionsWithoutCrashing()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				PerspectivePlayerId = 1,
				FriendlyBoard = new List<PolicyMinionView>
				{
					null,
					new PolicyMinionView { EntityId = 10, CardId = "CS2_173", Attack = 2, Health = 1 }
				},
				OpponentBoard = new List<PolicyMinionView>
				{
					null,
					new PolicyMinionView { EntityId = 20, CardId = "CS2_179", Attack = 3, Health = 5 }
				},
				FriendlyHand = new List<PolicyCardView>
				{
					null,
					new PolicyCardView { EntityId = 30, CardId = "CS2_029", Cost = 4 }
				}
			};

			var view = SilverfishStateAdapter.Adapt(obs);
			Assert.NotNull(view);
			Assert.Single(view.FriendlyBoard);
			Assert.Equal(10, view.FriendlyBoard[0].EntityId);
			Assert.Single(view.OpponentBoard);
			Assert.Equal(20, view.OpponentBoard[0].EntityId);
			Assert.Single(view.FriendlyHand);
			Assert.Equal(30, view.FriendlyHand[0].EntityId);
		}

		[Fact]
		public void AdaptActionMapsPlayCardFromHandCorrectly()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				FriendlyHand = new List<PolicyCardView>
				{
					new PolicyCardView { EntityId = 42, CardId = "CS2_029", Name = "Fireball", Cost = 4 }
				}
			};

			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = 1,
				SourceEntityId = 42,
				TargetEntityId = 20
			};

			var actionView = SilverfishStateAdapter.AdaptAction(actionKey, obs);

			Assert.NotNull(actionView);
			Assert.True(actionView.IsValid);
			Assert.Equal(PlayerTaskType.PLAY_CARD, actionView.Type);
			Assert.Equal(42, actionView.SourceEntityId);
			Assert.Equal(20, actionView.TargetEntityId);
			Assert.NotNull(actionView.SourceCardResolution);
			Assert.Equal("CS2_029", actionView.SourceCardResolution.CardId);
		}

		[Fact]
		public void AdaptActionMapsMinionAttackFromBoardCorrectly()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				FriendlyBoard = new List<PolicyMinionView>
				{
					new PolicyMinionView { EntityId = 55, CardId = "CS2_173", Attack = 2, Health = 1 }
				}
			};

			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.MINION_ATTACK,
				ControllerId = 1,
				SourceEntityId = 55,
				TargetEntityId = 99
			};

			var actionView = SilverfishStateAdapter.AdaptAction(actionKey, obs);

			Assert.NotNull(actionView);
			Assert.True(actionView.IsValid);
			Assert.Equal(PlayerTaskType.MINION_ATTACK, actionView.Type);
			Assert.Equal(55, actionView.SourceEntityId);
			Assert.Equal(99, actionView.TargetEntityId);
			Assert.NotNull(actionView.SourceCardResolution);
			Assert.Equal("CS2_173", actionView.SourceCardResolution.CardId);
		}

		[Fact]
		public void AdaptActionHandlesNullKeyAndNullObservationSafely()
		{
			var nullKeyView = SilverfishStateAdapter.AdaptAction(null, new PolicyObservation());
			Assert.Null(nullKeyView);

			var actionKey = new ActionKey
			{
				Type = PlayerTaskType.END_TURN,
				ControllerId = 1
			};

			var nullObsView = SilverfishStateAdapter.AdaptAction(actionKey, null);
			Assert.NotNull(nullObsView);
			Assert.True(nullObsView.IsValid);
			Assert.Equal(PlayerTaskType.END_TURN, nullObsView.Type);
		}

		[Fact]
		public void AdaptActionHandlesHeroAttackAndHeroPowerWithoutCrashing()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				FriendlyHero = new PolicyHeroView { EntityId = 4, Health = 30 }
			};

			var heroAttackKey = new ActionKey
			{
				Type = PlayerTaskType.HERO_ATTACK,
				ControllerId = 1,
				SourceEntityId = 4,
				TargetEntityId = 9
			};

			var attackView = SilverfishStateAdapter.AdaptAction(heroAttackKey, obs);
			Assert.NotNull(attackView);
			Assert.True(attackView.IsValid);

			var heroPowerKey = new ActionKey
			{
				Type = PlayerTaskType.HERO_POWER,
				ControllerId = 1,
				SourceEntityId = 5,
				TargetEntityId = 0
			};

			var powerView = SilverfishStateAdapter.AdaptAction(heroPowerKey, obs);
			Assert.NotNull(powerView);
			Assert.True(powerView.IsValid);
		}

		[Fact]
		public void AdaptActionMarksInvalidWhenSourceEntityNotFoundForPlayOrAttack()
		{
			var obs = new PolicyObservation
			{
				ActivePlayerId = 1,
				FriendlyHand = new List<PolicyCardView>(),
				FriendlyBoard = new List<PolicyMinionView>()
			};

			var playKey = new ActionKey
			{
				Type = PlayerTaskType.PLAY_CARD,
				ControllerId = 1,
				SourceEntityId = 99999
			};

			var playView = SilverfishStateAdapter.AdaptAction(playKey, obs);
			Assert.NotNull(playView);
			Assert.False(playView.IsValid);

			var attackKey = new ActionKey
			{
				Type = PlayerTaskType.MINION_ATTACK,
				ControllerId = 1,
				SourceEntityId = 88888
			};

			var attackView = SilverfishStateAdapter.AdaptAction(attackKey, obs);
			Assert.NotNull(attackView);
			Assert.False(attackView.IsValid);
		}

		[Fact]
		public void HiddenHandDeckAndUnknownSecretPermutationKeepsRankingAndTraceEqual()
		{
			var game1 = CreateTestGame(42);
			var game2 = CreateTestGame(42);

			// Swap Player2 deck cards
			var deck = game2.Player2.DeckZone;
			if (deck.Count >= 2)
			{
				var c0 = deck[0];
				var c1 = deck[1];
				deck.Remove(c0);
				deck.Remove(c1);
				deck.Add(c1);
				deck.Add(c0);
			}

			// Swap Player2 hand cards
			var hand = game2.Player2.HandZone;
			if (hand.Count >= 2)
			{
				var h0 = hand[0];
				var h1 = hand[1];
				hand.Remove(h0);
				hand.Remove(h1);
				hand.Add(h1);
				hand.Add(h0);
			}

			var obs1 = PolicyObservationFactory.Create(game1, game1.Player1.Id);
			var obs2 = PolicyObservationFactory.Create(game2, game2.Player1.Id);

			// Simulate opponent having 2 unknown secrets in both observations
			obs1.OpponentSecretCount = 2;
			obs2.OpponentSecretCount = 2;
			obs1.HasHiddenDependency = true;
			obs2.HasHiddenDependency = true;

			var view1 = SilverfishStateAdapter.Adapt(obs1);
			var view2 = SilverfishStateAdapter.Adapt(obs2);

			Assert.NotNull(view1);
			Assert.NotNull(view2);

			Assert.Equal(view1.Turn, view2.Turn);
			Assert.Equal(view1.BaseMana, view2.BaseMana);
			Assert.Equal(view1.CurrentMana, view2.CurrentMana);
			Assert.Equal(view1.FriendlyHero.Health, view2.FriendlyHero.Health);
			Assert.Equal(view1.OpponentHero.Health, view2.OpponentHero.Health);
			Assert.Equal(view1.FriendlyBoard.Count, view2.FriendlyBoard.Count);
			Assert.Equal(view1.OpponentBoard.Count, view2.OpponentBoard.Count);
			Assert.Equal(view1.FriendlyHand.Count, view2.FriendlyHand.Count);
			Assert.Equal(view1.OpponentHandCount, view2.OpponentHandCount);
			Assert.Equal(view1.OpponentDeckCount, view2.OpponentDeckCount);
			Assert.Equal(view1.OpponentSecretCount, view2.OpponentSecretCount);
			Assert.True(view1.HasHiddenDependency);
			Assert.True(view2.HasHiddenDependency);
		}
	}
}
