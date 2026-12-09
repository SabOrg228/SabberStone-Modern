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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class OtherCardsGen
	{
		[System.ThreadStatic] private static bool _armorBurst;
		private const GameTag RaincallerTurn = (GameTag)90607;
		private const GameTag EggGrowth = (GameTag)90608;
		internal const GameTag CenteredShot = (GameTag)90609;
		private const GameTag AdjacentPlayTurn = (GameTag)90610;
		private const GameTag AmalgamSnapshot = (GameTag)90611;

		private static void GiveEctoplasm(Controller controller, IPlayable source, Card[] cards)
		{
			if (controller.HandZone.IsFull) return;
			IPlayable spell = Entity.FromCard(controller, Cards.FromId("CAP_805t"));
			if (!Generic.AddHandPhase(controller, spell)) return;
			foreach (Card card in cards)
			{
				Enchantment payload = Enchantment.GetInstance(controller, source, spell, Cards.FromId("CAP_805e"));
				payload.CapturedCard = card;
			}
		}

		private static void FollowTheFuse(Game g, Controller c, IPlayable source, bool spellDamage)
		{
			ICharacter[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed)
				.Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).Where(p => !p.ToBeDestroyed).ToArray();
			if (enemies.Length == 0) return;
			g.OnRandomHappened(enemies.Length > 1);
			Generic.DamageCharFunc(source, enemies[g.Random.Next(enemies.Length)], 2, spellDamage);
			IPlayable[] pirates = c.Options()
				.Where(o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD &&
					o.Source is Minion m && m.Card.IsRace(Race.PIRATE))
				.Select(o => o.Source).Distinct().ToArray();
			if (pirates.Length == 0) return;
			g.OnRandomHappened(pirates.Length > 1);
			IPlayable pirate = pirates[g.Random.Next(pirates.Length)];
			Generic.AddEnchantmentBlock(g, Cards.FromId("CAP_101e2"), source, c, pirate.Id);
		}

		private static Trigger ShadowOfDemiseTrigger(TriggerActivation activation) => new Trigger(TriggerType.SPELL_CAST_RESOLVED)
		{
			TriggerActivation = activation,
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				IPlayable shadow = s is Enchantment enchantment ? (IPlayable)enchantment.Target : (IPlayable)s;
				if (shadow.Zone != c.HandZone || !(t is Spell spell)) return;
				if (s is Enchantment old) old.Remove();
				IPlayable transformed = Generic.ChangeEntityBlock(c, shadow, spell.Card, false);
				Generic.AddEnchantmentBlock(g, Cards.FromId("RLK_567e2"), transformed, transformed);
			})
		};

		private static void AddRandomToHand(Game g, Controller c, IEntity source, IEnumerable<Card> pool)
		{
			Card[] cards = pool.Where(Cards.CanGenerate).ToArray();
			if (cards.Length == 0) return;
			g.OnRandomHappened(true);
			GoldwingMinionsCardsGen.AddToHand(c, source, cards[g.Random.Next(cards.Length)]);
		}

		private static bool StartedWithoutDuplicates(Controller c)
		{
			var ids = new HashSet<string>();
			foreach (int id in c.StartingDeckIds)
				if (c.Game.IdEntityDic.TryGetValue(id, out IPlayable card) && !ids.Add(card.Card.Id))
					return false;
			return true;
		}

		internal static void MarkAdjacentPlay(IPlayable source)
		{
			Controller c = source.Controller;
			if (source.Zone != c.HandZone) return;
			int pos = source.ZonePosition;
			foreach (int index in new[] { pos - 1, pos + 1 })
			{
				if (index < 0 || index >= c.HandZone.Count) continue;
				IPlayable neighbor = c.HandZone[index];
				SpaceSpaceCardsGen.MarkAdjacentPlay(neighbor);
				if (neighbor.Card.Id == "GDB_439" || neighbor.Card.Id == "GDB_475" || neighbor.Card.Id == "GDB_462")
					neighbor[AdjacentPlayTurn] = c.Game.Turn;
			}
		}

		internal static void ResetAdjacentPlay(IPlayable source)
		{
			SpaceSpaceCardsGen.ResetAdjacentPlay(source);
			if (source.Card.Id == "GDB_439" || source.Card.Id == "GDB_475" || source.Card.Id == "GDB_462")
				source.NativeTags.Remove(AdjacentPlayTurn);
		}

		internal static bool AdjacentCardPlayedThisTurn(IPlayable source) =>
			source[AdjacentPlayTurn] > 0 && source[AdjacentPlayTurn] == source.Game.Turn;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["CAP_805"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				Minion[] own = c.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed).ToArray();
				Minion[] opposing = c.Opponent.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed).ToArray();
				Card[] ownCards = own.Select(m => m.Card).ToArray();
				Card[] opposingCards = opposing.Select(m => m.Card).ToArray();
				foreach (Minion m in own.Concat(opposing)) m.Destroy();
				g.DeathProcessingAndAuraUpdate();
				GiveEctoplasm(c, (IPlayable)s, ownCards);
				GiveEctoplasm(c.Opponent, (IPlayable)s, opposingCards);
			}) });
			cards["CAP_805t"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (s.AppliedEnchantments == null) return;
				foreach (Enchantment payload in s.AppliedEnchantments.Where(e => e.Card.Id == "CAP_805e").ToArray())
				{
					if (c.BoardZone.IsFull) break;
					if (payload.CapturedCard == null) continue;
					var minion = (Minion)Entity.FromCard(c, payload.CapturedCard);
					Generic.SummonBlock(g, minion, -1, s);
				}
			}) });
			cards["CAP_805e"] = new CardDef(new Power());
			cards["CAP_101"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => FollowTheFuse(g, c, (IPlayable)s, true)) });
			cards["CAP_101e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment e) || !(t is Minion pirate) || pirate.Id != e.ScriptTag1) return;
						e.Remove();
						FollowTheFuse(g, c, pirate, false);
					})
				}
			});
			cards["JAIL_501"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } },
				new Power
				{
					Aura = new AdaptiveCostEffect(p => System.Math.Max(1, (System.Math.Max(0, p.Controller.RemainingMana) + 1) / 2), EffectOperator.SET),
					HandStatBase = p => System.Math.Max(1, p.Controller.RemainingMana),
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion m)) return;
						int mana;
						if (!m.NativeTags.TryGetValue(GameTag.TAG_SCRIPT_DATA_NUM_1, out mana))
						{
							mana = System.Math.Max(1, c.RemainingMana);
							m.AttackDamage = mana;
							m.Health = mana;
							m[GameTag.TAG_SCRIPT_DATA_NUM_1] = mana;
						}
						if (t is Minion target && mana > 0) Generic.DamageCharFunc(m, target, mana, false);
					})
				});
			cards["VAC_958"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.SELF,
					FastExecution = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion minion)) return;
						Minion copy = CombatCardsGen.CreateEnchantedReborn(minion);
						copy.NativeTags.Remove(GameTag.HAS_BEEN_REBORN);
						c.SetasideZone.Add(copy);
						s[AmalgamSnapshot] = copy.Id;
					})
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!g.IdEntityDic.TryGetValue(s[AmalgamSnapshot], out IPlayable copy) || copy.Zone != c.SetasideZone) return;
					c.SetasideZone.Remove(copy);
					Generic.ShuffleIntoDeck(c, s, copy);
				})
			});
			cards["CATA_130"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.MANA_SPENT)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Controller.RemainingMana == 0),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Effects.Attack_N(1).ApplyTo(s);
						Effects.Health_N(1).ApplyTo(s);
					})
				}
			});
			cards["CORE_RLK_567"] = new CardDef(new Power { Trigger = ShadowOfDemiseTrigger(TriggerActivation.HAND) });
			cards["RLK_567e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.VALEERASHADOW, EffectOperator.SET, 1) { RemoveWhenPlayed = true },
				Trigger = ShadowOfDemiseTrigger(TriggerActivation.PLAY)
			});
			cards["VAC_406"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g, c, s, t, st) =>
			{
				foreach (Minion minion in c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).Where(m => m != s).ToArray())
					Generic.AddEnchantmentBlock(g, Cards.FromId("VAC_406e"), (IPlayable)s, minion);
			}) });
			cards["VAC_406e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.CANT_ATTACK, EffectOperator.ADD, 1)),
				Trigger = new Trigger(TriggerType.TURN_START) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task }
			});
			cards["ETC_424"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || !target.HasDeathrattle) return;
					Card wrapper = Cards.FromId("ETC_424e");
					foreach (Minion neighbor in target.GetAdjacentMinions())
					{
						if (!target.IsSilenced && target.Power?.DeathrattleTask != null)
						{
							Enchantment copy = Enchantment.GetInstance(c, (IPlayable)s, neighbor, wrapper);
							copy.CapturedDeathrattleCard = target.Card;
							copy.CapturedCard = target.Card;
						}
						if (target.AppliedEnchantments == null) continue;
						foreach (Enchantment original in target.AppliedEnchantments.ToArray())
						{
							if (original.Power?.DeathrattleTask == null) continue;
							Enchantment copy = Enchantment.GetInstance(c, (IPlayable)s, neighbor, wrapper,
								original.ScriptTag1, original.ScriptTag2);
							copy.CapturedDeathrattleCard = ActivateCapturedDeathrattleTask.GetDeathrattleCard(original);
							copy.CapturedCard = original.CapturedCard ?? target.Card;
						}
					}
				}) });
			cards["ETC_424e"] = new CardDef(new Power { DeathrattleTask = ActivateCapturedDeathrattleTask.Task });
			cards["BE_204"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				Card[] abilities = OldGodCardsGen.AbilityIds("BE_013").Select(Cards.FromId).ToArray();
				Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, abilities,
					new CustomTask((g2, c2, s2, t2, st2) =>
					{
						if (!(t2 is IPlayable ability)) return;
						if (ability.Card.Id != "BE_013t3")
						{
							OldGodCardsGen.UseCthunAbility(g2, c2, ability);
							return;
						}
						var targets = c2.Opponent.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed &&
							!m.Untouchable && !m.HasStealth && !m.IsImmune && !m.CantBeTargetedBySpells).Cast<IPlayable>();
						CoreMechanics.ChooseEntities(c2, ability, targets,
							new CustomTask((g3, c3, s3, t3, st3) =>
							{
								if (t3 is ICharacter target) OldGodCardsGen.UseCthunAbility(g3, c3, (IPlayable)s3, target);
							}));
					}));
			}) });
			CardEventCounters.HoldingCards.Add("TSC_023");
			cards["TSC_023"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is ICharacter first)) return;
					bool repeat = CardEventCounters.PlayedWhileHeld((IPlayable)s,
						card => card.Type == CardType.MINION && card.IsRace(Race.NAGA));
					Generic.DamageCharFunc((IPlayable)s, first, 2, true);
					if (!repeat) return;
					g.DeathProcessingAndAuraUpdate();
					var targets = c.Opponent.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed &&
						!m.Untouchable && !m.HasStealth && !m.IsImmune && !m.CantBeTargetedBySpells).Cast<IPlayable>().ToList();
					if (!c.Opponent.Hero.IsImmune && !c.Opponent.Hero.CantBeTargetedBySpells)
						targets.Add(c.Opponent.Hero);
					CoreMechanics.ChooseEntities(c, s, targets,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is ICharacter second) Generic.DamageCharFunc((IPlayable)s2, second, 2, true);
						}));
				}) });
			cards["VAC_328"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.SELF, new Effect(GameTag.FROZEN, EffectOperator.SET, 1))
			});
			cards["DEEP_025"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					if (!c.BoardZone.IsFull) Generic.Copy(c, s, target, Zone.PLAY);
					Generic.Copy(c, s, target, Zone.DECK);
					if (!c.HandZone.IsFull) Generic.Copy(c, s, target, Zone.HAND);
				}) });
			cards["SCH_352"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion original in c.BoardZone.GetAll().ToArray())
					{
						if (c.HandZone.IsFull) break;
						IPlayable copy = Generic.Copy(c, s, original, Zone.HAND);
						Generic.AddEnchantmentBlock(g, Cards.FromId("SCH_352e"), (IPlayable)s, copy);
					}
				})
			});
			cards["SCH_352e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(1), Effects.SetMaxHealth(1), Effects.SetCost(1))
			});
			cards["GDB_851"] = new CardDef(new[] { "GDB_851a", "GDB_851b" }, new Power());
			cards["GDB_851a"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DamageRandomTargets(2, EntityType.OP_MINIONS, 2, true)
			});
			cards["GDB_851b"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target) DormantMechanics.PutToSleep(target, 2);
				}) });
			cards["AV_601"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Minion m && m.HasDeathrattle),
					SingleTask = ComplexTask.Create(new TransformCopyTask(addToStack: true),
						new CustomTask((g, c, s, t, st) =>
						{
							if (!(st.Playables.FirstOrDefault() is Minion copy)) return;
							copy.AttackDamage = 2;
							copy.Health = 2;
							Effects.Rush.ApplyTo(copy);
						}))
				}
			});
			cards["CATA_585"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_DAMAGED_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion victim)) return;
					int health = victim.Health;
					int dealt = Generic.DamageCharFunc((IPlayable)s, victim, s[GameTag.TAG_SCRIPT_DATA_NUM_1], true);
					int excess = dealt - health;
					if (excess <= 0 || c.HandZone.IsFull) return;
					IPlayable copy = Entity.FromCard(c, s.Card,
						new EntityData { { GameTag.TAG_SCRIPT_DATA_NUM_1, excess }, { GameTag.DISPLAYED_CREATOR, s.Id } });
					Generic.AddHandPhase(c, copy);
				}) });
			cards["JAIL_205"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable card in c.Opponent.HandZone.Where(p => ((Playable)p).EnteredHandTurn == g.Turn).ToArray())
							CounterAndCopyMechanics.Steal(c, card);
					})
				}
			});
			cards["AV_324"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					Minion[] others = c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll())
						.Where(m => m != target && !m.IsDead && !m.ToBeDestroyed).ToArray();
					foreach (Minion victim in others)
						Generic.AddEnchantmentBlock(g, Cards.FromId("AV_324e3"), (IPlayable)s, victim);
					if (others.Length > 0)
						Generic.AddEnchantmentBlock(g, Cards.FromId("AV_324e2"), (IPlayable)s, target, others.Length);
				}) });
			cards["AV_324e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-1)) });
			cards["AV_324e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(0)) { UseScriptTag = true } });
			cards["EDR_001"] = new CardDef(new[] { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" }, new Power
			{
				PowerTask = ComplexTask.Create(new RandomEntourageTask(), new AddStackTo(EntityType.HAND))
			});
			cards["TTN_811"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_811e") != true)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_811e"), (IPlayable)s, c);
				})
			});
			cards["TTN_811e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ARMOR)
				{
					TriggerSource = TriggerSource.HERO,
					FastExecution = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						int amount = g.CurrentEventData?.EventNumber ?? 0;
						if (amount > 0) Effects.Attack_N(amount).ApplyTo(c.Hero, true);
					})
				}
			});
			cards["ETC_355"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ARMOR)
				{
					TriggerSource = TriggerSource.HERO,
					FastExecution = true,
					// The +2 granted here must not re-trigger the effect on any copy (or on a token
					// that copies it), or the chain never ends. Every copy still answers the original
					// armor gain once, because the flag is cleared before the next handler runs.
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (_armorBurst)
							return;
						_armorBurst = true;
						try { c.Hero.GainArmor((IPlayable)s, 2); }
						finally { _armorBurst = false; }
					})
				}
			});
			cards["ETC_076"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					int attack = target.AttackDamage, health = target.Health;
					if (!Generic.ReturnToHandBlock(c, target) || c.BoardZone.IsFull) return;
					var dancer = (Minion)Entity.FromCard(c, Cards.FromId("ETC_076t"));
					dancer.AttackDamage = attack;
					dancer.Health = health;
					Generic.SummonBlock.Invoke(g, dancer, -1, s);
				}) });
			cards["ETC_076t"] = new CardDef();
			cards["DEEP_010"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.SpellCastPreviousOwnTurn ? 2 : 0),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int wave = 0; wave < 3; wave++)
					{
						foreach (Minion target in c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).ToArray())
							if (!target.ToBeDestroyed && !target.IsDead)
								Generic.DamageCharFunc.Invoke((IPlayable)s, target, 1, true);
						g.DeathProcessingAndAuraUpdate();
					}
				})
			});
			cards["JAM_031"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || c.BoardZone.IsFull) return;
					var copy = (Minion)Generic.Copy(c, s, target, Zone.PLAY, summon: false);
					Generic.AddEnchantmentBlock(g, Cards.FromId("JAM_031e"), (IPlayable)s, target);
					Generic.AddEnchantmentBlock(g, Cards.FromId("JAM_031e"), (IPlayable)s, copy);
					Generic.SummonBlock.Invoke(g, copy, -1, s);
				}) });
			cards["JAM_031e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventNumber > 0),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (((Enchantment)s).Target is Minion target) target.Destroy();
					})
				}
			});
			cards["AV_285"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int damage = Generic.SpellDamageAmount((Spell)s, 5);
					for (int i = 0; i < damage; i++)
					{
						var targets = c.Opponent.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed).ToList();
						if (targets.Count == 0) break;
						g.OnRandomHappened(true);
						targets[g.Random.Next(targets.Count)].TakeDamage((IPlayable)s, 1);
					}
					if (c.HandZone.IsFull) return;
					var copy = Entity.FromCard(c, s.Card, new EntityData { { GameTag.GHOSTLY, 1 }, { GameTag.DISPLAYED_CREATOR, s.Id } });
					if (Generic.AddHandPhase(c, copy)) g.GhostlyCards.Add(copy.Id);
				})
			});
			cards["END_025"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					Generic.DamageCharFunc.Invoke((IPlayable)s, target, 3, true);
					if (target.IsDead || target.ToBeDestroyed)
						Generic.AddEnchantmentBlock(g, Cards.FromId("END_025e"), (IPlayable)s, c);
				}) });
			cards["END_025e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.Create(new AddCardTo("END_025", EntityType.HAND), RemoveEnchantmentTask.Task)
				}
			});
			cards["VAC_402"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					var enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.IsDead && !m.ToBeDestroyed)
						.Cast<ICharacter>().ToList();
					if (!c.Opponent.Hero.ToBeDestroyed) enemies.Add(c.Opponent.Hero);
					for (int i = 0; i < 3 && enemies.Count > 0; i++)
					{
						g.OnRandomHappened(true);
						int index = g.Random.Next(enemies.Count);
						ICharacter enemy = enemies[index];
						enemies.RemoveAt(index);
						if (enemy.IsFrozen) enemy.TakeDamage((IPlayable)s, 5);
						else enemy.IsFrozen = true;
					}
				})
			});
			cards["GDB_439"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power
				{
					Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET,
						new SelfCondition(p => p[AdjacentPlayTurn] > 0 && p[AdjacentPlayTurn] == p.Game.Turn)),
					PowerTask = ComplexTask.Create(new AddEnchantmentTask("GDB_439e", EntityType.TARGET),
						new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET))
				});
			cards["GDB_439e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["GDB_475"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Effects.TauntEff.ApplyTo(t);
					Effects.Lifesteal.ApplyTo(t);
					if (s[AdjacentPlayTurn] > 0 && s[AdjacentPlayTurn] == g.Turn)
						new Effect(GameTag.REBORN, EffectOperator.SET, 1).ApplyTo(t);
				}) });
			cards["TIME_600"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.DamageCharFunc.Invoke((IPlayable)s, (ICharacter)t, s[CenteredShot] == 1 ? 5 : 3, true)) });
			cards["TTN_718"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.StartingHandWithCoin.Length == 0) return;
					g.OnRandomHappened(true);
					Generic.DrawCard(c, c.StartingHandWithCoin[g.Random.Next(c.StartingHandWithCoin.Length)]);
				})
			});
			cards["CATA_464"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable breath = Entity.FromCard(c, Cards.FromId("CATA_464t"),
						new EntityData { { GameTag.TAG_SCRIPT_DATA_NUM_1, ((Minion)s).AttackDamage }, { GameTag.DISPLAYED_CREATOR, s.Id } });
					Generic.AddHandPhase(c, breath);
				})
			});
			cards["CATA_464t"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.DamageCharFunc.Invoke((IPlayable)s, (ICharacter)t, s[GameTag.TAG_SCRIPT_DATA_NUM_1], true)) });
			cards["MAW_013"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion victim) || victim.Zone?.Type != Zone.PLAY) return;
					victim.Zone.Remove(victim);
					if (victim.AppliedEnchantments != null)
						foreach (Enchantment enchantment in victim.AppliedEnchantments.ToArray()) enchantment.Remove();
					victim[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
				}) });
			cards["MIS_709"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power
				{
					PowerTask = new DamageTask(4, EntityType.TARGET, true),
					Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET,
						new SelfCondition(p => p.Controller.LastHolySpellCastTurn == p.Game.Turn))
				});
			cards["TOY_823"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if ((c.StartingDeckRunes & 1) != 0) Effects.Lifesteal.ApplyTo(s);
					if ((c.StartingDeckRunes & 2) != 0) new Effect(GameTag.REBORN, EffectOperator.SET, 1).ApplyTo(s);
					if ((c.StartingDeckRunes & 4) != 0) Effects.Rush.ApplyTo(s);
				})
			});
			cards["VAC_532"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					OwnerCondition = (owner, attacker) => owner is Minion self && attacker is Minion adjacent &&
						System.Math.Abs(self.ZonePosition - adjacent.ZonePosition) == 1,
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)
				}
			});
			cards["DEEP_017"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						var recruit = (Minion)Entity.FromCard(c, Cards.FromId("CS2_101t"));
						Generic.AddEnchantmentBlock(g, Cards.FromId("DEEP_017e"), (IPlayable)s, recruit);
						Generic.SummonBlock.Invoke(g, recruit, -1, s);
					}
				})
			});
			cards["DEEP_017e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("HERO_11bpt") });
			cards["CATA_210"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) => s[EggGrowth]++)
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull) return;
					var whelp = (Minion)Entity.FromCard(c, Cards.FromId("CATA_210t"),
						new EntityData { { GameTag.ZONE, (int)Zone.PLAY }, { GameTag.DISPLAYED_CREATOR, s.Id } });
					Effects.Attack_N(s[EggGrowth]).ApplyTo(whelp);
					Effects.Health_N(s[EggGrowth]).ApplyTo(whelp);
					int alternating = 0;
					int position = SummonTask.GetPosition(s, SummonSide.DEATHRATTLE, 0, ref alternating);
					Generic.SummonBlock.Invoke(g, whelp, position, s);
				})
			});
			cards["CATA_210t"] = new CardDef();
			cards["MAW_001"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new AddEnchantmentTask("MAW_001e2", EntityType.TARGET) });
			cards["MAW_001e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.HERO,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventNumber > 0),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (((Enchantment)s).Target is Minion victim) victim.Destroy();
					})
				}
			});
			cards["MAW_024"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("MAW_024e3"), (IPlayable)s, c))
			});
			cards["MAW_024e3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) => Generic.Draw(g.CurrentPlayer))
				}
			});
			cards["LEG_RLK_071"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Controller enemy = c.Opponent;
					var board = enemy.BoardZone.Where(m => !m.ToBeDestroyed && !m.IsDead).ToList();
					var hand = enemy.HandZone.OfType<Minion>().ToList();
					var deck = enemy.DeckZone.OfType<Minion>().ToList();
					if (board.Count > 0) { g.OnRandomHappened(true); board[g.Random.Next(board.Count)].Destroy(); }
					if (hand.Count > 0) { g.OnRandomHappened(true); enemy.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, enemy.HandZone.Remove(hand[g.Random.Next(hand.Count)]))); }
					if (deck.Count > 0) { g.OnRandomHappened(true); enemy.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, enemy.DeckZone.Remove(deck[g.Random.Next(deck.Count)]))); }
				})
			});
			cards["WC_030"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var candidates = c.Opponent.HandZone.OfType<Minion>().ToList();
					if (candidates.Count == 0) return;
					g.OnRandomHappened(true);
					Minion eaten = candidates[g.Random.Next(candidates.Count)];
					int attack = eaten.AttackDamage, health = eaten.Health;
					c.Opponent.GraveyardZone.Add(c.Opponent.HandZone.Remove(eaten));
					Effects.Attack_N(attack).ApplyTo(s);
					Effects.Health_N(health).ApplyTo(s);
				})
			});
			cards["END_026"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SPELL_CAST_RESOLVED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventTarget is Minion),
					SingleTask = new DrawTask(1)
				}
			});
			cards["JAM_005"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_DEATHRATTLE, 0 } },
				new Power { PowerTask = new EnqueueTask(2, new ActivateDeathrattleTask(EntityType.TARGET)) });
			cards["NX2_004"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.DamageCharFunc.Invoke((IPlayable)s, (ICharacter)t,
						c.CardsPlayedThisTurn.Any(card => card.Class != CardClass.NEUTRAL && !Cards.IsClassCard(card, c.BaseClass)) ? 4 : 1, true)) });
			cards["EDR_804"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } },
				new Power { PowerTask = ComplexTask.Create(new DestroyTask(EntityType.TARGET, true), new DrawTask(3)) })
			{
				TargetingPredicate = p => p.Card.Name == "Wisp"
			};
			cards["VAC_949"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					c[GameTag.MAXRESOURCES] += 3;
					Generic.ChangeManaCrystal(c, 1, false);
				})
			});
			cards["TLC_225"] = new CardDef(new Power { DeathrattleTask = new SummonTask("TLC_249") });
			cards["WW_044"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("WW_044t", EntityType.HAND) });
			cards["BE_861"] = new CardDef(new Power { DeathrattleTask = new HealTask(3, EntityType.HERO) });
			cards["JAIL_733"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("JAIL_732", EntityType.HAND) });
			cards["BAR_916"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new DamageTask(6, EntityType.TARGET) })
			{
				TargetingAvailability = (c, card) => c.DeckZone.Count <= 10
			};
			cards["MAW_020"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsPlayedThisTurn)
			});
			cards["TTN_841"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsDrawnThisTurn),
				PowerTask = new CustomTask((g, c, s, t, st) => Effects.Attack_N(4).ApplyTo(c.Hero, true))
			});
			cards["CORE_BT_351"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) => Effects.Attack_N(1).ApplyTo(s))
				}
			});
			cards["TSC_002"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new DamageTask(1, EntityType.ENEMIES)
				}
			});
			cards["TSC_922"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					Condition = new SelfCondition(p => p.Card.Cost == 1),
					SingleTask = new AddEnchantmentTask("TSC_922e", EntityType.TARGET)
				}
			});
			cards["TSC_922e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
			cards["CATA_586"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = SelfCondition.IsNotDead,
					SingleTask = new SummonTask("CATA_586")
				},
				DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2)
			});
			cards["TOY_526"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Generic.AttackBlock(c, (ICharacter)s, c.Hero, true, false))
			});
			cards["TLC_606"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } },
				new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Minion victim)) return;
						victim.TakeDamage((IPlayable)s, 2);
						if (victim.IsDead) c.Hero.GainArmor((IPlayable)s, 5);
					})
				});
			cards["JAIL_891"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Minion victim)) return;
						Generic.DamageCharFunc.Invoke((IPlayable)s, victim, 3, true);
						if (victim.IsDead) GoldwingMinionsCardsGen.AddToHand(c, s, Cards.FromId("JAIL_732"));
					})
				});
			cards["CATA_487"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Card.Type == CardType.SPELL),
					FastExecution = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s[RaincallerTurn] == g.Turn) return;
						s[RaincallerTurn] = g.Turn;
						Effects.Attack_N(2).ApplyTo(s);
					})
				}
			});
			cards["ETC_068"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int fatigue = c.Hero.Fatigue + 1;
					int damage = Generic.DamageCharFunc.Invoke(c.Hero, c.Hero, fatigue, false);
					if (damage <= 0) return;
					Effects.Attack_N(damage).ApplyTo(s);
					Effects.Health_N(damage).ApplyTo(s);
				})
			});
			cards["LEG_CS3_031"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } },
				new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is ICharacter target)) return;
						if (target.Controller == c) target.TakeHeal((IPlayable)s, 8);
						else target.TakeDamage((IPlayable)s, 8);
					})
				});
			cards["TLC_820"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("TLC_813", EntityType.HAND) });
			cards["TLC_813"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target)
						Generic.AddEnchantmentBlock(g, Cards.FromId(target.Controller == c ? "TLC_813e" : "TLC_813e2"), (IPlayable)s, target);
				}) });
			cards["TLC_813e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });
			cards["TLC_813e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-2)) });
			cards["WW_364"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable played && played != s && !Cards.IsClassOrNeutral(played.Card, c.HeroClass))
							Generic.ChangeEntityBlock(c, (IPlayable)s, Cards.FromId("WW_364t"), false);
					})
				}
			});
			cards["WW_364t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						EmeraldDreamMechanics.DiscoverWithDarkGift(g, c, s,
							EmeraldDreamMechanics.DiscoverChoices(g, c, p => !Cards.IsClassOrNeutral(p, c.HeroClass), anyClass: true),
							(g2, c2, s2, picked, choice) =>
							{
								if (picked.Zone == c2.HandZone)
									Generic.AddEnchantmentBlock(g2, Cards.FromId("WW_364te"), (IPlayable)s2, picked);
							}, gift: false))
				}
			});
			cards["WW_364te"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });
			cards["SCH_235"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
					{
						Minion[] enemies = c.Opponent.BoardZone.Where(m => !(m is Location) && !m.IsDead && !m.ToBeDestroyed && !m.Untouchable).ToArray();
						if (enemies.Length == 0) return;
						g.OnRandomHappened(true);
						Minion victim = enemies[g.Random.Next(enemies.Length)];
						// A 0-Cost minion becomes another 0-Cost one (replay).
						if (Cards.CostMinionCards(g.FormatType).TryGetValue(System.Math.Max(0, victim.Card.Cost - 1), out IReadOnlyList<Card> pool))
							Generic.ChangeEntityBlock(victim.Controller, victim, pool[g.Random.Next(pool.Count)], true);
					}
				})
			});
			cards["DINO_412"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) => AddRandomToHand(g, c, s,
						EmeraldDreamMechanics.FormatPool(g).Where(p => p.Type == CardType.MINION && p.HasMultipleRaces)))
				}
			});
			cards["TIME_444"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => AddRandomToHand(g, c, s,
					DarkGiftCardsGen.PastPool().Where(p => p.Type == CardType.MINION && p.IsRace(Race.DEMON))))
			});
			cards["WW_824"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull || !StartedWithoutDuplicates(c)) return;
					Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(c, Cards.FromId("WW_824t")), -1, s);
				})
			});
			cards["WW_824t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						EmeraldDreamMechanics.DiscoverWithDarkGift(g, c, s,
							EmeraldDreamMechanics.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON)),
							(g2, c2, s2, picked, choice) =>
							{
								if (picked.Zone == c2.HandZone)
									Generic.AddEnchantmentBlock(g2, Cards.FromId("WW_824e"), (IPlayable)s2, picked);
							}, gift: false))
				}
			});
			cards["WW_824e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(4)) });
			cards["SW_040"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && !c.Opponent.Hero.ToBeDestroyed; i++)
						Generic.DamageCharFunc.Invoke((IPlayable)s,
							TriggersCardsGen.LowestHealthEnemy(g, c), 2, true);
				})
			});
		}
	}
}
