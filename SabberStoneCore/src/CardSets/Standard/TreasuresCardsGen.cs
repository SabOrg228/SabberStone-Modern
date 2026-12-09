// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TreasuresCardsGen
	{
		private static readonly string[] TreasureIds =
		{
			"ONY_005tc5", "ONY_005tc6", "ONY_005ta10", "ONY_005ta3", "ONY_005ta2",
			"ONY_005ta1", "ONY_005ta9", "ONY_005tb7", "ONY_005ta11", "ONY_005ta7",
			"ONY_005ta12", "ONY_005ta13", "ONY_005tb1", "ONY_005ta8", "ONY_005tb14",
			"ONY_005tb13", "ONY_005tb8", "ONY_005tb12", "ONY_005tb9", "ONY_005ta5",
			"ONY_005tb2", "ONY_005ta4", "ONY_005tb5", "ONY_005tb4", "ONY_005tc3",
			"ONY_005ta6", "ONY_005tc1", "ONY_005tc2"
		};

		private static readonly string[] AnnoyingMinionIds =
		{
			"ETC_109", "GVG_085", "BOT_911", "OG_145", "ETC_321"
		};

		private static Dictionary<PlayReq, int> MinionTarget(bool enemy = false, bool friendly = false,
			bool targetIfAvailable = false) =>
			new Dictionary<PlayReq, int>
			{
				{ targetIfAvailable ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}.AddEnemy(enemy).AddFriendly(friendly);

		private static Dictionary<PlayReq, int> AddEnemy(this Dictionary<PlayReq, int> requirements, bool enemy)
		{
			if (enemy) requirements[PlayReq.REQ_ENEMY_TARGET] = 0;
			return requirements;
		}

		private static Dictionary<PlayReq, int> AddFriendly(this Dictionary<PlayReq, int> requirements, bool friendly)
		{
			if (friendly) requirements[PlayReq.REQ_FRIENDLY_TARGET] = 0;
			return requirements;
		}

		private static bool PlayedFourOtherDragons(Controller controller, IEntity source)
		{
			return controller.PlayHistory.Count(entry => entry.SourceId != source.Id &&
				entry.SourceCard != null &&
				entry.SourceCard.Type == CardType.MINION && entry.SourceCard.IsRace(Race.DRAGON)) >= 4;
		}

		private static Card[] Offers(Game game, IEnumerable<string> selected)
		{
			HashSet<string> selectedIds = new HashSet<string>(selected ?? Enumerable.Empty<string>());
			Card[] pool = TreasureIds
				.Select(Cards.FromId)
				.Where(card => !selectedIds.Contains(card.Id))
				.ToArray();
			Card[] result = DiscoverTask.GetChoices(new[] { pool }, 3, game.Random);
			if (result.Length > 1) game.OnRandomHappened(true);
			return result;
		}

		private static void AddDeckCard(Controller controller, IEntity source, string id)
		{
			if (controller.DeckZone.IsFull) return;
			IPlayable card = Entity.FromCard(controller, Cards.FromId(id), new EntityData
			{
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			controller.DeckZone.Add(card);
		}

		private static void QueueTreasureChoice(Game game, Controller controller, IEntity source, Card[] offers,
			IList<IPlayable> selected = null)
		{
			if (offers.Length == 0) return;

			// A repeated battlecry can already have a choice queued. Keep this craft's
			// next choice ahead of that unrelated chain, then reconnect the chain.
			Choice deferred = controller.Choice?.NextChoice;
			if (controller.Choice != null)
				controller.Choice.NextChoice = null;
			Generic.CreateChoiceCards.Invoke(controller, source, selected, ChoiceType.GENERAL, ChoiceAction.STACK,
				offers, ChooseTreasure);
			if (deferred == null || controller.Choice == null) return;

			Choice generated = controller.Choice.NextChoice;
			if (generated == null)
				controller.Choice.NextChoice = deferred;
			else
			{
				while (generated.NextChoice != null)
					generated = generated.NextChoice;
				generated.NextChoice = deferred;
			}
		}

		private static readonly ISimpleTask ChooseTreasure = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(target is IPlayable picked) || !TreasureIds.Contains(picked.Card.Id)) return;

			// ChoiceAction.STACK adds the selected entity before the callback runs.
			// Carry that stack forward; a repeated battlecry may otherwise leave the
			// first pick in every queued choice and prevent the next pick from opening.
			List<string> selected = stack?.Playables?.Select(card => card.Card.Id)
				.Where(id => TreasureIds.Contains(id)).Distinct().ToList() ?? new List<string>();
			if (!selected.Contains(picked.Card.Id))
				selected.Add(picked.Card.Id);

			if (selected.Count == 5)
			{
				foreach (IPlayable card in controller.DeckZone.ToArray())
					controller.DeckZone.Remove(card);

				bool blade = selected.Contains("ONY_005tc5");
				bool hilt = selected.Contains("ONY_005tc6");
				foreach (string id in selected)
					if (!(blade && hilt && (id == "ONY_005tc5" || id == "ONY_005tc6")))
					{
						AddDeckCard(controller, source, id);
						AddDeckCard(controller, source, id);
					}
				if (blade && hilt)
				{
					AddDeckCard(controller, source, "ONY_005tc7");
					AddDeckCard(controller, source, "ONY_005tc7");
				}
				controller.DeckZone.Shuffle();
				return;
			}

			QueueTreasureChoice(game, controller, source, Offers(game, selected), stack?.Playables);
		});

		private static readonly ISimpleTask CraftTreasures = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!PlayedFourOtherDragons(controller, source)) return;
			foreach (IPlayable card in controller.DeckZone.ToArray()) controller.DeckZone.Remove(card);
			QueueTreasureChoice(game, controller, source, Offers(game, Enumerable.Empty<string>()));
		});

		private static readonly ISimpleTask Crusty = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(source is Minion minion) || !(target is Minion victim)) return;
			int attack = victim.AttackDamage;
			int health = victim.Health;
			new DestroyTask(EntityType.TARGET).Process(game, controller, source, target, stack);
			Effects.Attack_N(attack).ApplyTo(minion);
			Effects.Health_N(health).ApplyTo(minion);
		});

		private static readonly ISimpleTask HolyBook = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(target is Minion victim)) return;
			Card card = victim.Card;
			new SilenceTask(EntityType.TARGET).Process(game, controller, source, target, stack);
			new DestroyTask(EntityType.TARGET).Process(game, controller, source, target, stack);
			if (controller.BoardZone.IsFull) return;
			Minion copy = Entity.FromCard(controller, card) as Minion;
			if (copy == null) return;
			Effects.SetAttackHealth(10).ToList().ForEach(effect => effect.ApplyTo(copy));
			Generic.SummonBlock.Invoke(game, copy, -1, source);
		});

		private static readonly ISimpleTask VampiricFangs = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(target is Minion victim)) return;
			int health = victim.Health;
			new DestroyTask(EntityType.TARGET).Process(game, controller, source, target, stack);
			controller.Hero.TakeHeal((IPlayable)source, health);
		});

		private static readonly ISimpleTask Bubba = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(target is Minion victim)) return;
			for (int i = 0; i < 6 && !controller.BoardZone.IsFull; i++)
			{
				Minion hound = Entity.FromCard(controller, Cards.FromId("ONY_005ta5t"), new EntityData
				{
					{ GameTag.ZONE, (int)Zone.PLAY },
					{ GameTag.DISPLAYED_CREATOR, source.Id }
				}) as Minion;
				if (hound == null) break;
				Generic.SummonBlock.Invoke(game, hound, -1, source);
				Effects.Rush.ApplyTo(hound);
				if (victim.Zone != null && victim.Zone.Type == Zone.PLAY)
				{
					Generic.AttackBlock.Invoke(controller, hound, victim, true, false);
					game.ProcessTasks();
				}
			}
		});

		private static readonly ISimpleTask Reflections = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(target is Minion chosen)) return;
			while (controller.BoardZone.Count < controller.BoardZone.MaxSize)
			{
				Minion[] before = controller.BoardZone.GetAll();
				new SummonCopyTask(EntityType.TARGET).Process(game, controller, source, target, stack);
				Minion copy = controller.BoardZone.GetAll().FirstOrDefault(minion => !before.Contains(minion));
				if (copy == null) break;
				Effects.SetAttackHealth(1).ToList().ForEach(effect => effect.ApplyTo(copy));
			}
		});

		private static readonly ISimpleTask BananaSplit = new CustomTask((game, controller, source, target, stack) =>
		{
			if (!(target is Minion chosen)) return;
			Effects.AttackHealth_N(2).ToList().ForEach(effect => effect.ApplyTo(chosen));
			new SummonCopyTask(EntityType.TARGET).Process(game, controller, source, target, stack);
			new SummonCopyTask(EntityType.TARGET).Process(game, controller, source, target, stack);
		});

		private static readonly ISimpleTask PuzzleBox = new CustomTask((game, controller, source, target, stack) =>
		{
			foreach (Minion minion in controller.BoardZone.GetAll().Concat(controller.Opponent.BoardZone.GetAll()).ToArray())
			{
				int cost = minion.Card.Cost + 3;
				Card[] pool = GoldwingMinionsCardsGen.FormatPool(game)
					.Where(card => card.Type == CardType.MINION && card.Cost == cost).ToArray();
				if (pool.Length == 0) continue;
				if (pool.Length > 1) game.OnRandomHappened(true);
				Generic.ChangeEntityBlock.Invoke(controller, minion, pool[game.Random.Next(pool.Length)], true);
			}
		});

		private static readonly ISimpleTask EmbersOfRagnaros = new CustomTask((game, controller, source, target, stack) =>
		{
			for (int shot = 0; shot < 3; shot++)
			{
				ICharacter[] enemies = IncludeTask.GetEntities(EntityType.ENEMIES, controller, source, target, stack?.Playables)
					.OfType<ICharacter>()
					.Where(character => !character.ToBeDestroyed)
					.ToArray();
				if (enemies.Length == 0) return;
				if (enemies.Length > 1) game.OnRandomHappened(true);
				Generic.DamageCharFunc.Invoke((IPlayable)source, enemies[game.Random.Next(enemies.Length)], 8, true);
			}
		});

		private static readonly ISimpleTask AnnoyingHorn = new CustomTask((game, controller, source, target, stack) =>
		{
			Card[] pool = AnnoyingMinionIds.Select(Cards.FromId).ToArray();
			for (int i = controller.BoardZone.Count; i < controller.BoardZone.MaxSize && pool.Length > 0; i++)
			{
				game.OnRandomHappened(pool.Length > 1);
				new SummonTask(SummonSide.DEFAULT, pool[game.Random.Next(pool.Length)]).Process(game, controller, source, target, stack);
			}
		});

		private static readonly ISimpleTask CanopicJars = new CustomTask((game, controller, source, target, stack) =>
		{
			foreach (Minion minion in controller.BoardZone.GetAll().ToArray())
				Generic.AddEnchantmentBlock(game, Cards.FromId("ONY_005tb7e"), (IPlayable)source, minion);
		});

		private static readonly ISimpleTask AncientSnake = new CustomTask((game, controller, source, target, stack) =>
		{
			new SummonTask("ONY_005tb5t", 3).Process(game, controller, source, target, stack);
		});

		private static readonly ISimpleTask AnnoyingFanBattlecry = new AddEnchantmentTask("ETC_109e", EntityType.TARGET);

		private static readonly ISimpleTask CanopicDeathrattle = new CustomTask((game, controller, source, target, stack) =>
		{
			Card card = GoldwingMinionsCardsGen.RandomCard(game,
				candidate => candidate.Type == CardType.MINION && candidate.Rarity == Rarity.LEGENDARY);
			if (card != null) GoldwingMinionsCardsGen.Summon(game, controller, source, card);
		});

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			cards["ONY_005"] = new CardDef(new Power { PowerTask = CraftTreasures });
			cards["ONY_005ta1"] = new CardDef(MinionTarget(), new Power { PowerTask = new DestroyTask(EntityType.TARGET) });
			cards["ONY_005ta2"] = new CardDef(MinionTarget(), new Power { PowerTask = new AddEnchantmentTask("ONY_005ta2e", EntityType.TARGET) });
			cards["ONY_005ta2e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(4).Concat(new[] { Effects.TauntEff }).ToArray()) });
			cards["ONY_005ta3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
					SingleTask = new SilenceTask(EntityType.EVENT_TARGET)
				}
			});
			cards["ONY_005ta4"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(8, EntityType.OP_HERO, true), ComplexTask.Freeze(EntityType.OP_HERO))
			});
			cards["ONY_005ta5"] = new CardDef(MinionTarget(true), new Power { PowerTask = Bubba });
			cards["ONY_005ta5t"] = new CardDef();
			cards["ONY_005ta6"] = new CardDef(MinionTarget(), new Power { PowerTask = HolyBook });
			cards["ONY_005ta7"] = new CardDef(MinionTarget(targetIfAvailable: true), new Power { PowerTask = Crusty });
			cards["ONY_005ta8"] = new CardDef(new Power { PowerTask = ComplexTask.Create(new DrawTask(2), new ArmorTask(4)) });
			cards["ONY_005ta9"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion minion && minion.Zone == c.BoardZone && !minion.ToBeDestroyed &&
							g.CurrentEventData?.EventTarget is Minion)
							new TransformTask("ONY_005ta9t", EntityType.SOURCE).Process(g, c, s, t, st);
					})
				}
			});
			cards["ONY_005ta9t"] = new CardDef();
			cards["ONY_005ta10"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] hand = c.Opponent.HandZone.ToArray();
					if (hand.Length == 0 || c.HandZone.IsFull) return;
					if (hand.Length > 1) g.OnRandomHappened(true);
					IPlayable copy = Entity.FromCard(c, hand[g.Random.Next(hand.Length)].Card);
					Effects.ReduceCost(3).ApplyTo(copy);
					Generic.AddHandPhase.Invoke(c, copy);
				})
			});
			cards["ONY_005ta11"] = new CardDef(new Power
			{
				Aura = new MultiAura(
					new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
						p => p.Controller[UnderbrushTrackerCardsGen.ResolvedSpells] -
							Math.Max(0, p[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1)),
					new AdaptiveEffect(GameTag.HEALTH, EffectOperator.ADD,
						p => p.Controller[UnderbrushTrackerCardsGen.ResolvedSpells] -
							Math.Max(0, p[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1))),
				HandStatBase = p => p.Card.ATK + p.Controller[UnderbrushTrackerCardsGen.ResolvedSpells]
			});
			cards["ONY_005ta12"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new SummonCopyTask(EntityType.SOURCE)
				}
			});
			cards["ONY_005ta13"] = new CardDef(new Power { PowerTask = PuzzleBox });
			cards["ONY_005tb1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TARGET)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new AddEnchantmentTask("ONY_005tb1e", EntityType.HERO)
				}
			});
			cards["ONY_005tb1e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Immune),
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});
			cards["ONY_005tb2"] = new CardDef(MinionTarget(), new Power { PowerTask = new AddEnchantmentTask("ONY_005tb2e", EntityType.TARGET) });
			cards["ONY_005tb2e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Rush, Effects.Windfury,
					new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1), Effects.Lifesteal,
					new Effect(GameTag.POISONOUS, EffectOperator.SET, 1), Effects.TauntEff, Effects.StealthEff)
			});
			cards["ONY_005tb4"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new SilenceTask(EntityType.OP_MINIONS), new DestroyTask(EntityType.OP_MINIONS))
			});
			cards["ONY_005tb5"] = new CardDef(new Power { PowerTask = AncientSnake });
			cards["ONY_005tb7"] = new CardDef(new Power { PowerTask = CanopicJars });
			cards["ONY_005tb7e"] = new CardDef(new Power { DeathrattleTask = CanopicDeathrattle });
			cards["ONY_005tb8"] = new CardDef(MinionTarget(), new Power { PowerTask = Reflections });
			cards["ONY_005tb9"] = new CardDef(MinionTarget(friendly: true), new Power { PowerTask = BananaSplit });
			cards["ONY_005tb12"] = new CardDef(new Power { PowerTask = new SummonTask("GVG_110t", 7) });
			cards["ONY_005tb13"] = new CardDef(new Power { DeathrattleTask = new SummonCopyTask(EntityType.SOURCE) });
			cards["ONY_005tb14"] = new CardDef(MinionTarget(true), new Power { PowerTask = VampiricFangs });
			cards["ONY_005tc1"] = new CardDef(new Power { PowerTask = EmbersOfRagnaros });
			cards["ONY_005tc2"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumFriendlyMinionsThatDiedThisGame +
					p.Controller.Opponent.NumFriendlyMinionsThatDiedThisGame),
				PowerTask = new DamageTask(7, EntityType.ENEMIES, true)
			});
			cards["ONY_005tc3"] = new CardDef(new Power { PowerTask = AnnoyingHorn });
			cards["ONY_005tc5"] = new CardDef();
			cards["ONY_005tc6"] = new CardDef(MinionTarget(), new Power { PowerTask = new AddEnchantmentTask("ONY_005tc6e", EntityType.TARGET) });
			cards["ONY_005tc6e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });
			cards["ONY_005tc7"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new DamageTask(4, EntityType.ENEMIES)
				}
			});

			cards["ETC_109"] = new CardDef(MinionTarget(), new Power { PowerTask = AnnoyingFanBattlecry });
			cards["ETC_109e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.CANT_ATTACK, EffectOperator.SET, 1)),
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.ALL,
					OwnerCondition = (owner, sender) => owner is Enchantment enchantment &&
						enchantment.Creator != null && enchantment.Creator.Id == sender.Id,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});
		}
	}
}
