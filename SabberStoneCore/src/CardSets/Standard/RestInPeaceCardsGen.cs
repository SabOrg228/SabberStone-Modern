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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Straightforward effects from the second half of the replay queue. Rules are taken from the
	/// pinned card text and are exercised through the public player-action path.
	/// </summary>
	internal static class RestInPeaceCardsGen
	{
		private const GameTag DurationCount = (GameTag)90934;
		private const GameTag ReplayGuard = (GameTag)90935;
		private const GameTag CapturedByKologarn = (GameTag)90936;

		private static int CountSpellSchools(Controller controller)
		{
			int mask = controller[LightOfTheNewMoonCardsGen.SpellSchoolsCast];
			int count = 0;
			while (mask != 0)
			{
				mask &= mask - 1;
				count++;
			}
			return count;
		}

		private static void Discover(Game g, Controller c, IEntity source, Func<Card, bool> filter,
			bool anyClass = false, ISimpleTask afterPick = null)
		{
			Card[] choices = M64.DiscoverChoices(g, c, filter, anyClass);
			if (choices.Length > 0)
				Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, afterPick);
		}

		private static void KeepHighestCostCards(Controller controller, int count)
		{
			HashSet<int> keep = new HashSet<int>(controller.DeckZone
				.OrderByDescending(card => card.Cost)
				.ThenBy(card => card.Id)
				.Take(count)
				.Select(card => card.Id));
			foreach (IPlayable card in controller.DeckZone.ToArray())
				if (!keep.Contains(card.Id))
					controller.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(
						controller.Game, controller.DeckZone.Remove(card)));
		}

		private sealed class SifAura : IAura
		{
			public IPlayable Owner { get; private set; }
			private int contribution;

			public void Activate(IPlayable owner)
			{
				var instance = new SifAura { Owner = owner };
				owner.OngoingEffect = instance;
				owner.Game.Auras.Add(instance);
				owner.Game.TriggerManager.AfterCastTrigger += instance.OnAfterCast;
				instance.Update();
			}

			public void Clone(IPlayable clone)
			{
				var instance=new SifAura { Owner=clone, contribution=contribution };
				clone.OngoingEffect=instance;clone.Game.Auras.Add(instance);
				clone.Game.TriggerManager.AfterCastTrigger+=instance.OnAfterCast;
			}

			public void Update()
			{
				if (Owner is Minion minion)
				{
					int next=1+CountSpellSchools(minion.Controller);
					minion.SpellPower+=next-contribution;
					contribution=next;
				}
			}

			public void Remove()
			{
				if (Owner == null) return;
				Owner.Game.TriggerManager.AfterCastTrigger -= OnAfterCast;
				Owner.Game.Auras.Remove(this);
				if (Owner.OngoingEffect == this)
					Owner.OngoingEffect = null;
			}

			private void OnAfterCast(IEntity sender)
			{
				if (sender?.Controller == Owner?.Controller)
					Update();
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["VAC_457"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller player in new[] { c, c.Opponent })
					{
						var dead = player.GraveyardZone.Where(p => p.Card.Type == CardType.MINION && p.ToBeDestroyed).ToArray();
						if (dead.Length == 0 || player.BoardZone.IsFull) continue;
						int highest = dead.Max(p => p.Card.Cost);
						var chosen = M74.RandomOf(g, dead.Where(p => p.Card.Cost == highest).ToList());
						GoldwingMinionsCardsGen.Summon(g, player, s, chosen.Card);
					}
				})
			});
			// [GDB_462] Orbital Satellite discovers Draenei from the full format pool.
			cards["GDB_462"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    bool again=OtherCardsGen.AdjacentCardPlayedThisTurn((IPlayable)s);
                    Discover(g,c,s,card=>card.Type==CardType.MINION && card.IsRace(Race.DRAENEI),
                        afterPick:again ? new CustomTask((g2,c2,s2,t2,st2)=>
                            Discover(g2,c2,s2,card=>card.Type==CardType.MINION && card.IsRace(Race.DRAENEI))) : null);
                })
			});

			// [GDB_477] The 8 Hands From Beyond leaves only the eight highest-cost cards in each deck.
			cards["GDB_477"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					KeepHighestCostCards(c, 8);
					KeepHighestCostCards(c.Opponent, 8);
				})
			});

			// [GDB_331] Splitting Spacerock - its deathrattle is a two-step token chain.
			cards["GDB_331"] = new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("GDB_331t1", 2)
			});
			cards["GDB_331t1"] = new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("GDB_331t2", 2)
			});
			cards["GDB_331t2"] = new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("GDB_331t3", 2)
			});
			cards["GDB_331t3"] = new CardDef();

			// [GDB_875] Spacerock Collector - the controller enchantment removes its
			// discount after the next Combo card is played.
			cards["GDB_875"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("GDB_875e", EntityType.CONTROLLER)
			});
			cards["GDB_875e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = SelfCondition.IsComboCard,
				},
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource=TriggerSource.FRIENDLY,
                    Condition=SelfCondition.IsComboCard,
                    SingleTask=RemoveEnchantmentTask.Task
                }
			});

			// [MIS_911] Gibbering Reject - after the friendly hero attacks, summon
			// another copy of this minion.
			cards["MIS_911"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new SummonTask("MIS_911")
				}
			});

			// [SW_064] Northshire Farmer - copy the selected friendly Beast three
			// times, then set each copy's stats to 3/3 in the deck.
			cards["SW_064"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new CopyTask(EntityType.TARGET, Zone.DECK, 3, addToStack: true),
					new AddEnchantmentTask("SW_064e", EntityType.STACK))
			})
			{
				TargetingPredicate = target => target is Minion minion && minion.IsRace(Race.BEAST)
			};
			cards["SW_064e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(3), Effects.SetMaxHealth(3))
			});

			// [REV_314] Topior the Shrubbagazzor - Battlecry: for the rest of the game, after
			// you cast a Nature spell, summon a 3/3 Whelp with Rush. The trigger is placed on
			// the controller so it survives Topior leaving and re-entering the board.
			cards["REV_314"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("REV_314e", EntityType.CONTROLLER)
			});
			cards["REV_314e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t?.Card?.Type == CardType.SPELL &&
							t.Card[GameTag.SPELL_SCHOOL] == M69.NatureSpellSchool)
							new SummonTask("REV_314t").Process(g, c, s, t, st);
					})
				}
			});

			// [RLK_830] Flesh Behemoth - draw an Undead and summon a copy of it.
			cards["RLK_830"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.UNDEAD));
					if (drawn != null)
						GoldwingMinionsCardsGen.Summon(g, c, s, drawn.Card);
				})
			});

			// [TOY_896] Origami Dragon - Divine Shield, Lifesteal. Swap stats with another minion.
			cards["TOY_896"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_NONSELF_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion source) || !(t is Minion target) || source == target)
						return;
					int sourceAttack = source.AttackDamage;
					int sourceHealth = source.Health;
					int targetAttack = target.AttackDamage;
					int targetHealth = target.Health;
					int sourceAuraAttack = source.AuraEffects?.ATK ?? 0;
					int sourceAuraHealth = source.AuraEffects?.Health ?? 0;
					int targetAuraAttack = target.AuraEffects?.ATK ?? 0;
					int targetAuraHealth = target.AuraEffects?.Health ?? 0;
					// SET the current effective values while leaving unrelated keyword auras in place.
					// Health is intentionally reset to undamaged after the swap, as in the native effect.
					source.AttackDamage = Math.Max(0, targetAttack - sourceAuraAttack);
					source.BaseHealth = Math.Max(1, targetHealth - sourceAuraHealth);
					source.Damage = 0;
					target.AttackDamage = Math.Max(0, sourceAttack - targetAuraAttack);
					target.BaseHealth = Math.Max(1, sourceHealth - targetAuraHealth);
					target.Damage = 0;
				})
			});

			// [TSC_085] Cutlass Courier - after your hero attacks, draw a Pirate.
			cards["TSC_085"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.PIRATE)))
				}
			});

			// [VAC_447] Dread Deserter - created minions have Charge.
			cards["VAC_447"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion minion && CardEventCounters.DidNotStartInDeck(minion))
					{
						minion[GameTag.CHARGE] = 1;
						minion.IsExhausted = false;
					}
				})
			});

			// [WON_140] Future Emissary - reduce Dragons in hand by one and give them +1/+1.
			cards["WON_140"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable dragon in c.HandZone.GetAll().Where(p => p.Card.IsRace(Race.DRAGON)).ToArray())
						M74.Enchant(g, s, dragon, "WON_140e");
				})
			});
			cards["WON_140e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.ReduceCost(1))
			});

			// [WORK_022] Give the hero +3 Attack and let its attacks damage adjacent minions this turn.
			cards["WORK_022"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("WORK_022e", EntityType.HERO)
			});
			cards["WORK_022e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true },
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					OwnerCondition = (owner, sender) =>
						owner is Enchantment enchantment &&
						ReferenceEquals(owner.Game.CurrentEventData?.EventSource, enchantment.Target),
					Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
					SingleTask = ComplexTask.Create(
						new IncludeAdjacentTask(EntityType.EVENT_TARGET),
						new GetGameTagTask(GameTag.ATK, EntityType.TARGET),
						new DamageNumberTask(EntityType.STACK))
				}
			});

			// [WW_351] Cattle Rustler - draw a Beast and reduce its Cost by three.
			cards["WW_351"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.BEAST));
					M74.Enchant(g, s, drawn, "WW_351e");
				})
			});
			cards["WW_351e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });

			// [YOG_508] Twilight Torrent - heal a friendly character or damage an enemy character.
			cards["YOG_508"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is ICharacter character))
						return;
					if (character.Controller == c)
						new HealTask(6, EntityType.TARGET).Process(g, c, s, t, st);
					else
						new DamageTask(3, EntityType.TARGET, true).Process(g, c, s, t, st);
				})
			});

			// [TLC_232] Ravenous Flock summons three Hatchlings at the next turn start.
			cards["TLC_232"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("TLC_232e", EntityType.CONTROLLER)
			});
			cards["TLC_232e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					RemoveAfterTriggered = true,
					SingleTask = new SummonTask("TLC_237t", 3)
				}
			});

			// [TLC_466] Story of Lakkari discards once and fills the board for three turns.
			// The objective card remains in the secret zone until its controller enchantment
			// is removed on the third tick.
			cards["TLC_466"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_466"), (IPlayable)s, c, 3)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment story))
							return;
						IPlayable[] hand = c.HandZone.ToArray();
						if (hand.Length > 0)
						{
							g.OnRandomHappened(hand.Length > 1);
							Generic.DiscardBlock.Invoke(c, hand[g.Random.Next(hand.Length)]);
						}
						while (!c.BoardZone.IsFull)
							GoldwingMinionsCardsGen.Summon(g, c, story, Cards.FromId("UNG_829t3"));
						int remaining = --story[GameTag.TAG_SCRIPT_DATA_NUM_1];
						ObjectiveMechanics.Counted(story);
						if (remaining <= 0)
							RemoveEnchantmentTask.Task.Process(g, c, story, null, st);
					})
				}
			});

			// [TLC_821] Wilted Shadow attacks the healed enemy immediately.
			cards["TLC_821"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HEAL)
				{
					TriggerSource = TriggerSource.ALL,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion shadow) || shadow.Zone != c.BoardZone || shadow.ToBeDestroyed ||
							g.CurrentEventData?.EventSource?.Controller != c ||
							!(g.CurrentEventData?.EventTarget is ICharacter healed) || healed.Controller == c)
							return;
						Generic.AttackBlock.Invoke(c, shadow, healed, true, false);
					})
				}
			});

			// [TLC_836] Niri doubles one-cost minions and repeats one-cost spells.
			cards["TLC_836"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_PLAY_MINION)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (!(t is Minion played) || played.Card.Cost != 1 || played == s)
								return;
							Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_836e"), (IPlayable)s, played);
						})
					},
					new Trigger(TriggerType.AFTER_CAST)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (s[ReplayGuard] != 0 || !(t is Spell cast) || cast.Card.Cost != 1)
								return;
							s[ReplayGuard] = 1;
							ICharacter target = g.CurrentEventData?.EventTarget as ICharacter;
							if (cast.Card.MustHaveTargetToPlay && target == null)
								target = cast.GetRandomValidTarget();
							Spell copy = Entity.FromCard(c, cast.Card) as Spell;
							if (copy != null)
								Generic.CastSpell.Invoke(c, g, copy, target, cast.LastCastChoice);
							s[ReplayGuard] = 0;
						})
					})
			});
			cards["TLC_836e"] = new CardDef(new Power
			{
				Enchant = new Enchant(ATK.Effect(EffectOperator.MUL, 2), Health.Effect(EffectOperator.MUL, 2))
			});

			// Crafter's Aura ticks three times, including turns when the board has no room.
            cards["TOY_808"] = new CardDef(new Power
            {
                PowerTask=new CustomTask((g,c,s,t,st)=>
                {
                    ((IPlayable)s).ActivatedTrigger?.Remove();
                    Generic.AddEnchantmentBlock(g,Cards.FromId("TOY_808"),(IPlayable)s,c,3);
                }),
                Trigger=new Trigger(TriggerType.TURN_END)
                {
                    SingleTask=new CustomTask((g,c,s,t,st)=>
                    {
                        if(!(s is Enchantment carrier)) return;
                        if(!c.BoardZone.IsFull)
                        {
                            Card minion=GoldwingMinionsCardsGen.RandomCard(g,p=>p.Type==CardType.MINION && p.Cost==6);
                            if(minion!=null) GoldwingMinionsCardsGen.Summon(g,c,s,minion);
                        }
                        carrier[GameTag.TAG_SCRIPT_DATA_NUM_1]--;
                        ObjectiveMechanics.Counted(carrier);
                        if(carrier[GameTag.TAG_SCRIPT_DATA_NUM_1]<=0) RemoveEnchantmentTask.Task.Process(g,c,carrier,null);
                    })
                }
            });

            // [TTN_071] Sif gains spell damage from each distinct school cast this game.
			cards["TTN_071"] = new CardDef(new Power
			{
				Aura = new SifAura()
			});

			// [TTN_330] Kologarn steals the attacked minion until its deathrattle returns it.
			cards["TTN_330"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion kologarn) || !(g.CurrentEventData?.EventTarget is Minion victim) ||
							victim.Controller != c.Opponent || victim.Zone?.Type != Zone.PLAY)
							return;
						// Remove board effects while their owner still belongs to the original controller.
						victim.Zone.Remove(victim);
						g.AuraUpdate();
						victim.Reset();
						victim.Controller = c;
						victim[GameTag.CONTROLLER] = c.PlayerId;
						Generic.AddHandPhase.Invoke(c, victim);
						victim[CapturedByKologarn] = kologarn.Id;
					})
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion kologarn))
						return;
					foreach (IPlayable card in c.HandZone
						.Where(p => p[CapturedByKologarn] == kologarn.Id)
						.ToArray())
					{
						c.HandZone.Remove(card);
						card.Controller = c.Opponent;
						card[GameTag.CONTROLLER] = c.Opponent.PlayerId;
						Generic.AddHandPhase.Invoke(c.Opponent, card);
					}
				})
			});

			// [TTN_732] Invent-o-matic gives the host an additional +1/+1 when magnetized.
			cards["TTN_732"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion inventor) || !(t is Minion magnetic) || magnetic == inventor ||
							magnetic.Zone?.Type != Zone.SETASIDE || magnetic[CardSets.Standard.UnfortunateSoulCardsGen.MagnetizedTo] == 0 ||
							!g.IdEntityDic.TryGetValue(magnetic[CardSets.Standard.UnfortunateSoulCardsGen.MagnetizedTo], out IPlayable target) ||
							!(target is Minion host) || host.Zone?.Type != Zone.PLAY)
							return;
						Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_732e"), inventor, host);
					})
				}
			});
			cards["TTN_732e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1))
			});

			// [TTN_745] Grace of the Highfather discovers cards at its overheal amount.
			cards["TTN_745"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int missingHealth = Math.Max(0, c.Hero.Damage);
					int overheal = Math.Max(0, 8 - Math.Min(8, missingHealth));
					new HealTask(8, EntityType.HERO).Process(g, c, s, t, st);
					Discover(g, c, s, card => card.Cost == overheal);
				})
			});

			// [VAC_432] Resort Valet discovers from the newest format set.
			cards["VAC_432"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Discover(g, c, s, card => card.Set == CardSet.BE))
			});

			// [BT_352] Satyr Overseer - after your hero attacks, summon a Satyr.
			cards["BT_352"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new SummonTask("BT_352t")
				}
			});

			// [BT_496] Furious Felfin - if your hero attacked this turn, gain +1 Attack and Rush.
			cards["BT_496"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.NumAttacksThisTurn > 0)
						M74.Enchant(g, s, s, "BT_496e");
				})
			});
			cards["BT_496e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Rush)
			});

			// Wrathspike Brute shares its trigger and living-target rules with the Core printing.
			cards["BT_510"] = cards["CORE_BT_510"];

			// [CATA_552] Ebonscale Scout - while held, playing a Dragon transforms this
			// card into the 8/8 Dragon version; its Battlecry deals damage equal to Attack.
			M69.HoldingCards.Add("CATA_552");
			cards["CATA_552"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is IPlayable card && card.Zone == c.HandZone &&
							M69.PlayedWhileHeld(card, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON)))
						{
							new ChangeEntityTask("CATA_552t", EntityType.SOURCE).Process(g, c, card, t, st);
							// Both forms are minions, so ChangeEntityBlock preserves the entity and its
							// modified-stat slots. Set the transformed form's printed 8/8 stats explicitly.
							if (c.HandZone.GetAll().FirstOrDefault(p => p.Id == card.Id) is Minion transformed)
							{
								transformed.AttackDamage = 8;
								transformed.BaseHealth = 8;
								transformed.Damage = 0;
							}
						}
					})
				},
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion source && t is ICharacter target)
						Generic.DamageCharFunc.Invoke(source, target, source.AttackDamage, false);
				})
			});
			cards["CATA_552t"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion source && t is ICharacter target)
						Generic.DamageCharFunc.Invoke(source, target, source.AttackDamage, false);
				})
			});
		}
	}
}



