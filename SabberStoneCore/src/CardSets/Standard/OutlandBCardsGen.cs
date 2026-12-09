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
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using Mechanics = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class OutlandBCardsGen
	{
		private const GameTag OriginalHeroPowerId = GameTag.TAG_SCRIPT_DATA_NUM_1;
		private const GameTag OriginalHeroPowerTurn = GameTag.TAG_SCRIPT_DATA_NUM_2;

		private static void SetTemporaryHeroPower(Game game, Controller controller, string cardId,
			int originalHeroPowerId, int originalHeroPowerTurn)
		{
			new ReplaceHeroPower(Cards.FromId(cardId)).Process(game, controller, controller.Hero, null);
			controller.Hero.HeroPower[OriginalHeroPowerId] = originalHeroPowerId;
			controller.Hero.HeroPower[OriginalHeroPowerTurn] = originalHeroPowerTurn;
		}

		private static void AdvanceMetamorphosis(Game game, Controller controller, IEntity source,
			IPlayable target, TaskStack stack)
		{
			if (!(source is HeroPower current))
				return;

			SetTemporaryHeroPower(game, controller, "BT_429p2",
				current[OriginalHeroPowerId], current[OriginalHeroPowerTurn]);
			controller.Hero.HeroPower.IsExhausted = true;
		}

		private static void RestoreMetamorphosisHeroPower(Game game, Controller controller, IEntity source,
			IPlayable target, TaskStack stack)
		{
			if (!(source is HeroPower current) || current[OriginalHeroPowerId] <= 0 ||
				!game.IdEntityDic.TryGetValue(current[OriginalHeroPowerId], out IPlayable entity) || !(entity is HeroPower original))
				return;

			if (original.Zone == controller.SetasideZone)
				controller.SetasideZone.Remove(original);
			if (game.Turn != current[OriginalHeroPowerTurn])
				original.IsExhausted = false;

			var restore = new TaskStack();
			restore.AddPlayable(original);
			new ReplaceHeroPower().Process(game, controller, controller.Hero, null, restore);
		}

		private static Trigger HeroPowerUse(string cardId, ISimpleTask task) => new Trigger(TriggerType.INSPIRE)
		{
			TriggerSource = TriggerSource.HERO_POWER,
			Condition = SelfCondition.IsCardId(cardId),
			SingleTask = task
		};

		private static CardDef Bonechewer(string enchantment) => new CardDef(new Power
		{
			Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new AddEnchantmentTask(enchantment, EntityType.SOURCE)
			}
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Flamereaper's attack effect is handled in the combat attack phase.
			cards["BT_271"] = new CardDef();

			cards["BT_306"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable[] held = controller.HandZone.ToArray();
					for (int i = 0; i < held.Length; i++)
					{
						IPlayable old = held[i];
						controller.HandZone.Remove(old);
						controller.SetasideZone.Add(old);

						Card demon = Pools.RandomCard(game,
							card => card.Type == CardType.MINION && card.IsRace(Race.DEMON));
						if (demon == null)
							continue;

						var tags = new EntityData();
						if (game.History)
						{
							tags.Add(GameTag.ZONE_POSITION, i + 1);
							tags.Add(GameTag.CREATOR, source.Id);
						}

						IPlayable replacement = Entity.FromCard(controller, demon, tags, controller.HandZone, -1, i);
						replacement.NativeTags.Add(GameTag.DISPLAYED_CREATOR, source.Id);
						Mechanics.Enchant(game, source, replacement, "BT_306e");
					}
				})
			});
			cards["BT_306e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			cards["BT_354"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int damage = Generic.SpellDamageAmount((Spell)source, controller.Hero.AttackDamage);
					if (damage > 0)
						ComplexTask.DamageRandomTargets(3, EntityType.OP_MINIONS, damage)
							.Process(game, controller, source, target, stack);
				})
			});

			cards["BT_355"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(minion => minion.Card.Type == CardType.MINION),
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
				}
			});

			cards["BT_429"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					HeroPower current = controller.Hero.HeroPower;
					bool alreadyTemporary = current.Card.Id == "BT_429p" || current.Card.Id == "BT_429p2";
					SetTemporaryHeroPower(game, controller, "BT_429p",
						alreadyTemporary ? current[OriginalHeroPowerId] : current.Id,
						alreadyTemporary ? current[OriginalHeroPowerTurn] : game.Turn);
				})
			});
			cards["BT_429p"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				PowerTask = new DamageTask(5, EntityType.TARGET),
				Trigger = HeroPowerUse("BT_429p", new CustomTask((game, controller, source, target, stack) =>
					AdvanceMetamorphosis(game, controller, source, target, stack)))
			});
			cards["BT_429p2"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				PowerTask = new DamageTask(5, EntityType.TARGET),
				Trigger = HeroPowerUse("BT_429p2", new CustomTask((game, controller, source, target, stack) =>
					RestoreMetamorphosisHeroPower(game, controller, source, target, stack)))
			});

			cards["BT_702"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_STEALTHED_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("BT_702e", EntityType.TARGET)
			});
			cards["BT_702e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), Effects.Immune) { IsOneTurnEffect = true }
			});

			cards["BT_710"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (controller.BoardZone.Any(minion => minion.HasStealth))
						new DrawTask(2).Process(game, controller, source, target, stack);
				})
			});

			cards["BT_715"] = Bonechewer("BT_715e");
			cards["BT_715e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
			cards["BT_716"] = Bonechewer("BT_716e");
			cards["BT_716e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });

			cards["BT_721"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (!(source is Minion rotSource) || rotSource.ToBeDestroyed || controller.BoardZone.IsFull)
							return;

						var summon = new EntityData
						{
							{ GameTag.ZONE, (int)Zone.PLAY },
							{ GameTag.CREATOR, rotSource.Id },
							{ GameTag.DISPLAYED_CREATOR, rotSource.Id }
						};
						var rot = (Minion)Entity.FromCard(controller, Cards.FromId("BT_721t"), summon);
						rot.AttackDamage = rotSource.AttackDamage;
						rot.Health = rotSource.Health;
						Generic.SummonBlock(game, rot, -1, rotSource);
					})
				}
			});
			cards["BT_721t"] = new CardDef();

			cards["BT_723"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET),
					new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is Minion minion && minion.Zone?.Type == Zone.PLAY && !minion.ToBeDestroyed)
							Effects.Rush.ApplyTo(minion);
					}))
			});

			cards["BT_730"] = new CardDef(new Power
			{
				Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
					playable => playable is ICharacter character && character.Damage == 0 ? 2 : 0)
			});

			cards["BT_734"] = new CardDef();

			cards["BT_752"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("BT_752e", EntityType.HERO)
			});
			cards["BT_752e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true }
			});
		}
	}
}
