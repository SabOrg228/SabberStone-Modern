// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public sealed class ScholomanceCardsGenTest
	{
		[Fact]
		public void SelectedSpellburstRoots_AreRegisteredFromExactSnapshot()
		{
			var roots = new[]
			{
				(Id: "SCH_231", AssetId: 58972, Name: "Intrepid Initiate", Class: CardClass.NEUTRAL, Cost: 1, Attack: 1, Health: 2, Rarity: Rarity.COMMON),
				(Id: "SCH_232", AssetId: 58973, Name: "Crimson Hothead", Class: CardClass.NEUTRAL, Cost: 4, Attack: 3, Health: 6, Rarity: Rarity.COMMON),
				(Id: "SCH_313", AssetId: 59036, Name: "Wretched Tutor", Class: CardClass.NEUTRAL, Cost: 4, Attack: 2, Health: 5, Rarity: Rarity.COMMON),
				(Id: "SCH_532", AssetId: 59594, Name: "Goody Two-Shields", Class: CardClass.PALADIN, Cost: 3, Attack: 4, Health: 2, Rarity: Rarity.RARE),
				(Id: "SCH_614", AssetId: 59555, Name: "Forest Warden Omu", Class: CardClass.DRUID, Cost: 6, Attack: 5, Health: 4, Rarity: Rarity.LEGENDARY),
				(Id: "SCH_239", AssetId: 58980, Name: "Krolusk Barkstripper", Class: CardClass.HUNTER, Cost: 4, Attack: 3, Health: 5, Rarity: Rarity.EPIC),
				(Id: "SCH_241", AssetId: 59000, Name: "Firebrand", Class: CardClass.MAGE, Cost: 3, Attack: 3, Health: 4, Rarity: Rarity.COMMON)
			};

			foreach (var root in roots)
			{
				Card card = Cards.FromId(root.Id);
				Assert.Equal(root.Id, card.Id);
				Assert.Equal(root.AssetId, card.AssetId);
				Assert.Equal(root.Name, card.Name);
				Assert.Equal(root.Class, card.Class);
				Assert.Equal(root.Cost, card.Cost);
				Assert.Equal(root.Attack, card.ATK);
				Assert.Equal(root.Health, card.Health);
				Assert.Equal(root.Rarity, card.Rarity);
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(CardSet.SCHOLOMANCE, card.Set);
				Assert.True(card.Collectible);
				Assert.Equal(1, card[GameTag.SPELLBURST]);
				Assert.True(card.Implemented);
				Assert.Single(Cards.All, candidate => candidate.Id == root.Id);
			}

			Assert.Equal(58982, Cards.FromId("SCH_231e").AssetId);
			Assert.Equal(58983, Cards.FromId("SCH_232e").AssetId);
			Assert.Equal(CardType.ENCHANTMENT, Cards.FromId("SCH_231e").Type);
			Assert.Equal(CardType.ENCHANTMENT, Cards.FromId("SCH_232e").Type);
			Assert.True(Cards.FromId("SCH_231e").Implemented);
			Assert.True(Cards.FromId("SCH_232e").Implemented);
		}

		[Fact]
		public void SelectedSpellburstContinuationRoots_AreRegisteredFromExactSnapshot()
		{
			var roots = new[]
			{
				(Id: "SCH_120", AssetId: 59619, Name: "Cabal Acolyte", Class: CardClass.PRIEST, Cost: 4, Attack: 2, Health: 6, Rarity: Rarity.EPIC),
				(Id: "SCH_236", AssetId: 58977, Name: "Diligent Notetaker", Class: CardClass.SHAMAN, Cost: 2, Attack: 2, Health: 3, Rarity: Rarity.RARE),
				(Id: "SCH_242", AssetId: 59001, Name: "Gibberling", Class: CardClass.DRUID, Cost: 2, Attack: 1, Health: 1, Rarity: Rarity.COMMON),
				(Id: "SCH_243", AssetId: 59002, Name: "Wyrm Weaver", Class: CardClass.MAGE, Cost: 4, Attack: 3, Health: 5, Rarity: Rarity.RARE),
				(Id: "SCH_248", AssetId: 59039, Name: "Pen Flinger", Class: CardClass.NEUTRAL, Cost: 1, Attack: 1, Health: 1, Rarity: Rarity.COMMON)
			};

			foreach (var root in roots)
			{
				Card card = Cards.FromId(root.Id);
				Assert.Equal(root.Id, card.Id);
				Assert.Equal(root.AssetId, card.AssetId);
				Assert.Equal(root.Name, card.Name);
				Assert.Equal(root.Class, card.Class);
				Assert.Equal(root.Cost, card.Cost);
				Assert.Equal(root.Attack, card.ATK);
				Assert.Equal(root.Health, card.Health);
				Assert.Equal(root.Rarity, card.Rarity);
				Assert.Equal(CardType.MINION, card.Type);
				Assert.Equal(CardSet.SCHOLOMANCE, card.Set);
				Assert.True(card.Collectible);
				Assert.Equal(1, card[GameTag.SPELLBURST]);
				Assert.True(card.Implemented);
				Assert.Single(Cards.All, candidate => candidate.Id == root.Id);
			}

			Assert.Equal(1, Cards.FromId("SCH_120")[GameTag.TAUNT]);
			Assert.Equal(1, Cards.FromId("SCH_248")[GameTag.BATTLECRY]);
			Assert.True(Cards.FromId("NEW1_012").Implemented);
			Assert.True(Cards.FromId("NEW1_012o").Implemented);
		}

		[Fact]
		public void CabalAcolyte_TakesOnlyAnEligibleEnemyMinion()
		{
			Assert.Equal(ResolveCabalAcolyteSelection(), ResolveCabalAcolyteSelection());
		}

		[Fact]
		public void CabalAcolyte_ConsumesSpellburstWhenNoEligibleEnemyMinionExists()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion acolyte = PlayRoot(game, "SCH_120", controller);
			Minion tooStrong = AddBoardMinion(controller.Opponent, "CS2_182");

			CastArcaneIntellect(game, controller);

			Assert.Contains(tooStrong, controller.Opponent.BoardZone);
			Assert.Equal(0, acolyte[GameTag.SPELLBURST]);
		}

		[Fact]
		public void DiligentNotetaker_ReturnsTheCastSpellToItsOwnersHand()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			PlayRoot(game, "SCH_236", controller);

			CastArcaneIntellect(game, controller);

			Assert.Contains(controller.HandZone, card => card.Card.Id == "CS2_023");
		}

		[Fact]
		public void Gibberling_SummonsOneCopyWithoutRetroactiveSpellburst()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion original = PlayRoot(game, "SCH_242", controller);

			CastArcaneIntellect(game, controller);

			Minion summoned = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "SCH_242" && minion != original);
			Assert.Equal(0, original[GameTag.SPELLBURST]);
			Assert.Equal(1, summoned[GameTag.SPELLBURST]);

			CastArcaneIntellect(game, controller);

			Assert.Equal(3, controller.BoardZone.Count(minion => minion.Card.Id == "SCH_242"));
			Assert.Single(controller.BoardZone, minion => minion.Card.Id == "SCH_242" && minion[GameTag.SPELLBURST] == 1);
		}

		[Fact]
		public void Gibberling_ConsumesSpellburstWhenBoardIsFull()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			for (int i = 0; i < 6; i++)
				AddBoardMinion(controller, "CS2_182");
			Minion original = PlayRoot(game, "SCH_242", controller);

			CastArcaneIntellect(game, controller);

			Assert.Equal(7, controller.BoardZone.Count);
			Assert.Equal(0, original[GameTag.SPELLBURST]);
			Assert.Single(controller.BoardZone, minion => minion.Card.Id == "SCH_242");
		}

		[Fact]
		public void WyrmWeaver_SummonsTwoManaWyrmsThatTriggerOnLaterSpell()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion weaver = PlayRoot(game, "SCH_243", controller);

			CastArcaneIntellect(game, controller);

			Minion[] wyrms = controller.BoardZone.Where(minion => minion.Card.Id == "NEW1_012").ToArray();
			Assert.Equal(2, wyrms.Length);
			Assert.All(wyrms, minion => Assert.Equal(1, minion.AttackDamage));
			Assert.Equal(0, weaver[GameTag.SPELLBURST]);

			CastArcaneIntellect(game, controller);

			Assert.All(wyrms, minion => Assert.Equal(2, minion.AttackDamage));
		}

		[Fact]
		public void WyrmWeaver_SummonsAsManyManaWyrmsAsOpenBoardSlots()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			for (int i = 0; i < 5; i++)
				AddBoardMinion(controller, "CS2_182");
			Minion weaver = PlayRoot(game, "SCH_243", controller);

			CastArcaneIntellect(game, controller);

			Assert.Equal(7, controller.BoardZone.Count);
			Minion wyrm = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "NEW1_012");
			Assert.Equal(1, wyrm.AttackDamage);
			Assert.Equal(0, weaver[GameTag.SPELLBURST]);
		}

		[Fact]
		public void PenFlinger_RequiresMinionTargetDealsDamageAndReturnsToHand()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion target = AddBoardMinion(controller.Opponent, "CS2_182");
			IPlayable penFlinger = Generic.DrawCard(controller, Cards.FromId("SCH_248"));
			penFlinger.Cost = 0;
			Assert.True(penFlinger.IsValidPlayTarget(target));
			Assert.False(penFlinger.IsValidPlayTarget(controller.Hero));
			Assert.DoesNotContain(controller.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				option.Source != null && option.Source.Id == penFlinger.Id &&
				option.Target == null);

			int targetHealth = target.Health;
			Assert.True(game.Process(PlayCardTask.MinionTarget(controller, penFlinger, target)));
			Minion penMinion = Assert.Single(controller.BoardZone, minion => minion.Card.Id == "SCH_248");
			Assert.Equal(targetHealth - 1, target.Health);

			CastArcaneIntellect(game, controller);

			Assert.DoesNotContain(penMinion, controller.BoardZone);
			Assert.Contains(controller.HandZone, card => card.Card.Id == "SCH_248");
			Assert.Equal(0, penMinion[GameTag.SPELLBURST]);
		}

		[Fact]
		public void Scholomance_IsIncludedInStandardAndWildFilters()
		{
			Assert.Contains(CardSet.SCHOLOMANCE, Cards.StandardSets);
			Assert.Contains(CardSet.SCHOLOMANCE, Cards.WildSets);
			Assert.Equal("Scholomance Academy", Cards.CardSetToName(CardSet.SCHOLOMANCE));
		}

		[Fact]
		public void IntrepidInitiate_TriggersForOneFriendlySpell_OnceOnly()
		{
			Game game = CreateGame();
			Minion minion = PlayRoot(game, "SCH_231", game.CurrentPlayer);
			Assert.Equal(1, minion.AttackDamage);

			CastArcaneIntellect(game, game.CurrentPlayer);

			Assert.Equal(3, minion.AttackDamage);
			Assert.Equal(0, minion[GameTag.SPELLBURST]);

			CastArcaneIntellect(game, game.CurrentPlayer);

			Assert.Equal(3, minion.AttackDamage);
		}

		[Fact]
		public void CrimsonHothead_GainsAttackAndTauntAfterFriendlySpell()
		{
			Game game = CreateGame();
			Minion minion = PlayRoot(game, "SCH_232", game.CurrentPlayer);
			Assert.Equal(3, minion.AttackDamage);
			Assert.False(minion.HasTaunt);

			CastArcaneIntellect(game, game.CurrentPlayer);

			Assert.Equal(4, minion.AttackDamage);
			Assert.True(minion.HasTaunt);
		}

		[Fact]
		public void GoodyTwoShields_RegainsDivineShieldAfterFriendlySpell()
		{
			Game game = CreateGame();
			Minion minion = PlayRoot(game, "SCH_532", game.CurrentPlayer);
			Assert.True(minion.HasDivineShield);
			minion.HasDivineShield = false;

			CastArcaneIntellect(game, game.CurrentPlayer);

			Assert.True(minion.HasDivineShield);
		}

		[Fact]
		public void ForestWardenOmu_RefreshesManaAfterFriendlySpell()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			controller.BaseMana = 10;
			controller.UsedMana = 8;
			Minion minion = PlayRoot(game, "SCH_614", controller);
			Assert.Equal(2, controller.RemainingMana);

			CastArcaneIntellect(game, controller);

			Assert.Equal(10, controller.RemainingMana);
			Assert.Equal(0, controller.UsedMana);
			Assert.Equal(0, minion[GameTag.SPELLBURST]);
		}

		[Fact]
		public void WretchedTutor_DamagesOnlyOtherMinionsAfterFriendlySpell()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion tutor = PlayRoot(game, "SCH_313", controller);
			Minion friendly = AddBoardMinion(controller, "CS2_182");
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");

			CastArcaneIntellect(game, controller);

			Assert.Equal(5, tutor.Health);
			Assert.Equal(3, friendly.Health);
			Assert.Equal(3, enemy.Health);
		}

		[Fact]
		public void KroluskBarkstripper_DestroysOneRandomEnemyMinionAfterFriendlySpell()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion barkstripper = PlayRoot(game, "SCH_239", controller);
			Minion friendly = AddBoardMinion(controller, "CS2_182");
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");

			CastArcaneIntellect(game, controller);

			Assert.Contains(barkstripper, controller.BoardZone);
			Assert.Contains(friendly, controller.BoardZone);
			Assert.DoesNotContain(enemy, controller.Opponent.BoardZone);
			Assert.Equal(0, barkstripper[GameTag.SPELLBURST]);
		}

		[Fact]
		public void KroluskBarkstripper_ConsumesSpellburstWhenEnemyBoardIsEmpty()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion barkstripper = PlayRoot(game, "SCH_239", controller);

			CastArcaneIntellect(game, controller);

			Assert.Equal(0, barkstripper[GameTag.SPELLBURST]);

			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_182");
			CastArcaneIntellect(game, controller);

			Assert.Contains(enemy, controller.Opponent.BoardZone);
		}

		[Fact]
		public void KroluskBarkstripper_ResolvesDestroyedMinionDeathrattle()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			PlayRoot(game, "SCH_239", controller);
			Controller enemyController = controller.Opponent;
			int enemyHandCount = enemyController.HandZone.Count;
			Minion lootHoarder = AddBoardMinion(enemyController, "EX1_096");

			CastArcaneIntellect(game, controller);

			Assert.DoesNotContain(lootHoarder, enemyController.BoardZone);
			Assert.Equal(enemyHandCount + 1, enemyController.HandZone.Count);
		}

		[Fact]
		public void KroluskBarkstripper_RandomChoiceIsReproducibleForSeed()
		{
			Game firstGame = CreateGame();
			Controller firstController = firstGame.CurrentPlayer;
			PlayRoot(firstGame, "SCH_239", firstController);
			Minion[] firstTargets =
			{
				AddBoardMinion(firstController.Opponent, "CS2_182"),
				AddBoardMinion(firstController.Opponent, "CS2_182"),
				AddBoardMinion(firstController.Opponent, "CS2_182")
			};
			CastArcaneIntellect(firstGame, firstController);
			int firstDestroyedIndex = System.Array.FindIndex(firstTargets,
				target => !firstController.Opponent.BoardZone.Contains(target));

			Game secondGame = CreateGame();
			Controller secondController = secondGame.CurrentPlayer;
			PlayRoot(secondGame, "SCH_239", secondController);
			Minion[] secondTargets =
			{
				AddBoardMinion(secondController.Opponent, "CS2_182"),
				AddBoardMinion(secondController.Opponent, "CS2_182"),
				AddBoardMinion(secondController.Opponent, "CS2_182")
			};
			CastArcaneIntellect(secondGame, secondController);
			int secondDestroyedIndex = System.Array.FindIndex(secondTargets,
				target => !secondController.Opponent.BoardZone.Contains(target));

			Assert.InRange(firstDestroyedIndex, 0, firstTargets.Length - 1);
			Assert.Equal(firstDestroyedIndex, secondDestroyedIndex);
			Assert.Equal(2, firstController.Opponent.BoardZone.Count);
			Assert.Equal(2, secondController.Opponent.BoardZone.Count);
		}

		[Fact]
		public void Firebrand_DealsFourDamageRandomlyAcrossEnemyMinionsAfterFriendlySpell()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion firebrand = PlayRoot(game, "SCH_241", controller);
			Minion friendly = AddBoardMinion(controller, "CS2_200");
			Minion[] enemies =
			{
				AddBoardMinion(controller.Opponent, "CS2_200"),
				AddBoardMinion(controller.Opponent, "CS2_200")
			};
			int enemyHealthBefore = enemies.Sum(minion => minion.Health);
			int friendlyHealthBefore = friendly.Health;
			int enemyHeroHealthBefore = controller.Opponent.Hero.Health;

			CastArcaneIntellect(game, controller);

			Assert.Equal(4, enemyHealthBefore - enemies.Sum(minion => minion.Health));
			Assert.Equal(friendlyHealthBefore, friendly.Health);
			Assert.Equal(enemyHeroHealthBefore, controller.Opponent.Hero.Health);
			Assert.Equal(0, firebrand[GameTag.SPELLBURST]);

			CastArcaneIntellect(game, controller);

			Assert.Equal(4, enemyHealthBefore - enemies.Sum(minion => minion.Health));
		}

		[Fact]
		public void Firebrand_ConsumesSpellburstWhenEnemyBoardIsEmpty()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion firebrand = PlayRoot(game, "SCH_241", controller);

			CastArcaneIntellect(game, controller);

			Assert.Equal(0, firebrand[GameTag.SPELLBURST]);
			Minion enemy = AddBoardMinion(controller.Opponent, "CS2_200");
			int enemyHealth = enemy.Health;
			CastArcaneIntellect(game, controller);

			Assert.Equal(enemyHealth, enemy.Health);
		}

		[Fact]
		public void Firebrand_ResolvesDamageDeathrattle()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			PlayRoot(game, "SCH_241", controller);
			Controller enemyController = controller.Opponent;
			int enemyHandCount = enemyController.HandZone.Count;
			Minion lootHoarder = AddBoardMinion(enemyController, "EX1_096");

			CastArcaneIntellect(game, controller);

			Assert.DoesNotContain(lootHoarder, enemyController.BoardZone);
			Assert.Equal(enemyHandCount + 1, enemyController.HandZone.Count);
		}

		[Fact]
		public void Firebrand_RandomSplitIsReproducibleForSeed()
		{
			Game firstGame = CreateGame();
			Controller firstController = firstGame.CurrentPlayer;
			PlayRoot(firstGame, "SCH_241", firstController);
			Minion[] firstTargets =
			{
				AddBoardMinion(firstController.Opponent, "CS2_200"),
				AddBoardMinion(firstController.Opponent, "CS2_200"),
				AddBoardMinion(firstController.Opponent, "CS2_200")
			};
			int[] firstHealthBefore = firstTargets.Select(target => target.Health).ToArray();
			CastArcaneIntellect(firstGame, firstController);
			int[] firstDamage = firstTargets.Select((target, index) => firstHealthBefore[index] - target.Health).ToArray();

			Game secondGame = CreateGame();
			Controller secondController = secondGame.CurrentPlayer;
			PlayRoot(secondGame, "SCH_241", secondController);
			Minion[] secondTargets =
			{
				AddBoardMinion(secondController.Opponent, "CS2_200"),
				AddBoardMinion(secondController.Opponent, "CS2_200"),
				AddBoardMinion(secondController.Opponent, "CS2_200")
			};
			int[] secondHealthBefore = secondTargets.Select(target => target.Health).ToArray();
			CastArcaneIntellect(secondGame, secondController);
			int[] secondDamage = secondTargets.Select((target, index) => secondHealthBefore[index] - target.Health).ToArray();

			Assert.Equal(4, firstDamage.Sum());
			Assert.Equal(firstDamage, secondDamage);
		}

		[Fact]
		public void Spellburst_DoesNotTriggerForOpponentSpell()
		{
			Game game = CreateGame();
			Controller owner = game.CurrentPlayer;
			Minion minion = PlayRoot(game, "SCH_231", owner);

			Assert.True(game.Process(EndTurnTask.Any(game.CurrentPlayer)));
			CastArcaneIntellect(game, game.CurrentPlayer);

			Assert.Equal(1, minion.AttackDamage);
			Assert.Equal(1, minion[GameTag.SPELLBURST]);
		}

		[Fact]
		public void Spellburst_SilenceRemovesPendingTrigger()
		{
			Game game = CreateGame();
			Minion minion = PlayRoot(game, "SCH_231", game.CurrentPlayer);
			minion.Silence();

			CastArcaneIntellect(game, game.CurrentPlayer);

			Assert.True(minion.IsSilenced);
			Assert.Equal(1, minion.AttackDamage);
		}

		[Fact]
		public void Spellburst_ClonePreservesIndependentOneShotState()
		{
			Game game = CreateGame();
			Minion original = PlayRoot(game, "SCH_231", game.CurrentPlayer);
			Game clone = game.Clone(resetRandomSeed: false);
			Minion cloned = Assert.Single(clone.CurrentPlayer.BoardZone);

			Assert.NotSame(original, cloned);
			CastArcaneIntellect(game, game.CurrentPlayer);
			Assert.Equal(3, original.AttackDamage);
			Assert.Equal(1, cloned.AttackDamage);

			CastArcaneIntellect(clone, clone.CurrentPlayer);
			Assert.Equal(3, cloned.AttackDamage);
			CastArcaneIntellect(game, game.CurrentPlayer);
			Assert.Equal(3, original.AttackDamage);
		}

		private static Minion PlayRoot(Game game, string cardId, Controller controller)
		{
			IPlayable entity = Generic.DrawCard(controller, Cards.FromId(cardId));
			entity.Cost = 0;
			Assert.Contains(controller.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				option.Source != null &&
				option.Source.Id == entity.Id);
			Assert.True(game.Process(PlayCardTask.Any(controller, entity)));
			return Assert.IsType<Minion>(entity);
		}

		private static string ResolveCabalAcolyteSelection()
		{
			Game game = CreateGame();
			Controller controller = game.CurrentPlayer;
			Minion acolyte = PlayRoot(game, "SCH_120", controller);
			Minion[] eligible =
			{
				AddBoardMinion(controller.Opponent, "EX1_008"),
				AddBoardMinion(controller.Opponent, "EX1_096")
			};
			Minion tooStrong = AddBoardMinion(controller.Opponent, "CS2_182");

			CastArcaneIntellect(game, controller);

			Minion stolen = Assert.Single(eligible, minion => controller.BoardZone.Contains(minion));
			Assert.Contains(tooStrong, controller.Opponent.BoardZone);
			Assert.Equal(0, acolyte[GameTag.SPELLBURST]);
			return stolen.Card.Id;
		}

		private static void CastArcaneIntellect(Game game, Controller controller)
		{
			IPlayable spell = Generic.DrawCard(controller, Cards.FromId("CS2_023"));
			spell.Cost = 0;
			Assert.Contains(controller.Options(), option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
				option.Source != null &&
				option.Source.Id == spell.Id);
			Assert.True(game.Process(PlayCardTask.Any(controller, spell)));
		}

		private static Minion AddBoardMinion(Controller controller, string cardId)
		{
			Minion minion = (Minion)Entity.FromCard(controller, Cards.FromId(cardId));
			controller.BoardZone.Add(minion);
			return minion;
		}

		private static Game CreateGame()
		{
			Game game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = CardClass.MAGE,
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;
			return game;
		}
	}
}
