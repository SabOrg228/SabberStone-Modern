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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M65 = SabberStoneCore.CardSets.Standard.BonusMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M81 = SabberStoneCore.CardSets.Standard.DurationCardsGen;
using C83 = SabberStoneCore.CardSets.Standard.LightOfTheNewMoonCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// simple compositions of the BE set. Every card is built from tasks,
	/// Triggers and helpers of earlier updates; the rules come from the snapshot text and the recorded games.
	/// </summary>
	internal static class SimpleCardsGen
	{
		private const int NatureSchool = 4, HolySchool = 5, ShadowSchool = 6;

		private static readonly Dictionary<PlayReq, int> MinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		// one instance: CastRandomSpellTask caches its pool by the condition delegate and the format
		private static readonly Func<Card, bool> ThreeCostSpell =
			p => p.Cost == 3 && p.Collectible && !p.IsQuest && Cards.CanGenerate(p);

		/// <summary>The Oathbinder's Aura counter: an enchantment on the controller (the pattern of ), loaded with the metadata.</summary>
		internal static Card[] ObjectiveCards() => new[]
		{
			new Card("BE_146_objective", -90710, new[]
			{
				new Tag(GameTag.CARDNAME, "BE_146_objective"), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0])
		};

		private static bool Alive(ICharacter ch) => ch != null && !ch.ToBeDestroyed && ch.Health > 0;

		private static int SpellCostForCast(Spell spell) =>
			spell[C83.ManualSpellInProgress] != 0 ? spell.PlayedCost : spell.Cost;

		private static int Hit(IEntity source, ICharacter target, int amount, bool spellDamage = true) =>
			Generic.DamageCharFunc.Invoke((IPlayable)source, target, amount, spellDamage);

		/// <summary>Living, touchable enemy minions and the enemy hero.</summary>
		private static List<ICharacter> Enemies(Controller c) =>
			M74.Row(c.Opponent).Where(m => !m.Untouchable && Alive(m)).Cast<ICharacter>()
				.Append(c.Opponent.Hero).Where(Alive).ToList();

		/// <summary>A minion summoned to the right; null when there is no card, no room or it did not stay.</summary>
		private static Minion SummonMinion(Game g, Controller c, IEntity source, Card card)
		{
			if (card == null || c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, card, new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion.Zone?.Type == Zone.PLAY ? minion : null;
		}

		private static Card RandomMinion(Game g, Func<Card, bool> filter) =>
			M63.RandomCard(g, p => p.Type == CardType.MINION && filter(p));

		/// <summary>A Vanir Soldier (BE_142t) with the given stats and Divine Shield (the card tag).</summary>
		private static void Soldier(Game g, Controller c, IEntity source, int stats)
		{
			Minion soldier = SummonMinion(g, c, source, Cards.FromId("BE_142t"));
			if (soldier == null)
				return;
			soldier.AttackDamage = stats;
			soldier.Health = stats;
		}

		/// <summary>Summons random minions of the format pool, each costing at most what is left, until the mana is spent.</summary>
		private static void SummonManaWorth(Game g, Controller c, IEntity source, int mana, Race race)
		{
			while (mana > 0 && !c.BoardZone.IsFull)
			{
				int left = mana;
				Minion minion = SummonMinion(g, c, source, RandomMinion(g, p => p.IsRace(race) && p.Cost <= left));
				if (minion == null)
					return;
				mana -= minion.Card.Cost;
			}
		}

		/// <summary>The minion attacks a random enemy character, the hero included.</summary>
		private static void AttackRandomEnemy(Game g, Controller c, Minion attacker)
		{
			List<ICharacter> enemies = Enemies(c);
			if (enemies.Count == 0 || attacker.IsDead || attacker.ToBeDestroyed)
				return;
			g.OnRandomHappened(enemies.Count > 1);
			ICharacter defender = enemies[g.Random.Next(enemies.Count)];
			EventMetaData outer = g.CurrentEventData;
			Generic.AttackBlock.Invoke(c, attacker, defender, true, false);
			c.NumOptionsPlayedThisTurn--;
			g.CurrentEventData = outer;
		}

		private static void AddOutcastCard(Game g, Controller c, IEntity source) =>
			M63.AddToHand(c, source, M63.RandomCard(g, p => p.Collectible && p[GameTag.OUTCAST] > 0));

		/// <summary>Reload: Discover a spell and reduce its cost by <paramref name="reduction"/>; the excess repeats the Discover.</summary>
		private static void Reload(Game g, Controller c, IEntity source, int reduction)
		{
			Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL);
			if (offers.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable picked))
						return;
					if (picked.Zone is HandZone)
						Generic.AddEnchantmentBlock(g2, Cards.FromId("BE_555e"), (IPlayable)s2, picked, reduction);
					int excess = reduction - picked.Card.Cost;
					if (excess > 0)
						Reload(g2, c2, s2, excess);
				}));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_207] Unstable Prototype - Reborn. Deathrattle: Give all minions in your hand +1/+1.
			cards["BE_207"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Where(h => h.Card.Type == CardType.MINION).ToList())
						M74.Enchant(g, s, p, "BE_207e");
				})
			});
			cards["BE_207e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [BE_228] Servant of Zuramat - Battlecry: Silence a minion.
			cards["BE_228"] = new CardDef(MinionIfAvailable, new Power { PowerTask = new SilenceTask(EntityType.TARGET) });

			// [BE_572] Tol'vir Vanguard - Taunt. Battlecry and Deathrattle: Gain 3 Armor.
			cards["BE_572"] = new CardDef(new Power { PowerTask = new ArmorTask(3), DeathrattleTask = new ArmorTask(3) });

			// [BE_153] Sun's Reckoning - Deal 1 damage to all enemy minions. Shuffle 'Final Reckoning' into your deck.
			cards["BE_153"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.OP_MINIONS, true),
					new CustomTask((g, c, s, t, st) =>
						Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, Cards.FromId("BE_153t")))))
			});
			// [BE_153t] Final Reckoning - Lifesteal. Deal 3 damage to all enemy minions.
			cards["BE_153t"] = new CardDef(new Power { PowerTask = new DamageTask(3, EntityType.OP_MINIONS, true) });

			// [BE_183] Halls of Origination - Lifesteal. Deal 8 damage randomly split among all enemies. Summon an 8-Cost minion.
			cards["BE_183"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					// DamageRandomTargets(8, ..., 1) chooses eight targets once, so with
					// fewer than eight enemies it only deals one hit.  The card needs
					// eight independent one-damage rolls, with dead targets removed from
					// the next roll and the summon kept after all damage.
					new CustomTask((g, c, s, t, st) =>
					{
						int hits = Generic.SpellDamageAmount((Spell)s, 8);
						for (int i = 0; i < hits; i++)
						{
							ICharacter target = M74.RandomOf(g, Enemies(c));
							if (target == null)
								break;
							Hit(s, target, 1, spellDamage: false);
						}
					}),
					new CustomTask((g, c, s, t, st) => SummonMinion(g, c, s, RandomMinion(g, p => p.Cost == 8))))
			});

			// [BE_749] Xel'noth Behemoth - Deathrattle: Summon two random 1-Cost minions. Give your minions +3 Attack.
			cards["BE_749"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						SummonMinion(g, c, s, RandomMinion(g, p => p.Cost == 1));
					foreach (Minion m in M74.Row(c))
						M74.Enchant(g, s, m, "BE_749e");
				})
			});
			cards["BE_749e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });

			// [BE_994] Stone Trogg - Battlecry: Deal 6 damage to a minion. If it survives, gain +6 Health and Taunt.
			cards["BE_994"] = new CardDef(MinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					Hit(s, target, 6, false);
					if (!Alive(target))
						return;
					M74.Enchant(g, s, s, "BE_994e");
					s[GameTag.TAUNT] = 1;
				})
			});
			cards["BE_994e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(6)) });

			// [BE_842] Unnatural Cold - Freeze an enemy. Gain 3 Armor. Draw a card.
			cards["BE_842"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), new ArmorTask(3), new DrawTask())
			});

			// [BE_600] Animator of Iron - After you gain Armor, draw a card.
			cards["BE_600"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ARMOR) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = new DrawTask() }
			});

			// [BE_142] March to War - All numbers on this card equal your remaining Mana. Summon a @/@ Soldier with Divine Shield.
			// The cost is the remaining Mana (replays: cost 4 at 4 left, stats 4/4, all Mana spent); the stats are the
			// Mana before paying, which a discount does not change (cost 8 after Cost - 2 at 10 left, 10/10 Soldier).
			cards["BE_142"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.RemainingMana - p.Card.Cost, EffectOperator.ADD),
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Soldier(g, c, s, Math.Max(1, c.RemainingMana + ((Playable)s).PlayedManaCost)))
			});
			cards["BE_142t"] = new CardDef();

			// [BE_146] Oathbinder's Aura - After you cast a Holy spell, summon a Soldier with stats equal to its Cost and
			// Divine Shield. Lasts 3 turns. The counter is the enchantment on the controller (pattern).
			cards["BE_146"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("BE_146_objective"), (IPlayable)s, c, 3))
			});
			cards["BE_146_objective"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.SPELL_CAST_RESOLVED)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							// the aura does not see the spell that made it
							if (!(t is Spell spell) || spell == ((Enchantment)s).Creator || spell.Card[GameTag.SPELL_SCHOOL] != HolySchool)
								return;
							int cost = SpellCostForCast(spell);
							if (cost > 0)
								Soldier(g, c, s, cost);
						})
					},
					new Trigger(TriggerType.TURN_END)
					{
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							var e = (Enchantment)s;
							if (e[M81.LastTick] == g.Turn)
								return;
							e[M81.LastTick] = g.Turn;
							if (--e[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
								e.Remove();
						})
					})
			});

			// [BE_193] Bloatray - Poisonous
			cards["BE_193"] = new CardDef();

			// [BE_208] Titan Sized - Draw a minion. Give Beasts in your hand +2/+2.
			cards["BE_208"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
					foreach (IPlayable p in c.HandZone.Where(h => M74.IsMinionOf(h, Race.BEAST)).ToList())
						M74.Enchant(g, s, p, "BE_208e");
				})
			});
			cards["BE_208e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [BE_854] Aetherial Kindling - Deal 3 damage. Summon a random 3-Cost minion.
			cards["BE_854"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Hit(s, (ICharacter)t, 3);
					SummonMinion(g, c, s, RandomMinion(g, p => p.Cost == 3));
				})
			});

			// [BE_855] Primordial Bear - Battlecry: Give your hero this minion's Attack this turn.
			cards["BE_855"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("BE_855e"), (IPlayable)s, c.Hero, ((Minion)s).AttackDamage))
			});
			cards["BE_855e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true }
			});

			// [BE_856] Freya, Emerald Architect - Battlecry: Double the stats of all Beasts in your hand and deck.
			cards["BE_856"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Concat(c.DeckZone).Where(h => M74.IsMinionOf(h, Race.BEAST)).ToList())
						M74.Enchant(g, s, p, "BE_856e");
				})
			});
			cards["BE_856e"] = new CardDef(new Power
			{
				Enchant = new Enchant(ATK.Effect(EffectOperator.MUL, 2), Health.Effect(EffectOperator.MUL, 2))
			});

			// [BE_859] Foraging Slyvern - Taunt. Deathrattle: Draw cards equal to this minion's Attack.
			cards["BE_859"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int cards2 = ((Minion)s).AttackDamage;
					for (int i = 0; i < cards2; i++)
						Generic.Draw(c);
				})
			});

			// [BE_733] Titanic Thrasher - Rush, Windfury. Costs (1) less for each enemy minion.
			cards["BE_733"] = new CardDef(new Power
			{
							Aura = new AdaptiveCostEffect(p => M74.Row(p.Controller.Opponent).Length)
			});

			// [BE_998] Seeker of Prey - Elusive. After this takes damage, destroy a random enemy minion.
			cards["BE_998"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M74.RandomOf(g, M74.Row(c.Opponent).Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList())?.Destroy())
				}
			});

			// [BE_999] Power Tiger - At the start of EVERY player's turn, attack a random enemy.
			// Replays: the targets include the heroes.
			cards["BE_999"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) => AttackRandomEnemy(g, c, (Minion)s))
				}
			});

			// [BE_701] OC91 Chariot - After you play a minion, draw a card.
			cards["BE_701"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = new DrawTask() }
			});

			// [BE_008] Mogu Warmaster - After you play a neutral card, your next spell costs (1) less this turn.
			cards["BE_008"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Card.Class == CardClass.NEUTRAL),
					SingleTask = new AddEnchantmentTask("BE_008e", EntityType.CONTROLLER)
				}
			});
			cards["BE_008e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, null)
				}
			});

			// [BE_801] Efflorescence - Draw a different spell. If it's a Nature spell, it casts twice.
			// Replays: the Blooming enchantment has no end; the drawn spell casts twice whenever it is played later.
			cards["BE_801"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL && p.Card.Id != s.Card.Id);
					if (drawn == null || drawn.Card[GameTag.SPELL_SCHOOL] != NatureSchool)
						return;
					drawn[FabledCardsGen.DoubleSpell] = 1;
					M74.Enchant(g, s, drawn, "BE_801e");
				})
			});
			cards["BE_801e"] = new CardDef(new Power { Enchant = new Enchant() });

			// [BE_802] Deathblossom - Get two 2/1 Plants with "Deathrattle: Summon a 5/5 Bug with Taunt." They cost (2).
			cards["BE_802"] = new CardDef(new Power { PowerTask = new AddCardTo("BE_802t", EntityType.HAND, 2) });
			cards["BE_802t"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BE_002") });
			cards["BE_002"] = new CardDef();

			// [BE_541] Agent of N'Zoth - Deathrattle: Get a copy of a random different Deathrattle minion in your hand.
			cards["BE_541"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION &&
						p.Card.Deathrattle && p.Card.Id != s.Card.Id).ToList());
					if (pick != null)
						M63.AddToHand(c, s, pick.Card);
				})
			});

			// [BE_900] Mechacycle - Taunt. Deathrattle: Summon 4 Mana worth of random Mechs.
			cards["BE_900"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => SummonManaWorth(g, c, s, 4, Race.MECHANICAL))
			});

			// [BE_552] Flamespitter - After your hero attacks, get an 'Overdrive'.
			cards["BE_552"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) => M63.AddToHand(c, s, Cards.FromId("BE_553t")))
				}
			});
			// [BE_553t] Overdrive - Give a friendly Mech +2 Attack and Rush. It dies at end of turn.
			cards["BE_553t"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.MECHANICAL }
			}, new Power { PowerTask = new AddEnchantmentTask("BE_553e", EntityType.TARGET) });
			cards["BE_553e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Rush),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					RemoveAfterTriggered = true,
					SingleTask = new DestroyTask(EntityType.TARGET)
				}
			});

			// [BE_554] Bombardment - Destroy a random enemy minion and deal 3 damage to the enemy hero. If you control a Mech, do it again.
			cards["BE_554"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int times = c.BoardZone.Any(m => m.Card.IsRace(Race.MECHANICAL)) ? 2 : 1;
					for (int i = 0; i < times; i++)
					{
						M74.RandomOf(g, M74.Row(c.Opponent).Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList())?.Destroy();
						Hit(s, c.Opponent.Hero, 3);
					}
				})
			});

			// [BE_550] Tank Regiment - Battlecry: Summon two copies of this. Deathrattle: Deal 3 damage to a random enemy.
			cards["BE_550"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				}),
				DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
			});

			// [BE_730] Clockwork Boars - Summon two 1/1 Mech Beasts with Charge.
			cards["BE_730"] = new CardDef(new Power { PowerTask = new SummonTask("BE_730t", 2) });
			cards["BE_730t"] = new CardDef();

			// [BE_873] Sigil of Hatching - At the start of your next turn, summon three 3/1 Shredclaws with Rush.
			cards["BE_873"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new SummonTask("BE_873t", 3),
					RemoveAfterTriggered = true
				}
			});
			cards["BE_873t"] = new CardDef();

			// [BE_265] Encircle - Summon five 3/1 Shredclaws with Rush. Summon a random 1-Cost minion for your opponent.
			cards["BE_265"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new SummonTask("BE_873t", 5),
					new CustomTask((g, c, s, t, st) => SummonMinion(g, c.Opponent, s, RandomMinion(g, p => p.Cost == 1))))
			});

			// [BE_258] Astral Rain - Deal $2 damage to a random enemy minion, five times.
			cards["BE_258"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(5, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 2, true))
			});

			// [BE_201] Foreboding Freeze - Freeze an enemy. Summon a random 5-Cost minion and Freeze it.
			cards["BE_201"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.Freeze(EntityType.TARGET),
					new CustomTask((g, c, s, t, st) =>
					{
						Minion minion = SummonMinion(g, c, s, RandomMinion(g, p => p.Cost == 5));
						if (minion != null)
							minion[GameTag.FROZEN] = 1;
					}))
			});

			// [BE_252] Constellar's Calling - Choose a friendly minion. Summon a random minion of the same Cost.
			cards["BE_252"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t == null)
						return;
					int cost = t.Card.Cost;
					SummonMinion(g, c, s, RandomMinion(g, p => p.Cost == cost));
				})
			});

			// [BE_256] Astral Mediator - Battlecry and Deathrattle: Cast a random 3-Cost spell.
			cards["BE_256"] = new CardDef(new Power
			{
				PowerTask = new CastRandomSpellTask(ThreeCostSpell),
				DeathrattleTask = new CastRandomSpellTask(ThreeCostSpell)
			});

			// [BE_270] Icebelt Magi - Battlecry: Draw two cards. For each that isn't a minion, summon a 3/6 Water Elemental.
			cards["BE_270"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (drawn != null && drawn.Card.Type != CardType.MINION)
							SummonMinion(g, c, s, Cards.FromId("CS2_033"));
					}
				})
			});

			// [BE_302] Flame Shock - Deal $2 damage to two different enemies. Overload: (1).
			// Replays: the first hit is the chosen target, the second a random other enemy (the hero included).
			cards["BE_302"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Hit(s, (ICharacter)t, 2);
					ICharacter other = M74.RandomOf(g, Enemies(c).Where(e => e != t).ToList());
					if (other != null)
						Hit(s, other, 2);
					// The snapshot keeps Overload as a referenced tag only; the server runs it as the second effect.
					c.OverloadOwed += 1;
					c.OverloadThisGame += 1;
					g.TriggerManager.OnOverloadTrigger((IPlayable)s, 1);
				})
			});

			// [BE_264] Blind Harrower - Outcast and Deathrattle: Get a random Outcast card.
			cards["BE_264"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (SelfCondition.IsOutcast.Eval((IPlayable)s))
						AddOutcastCard(g, c, s);
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => AddOutcastCard(g, c, s))
			});

			// [BE_877] Hungering Cavern - Lifesteal. Deal $2 damage. If a friendly minion died this turn, this costs (0).
			cards["BE_877"] = new CardDef(AnyTarget, new Power
			{
				Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET,
					new SelfCondition(p => p.Controller.NumFriendlyMinionsThatDiedThisTurn > 0)),
				PowerTask = new DamageTask(2, EntityType.TARGET, true)
			});

			// [BE_870] Elemental of Madness - Battlecry: Discover any spell with Cost equal to this minion's Attack. It costs (0) this turn.
			cards["BE_870"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int attack = ((Minion)s).AttackDamage;
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL && p.Cost == attack, anyClass: true);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
										if (t2 is IPlayable picked && picked.Zone is HandZone)
										{
											// Keep an enchantment as the discover marker. The actual
											// zero-cost override is adaptive: CostManager applies it
											// after hand auras, so a later BE_729 +1 cannot override it.
											M74.Enchant(g2, s2, picked, "BE_870e", 0);
											g2.AuraUpdate();
											var zeroCost = new AdaptiveCostEffect(p => 0, EffectOperator.SET);
											zeroCost.Activate((Playable)picked);
											g2.AuraUpdate();
										}
						}));
				})
			});
			// The marker owns expiry; the adaptive cost effect is removed before the
			// marker is discarded, and its cache is invalidated explicitly.
			cards["BE_870e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment marker))
							return;

						if (marker.Target is Playable target)
						{
							AdaptiveCostEffect zeroCost = g.Auras.OfType<AdaptiveCostEffect>()
								.FirstOrDefault(a => ReferenceEquals(a.Owner, target));
							zeroCost?.Remove();
							if (target.Zone is HandZone && target.Power?.Aura is AdaptiveCostEffect native)
								native.Activate(target);
							target._costManager?.QueueUpdate();
						}

						marker.Remove();
					})
				}
			});

			// [BE_150] Coilbearer - Battlecry: Discover a spell to put on top of your deck. It costs (2) less.
			cards["BE_150"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked) || picked.Zone != c2.SetasideZone)
								return;
							Generic.RemoveFromZone.Invoke(c2, picked);
							c2.DeckZone.Add(picked);
							Effects.ReduceCost(2).ApplyTo(picked);
						}));
				})
			});

			// [BE_555] Reload - Discover a spell and reduce its Cost by (8). Repeat this with excess Cost reduction.
			cards["BE_555"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Reload(g, c, s, 8))
			});
			cards["BE_555e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });

			// [BE_732] Kronn the Impaler - Battlecry: All your minions deal damage equal to their Attack to a random enemy.
			// Replays: one random enemy per minion.
			cards["BE_732"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).ToList())
					{
						if (m.ToBeDestroyed || m.AttackDamage <= 0)
							continue;
						ICharacter victim = M74.RandomOf(g, Enemies(c));
						if (victim != null)
							Hit(m, victim, m.AttackDamage, false);
					}
				})
			});

			// [BE_086] Blasphemy - Deal $2 damage to all enemies. If this is the highest Cost card in your hand, do it again.
			// A tie with another card still counts as the highest (no replay shows a tie).
			cards["BE_086"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.ENEMIES, true),
					new CustomTask((g, c, s, t, st) =>
					{
						int cost = SpellCostForCast((Spell)s);
						if (c.HandZone.All(h => h.Cost <= cost))
							new DamageTask(2, EntityType.ENEMIES, true).Process(g, c, s, t, st);
					}))
			});

			// [BE_729] Mawman Cultist - ALL spells cost (1) more.
			cards["BE_729"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HANDS, Effects.AddCost(1)) { Condition = SelfCondition.IsSpell }
			});

			// [BE_993] Shadewing - Deathrattle: Reduce the Cost of a random Shadow spell in your hand by (2).
			cards["BE_993"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.SPELL &&
						p.Card[GameTag.SPELL_SCHOOL] == ShadowSchool).ToList());
					if (pick != null)
						Effects.ReduceCost(2).ApplyTo(pick);
				})
			});

			// [BE_325] Malicious Presence - Destroy a minion. Restore the minion's Health to its owner.
			cards["BE_325"] = new CardDef(AnyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion))
						return;
					int heal = minion.Health;
					Controller owner = minion.Controller;
					minion.Destroy();
					owner.Hero.TakeHeal((IPlayable)s, heal);
				})
			});

			// [BE_996] Frontline Ironborn - After an enemy minion dies on your turn, gain +2/+2 and a random Bonus Effect.
			cards["BE_996"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					OwnerCondition = (owner, source) => owner.Game.CurrentPlayer == owner.Controller,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						M74.Enchant(g, s, s, "BE_996e");
						M65.GiveRandom(g, s);
					})
				}
			});
			cards["BE_996e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
		}
	}
}
