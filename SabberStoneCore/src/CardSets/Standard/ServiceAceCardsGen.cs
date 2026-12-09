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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ServiceAceCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 },
			{ PlayReq.REQ_TARGET_FOR_COMBO, 0 }
		};

		private const GameTag EarthenSummoned = (GameTag)112052;

		private static bool Live(Minion minion) =>
			minion != null && !minion.IsDead && !minion.ToBeDestroyed && !minion.Untouchable;

		private static int CountSchools(Controller controller)
		{
			int mask = controller[LightOfTheNewMoonCardsGen.SpellSchoolsCast];
			int count = 0;
			while (mask != 0)
			{
				mask &= mask - 1;
				count++;
			}
			return count;
		}

		private static void CopyHand(Controller controller, IEntity source)
		{
			foreach (IPlayable card in controller.HandZone.ToArray())
				Generic.Copy(in controller, in source, in card, Zone.HAND);
		}

		private static void CopyOtherMinions(Game game, Controller controller, IEntity source)
		{
			foreach (Minion minion in M74.Row(controller).Where(m => m != source && Live(m)).ToArray())
			{
				if (controller.BoardZone.IsFull)
					break;
				IPlayable playable = minion;
				Generic.Copy(in controller, in source, in playable, Zone.PLAY);
			}
		}

		private static void SummonRandomMinion(Game game, Controller controller, IEntity source, int cost)
		{
			Card card = M63.RandomCard(game, p => p.Type == CardType.MINION && p.Cost == cost);
			M63.Summon(game, controller, source, card);
		}

		private static void AddRandomUncastSchoolSpell(Game game, Controller controller, IEntity source)
		{
			int mask = controller[LightOfTheNewMoonCardsGen.SpellSchoolsCast];
			Card card = M63.RandomCard(game, p =>
				p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] >= 1 && p[GameTag.SPELL_SCHOOL] <= 7 &&
				(mask & (1 << p[GameTag.SPELL_SCHOOL])) == 0);
			M63.AddToHand(controller, source, card);
		}

		private static void AddHandCopyWithEnchantment(Game game, Controller controller, IEntity source, Card card)
		{
			if (card == null || controller.HandZone.IsFull)
				return;
			IPlayable entity = Entity.FromCard(controller, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(controller, entity);
			BreakingOutMechanics.ReduceCost(game, source, entity, 2);
		}

		private static void AddRandomNagaAndSpell(Game game, Controller controller, IEntity source)
		{
			Card naga = M63.RandomCard(game, p => p.Type == CardType.MINION && p.IsRace(Race.NAGA));
			Card spell = M63.RandomCard(game, p => p.Type == CardType.SPELL);
			AddHandCopyWithEnchantment(game, controller, source, naga);
			AddHandCopyWithEnchantment(game, controller, source, spell);
		}

		private static void DrawExtreme(Controller controller, bool highest)
		{
			IPlayable card = highest
				? controller.DeckZone.OrderByDescending(p => p.Cost).FirstOrDefault()
				: controller.DeckZone.OrderBy(p => p.Cost).FirstOrDefault();
			if (card != null)
				Generic.Draw(controller, card);
		}

		private static void DealRandomly(Game game, Controller controller, IEntity source, Minion doomed)
		{
			if (doomed == null || doomed.Zone != controller.Opponent.BoardZone)
				return;
			int damage = doomed.AttackDamage;
			doomed.ToBeDestroyed = true;
			game.DeathProcessingAndAuraUpdate();

			List<ICharacter> enemies = M74.Row(controller.Opponent).Where(Live).Cast<ICharacter>().ToList();
			if (!controller.Opponent.Hero.IsImmune && !controller.Opponent.Hero.IsDead)
				enemies.Add(controller.Opponent.Hero);
			for (int i = 0; i < damage && enemies.Count > 0; i++)
			{
				ICharacter target = M74.RandomOf(game, enemies);
				Generic.DamageCharFunc.Invoke((IPlayable)source, target, 1, false);
				if (target is Minion minion && !Live(minion) || target is Hero hero && hero.IsDead)
					enemies.Remove(target);
			}
		}

		internal static void EquipRandomWeapon(Game game, Controller controller, IEntity source)
		{
			IPlayable weapon = M74.RandomOf(game, controller.DeckZone.Where(p => p.Card.Type == CardType.WEAPON).ToList());
			if (weapon == null)
				return;
			controller.DeckZone.Remove(weapon);
			new WeaponTask().Process(game, controller, source, null,
				new TaskStack { Playables = new List<IPlayable> { weapon } });
		}

		private static void ReplaceWithWarlockCards(Game game, Controller controller, IEntity source)
		{
			IPlayable[] handAndDeck = controller.HandZone.Cast<IPlayable>()
				.Concat(controller.DeckZone.Cast<IPlayable>()).ToArray();
			foreach (IPlayable card in handAndDeck)
			{
				if (Cards.IsClassCard(card.Card, CardClass.WARLOCK))
					continue;
				Card replacement = M63.RandomCard(game, p => Cards.IsClassCard(p, CardClass.WARLOCK));
				if (replacement == null)
					continue;
				IPlayable changed = Generic.ChangeEntityBlock(controller, card, replacement, true);
				Effects.ReduceCost(1).ApplyTo(changed);
			}
			new ReplaceHeroPower(Cards.FromId("CS2_056")).Process(game, controller, controller.Hero, null);
		}

		internal static void OnAttackGained(Character character, int amount)
		{
			if (!(character is Minion serviceAce) || serviceAce.Card.Id != "VAC_920" || amount <= 0 ||
				serviceAce.Zone != serviceAce.Controller.BoardZone || serviceAce.IsSilenced ||
				serviceAce.IsDead || serviceAce.Untouchable)
				return;
			int maxCost = serviceAce.Controller.HandZone.Count == 0
				? -1
				: serviceAce.Controller.HandZone.Max(p => p.Cost);
			IPlayable highest = M74.RandomOf(serviceAce.Game,
				serviceAce.Controller.HandZone.Where(p => p.Cost == maxCost).ToList());
			if (highest != null)
				M74.Enchant(serviceAce.Game, serviceAce, highest, "VAC_920e");
		}

		/// <summary>Records a real Earthen summon and applies its historical +2/+2 bonus.</summary>
		internal static void OnEarthenSummoned(Minion summoned)
		{
			if (summoned == null || summoned.Card.Id != "TTN_900t" ||
				summoned.Zone != summoned.Controller.BoardZone)
				return;

			Controller controller = summoned.Controller;
			int otherEarthen = controller[EarthenSummoned];
			if (otherEarthen > 0 && !summoned.IsSilenced)
				M74.Enchant(summoned.Game, summoned, summoned, "TTN_900e2", otherEarthen * 2);
			controller[EarthenSummoned] = otherEarthen + 1;
		}

		private static void AttackDifferentEnemies(Game game, Controller controller, Minion attacker)
		{
			if (attacker == null || attacker.Zone != controller.BoardZone || !Live(attacker))
				return;

			List<ICharacter> targets = M74.Row(controller.Opponent).Where(Live).Cast<ICharacter>().ToList();
			if (!attacker.CantAttackHeroes && !controller.Opponent.Hero.IsImmune && !controller.Opponent.Hero.IsDead)
				targets.Add(controller.Opponent.Hero);

			for (int i = 0; i < 3 && targets.Count > 0 && Live(attacker); i++)
			{
				ICharacter target = M74.RandomOf(game, targets);
				targets.Remove(target);
				Generic.AttackBlock.Invoke(controller, attacker, target, true, false);
				controller.NumOptionsPlayedThisTurn--;
			}
		}

		private static void CastRandomSpellAt(Game game, Controller controller, IEntity source, ICharacter preferredTarget)
		{
			Card[] pool = M63.FormatPool(game)
				.Where(card => card.Type == CardType.SPELL && !card.IsQuest)
				.ToArray();
			if (pool.Length == 0)
				return;

			game.OnRandomHappened(true);
			Spell spell = (Spell)Entity.FromCard(controller, pool[game.Random.Next(pool.Length)]);
			ICharacter target = preferredTarget != null && spell.ValidPlayTargets.Contains(preferredTarget)
				? preferredTarget
				: spell.GetRandomValidTarget();
			if (target == null && spell.Card.RequiresTarget)
			{
				controller.GraveyardZone.Add(spell);
				return;
			}

			Choice previousChoice = controller.Choice;
			controller.Choice = null;
			game.TaskQueue.StartEvent();
			Generic.CastSpell.Invoke(controller, game, spell, target, game.Random.Next(1, 3));
			game.DeathProcessingAndAuraUpdate();
			game.TaskQueue.EndEvent();
			while (controller.Choice != null)
			{
				game.TaskQueue.StartEvent();
				Generic.ChoicePick.Invoke(controller, game, controller.Choice.Choices.Choose(game.Random));
				game.ProcessTasks();
				game.TaskQueue.EndEvent();
				game.DeathProcessingAndAuraUpdate();
			}
			controller.Choice = previousChoice;
		}

		private static void PutOnBottom(Controller controller, IEntity source, string cardId)
		{
			if (!controller.DeckZone.IsFull)
				Entity.FromCard(controller, Cards.FromId(cardId), null, controller.DeckZone, -1, 0, source);
		}

		private const GameTag JormungarMarker = (GameTag)112050;

		internal static bool HasJormungar(Minion minion) =>
			minion != null && minion[JormungarMarker] > 0 &&
			minion.AppliedEnchantments?.Any(enchantment => enchantment.Card.Id == "TTN_079e") == true;

		internal static void OnJormungarCombatDamage(Minion attacker, ICharacter defender,
			int attackDamage, int defenderHealthBefore, int defenderRealDamage)
		{
			if (!HasJormungar(attacker) || defender is Hero || defenderRealDamage <= 0)
				return;
			int excess = Math.Max(0, defenderRealDamage - defenderHealthBefore);
			if (excess > 0)
				Generic.DamageCharFunc.Invoke(attacker, attacker.Controller.Opponent.Hero, excess, false);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			LocationMechanics.TargetRules["TTN_090"] = (location, target) => true;
			cards["TSC_646"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!M74.Row(c).Any(m => m.Card.IsRace(Race.MECHANICAL)))
						return;
					M63.Summon(g, c, s, Cards.FromId("TSC_646t"));
					M63.Summon(g, c, s, Cards.FromId("TSC_646t"));
				})
			});
			cards["TSC_646t"] = new CardDef();

			cards["TSC_648"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < CountSchools(c); i++)
						M63.Summon(g, c, s, Cards.FromId("TSC_648t"));
				})
			});
			cards["TSC_648t"] = new CardDef();

			cards["TSC_659"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => AttackDifferentEnemies(g, c, s as Minion))
			});

			cards["TSC_829"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[MinotaurenMechanics.SpellManaSpent])
			});

			cards["TSC_913"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => PutOnBottom(c, s, "TSC_913t"))
			});
			cards["TSC_913t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new DamageTask(2, EntityType.OP_MINIONS)
				}
			});

			cards["TSC_933"] = new CardDef(EnemyMinionTarget, new Power
			{
				ComboTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion) || minion.Controller != c.Opponent || minion.Zone != c.Opponent.BoardZone || c.Opponent.DeckZone.IsFull)
						return;
					c.Opponent.BoardZone.Remove(minion);
					c.Opponent.DeckZone.Add(minion, 0);
				})
			});

			cards["TTN_079"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("TTN_079e", EntityType.TARGET),
					new AddEnchantmentTask("TTN_079e1", EntityType.TARGET))
			});
			cards["TTN_079e"] = new CardDef(new Power
			{
				Enchant = new Enchant(JormungarMarker, EffectOperator.ADD, 1)
			});
			cards["TTN_079e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2))
			});

			cards["TTN_090"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 4; i++)
						CastRandomSpellAt(g, c, s, t as ICharacter);
				})
			});

			cards["TTN_455"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable plague = c.Opponent.DeckZone.FirstOrDefault(p =>
						p.Card.Id == "TTN_450t" || p.Card.Id == "TTN_450t2" || p.Card.Id == "TTN_450t3");
					if (plague == null)
						return;
					c.Opponent.DeckZone.Remove(plague);
					foreach (Minion minion in M74.Row(c.Opponent).Where(Live).ToArray())
						Generic.DamageCharFunc.Invoke(s as IPlayable, minion, 3, false);
				})
			});

			cards["TTN_470"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5; i++)
						M63.Summon(g, c, s, Cards.FromId("TTN_470t"));
				})
			});
			cards["TTN_470t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in M74.Row(c).Where(m => m.Card.Id == "TTN_470t" && m != s).ToArray())
						M74.Enchant(g, s, minion, "TTN_470e");
				})
			});
			cards["TTN_470e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			});

			cards["TTN_485"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.HandZone.OfType<Minion>().ToArray())
					{
						int playableCost = minion.Cost;
						Card replacement = M74.RandomOf(g, M63.FormatPool(g)
							.Where(p => p.Type == CardType.MINION && p.Cost == minion.Card.Cost + 3)
							.ToList());
						if (replacement == null)
							continue;
						IPlayable changed = Generic.ChangeEntityBlock(c, minion, replacement, true);
						M74.Enchant(g, s, changed, "TTN_485e1", playableCost);
					}
				})
			});
			cards["TTN_485e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true }
			});

			cards["TTN_466"] = new CardDef();

			cards["TTN_727"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.CurrentEventData?.EventTarget is ICharacter target))
							return;
						for (int i = 0; i < 2; i++)
						{
							if (c.BoardZone.IsFull)
								break;
							M63.Summon(g, c, s, Cards.FromId("TTN_727t"));
							Minion whelp = M74.Row(c).LastOrDefault(m => m.Card.Id == "TTN_727t");
							if (whelp != null && Live(whelp) && target.Zone != null && !target.IsDead)
								Generic.AttackBlock.Invoke(c, whelp, target, true, false);
						}
					})
				}
			});
			cards["TTN_727t"] = new CardDef();

			cards["TTN_733"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion && g.CurrentEventData?.EventTarget is Minion target && target.IsDead)
							new HealFullTask(EntityType.SOURCE).Process(g, c, s, t, st);
					})
				}
			});

			cards["TTN_835"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int amount = c.OverloadLocked + c.OverloadOwed;
					c.OverloadLocked = 0;
					c.OverloadOwed = 0;
					if (amount > 0)
						new DrawTask(amount).Process(g, c, s, t, st);
				})
			});

			cards["TTN_843"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M63.Summon(g, c, s, Cards.FromId("TTN_843t1")))
				}
			});
			cards["TTN_843t1"] = new CardDef();

			cards["TTN_900"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					M63.Summon(g, c, s, Cards.FromId("TTN_900t"));
				})
			});
			cards["TTN_900t"] = new CardDef();
			cards["TTN_900e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			});
			cards["TTN_900e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});

			cards["TTN_907"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					EitherTurn = false,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion serpent && serpent.NumAttacksThisTurn == 0)
							new DrawTask(2).Process(g, c, s, t, st);
					})
				}
			});

			cards["TTN_940"] = new CardDef(new[] { "TTN_940a", "TTN_940b" }, null);
			cards["TTN_940a"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CopyOtherMinions(g, c, s))
			});
			cards["TTN_940b"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CopyHand(c, s))
			});

			cards["VAC_301"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i <= CountSchools(c); i++)
						SummonRandomMinion(g, c, s, 5);
				})
			});

			cards["VAC_308"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					AddRandomUncastSchoolSpell(g, c, s);
					AddRandomUncastSchoolSpell(g, c, s);
				})
			});

			cards["VAC_329"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => AddRandomNagaAndSpell(g, c, s))
			});

			cards["VAC_416"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DealRandomly(g, c, s, t as Minion))
			});

			cards["VAC_423"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.DeckZone.IsEmpty)
						M74.Enchant(g, s, c.DeckZone.TopCard, "VAC_423e4");
				})
			});
			cards["VAC_423e4"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(0))
			});

			cards["VAC_441"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						g.OnRandomHappened(true);
						if (g.Random.Next(2) == 0)
							Generic.Draw(c);
					})
				}
			});

			cards["VAC_446"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					EitherTurn = false,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion minion in M74.Row(c).Where(m => m != s && m.NumAttacksThisTurn == 0).ToArray())
							M74.Enchant(g, s, minion, "VAC_446e");
					})
				}
			});
			cards["VAC_446e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2))
			});

			cards["VAC_521"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Any(p => p != s && p.Card.Type == CardType.SPELL && p.Cost >= 5))
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				})
			});

			cards["VAC_525"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("VAC_525t1", EntityType.HAND),
				DeathrattleTask = new AddCardTo("VAC_525t1", EntityType.HAND)
			});

			cards["VAC_917"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DrawExtreme(c, false)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => DrawExtreme(c, true))
			});
			cards["VAC_917e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2))
			});
			cards["VAC_917t"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("VAC_917e", EntityType.TARGET)
			});

			cards["VAC_920"] = new CardDef();
			cards["VAC_920e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			});

			cards["VAC_924"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M74.Row(c).Any(m => m != s && m.Card.IsRace(Race.PIRATE)))
						EquipRandomWeapon(g, c, s);
				})
			});

			cards["VAC_941"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ReplaceWithWarlockCards(g, c, s))
			});
			cards["VAC_941e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			});
		}
	}
}
