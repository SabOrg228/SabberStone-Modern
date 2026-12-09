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
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TimeCardsGen
	{
		// These tags are server-invisible state used only for mechanics that have no native tag.
		internal const GameTag TurnsTaken = (GameTag)125200;
		private const GameTag TalanjiTarget = (GameTag)125201;
		private const GameTag BoonMask = (GameTag)125202;
		private const GameTag BoonCount = (GameTag)125203;

		private const int Arcane = 1;
		private const int Fire = 2;
		private const int Frost = 3;

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> OptionalEnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static bool IsDragonAtLeastFive(Card card) =>
			card.Type == CardType.MINION && card.IsRace(Race.DRAGON) && card.Cost >= 5 && card.Collectible &&
			card.Implemented && !card.HideStat;

		private static bool IsDemonAtLeastFive(Card card) =>
			card.Type == CardType.MINION && card.IsRace(Race.DEMON) && card.Cost >= 5 && card.Collectible &&
			card.Implemented && !card.HideStat;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Clockwork Rager: the counter is raised by the start-of-turn hook, not by Game.Turn,
			// because the first player and the second player have taken different numbers of turns.
			cards["TIME_048"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion minion)) return;
					int turns = c[TurnsTaken];
					if (turns > 0)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_048e"), (IPlayable)s, minion, turns);
				})
			});
			cards["TIME_048e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(0)) { UseScriptTag = true }
			});

			cards["TIME_101"] = new CardDef();

			// Eternus: the health comparison depends on the played copy's current health.  The
			// final target legality check is source-aware in Playable.TargetingRequirements; the
			// task repeats the check so malformed/replayed actions cannot steal an invalid minion.
			cards["TIME_435"] = new CardDef(OptionalEnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion source && t is Minion target && !(target is Location) &&
						target.Health <= source.Health)
						new ControlTask(EntityType.TARGET).Process(g, c, s, t, st);
				})
			})
			{
				TargetingPredicate = target => target is Minion && !(target is Location)
			};

			// Past/Present/Future Conflux share the normal location lifecycle.  Activation is
			// untargeted and advances the same board entity through the three card definitions.
			L.Untargeted("TIME_436", "TIME_436t1", "TIME_436t2");
			cards["TIME_436"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable location)) return;
					M63.Summon(g, c, location,
						M63.RandomCard(g, IsDragonAtLeastFive));
					Generic.ChangeEntityBlock(c, location, Cards.FromId("TIME_436t1"), false);
				})
			});
			cards["TIME_436t1"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable location)) return;
					Card[] choices = M64.DiscoverChoices(g, c, IsDragonAtLeastFive, true);
					if (choices.Length == 0) return;
					Generic.CreateChoiceCards.Invoke(c, location, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, choices,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (s2 is IPlayable current)
								Generic.ChangeEntityBlock(c2, current, Cards.FromId("TIME_436t2"), false);
						}));
				})
			});
			cards["TIME_436t2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable location)) return;
					Card[] choices = M64.DiscoverChoices(g, c, IsDragonAtLeastFive, true);
					if (choices.Length == 0) return;
					Generic.CreateChoiceCards.Invoke(c, location, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, choices,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable chosen)
								M64.AddCopy(c2, s2, chosen.Card);
						}));
				})
			});

			// The Eternal Hold's next-minion discount is a one-shot hand aura.  Its trigger is
			// friendly-only, so an opponent's minion does not consume the discount.
			L.Untargeted("TIME_446");
			cards["TIME_446"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] choices = M64.DiscoverChoices(g, c, IsDemonAtLeastFive, true);
					if (choices.Length == 0) return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!c2.DeckZone.Any(p => p.Card.Type == CardType.MINION))
								Generic.AddEnchantmentBlock(g2, Cards.FromId("TIME_446e"), (IPlayable)s2, c2);
						}));
				})
			});
			cards["TIME_446e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(1)) { Condition = SelfCondition.IsMinion },
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment enchantment && t is Minion && !(t is Location))
							enchantment.Remove();
					})
				}
			});

			// Talanji/Bwonsamdi.  Talanji stores the exact drawn or resurrected entity while the
			// boon choice is pending; the mask is carried by Bwonsamdi and survives transformations.
			cards["TIME_619"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable source)) return;
					IPlayable bwonsamdi = c.DeckZone.FirstOrDefault(p => p.Card.Id == "TIME_619t");
					if (bwonsamdi != null)
						bwonsamdi = Generic.Draw(c, bwonsamdi);
					else
					{
						Minion dead = c.GraveyardZone.OfType<Minion>().LastOrDefault(p => p.Card.Id == "TIME_619t");
						if (dead != null && !c.BoardZone.IsFull)
						{
							var raised = (Minion)Entity.FromCard(c, dead.Card);
							raised[BoonMask] = dead[BoonMask];
							raised[BoonCount] = dead[BoonCount];
							ApplyBoonKeywords(raised, raised[BoonMask]);
							Generic.SummonBlock.Invoke(g, raised, -1, source);
							bwonsamdi = raised;
						}
					}
					if (bwonsamdi == null) return;
					source[TalanjiTarget] = bwonsamdi.Id;
					ChooseBoon(g, c, source);
				})
			});
			cards["TIME_619e"] = new CardDef(new Power { Enchant = new Enchant(Effects.TauntEff) });
			cards["TIME_619e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Lifesteal) });
			cards["TIME_619e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });
			cards["TIME_619e4"] = new CardDef(new Power { Enchant = new Enchant(Effects.TauntEff) });
			cards["TIME_619e5"] = new CardDef(new Power { Enchant = new Enchant(Effects.Lifesteal) });
			cards["TIME_619e6"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });
			cards["TIME_619t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion bwonsamdi)) return;
					int cost = bwonsamdi.Card[GameTag.TAG_SCRIPT_DATA_NUM_1] + 2 * bwonsamdi[BoonCount];
					Card summonedCard = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost && p.Collectible &&
						p.Implemented && !p.HideStat);
					if (summonedCard == null || c.BoardZone.IsFull) return;
					Minion summoned = Entity.FromCard(c, summonedCard) as Minion;
					if (summoned == null) return;
					ApplyBoonKeywords(summoned, bwonsamdi[BoonMask]);
					Generic.SummonBlock.Invoke(g, summoned, -1, bwonsamdi);
				})
			});
			cards["TIME_619t2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new DamageTask(2, EntityType.ENEMIES, true).Process(g, c, s, t, st);
					IPlayable bwonsamdi = c.BoardZone.Cast<IPlayable>().Concat(c.HandZone).Concat(c.DeckZone)
						.Concat(c.GraveyardZone.Reverse()).FirstOrDefault(p => p.Card.Id == "TIME_619t");
					if (bwonsamdi == null) return;
					if (s is IPlayable source)
					{
						source[TalanjiTarget] = bwonsamdi.Id;
						ChooseBoon(g, c, source);
					}
				})
			});
			cards["TIME_619t3"] = Boon(1, "TIME_619e");
			cards["TIME_619t4"] = Boon(2, "TIME_619e2");
			cards["TIME_619t5"] = Boon(4, "TIME_619e3");

			// Alternate Reality replaces only existing hand/deck entities.  Each replacement is
			// a fresh random Choose One card, then receives a real -1 cost enchantment.
			cards["TIME_707"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = DarkGiftCardsGen.PastPool().Where(p =>
						p.ChooseOne && p.Collectible && p.Implemented && !p.HideStat).ToArray();
					if (pool.Length == 0) return;
					foreach (IPlayable card in c.HandZone.ToArray().Concat(c.DeckZone.ToArray()).ToArray())
					{
						Card replacement = pool[g.Random.Next(pool.Length)];
						g.OnRandomHappened(pool.Length > 1);
						IPlayable transformed = Generic.ChangeEntityBlock(c, card, replacement, true);
						if (transformed != null)
							Effects.ReduceCost(1).ApplyTo(transformed);
					}
				})
			});

			// Temporal Construct draws only the excess damage beyond the target's current health.
			cards["TIME_858"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable source) || !(t is Minion target) || target is Location) return;
					int excess = Math.Max(0, 5 - target.Health);
					Generic.DamageCharFunc.Invoke(source, target, 5, false);
					for (int i = 0; i < excess; i++) Generic.Draw(c);
				})
			});
		}

		private static void ApplyBoonKeywords(Minion minion, int mask)
		{
			if ((mask & 1) != 0) Effects.TauntEff.ApplyTo(minion);
			if ((mask & 2) != 0) Effects.Lifesteal.ApplyTo(minion);
			if ((mask & 4) != 0) Effects.Rush.ApplyTo(minion);
		}

		private static CardDef Boon(int keyword, string enchantment) => new CardDef(new Power
		{
			PowerTask = new CustomTask((game, player, source, target, stack) =>
			{
				if (source is not IPlayable choice || target is not Minion bwonsamdi || bwonsamdi.Card.Id != "TIME_619t")
					return;
				bwonsamdi[BoonCount]++;
				bwonsamdi[BoonMask] |= keyword;
				Generic.AddEnchantmentBlock(game, Cards.FromId(enchantment), choice, bwonsamdi);
			})
		});

		private static void ChooseBoon(Game g, Controller c, IPlayable source)
		{
			Card[] offers = new[] { Cards.FromId("TIME_619t3"), Cards.FromId("TIME_619t4"), Cards.FromId("TIME_619t5") };
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.KEEP, offers,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (t2 is IPlayable picked && g2.IdEntityDic.TryGetValue(s2[TalanjiTarget], out IPlayable target))
						picked.Power.PowerTask.Process(g2, c2, picked, target, st2);
				}));
		}

		// Each controller turn contributes once to Clockwork Rager's Battlecry.
		internal static void OnTurnStart(Game game, Controller controller) => controller[TurnsTaken]++;

		// Called after a card has actually been shattered (not when a card merely changes zone).
		internal static void OnShatter(Game game, Controller controller)
		{
			foreach (Minion minion in controller.BoardZone.Where(m => m.Card.Id == "TIME_101" && !m.IsSilenced).ToArray())
				new DamageTask(2, EntityType.OP_MINIONS).Process(game, controller, minion, null);
		}
	}
}
