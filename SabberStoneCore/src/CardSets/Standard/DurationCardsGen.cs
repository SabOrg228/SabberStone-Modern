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
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Effects with delayed or limited duration. Spells that last for a set number of turns use
	/// a controller enchantment to carry the counter across clones. Objectives instead stay in the
	/// Secret Zone with QUEST_PROGRESS until their final step, then move to the Graveyard.
	/// </summary>
	internal static class DurationCardsGen
	{
		/// <summary>Last turn number the counter was advanced (a doubled TURN_END, Drakkari Enchanter, counts once).</summary>
		internal const GameTag LastTick = (GameTag)90604;
		/// <summary>Controller tag: number of active Sandfury Auras (the minions' end of turn effects trigger twice).</summary>
		internal const GameTag SandfuryAura = (GameTag)90605;
		/// <summary>A seedling in hand: own turn ends counted so far.</summary>
		internal const GameTag BlossomCount = (GameTag)90606;

		private static readonly string[] ObjectiveIds =
		{
			"AV_660", "END_011", "JAIL_327", "TIME_700", "CATA_480", "AV_268", "BE_726"
		};

		internal static Card[] ObjectiveCards()
		{
			var cards = new Card[ObjectiveIds.Length];
			for (int i = 0; i < cards.Length; i++)
				cards[i] = new Card(ObjectiveIds[i] + "_objective", -(90604 + i), new[]
				{
					new Tag(GameTag.CARDNAME, ObjectiveIds[i] + "_objective"), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
				}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]);
			return cards;
		}

		/// <summary>Sandfury Aura: the end of turn effects of the controller's minions run twice (Trigger.Process).</summary>
		internal static bool MinionsEndTurnTwice(IPlayable owner) =>
			owner is Minion && owner.Controller[SandfuryAura] > 0;

		// ---------------- counters ----------------

		/// <summary>Starts a counter: the enchantment goes on the controller, TAG_SCRIPT_DATA_NUM_1 = turns left.</summary>
		private static ISimpleTask Start(string enchantment, int turns) => new CustomTask((g, c, s, t, st) =>
			Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, c, turns));

		/// <summary>One counted step: the effect runs, the counter moves once per turn and removes itself at zero.</summary>
		internal static ISimpleTask Counted(Action<Game, Controller, Enchantment> effect) =>
			new CustomTask((g, c, s, t, st) =>
			{
				var e = (Enchantment)s;
				bool counts = e[LastTick] != g.Turn;
				effect(g, c, e);
				if (!counts)
					return;
				e[LastTick] = g.Turn;
				if (--e[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
					e.Remove();
			});

		internal static Power Objective(TriggerType type, Action<Game, Controller, Enchantment> effect) => new Power
		{
			Trigger = new Trigger(type) { SingleTask = Counted(effect) }
		};

		/// <summary>An enchantment that ticks at the end of the opponent's turns.</summary>
		private static Trigger OpponentTurnEnd(Action<Game, Controller, Enchantment> effect) =>
			new Trigger(TriggerType.TURN_END)
			{
				EitherTurn = true,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (g.CurrentPlayer != c)
						effect(g, c, (Enchantment)s);
				})
			};

		private static CardDef Spell(ISimpleTask start) => new CardDef(new Power { PowerTask = start });

		private static CardDef Lasts(string enchantment, int turns) => Spell(Start(enchantment, turns));

		private static void Summon(Game g, Controller c, IEntity source, string id) =>
			M63.Summon(g, c, source, Cards.FromId(id));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [AV_660] Iceblood Garrison - At the end of your turn, deal $1 damage to all minions. Lasts 3 turns.
			// The damage belongs to the spell (Spell Damage applies).
			cards["AV_660"] = Lasts("AV_660_objective", 3);
			cards["AV_660_objective"] = new CardDef(Objective(TriggerType.TURN_END, (g, c, e) =>
			{
				IPlayable source = e.Creator ?? e;
				foreach (Minion m in c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).ToArray())
					if (!m.ToBeDestroyed)
						Generic.DamageCharFunc.Invoke(source, m, 1, true);
			}));

			// [LEG_TTN_908] Crusader Aura - Whenever a friendly minion attacks, give it +2/+1. Lasts 3 turns.
			cards["LEG_TTN_908"] = Lasts("TTN_908e", 3);
			cards["TTN_908e"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.ATTACK)
					{
						TriggerSource = TriggerSource.MINIONS,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (t != null)
								Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_908e2"), (IPlayable)s, t);
						})
					},
					new Trigger(TriggerType.TURN_END) { SingleTask = Counted((g, c, e) => { }) })
			});
			cards["TTN_908e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [END_011] Acceleration Aura - At the start of your turn, gain a temporary Mana Crystal. Lasts 3 turns.
			cards["END_011"] = Lasts("END_011_objective", 3);
			cards["END_011_objective"] = new CardDef(Objective(TriggerType.TURN_START, (g, c, e) => Generic.AddTempMana(c, 1)));

			// [REV_960] Ashen Elemental - Battlecry: Whenever your opponent draws a card next turn, they take 2 damage.
			// The enchantment sits on the opponent but belongs to its creator (FP1_030e); it outlives the minion.
			cards["REV_960"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("REV_960e"), (IPlayable)s, c.Opponent))
			});
			cards["REV_960e"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.DRAW)
					{
						TriggerSource = TriggerSource.ENEMY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (g.CurrentPlayer != c)
								Generic.DamageCharFunc.Invoke((IPlayable)s, c.Opponent.Hero, 2, false);
						})
					},
					OpponentTurnEnd((g, c, e) => e.Remove()))
			});

			// [GDB_874] Astrobiologist - Battlecry: At the start of your next turn, Discover a spell.
			cards["GDB_874"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("GDB_874e"), (IPlayable)s, c))
			});
			cards["GDB_874e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						M.DiscoverWithDarkGift(g, c, s, M.DiscoverChoices(g, c, card => card.Type == CardType.SPELL), null, false);
						((Enchantment)s).Remove();
					})
				}
			});

			// [TTN_930] Frost Lotus Seedling - Draw 1 card. Gain 5 Armor. (Blossoms in 3 turns.)
			cards["TTN_930"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new DrawTask(1), new ArmorTask(5)),
				Trigger = Blossom("TTN_930t", 3)
			});
			cards["TTN_930t"] = new CardDef(new Power { PowerTask = ComplexTask.Create(new DrawTask(2), new ArmorTask(10)) });

			// [TTN_950] Forest Seedlings - Summon two 1/1 Saplings. (Blossoms in 2 turns.)
			cards["TTN_950"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("TTN_950t", 2),
				Trigger = Blossom("TTN_950t3", 2)
			});
			cards["TTN_950t"] = new CardDef();
			cards["TTN_950t2"] = new CardDef();
			cards["TTN_950t3"] = new CardDef(new Power { PowerTask = new SummonTask("TTN_950t2", 2) });

			// [WORK_026] Burndown - Draw 3 cards and light them on fire. In 3 turns, any still in hand are destroyed!
			cards["WORK_026"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (drawn != null && drawn.Zone is HandZone)
							Generic.AddEnchantmentBlock(g, Cards.FromId("WORK_026e3"), (IPlayable)s, drawn, 3);
					}
				})
			});
			cards["WORK_026e"] = new CardDef();
			cards["WORK_026e2"] = new CardDef();
			cards["WORK_026e3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var e = (Enchantment)s;
						if (!(e.Target is IPlayable card) || card.Zone != c.HandZone)
						{
							e.Remove();
							return;
						}
						if (e[LastTick] == g.Turn)
							return;
						e[LastTick] = g.Turn;
						if (--e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						e.Remove();
						Generic.RemoveFromZone(c, card);
						c.SetasideZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, card));
					})
				}
			});

			// [FIR_902] Sigil of Cinder - At the start of your next turn, deal $6 damage randomly split among all enemies.
			cards["FIR_902"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < 6; i++)
						{
							ICharacter[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.ToBeDestroyed)
								.Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray();
							g.OnRandomHappened(enemies.Length > 1);
							Generic.DamageCharFunc.Invoke((IPlayable)s, enemies[g.Random.Next(enemies.Length)], 1, false);
						}
					}),
					RemoveAfterTriggered = true
				}
			});

			// [VAC_508] Trail Mix - Gain 2 Mana Crystals next turn only.
			cards["VAC_508"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("VAC_508e"), (IPlayable)s, c))
			});
			cards["VAC_508e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Generic.AddTempMana(c, 2);
						((Enchantment)s).Remove();
					})
				}
			});

			// [JAIL_327] Reinforcement Aura - At the end of your turn, summon a minion from your deck that costs (2) or less.
			cards["JAIL_327"] = Lasts("JAIL_327_objective", 3);
			cards["JAIL_327_objective"] = new CardDef(Objective(TriggerType.TURN_END, (g, c, e) =>
			{
				List<Minion> pool = c.DeckZone.OfType<Minion>().Where(m => m.Cost <= 2).ToList();
				Minion pick = pool.Count == 0 || c.BoardZone.IsFull ? null : M74.RandomOf(g, pool);
				if (pick == null)
					return;
				Generic.RemoveFromZone(c, pick);
				Generic.SummonBlock.Invoke(g, pick, -1, e);
			}));

			// [TIME_700] Chronological Aura - At the end of your turn, summon a 3/5 Dragon with Taunt. Lasts 3 turns.
			cards["TIME_700"] = Lasts("TIME_700_objective", 3);
			cards["TIME_700_objective"] = new CardDef(Objective(TriggerType.TURN_END, (g, c, e) => Summon(g, c, e, "TIME_700t")));
			cards["TIME_700t"] = new CardDef();

			// [AV_661] Field of Strife - Your minions have +1 Attack. Lasts 3 turns.
			cards["AV_661"] = Lasts("AV_661e2", 3);
			cards["AV_661e2"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1)),
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Counted((g, c, e) => { }) }
			});

			// [CATA_480] Sandfury Aura - Your minions' end of turn effects trigger twice. Lasts 3 turns.
			cards["CATA_480"] = Spell(new CustomTask((g, c, s, t, st) =>
			{
				c[SandfuryAura]++;
				Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_480_objective"), (IPlayable)s, c, 3);
			}));
			cards["CATA_480_objective"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var e = (Enchantment)s;
						if (e[LastTick] == g.Turn)
							return;
						e[LastTick] = g.Turn;
						if (--e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						c[SandfuryAura]--;
						e.Remove();
					})
				}
			});

			// [TTN_851] Resistance Aura - Your opponent's spells cost (1) more. Lasts 2 enemy turns.
			cards["TTN_851"] = Lasts("TTN_851e", 2);
			cards["TTN_851e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(1)) { Condition = SelfCondition.IsSpell },
				Trigger = OpponentTurnEnd((g, c, e) =>
				{
					if (e[LastTick] == g.Turn)
						return;
					e[LastTick] = g.Turn;
					if (--e[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
						e.Remove();
				})
			});

			// [AV_268] Wildpaw Cavern - At the end of your turn, summon a 3/4 Elemental that Freezes. Lasts 3 turns.
			cards["AV_268"] = Lasts("AV_268_objective", 3);
			cards["AV_268_objective"] = new CardDef(Objective(TriggerType.TURN_END, (g, c, e) => Summon(g, c, e, "AV_257t")));
			cards["AV_257t"] = new CardDef();

			// [BE_726] Ritual of C'Thun - In 2 turns, choose a C'Thun ability to trigger.
			cards["BE_726"] = Lasts("BE_726_objective", 2);
			cards["BE_726_objective"] = new CardDef(Objective(TriggerType.TURN_START, (g, c, e) =>
			{
				if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 1)
					return;
				RitualCardsGen.Completed(c);
				Card[] abilities = OldGodCardsGen.AbilityIds("BE_013").Select(Cards.FromId).ToArray();
				Generic.CreateChoiceCards.Invoke(c, e, null, ChoiceType.GENERAL, ChoiceAction.STACK, abilities,
					new CustomTask((g2, c2, s2, t2, st2) =>
					{
						if (t2 is IPlayable picked)
							OldGodCardsGen.UseCthunAbility(g2, c2, picked);
					}));
			}));

			// [RLK_527] Timewarden - Battlecry: Until the end of your next turn, Dragons you summon gain Taunt and Divine Shield.
			cards["RLK_527"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("RLK_527e2"), (IPlayable)s, c, 2))
			});
			cards["RLK_527e2"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_SUMMON)
					{
						TriggerSource = TriggerSource.MINIONS,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							// the Timewarden itself is summoned before its battlecry gives the enchantment
							if (t is Minion dragon && dragon.Card.IsRace(Race.DRAGON) && dragon != ((Enchantment)s).Creator)
							{
								dragon.HasTaunt = true;
								dragon.HasDivineShield = true;
							}
						})
					},
					new Trigger(TriggerType.TURN_END) { SingleTask = Counted((g, c, e) => { }) })
			});

			// [TTN_744] Frozen Over - Both players draw 2 cards. Your opponent can not play them next turn.
			cards["TTN_744"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.Draw(c);
					Generic.Draw(c);
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = Generic.Draw(c.Opponent);
						if (drawn != null && drawn.Zone is HandZone)
							drawn[M.DistractedUntilTurn] = g.Turn + 1;
					}
				})
			});
			cards["TTN_744e1"] = new CardDef();
		}

		/// <summary>A card that blossoms into <paramref name="form"/> after <paramref name="turns"/> of your turn ends in hand.</summary>
		private static Trigger Blossom(string form, int turns) => new Trigger(TriggerType.TURN_END)
		{
			TriggerActivation = TriggerActivation.HAND,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				// own counter: TAG_SCRIPT_DATA_NUM_1 of the card already carries the countdown number
				if (++s[BlossomCount] >= turns)
					Generic.ChangeEntityBlock.Invoke(c, (IPlayable)s, Cards.FromId(form), false);
			})
		};
	}
}
