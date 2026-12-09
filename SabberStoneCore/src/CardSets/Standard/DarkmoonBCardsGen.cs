// SPDX-License-Identifier: AGPL-3.0-or-later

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
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class DarkmoonBCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Il'gynoth's Lifesteal conversion is handled by the shared combat and damage hook.
			cards["DMF_230"] = new CardDef();

			cards["DMF_235"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Minion recruit in controller.BoardZone
						.Where(minion => minion.Card.Name == "Silver Hand Recruit").ToArray())
					{
						M74.Enchant(game, source, recruit, "DMF_235e");
						recruit.HasDivineShield = true;
					}
				})
			});

			cards["DMF_237"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(entity => entity is Minion minion && minion.Health == 1),
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is Minion minion)
							M74.Enchant(game, source, minion, "DMF_237e");
					})
				}
			});

			cards["DMF_516"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					List<IPlayable> offers = M68.DiscoverOptions(game, controller);
					if (offers.Count == 0)
						return;

					Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						offers.Select(playable => playable.Card).ToArray(), new CustomTask((g, c, discoverSource, picked, st) =>
						{
							c[(GameTag)90023] = g.Turn;
							QuestCardsGen.OnDiscover(g, c);
							if (!(picked is IPlayable option))
								return;

							string cardId = option.Card.Id;
							IPlayable[] copies = c.DeckZone.Where(card => card.Card.Id == cardId).ToArray();
							bool notifiedPickedCard = false;
							foreach (IPlayable copy in copies)
							{
								if (copy.Zone != c.DeckZone)
									continue;

								IPlayable drawn = Generic.Draw(c, copy);
								if (drawn == null)
									break;
								if (!notifiedPickedCard && drawn.Zone is SabberStoneCore.Model.Zones.HandZone)
								{
									MovementOfEnvyCardsGen.OnDiscovered(g, c, drawn);
									notifiedPickedCard = true;
								}
							}
						}));

					Choice choice = EmeraldDreamMechanics.LastChoice(controller);
					for (int i = 0; i < offers.Count; i++)
						game.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = offers[i].Id;
				})
			});

			cards["DMF_520"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(entity => entity is Minion minion && minion.IsRush),
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is Minion minion)
							M74.Enchant(game, source, minion, "DMF_520e");
					})
				}
			});

			cards["DMF_524"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						Minion mech = M74.RandomOf(game, controller.HandZone.OfType<Minion>()
							.Where(minion => minion.Card.IsRace(Race.MECHANICAL)).ToList());
						Minion dragon = M74.RandomOf(game, controller.HandZone.OfType<Minion>()
							.Where(minion => minion.Card.IsRace(Race.DRAGON)).ToList());
						Minion pirate = M74.RandomOf(game, controller.HandZone.OfType<Minion>()
							.Where(minion => minion.Card.IsRace(Race.PIRATE)).ToList());
						foreach (Minion minion in new[] { mech, dragon, pirate }.Where(minion => minion != null))
							M74.Enchant(game, source, minion, "DMF_524e");
					})
				}
			});

			cards["DMF_525"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Race race in new[] { Race.MECHANICAL, Race.DRAGON, Race.PIRATE })
					{
						IPlayable pick = M74.RandomOf(game, controller.DeckZone.Where(playable =>
							playable.Card.Type == CardType.MINION && playable.Card.IsRace(race)).ToList());
						if (pick != null)
							Generic.Draw(controller, pick);
					}
				})
			});

			cards["DMF_529"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(entity => entity is Minion minion && minion.IsRush),
					SingleTask = new DamageTask(2, EntityType.OP_HERO)
				}
			});

			cards["DMF_531"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Minion[] minions = controller.HandZone.Where(p => p.Card.Type == CardType.MINION).Cast<Minion>().ToArray();
					if (minions.Length == 0)
						return;
					Minion chosen = M74.RandomOf(game, minions);
					M74.Enchant(game, source, chosen, "DMF_531e");
				})
			});

			cards["DMF_534"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Minion minion in controller.DeckZone.Where(p => p.Card.Type == CardType.MINION).Cast<Minion>().ToArray())
					{
						int cost = minion.Cost;
						int attack = minion.AttackDamage;
						M74.Enchant(game, source, minion, "DMF_534e", cost);
						M74.Enchant(game, source, minion, "DMF_534e2", attack);
					}
				})
			});

			cards["DMF_702"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, spellDmg: true),
					new AddEnchantmentTask("DMF_702e", EntityType.HERO))
			});
			cards["DMF_702e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true }
			});
			cards["DMF_235e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });
			cards["DMF_237e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });
			cards["DMF_520e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
			cards["DMF_524e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });
			cards["DMF_531e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });
			cards["DMF_534e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0)) { UseScriptTag = true } });
			cards["DMF_534e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } });

			cards["DMF_704"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DrawFromDeck(1,
					new SelfCondition(playable => playable.Card.Type == CardType.WEAPON))
			});

			cards["DMF_706"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var summon = new SummonTask("DMF_706t");
					summon.Process(game, controller, source, target, stack);
					if (controller.Hero.NumAttacksThisTurn > 0)
						summon.Process(game, controller, source, target, stack);
				})
			});
			cards["DMF_706t"] = new CardDef();

			cards["DMF_707"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(entity => entity is Minion minion && minion.Card.IsRace(Race.MURLOC)),
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						Pools.AddToHand(controller, source as IEntity,
							Pools.RandomCard(game, card => card.Type == CardType.MINION && card.Rarity == Rarity.LEGENDARY)))
				}
			});

			cards["DMF_733"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddCardTo("DMF_058", EntityType.HAND),
					new AddCardTo("DMF_057", EntityType.HAND))
			});
		}
	}
}
