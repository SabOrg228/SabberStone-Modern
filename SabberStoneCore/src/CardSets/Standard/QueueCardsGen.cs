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
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using Mechanics = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Ranks = SabberStoneCore.CardSets.Standard.VolumeCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class QueueCardsGen
	{
		private const int Frost = 3, Nature = 4, Holy = 5;
		private const GameTag UldirRuneMask = (GameTag)91181;
		private const int AllRunes = 7;

		private static Trigger AfterSpell(int school, ISimpleTask task) => new Trigger(TriggerType.AFTER_CAST)
		{
			TriggerSource = TriggerSource.FRIENDLY,
			Condition = new SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == school),
			SingleTask = task
		};

		private static Trigger AtTurnStart(ISimpleTask task) => new Trigger(TriggerType.TURN_START)
		{
			SingleTask = task
		};

		private static CardDef Buff(params IEffect[] effects) =>
			new CardDef(new Power { Enchant = new Enchant(effects) });

		internal static bool UldirUnlocked(Location location) => location[UldirRuneMask] == AllRunes;

		internal static void RecordRunePlay(Controller controller, IPlayable source, Card playedCard)
		{
			int runes = 0;
			if (playedCard[GameTag.COST_BLOOD] > 0) runes |= 1;
			if (playedCard[GameTag.COST_FROST] > 0) runes |= 2;
			if (playedCard[GameTag.COST_UNHOLY] > 0) runes |= 4;
			if (runes == 0)
				return;

			// Each copy tracks plays after it entered the board. A second Quarantine can unlock the first.
			foreach (Minion minion in controller.BoardZone)
				if (minion != source && minion.Card.Id == "BE_780")
					minion[UldirRuneMask] |= runes;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["BAR_549"] = new CardDef(new Dictionary<PlayReq, int>
			{
				[PlayReq.REQ_TARGET_TO_PLAY] = 0,
				[PlayReq.REQ_MINION_TARGET] = 0
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("BAR_549e", EntityType.TARGET),
					new ConditionTask(EntityType.TARGET, new SelfCondition(p => p is Minion m && m.HasTaunt)),
					new FlagTask(true, new CopyTask(EntityType.TARGET, Zone.HAND)))
			});
			cards["BAR_549e"] = Buff(Effects.AttackHealth_N(2));

			cards["BAR_720"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Nature, new CustomTask((g, c, s, t, st) =>
				{
					var others = c.BoardZone.Where(m => m != s && m.Card.Type == CardType.MINION && !m.Untouchable).ToList();
					Mechanics.Enchant(g, s, Mechanics.RandomOf(g, others), "BAR_720e");
				}))
			});
			cards["BAR_720e"] = Buff(Effects.AttackHealth_N(2));

			cards["BAR_743"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == Nature))
						Mechanics.Enchant(g, s, s, "BAR_743e");
				})
			});
			cards["BAR_743e"] = Buff(Effects.Health_N(2));

			cards["BAR_744"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Holy, new CustomTask((g, c, s, t, st) =>
				{
					var friendly = c.BoardZone.Where(m => m.Card.Type == CardType.MINION && !m.Untouchable).ToList();
					Mechanics.Enchant(g, s, Mechanics.RandomOf(g, friendly), "BAR_744e");
				}))
			});
			cards["BAR_744e"] = Buff(Effects.Health_N(2));

			cards["BAR_845"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] damaged = c.BoardZone.Concat(c.Opponent.BoardZone)
						.Where(m => !m.Untouchable && !m.ToBeDestroyed).ToArray();
					new DamageTask(2, EntityType.ALLMINIONS, true).Process(g, c, s, t, st);
					int destroyed = damaged.Count(m => m.ToBeDestroyed);
					if (destroyed > 0)
						new ArmorTask(2 * destroyed).Process(g, c, s, t, st);
				})
			});

			cards["BAR_848"] = new CardDef(new Dictionary<PlayReq, int>
			{
				[PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN] = 0,
				[PlayReq.REQ_MINION_TARGET] = 0,
				[PlayReq.REQ_ENEMY_TARGET] = 0
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion)
						new TransformTask("hexfrog", EntityType.TARGET).Process(g, c, s, t, st);
				})
			});

			cards["BAR_860"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.MURLOC),
					SingleTask = new DamageTask(1, EntityType.ENEMIES)
				}
			});

			cards["BAR_871"] = new CardDef(new Power
			{
				Trigger = AtTurnStart(new SummonTask("CS2_101t", 2))
			});

			cards["BAR_878"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Holy, new SummonTask("BAR_878t"))
			});
			cards["BAR_878t"] = new CardDef();

			cards["BAR_879"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Spell secret in c.SecretZone.Where(p => p.IsSecret).ToArray())
					{
						if (c.BoardZone.IsFull)
							break;
						c.SecretZone.Remove(secret);
						c.SetasideZone.Add(secret);
						var soldier = (Minion)Entity.FromCard(c, Cards.FromId("BAR_879t"),
							new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id });
						Generic.AddEnchantmentBlock(g, Cards.FromId("BAR_879e"), (IPlayable)s, soldier, entityId: secret.Id);
						Generic.SummonBlock(g, soldier, -1, s);
					}
				})
			});
			cards["BAR_879t"] = new CardDef();
			cards["BAR_879e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = (t as Enchantment)?.CapturedCard;
					if (card == null || c.SecretZone.IsFull || c.SecretZone.Any(p => p.Card.AssetId == card.AssetId))
						return;
					var secret = (Spell)Entity.FromCard(c, card, new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id });
					secret.Power?.Trigger?.Activate(secret);
					c.SecretZone.Add(secret);
					secret.IsExhausted = c == g.CurrentPlayer;
				})
			});

			cards["BAR_881"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable minion in c.DeckZone.Concat(c.HandZone).Concat(c.BoardZone)
						.Where(p => p.Card.Type == CardType.MINION && !p.Card.Untouchable).ToArray())
						Mechanics.Enchant(g, s, minion, "BAR_881e");
				})
			});
			cards["BAR_881e"] = Buff(Effects.AttackHealth_N(1));

			cards["BAR_888"] = new CardDef(new Power
			{
				Trigger = AfterSpell(Frost, new SummonTask("BAR_888t"))
			});
			cards["BAR_888t"] = new CardDef();

			cards["BAR_902"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable spell in c.HandZone.Where(p =>
							p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == Holy).ToArray())
							Mechanics.Enchant(g, s, spell, "BAR_902e");
					})
				}
			});
			cards["BAR_902e"] = Buff(Effects.ReduceCost(1));

			cards["BAR_912"] = new CardDef(new Power
			{
				Trigger = AtTurnStart(new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					Minion minion = Mechanics.RandomOf(g, c.DeckZone.OfType<Minion>()
						.Where(m => m.Card.Type == CardType.MINION && m.Cost == 1).ToList());
					if (minion != null)
						Generic.SummonBlock(g, (Minion)c.DeckZone.Remove(minion), -1, s);
				}))
			});

			string[] impSwarm = { "BAR_914", "BAR_914t", "BAR_914t2" };
			for (int rank = 0; rank < impSwarm.Length; rank++)
			{
				int own = rank;
				cards[impSwarm[rank]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
						new SummonTask("BAR_914t3", Ranks.RankOf(c, own) + 1).Process(g, c, s, t, st)),
					Trigger = own < 2 ? Ranks.RankUp(impSwarm) : null
				});
			}

			cards["BE_560"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Armor >= 10)
						Mechanics.Enchant(g, s, s, "BE_560e");
				})
			});
			cards["BE_560e"] = Buff(Effects.AttackHealth_N(4));

			cards["BE_564"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumFriendlyMinionsThatDiedThisTurn == 0 || !(s is Minion attacker) || attacker.ToBeDestroyed)
						return;
					var enemies = c.Opponent.BoardZone.Cast<ICharacter>().Append(c.Opponent.Hero)
						.Where(p => !p.ToBeDestroyed && !(p is Minion m && m.Untouchable)).ToList();
					ICharacter defender = Mechanics.RandomOf(g, enemies);
					if (defender != null && Generic.AttackBlock(c, attacker, defender, true, false))
						c.NumOptionsPlayedThisTurn--;
				})
			});

			cards["BE_780"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.SummonRandomMinion(GameTag.COST, 5)
			});
			LocationMechanics.Untargeted("BE_780");

			cards["BT_010"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion murloc in c.BoardZone.Where(m => m != s && Mechanics.IsMinionOf(m, Race.MURLOC)).ToArray())
						Mechanics.Enchant(g, s, murloc, "BT_010e");
				})
			});
			cards["BT_010e"] = Buff(Effects.AttackHealth_N(1));

			cards["BT_018"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						Pools.AddToHand(c, s, Pools.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.MURLOC))))
				}
			});

			cards["BT_022"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsSecret,
					SingleTask = Pools.Discover(p => p.Type == CardType.SPELL)
				}
			});
		}
	}
}
