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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BanelingBarrageSpaceCardsGen
	{
		private static readonly AttackTask MurlocAttack = new AttackTask(EntityType.SOURCE, EntityType.TARGET);
		private static readonly Dictionary<PlayReq, int> ConsumeLocation = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_LOCATION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SC_001"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card baneling = Cards.FromId("SC_019t");
					BreakingOutMechanics.AddToHand(c, s, baneling);
					if (c.BoardZone.Any(m => m.Card.Type == CardType.MINION && StarCraftCardsGen.IsZerg(m.Card)))
						BreakingOutMechanics.AddToHand(c, s, baneling);
				})
			});

			cards["SC_011"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("SC_011e"), (IPlayable)s, c, 3))
			});
			cards["SC_011e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1), Effects.Rush)
				{
					Condition = new SelfCondition(p =>
						p is Minion minion && minion.Card.Type == CardType.MINION &&
						StarCraftCardsGen.IsZerg(minion.Card))
				},
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var enchantment = (Enchantment)s;
						if (--enchantment[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0)
							enchantment.Remove();
						else
							ObjectiveMechanics.Counted(enchantment);
					})
				}
			});

			cards["SC_013"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var shooters = new List<int>(4);
					for (int i = 0; i < 4 && !c.BoardZone.IsFull; i++)
					{
						Card murloc = GoldwingMinionsCardsGen.RandomCard(g,
							card => card.Type == CardType.MINION && card.IsRace(Race.MURLOC));
						Minion summoned = BreakingOutMechanics.Summon(g, c, s, murloc);
						if (summoned != null && summoned.Zone == c.BoardZone)
							shooters.Add(summoned.Id);
					}
					QueueNextGruntyShot(g, c, shooters);
				})
			});

			cards["SC_019t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion baneling))
						return;
					foreach (Minion enemy in BreakingOutMechanics.EnemyMinions(c).ToArray())
						BreakingOutMechanics.Hit(baneling, enemy, baneling.AttackDamage, false);
				})
			});

			cards["SC_020"] = new CardDef(ConsumeLocation, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Location location) || location.Controller != c || location.Zone != c.BoardZone)
						return;
					location.Durability--;
					new HealTask(8, EntityType.HERO).Process(g, c, s, location, st);
				})
			});

			cards["SC_021"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.BoardZone.Where(m => m.Card.Type == CardType.MINION).ToArray())
					{
						string enchantment = StarCraftCardsGen.IsZerg(minion.Card) ? "SC_021e" : "SC_021e2";
						Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, minion);
					}
				})
			});
			cards["SC_021e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
			cards["SC_021e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			cards["SC_404"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
						BreakingOutMechanics.Summon(g, c, s, Cards.FromId("SC_403t"));
					StarshipMechanics.AddLaunchDiscount(c, 2);
				})
			});
		}

		private static void QueueNextGruntyShot(Game game, Controller controller, List<int> shooters)
		{
			for (int index = 0; index < shooters.Count; index++)
			{
				if (!game.IdEntityDic.TryGetValue(shooters[index], out IPlayable entity) || !(entity is Minion shooter) ||
					shooter.Controller != controller || shooter.Zone != controller.BoardZone || shooter.ToBeDestroyed)
					continue;

				Minion[] enemies = BreakingOutMechanics.EnemyMinions(controller)
					.Where(m => m.Zone == controller.Opponent.BoardZone && !m.ToBeDestroyed)
					.ToArray();
				if (enemies.Length == 0)
					return;

				var remaining = shooters.Skip(index + 1).ToList();
				Generic.QueueChoice(controller, new Choice(controller)
				{
					ChoiceType = ChoiceType.GENERAL,
					ChoiceAction = ChoiceAction.STACK,
					Choices = enemies.Select(m => m.Id).ToList(),
					SourceId = shooter.Id,
					EntityStack = remaining,
					AfterChooseTask = new CustomTask((nextGame, nextController, source, target, stack) =>
					{
						if (source is Minion attacker && target is Minion defender &&
							attacker.Controller == nextController && attacker.Zone == nextController.BoardZone &&
							defender.Controller == nextController.Opponent && defender.Zone == nextController.Opponent.BoardZone)
							MurlocAttack.Process(nextGame, nextController, attacker, defender, stack);

						List<int> nextShooters = stack?.Playables?.OfType<Minion>()
							.Where(m => m != target && m.Controller == nextController && m.Zone == nextController.BoardZone)
							.Select(m => m.Id)
							.ToList() ?? new List<int>();
						QueueNextGruntyShot(nextGame, nextController, nextShooters);
					})
				});
				return;
			}
		}
	}
}
