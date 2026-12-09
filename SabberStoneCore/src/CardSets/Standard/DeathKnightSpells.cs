// Hearthstone game data © Blizzard Entertainment. All rights reserved.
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
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Behaviour for the owned Death Knight spell and weapon roots in.
	/// Pool-dependent roots stay out of this file deliberately; the generated card
	/// loader marks those four cards as unavailable to the main card set.
	/// </summary>
	public static partial class DeathKnightCardsGen
	{
		static partial void AddSpells(IDictionary<string, CardDef> cards)
		{
			// CORE_CATA_007 Consumption. The two targets are chosen without replacement.
			cards.Add("CORE_CATA_007", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var candidates = controller.Opponent.BoardZone.GetAll().ToList();
					int count = Math.Min(2, candidates.Count);
					int dead = 0;
					for (int i = 0; i < count; i++)
					{
						int index = game.Random.Next(candidates.Count);
						game.OnRandomHappened(true);
						Minion minion = candidates[index];
						candidates.RemoveAt(index);
						Generic.DamageCharFunc.Invoke(source as IPlayable, minion, 3, true);
						if (minion.ToBeDestroyed || minion.Health <= 0)
							dead++;
					}
					game.DeathProcessingAndAuraUpdate();
					for (int i = 0; i < dead; i++)
						Generic.Draw(controller);
				})
			}));

			// CORE_EDR_002 Poison Breath.
			cards.Add("CORE_EDR_002", new CardDef(new Dictionary<PlayReq, int>
			{
				{PlayReq.REQ_TARGET_TO_PLAY, 0},
				{PlayReq.REQ_FRIENDLY_TARGET, 0},
				{PlayReq.REQ_MINION_TARGET, 0},
				{PlayReq.REQ_TARGET_WITH_RACE, (int) Race.UNDEAD}
			}, new Power
			{
				PowerTask = ComplexTask.Poisonous(EntityType.TARGET)
			}));

			// RLK_024 Death Strike. The text says "a minion", so both players'
			// minions are legal targets.
			cards.Add("RLK_024", new CardDef(AnyMinionTarget(), new Power
			{
				PowerTask = new DamageTask(6, EntityType.TARGET, true)
			}));

			// RLK_048 Anti-Magic Shell. Elusive blocks spells and hero powers while
			// leaving opponent battlecries and other non-spell targeting legal.
			cards.Add("RLK_048", new CardDef(new Power
			{
				PowerTask = BuffMinions(1, 1, elusive: true)
			}));

			// RLK_060 Army of the Dead.
			cards.Add("RLK_060", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int amount = Math.Min(5, controller.BoardZone.FreeSpace);
					amount = Math.Min(amount, controller.Corpses);
					if (amount <= 0)
						return;
					controller.TrySpendCorpses(amount);
					for (int i = 0; i < amount; i++)
						Summon(game, controller, source, "RLK_008t");
				})
			}));

			// RLK_707 Grave Strength.
			cards.Add("RLK_707", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int attack = controller.TrySpendCorpses(5) ? 3 : 1;
					foreach (Minion minion in controller.BoardZone.GetAll())
						minion.AttackDamage += attack;
				})
			}));

			// RLK_709 Remorseless Winter.
			cards.Add("RLK_709", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.ENEMIES, true),
					new DrawTask())
			}));

			// RLK_015 Howling Blast.
			cards.Add("RLK_015", new CardDef(new Dictionary<PlayReq, int>
			{
				{PlayReq.REQ_TARGET_TO_PLAY, 0},
				{PlayReq.REQ_ENEMY_TARGET, 0}
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					ComplexTask.Freeze(EntityType.TARGET),
					new DamageTask(1, EntityType.ENEMIES_NOTARGET, true))
			}));

			// RLK_018 Plague Strike. The text says "a minion", so both players'
			// minions are legal targets.
			cards.Add("RLK_018", new CardDef(AnyMinionTarget(), new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (target is not Minion minion)
						return;
					Generic.DamageCharFunc.Invoke(source as IPlayable, minion, 3, true);
					bool died = minion.ToBeDestroyed || minion.Health <= 0;
					game.DeathProcessingAndAuraUpdate();
					if (died && controller.BoardZone.FreeSpace > 0)
						Summon(game, controller, source, PlagueStrikeZombieCard);
				})
			}));

			// RLK_038 Icy Touch. This target contract is intentionally explicit because
			// the source metadata omits the public enemy-target requirement.
			cards.Add("RLK_038", new CardDef(new Dictionary<PlayReq, int>
			{
				{PlayReq.REQ_TARGET_TO_PLAY, 0},
				{PlayReq.REQ_ENEMY_TARGET, 0}
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					ComplexTask.Freeze(EntityType.TARGET))
			}));

			// RLK_042 Horn of Winter. Refreshing a crystal is represented by
			// reducing RESOURCES_USED, bounded by the amount already spent.
			cards.Add("RLK_042", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					controller.UsedMana = Math.Max(0, controller.UsedMana - 2);
				})
			}));

			// RLK_056 Unholy Frenzy.
			cards.Add("RLK_056", new CardDef(MinionTarget(false), new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (target is not Minion defender)
						return;
					var attackers = controller.BoardZone.GetAll().ToArray();
					var resurrect = new List<Card>();
					foreach (Minion attacker in attackers)
					{
						if (attacker.ToBeDestroyed || defender.ToBeDestroyed || attacker.Zone?.Type != Zone.PLAY)
							continue;
						Generic.AttackBlock(controller, attacker, defender, true, false);
						if (attacker.ToBeDestroyed || attacker.Zone?.Type != Zone.PLAY)
							resurrect.Add(attacker.Card);
					}
					game.DeathProcessingAndAuraUpdate();
					foreach (Card card in resurrect)
						if (controller.BoardZone.FreeSpace > 0)
							Summon(game, controller, source, card);
				})
			}));

			// RLK_057 Dark Transformation.
			cards.Add("RLK_057", new CardDef(new Dictionary<PlayReq, int>
			{
				{PlayReq.REQ_TARGET_TO_PLAY, 0},
				{PlayReq.REQ_FRIENDLY_TARGET, 0},
				{PlayReq.REQ_MINION_TARGET, 0},
				{PlayReq.REQ_TARGET_WITH_RACE, (int) Race.UNDEAD}
			}, new Power
			{
				PowerTask = new TransformTask("RLK_057t", EntityType.TARGET)
			}));

			// RLK_063 Frostwyrm's Fury.
			cards.Add("RLK_063", new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(5, EntityType.OP_HERO, true),
					ComplexTask.Freeze(EntityType.OP_MINIONS),
					new SummonTask("RLK_063t"))
			}));

			// RLK_087 Asphyxiate.
			cards.Add("RLK_087", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Minion[] enemies = controller.Opponent.BoardZone.GetAll();
					if (enemies.Length == 0)
						return;
					int maxAttack = enemies.Max(m => m.AttackDamage);
					Minion[] highestAttack = enemies.Where(m => m.AttackDamage == maxAttack).ToArray();
					Minion highest = highestAttack[0];
					if (highestAttack.Length > 1)
					{
						highest = highestAttack[game.Random.Next(highestAttack.Length)];
						game.OnRandomHappened(true);
					}
					highest?.Destroy();
				})
			}));

			// RLK_118 Tomb Guardians.
			cards.Add("RLK_118", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					bool reborn = controller.TrySpendCorpses(4);
					int amount = Math.Min(2, controller.BoardZone.FreeSpace);
					for (int i = 0; i < amount; i++)
					{
						Minion minion = Summon(game, controller, source, "RLK_118t3");
						if (reborn && minion != null)
							minion[GameTag.REBORN] = 1;
					}
				})
			}));

			// RLK_035 Corpse Explosion. Death processing occurs after every tick so
			// the next iteration sees only surviving minions.
			cards.Add("RLK_035", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					for (int wave = 0; wave < 30 && controller.Corpses > 0; wave++)
					{
						controller.TrySpendCorpses(1);
						Minion[] minions = controller.BoardZone.GetAll()
							.Concat(controller.Opponent.BoardZone.GetAll())
							.ToArray();
						foreach (Minion minion in minions)
							Generic.DamageCharFunc.Invoke(source as IPlayable, minion, 1, true);
						game.DeathProcessingAndAuraUpdate();
						if (!controller.BoardZone.GetAll().Any() && !controller.Opponent.BoardZone.GetAll().Any())
							break;
					}
				})
			}));

			// RLK_051 Vampiric Blood.
			cards.Add("RLK_051", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					controller.Hero.BaseHealth += 5;
					if (controller.TrySpendCorpses(3))
					{
						controller.Hero.BaseHealth += 5;
						Generic.Draw(controller);
					}
				})
			}));

			// RLK_512 Glacial Advance. The spell itself owns this one-shot hand aura;
			// CAST_SPELL removes it after the next spell, while the trigger bounds it
			// to the current turn if that spell is never cast.
			cards.Add("RLK_512", new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, null)
				},
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						(source as IPlayable)?.OngoingEffect?.Remove();
					})
				},
				PowerTask = new DamageTask(4, EntityType.OP_HERO, true)
			}));

			// RLK_712 Blood Tap.
			cards.Add("RLK_712", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int amount = controller.TrySpendCorpses(2) ? 2 : 1;
					foreach (IPlayable playable in controller.HandZone.GetAll())
						if (playable is Minion minion)
						{
							minion.AttackDamage += amount;
							minion.BaseHealth += amount;
						}
				})
			}));

			// RLK_730 Blood Boil. The enchantments keep the original spell as their
			// creator so the delayed damage uses the caster's Lifesteal source.
			cards.Add("RLK_730", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (source is not Spell spell)
						return;
					foreach (Minion minion in controller.Opponent.BoardZone.GetAll())
						AttachBloodBoilInfection(spell, minion);
				})
			}));

			// RLK_012 Soulbreaker.
			cards.Add("RLK_012", new CardDef(new Power
			{
				Trigger = HeroAfterAttack((game, controller, source, target, stack) =>
				{
					if (game.CurrentEventData?.EventTarget is Minion minion && minion.ToBeDestroyed)
						controller.GainCorpses(2);
				})
			}));

			// RLK_067 Corrupted Ashbringer has Lifesteal in metadata and no extra
			// behaviour. The durability lives in GameTag.DURABILITY, not HEALTH.
			cards.Add("RLK_067", new CardDef());

			// RLK_086 Frostmourne. This intentionally follows the existing ICC
			// captured-card path so modern and legacy Frostmourne deathrattles agree.
			cards.Add("RLK_086", new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					Condition = SelfCondition.IsDefenderDead,
					SingleTask = ComplexTask.Create(
						new ConditionTask(EntityType.EVENT_TARGET, SelfCondition.IsMinion),
						new FlagTask(true, ComplexTask.Create(
							new GetGameTagTask(GameTag.ENTITY_ID, EntityType.EVENT_TARGET),
							new AddEnchantmentTask("ICC_314t1e", EntityType.SOURCE, false, true))))
				}
			}));

			// RLK_516 Bone Breaker.
			cards.Add("RLK_516", new CardDef(new Power
			{
				Trigger = HeroAfterAttack((game, controller, source, target, stack) =>
				{
					if (game.CurrentEventData?.EventTarget is Minion)
						Generic.DamageCharFunc.Invoke(source as IPlayable, controller.Opponent.Hero, 2, false);
				})
			}));

			// RLK_740 Might of Menethil.
			cards.Add("RLK_740", new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					List<Minion> candidates = controller.Opponent.BoardZone.GetAll().ToList();
					int amount = controller.SpendUpToCorpses(3);
					for (int i = 0; i < amount && candidates.Count != 0; i++)
					{
						int index = game.Random.Next(candidates.Count);
						game.OnRandomHappened(true);
						candidates[index].IsFrozen = true;
						candidates.RemoveAt(index);
					}
				})
			}));
		}

		private static Dictionary<PlayReq, int> MinionTarget(bool friendly)
		{
			return new Dictionary<PlayReq, int>
			{
				{PlayReq.REQ_TARGET_TO_PLAY, 0},
				{PlayReq.REQ_MINION_TARGET, 0},
				{friendly ? PlayReq.REQ_FRIENDLY_TARGET : PlayReq.REQ_ENEMY_TARGET, 0}
			};
		}

		private static Dictionary<PlayReq, int> AnyMinionTarget()
		{
			return new Dictionary<PlayReq, int>
			{
				{PlayReq.REQ_TARGET_TO_PLAY, 0},
				{PlayReq.REQ_MINION_TARGET, 0}
			};
		}

		private static ISimpleTask BuffMinions(int attack, int health, bool elusive = false)
		{
			return new CustomTask((game, controller, source, target, stack) =>
			{
				foreach (Minion minion in controller.BoardZone.GetAll())
				{
					minion.AttackDamage += attack;
					minion.BaseHealth += health;
					if (elusive)
						minion.CantBeTargetedBySpells = true;
				}
			});
		}

		private static Trigger HeroAfterAttack(Action<Game, Controller, IEntity, IPlayable, TaskStack> action)
		{
			return new Trigger(TriggerType.AFTER_ATTACK)
			{
				TriggerSource = TriggerSource.HERO,
				SingleTask = new CustomTask(action)
			};
		}

		private static Minion Summon(Game game, Controller controller, IEntity source, string cardId)
		{
			return Summon(game, controller, source, Cards.FromId(cardId));
		}

		private static Minion Summon(Game game, Controller controller, IEntity source, Card card)
		{
			if (card == null || controller.BoardZone.IsFull)
				return null;
			Minion minion = Entity.FromCard(controller, card,
				new EntityData
				{
					{GameTag.ZONE, (int) Zone.PLAY},
					{GameTag.DISPLAYED_CREATOR, source.Id}
				}) as Minion;
			if (minion == null)
				return null;
			Generic.SummonBlock.Invoke(game, minion, -1, source);
			return minion;
		}

		private static readonly Card BloodBoilInfectionCard = CreateBloodBoilInfectionCard();
		private static readonly Card PlagueStrikeZombieCard = CreatePlagueStrikeZombieCard();

		private static Card CreatePlagueStrikeZombieCard()
		{
			// The pinned metadata set does not contain the non-collectible RLK_018
			// token. Keep the token local and explicit so Plague Strike still creates
			// the required 2/2 Rush Zombie and the normal corpse path applies.
			return new Card(
				"RLK_018t", 0,
				new[]
				{
					new Tag(GameTag.CARDNAME, CardTextCatalog.Get("TRL_131t", "CARDNAME", "XML255")),
					new Tag(GameTag.CARDTYPE, (int) CardType.MINION),
					new Tag(GameTag.CLASS, (int) CardClass.DEATHKNIGHT),
					new Tag(GameTag.CARD_SET, (int) CardSet.PATH_OF_ARTHAS),
					new Tag(GameTag.COST, 2),
					new Tag(GameTag.ATK, 2),
					new Tag(GameTag.HEALTH, 2),
					new Tag(GameTag.CARDRACE, (int) Race.UNDEAD),
					new Tag(GameTag.RUSH, 1)
				},
				new Dictionary<PlayReq, int>(),
				Array.Empty<string>(),
				Array.Empty<Tag>());
		}

		private static Card CreateBloodBoilInfectionCard()
		{
			var card = new Card(
				"RLK_730e", 0,
				new[]
				{
					new Tag(GameTag.CARDNAME, "Blood Boil Infection"),
					new Tag(GameTag.CARDTYPE, (int) CardType.ENCHANTMENT)
				},
				new Dictionary<PlayReq, int>(),
				Array.Empty<string>(),
				Array.Empty<Tag>());
			card.Power = new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (source is not Enchantment infection || infection.Target is not Minion minion ||
							minion.Zone?.Type != Zone.PLAY || minion.ToBeDestroyed || infection.Creator is not IPlayable creator)
							return;
						Generic.DamageCharFunc.Invoke(creator, minion, 2, false);
					})
				}
			};
			return card;
		}

		private static void AttachBloodBoilInfection(Spell creator, Minion target)
		{
			Enchantment infection = Enchantment.GetInstance(
				creator.Controller,
				creator,
				target,
				BloodBoilInfectionCard);
			BloodBoilInfectionCard.Power.Trigger.Activate(infection);
		}
	}
}
