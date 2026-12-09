// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Core = SabberStoneCore.CardSets.Standard.CoreMechanics;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using StarCraft = SabberStoneCore.CardSets.Standard.StarCraftCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static partial class HeroesCardsGen
	{
		private const GameTag NextCardDiscount = (GameTag)92801;
		private const GameTag ProtossDiscount = (GameTag)92802;
		private const GameTag HorsemanHeadDrawn = (GameTag)92803;
		private const GameTag ArcaneBurstDamage = (GameTag)92804;
		private const GameTag NextCardDiscountTurn = (GameTag)92806;

		private static CardDef Effect(ISimpleTask task) => new CardDef(new Power { PowerTask = task });
		private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> run) =>
			Effect(new CustomTask(run));

		private static CardDef Targeted(ISimpleTask task, Trigger trigger = null, bool friendlyMinion = false)
		{
			var requirements = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
			if (friendlyMinion)
			{
				requirements.Add(PlayReq.REQ_MINION_TARGET, 0);
				requirements.Add(PlayReq.REQ_FRIENDLY_TARGET, 0);
			}
			return new CardDef(requirements, new Power { PowerTask = task, Trigger = trigger });
		}

		private static ISimpleTask RepeatSummon(string id, int count) => new SummonTask(id, count);

		private static IPlayable DrawMatching(Controller c, Func<Card, bool> predicate)
		{
			var candidates = c.DeckZone.Where(p => predicate(p.Card)).ToArray();
			if (candidates.Length == 0) return null;
			if (candidates.Length > 1) c.Game.OnRandomHappened(true);
			return Generic.DrawBlock(c, candidates[c.Game.Random.Next(candidates.Length)]);
		}

		private static Trigger OnTurnStart(ISimpleTask task) => new Trigger(TriggerType.TURN_START)
		{
			SingleTask = task
		};

		private static void ReplacePower(Game g, Controller c, IEntity source, string id) =>
			new ReplaceHeroPower(Cards.FromId(id)).Process(g, c, source, null);

		internal static int HandCost(IPlayable card, int cost)
		{
			if (card.Zone != card.Controller.HandZone) return cost;
			Controller c = card.Controller;
			int reduction = c[NextCardDiscountTurn] == c.Game.Turn ? c[NextCardDiscount] : 0;
			if (card is Minion && StarCraft.IsProtoss(card.Card))
				reduction += c[ProtossDiscount];
			return Math.Max(0, cost - reduction);
		}

		internal static void AfterPay(Controller controller, IPlayable card)
		{
			if (card.Zone == controller.HandZone) controller[NextCardDiscount] = 0;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddReno(cards);
			AddTavish(cards);
			AddBrukan(cards);
			AddGalakronds(cards);

			var crystal = new ManaCrystalEmptyTask(1);
			cards["AV_205"] = Effect(ComplexTask.Create(
				new CustomTask((g, c, s, t, st) => c[GameTag.MAXRESOURCES] = 20), crystal, new DrawTask()));
			cards["AV_205p"] = new CardDef(new[] { "AV_205pb", "AV_205a" }, null);
			cards["AV_205a"] = Effect(crystal);
			cards["AV_205pb"] = Effect(new DrawTask());

			cards["SC_004"] = Effect(ComplexTask.Create(RepeatSummon("SC_003", 2), new DamageTask(3, EntityType.ENEMIES)));
			cards["SC_004hp"] = Effect((g, c, s, t, st) =>
			{
				int shots = 3 + c.BoardZone.Count(m => StarCraft.IsZerg(m.Card));
				for (int i = 0; i < shots && !c.Opponent.Hero.ToBeDestroyed; i++)
				{
					var enemies = c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && m.Health > 0 && !m.Untouchable)
						.Cast<ICharacter>().Append(c.Opponent.Hero).ToArray();
					if (enemies.Length > 1) g.OnRandomHappened(true);
					enemies[g.Random.Next(enemies.Length)].TakeDamage((IPlayable)s, 1);
					g.DeathProcessingAndAuraUpdate();
				}
			});

			cards["AV_206"] = Effect(ComplexTask.Create(new DamageTask(2, EntityType.ENEMIES), new WeaponTask("AV_146")));
			cards["AV_146"] = new CardDef();
			cards["AV_206p"] = Effect((g, c, s, t, st) =>
			{
				var minions = c.HandZone.OfType<Minion>().ToArray();
				if (minions.Length == 0) return;
				if (minions.Length > 1) g.OnRandomHappened(true);
				Generic.AddEnchantmentBlock(g, Cards.FromId("AV_206pe"), (IPlayable)s, minions[g.Random.Next(minions.Length)]);
			});
			cards["AV_206pe"] = EnchantmentDef(Effects.Attack_N(4), Effects.Health_N(4));

			cards["AV_200"] = Effect((g, c, s, t, st) =>
			{
				var spells = c.SchoolSpellsCast.GroupBy(spell => spell[GameTag.SPELL_SCHOOL]).ToArray();
				foreach (var school in spells)
				{
					if (c.Hero.ToBeDestroyed || c.Opponent.Hero.ToBeDestroyed) break;
					var candidates = school.ToArray();
					if (candidates.Length > 1) g.OnRandomHappened(true);
					ReplayCardsGen.ReplayCard(g, c, s, candidates[g.Random.Next(candidates.Length)]);
					ReplayCardsGen.ResolveReplayChoices(g, c);
				}
			});
			cards["AV_200p2"] = Targeted(new CustomTask((g, c, s, t, st) =>
			{
				if (t is ICharacter target) target.TakeDamage((IPlayable)s, 2 + s[ArcaneBurstDamage]);
			}), new Trigger(TriggerType.HONORABLE_KILL)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new CustomTask((g, c, s, t, st) => s[ArcaneBurstDamage] += 2)
			});

			cards["AV_204"] = Effect((g, c, s, t, st) =>
			{
				for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
				{
					var demon = (Minion)Entity.FromCard(c, Cards.FromId("AV_204t2"));
					demon.AttackDamage += c.NumHeroAttacksThisGame;
					Generic.SummonBlock(g, demon, -1, s);
				}
			});
			cards["AV_204t2"] = new CardDef();
			cards["AV_204e"] = OneTurnEnchantment(Effects.Attack_N(2));
			cards["AV_204p"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("AV_204e", EntityType.HERO),
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventSource is Minion m &&
						m.Controller == p.Controller),
					SingleTask = new CustomTask((g, c, s, t, st) => ((HeroPower)s).IsExhausted = false)
				}
			});

			cards["AV_203"] = Effect((g, c, s, t, st) =>
			{
				foreach (Minion minion in c.BoardZone.Concat(c.Opponent.BoardZone).ToArray())
					Generic.ReturnToHandBlock(minion.Controller, minion);
				Core.Summon(c, "AV_203t", s);
				Core.Summon(c, "AV_203t", s);
			});
			cards["AV_203t"] = new CardDef();
			cards["AV_203p"] = Effect((g, c, s, t, st) =>
			{
				if (c[NextCardDiscountTurn] != g.Turn) c[NextCardDiscount] = 0;
				c[NextCardDiscountTurn] = g.Turn;
				c[NextCardDiscount] += 2;
			});

			cards["AV_207"] = Effect((g, c, s, t, st) =>
			{
				foreach (int id in c.DeadDeathrattleMinions.ToArray())
				{
					if (c.Hero.ToBeDestroyed || c.Opponent.Hero.ToBeDestroyed) break;
					if (g.IdEntityDic.TryGetValue(id, out IPlayable minion))
					{
						new ActivateDeathrattleTask(EntityType.SOURCE).Process(g, c, minion, null);
						g.ProcessTasks();
						g.DeathProcessingAndAuraUpdate();
					}
				}
			});
			cards["AV_207p"] = Targeted(new HealTask(5, EntityType.TARGET), OnTurnStart(
				new CustomTask((g, c, s, t, st) => ReplacePower(g, c, s, "AV_207p2"))));
			cards["AV_207p2"] = Targeted(new DamageTask(5, EntityType.TARGET), OnTurnStart(
				new CustomTask((g, c, s, t, st) => ReplacePower(g, c, s, "AV_207p"))));

			cards["TOY_829"] = Effect((g, c, s, t, st) =>
			{
				var best = c.Opponent.BoardZone.GroupBy(m => m.AttackDamage).OrderByDescending(gr => gr.Key).FirstOrDefault()?.ToArray();
				if (best?.Length > 0)
				{
					if (best.Length > 1) g.OnRandomHappened(true);
					best[g.Random.Next(best.Length)].ToBeDestroyed = true;
				}
				new AddCardTo("TOY_829t", EntityType.DECK).Process(g, c, s, t);
				if (c[HorsemanHeadDrawn] > 0) RestoreHorseman(g, c, s);
			});
			var restoreHead = new CustomTask((g, c, s, t, st) =>
			{
				c[HorsemanHeadDrawn] = 1;
				if (c.Hero.HeroPower.Card.Id == "TOY_829hp3")
					RestoreHorseman(g, c, s);
			});
			cards["TOY_829t"] = new CardDef(new Power
			{
				PowerTask = restoreHead,
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.CastSpell(c, g, (Spell)s, null, 0);
					Generic.Draw(c);
				})
			});
			cards["TOY_829hp3"] = Targeted(new DamageTask(3, EntityType.TARGET));
			cards["TOY_829hp"] = Targeted(ComplexTask.Create(new DamageTask(3, EntityType.TARGET),
				Pools.Discover(card => card.Type == CardType.MINION && card.IsRace(Race.UNDEAD))));
			cards["TOY_829t2"] = new CardDef();

			cards["SC_754"] = Effect(ComplexTask.Create(RepeatSummon("SC_751t", 2),
				new CustomTask((g, c, s, t, st) => c[ProtossDiscount] += 2)));
			cards["SC_754e"] = OneTurnEnchantment(Effects.Attack_N(1));
			cards["SC_754p"] = Targeted(new CustomTask((g, c, s, t, st) =>
			{
				foreach (ICharacter character in new ICharacter[] { c.Hero, (ICharacter)t })
				{
					Generic.AddEnchantmentBlock(g, Cards.FromId("SC_754e"), (IPlayable)s, character);
					character[GameTag.DIVINE_SHIELD] = 1;
				}
			}), friendlyMinion: true);

			var addRift = new AddCardTo("AV_316t4", EntityType.DECK);
			cards["AV_316"] = Effect(ComplexTask.Create(new DamageTask(3, EntityType.ALLMINIONS),
				new AddCardTo("AV_316t4", EntityType.DECK, 3), new DrawTask(3)));
			cards["AV_316hp"] = Effect(ComplexTask.Create(addRift, new DrawTask()));

			cards["SC_400"] = Effect((g, c, s, t, st) => StarshipMechanics.Relaunch(c));
			cards["SC_400p"] = Effect((g, c, s, t, st) =>
			{
				Core.Summon(c, "SC_403t", s);
				foreach (Minion minion in c.BoardZone.Where(m => m.Card[StarCraft.Terran] > 0).ToArray())
					Generic.AddEnchantmentBlock(g, Cards.FromId("SC_400e"), (IPlayable)s, minion);
			});
			cards["SC_400e"] = EnchantmentDef(Effects.Attack_N(2));

			cards["WON_092h"] = Effect((g, c, s, t, st) =>
			{
				foreach (GameTag keyword in new[] { GameTag.CHARGE, GameTag.DIVINE_SHIELD, GameTag.TAUNT, GameTag.WINDFURY })
					DrawMatching(c, card => card.Type == CardType.MINION && card[keyword] > 0);
			});
			cards["WON_092p"] = Effect((g, c, s, t, st) =>
			{
				c.Hero[GameTag.DIVINE_SHIELD] = 1;
				Generic.AddEnchantmentBlock(g, Cards.FromId("WON_092he"), (IPlayable)s, c.Hero);
			});
			cards["WON_092he"] = OneTurnEnchantment(Effects.Attack_N(2), Effects.Windfury);

			cards["AV_202"] = Effect(new WeaponTask("AV_202t2"));
			cards["AV_202p"] = Targeted(new DamageTask(2, EntityType.TARGET), new Trigger(TriggerType.HONORABLE_KILL)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new ArmorTask(4)
			});
			cards["AV_202t2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventSource == p.Controller.Hero &&
						p.Game.CurrentEventData?.EventTarget is Minion),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is Minion defender)
							defender.Controller.Hero.TakeDamage((IPlayable)s, defender.AttackDamage);
					})
				}
			});
		}

		private static CardDef EnchantmentDef(params IEffect[] effects) =>
			new CardDef(new Power { Enchant = new Enchant(effects) });

		private static CardDef OneTurnEnchantment(params IEffect[] effects) =>
			new CardDef(new Power { Enchant = new Enchant(effects) { IsOneTurnEffect = true } });

		private static void RestoreHorseman(Game game, Controller controller, IEntity source)
		{
			Hero hero = controller.Hero;
			if (hero.Card.Id == "TOY_829")
				Generic.ChangeEntityBlock(controller, hero, Cards.FromId("TOY_829t2"), false);
			bool exhausted = hero.HeroPower.IsExhausted;
			ReplacePower(game, controller, source, "TOY_829hp");
			hero.HeroPower.IsExhausted = exhausted;
		}
	}
}
