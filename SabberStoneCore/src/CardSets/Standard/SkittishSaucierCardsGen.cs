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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SkittishSaucierCardsGen
	{
		private const int FelSchool = 7;
		private static readonly GameTag FelSpellsCast = (GameTag)91040;
		private static readonly GameTag LastSpellOnFriendlyMinion = (GameTag)91041;
		private static readonly GameTag LastSpellOnFriendlyMinionOption = (GameTag)91042;
		private static readonly GameTag LeftHandNeighbour = (GameTag)91043;
		private static readonly GameTag RightHandNeighbour = (GameTag)91044;
		private static readonly GameTag LastDeathrattleMinion = (GameTag)91045;
		private static readonly GameTag RocketsRemaining = (GameTag)91046;

		internal static void RecordSpellCast(Controller controller, Spell spell, ICharacter target, int option)
		{
			if (spell.Card[GameTag.SPELL_SCHOOL] == FelSchool)
				controller[FelSpellsCast]++;
			if (target is Minion && target.Controller == controller)
			{
				controller[LastSpellOnFriendlyMinion] = spell.Id;
				controller[LastSpellOnFriendlyMinionOption] = option;
			}
		}

		internal static void RecordMinionDeath(Minion minion)
		{
			if (minion.HasDeathrattle)
				minion.Controller[LastDeathrattleMinion] = minion.Id;
		}

		internal static void RememberHandNeighbours(Controller controller, IPlayable source, int position)
		{
			if (source.Card.Id != "DINO_137")
				return;
			source[LeftHandNeighbour] = position > 0 ? controller.HandZone[position - 1].Id : 0;
			source[RightHandNeighbour] = position + 1 < controller.HandZone.Count ? controller.HandZone[position + 1].Id : 0;
		}

		private static Trigger BuffSummonedMinion(string minionId, string enchantmentId) =>
			new Trigger(TriggerType.AFTER_SUMMON)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion minion && minion.Card.Id == minionId && minion.Zone == c.BoardZone)
						Generic.AddEnchantmentBlock(g, Cards.FromId(enchantmentId), (IPlayable)s, minion);
				})
			};

		private static Minion SummonRandomMinion(Game game, Controller controller, IEntity source, IEnumerable<IPlayable> zone,
			int position = -1)
		{
			if (controller.BoardZone.IsFull)
				return null;
			Minion minion = M74.RandomOf(game, zone.Where(p => p.Card.Type == CardType.MINION).Cast<Minion>().ToArray());
			if (minion == null || !Generic.RemoveFromZone(controller, minion))
				return null;
			Generic.SummonBlock(game, minion, position, source);
			return minion;
		}

		private static void ChooseEntity(Controller controller, IEntity source, List<int> ids, ISimpleTask onPick,
			bool continuing = false)
		{
			var choice = new Choice(controller)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.KEEP,
				Choices = ids,
				SourceId = source.Id,
				AfterChooseTask = onPick
			};
			if (continuing)
			{
				choice.NextChoice = controller.Choice.NextChoice;
				controller.Choice.NextChoice = choice;
			}
			else
				Generic.QueueChoice(controller, choice);
		}

		private static void OfferRocket(Controller controller, IEntity source, bool continuing = false)
		{
			List<int> targets = controller.Opponent.BoardZone
				.Where(m => !m.Untouchable && !m.ToBeDestroyed && !m.HasStealth && !m.IsImmune)
				.Select(m => m.Id).ToList();
			if (targets.Count == 0 || controller.Hero.Health <= 0 || controller.Opponent.Hero.Health <= 0)
			{
				source[RocketsRemaining] = 0;
				return;
			}
			ChooseEntity(controller, source, targets, new CustomTask((g, c, s, t, st) =>
			{
				if (t is Minion target && target.Zone == c.Opponent.BoardZone && !target.ToBeDestroyed)
					target.TakeDamage((IPlayable)s, 2);
				g.DeathProcessingAndAuraUpdate();
				if (--s[RocketsRemaining] > 0)
					OfferRocket(c, s, continuing: true);
			}), continuing);
		}

		private static Card[] RaceOffers(Game game, Controller controller, Race race) =>
			M64.DiscoverChoices(game, controller, p => p.Type == CardType.MINION && p.IsRace(race));

		private static void MoveChoiceToHand(Controller controller, IPlayable choice)
		{
			if (Generic.RemoveFromZone(controller, choice))
				Generic.AddHandPhase(controller, choice);
		}

		private static void DiscoverUndead(Game game, Controller controller, IEntity source, IPlayable beast)
		{
			Card[] offers = RaceOffers(game, controller, Race.UNDEAD);
			if (offers.Length == 0)
			{
				if (beast != null)
					MoveChoiceToHand(controller, beast);
				return;
			}
			Choice waiting = beast != null ? controller.Choice.NextChoice : null;
			if (beast != null)
				controller.Choice.NextChoice = null;
			Generic.CreateChoiceCards(controller, source, beast == null ? null : new[] { beast }, ChoiceType.GENERAL,
				ChoiceAction.KEEP, offers, new CustomTask((g, c, s, t, st) =>
				{
					var undead = (Minion)t;
					if (st.Playables?.FirstOrDefault() is Minion first)
					{
						Generic.AddEnchantmentBlock(g, Cards.FromId("DEEP_001e"), (IPlayable)s, first,
							undead.Card.ATK, undead.Card.Health);
						Generic.AddEnchantmentBlock(g, Cards.FromId("DEEP_001e"), (IPlayable)s, undead,
							first.Card.ATK, first.Card.Health);
						MoveChoiceToHand(c, first);
					}
					MoveChoiceToHand(c, undead);
				}));
			if (waiting != null)
				controller.Choice.NextChoice.NextChoice = waiting;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			var minionTarget = new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			};
			cards["CAP_406"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("CAP_406e", EntityType.CONTROLLER)
			});
			cards["CAP_406e"] = new CardDef(new Power { Trigger = BuffSummonedMinion("CAP_400t2t", "CAP_406e2") });
			cards["CAP_406e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2)) });

			cards["CATA_529"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[FelSpellsCast])
			});
			cards["CATA_610"] = new CardDef(minionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("CATA_610e", EntityType.TARGET)
			});
			cards["CATA_610e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion dead)
						SummonRandomMinion(g, c, dead, c.HandZone,
							System.Math.Min(dead.LastBoardPosition, c.BoardZone.Count));
				})
			});
			cards["CATA_979"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Spell[] spells = c.HandZone.OfType<Spell>().ToArray();
					if (spells.Length == 0)
						return;
					if (c.BoardZone.Concat(c.Opponent.BoardZone).Any(m =>
						(m.Card.Id == "CFM_670" || m.Card.Id == "CORE_CFM_670") &&
						!m.IsSilenced && !m.ToBeDestroyed && !m.Untouchable))
						SplitSpell(g, c, s, M74.RandomOf(g, spells));
					else
						ChooseEntity(c, s, spells.Select(spell => spell.Id).ToList(),
							new CustomTask((g2, c2, s2, t2, st2) => SplitSpell(g2, c2, s2, t2 as Spell)));
				})
			});

			cards["CS3_005"] = new CardDef(new Power
			{
				ComboTask = new CustomTask((g, c, s, t, st) =>
				{
					Card last = c.Opponent.PlayHistory.LastOrDefault(entry => entry.SourceController == c.Opponent.PlayerId).SourceCard;
					if (last != null)
						M85.AddToHand(c, s, last);
				})
			});
			cards["CS3_012"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("CS3_012e", EntityType.CONTROLLER)
			});
			cards["CS3_012e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, null)
				}
			});
			cards["CS3_021"] = new CardDef();
			cards["CS3_029"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("CS3_029e", EntityType.CONTROLLER)
			});
			cards["CS3_029e"] = new CardDef(new Power { Trigger = BuffSummonedMinion("CS2_101t", "CS3_029e2") });
			cards["CS3_029e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			cards["DED_001"] = new CardDef(new Power { PowerTask = new TransformTask("DED_001c", EntityType.SOURCE) });
			cards["DED_001a"] = new CardDef(new Power { PowerTask = new TransformTask("DED_001at", EntityType.SOURCE) });
			cards["DED_001b"] = new CardDef(new Power { PowerTask = new TransformTask("DED_001bt", EntityType.SOURCE) });
			cards["DED_001at"] = new CardDef();
			cards["DED_001bt"] = new CardDef();
			cards["DED_001c"] = new CardDef();

			cards["DED_007"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int shots = 1 + c.BoardZone.Count(m => m.IsRace(Race.BEAST) && !m.Untouchable && !m.ToBeDestroyed);
					for (int i = 0; i < shots; i++)
					{
						ICharacter enemy = M74.RandomOf(g, c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed)
							.Cast<ICharacter>().Append(c.Opponent.Hero).ToArray());
						enemy.TakeDamage((IPlayable)s, 2);
					}
				})
			});
			cards["DED_008"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (g.IdEntityDic.TryGetValue(c[LastDeathrattleMinion], out IPlayable last))
						M85.AddToHand(c, s, last.Card);
				})
			});
			cards["DED_501"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion minion) || minion.Zone != c.BoardZone ||
						!g.IdEntityDic.TryGetValue(c[LastSpellOnFriendlyMinion], out IPlayable last))
						return;
					var spell = (Spell)Entity.FromCard(c, last.Card);
					spell[GameTag.CREATOR] = minion.Id;
					Generic.CastSpell(c, g, spell, minion, c[LastSpellOnFriendlyMinionOption]);
				})
			});
			var hullbreaker = new CustomTask((g, c, s, t, st) =>
			{
				Spell spell = M74.RandomOf(g, c.DeckZone.OfType<Spell>().ToArray());
				if (spell == null)
					return;
				int cost = spell.Cost;
				Generic.Draw(c, spell);
				c.Hero.TakeDamage((IPlayable)s, cost);
			});
			cards["DED_505"] = new CardDef(new Power { PowerTask = hullbreaker, DeathrattleTask = hullbreaker });
			cards["DED_508"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion first = SummonRandomMinion(g, c, s, c.DeckZone);
					Minion second = SummonRandomMinion(g, c, s, c.DeckZone);
					if (first?.Zone == c.BoardZone && second?.Zone == c.BoardZone &&
						!first.Untouchable && !second.Untouchable && Generic.AttackBlock(c, first, second, true, false))
						c.NumOptionsPlayedThisTurn--;
				})
			});
			cards["DED_514"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("DED_514e", EntityType.CONTROLLER)
			});
			cards["DED_514e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.ENEMY,
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment watch && t is IPlayable played)
						{
							watch.Remove();
							M85.AddToHand(c, watch, played.Card);
						}
					})
				}
			});
			cards["DED_521"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(12, ComplexTask.DamageRandomTargets(1, EntityType.ALL_NOSOURCE, 1))
			});
			cards["DED_525"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool pending = s[RocketsRemaining] > 0;
					s[RocketsRemaining] += 5;
					if (!pending)
						OfferRocket(c, s);
				})
			});

			cards["DEEP_001"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = RaceOffers(g, c, Race.BEAST);
					if (offers.Length == 0)
						DiscoverUndead(g, c, s, null);
					else
						Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.KEEP, offers,
							new CustomTask((g2, c2, s2, t2, st2) => DiscoverUndead(g2, c2, s2, (IPlayable)t2)));
				})
			});
			cards["DEEP_001e"] = new CardDef(new Power
			{
				Enchant = Enchants.Enchants.SetAttackHealthScriptTag
			});
			cards["DEEP_009"] = new CardDef(minionTarget, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(8, EntityType.TARGET, true), new ExcavateTask())
			});
			cards["DEEP_023"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new HealTask(2, EntityType.FRIENDS)
				}
			});
			cards["DEEP_035"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.BoardZone)
						if (!minion.Untouchable && !minion.ToBeDestroyed)
							BonusMechanics.GiveRandom(g, minion, 1);
				})
			});
			cards["DEEP_037"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!MovementOfEnvyCardsGen.DeckStartedWithoutDuplicates(c))
						return;
					Card[] offers = RaceOffers(g, c, Race.ELEMENTAL);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							foreach (int id in c2.Choice.Choices)
								if (id != t2.Id)
									MoveChoiceToHand(c2, g2.IdEntityDic[id]);
						}));
				})
			});
			cards["DINO_137"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (GameTag tag in new[] { LeftHandNeighbour, RightHandNeighbour })
						if (g.IdEntityDic.TryGetValue(s[tag], out IPlayable neighbour) && neighbour.Zone == c.HandZone)
							M74.Enchant(g, s, neighbour, M74.ReduceCostOne);
				})
			});
		}

		private static void SplitSpell(Game game, Controller controller, IEntity source, Spell selected)
		{
			if (selected == null || selected.Zone != controller.HandZone)
				return;
			int cost = selected.Cost;
			Card[] pool = M64.FormatPool(game).Where(card => card.Type == CardType.SPELL &&
				card.Cost == cost && Cards.CanGenerate(card)).ToArray();
			if (pool.Length == 0 || !Generic.RemoveFromZone(controller, selected))
				return;
			controller.SetasideZone.Add(selected);
			for (int i = 0; i < 2; i++)
				M85.AddToHand(controller, source, M74.RandomOf(game, pool));
		}
	}
}
