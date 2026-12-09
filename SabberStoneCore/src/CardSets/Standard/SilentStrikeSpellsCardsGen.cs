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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using P64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SilentStrikeSpellsCardsGen
	{
		private const int Nature = 4;   // SPELL_SCHOOL tag value (SpellSchoolMetadata)

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static bool Alive(ICharacter ch) => ch != null && !ch.ToBeDestroyed && ch.Health > 0;

		private static void Hit(IEntity source, ICharacter target, int amount, bool spellDamage = true) =>
			Generic.DamageCharFunc.Invoke((IPlayable)source, target, amount, spellDamage);

		/// <summary>A random minion of the player's hand; null when there is none.</summary>
		private static IPlayable RandomMinionInHand(Game g, Controller c) =>
			M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());

		/// <summary>Discover from <paramref name="offers"/> whose pick is summoned; <paramref name="afterPick"/> gets the minion.</summary>
		private static void DiscoverSummon(Controller c, IEntity source, Card[] offers, ISimpleTask afterPick = null)
		{
			if (offers.Length > 0)
				Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, afterPick);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CAP_001] Silent Strike - Give a minion +3 Attack. If it's Stealthed, deal its Attack damage to a random enemy minion.
			cards["CAP_001"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var minion = (Minion)t;
					bool stealthed = minion.HasStealth;
					M74.Enchant(g, s, minion, "CAP_001e");
					if (!stealthed)
						return;
					Minion victim = M74.RandomOf(g, M74.Row(c.Opponent).Where(Alive).ToList());
					if (victim != null)
						Hit(s, victim, minion.AttackDamage, false);
				})
			});
			cards["CAP_001e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) });

			// [END_023] Bitter End - Freeze a minion and its neighbors. Destroy any that are damaged.
			cards["END_023"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					// The target can leave the board before the spell resolves (e.g. a Spellburst
					// returns it to the hand); there is nothing left to freeze and no neighbors.
					if (!(t is Minion target) || target.Zone != target.Controller.BoardZone)
						return;
					var victims = new List<Minion> { target };
					victims.AddRange(target.GetAdjacentMinions());
					foreach (Minion m in victims)
						m.IsFrozen = true;
					foreach (Minion m in victims.Where(v => v.Damage > 0))
						m.Destroy();
				})
			});

			// [JAIL_515] Shadow Rounds - Deal 2 damage to an enemy minion. If it dies, cast this on another random enemy minion.
			cards["JAIL_515"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion target = (Minion)t;
					while (target != null)
					{
						Hit(s, target, 2);
						if (Alive(target))
							break;
						Minion hit = target;
						target = M74.RandomOf(g, M74.Row(c.Opponent).Where(m => m != hit && Alive(m)).ToList());
					}
				})
			});

			// [JAM_002] Star Power - Deal 5 damage to a random enemy minion. Repeat this with 1 less damage.
			// Replays: 5, 4, 3, 2, 1 at random living enemy minions; Spell Damage does not change it.
			cards["JAM_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int damage = 5; damage >= 1; damage--)
					{
						Minion victim = M74.RandomOf(g, M74.Row(c.Opponent).Where(Alive).ToList());
						if (victim == null)
							break;
						Hit(s, victim, damage, false);
					}
				})
			});

			// [RLK_922] Seal of Blood - Give a minion +3/+3 and Divine Shield. Deal 3 damage to your hero.
			cards["RLK_922"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("RLK_922e", EntityType.TARGET),
					new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET),
					new DamageTask(3, EntityType.HERO, true))
			});
			cards["RLK_922e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// [TIME_215] Thunderquake - Deal 1 damage to all minions. Get a Static Shock.
			cards["TIME_215"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.ALLMINIONS, true),
					new AddCardTo("TIME_218", EntityType.HAND))
			});

			// [TTN_483] Serenity - Give all enemy minions -2 Attack. Destroy any with 0 Attack.
			cards["TTN_483"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c.Opponent))
					{
						M74.Enchant(g, s, m, "TTN_483e");
						if (m.AttackDamage <= 0)
							m.Destroy();
					}
				})
			});
			cards["TTN_483e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(-2)) });

			// [GDB_445] Meteor Storm - Deal 5 damage to all minions. Shuffle 5 Asteroids into your deck.
			cards["GDB_445"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(5, EntityType.ALLMINIONS, true),
					new AddCardTo("GDB_430", EntityType.DECK, 5))
			});

			// [ONY_013] Bracing Cold - Restore 5 Health to your hero. Reduce the Cost of a random spell in your hand by (2).
			cards["ONY_013"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new HealTask(5, EntityType.HERO),
					new CustomTask((g, c, s, t, st) => M74.Enchant(g, s,
						M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.SPELL && p.Id != s.Id).ToList()), "ONY_013e")))
			});
			cards["ONY_013e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [EDR_523] Web of Deception - Return a friendly minion to your hand to summon a 4/4 Spider with Stealth.
			cards["EDR_523"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					// A random cast (Blooming Bulb) has no target when the caster has no minion: nothing to return, no Spider.
					if (!(t is Minion returned) || returned.Zone == null)
						return;
					// Spellbender can redirect the cast to the other side: the minion returns to its own controller's hand.
					Generic.ReturnToHandBlock.Invoke(returned.Controller, returned);
					new SummonTask("EDR_523t").Process(g, c, s, t, st);
				})
			});
			cards["EDR_523t"] = new CardDef();

			// [MIS_100] Helm of Humiliation - Give a minion -5/-5. Give a random minion in your hand +5/+5.
			cards["MIS_100"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.Enchant(g, s, t, "MIS_100e");
					M74.Enchant(g, s, RandomMinionInHand(g, c), "MIS_100e1");
				})
			});
			cards["MIS_100e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(-5)) });
			cards["MIS_100e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(5)) });

			// [MIS_302] Buy One, Get One Freeze - Freeze a minion. Summon a Frozen copy of it.
			cards["MIS_302"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					((Minion)t).IsFrozen = true;
					Minion[] before = c.BoardZone.ToArray();
					new SummonCopyTask(EntityType.TARGET).Process(g, c, s, t, st);
					Minion copy = c.BoardZone.FirstOrDefault(m => !before.Contains(m));
					if (copy != null)
						copy.IsFrozen = true;
				})
			});

			// [BE_094] Floating Lessons - Give a minion and a random one in your hand stats equal to double this card's Cost.
			cards["BE_094"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int amount = 2 * ((IPlayable)s).Cost;
					if (amount <= 0)
						return;
					M74.Enchant(g, s, t, "BE_094e", amount);
					M74.Enchant(g, s, RandomMinionInHand(g, c), "BE_094e", amount);
				})
			});
			cards["BE_094e"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag });

			// [BAR_318] Silverleaf Poison - Give your weapon "After your hero attacks, draw a card."
			cards["BAR_318"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_WEAPON_EQUIPPED, 0 } }, new Power
			{
				PowerTask = new AddEnchantmentTask("BAR_318e", EntityType.WEAPON)
			});
			cards["BAR_318e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new DrawTask(1) }
			});

			// [RLK_536] Shallow Grave - Trigger a friendly minion's Deathrattle, then destroy it.
			// Replay (The Egg of Khelos, Shallow Grave): the Deathrattle runs from the spell and again when the minion dies.
			cards["RLK_536"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new ActivateDeathrattleTask(EntityType.TARGET),
					new DestroyTask(EntityType.TARGET))
			});

			// [TID_920] Drown - Put an enemy minion on the bottom of YOUR deck.
			cards["TID_920"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					// A random cast (CastRandomSpellTask) can find no enemy minion: no target, nothing to put away.
					if (c.DeckZone.IsFull || t == null)
						return;
					Card card = t.Card;
					new MoveToSetaside(EntityType.TARGET).Process(g, c, s, t, st);
					g.AuraUpdate();
					IPlayable copy = Entity.FromCard(c, card, new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
					c.DeckZone.Add(copy, 0);
				})
			});

			// [TIME_447] Power Word: Barrier - Give a character Divine Shield. Give minions in your hand +2 Health.
			cards["TIME_447"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET),
					new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable p in c.HandZone.Where(h => h.Card.Type == CardType.MINION).ToList())
							M74.Enchant(g, s, p, "TIME_447e2");
					}))
			});
			cards["TIME_447e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });

			// [JAIL_436] Widow's Bite - Give your hero +1 Attack this turn. Gain 1 Armor. Add "Widow's Feast" to your hand.
			cards["JAIL_436"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("JAIL_436e", EntityType.HERO),
					new ArmorTask(1),
					new AddCardTo("JAIL_436t", EntityType.HAND))
			});
			cards["JAIL_436e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } });
			// Widow's Feast: +2 Attack this turn, 2 Armor, adds Widow's Banquet (255130 text).
			cards["JAIL_436t"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("JAIL_436e2", EntityType.HERO),
					new ArmorTask(2),
					new AddCardTo("JAIL_436t2", EntityType.HAND))
			});
			cards["JAIL_436e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });
			// Widow's Banquet: +4 Attack this turn, 4 Armor.
			cards["JAIL_436t2"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("JAIL_436e3", EntityType.HERO),
					new ArmorTask(4))
			});
			cards["JAIL_436e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true } });

			// [JAIL_454] Emergency Surgery - Choose an enemy minion. Summon four 3/1 Necronurses that attack it.
			// Replay: they attack one at a time; once the minion is dead the rest stay home.
			cards["JAIL_454"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (Minion)t;
					int[] known = c.BoardZone.Select(m => m.Id).ToArray();
					new SummonTask("JAIL_454t", 4).Process(g, c, s, t, st);
					foreach (Minion nurse in c.BoardZone.Where(m => !known.Contains(m.Id)).ToArray())
					{
						if (!Alive(target) || target.Zone?.Type != Zone.PLAY)
							break;
						if (!Alive(nurse))
							continue;
						EventMetaData outer = g.CurrentEventData;
						Generic.AttackBlock.Invoke(c, nurse, target, true, false);
						c.NumOptionsPlayedThisTurn--;
						g.CurrentEventData = outer;
					}
				})
			});
			cards["JAIL_454t"] = new CardDef();

			// [JAIL_940] Undeath Sentence - Trigger the Deathrattle of a random friendly minion that died this game.
			cards["JAIL_940"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion pick = M74.RandomOf(g, c.GraveyardZone.OfType<Minion>().Where(m => m.HasDeathrattle).ToList());
					if (pick != null)
						new ActivateDeathrattleTask(EntityType.TARGET).Process(g, c, s, pick, st);
				})
			});

			// [MAW_002] Habeas Corpses - Discover a friendly minion that died this game. Summon it with Rush. It dies at the end of turn.
			cards["MAW_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> dead = c.GraveyardZone.OfType<Minion>().Where(m => !(m is Location)).Select(m => m.Card)
						.GroupBy(card => card.Id).Select(grp => grp.First()).ToList();
					var offers = new List<Card>();
					while (offers.Count < 3 && dead.Count > 0)
					{
						int i = g.Random.Next(dead.Count);
						offers.Add(dead[i]);
						dead.RemoveAt(i);
					}
					if (offers.Count == 0)
						return;
					g.OnRandomHappened(true);
					DiscoverSummon(c, s, offers.ToArray(),
						new CustomTask((g2, c2, s2, t2, st2) => M74.Enchant(g2, s2, t2, "MAW_002e")));
				})
			});
			cards["MAW_002e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Rush),
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DestroyTask(EntityType.TARGET) }
			});

			// [TOY_826] Threads of Despair - Give all minions "Deathrattle: Deal 1 damage to all minions."
			cards["TOY_826"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("TOY_826e", EntityType.ALLMINIONS)
			});
			cards["TOY_826e"] = new CardDef(new Power
			{
				DeathrattleTask = new DamageTask(1, EntityType.ALLMINIONS)
			});

			// [ETC_417] Blackrock 'n' Roll - Give all minions in your deck Attack and Health equal to their Cost.
			cards["ETC_417"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.DeckZone.Where(d => d.Card.Type == CardType.MINION && d.Cost > 0).ToList())
						M74.Enchant(g, s, p, "ETC_417e", p.Cost);
				})
			});
			cards["ETC_417e"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag });

			// [TSC_631] Schooling - Add three 1/1 Piranha Swarmers to your hand.
			cards["TSC_631"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("TSC_638t", EntityType.HAND, 3)
			});

			// [YOP_019] Conjure Mana Biscuit - Add a Mana Biscuit to your hand.
			cards["YOP_019"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("YOP_019t", EntityType.HAND)
			});
			// Mana Biscuit: Refresh 2 Mana Crystals.
			cards["YOP_019t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c.UsedMana = System.Math.Max(0, c.UsedMana - 2))
			});

			// [SW_405] Sketchy Information - Draw a Deathrattle card that costs (4) or less. Trigger its Deathrattle.
			cards["SW_405"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Deathrattle && p.Cost <= 4);
					if (drawn != null && drawn.Zone?.Type == Zone.HAND)
						new ActivateDeathrattleTask(EntityType.TARGET).Process(g, c, s, drawn, st);
				})
			});

			// [TOY_851] Bottomless Toy Chest - Discover a card from your deck. If you have Spell Damage, copy it.
			cards["TOY_851"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => true, (g2, c2, s2, drawn) =>
					{
						if (c2.CurrentSpellPower > 0)
							P64.AddCopy(c2, s2, drawn.Card);
					}))
			});

			// [WW_411] Stick Up - Discover a Quickdraw card from another class.
			cards["WW_411"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = P64.DiscoverChoices(g, c, p => p[GameTag.QUICKDRAW] == 1 &&
						p.Class != c.HeroClass && p.Class != CardClass.NEUTRAL, anyClass: true);
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [REV_945] Sketchy Stranger - Battlecry: Discover a Secret from another class.
			cards["REV_945"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = P64.DiscoverChoices(g, c, p => p.IsSecret &&
						p.Class != c.HeroClass && p.Class != CardClass.NEUTRAL, anyClass: true);
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [EDR_270] Horn of Plenty - Discover a Nature spell. It costs (2) less.
			cards["EDR_270"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Nature,
					afterPick: new CustomTask((g, c, s, t, st) => M74.Enchant(g, s, t, "EDR_270e")))
			});
			cards["EDR_270e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [DINO_426] Ritual of Life - Discover a 3-Cost minion. Summon a 2/3 copy of it.
			cards["DINO_426"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverSummon(c, s, P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 3),
						new CustomTask((g2, c2, s2, t2, st2) => M74.Enchant(g2, s2, t2, "DINO_426e"))))
			});
			cards["DINO_426e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(2), Effects.SetMaxHealth(3)) });

			// [GDB_479] Nebula - Discover two 8-Cost minions to summon with Taunt and Elusive.
			// The snapshot has no enchantment for it, so the two keywords are set on the summoned minion.
			cards["GDB_479"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						DiscoverSummon(c, s, P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 8),
							new CustomTask((g2, c2, s2, t2, st2) =>
							{
								if (t2 is Minion m)
								{
									m.HasTaunt = true;
									m.CantBeTargetedBySpells = true;
								}
							}));
				})
			});
		}
	}
}
