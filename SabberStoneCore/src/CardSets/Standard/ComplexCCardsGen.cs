// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ComplexCCardsGen
	{
		private const int FireSchool = 2;
		private const int FelSchool = 7;
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SCH_245"] = new CardDef(new Power
			{
				PowerTask = new DiscoverTask(DiscoverType.SPELL)
			});

			cards["SW_047"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
				{
					TriggerSource = TriggerSource.MINIONS,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable pick = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
						if (pick == null)
							return;
						M74.Enchant(g, s, pick, "SW_047e");
					})
				}
			});
			cards["SW_047e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(5))
			});

			cards["TID_704"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = ComplexTask.DrawFromDeck(1, TheUnseenAtlasDrawCardsGen.IsSpellSchool(FelSchool))
				}
			});

			cards["TID_931"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						M63.AddToHand(c, s, M63.RandomCard(g, card =>
							card.Type == CardType.SPELL && card.Cost >= 5 &&
							!Cards.IsClassOrNeutral(card, c.HeroClass)));
				})
			});

			cards["TSC_057"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.IsFull)
						return;
					IPlayable sunken = Entity.FromCard(c, Cards.FromId("TSC_057t"),
						new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
					c.DeckZone.Add(sunken, 0);
				})
			});

			cards["TSC_057t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 5)
				}
			});

			cards["TSC_650"] = new CardDef(new[] { "TSC_650a", "TSC_650d" }, new Power());

			cards["WC_042"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion played && played != s && played.Card.IsRace(Race.ELEMENTAL))
							M74.Enchant(g, s, s, "WC_042e");
					})
				}
			});

			cards["WON_033"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.BoardZone.Any(minion => minion != s && minion.Card.IsRace(Race.MECHANICAL)))
						return;
					M63.AddToHand(c, s, M63.RandomCard(g, card =>
						card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == FireSchool));
				})
			});

			cards["WW_419"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					FastExecution = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						g.OnRandomHappened(true);
						if (g.Random.Next(2) != 0)
							return;
						M74.Enchant(g, s, c.Hero, "WW_419e");
						if (s is ICharacter attacker)
						{
							attacker.NumAttacksThisTurn++;
							attacker.IsExhausted = attacker.NumAttacksThisTurn >= TitanMechanics.AttackAllowance(attacker);
							attacker.IsAttacking = false;
						}
					})
				}
			});
			cards["WW_419e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true }
			});

			cards["WW_420"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						g.OnRandomHappened(true);
						if (g.Random.Next(2) == 0)
							Effects.Lifesteal.ApplyTo(s);
						else if (s is Minion minion)
							minion.HasDivineShield = true;
					})
				}
			});

			cards["YOD_008"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HERO, new Effect(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 2))
			});
		}
	}
}
