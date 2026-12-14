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
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SunkenCardsGen
	{
		private const GameTag SirenNextSpell = (GameTag)126001;
		internal const GameTag HolyManaPaid = (GameTag)126002;
		private const GameTag ResolvedSpellsThisTurn = (GameTag)126003;
		private const GameTag ResolvedSpellsTurn = (GameTag)126004;
		internal const GameTag TwinbowNextSpell = (GameTag)126005;
		private const GameTag HeldSpellCount = (GameTag)126006;
		private const int FireSchool = 2;
		private const int FrostSchool = 3;
		private const int HolySchool = 5;
		private const int NatureSchool = 4;

		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMechTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static bool IsLive(Minion minion) => minion != null && !minion.ToBeDestroyed && !minion.IsDead && !minion.Untouchable;

		private static int HolyManaSpent(Controller controller) => controller[HolyManaPaid];

		internal static void OnManaSpent(Controller controller, IPlayable source, int amount)
		{
			if (amount > 0 && source is Spell spell && spell.Card[GameTag.SPELL_SCHOOL] == HolySchool)
				controller[HolyManaPaid] += amount;
		}

		internal static int ResolvedSpellCountThisTurn(Controller controller, int turn)
		{
			if (controller[ResolvedSpellsTurn] != turn)
				return 0;
			return controller[ResolvedSpellsThisTurn];
		}

		internal static void ResetHeldSpells(IPlayable card)
		{
			if (card.Card.Id == "TSC_658")
				((Playable)card).HeldSpellCosts = null;
			else if (card.Card.Id == "TSC_064" || card.Card.Id == "TSC_071" ||
				card.Card.Id == "TSC_826" || card.Card.Id == "WW_407")
				card.NativeTags.Remove(HeldSpellCount);
		}

		internal static bool HasSpellCastWhileHeld(IPlayable card) => card[HeldSpellCount] > 0;

		internal static void RecordHeldSpell(Controller controller, Spell spell)
		{
			int cost = spell[LightOfTheNewMoonCardsGen.ManualSpellInProgress] > 0 ? spell.PlayedCost : spell.Cost;
			foreach (IPlayable card in controller.HandZone)
			{
				switch (card.Card.Id)
				{
					case "TSC_064":
					case "TSC_071":
					case "TSC_826":
					case "WW_407":
						card[HeldSpellCount]++;
						break;
					case "TSC_658":
						var hedra = (Playable)card;
						(hedra.HeldSpellCosts ??= new List<int>()).Add(cost);
						break;
				}
			}
		}

		internal static void OnSpellCastResolved(Controller controller, int count)
		{
			if (controller[ResolvedSpellsTurn] != controller.Game.Turn)
			{
				controller[ResolvedSpellsTurn] = controller.Game.Turn;
				controller[ResolvedSpellsThisTurn] = 0;
			}
			controller[ResolvedSpellsThisTurn] += count;
		}

		internal static bool ConsumeTwinbow(Controller controller)
		{
			if (controller[TwinbowNextSpell] <= 0)
				return false;
			controller[TwinbowNextSpell] = 0;
			foreach (Enchantment marker in controller.AppliedEnchantments?.Where(enchantment => enchantment.Card?.Id == "TSC_071e").ToArray() ?? new Enchantment[0])
				marker.Remove();
			return true;
		}

		private static void DrawNextMatching(Controller controller, Func<IPlayable, bool> predicate)
		{
			IPlayable card = controller.DeckZone
				.Where(predicate)
				.OrderByDescending(playable => playable.ZonePosition)
				.FirstOrDefault();
			if (card != null)
				Generic.Draw(controller, card);
		}

		private static void SilenceAndCopy(Game g, Controller c, IEntity source, IPlayable target, int copies)
		{
			if (!(target is Minion minion) || !IsLive(minion))
				return;
			minion.Silence();
			for (int i = 0; i < copies && !c.BoardZone.IsFull; i++)
				Generic.Copy(c, source, minion, Zone.PLAY, copyNativeTags: true);
		}

		private static void AddRandomDiscountedMechs(Game g, Controller c, IEntity source)
		{
			for (int i = 0; i < 3 && !c.HandZone.IsFull; i++)
			{
				Card card = M63.RandomCard(g, candidate => candidate.Type == CardType.MINION && candidate.IsRace(Race.MECHANICAL));
				if (card == null)
					return;
				IPlayable generated = Entity.FromCard(c, card);
				generated[GameTag.DISPLAYED_CREATOR] = source.Id;
				Effects.ReduceCost(1).ApplyTo(generated);
				Generic.AddHandPhase.Invoke(c, generated);
			}
		}

		private static ISimpleTask SummonHandSizePlant() => new CustomTask((g, c, s, t, st) =>
		{
			int handSize = c.HandZone.Count;
			var tags = new EntityData { { GameTag.ZONE, (int)Zone.PLAY } };
			Minion plant = (Minion)Entity.FromCard(c, Cards.FromId("TSC_656t"), tags);
			plant.AttackDamage = handSize;
			plant.BaseHealth = handSize;
			Generic.SummonBlock.Invoke(g, plant, -1, s);
		});

		private static void RefreshMana(Controller controller, int amount) =>
			controller.UsedMana = Math.Max(0, controller.UsedMana - amount);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["TSC_061"] = new CardDef(AnyMinionTarget, new Power
			{
				Aura = new AdaptiveCostEffect(card => HolyManaSpent(card.Controller)),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable source && t is Minion target && IsLive(target))
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_061e"), source, target);
				})
			});
			cards["TSC_061e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(4).Append(new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)).ToArray())
			});

			cards["TSC_064"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable source) || source[HeldSpellCount] < 3)
						return;
					new DamageTask(3, EntityType.ENEMIES).Process(g, c, source, null, st);
				})
			});

			cards["TSC_071"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable source && source[HeldSpellCount] > 0)
					{
						c[TwinbowNextSpell] = 1;
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_071e"), source, c);
					}
				})
			});
			cards["TSC_071e"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.CUSTOM_KEYWORD_EFFECT, EffectOperator.SET, 1)
			});
			cards["TSC_071e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.CUSTOM_KEYWORD_EFFECT, EffectOperator.SET, 1)
				{
					IsOneTurnEffect = true
				},
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					Condition = SelfCondition.IsSpell,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			cards["TSC_072"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					DrawNextMatching(c, playable => playable.Card.Type == CardType.MINION && playable.Card.IsRace(Race.NAGA));
					DrawNextMatching(c, playable => playable.Card.Type == CardType.SPELL);
				})
			});

			cards["TSC_213"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int spells = ResolvedSpellCountThisTurn(c, g.Turn);
					if (spells > 0 && s is IPlayable source)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_213e"), source, source, spells);
				})
			});
			cards["TSC_213e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1)) { UseScriptTag = true }
			});

			cards["TSC_610"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.NumAttacksThisTurn > 0)
						new DamageTask(2, EntityType.ENEMIES).Process(g, c, s, null, st);
				})
			});

			cards["TSC_614"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.HandZone.OfType<Minion>().Where(card => card.Card.IsRace(Race.MURLOC)).ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_614e"), s as IPlayable, minion);
				})
			});
			cards["TSC_614e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1))
			});

			cards["TSC_620"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_PLAY_CARD)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						Condition = new SelfCondition(card => card is Minion minion && minion.Card.IsRace(Race.NAGA)),
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (s is Minion siren && siren[SirenNextSpell] == 0 && t is Minion played && played != siren)
							{
								RefreshMana(c, 2);
								siren[SirenNextSpell] = 1;
							}
						})
					},
					new Trigger(TriggerType.AFTER_CAST)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						Condition = SelfCondition.IsSpell,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (s is Minion siren && siren[SirenNextSpell] == 1 && t is Spell spell && spell.Controller == c)
							{
								RefreshMana(c, 2);
								siren[SirenNextSpell] = 0;
							}
						})
				})
			});

			cards["TSC_630"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (int school in new[] { FireSchool, FrostSchool, NatureSchool })
					{
						Card[] spells = c.HandZone
							.Where(playable => playable.Card.Type == CardType.SPELL && playable.Card[GameTag.SPELL_SCHOOL] == school)
							.Select(playable => playable.Card)
							.ToArray();
						if (spells.Length == 0)
							continue;
						if (spells.Length > 1)
							g.OnRandomHappened(true);
						M69.Recast(g, c, s, spells[g.Random.Next(spells.Length)], preferEnemyTargets: true);
					}
				})
			});

			cards["TSC_633"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M63.AddToHand(c, s, Cards.FromId("TSC_638t3")))
				}
			});

			cards["TSC_649"] = new CardDef(FriendlyMechTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || target.Controller != c || !target.Card.IsRace(Race.MECHANICAL) || !IsLive(target) || c.BoardZone.IsFull)
						return;
					if (Generic.Copy(c, s, target, Zone.PLAY, copyNativeTags: true) is Minion copy)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_649e2"), s as IPlayable, copy);
				})
			})
			{
				TargetingPredicate = target => target is Minion minion && minion.Card.IsRace(Race.MECHANICAL)
			};
			cards["TSC_649e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Rush, new Effect(GameTag.WINDFURY, EffectOperator.SET, 1), new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1))
			});
			AddMiddle(cards);
		}

		private static void AddMiddle(IDictionary<string, CardDef> cards)
		{
			M69.HoldingCards.Add("TSC_651");
			cards["TSC_651"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable source) || !(t is Minion target) || !IsLive(target))
						return;
					new DamageTask(4, EntityType.TARGET, true).Process(g, c, source, target, st);
					if (M69.PlayedWhileHeld(source, card => card.Type == CardType.MINION && card.IsRace(Race.NAGA)))
						Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_651e"), source, c.Hero);
				})
			});
			cards["TSC_651e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true }
			});

			cards["TSC_652"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int highestSpellCost = c.HandZone
						.Where(card => card.Card.Type == CardType.SPELL)
						.Select(card => card.Cost)
						.DefaultIfEmpty(0)
						.Max();
					c.UsedMana = Math.Max(0, c.UsedMana - highestSpellCost);
				})
			});

			ISimpleTask miracleGrowth = new CustomTask((g, c, s, t, st) =>
			{
				new DrawTask(3).Process(g, c, s as IEntity, null, st);
				SummonHandSizePlant().Process(g, c, s, null, st);
			});
			cards["TSC_656"] = new CardDef(new Power { PowerTask = miracleGrowth });
			cards["TSC_656t"] = new CardDef();

			cards["TSC_658"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Playable heldCard) || heldCard.HeldSpellCosts == null)
						return;
					foreach (int cost in heldCard.HeldSpellCosts)
					{
						if (c.BoardZone.IsFull)
							break;
						M63.Summon(g, c, s, M63.RandomCard(g,
							candidate => candidate.Type == CardType.MINION && candidate.Cost == cost));
					}
				})
			});

			cards["TSC_702"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var drawn = new List<Minion>(2);
					for (int i = 0; i < 2; i++)
					{
						IPlayable next = c.DeckZone
							.Where(card => card.Card.Type == CardType.MINION)
							.OrderByDescending(card => card.ZonePosition)
							.FirstOrDefault();
						if (next == null)
							break;
						if (Generic.Draw(c, next) is Minion minion)
							drawn.Add(minion);
					}
					if (drawn.Count != 2)
						return;
					int firstHealth = drawn[0].Health;
					drawn[0].Health = drawn[1].Health;
					drawn[1].Health = firstHealth;
					Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_702e"), s as IPlayable, drawn[0]);
					Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_702e"), s as IPlayable, drawn[1]);
				})
			});
			cards["TSC_702e"] = new CardDef(new Power { Enchant = new Enchant() });

			cards["TSC_772"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(
					card => card.Type == CardType.SPELL &&
						(card[GameTag.SPELL_SCHOOL] == FireSchool || card[GameTag.SPELL_SCHOOL] == FrostSchool || card[GameTag.SPELL_SCHOOL] == NatureSchool),
					afterPick: new CustomTask((g, c, s, t, st) => UnfortunateSoulCardsGen.PutOnBottom(c, s, "TSC_772t")))
			});
			cards["TSC_772t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (int school in new[] { FireSchool, FrostSchool, NatureSchool })
						M63.AddToHand(c, s, M63.RandomCard(g, card => card.Type == CardType.SPELL &&
							card[GameTag.SPELL_SCHOOL] == school && Cards.IsClassCard(card, c.HeroClass)));
				})
			});

			cards["TSC_775"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					SilenceAndCopy(g, c, s, t as IPlayable, 1);
					UnfortunateSoulCardsGen.PutOnBottom(c, s, "TSC_775t");
				})
			});
			cards["TSC_775t"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SilenceAndCopy(g, c, s, t as IPlayable, 2))
			});

			ISimpleTask sweptMechs = new CustomTask((g, c, s, t, st) => AddRandomDiscountedMechs(g, c, s));
			cards["TSC_776"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					UnfortunateSoulCardsGen.PutOnBottom(c, s, "TSC_776t");
				})
			});
			cards["TSC_776t"] = new CardDef(new Power { PowerTask = sweptMechs });

			cards["TSC_823"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("TSC_823e", EntityType.CONTROLLER)
			});
			cards["TSC_823e"] = new CardDef(new Power
			{
				Enchant = new Enchant(),
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.PLAY_CARD, SelfCondition.IsSpell)
				}
			});

			cards["TSC_826"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable heldCard && heldCard[HeldSpellCount] > 0)
						DrawNextMatching(c, playable => playable.Card.Type == CardType.MINION && playable.Card.IsRace(Race.NAGA));
				})
			});

			ISimpleTask azsharanVessel = new CustomTask((g, c, s, t, st) =>
			{
				M63.Summon(g, c, s, Cards.FromId("TSC_912t3"));
				M63.Summon(g, c, s, Cards.FromId("TSC_912t3"));
			});
			ISimpleTask sunkenVessel = new CustomTask((g, c, s, t, st) =>
			{
				M63.Summon(g, c, s, Cards.FromId("TSC_912t2"));
				M63.Summon(g, c, s, Cards.FromId("TSC_912t2"));
			});
			cards["TSC_912"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					azsharanVessel.Process(g, c, s, t, st);
					UnfortunateSoulCardsGen.PutOnBottom(c, s, "TSC_912t");
				})
			});
			cards["TSC_912t"] = new CardDef(new Power
			{
				PowerTask = sunkenVessel,
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					var vessel = (Spell)s;
					if (vessel.Zone == c.SetasideZone)
						c.SetasideZone.Remove(vessel);
					Generic.CastSpell(c, g, vessel, null, 0);
					g.DeathProcessingAndAuraUpdate();
					if (!c.Hero.ToBeDestroyed && !c.Opponent.Hero.ToBeDestroyed)
						Generic.Draw(c);
				})
			});
			cards["TSC_912t2"] = new CardDef();
			cards["TSC_912t3"] = new CardDef();
		}
	}
}
