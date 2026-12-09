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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class AstralAutomatonCardsGen
	{
		internal sealed class DrawnWeaponAttack : IAura
		{
			private Weapon _owner;
			private int _last;
			public IPlayable Owner => _owner;

			public void Activate(IPlayable owner)
			{
				var instance = new DrawnWeaponAttack { _owner = (Weapon)owner };
				owner.OngoingEffect = instance;
				owner.Game.Auras.Add(instance);
			}

			public void Update()
			{
				int value = _owner.Controller.NumCardsDrawnThisTurn;
				_owner.AttackDamage += value - _last;
				_last = value;
			}

			public void Remove()
			{
				_owner.AttackDamage -= _last;
				_owner.OngoingEffect = null;
				_owner.Game.Auras.Remove(this);
			}

			public void Clone(IPlayable clone)
			{
				var instance = new DrawnWeaponAttack { _owner = (Weapon)clone, _last = _last };
				clone.OngoingEffect = instance;
				clone.Game.Auras.Add(instance);
			}
		}

		/// <summary>Engine-only controller tag: Astral Automatons (TTN_401) this player has summoned this game.</summary>
		internal const GameTag AstralSummoned = (GameTag)90600;

		/// <summary>AfterSummonTrigger, before the after-summon triggers: counts the Automaton and refreshes its siblings.</summary>
		internal static void OnSummoned(Game g, Minion minion)
		{
			if (minion.Card.Id != "TTN_401")
				return;
			minion.Controller[AstralSummoned]++;
			g.AuraUpdate();
		}

		/// <summary>
		/// Character.TakeDamage, after redirection and before Divine Shield and armor: damage dealt or taken changes while
		/// these minions stand on a board unsilenced (SW_446, RLK_952, EDR_480, CAP_104). There is no per-hit state, so a
		/// clone needs nothing. Doubling applies before the additions; the printed order of the two is unknown.
		/// </summary>
		internal static int ModifyDamage(IPlayable source, ICharacter target, int damage)
		{
			Game g = target.Game;
			int doubles = TitansBatchACardsGen.MinionDamageDoublings(target);
			int extra = target is Hero hero && hero.Weapon is Weapon weapon &&
				weapon.Card.Id == "ETC_078t" && !weapon.ToBeDestroyed ? 1 : 0;
			for (int i = 0; i < 2; i++)
			{
				Controller owner = i == 0 ? g.Player1 : g.Player2;
				bool ownTurn = g.CurrentPlayer == owner;
				foreach (Minion m in owner.BoardZone)
				{
					if (m.IsSilenced) continue;
					switch (m.Card.Id)
					{
						case "EDR_480" when source is Minion beast && beast.Controller == owner && beast.IsRace(Race.BEAST):
							doubles++;
							break;
						case "RLK_952" when ownTurn && target is Minion victim && victim.Controller == owner.Opponent:
							doubles++;
							break;
						case "TLC_228" when source is Minion elemental && elemental.Controller == owner && elemental.IsRace(Race.ELEMENTAL):
							extra++;
							break;
						case "CAP_104" when ownTurn && source is Minion pirate && pirate.Controller == owner && pirate.IsRace(Race.PIRATE):
							extra++;
							break;
						case "SW_446" when target is Hero:
							extra++;
							break;
						case "CATA_208" when ReferenceEquals(target, m):
							extra++;
							break;
						case "BT_733" when source is Spell && target is Minion:
							doubles++;
							break;
						case "GDB_472" when target is Minion undamagedEnemy && undamagedEnemy.Controller == owner.Opponent &&
							undamagedEnemy.Damage == 0:
							doubles++;
							break;
						case "TIME_060" when ReferenceEquals(target, m):
							doubles++;
							break;
						case "VAC_936" when ReferenceEquals(source, m) && target is Minion:
							doubles += 3;   // octuple
							break;
					}
				}
			}
			return (damage << doubles) + extra;
		}

		/// <summary>Number of unsilenced friendly minions with this card id (TOY_528, VAC_507, EDR_810 are read this way).</summary>
		internal static int CountOnBoard(Controller c, string id) =>
			c.BoardZone.Count(m => m.Card.Id == id && !m.IsSilenced);

		/// <summary>Sing-Along Buddy (TOY_528): the hero power activates twice, the mana is paid once.</summary>
		internal static int HeroPowerActivations(Controller c) =>
			(CountOnBoard(c, "TOY_528") > 0 || DeathwardenCardsGen.HeroPowerTwice(c)) ? 2 : 1;

		/// <summary>Sunsapper Lynessa (VAC_507): the controller's spells that cost (2) or less cast twice.</summary>
		internal static bool CastsTwice(Controller c, Spell spell) => spell.Cost <= 2 && CountOnBoard(c, "VAC_507") > 0;

		/// <summary>Thaddius (NX2_033): the polarity flips at the start of its owner's turns; it starts on odd cost.</summary>
		private const GameTag ThaddiusEven = (GameTag)90601;

		private static bool ThaddiusDiscounts(IPlayable card) =>
			card.Controller.BoardZone.Any(m => m.Card.Id == "NX2_033" && !m.IsSilenced &&
				(card.Card.Cost % 2 == 1) == (m[ThaddiusEven] == 0));

		private const int FelSpellSchool = 7;

		private static bool IsFelSpell(IPlayable p) => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == FelSpellSchool;

		private static bool IsDemonMinion(IPlayable p) => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DEMON);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["MAW_029"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Conditional(SelfCondition.IsWeaponEquiped,
					new AddEnchantmentTask("MAW_029e2", EntityType.WEAPON),
					ComplexTask.DrawFromDeck(1, SelfCondition.IsWeapon))
			});
			cards["MAW_029e2"] = new CardDef(new Power { Enchant = new Enchant(
				new Effect(GameTag.ATK, EffectOperator.ADD, 1),
				new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) });
			cards["FIR_777"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Conditional(new SelfCondition(p => p.Controller.HeroPowerActivationsThisTurn > 0),
					new AddEnchantmentTask("FIR_777e2", EntityType.SOURCE))
			});
			cards["FIR_777e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });
			cards["DINO_132"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 5)
				}
			});
			cards["TOY_356"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 7)
			});
			cards["SW_006"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 3)
			});
			cards["TOY_516"] = new CardDef(new Power
			{
				ComboTask = new SummonCopyTask(EntityType.SOURCE)
			});
			cards["TLC_220"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is SabberStoneCore.Model.Entities.Minion && p.Card.IsRace(Race.ELEMENTAL)),
					SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
				}
			});
			cards["SW_025"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = ComplexTask.Create(new IncludeTask(EntityType.HAND),
						new FilterStackTask(SelfCondition.IsBattlecryMinion), new RandomTask(1, EntityType.STACK),
						new AddEnchantmentTask("SW_025e", EntityType.STACK))
				}
			});
			cards["SW_025e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			cards["TOY_810"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = ComplexTask.Create(new IncludeTask(EntityType.HAND),
						new FilterStackTask(SelfCondition.IsMinion), new AddEnchantmentTask("TOY_810e", EntityType.STACK))
				}
			});
			cards["TOY_810e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["SW_454"] = new CardDef(new Power
			{
				Aura = new DrawnWeaponAttack()
			});
			cards["TTN_715"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
					GoldwingMinionsCardsGen.AddToHand(c, s,
						GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON))))
			});
			cards["RLK_914"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					GoldwingMinionsCardsGen.AddToHand(c, s,
						GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == 6)))
			});
			cards["BT_252"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } },
				new Power { PowerTask = ComplexTask.Create(new HealTask(3, EntityType.TARGET), new DiscoverTask(DiscoverType.SPELL)) });
			cards["DMF_187"] = new CardDef(new Power
			{
				PowerTask = new DiscoverTask(DiscoverType.SPELL, ComplexTask.Create(new IncludeTask(EntityType.HAND),
					new FilterStackTask(SelfCondition.IsSpell), new AddEnchantmentTask("DMF_187e", EntityType.STACK)))
			});
			cards["DMF_187e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			cards["ETC_326"] = new CardDef(new Power
			{
				PowerTask = new DiscoverTask(CardType.MINION, CardClass.INVALID,
					(GameTag.RARITY, RelaSign.EQ, (int)Rarity.LEGENDARY))
			});
			cards["DMF_107"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					OwnerCondition = (owner, source) => source == owner.Controller.Opponent &&
						owner.Controller.Hero.LastDamagedOnTurn != owner.Game.Turn,
					SingleTask = ComplexTask.Secret(new DrawTask(3))
				}
			});
			cards["VAC_960"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.BoardZone.IsFull) return;
						var pick = StrangeEnergyMinionsCardsGen.RandomOf(g,
							c.DeckZone.Where(p => p is Minion && p.Cost == 1).ToList());
						if (pick == null) return;
						c.DeckZone.Remove(pick);
						Generic.SummonBlock.Invoke(g, (Minion)pick, -1, s);
					})
				}
			});
			cards["SW_063"] = new CardDef(new Power { Aura = new Aura(AuraType.ADJACENT, new Effect(GameTag.WINDFURY, EffectOperator.ADD, 1)) });
			cards["WC_040"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(2)) { Condition = SelfCondition.IsSpell }
			});
			cards["ETC_312"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)),
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Weapon weapon && weapon == c.Hero.Weapon)
							weapon.Damage++;
					})
				}
			});
			cards["ETC_081"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HERO, Effects.Immune)
				{
					Restless = true,
					Condition = new SelfCondition(p => p.Controller == p.Game.CurrentPlayer)
				}
			});
			cards["TIME_606"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0))
				{
					Restless = true,
					Condition = new SelfCondition(p => p.Controller.HandZone.Count <= 3)
				}
			});
			cards["VAC_435"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Restless = true,
					Condition = new SelfCondition(p => p.Card.Type == CardType.SPELL &&
						p.Controller.CardsPlayedThisTurn.All(card => card.Type != CardType.SPELL))
				}
			});
			cards["JAM_014"] = new CardDef(StrangeEnergyMinionsCardsGen.FriendlyMinionIfAvailable,
				new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion)
						new TransformCopyTask().Process(g, c, t, (IPlayable)s, st);
				}) });
			cards["SCH_302"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target)) return;
					target.HasDivineShield = true;
					if (c.BoardZone.IsFull) return;
					var copy = (Minion)Generic.Copy(c, s, target, Zone.PLAY, summon: false, copyNativeTags: true);
					copy.AttackDamage = 1;
					copy.Health = 1;
					Generic.SummonBlock.Invoke(g, copy, -1, s);
				})
			});
			cards["JAIL_875e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });
			cards["JAIL_875"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						int amount = c.Hero.AttackDamage;
						GoldwingMinionsCardsGen.Discover(_ => true, only: CardClass.DRUID,
							afterPick: new CustomTask((cg, cc, cs, ct, cst) =>
							{
								if (ct != null && ct.Zone?.Type == Zone.HAND && amount > 0)
									Generic.AddEnchantmentBlock(cg, Cards.FromId("JAIL_875e"), (IPlayable)cs, ct, amount);
							})).Process(g, c, s, t, st);
					})
				}
			});
			cards["ETC_103"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var inDeck = new HashSet<string>(c.Opponent.DeckZone.Select(p => p.Card.Id));
					GoldwingMinionsCardsGen.Discover(card => card.Type == CardType.SPELL && !inDeck.Contains(card.Id),
						only: c.Opponent.HeroClass).Process(g, c, s, t, st);
				})
			});
			cards["AV_711"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Conditional(new SelfCondition(p => p.Controller.HandZone.Any(card =>
					!Cards.IsClassOrNeutral(card.Card, p.Controller.HeroClass))), new SummonCopyTask(EntityType.SOURCE))
			});
			cards["TLC_463"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int kindred = EmeraldDreamMechanics.KindredCount(c, ((IPlayable)s).Card);
					Controller owner = kindred > 0 ? c.Opponent : c;
					var hand = owner.HandZone.ToArray();
					if (hand.Length == 0) return;
					g.OnRandomHappened(hand.Length > 1);
					Generic.DiscardBlock.Invoke(owner, hand[g.Random.Next(hand.Length)]);
				})
			});
			cards["BT_021"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					new DiscoverTask(CardType.MINION, CardClass.MAGE,
						keepAllCondition: _ => !c.DeckZone.Any(p => p is Minion))
						.Process(g, c, s, t, st))
			});
			cards["RLK_025"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true),
					new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
					new FlagTask(true, GoldwingMinionsCardsGen.Discover(p => p[GameTag.COST_FROST] > 0)))
			});
			var mortician = new Power
			{
				PowerTask = ComplexTask.Conditional(new SelfCondition(p =>
					p.Controller[CombatCardsGen.LastUndeadDeathTurn] >
					p.Controller[CombatCardsGen.LastCompletedUndeadOwnerTurn]),
					GoldwingMinionsCardsGen.Discover(card => card[GameTag.COST_UNHOLY] > 0))
			};
			cards["RLK_116"] = new CardDef(mortician);
			cards["CORE_RLK_116"] = new CardDef(mortician);
			cards["TOY_028"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HERO, Effects.Attack_N(2)) { Restless = true, Condition = SelfCondition.IsMyTurn },
				Trigger = TriggerLibrary.OneTurnStealth
			});
			cards["TTN_401"] = new CardDef(new Power
			{
				Aura = new MultiAura(
					new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => Math.Max(0, p.Controller[AstralSummoned] - 1)),
					new AdaptiveEffect(GameTag.HEALTH, EffectOperator.ADD, p => Math.Max(0, p.Controller[AstralSummoned] - 1)))
			});
			cards["BT_255"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(1))
				{
					Restless = true,
					Condition = new SelfCondition(p => p.Card.Type == CardType.SPELL &&
						p.Controller.CardsPlayedThisTurn.Count(card => card.Type == CardType.SPELL) % 3 == 2)
				}
			});
			cards["CORE_CATA_001"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HERO, Effects.Immune),
				PowerTask = new AddEnchantmentTask("CORE_CATA_001e", EntityType.CONTROLLER)
			});
			cards["CORE_CATA_001e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
				{
					Condition = new SelfCondition(IsDemonMinion),
					RemoveTrigger = (TriggerType.PLAY_MINION, new SelfCondition(IsDemonMinion))
				},
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});
			cards["END_024"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					OwnerCondition = (owner, source) => source == owner.Controller.Opponent,
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						Minion[] minions = c.Opponent.BoardZone.GetAll();
						if (minions.Length == 0) return;
						int highest = minions.Max(m => m.Health);
						Minion pick = StrangeEnergyMinionsCardsGen.RandomOf(g, minions.Where(m => m.Health == highest).ToList());
						Generic.DamageCharFunc((IPlayable)s, pick, 1000000, false);
					}))
				}
			});
			cards["REV_825"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.ENEMY,
					Condition = new SelfCondition(p => p.Controller.RemainingMana == 0 && p.Cost > 0),
					SingleTask = ComplexTask.Secret(new DrawTask(2))
				}
			});
			var corpseFarm = new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int spent = c.SpendUpToCorpses(8);
					if (spent <= 0) return;
					GoldwingMinionsCardsGen.Summon(g, c, s,
						GoldwingMinionsCardsGen.RandomCard(g, card => card.Type == CardType.MINION && card.Cost == spent));
				})
			};
			cards["CORE_WW_374"] = new CardDef(corpseFarm);
			cards["WW_374"] = new CardDef(corpseFarm);
			cards["WW_044t"] = DiscardCardsGen.OnPlayOrDiscard(() => new CustomTask((g, c, s, t, st) =>
				Generic.DamageCharFunc.Invoke((IPlayable)s, TriggersCardsGen.LowestHealthEnemy(g, c), 4, true)));
			cards["WW_091"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Condition = new SelfCondition(IsFelSpell) },
				// Lifesteal is not shown on the spell in hand: AuraEffects has no spell slot for it, and an aura leaves
				// the card when it is played. The heal is taken from the damage the spell deals, as Hallazeal does.
				Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(IsFelSpell),
					FastExecution = true,
					SingleTask = ComplexTask.Create(new GetEventNumberTask(), new HealNumberTask(EntityType.HERO))
				},
				PowerTask = ComplexTask.Create(new AddCardTo("WW_044t", EntityType.HAND), new AddCardTo("WW_044t", EntityType.HAND))
			});
			cards["ETC_532"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> cast = c.PlayHistory
						.Where(h => h.SourceCard != null && h.SourceCard.Type == CardType.SPELL && h.SourceId != s.Id)
						.Select(h => h.SourceCard).GroupBy(card => card.Id).Select(group => group.First()).ToList();
					if (cast.Count == 0) return;
					g.OnRandomHappened(cast.Count > 3);
					cast.Shuffle(g.Random);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
						cast.Take(3).ToArray(), null);
				})
			});
			// SW_446, RLK_952, EDR_480 and CAP_104 change damage in ModifyDamage; they carry no Power of their own.
			cards["TOY_528"] = new CardDef();   // HeroPower.cs asks HeroPowerActivations
			cards["VAC_507"] = new CardDef();   // CastSpell.cs asks CastsTwice
			cards["NX2_033"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Restless = true, Condition = new SelfCondition(ThaddiusDiscounts) },
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						s[ThaddiusEven] = s[ThaddiusEven] == 0 ? 1 : 0;
						g.AuraUpdate();
					})
				}
			});
			cards["EDR_810"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new SummonTask("EDR_810t"), new SummonTask("EDR_810t"))
			});
			cards["SW_446"] = new CardDef();
			cards["RLK_952"] = new CardDef();
			cards["EDR_480"] = new CardDef();
			cards["CAP_104"] = new CardDef();
			cards["DMF_088"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						CardClass owner = ((IPlayable)s).Card.Class;
						Card[] pool = GoldwingMinionsCardsGen.FormatPool(g)
							.Where(card => card.Type == CardType.SPELL && card[GameTag.SECRET] == 1 && Cards.IsClassCard(card, owner))
							.ToArray();
						Card[] choices = DiscoverTask.GetChoices(new[] { pool }, 3, g.Random);
						if (choices.Length == 0) return;
						g.OnRandomHappened(true);
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST, choices, null);
					})
				}
			});
		}
	}
}
