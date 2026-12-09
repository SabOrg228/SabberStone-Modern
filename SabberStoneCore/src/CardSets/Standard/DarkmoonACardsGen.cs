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
	internal static class DarkmoonACardsGen
	{
		private const GameTag PendingSilasRotations = (GameTag)91050;

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyBeastTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 },
			{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
		};

		private static readonly Dictionary<PlayReq, int> ElementalTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["DINO_419"] = new CardDef(FriendlyBeastTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion beast && beast.Controller == c && beast.Card.IsRace(Race.BEAST) && !beast.IsDead)
					{
						M74.Enchant(g, s, beast, "DINO_419e");
					}
				})
			});
			cards["DINO_419e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2), Effects.Rush)
			});

			cards["DMF_056"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (drawn?.Zone is HandZone)
							M74.Enchant(g, s, drawn, "DMF_056e");
					}
				})
			});
			cards["DMF_056e"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)
				{
					RemoveWhenPlayed = true
				}
			});

			cards["DMF_057"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new AddEnchantmentTask("DMF_057o", EntityType.CONTROLLER))
			});
			cards["DMF_057e"] = new CardDef();
			cards["DMF_057o"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, null)
				},
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((g, c, s, t, st) => (s as IPlayable)?.OngoingEffect?.Remove())
				}
			});

			cards["DMF_062"] = new CardDef(ElementalTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn > 0 && t is ICharacter character)
						Generic.DamageCharFunc.Invoke((IPlayable)s, character, 3, false);
				})
			});

			cards["DMF_065"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddCardTo("DMF_065t", EntityType.HAND, 2),
					new AddCardTo("DMF_065t", EntityType.OP_HAND, 2))
			});
			cards["DMF_065t"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("DMF_065e", EntityType.TARGET)
			});
			cards["DMF_065e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1))
			});

			cards["DMF_074"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s[PendingSilasRotations]++ > 0)
						return;
					Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						new[] { Cards.FromId("DMF_074a"), Cards.FromId("DMF_074b") },
						new CustomTask((g2, c2, s2, choice, st2) =>
							choice.Power.PowerTask.Process(g2, c2, s2, choice, st2)));
				})
			});
			cards["DMF_074a"] = new CardDef(new Power { PowerTask = SilasRotation(true) });
			cards["DMF_074b"] = new CardDef(new Power { PowerTask = SilasRotation(false) });

			cards["DMF_084"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> dead = c.DeathrattleMinionsDied.ToList();
					for (int i = 0; i < 3 && dead.Count > 0 && !c.BoardZone.IsFull; i++)
					{
						Card pick = M74.RandomOf(g, dead);
						dead.Remove(pick);
						M63.Summon(g, c, s, pick);
					}
				})
			});

			cards["DMF_086"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int summons = c.SecretZone.SecretCount + 1;
					for (int i = 0; i < summons && !c.BoardZone.IsFull; i++)
						M63.Summon(g, c, s, Cards.FromId("DMF_086e"));
				})
			});
			cards["DMF_086e"] = new CardDef();

			cards["DMF_087"] = new CardDef();

			cards["DMF_089"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion minion = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.MINION)
						.Cast<Minion>().ToArray());
					if (minion == null || c.BoardZone.IsFull)
						return;
					Generic.RemoveFromZone(c, minion);
					Generic.SummonBlock.Invoke(g, minion, -1, s);
					if (minion.Zone == c.BoardZone && !minion.IsDead)
						Generic.AttackBlock.Invoke(c, minion, c.Opponent.Hero, true, false);
					minion.Destroy();
				})
			});

			cards["DMF_115"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ManaCrystalEmptyTask(-1),
					new ManaCrystalEmptyTask(-1, true))
			});

			cards["DMF_121"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int spells = c.HandZone.Count(playable => playable.Card.Type == CardType.SPELL);
					for (int i = 0; i < spells; i++)
						M74.Enchant(g, s, s, "DMF_121e2");
				})
			});
			cards["DMF_121e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1))
			});

			cards["DMF_125"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] hand = c.HandZone.ToArray();
					if (hand.Length > 0 && !c.DeckZone.IsFull)
					{
						int minimumCost = hand.Min(playable => playable.Cost);
						IPlayable lowest = M74.RandomOf(g, hand.Where(playable => playable.Cost == minimumCost).ToList());
						lowest.Zone.Remove(lowest);
						Generic.ShuffleIntoDeck.Invoke(c, s, lowest);
					}
					Generic.Draw(c);
				})
			});

			cards["DMF_189"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] minions = c.HandZone.Where(p => p.Card.Type == CardType.MINION).Cast<Minion>().ToArray();
					Minion pick = M74.RandomOf(g, minions);
					if (pick != null)
						M74.Enchant(g, s, pick, "DMF_189e");
				})
			});
			cards["DMF_189e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
			});

			cards["DMF_191"] = new CardDef(new Power
			{
				DeathrattleTask = new SilenceTask(EntityType.ALLMINIONS)
			});

			cards["DMF_202"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int minions = c.HandZone.Count(playable => playable.Card.Type == CardType.MINION);
					for (int i = 0; i < minions && !c.BoardZone.IsFull; i++)
						M63.Summon(g, c, s, Cards.FromId("DMF_523t"));
				})
			});
			cards["DMF_523t"] = new CardDef();

			cards["DMF_219"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("DMF_219e", EntityType.HERO)
			});
			cards["DMF_219e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4), new Effect(GameTag.IMMUNE, EffectOperator.SET, 1))
				{
					IsOneTurnEffect = true
				}
			});

			cards["DMF_221"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DamageTargetAndNeighbors(g, s as IPlayable, t as Minion))
			});

			cards["DMF_226"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(playable => 1, EffectOperator.SET,
					new SelfCondition(playable => playable.Controller.Hero.AttackDamage >= 6))
			});

			cards["DMF_229"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn?.Zone is HandZone)
						HandAndPlayMechanics.Mark(g, drawn, HandAndPlayMechanics.PlayedKind.Stiltstepper, s);
				})
			});
			cards["DMF_229e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true }
			});
			cards["DMF_229e2"] = new CardDef();
		}

		internal static void OnTramplingRhinoCombatDamage(Minion attacker, ICharacter defender,
			int defenderHealthBefore, int defenderRealDamage)
		{
			if (attacker == null || attacker.IsSilenced || attacker.Card.Id != "DMF_087" ||
				defender is Hero || defender == null || defenderRealDamage <= 0 ||
				!(defender.ToBeDestroyed || defender.Health <= 0))
				return;

			int excessDamage = Math.Max(0, defenderRealDamage - defenderHealthBefore);
			if (excessDamage > 0)
				Generic.DamageCharFunc.Invoke(attacker, attacker.Controller.Opponent.Hero, excessDamage, false);
		}

		private static void DamageTargetAndNeighbors(Game game, IPlayable source, Minion target)
		{
			if (source == null || target == null || target.Zone != target.Controller.BoardZone)
				return;

			Minion[] row = target.Controller.BoardZone.GetAllIncludingDormant();
			int index = Array.IndexOf(row, target);
			if (index < 0)
				return;

			int totalDamage = 0;
			for (int i = Math.Max(0, index - 1); i <= Math.Min(row.Length - 1, index + 1); i++)
			{
				if (row[i] is Location || row[i][GameTag.DORMANT] > 0 || row[i].Untouchable)
					continue;
				totalDamage += Generic.DamageChar(source, row[i], 1, true, true);
			}
			if (totalDamage > 0 && source.HasLifeSteal)
				Generic.ApplyLifesteal(source, totalDamage);
		}

		private static ISimpleTask SilasRotation(bool rotateLeft) =>
			new CustomTask((g, c, s, t, st) =>
			{
				int rotations = s[PendingSilasRotations];
				s[PendingSilasRotations] = 0;
				RotateMinions(g, c, rotateLeft);
				for (int i = 1; i < rotations; i++)
				{
					g.OnRandomHappened(true);
					RotateMinions(g, c, g.Random.Next(2) == 0);
				}
			});

		private static void RotateMinions(Game game, Controller controller, bool rotateLeft)
		{
			Minion[] friendly = MovableMinions(controller);
			Minion[] enemy = MovableMinions(controller.Opponent);
			if (friendly.Length == 0 && enemy.Length == 0 ||
				friendly.Length == 0 && controller.BoardZone.IsFull ||
				enemy.Length == 0 && controller.Opponent.BoardZone.IsFull)
				return;

			Minion friendlyEdge = friendly.Length == 0 ? null : rotateLeft ? friendly[0] : friendly[friendly.Length - 1];
			Minion enemyEdge = enemy.Length == 0 ? null : rotateLeft ? enemy[enemy.Length - 1] : enemy[0];

			RotateRow(controller.BoardZone, friendly, rotateLeft);
			RotateRow(controller.Opponent.BoardZone, enemy, !rotateLeft);

			int friendlyEdgePosition = friendlyEdge?.ZonePosition ?? (rotateLeft ? controller.BoardZone.Count : 0);
			int enemyEdgePosition = enemyEdge?.ZonePosition ?? (rotateLeft ? 0 : controller.Opponent.BoardZone.Count);
			if (friendlyEdge != null)
				friendlyEdge.Zone.Remove(friendlyEdge);
			if (enemyEdge != null)
				enemyEdge.Zone.Remove(enemyEdge);
			game.AuraUpdate();

			TransferMinion(friendlyEdge, controller.Opponent, enemyEdgePosition);
			TransferMinion(enemyEdge, controller, friendlyEdgePosition);
		}

		private static Minion[] MovableMinions(Controller controller) => controller.BoardZone.GetAllIncludingDormant()
			.Where(minion => !(minion is Location) && minion[GameTag.DORMANT] == 0).ToArray();

		private static void RotateRow(BoardZone board, Minion[] minions, bool left)
		{
			if (minions.Length < 2)
				return;
			if (left)
			{
				for (int i = 1; i < minions.Length; i++)
					board.Swap(minions[0], minions[i]);
			}
			else
			{
				for (int i = minions.Length - 2; i >= 0; i--)
					board.Swap(minions[minions.Length - 1], minions[i]);
			}
		}

		private static void TransferMinion(Minion minion, Controller to, int position)
		{
			if (minion == null || minion.Controller == to || to.BoardZone.IsFull)
				return;

			minion.Controller = to;
			minion[GameTag.CONTROLLER] = to.PlayerId;
			to.BoardZone.Add(minion, position);
			if (minion.HasCharge)
				minion.IsExhausted = false;
			else if (minion.IsRush)
			{
				minion.IsExhausted = false;
				minion.AttackableByRush = true;
			}
		}
	}
}
