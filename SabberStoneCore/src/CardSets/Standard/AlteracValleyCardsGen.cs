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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Ranks = SabberStoneCore.CardSets.Standard.VolumeCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class AlteracValleyCardsGen
	{
		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			[PlayReq.REQ_TARGET_TO_PLAY] = 0,
			[PlayReq.REQ_MINION_TARGET] = 0
		};

		private static void StartDuration(Game g, Controller c, IEntity source, string objectiveId) =>
			Generic.AddEnchantmentBlock(g, Cards.FromId(objectiveId), (IPlayable)source, c, 3);

		private static Minion SummonBeastFromDeck(Game g, Controller c, IEntity source)
		{
			if (c.BoardZone.IsFull)
				return null;

			Minion selected = M74.RandomOf(g, c.DeckZone.OfType<Minion>()
				.Where(m => m.Card.Type == CardType.MINION && m.Card.IsRace(Race.BEAST)).ToList());
			if (selected == null)
				return null;

			selected.IsRush = true;
			c.DeckZone.Remove(selected);
			Generic.SummonBlock.Invoke(g, selected, -1, source);
			if (selected.Zone?.Type != Zone.PLAY)
				return null;

			Generic.AddEnchantmentBlock(g, Cards.FromId("AV_336e"), (IPlayable)source, selected);
			return selected;
		}

		private static void RepeatIchman(Game g, Controller c, Enchantment enchantment)
		{
			if (enchantment.Target.AppliedEnchantments?.Contains(enchantment) != true)
				return;

			enchantment.Remove();
			SummonBeastFromDeck(g, c, enchantment);
		}

		private static void DestroyLowestAttackAndSummonShade(Game g, Controller c, Enchantment enchantment)
		{
			Minion[] minions = c.BoardZone.Where(m => m.Card.Type == CardType.MINION && !m.ToBeDestroyed).ToArray();
			if (minions.Length == 0)
				return;

			int lowestAttack = minions.Min(m => m.AttackDamage);
			Minion sacrifice = M74.RandomOf(g, minions.Where(m => m.AttackDamage == lowestAttack).ToList());
			if (sacrifice == null)
				return;

			new DestroyTask(EntityType.TARGET, true).Process(g, c, enchantment, sacrifice);
			M63.Summon(g, c, enchantment, Cards.FromId("AV_657t"));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [AV_321] Glory Chaser — After you play a Taunt minion, draw a card.
			cards["AV_321"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Minion minion && minion.HasTaunt),
					SingleTask = new DrawTask()
				}
			});

			// [AV_323] Scrapsmith — Battlecry: Add two Scrappy Grunts to your hand.
			cards["AV_323"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M63.AddToHand(c, s, Cards.FromId("AV_323t"));
					M63.AddToHand(c, s, Cards.FromId("AV_323t"));
				})
			});
			cards["AV_323t"] = new CardDef();

			// [AV_326] Luminous Geode — After a friendly minion is healed, give it +2 Attack.
			cards["AV_326"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HEAL)
				{
					TriggerSource = TriggerSource.MINIONS,
					SingleTask = new AddEnchantmentTask("AV_326e", EntityType.TARGET)
				}
			});
			cards["AV_326e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2))
			});

			// [AV_334] Stormpike Battle Ram — Deathrattle: Your next Beast costs (2) less.
			var beast = SelfCondition.IsRace(Race.BEAST);
			cards["AV_334"] = new CardDef(new Power
			{
				DeathrattleTask = new AddEnchantmentTask("AV_334e", EntityType.CONTROLLER)
			});
			cards["AV_334e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, "AV_334e2")
				{
					Condition = beast,
					RemoveTrigger = (TriggerType.PLAY_MINION, beast)
				}
			});
			cards["AV_334e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(2))
			});

			// [AV_336] Wing Commander Ichman — Summon a Beast from your deck, give it Rush, and repeat after it kills a minion.
			cards["AV_336"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonBeastFromDeck(g, c, s))
			});
			cards["AV_336e"] = new CardDef(new Power
			{
				Enchant = new Enchant { IsOneTurnEffect = true },
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_ATTACK)
					{
						TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							var enchantment = (Enchantment)s;
							if (g.DeadMinions.Any(victim => victim[FacelessReplicatorCardsGen.KillingSource] == enchantment.Target.Id))
								RepeatIchman(g, c, enchantment);
						})
					},
					new Trigger(TriggerType.DEATH)
					{
						TriggerSource = TriggerSource.ALL_MINIONS,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							var enchantment = (Enchantment)s;
							if (t?[FacelessReplicatorCardsGen.KillingSource] == enchantment.Target.Id)
								RepeatIchman(g, c, enchantment);
						})
					})
			});

			// [AV_344] Dun Baldar Bridge — Buff friendly minions after they are summoned for three turns.
			cards["AV_344"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => StartDuration(g, c, s, "AV_344_objective"))
			});
			cards["AV_344e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2))
			});
			cards["AV_344_objective"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_SUMMON)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new AddEnchantmentTask("AV_344e", EntityType.TARGET)
					},
					new Trigger(TriggerType.TURN_END)
					{
						SingleTask = DurationCardsGen.Counted((g, c, e) => { })
					})
			});

			// [AV_360] Frostwolf Kennels — At the end of your turn, summon a Frostwolf Cub for three turns.
			cards["AV_360"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => StartDuration(g, c, s, "AV_360_objective"))
			});
			cards["AV_360_objective"] = new CardDef(DurationCardsGen.Objective(
				TriggerType.TURN_END, (g, c, e) => M63.Summon(g, c, e.Creator ?? e, Cards.FromId("AV_211t"))));

			// [AV_403] Cera'thine Fleetrunner — Replace minions in hand and deck with collectible minions from other classes.
			cards["AV_403"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = Cards.FormatTypeCards(g.FormatType)
						.Where(card => card.Type == CardType.MINION && card.Collectible &&
							Cards.CanGenerate(card) && !Cards.IsClassOrNeutral(card, c.HeroClass))
						.ToArray();
					if (pool.Length == 0)
						return;

					foreach (IPlayable original in c.HandZone.Concat(c.DeckZone)
						.Where(card => card.Card.Type == CardType.MINION).ToArray())
					{
						Card replacement = pool[g.Random.Next(pool.Length)];
						g.OnRandomHappened(pool.Length > 1);
						IPlayable changed = Generic.ChangeEntityBlock(c, original, replacement, true);
						Generic.AddEnchantmentBlock(g, Cards.FromId("AV_403e2"), (IPlayable)s, changed);
					}
				})
			});
			cards["AV_403e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(2))
			});

			// [AV_657] Desecrated Graveyard — Destroy your lowest-Attack minion and summon a Shade for three turns.
			cards["AV_657"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => StartDuration(g, c, s, "AV_657_objective"))
			});
			cards["AV_657t"] = new CardDef();
			cards["AV_657_objective"] = new CardDef(DurationCardsGen.Objective(
				TriggerType.TURN_END, DestroyLowestAttackAndSummonShade));

			// [AV_664] Stormpike Aid Station — Give friendly minions +2 Health at the end of your turn for three turns.
			cards["AV_664"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => StartDuration(g, c, s, "AV_664_objective"))
			});
			cards["AV_664e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(2))
			});
			cards["AV_664_objective"] = new CardDef(DurationCardsGen.Objective(
				TriggerType.TURN_END, (g, c, e) =>
				{
					foreach (Minion minion in c.BoardZone.Where(m => m.Card.Type == CardType.MINION && !m.ToBeDestroyed).ToArray())
						M74.Enchant(g, e, minion, "AV_664e2");
				}));

			// [BAR_022] Peon — Frenzy: Add a random spell from your class to your hand.
			cards["BAR_022"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.FRENZY)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M63.AddToHand(c, s, M63.RandomCard(g,
							card => card.Type == CardType.SPELL && Cards.IsClassCard(card, c.HeroClass))))
				}
			});

			// Piercing Shot divides its spell damage between the minion and the enemy hero before damage prevention.
			cards["BAR_032"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					int amount = Generic.SpellDamageAmount((Spell)s, 6);
					int assigned = Math.Min(Math.Max(0, target.Health), amount);
					target.TakeDamage((IPlayable)s, assigned);
					int excess = amount - assigned;
					if (excess > 0)
						c.Opponent.Hero.TakeDamage((IPlayable)s, excess);
				})
			});

			// [BAR_033] Prospector's Caravan — At the start of your turn, give minions in hand +1/+1.
			cards["BAR_033"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion minion in c.HandZone.OfType<Minion>().ToArray())
							M74.Enchant(g, s, minion, "BAR_033e");
					})
				}
			});
			cards["BAR_033e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			});

			// [BAR_034] Tame Beast — Upgrade at five and ten Mana, then summon the rank's Rush Beast.
			string[] tameBeastRanks = { "BAR_034", "BAR_034t", "BAR_034t2" };
			string[] tameBeastTokens = { "BAR_034t3", "BAR_034t4", "BAR_034t5" };
			for (int rank = 0; rank < tameBeastRanks.Length; rank++)
			{
				int ownRank = rank;
				cards[tameBeastRanks[rank]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
						new SummonTask(tameBeastTokens[Ranks.RankOf(c, ownRank)]).Process(g, c, s, t, st)),
					Trigger = ownRank < 2 ? Ranks.RankUp(tameBeastRanks) : null
				});
			}
			for (int rank = 0; rank < tameBeastTokens.Length; rank++)
				cards[tameBeastTokens[rank]] = new CardDef();
		}
	}
}
