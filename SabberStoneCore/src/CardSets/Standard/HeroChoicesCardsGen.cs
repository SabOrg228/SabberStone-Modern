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

namespace SabberStoneCore.CardSets.Standard
{
	internal static partial class HeroesCardsGen
	{
		private static readonly string[] Bullets = { "WW_0700p1", "WW_0700p2", "WW_0700p3", "WW_0700p4",
			"WW_0700p5", "WW_0700p6", "WW_0700p7" };
		private static readonly string[] ImprovedSecrets = { "AV_113t1", "AV_113t2", "AV_113t3", "AV_113t7", "AV_113t8", "AV_113t9" };
		private static readonly string[] Invocations = { "AV_258t", "AV_258t2", "AV_258t3", "AV_258t4" };
		private static readonly string[] ElementPowers = { "AV_258pt", "AV_258p2", "AV_258pt3", "AV_258pt4" };
		private const GameTag ImprovedIceTrap = (GameTag)92805;

		private static void RotatePower(Game g, Controller c, IEntity source, string[] ids)
		{
			var available = ids.Where(id => id != source.Card.Id).ToArray();
			g.OnRandomHappened(true);
			ReplacePower(g, c, source, available[g.Random.Next(available.Length)]);
		}

		private static void AddReno(IDictionary<string, CardDef> cards)
		{
			cards["WW_0700"] = Effect((g, c, s, t, st) =>
			{
				if (c.StartedWithoutDuplicates)
				{
					foreach (Minion minion in c.Opponent.BoardZone.GetAllIncludingDormant()
						.Where(m => m.Card.Type == CardType.MINION).ToArray())
						c.Opponent.SetasideZone.Add(c.Opponent.BoardZone.Remove(minion));
				}
				RotatePower(g, c, s, Bullets);
			});
			var rotate = OnTurnStart(new CustomTask((g, c, s, t, st) => RotatePower(g, c, s, Bullets)));
			cards["WW_0700p"] = new CardDef(new Power { Trigger = rotate });
			var shot = new DamageTask(2, EntityType.TARGET);
			var extras = new ISimpleTask[]
			{
				new CustomTask((g, c, s, t, st) => c.UsedMana = Math.Max(0, c.UsedMana - 2)),
				new ArmorTask(4),
				new DamageTask(1, EntityType.OP_MINIONS),
				new CustomTask((g, c, s, t, st) =>
				{
					var friendly = c.BoardZone.ToArray();
					if (friendly.Length == 0) return;
					if (friendly.Length > 1) g.OnRandomHappened(true);
					Generic.AddEnchantmentBlock(g, Cards.FromId("WW_0700p4e1"), (IPlayable)s, friendly[g.Random.Next(friendly.Length)]);
				}),
				new DiscoverTask(CardType.SPELL),
				new CustomTask((g, c, s, t, st) => Pools.Summon(g, c, s, Pools.RandomCard(g, card =>
					card.Type == CardType.MINION && card.Cost == 3))),
				new DrawTask()
			};
			for (int i = 0; i < Bullets.Length; i++)
				cards[Bullets[i]] = Targeted(ComplexTask.Create(shot, extras[i]), rotate);
			cards["WW_0700p4e1"] = EnchantmentDef(Effects.Attack_N(2), Effects.Health_N(2));
		}

		private static void AddTavish(IDictionary<string, CardDef> cards)
		{
			cards["AV_113"] = Effect((g, c, s, t, st) => DiscoverImprovedSecret(g, c, s, true));
			var companion = new CustomTask((g, c, s, t, st) =>
				LeylineCompanionCardsGen.SummonCompanion(g, c, s));
			cards["AV_113p"] = Effect(companion);
			cards["AV_113t1"] = Secret(TriggerType.ATTACK, new DamageTask(3, EntityType.ENEMIES, true),
				SelfCondition.IsProposedDefender(CardType.HERO));
			cards["AV_113t2"] = Secret(TriggerType.ATTACK,
				ComplexTask.Create(new ReturnHandTask(EntityType.TARGET), new AddEnchantmentTask("AV_113t2e", EntityType.TARGET)),
				new SelfCondition(p => p.Game.CurrentEventData?.EventSource is Minion m && !m.ToBeDestroyed),
				TriggerSource.OP_MINIONS);
			cards["AV_113t2e"] = EnchantmentDef(Effects.AddCost(4));
			cards["AV_113t3"] = Secret(TriggerType.ATTACK, RepeatSummon("AV_113t3t2", 3),
				SelfCondition.IsProposedDefender(CardType.MINION));
			cards["AV_113t3t2"] = new CardDef();
			cards["AV_113t7"] = Secret(TriggerType.ATTACK, new CustomTask((g, c, s, t, st) =>
			{
				if (!(g.CurrentEventData?.EventTarget is Minion defender) || defender.Controller != c) return;
				for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
				{
					var copy = (Minion)Entity.FromCard(c, defender.Card);
					Generic.AddEnchantmentBlock(g, Cards.FromId("BT_203e"), (IPlayable)s, copy);
					Generic.SummonBlock(g, copy, -1, s);
				}
			}), SelfCondition.IsProposedDefender(CardType.MINION));
			cards["AV_113t8"] = Secret(TriggerType.TURN_START, ComplexTask.Create(companion, companion),
				new SelfCondition(p => p.Controller.BoardZone.Count(m => m.Card.Type == CardType.MINION) >= 2),
				TriggerSource.FRIENDLY);
			cards["AV_113t9"] = Secret(TriggerType.CAST_SPELL, new CustomTask((g, c, s, t, st) =>
			{
				if (t is Spell spell && !spell.IsCountered)
				{
					spell.IsCountered = true;
					spell[ImprovedIceTrap] = s.Id;
				}
			}), new SelfCondition(p => p.Game.CurrentEventData?.EventSource is Spell spell && !spell.IsCountered),
				TriggerSource.ENEMY);
			cards["AV_113t9e"] = EnchantmentDef(Effects.AddCost(2));
		}

		internal static bool ReturnTrappedSpell(Game game, Controller c, Spell spell)
		{
			int secretId = spell[ImprovedIceTrap];
			if (secretId == 0) return false;
			spell[ImprovedIceTrap] = 0;
			spell.IsCountered = false;
			if (Generic.AddHandPhase.Invoke(c, spell))
				Generic.AddEnchantmentBlock(game, Cards.FromId("AV_113t9e"), game.IdEntityDic[secretId], spell);
			return true;
		}

		private static CardDef Secret(TriggerType type, ISimpleTask task, SelfCondition condition = null,
			TriggerSource source = TriggerSource.ALL) => new CardDef(new Power
		{
			Trigger = new Trigger(type)
			{
				TriggerSource = source,
				Condition = condition,
				SingleTask = ComplexTask.Secret(task)
			}
		});

		private static void DiscoverImprovedSecret(Game g, Controller c, IEntity source, bool first)
		{
			var options = ImprovedSecrets.Where(id => !c.SecretZone.Any(p => p.Card.Id == id))
				.Select(Cards.FromId).ToArray();
			if (options.Length == 0) return;
			if (options.Length > 3) g.OnRandomHappened(true);
			Generic.CreateChoiceCards(c, source, null, ChoiceType.GENERAL, ChoiceAction.CAST,
				options.OrderBy(_ => g.Random.Next()).Take(3).ToArray(),
				first ? new CustomTask((game, controller, original, chosen, stack) =>
					DiscoverImprovedSecret(game, controller, original, false)) : null);
		}

		private static void AddBrukan(IDictionary<string, CardDef> cards)
		{
			cards["AV_258"] = Effect((g, c, s, t, st) => ChooseInvocation(c, s, null));
			var powers = new ISimpleTask[]
			{
				RepeatSummon("AV_258t6", 2), new HealTask(6, EntityType.FRIENDS),
				new DamageTask(6, EntityType.OP_HERO), new DamageTask(2, EntityType.OP_MINIONS)
			};
			var rotate = OnTurnStart(new CustomTask((g, c, s, t, st) => RotatePower(g, c, s, ElementPowers)));
			for (int i = 0; i < Invocations.Length; i++)
			{
				cards[Invocations[i]] = Effect(powers[i]);
				cards[ElementPowers[i]] = new CardDef(new Power { PowerTask = powers[i], Trigger = rotate });
			}
			cards["AV_258t6"] = new CardDef();
			foreach (string id in new[] { "AV_258p", "AV_258pt7" })
				cards[id] = new CardDef(new Power { Trigger = rotate });
		}

		private static void ChooseInvocation(Controller c, IEntity source, string exclude)
		{
			Generic.CreateChoiceCards(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				Invocations.Where(id => id != exclude).Select(Cards.FromId).ToArray(),
				new CustomTask((g, controller, original, chosen, stack) =>
				{
					// The chosen Invocation resolves inside the Battlecry without a spell cast.
					chosen.Power.PowerTask.Process(g, controller, chosen, null);
					controller.GraveyardZone.Add(controller.SetasideZone.Remove(chosen));
					g.DeathProcessingAndAuraUpdate();
					if (controller.Hero.ToBeDestroyed || controller.Opponent.Hero.ToBeDestroyed) return;
					if (exclude == null)
						ChooseInvocation(controller, original, chosen.Card.Id);
					else if (controller.Hero.HeroPower.Card.Id == "AV_258pt7" ||
						controller.Hero.HeroPower.Card.Id == "AV_258p")
						RotatePower(g, controller, controller.Hero.HeroPower, ElementPowers);
				}));
		}

		private static void AddGalakronds(IDictionary<string, CardDef> cards)
		{
			for (int tier = 0; tier < 3; tier++)
			{
				int count = 1 << tier;
				string suffix = tier == 0 ? "" : "t" + (tier + 1);
				string storm = "DRG_620t" + (tier + 4);
				ISimpleTask WithClaw(ISimpleTask task) => tier == 2
					? ComplexTask.Create(task, new WeaponTask("DRG_238ht")) : task;
				cards["DRG_620" + suffix] = Effect(WithClaw(RepeatSummon(storm, 2)));
				cards[storm] = new CardDef();
				cards["DRG_600" + suffix] = Effect(WithClaw(new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < count && !c.BoardZone.IsFull; i++)
						Pools.Summon(g, c, s, Pools.RandomCard(g, card => card.Type == CardType.MINION && card.IsRace(Race.DEMON)));
				})));
				cards["DRG_610" + suffix] = Effect(WithClaw(new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < count && !c.Hero.ToBeDestroyed; i++)
						if (Generic.Draw(c) is IPlayable drawn && drawn.Zone == c.HandZone)
							Generic.AddEnchantmentBlock(g, Cards.FromId("DRG_610e"), (IPlayable)s, drawn);
				})));
				cards["DRG_650" + suffix] = Effect(WithClaw(new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < count && !c.Hero.ToBeDestroyed; i++)
						if (DrawMatching(c, card => card.Type == CardType.MINION) is Minion minion && minion.Zone == c.HandZone)
							Generic.AddEnchantmentBlock(g, Cards.FromId("DRG_650e"), (IPlayable)s, minion);
				})));
			}
			cards["DRG_610e"] = EnchantmentDef(Effects.SetCost(0));
			cards["DRG_650e"] = EnchantmentDef(Effects.Attack_N(4), Effects.Health_N(4));
			cards["DRG_238p"] = Effect(new AddEnchantmentTask("DRG_238t10e", EntityType.HERO));
			cards["DRG_238p2"] = Effect((g, c, s, t, st) => InvokeMechanics.UsePower(c, CardClass.ROGUE, (IPlayable)s));
			cards["DRG_238p3"] = Effect(RepeatSummon("DRG_238t12t2", 2));
			cards["DRG_238p4"] = Effect(new SummonTask("DRG_238t14t3"));
		}
	}
}
