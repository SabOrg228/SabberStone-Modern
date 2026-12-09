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
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TriggerCardsGen
	{
		private const int Nature = 4;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)

		/// <summary>A random native-pool card into the hand; null when the hand is full or nothing matches.</summary>
		private static IPlayable Get(Game g, Controller c, IEntity source, Func<Card, bool> filter) =>
			M66.AddToHand(c, source, M63.RandomCard(g, filter));

		/// <summary>A minion summoned to the right; null when there is no room or it did not stay.</summary>
		private static Minion SummonMinion(Game g, Controller c, IEntity source, string cardId)
		{
			if (c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, Cards.FromId(cardId), new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion.Zone?.Type == Zone.PLAY ? minion : null;
		}

		/// <summary>The minion attacks a random enemy character (Taunt is not looked at, as in TIME_602).</summary>
		private static void AttackRandomEnemy(Game g, Controller c, Minion attacker)
		{
			List<ICharacter> enemies = c.Opponent.BoardZone.Cast<ICharacter>().Append(c.Opponent.Hero)
				.Where(e => !e.IsDead && !e.ToBeDestroyed && !e.Card.Untouchable).ToList();
			if (enemies.Count == 0 || attacker.IsDead || attacker.ToBeDestroyed)
				return;
			g.OnRandomHappened(true);
			ICharacter defender = enemies[g.Random.Next(enemies.Count)];
			EventMetaData outer = g.CurrentEventData;
			Generic.AttackBlock.Invoke(c, attacker, defender, true, false);
			c.NumOptionsPlayedThisTurn--;
			g.CurrentEventData = outer;
		}

		/// <summary>Summons all the minions first, then each of them attacks a random enemy once.</summary>
		private static void SummonAttackers(Game g, Controller c, IEntity source, string cardId, int amount)
		{
			var summoned = new List<Minion>();
			for (int i = 0; i < amount; i++)
			{
				Minion m = SummonMinion(g, c, source, cardId);
				if (m != null)
					summoned.Add(m);
			}
			foreach (Minion m in summoned)
				AttackRandomEnemy(g, c, m);
		}

		/// <summary>Echoing Ooze (FP1_003): a flag on the source, a one-shot end-of-turn trigger, an exact copy to the right.</summary>
		private static CardDef CopyAtEndOfTurn() => new CardDef(new Power
		{
			PowerTask = new SetGameTagTask(GameTag.CUSTOM_KEYWORD_EFFECT, 1, EntityType.SOURCE),
			Trigger = new Trigger(TriggerType.TURN_END)
			{
				SingleTask = ComplexTask.Create(
					new ConditionTask(EntityType.SOURCE, SelfCondition.IsTagValue(GameTag.CUSTOM_KEYWORD_EFFECT, 1)),
					new FlagTask(true, ComplexTask.Create(
						new SetGameTagTask(GameTag.CUSTOM_KEYWORD_EFFECT, 0, EntityType.SOURCE),
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT)))),
				RemoveAfterTriggered = true
			}
		});

		/// <summary>True when the hand holds a 4-Cost card besides one copy of <paramref name="card"/> itself.</summary>
		private static bool HoldsOtherFourCost(Controller c, Card card)
		{
			IPlayable self = c.HandZone.FirstOrDefault(p => p.Card.Id == card.Id);
			return c.HandZone.Any(p => p != self && p.Cost == 4);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Sigils: the spell's own trigger, removed after it fires (pattern of DrawAndTargetFixture / CATA_528).
			// [BAR_306] Sigil of Flame - At the start of your next turn, deal $3 damage to all minions.
			cards["BAR_306"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new DamageTask(3, EntityType.ALLMINIONS, true),
					RemoveAfterTriggered = true
				}
			});

			// [BAR_705] Sigil of Silence - At the start of your next turn, Silence all enemy minions.
			cards["BAR_705"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new SilenceTask(EntityType.OP_MINIONS),
					RemoveAfterTriggered = true
				}
			});

			// [BE_734] Assimilating Ooze - Battlecry: Summon a copy of this at the end of this turn.
			cards["BE_734"] = CopyAtEndOfTurn();

			// [REV_247] Partner in Crime - Battlecry: Summon a copy of this minion at the end of your turn.
			cards["REV_247"] = CopyAtEndOfTurn();

			// [BT_486] Pit Commander - Taunt. At the end of your turn, summon a Demon from your deck.
			cards["BT_486"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new RecruitTask(1, SelfCondition.IsRace(Race.DEMON))
				}
			});

			// [CATA_473] Nozdormu, Bronze Aspect - At the end of your turn, give your minions Divine Shield.
			// Any that already had one gain +3/+3 instead.
			cards["CATA_473"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion[] row = M74.Row(c);
						bool[] had = row.Select(m => m.HasDivineShield).ToArray();
						for (int i = 0; i < row.Length; i++)
						{
							if (had[i])
								M74.Enchant(g, s, row[i], "CATA_473e");
							else
								row[i].HasDivineShield = true;
						}
					})
				}
			});
			cards["CATA_473e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// [CATA_475] Scalebreaker Bulwark - At the end of your turn, deal 2 damage to all enemies.
			cards["CATA_475"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DamageTask(2, EntityType.ENEMIES) }
			});

			// [CATA_476] Bronze Keeper - At the end of your turn, summon a 6/6 Elemental Dragon with Divine Shield.
			cards["CATA_476"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new SummonTask("CATA_476t") }
			});
			cards["CATA_476t"] = new CardDef();

			// [EDR_530] Daydreaming Pixie - At the end of your turn, get a random Nature spell.
			cards["EDR_530"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						Get(g, c, s, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Nature))
				}
			});

			// [EDR_462] Selenic Drake - Elusive. At the end of your turn, get a random Dragon.
			cards["EDR_462"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						Get(g, c, s, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON)))
				}
			});

			// [EDR_942] Curious Cumulus - At the end of your turn, give your hero Divine Shield.
			cards["EDR_942"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.HERO)
				}
			});

			// [ETC_105] Stereo Totem - At the end of your turn, give a random minion in your hand +2/+2.
			cards["ETC_105"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M74.Enchant(g, s,
							M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList()), "ETC_105e"))
				}
			});
			cards["ETC_105e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [JAIL_883] Activated Golem - At the end of each turn, gain Reborn.
			cards["JAIL_883"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new SetGameTagTask(GameTag.REBORN, 1, EntityType.SOURCE)
				}
			});

			// [RLK_926] Bloodied Knight - At the end of your turn, deal 2 damage to your hero.
			cards["RLK_926"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DamageTask(2, EntityType.HERO) }
			});

			// [SCH_337] Troublemaker - At the end of your turn, summon two 3/3 Ruffians that attack random enemies.
			cards["SCH_337"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) => SummonAttackers(g, c, s, "SCH_337t", 2))
				}
			});
			cards["SCH_337t"] = new CardDef();

			// [TLC_254] Tortollan Storyteller - At the end of your turn, give +1/+1 to each friendly minion of a different type.
			// The Storyteller has no type, so every other friendly minion that has one is buffed (replays: one trigger, not one per type).
			cards["TLC_254"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M74.Row(c).Where(m => m != s && m.Card.GetRawRace() != Race.INVALID))
							M74.Enchant(g, s, m, "TLC_254e");
					})
				}
			});
			cards["TLC_254e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TLC_623] Stonecarver - At the end of your turn, give another friendly damaged minion +2/+2.
			cards["TLC_623"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M74.Enchant(g, s,
							M74.RandomOf(g, M74.Row(c).Where(m => m != s && m.Damage > 0 && !m.ToBeDestroyed).ToList()),
							"TLC_623e"))
				}
			});
			cards["TLC_623e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [TOY_824] Darkthorn Quilter - At the end of your turn, deal this minion's Attack damage randomly split among enemies.
			cards["TOY_824"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(
						new GetGameTagTask(GameTag.ATK, EntityType.SOURCE),
						new EnqueueNumberTask(ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)))
				}
			});

			// [WORK_011] Hydration Totem - At the end of your turn, give adjacent minions +1/+1.
			cards["WORK_011"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(
						new IncludeAdjacentTask(EntityType.SOURCE),
						new AddEnchantmentTask("WORK_011e", EntityType.STACK))
				}
			});
			cards["WORK_011e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [AV_119] To the Front! - Your minions cost (2) less this turn (but not less than 1).
			// As Summoning Portal the floor is read off the printed Cost: 3+ loses 2, a 2-Cost drops to 1, cheaper ones stay.
			cards["AV_119"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("AV_119e", EntityType.CONTROLLER) });
			cards["AV_119e"] = new CardDef(new Power
			{
				Aura = new MultiAura(
					new Aura(AuraType.HAND, Effects.ReduceCost(2))
					{
						Condition = new SelfCondition(me => me is Minion && !(me is Location) && me.Card.Cost >= 3)
					},
					new Aura(AuraType.HAND, Effects.ReduceCost(1))
					{
						Condition = new SelfCondition(me => me is Minion && !(me is Location) && me.Card.Cost == 2)
					}),
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});

			// [BT_002] Incanter's Flow - Reduce the Cost of spells in your deck by (1).
			cards["BT_002"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.DECK),
					new FilterStackTask(SelfCondition.IsSpell),
					new AddEnchantmentTask("BT_002e", EntityType.STACK))
			});
			cards["BT_002e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [CATA_566] Tol'vir Carver - Battlecry: Choose a card in your hand. At the start of your turns, reduce its Cost by (1).
			// A choice among the hand entities (as CATA_490); the pick gets CATA_566e, whose trigger runs at the start of
			// every own turn while the card is still in hand.
			cards["CATA_566"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<int> hand = c.HandZone.Select(p => p.Id).ToList();
					if (hand.Count == 0)
						return;
					Generic.QueueChoice(c, new Choice(c)
					{
						ChoiceType = ChoiceType.GENERAL,
						ChoiceAction = ChoiceAction.STACK,
						Choices = hand,
						SourceId = s.Id,
						AfterChooseTask = new CustomTask((cg, cc, cs, ct, cst) =>
						{
							if (ct != null && ct.Controller == cc && ct.Zone?.Type == Zone.HAND)
								M74.Enchant(cg, cs, ct, "CATA_566e");
						})
					});
				})
			});
			cards["CATA_566e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment carving))
							return;
						if (carving.Target is IPlayable card && card.Controller == c && card.Zone?.Type == Zone.HAND)
							Effects.ReduceCost(1).ApplyTo(card);
						else
							carving.Remove();
					})
				}
			});

			// [RLK_216] Rotten Rodent - Battlecry: Reduce the Cost of all Deathrattle cards in your deck by (1).
			cards["RLK_216"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.DECK),
					new FilterStackTask(new SelfCondition(me => me.Card.Deathrattle)),
					new AddEnchantmentTask("RLK_216e", EntityType.STACK))
			});
			cards["RLK_216e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [WORK_015] Spirit Peddler - Rush. Deathrattle: Reduce the Cost of a random minion in your hand by (6).
			cards["WORK_015"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FilterStackTask(SelfCondition.IsMinion),
					new RandomTask(1, EntityType.STACK),
					new AddEnchantmentTask("WORK_015e", EntityType.STACK))
			});
			cards["WORK_015e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(6)) });

			// [VAC_412] Catch of the Day - Rush. Battlecry: Summon a 2/1 Worm for your opponent.
			cards["VAC_412"] = new CardDef(new Power { PowerTask = new SummonOpTask("VAC_412t") });
			cards["VAC_412t"] = new CardDef();

			// [VAC_445] Ghouls' Night - Summon five 1/1 Ghouls that attack random enemies.
			cards["VAC_445"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonAttackers(g, c, s, "VAC_445t", 5))
			});
			cards["VAC_445t"] = new CardDef();

			// [VAC_509] Tsunami - Summon three 3/6 Water Elementals that Freeze. They attack random enemies.
			// The Freeze is the token's own tag (as Water Elemental, CS2_033).
			cards["VAC_509"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonAttackers(g, c, s, "VAC_509t", 3))
			});
			cards["VAC_509t"] = new CardDef();

			// [WW_906] Rowdy Partner - Battlecry: If you're holding another 4-Cost card, deal 4 damage.
			// The target is offered only while another 4-Cost card is in hand (as DED_513).
			cards["WW_906"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter target && c.HandZone.Any(p => p.Cost == 4))
						Generic.DamageCharFunc.Invoke((IPlayable)s, target, 4, false);
				})
			})
			{
				TargetingAvailability = HoldsOtherFourCost
			};

			// [EDR_261] Amphibian's Spirit - Give a minion +2/+2 and "Deathrattle: Give a friendly minion +2/+2 and this Deathrattle."
			// The enchantment's deathrattle runs with the dying minion as source and its controller as owner.
			cards["EDR_261"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power { PowerTask = new AddEnchantmentTask("EDR_261e", EntityType.TARGET) });
			cards["EDR_261e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M74.Enchant(g, s,
						M74.RandomOf(g, M74.Row(c).Where(m => m != s && !m.ToBeDestroyed && !m.IsDead).ToList()),
						"EDR_261e"))
			});

			// [REV_842] Promotion - Give a Silver Hand Recruit +3/+3 and Taunt.
			// Only a Silver Hand Recruit is a target (CardDef.TargetingPredicate; the replays show several art variants).
			cards["REV_842"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power { PowerTask = new AddEnchantmentTask("REV_842e", EntityType.TARGET) })
			{
				TargetingPredicate = t => t.Card.Name == "Silver Hand Recruit"
			};
			cards["REV_842e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3), Effects.TauntEff)
			});
		}
	}
}
