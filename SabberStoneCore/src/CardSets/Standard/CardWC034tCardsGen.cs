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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class CardWC034tCardsGen
	{
		private const GameTag ChefEggId = (GameTag)112001;
		private const GameTag SharpshooterMode112004 = (GameTag)112004;
		private const GameTag HowdyfinRefillGuard = (GameTag)112082;
		private static readonly string[] Adventurers =
		{
			"WC_034t", "WC_034t2", "WC_034t3", "WC_034t4",
			"WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8"
		};

		internal static Card RandomAdventurer(Game game) => Cards.FromId(M74.RandomOf(game, Adventurers));

		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static bool Live(Minion minion) =>
			minion != null && !minion.IsDead && !minion.ToBeDestroyed && !minion.Untouchable;

		private static Minion[] Row(Controller controller) => M74.Row(controller);

		private static IEnumerable<Minion> AllMinions(Controller controller) =>
			Row(controller).Concat(Row(controller.Opponent));

		private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
			new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st))
			});

		private static Trigger On(TriggerType type, TriggerSource source,
			Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
			new Trigger(type)
			{
				TriggerSource = source,
				SingleTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st))
			};

		internal static Trigger FlipTrigger(string otherId)
		{
			return new Trigger(TriggerType.TURN_END)
			{
				TriggerActivation = TriggerActivation.HAND,
				TriggerSource = TriggerSource.ALL,
				EitherTurn = true,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable card && s.Zone is HandZone)
						Generic.ChangeEntityBlock(c, card, Cards.FromId(otherId), true);
				})
			};
		}

		private static void SummonChefEgg(Game g, Controller c, IEntity source)
		{
			if (c.BoardZone.IsFull)
				return;
			Minion egg = Entity.FromCard(c, Cards.FromId("FP1_007")) as Minion;
			if (egg == null)
				return;
			Generic.SummonBlock.Invoke(g, egg, -1, source);
			if (source is IPlayable chef && egg.Zone == c.BoardZone)
				chef[ChefEggId] = egg.Id;
		}

		private static void DestroyChefEgg(Game g, Controller c, IEntity source)
		{
			if (!(source is IPlayable chef) || chef[ChefEggId] == 0 ||
				!g.IdEntityDic.TryGetValue(chef[ChefEggId], out IPlayable entity) || !(entity is Minion egg) ||
				egg.Zone != egg.Controller.BoardZone)
				return;
			egg.Destroy();
		}

		private static void ApplyWaveEnchantment(Game g, Controller c, IEntity source, string enchantment)
		{
			foreach (Minion minion in AllMinions(c).Where(minion => minion != source && Live(minion)).ToArray())
				M74.Enchant(g, source, minion, enchantment);
		}

		private static void SummonJormungars(Game g, Controller c, IEntity source)
		{
			List<IPlayable> eligible = c.DeckZone
				.Where(card => card.Card.Type == CardType.MINION && card.Card.IsRace(Race.BEAST) && card.Cost <= 3)
				.ToList();
			for (int i = 0; i < 2 && eligible.Count > 0 && !c.BoardZone.IsFull; i++)
			{
				IPlayable picked = M74.RandomOf(g, eligible);
				eligible.Remove(picked);
				M85.Summon(g, c, source, picked.Card);
			}
		}

		private static void DamageOtherMinions(Game g, Controller c, IEntity source, int amount)
		{
			if (amount <= 0)
				return;
			foreach (Minion minion in AllMinions(c).Where(minion => minion != source && Live(minion)).ToArray())
				Generic.DamageCharFunc((IPlayable)source, minion, amount, false);
		}

		private static void DamageRandomEnemy(Game g, Controller c, IEntity source)
		{
			ICharacter enemy = M74.RandomOf(g, M85.Enemies(c));
			if (enemy != null)
				Generic.DamageCharFunc((IPlayable)source, enemy, 2, false);
		}

		private static void RefillHowdyfin(Game g, Controller c, IEntity source)
		{
			if (source == null || c == null || c[HowdyfinRefillGuard] != 0)
				return;

			c[HowdyfinRefillGuard] = 1;
			try
			{
				while (c.HandZone.Count < 3)
				{
					Card random = M63.RandomCard(g, card =>
						card.Type == CardType.MINION && card.IsRace(Race.MURLOC));
					if (random == null)
						return;

					int count = c.HandZone.Count;
					M63.AddToHand(c, source, random);
					if (c.HandZone.Count <= count)
						return;
				}
			}
			finally
			{
				c[HowdyfinRefillGuard] = 0;
			}
		}

		// HandZone calls this after an actual add or removal. The callback is deliberately
		// stateless: cloning keeps the live AFTER_PLAY_CARD trigger on each Howdyfin and
		// this scan therefore works for both the original game and its clone.
		internal static void OnHandChanged(Controller controller)
		{
			if (controller == null || controller.HandZone.Count >= 3)
				return;

			foreach (Minion howdyfin in Row(controller)
				.Where(minion => minion.Card.Id == "WW_333" && minion.ActivatedTrigger != null &&
					!minion.IsSilenced && !minion.IsDead && !minion.Untouchable)
				.ToArray())
			{
				RefillHowdyfin(controller.Game, controller, howdyfin);
				if (controller.HandZone.Count >= 3)
					return;
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// VAC_942: gain Attack and Health equal to the damage lost by this hero this turn.
			cards["VAC_942"] = Effect((g, c, s, t, st) =>
			{
				int damage = c.Hero.LastDamagedOnTurn == g.Turn
					? Math.Max(0, c.Hero.DamageTakenThisTurn - c[BananaCardsGen.DamageOnOpponentTurn])
					: 0;
				if (damage > 0)
					M74.Enchant(g, s, s, "VAC_942e", damage);
			});

			// VAC_942e: Increased stats.
			cards["VAC_942e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});

			// VAC_946: create the temporary Egg and destroy that exact entity on death.
			cards["VAC_946"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonChefEgg(g, c, s)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => DestroyChefEgg(g, c, s))
			});

			// VAC_947: the two passes use separate enchantments so the original stats are restored.
			cards["VAC_947"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ApplyWaveEnchantment(g, c, s, "VAC_947e1")),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => ApplyWaveEnchantment(g, c, s, "VAC_947e2"))
			});
			cards["VAC_947e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(-1), Effects.Health_N(-1))
			});
			cards["VAC_947e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1))
			});

			// WC_004: choose one Beast in hand at random after the Deathrattle fires.
			cards["WC_004"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable beast = M74.RandomOf(g, c.HandZone
						.Where(card => card.Card.Type == CardType.MINION && card.Card.IsRace(Race.BEAST))
						.ToList());
					M74.Enchant(g, s, beast, "WC_004t");
				})
			});
			cards["WC_004t"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(2))
			});

			// WC_023: only the first friendly draw event in each turn receives the health-cost marker.
			cards["WC_023"] = new CardDef(new Power
			{
				Trigger = On(TriggerType.DRAW, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
				{
					if (c.NumCardsDrawnThisTurn == 1 && t is IPlayable drawn)
						M74.Enchant(g, s, drawn, "WC_023e");
				})
			});
			cards["WC_023e"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)
				{
					RemoveWhenPlayed = true
				}
			});

			// WC_027: one of the complete native Adventurer token choices.
			cards["WC_027"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					M85.Summon(g, c, s, RandomAdventurer(g));
				})
			});

			// WC_041: destroy every frozen minion in both rows.
			cards["WC_041"] = Effect((g, c, s, t, st) =>
			{
				foreach (Minion frozen in AllMinions(c).Where(minion => minion.IsFrozen && Live(minion)).ToArray())
					frozen.Destroy();
			});

			// WON_028: summon copies; the selected physical cards remain in the deck.
			cards["WON_028"] = Effect((g, c, s, t, st) => SummonJormungars(g, c, s));

			// WON_066: Highlander condition gates the full-format Dragon Discover and its damage pass.
			cards["WON_066"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<string> deckIds = c.DeckZone.Select(card => card.Card.Id).ToList();
					if (deckIds.Count != deckIds.Distinct().Count())
						return;
					M63.Discover(card => card.Type == CardType.MINION && card.IsRace(Race.DRAGON), anyClass: true,
						afterPick: new CustomTask((g2, c2, s2, picked, stack) =>
						{
							if (picked != null)
								DamageOtherMinions(g2, c2, s2, picked.Card.Cost);
						})).Process(g, c, s, null);
				})
			});

			// WON_104: always summon one 1/3 Taunt Voidwalker, then repeat while behind.
			cards["WON_104"] = Effect((g, c, s, t, st) =>
			{
				if (c.BoardZone.IsFull)
					return;
				M85.Summon(g, c, s, Cards.FromId("CS2_065"));
				while (Row(c).Length < Row(c.Opponent).Length && !c.BoardZone.IsFull)
					M85.Summon(g, c, s, Cards.FromId("CS2_065"));
			});

			// WON_116: full-format Taunt Discover; the selected card is placed in hand by Discover.
			cards["WON_116"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(card => card.Type == CardType.MINION && card[GameTag.TAUNT] == 1,
					anyClass: true,
					afterPick: new CustomTask((g, c, s, picked, st) =>
					{
						if (picked != null)
							new ArmorTask(picked.Card.Cost).Process(g, c, s, picked, st);
					}))
			});

			// WON_345: consume a random Taunt minion from the deck and summon it.
			cards["WON_345"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> taunts = c.DeckZone
						.Where(card => card.Card.Type == CardType.MINION && card.Card[GameTag.TAUNT] == 1)
						.ToList();
					IPlayable picked = M74.RandomOf(g, taunts);
					if (picked == null)
						return;
					c.DeckZone.Remove(picked);
					M85.Summon(g, c, s, picked.Card);
				})
			});

			// WORK_017: the stat increase is permanent; Immune lasts only for this turn.
			cards["WORK_017"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					M74.Enchant(g, s, target, "WORK_017e2");
					M74.Enchant(g, s, target, "WORK_017e");
				}),
				Trigger = FlipTrigger("WORK_017t")
			});
			cards["WORK_017e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.IMMUNE, EffectOperator.SET, 1)) { IsOneTurnEffect = true }
			});
			cards["WORK_017e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2))
			});
			cards["WORK_017t"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					target.Silence();
					M74.Enchant(g, s, target, "WORK_017te");
				}),
				Trigger = FlipTrigger("WORK_017")
			});
			cards["WORK_017te"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(-2))
			});

			// WORK_019: each real damage event grants a Coin.
			cards["WORK_019"] = new CardDef(new Power
			{
				Trigger = On(TriggerType.TAKE_DAMAGE, TriggerSource.SELF,
					(g, c, s, t, st) => M85.AddToHand(c, s, Cards.FromId("GAME_005")))
			});

			// WORK_041: attach a one-shot hand aura for the next Location.
			cards["WORK_041"] = new CardDef(new Power
			{
				DeathrattleTask = new AddEnchantmentTask("WORK_041e", EntityType.CONTROLLER)
			});
			cards["WORK_041e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = new SelfCondition(p => p.Card.Type == CardType.LOCATION),
					RemoveTrigger = (TriggerType.PLAY_CARD, new SelfCondition(p => p.Card.Type == CardType.LOCATION))
				}
			});

			// WW_322: native Excavation reward, made free after it enters the hand.
			cards["WW_322"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable treasure = ExcavateMechanics.Excavate(c, (IPlayable)s);
					if (treasure != null)
						treasure.Cost = 0;
				})
			});

			// WW_333: keep refilling to three after hand changes; the after-play trigger
			// covers the card's own move from hand to board before the next hand callback.
			cards["WW_333"] = new CardDef(new Power
			{
				Trigger = On(TriggerType.AFTER_PLAY_CARD, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
				{
					RefillHowdyfin(g, c, s);
				})
			});

			// WW_346: damage all enemy minions by this minion's Attack.
			cards["WW_346"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion tortoise) || tortoise.AttackDamage <= 0)
						return;
					foreach (Minion enemy in Row(c.Opponent).Where(Live).ToArray())
						Generic.DamageCharFunc((IPlayable)s, enemy, tortoise.AttackDamage, false);
				})
			});

			// WW_359: open Badlands Jail only at 20 Health or less.
			cards["WW_359"] = Effect((g, c, s, t, st) =>
			{
				if (c.Hero.Health <= 20)
					M85.AddToHand(c, s, Cards.FromId("WW_359t"));
			});
			cards["WW_359t"] = new CardDef(new Dictionary<PlayReq, int>(), new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target)
						DormantMechanics.PutToSleep(target, 3);
				})
			});

			// WW_366: one less for each other card in hand, with the printed keywords from metadata.
			cards["WW_366"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => Math.Max(0, p.Controller.HandZone.Count - 1))
			});

			// WW_402: alternate between the Naga and spell triggers after each activation.
			cards["WW_402"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_PLAY_MINION)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						Condition = new SelfCondition(p => p.Card.IsRace(Race.NAGA)),
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (!(s is IPlayable source) || source[SharpshooterMode112004] != 0)
								return;
							source[SharpshooterMode112004] = 1;
							DamageRandomEnemy(g, c, source);
							M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL);
						})
					},
					new Trigger(TriggerType.AFTER_CAST)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						Condition = SelfCondition.IsSpell,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (!(s is IPlayable source) || source[SharpshooterMode112004] != 1)
								return;
							source[SharpshooterMode112004] = 0;
							DamageRandomEnemy(g, c, source);
							M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.NAGA));
						})
					})
			});
		}
	}
}
