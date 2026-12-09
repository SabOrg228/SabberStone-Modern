// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class WildBCardsGen
	{
		private const GameTag Counter = GameTag.TAG_SCRIPT_DATA_NUM_1;

		private static readonly SelfCondition Demon = new SelfCondition(p => M74.IsMinionOf(p, Race.DEMON));

		private static CardDef Enchant(params IEffect[] effects) => new CardDef(new Power { Enchant = new Enchant(effects) });

		private static int Count(IEntity source) => System.Math.Max(1, source[Counter]);

		private static void SummonWithStats(Game game, Controller controller, IEntity source, string id, int amount)
		{
			if (controller.BoardZone.IsFull)
				return;
			var minion = (Minion)Entity.FromCard(controller, Cards.FromId(id));
			minion.AttackDamage = amount;
			minion.BaseHealth = amount;
			Generic.SummonBlock.Invoke(game, minion, -1, source);
		}

		internal static void OnHeroHealthGained(Hero hero, int amount)
		{
			if (hero == null || amount <= 0 || hero.Controller?.Hero != hero)
				return;

			Controller controller = hero.Controller;
			foreach (Minion banshee in controller.BoardZone
				.Where(minion => minion.Card.Id == "ETC_522" && !minion.IsSilenced && !minion.ToBeDestroyed && !minion.Untouchable)
				.ToArray())
				SummonWithStats(hero.Game, controller, banshee, "ETC_522t", amount);
		}

		private static Trigger FriendlySpellResolved(ISimpleTask task) => new Trigger(TriggerType.SPELL_CAST_RESOLVED)
		{
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = task
		};

		private static Power Battery(bool onShip) => new Power
		{
			Trigger = new Trigger(TriggerType.AFTER_ATTACK)
			{
				TriggerSource = onShip ? TriggerSource.ENCHANTMENT_TARGET : TriggerSource.SELF,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion ally in M74.Row(c).Where(m => m != t && !m.Untouchable))
						M74.Enchant(g, s, ally, "GDB_110e2");
				})
			}
		};

		private static void SummonOverfiends(Game game, Controller controller, IEntity source)
		{
			for (int i = 0; i < 2; i++)
				M63.Summon(game, controller, source, Cards.FromId("GDB_124t2"));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["ETC_422"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						int count = Count(s);
						if (t == s || !(t is Playable played) || played.PlayedCost != count)
							return;
						M74.DrawWhere(g, c, p => p.Cost == count + 1);
						s[Counter] = count + 1;
					})
				}
			});
			cards["ETC_428"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> dead = c.GraveyardZone.OfType<Minion>().Where(m => m.HasDeathrattle && !(m is Location)).ToList();
					if (dead.Count == 0 || !c.TrySpendCorpses(5))
						return;
					Minion pick = M74.RandomOf(g, dead);
					new ActivateDeathrattleTask(EntityType.TARGET).Process(g, c, s, pick, st);
					Card wrapper = Cards.FromId("ETC_428e");
					if (pick.Card.Power?.DeathrattleTask != null)
					{
						Enchantment copy = Enchantment.GetInstance(c, (IPlayable)s, s, wrapper,
							pick[GameTag.TAG_SCRIPT_DATA_NUM_1], pick[GameTag.TAG_SCRIPT_DATA_NUM_2]);
						copy.CapturedDeathrattleCard = pick.Card;
						copy.CapturedCard = pick.Card;
					}
					foreach (Enchantment e in pick.AppliedEnchantments?.Where(e => e.Power?.DeathrattleTask != null)
						?? Enumerable.Empty<Enchantment>())
					{
						Enchantment copy = Enchantment.GetInstance(c, (IPlayable)s, s, wrapper, e.ScriptTag1, e.ScriptTag2);
						copy.CapturedDeathrattleCard = ActivateCapturedDeathrattleTask.GetDeathrattleCard(e);
						copy.CapturedCard = e.CapturedCard ?? pick.Card;
					}
				})
			});
			cards["ETC_428e"] = new CardDef(new Power
			{
				DeathrattleTask = ActivateCapturedDeathrattleTask.Task
			});
			cards["ETC_520"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ARMOR)
				{
					TriggerSource = TriggerSource.HERO,
					FastExecution = true,
					SingleTask = new CustomTask((g, c, s, t, st) => s[Counter] = Count(s) + g.CurrentEventData.EventNumber)
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					new DamageTask(Count(s), EntityType.ALLMINIONS).Process(g, c, s, t, st))
			});
			cards["ETC_521"] = new CardDef(new Power
			{
				Trigger = FriendlySpellResolved(new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Weapon weapon) || c.Hero.Weapon != weapon || !(t is Spell spell))
						return;
					int cost = spell[LightOfTheNewMoonCardsGen.ManualSpellInProgress] > 0 ? spell.PlayedCost : spell.Cost;
					if (cost == 0)
						return;
					SummonWithStats(g, c, weapon, "ETC_521t", cost);
					weapon.Damage++;
				}))
			});
			cards["ETC_521t"] = new CardDef();
			cards["ETC_522"] = new CardDef();
			cards["ETC_522t"] = new CardDef();
			LocationMechanics.Targets("ETC_533", (location, target) => target.Controller == location.Controller);
			cards["ETC_533"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target && c.TrySpendCorpses(3))
						target[GameTag.REBORN] = 1;
				})
			});
			cards["ETC_832"] = new CardDef(new Power
			{
				Trigger = FriendlySpellResolved(new CustomTask((g, c, s, t, st) => s[Counter] = Count(s) + 1)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => M63.Summon(g, c, s,
					M63.RandomCard(g, card => card.Type == CardType.MINION && card.IsRace(Race.BEAST) && card.Cost == Count(s))))
			});
			cards["ETC_840"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (M74.DrawWhere(g, c, p => M74.IsMinionOf(p, Race.BEAST)) is Minion drawn)
							Generic.AddEnchantmentBlock(g, Cards.FromId("ETC_840e"), (IPlayable)s, s,
								drawn.AttackDamage, drawn.BaseHealth);
					})
				}
			});
			cards["ETC_840e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});
			cards["EX1_196"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power { PowerTask = new AddEnchantmentTask("EX1_196e", EntityType.TARGET) });
			cards["EX1_196e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(-2)),
				Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = RemoveEnchantmentTask.Task }
			});
			cards["FIR_901"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Any(p => p.Card.Type == CardType.MINION && p[GameTag.HAS_DARK_GIFT] > 0))
						for (int i = 0; i < 2; i++)
							M63.Summon(g, c, s, Cards.FromId("FIR_901t"));
				})
			});
			cards["FIR_901t"] = new CardDef();
			cards["GDB_102"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M63.Discover(card => card[GameTag.STARSHIP_PIECE] > 0 && card.Class != CardClass.NEUTRAL &&
						!Cards.IsClassCard(card, c.HeroClass), anyClass: true,
						afterPick: new CustomTask((game, controller, source, pick, stack) => Effects.ReduceCost(1).ApplyTo(pick)))
						.Process(g, c, s, t, st))
			});
			cards["GDB_110"] = new CardDef(Battery(false));
			cards["GDB_110e"] = new CardDef(Battery(true));
			cards["GDB_110e2"] = Enchant(Effects.Attack_N(1));
			cards["GDB_121"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("GDB_121e", EntityType.CONTROLLER) });
			cards["GDB_121e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = new SelfCondition(p => Demon.Eval(p) && CardEventCounters.DidNotStartInDeck(p))
				}
			});
			cards["GDB_122"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion))
						return;
					M74.Enchant(g, s, t, "GDB_122e");
					if (Demon.Eval(t))
						M74.Enchant(g, s, c, "GDB_122e2");
				})
			});
			cards["GDB_122e"] = Enchant(Effects.AttackHealth_N(3));
			cards["GDB_122e2"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = Demon,
					RemoveTrigger = (TriggerType.PLAY_CARD, Demon)
				}
			});
			cards["GDB_124"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (StarshipMechanics.Construction(c) != null)
						SummonOverfiends(g, c, s);
					else
					ObjectiveMechanics.Begin(g, c, Cards.FromId("GDB_124t"), 2);
				})
			});
			cards["GDB_124t"] = new CardDef(M81.Objective(TriggerType.TURN_START, (g, c, e) =>
			{
				if (e[Counter] == 1)
					SummonOverfiends(g, c, e.Creator);
			}));
			cards["GDB_124t2"] = new CardDef();
			cards["GDB_130"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (StarshipMechanics.Construction(c) != null)
						M74.Enchant(g, s, s, "GDB_130e");
				})
			});
			cards["GDB_130e"] = Enchant(Effects.AttackHealth_N(2));
		}
	}
}
