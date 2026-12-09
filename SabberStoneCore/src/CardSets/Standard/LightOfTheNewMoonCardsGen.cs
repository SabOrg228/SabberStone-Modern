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
using Rank = SabberStoneCore.CardSets.Standard.VolumeCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LightOfTheNewMoonCardsGen
	{
		internal const GameTag SpellSchoolsCast = (GameTag)90612;
		internal const GameTag TreantDeaths = (GameTag)90614;
		internal const GameTag FriendlyAttacks = (GameTag)90616;
		internal const GameTag HealingBonus = (GameTag)90617;
		internal const GameTag HeroPowerArmorBonus = (GameTag)90618;
		private const GameTag TherazaneSchools = (GameTag)90619;
		internal const GameTag ManualSpellInProgress = (GameTag)90620;
		internal const GameTag TherazaneSpell = (GameTag)90621;
		internal const GameTag ManualSpellResolutions = (GameTag)90622;
		internal const GameTag LastEndTurnTick = (GameTag)90613;
		private const GameTag ImmolateStage = (GameTag)2600;
		private const GameTag CreatorSpellSeen = (GameTag)90615;
		internal static Trigger UpgradeAfterSpells(string next) => new Trigger(TriggerType.SPELL_CAST_RESOLVED)
		{
			TriggerActivation = TriggerActivation.HAND,
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				if (!(s is IPlayable card) || card.Zone != c.HandZone) return;
				if (card.Card.Id == "FIR_918" && g.CurrentEventData?.EventSource is Spell cast &&
					cast[ManualSpellInProgress] != 0 && cast[ManualSpellResolutions] > 1) return;
				if (card.Card.Id == "FIR_918" && card[CreatorSpellSeen] == 0 &&
					card[GameTag.DISPLAYED_CREATOR] != 0 && card[GameTag.DISPLAYED_CREATOR] == g.CurrentEventData?.EventSource?.Id)
				{
					card[CreatorSpellSeen] = 1;
					return;
				}
				if (--card[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0) new ChangeEntityTask(next).Process(g, c, s, t, st);
			})
		};
		private static Trigger Smoldering() => new Trigger(TriggerType.TURN_END)
		{
			TriggerActivation = TriggerActivation.HAND,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				if (!(s is IPlayable card) || card.Zone != c.HandZone || card[LastEndTurnTick] == g.Turn + 1) return;
				card[LastEndTurnTick] = g.Turn + 1;
				if (card[ImmolateStage] <= 1) new DiscardTask(EntityType.SOURCE).Process(g, c, s, t, st);
				else
				{
					card[ImmolateStage]--;
					card[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
				}
			})
		};
		internal static void RecordSpellSchool(Controller controller, int school)
		{
			if (school >= 1 && school <= 7) controller[SpellSchoolsCast] |= 1 << school;
		}

		// Therazane → Solar Eclipse → spell: unverified by replays, engine behaviour kept.
		internal static bool ConsumeTherazane(Controller controller, Spell spell)
		{
			if (spell[ManualSpellInProgress] != 0 && spell[TherazaneSpell] != 0) return true;
			int school = spell.Card[GameTag.SPELL_SCHOOL];
			if (school < 1 || school > 7 || (controller[TherazaneSchools] & (1 << school)) == 0) return false;
			controller[TherazaneSchools] &= ~(1 << school);
			if (spell[ManualSpellInProgress] != 0) spell[TherazaneSpell] = 1;
			return true;
		}

		internal static void OnRipperHealthChange(Hero hero)
		{
			if (hero.Weapon?.Card.Id == "ETC_423") hero.Weapon[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
		}

		private static int CountSchools(Controller controller)
		{
			int mask = controller[SpellSchoolsCast], count = 0;
			while (mask != 0) { mask &= mask - 1; count++; }
			return count;
		}

		private static int ElementalTurns(Controller c, bool includeCurrent) =>
			c[EffectsCardsGen.ElementalStreak] + (includeCurrent && c.NumElementalsPlayedThisTurn > 0 ? 1 : 0);

		internal static void UpdateElementalHint(IPlayable card, bool includeCurrent)
		{
			if (card.Card.Id == "WW_424" || card.Card.Id == "VAC_442")
				card[GameTag.TAG_SCRIPT_DATA_NUM_1] = ElementalTurns(card.Controller, includeCurrent) + (card.Card.Id == "VAC_442" ? 1 : 0);
		}

		internal static void UpdateElementalHints(Controller c, bool includeCurrent)
		{
			foreach (var card in c.HandZone) UpdateElementalHint(card, includeCurrent);
		}

		internal static void SwapHipHopAtCleanup(Controller controller)
		{
			foreach (var card in controller.HandZone.ToArray())
			{
				string next = card.Card.Id == "ETC_717" ? "ETC_717t" : card.Card.Id == "ETC_717t" ? "ETC_717" : null;
				if (card.Card.Id == "ETC_506") next = "ETC_506t";
				else if (card.Card.Id == "ETC_506t") next = "ETC_506";
				if (next != null) new ChangeEntityTask(next).Process(controller.Game, controller, card, null);
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["BE_337"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[TherazaneSchools] |= 0xfe)
			});
			cards["SW_023"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					EventMetaData previous = g.CurrentEventData;
					try
					{
						foreach (Minion enemy in c.Opponent.BoardZone.GetAll().OrderBy(m => m.OrderOfPlay).ToArray())
						{
							if (target.ToBeDestroyed || target.Health <= 0 || target.Zone?.Type != Zone.PLAY) break;
							if (enemy.ToBeDestroyed || enemy.Health <= 0 || enemy.Zone?.Type != Zone.PLAY) continue;
							Generic.AttackBlock.Invoke(enemy.Controller, enemy, target, true, false);
						}
					}
					finally { g.CurrentEventData = previous; }
				})
			});
			cards["ETC_382"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[HeroPowerArmorBonus]++),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => c[HeroPowerArmorBonus]++)
			});
			cards["WORK_006"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (GameTag tag in new[] { GameTag.TAG_SCRIPT_DATA_NUM_1, GameTag.TAG_SCRIPT_DATA_NUM_2, (GameTag)2889 })
					{
						int cost = s[tag];
						ComplexTask.DrawFromDeck(1, new SelfCondition(p => p.Cost == cost)).Process(g, c, s, t, st);
					}
				}),
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						s[GameTag.TAG_SCRIPT_DATA_NUM_1] = g.Random.Next(10);
						s[GameTag.TAG_SCRIPT_DATA_NUM_2] = g.Random.Next(10);
						s[(GameTag)2889] = g.Random.Next(10);
					})
				}
			});
			cards["WW_387"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(entry => entry.SourceCard.Cost == 1))
			});
			var cheapMurloc = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MURLOC) && p.Cost <= 3);
			var playedCheapMurloc = new SelfCondition(p => p is Playable played && p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MURLOC) && played.PlayedCost <= 3);
			cards["CATA_180"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("CATA_180e", EntityType.CONTROLLER) });
			cards["CATA_180e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1))
				{
					Restless = true,
					Condition = cheapMurloc,
					RemoveTrigger = (TriggerType.PLAY_MINION, playedCheapMurloc)
				}
			});
			cards["EDR_843"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is IPlayable card) || card.Zone != c.HandZone || g.CurrentPlayer != c || card[LastEndTurnTick] == g.Turn + 1) return;
						card[LastEndTurnTick] = g.Turn + 1;
						if (--card[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
							new ChangeEntityTask("EDR_843t1").Process(g, c, s, t, st);
					})
				}
			});
			cards["EDR_843a"] = new CardDef(new Power { PowerTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell) });
			cards["EDR_843b"] = new CardDef(new Power { PowerTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion) });
			cards["EDR_843t1"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell), ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion))
			});
			cards["ETC_335"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("ETC_335e", EntityType.CONTROLLER) });
			cards["ETC_335e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Restless = true,
					Condition = new SelfCondition(p => p.Card.Type == CardType.SPELL && !p.Controller.CardsPlayedThisTurn.Any(card => card.Type == CardType.SPELL))
				},
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!c.CardsPlayedThisTurn.Any(card => card.Type == CardType.SPELL))
							RemoveEnchantmentTask.Task.Process(g, c, s, t, st);
					})
				}
			});
			cards["TID_078"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TID_078e", EntityType.CONTROLLER) });
			cards["TID_078e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = SelfCondition.IsDeathrattleMinion },
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsDeathrattleMinion,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion minion) minion.Destroy();
						RemoveEnchantmentTask.Task.Process(g, c, s, t, st);
					})
				}
			});
			cards["VAC_442"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => new DamageTask(1 + ElementalTurns(c, true), EntityType.TARGET).Process(g, c, s, t, st))
			});
			cards["WW_424"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int count = ElementalTurns(c, true);
					for (int i = 0; i < count && !c.BoardZone.IsFull; i++)
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				})
			});
			cards["ETC_320"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion minion) minion.HasDivineShield = false;
					else if (t is Hero hero)
					{
						g.TriggerManager.OnLoseDivineShield(hero);
						hero[GameTag.DIVINE_SHIELD] = 0;
					}
					new SummonTask("ETC_320t").Process(g, c, s, t, st);
				})
			})
			{
				TargetingPredicate = t => t is Minion m ? m.HasDivineShield : t is Hero h && h[GameTag.DIVINE_SHIELD] > 0
			};
			cards["ETC_320t"] = new CardDef();
			cards["CATA_216"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					c[HealingBonus] += 2;
					new AddEnchantmentTask("CATA_216e", EntityType.CONTROLLER).Process(g, c, s, t, st);
				})
			});
			cards["CATA_216e"] = new CardDef(new Power());
			cards["ETC_423"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull) return;
					var minion = (Minion)Entity.FromCard(c, Cards.FromId("ETC_423t"));
					minion[GameTag.ATK] = s[GameTag.TAG_SCRIPT_DATA_NUM_1];
					minion[GameTag.HEALTH] = s[GameTag.TAG_SCRIPT_DATA_NUM_1];
					Generic.SummonBlock.Invoke(g, minion, -1, s);
				})
			});
			cards["ETC_423t"] = new CardDef();
			cards["TOY_803"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(new AddEnchantmentTask("TOY_803e", EntityType.CONTROLLER), new AddCardTo("TOY_803", EntityType.DECK, 2))
			});
			cards["TOY_803e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND_AND_BOARD, Effects.AttackHealth_N(1)) { Condition = new SelfCondition(p => p.Card.Id == "TOY_803") }
			});
			string[] hipHop = { "ETC_717", "ETC_717t" };
			string[] hipHopEnchant = { "ETC_717e", "ETC_717te" };
			for (int i = 0; i < hipHop.Length; i++)
			{
				int form = i;
				cards[hipHop[i]] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
				{
					PowerTask = ComplexTask.Create(new DamageTask(form == 0 ? 1 : 3, EntityType.TARGET, true), new AddEnchantmentTask(hipHopEnchant[i], EntityType.WEAPON))
				});
				cards[hipHopEnchant[i]] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(i == 0 ? 3 : 1)) });
			}
			cards["YOG_082"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), new AddEnchantmentTask("YOG_082e", EntityType.CONTROLLER))
			});
			cards["YOG_082e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2)),
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment enchantment)) return;
						if (s[CreatorSpellSeen] == 0 && enchantment.Creator.Id == g.CurrentEventData?.EventSource?.Id)
						{
							s[CreatorSpellSeen] = 1;
							return;
						}
						RemoveEnchantmentTask.Task.Process(g, c, s, t, st);
					})
				}
			});
			cards["CATA_568"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[FriendlyAttacks]),
				PowerTask = new DrawTask(2)
			});
			cards["VAC_952"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new DamageTask(4, EntityType.TARGET, true).Process(g, c, s, t, st);
					if (t is Minion target && target.IsDead)
						new AddEnchantmentTask("VAC_952e", EntityType.CONTROLLER).Process(g, c, s, t, st);
				})
			});
			cards["VAC_952e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
				{
					Condition = SelfCondition.IsDeathrattleMinion,
					RemoveTrigger = (TriggerType.PLAY_MINION, SelfCondition.IsDeathrattleMinion)
				}
			});
			cards["SW_321"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), new AddEnchantmentTask("SW_321e", EntityType.CONTROLLER))
			});
			cards["SW_321e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HERO, new Effect(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 2)),
				Trigger = new Trigger(TriggerType.INSPIRE) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = RemoveEnchantmentTask.Task }
			});
			cards["END_030"] = new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.OverloadThisGame) });
			cards["END_009"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var summoned = new List<Minion>();
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						var treant = (Minion)Entity.FromCard(c, Cards.FromId("END_009t"));
						Generic.SummonBlock.Invoke(g, treant, -1, s);
						summoned.Add(treant);
					}
					if (c[TreantDeaths] > 0)
						foreach (var treant in summoned.Where(m => m.Zone == c.BoardZone))
							StrangeEnergyMinionsCardsGen.Enchant(g, s, treant, "END_009e", c[TreantDeaths]);
				})
			});
			cards["END_009t"] = new CardDef();
			cards["END_009e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });
			var recruit = new SelfCondition(p => p.Card.Name == "Silver Hand Recruit");
			cards["MEND_803"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("MEND_803e", EntityType.CONTROLLER) });
			cards["MEND_803e"] = new CardDef(new Power { Aura = new Aura(AuraType.BOARD, Effects.AttackHealth_N(1)) { Condition = recruit } });
			cards["MEND_800"] = new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("MEND_800e", EntityType.CONTROLLER) });
			cards["MEND_800e"] = new CardDef(new Power { Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1)) { Condition = recruit } });
			var moonReqs = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } };
			cards["FIR_918"] = new CardDef(moonReqs, new Power
			{
				PowerTask = new AddEnchantmentTask("FIR_918e1", EntityType.TARGET),
				Trigger = UpgradeAfterSpells("FIR_918t")
			});
			cards["FIR_918t"] = new CardDef(moonReqs, new Power
			{
				PowerTask = ComplexTask.Create(new AddEnchantmentTask("FIR_918e1", EntityType.TARGET), new AddCardTo("FIR_918", EntityType.HAND))
			});
			cards["FIR_918e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });
			cards["EDR_460"] = new CardDef(moonReqs, new Power
			{
				PowerTask = new DamageTask(6, EntityType.TARGET, true),
				Trigger = UpgradeAfterSpells("EDR_460t")
			});
			cards["EDR_460t"] = new CardDef(moonReqs, new Power { PowerTask = new DamageTask(6, EntityType.TARGET, true) });
			cards["TSC_946"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TSC_946e", EntityType.CONTROLLER) });
			cards["TSC_946e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});
			cards["CATA_498"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ComplexTask.Create(
					new IncludeTask(EntityType.OP_MINIONS), new FilterStackTask(SelfCondition.IsMinion),
					new RandomTask(2, EntityType.STACK), new DamageTask(s[GameTag.TAG_SCRIPT_DATA_NUM_1], EntityType.STACK, true)).Process(g, c, s, t, st)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is IPlayable card) || card.Zone != c.HandZone || card[LastEndTurnTick] == g.Turn + 1) return;
						card[LastEndTurnTick] = g.Turn + 1;
						card[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
					})
				}
			});
			cards["FIR_911"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => new DrawTask(s[GameTag.TAG_SCRIPT_DATA_NUM_1]).Process(g, c, s, t, st)),
				Trigger = Smoldering()
			});
			cards["FIR_916"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => new DamageTask(s[GameTag.TAG_SCRIPT_DATA_NUM_1], EntityType.OP_MINIONS, true).Process(g, c, s, t, st)),
				Trigger = Smoldering()
			});
			cards["FIR_914"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => StrangeEnergyMinionsCardsGen.Enchant(g, s, t, "FIR_914e", s[GameTag.TAG_SCRIPT_DATA_NUM_1])),
				Trigger = Smoldering()
			});
			cards["FIR_914e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });
			cards["DMF_511"] = cards["CORE_DMF_511"];
			var isFireSpell = new SelfCondition(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == 2);
			cards["SW_462"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("SW_462e", EntityType.CONTROLLER) });
			cards["SW_462e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Condition = isFireSpell, RemoveTrigger = (TriggerType.CAST_SPELL, isFireSpell) }
			});
			cards["TTN_085"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => CountSchools(p.Controller)),
				PowerTask = new DrawTask(2)
			});
			cards["TTN_478"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => new DamageTask(1 + CountSchools(c), EntityType.OP_MINIONS).Process(g, c, s, t, st))
			});
			cards["EDR_430"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumFriendlyMinionsThatDiedThisGame >= 20)
						new EnqueueTask(20, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)).Process(g, c, s, t, st);
				})
			});
			cards["WW_373"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumFriendlyMinionsThatDiedThisGame + p.Controller.Opponent.NumFriendlyMinionsThatDiedThisGame),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					var enemies = c.Opponent.BoardZone.Where(m => !(m is Location) && !m.Untouchable && !m.ToBeDestroyed).ToList();
					var chosen = StrangeEnergyMinionsCardsGen.RandomOf(g, enemies);
					if (chosen != null) new ControlTask(EntityType.TARGET).Process(g, c, s, chosen, st);
				})
			});
			cards["EDR_941"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => new DamageTask(1 + c.NumFriendlyMinionsThatDiedThisGame, EntityType.TARGET, true).Process(g, c, s, t, st))
			});
			cards["BT_026"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_026e", EntityType.CONTROLLER) });
			cards["BT_026e"] = new CardDef(new Power { Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Condition = LibramCardsGen.IsLibram } });
			cards["GDB_721"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("GDB_726e", EntityType.CONTROLLER),
				DeathrattleTask = new AddEnchantmentTask("GDB_726e", EntityType.CONTROLLER)
			});
			cards["DMF_058"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("DMF_058e", EntityType.CONTROLLER) });
			cards["DMF_058e"] = cards["BE_009t1e"];
			cards["DED_004"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.TRADE)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					var spells = c.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToList();
					var chosen = StrangeEnergyMinionsCardsGen.RandomOf(g, spells);
					StrangeEnergyMinionsCardsGen.Enchant(g, s, chosen, "DED_004e");
				})
			} });
			cards["DED_004e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			cards["DED_527"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.TRADE)
			{
				TriggerSource = TriggerSource.SELF,
				SingleTask = new AddEnchantmentTask("DED_527e", EntityType.SOURCE)
			} });
			cards["DED_527e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 2)) });
			string[] wings = { "ONY_016", "ONY_016t", "ONY_016t2" };
			string[] flurry = { "BAR_305", "BAR_305t", "BAR_305t2" };
			string[] conditioning = { "BAR_842", "BAR_842t", "BAR_842t2" };
			string[] enchants = { "BAR_842e", "BAR_842e2", "BAR_842e3" };
			for (int i = 0; i < 3; i++)
			{
				int own = i;
				cards[wings[i]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) => new SummonTask("BT_922t", Rank.RankOf(c, own) + 2, SummonSide.SPELL).Process(g, c, s, t, st)),
					Trigger = own < 2 ? Rank.RankUp(wings) : null
				});
				cards[flurry[i]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) => ComplexTask.Create(
						new IncludeTask(EntityType.OP_MINIONS), new FilterStackTask(SelfCondition.IsMinion), new RandomTask(Rank.RankOf(c, own) + 1, EntityType.STACK),
						new SetGameTagTask(GameTag.FROZEN, 1, EntityType.STACK)).Process(g, c, s, t, st)),
					Trigger = own < 2 ? Rank.RankUp(flurry) : null
				});
				cards[conditioning[i]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						string enchant = enchants[Rank.RankOf(c, own)];
						foreach (IPlayable minion in c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToArray())
							StrangeEnergyMinionsCardsGen.Enchant(g, s, minion, enchant);
					}),
					Trigger = own < 2 ? Rank.RankUp(conditioning) : null
				});
				cards[enchants[i]] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(i + 1), Effects.Health_N(i + 1)) });
			}
		}
	}
}
