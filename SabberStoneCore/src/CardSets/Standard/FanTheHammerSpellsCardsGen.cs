// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Damage, draw, generate, summon and buff spells.
	/// </summary>
	internal static class FanTheHammerSpellsCardsGen
	{
		private static readonly Race[] MinionTypes = ((Race[])Enum.GetValues(typeof(Race)))
			.Where(r => r != Race.INVALID && r != Race.BLANK && r != Race.ALL).ToArray();

		private static IEnumerable<Race> TypesOf(Card card) => MinionTypes.Where(card.IsRace);

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static bool Alive(ICharacter ch) => ch != null && !ch.ToBeDestroyed && ch.Health > 0;

		private static int Spell(IEntity source, int amount) =>
			source is Spell spell ? Generic.SpellDamageAmount(spell, amount) : amount;

		private static void Hit(IEntity source, ICharacter target, int amount) =>
			Generic.DamageCharFunc.Invoke((IPlayable)source, target, amount, true);

		/// <summary>Enchantment removed at the start of its creator's next turn.</summary>
		private static Power UntilCreatorsNextTurn(Enchant enchant) => new Power
		{
			Enchant = enchant,
			Trigger = new Trigger(TriggerType.TURN_START)
			{
				EitherTurn = true,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Enchantment e && e.Creator?.Controller == g.CurrentPlayer)
						RemoveEnchantmentTask.Task.Process(g, c, e, null);
				})
			}
		};

		private static void DrawTwo(Game g, Controller c, IEntity source, Func<IPlayable, bool> filter, string enchantment)
		{
			for (int i = 0; i < 2; i++)
			{
				IPlayable drawn = M74.DrawWhere(g, c, filter);
				if (drawn != null && enchantment != null && drawn.Zone == c.HandZone)
					M74.Enchant(g, source, drawn, enchantment);
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// ---------------- damage ----------------

			// [WW_405] Fan the Hammer - Deal 6 damage split among the lowest Health enemies.
			// Replays: one missile at a time at the current lowest Health enemy, the hero included.
			cards["WW_405"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int missiles = Spell(s, 6);
					for (int i = 0; i < missiles && !c.Opponent.Hero.ToBeDestroyed; i++)
						Generic.DamageCharFunc.Invoke((IPlayable)s, TriggersCardsGen.LowestHealthEnemy(g, c), 1, false);
				})
			});

			// [TTN_460] Mortal Eradication - Deal 5 damage randomly split among all enemy minions. Restore 2 Health to your
			// hero for each killed.
			cards["TTN_460"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] before = M74.Row(c.Opponent).Where(Alive).ToArray();
					int missiles = Spell(s, 5);
					for (int i = 0; i < missiles; i++)
					{
						Minion victim = M74.RandomOf(g, M74.Row(c.Opponent).Where(Alive).ToList());
						if (victim == null)
							break;
						Generic.DamageCharFunc.Invoke((IPlayable)s, victim, 1, false);
					}
					int killed = before.Count(m => !Alive(m));
					if (killed > 0)
						new HealTask(2 * killed, EntityType.HERO).Process(g, c, s, t, st);
				})
			});

			// [CATA_582] Searing Fissure - Deal 1 damage to all minions. Give your hero +3 Attack this turn.
			cards["CATA_582"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.ALLMINIONS, true),
					new AddEnchantmentTask("CATA_582e", EntityType.HERO))
			});
			cards["CATA_582e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } });

			// [END_014] Synchronized Spark - Deal 3 damage to an enemy. If it dies, give a random friendly minion +3/+3.
			cards["END_014"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (ICharacter)t;
					Hit(s, target, 3);
					if (!Alive(target))
						M74.Enchant(g, s, M74.RandomOf(g, M74.Row(c).Where(Alive).ToList()), "END_014e");
				})
			});
			cards["END_014e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// [GDB_902] Infiltrate - Choose a minion. Deal 3 damage to all other minions.
			cards["GDB_902"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Concat(M74.Row(c.Opponent)).Where(m => m != t).ToList())
						Hit(s, m, 3);
				})
			});

			// [NX2_012] Rake - Give your hero +2 Attack this turn. Deal damage equal to your hero's Attack to a minion.
			cards["NX2_012"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("NX2_012e", EntityType.HERO),
					new CustomTask((g, c, s, t, st) =>
						Generic.DamageCharFunc.Invoke((IPlayable)s, (ICharacter)t, c.Hero.AttackDamage, false)))
			});
			cards["NX2_012e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });

			// [TIME_218] Static Shock - Deal 1 damage to a minion. Give your hero +1 Attack this turn.
			cards["TIME_218"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET, true),
					new AddEnchantmentTask("TIME_218e", EntityType.HERO))
			});
			cards["TIME_218e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } });

			// [TLC_901] Fumigate - Deal 3 damage to a minion and all others of the same minion type.
			cards["TLC_901"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Race[] types = TypesOf(t.Card).ToArray();
					List<Minion> victims = new List<Minion> { (Minion)t };
					victims.AddRange(M74.Row(c).Concat(M74.Row(c.Opponent))
						.Where(m => m != t && types.Any(m.Card.IsRace)));
					foreach (Minion m in victims)
						Hit(s, m, 3);
				})
			});

			// [TOY_377] Frost Lich Cross-Stitch - Deal 3 damage to a character. If it dies, summon a 3/6 Water Elemental.
			cards["TOY_377"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (ICharacter)t;
					Hit(s, target, 3);
					if (!Alive(target))
						new SummonTask("CS2_033").Process(g, c, s, t, st);
				})
			});

			// [VAC_953] Rising Waves - Deal 2 damage to all minions. If none die, deal 2 more.
			cards["VAC_953"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> all = M74.Row(c).Concat(M74.Row(c.Opponent)).ToList();
					foreach (Minion m in all)
						Hit(s, m, 2);
					if (all.All(Alive))
						foreach (Minion m in all)
							Hit(s, m, 2);
				})
			});

			// [WORK_014] Demonic Deal - Lifesteal. Deal 4 damage to a minion. Put a random Demon that costs (5) or more on
			// top of your deck.
			cards["WORK_014"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(4, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						Card demon = M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DEMON) && p.Cost >= 5);
						if (demon != null && !c.DeckZone.IsFull)
							c.DeckZone.Add(Entity.FromCard(c, demon));
					}))
			});

			// [BAR_311] Devouring Plague - Lifesteal. Deal 4 damage randomly split among all enemy minions.
			cards["BAR_311"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(4, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1), true)
			});

			// [END_020] Eternal Toil - Deal 1 damage to a minion. If it survives, draw a card. If it dies, summon a random
			// 1-Cost minion.
			cards["END_020"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (ICharacter)t;
					Hit(s, target, 1);
					if (Alive(target))
						Generic.Draw(c);
					else
						M63.Summon(g, c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 1));
				})
			});

			// [SW_090] Touch of the Nathrezim - Deal 2 damage to a minion. If it dies, restore 3 Health to your hero.
			cards["SW_090"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (ICharacter)t;
					Hit(s, target, 2);
					if (!Alive(target))
						new HealTask(3, EntityType.HERO).Process(g, c, s, t, st);
				})
			});

			// [TIME_855] Arcane Barrage - Deal 3 damage to an enemy and 2 damage to two other random ones.
			cards["TIME_855"] = new CardDef(EnemyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (ICharacter)t;
					var others = new List<ICharacter> { c.Opponent.Hero };
					others.AddRange(M74.Row(c.Opponent));
					others = others.Where(o => o != target && Alive(o)).ToList();
					Hit(s, target, 3);
					for (int i = 0; i < 2 && others.Count > 0; i++)
					{
						ICharacter pick = M74.RandomOf(g, others);
						others.Remove(pick);
						Hit(s, pick, 2);
					}
				})
			});

			// [BAR_801] Wound Prey - Deal 1 damage. Summon a 1/1 Hyena with Rush.
			cards["BAR_801"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(1, EntityType.TARGET, true), new SummonTask("BAR_035t"))
			});

			// [CATA_485] Sleet Storm - Deal 2 damage. Deal 1 damage to a random enemy minion.
			cards["CATA_485"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Hit(s, (ICharacter)t, 2);
					Minion pick = M74.RandomOf(g, M74.Row(c.Opponent).Where(Alive).ToList());
					if (pick != null)
						Hit(s, pick, 1);
				})
			});

			// [DED_518] Man the Cannons - Deal 3 damage to a minion and 1 damage to all other minions.
			cards["DED_518"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> others = M74.Row(c).Concat(M74.Row(c.Opponent)).Where(m => m != t).ToList();
					Hit(s, (ICharacter)t, 3);
					foreach (Minion m in others)
						Hit(s, m, 1);
				})
			});

			// [DINO_406] Fire Breath - Deal 4 damage. Give your Elementals +1/+1.
			cards["DINO_406"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Hit(s, (ICharacter)t, 4);
					foreach (Minion m in M74.Row(c).Where(m => m.Card.IsRace(Race.ELEMENTAL) && Alive(m)).ToList())
						M74.Enchant(g, s, m, "DINO_406e");
				})
			});
			cards["DINO_406e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CORE_BAR_541] Runed Orb - Deal 2 damage. Discover a spell.
			cards["CORE_BAR_541"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					M63.Discover(p => p.Type == CardType.SPELL))
			});

			// [YOG_301] Encroaching Insanity - Both players take Fatigue damage, twice.
			cards["YOG_301"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						foreach (Controller p in new[] { c, c.Opponent })
						{
							int fatigue = p.Hero.Fatigue == 0 ? 1 : p.Hero.Fatigue + 1;
							Generic.DamageCharFunc(p.Hero, p.Hero, fatigue, false);
						}
				})
			});

			// ---------------- draw, generate, summon, buff ----------------

			// [DMF_512] Cloak of Shadows - Give your hero Stealth until your next turn.
			cards["DMF_512"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("DMF_512e", EntityType.HERO) });
			cards["DMF_512e"] = new CardDef(Power.OneTurnStealthEnchantmentPower);

			// [TLC_222] Flight of the Firehawk - Draw two minions of different minion types. Give them +1/+1.
			cards["TLC_222"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable first = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && TypesOf(p.Card).Any());
					if (first == null)
						return;
					Race[] taken = TypesOf(first.Card).ToArray();
					IPlayable second = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION &&
						TypesOf(p.Card).Any() && !TypesOf(p.Card).Any(taken.Contains));
					foreach (IPlayable p in new[] { first, second })
						if (p != null && p.Zone == c.HandZone)
							M74.Enchant(g, s, p, "TLC_222e");
				})
			});
			cards["TLC_222e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CORE_TID_931] Jackpot! - Add two random spells from other classes that cost (5) or more to your hand.
			cards["CORE_TID_931"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						M63.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.SPELL && p.Cost >= 5 &&
							p.Class != c.HeroClass && p.Class != CardClass.NEUTRAL));
				})
			});

			// [CATA_136] Azshara's Triumph - Shuffle 5 random minions into your deck that cost (8) or more. Double their stats.
			cards["CATA_136"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5; i++)
					{
						Card card = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost >= 8);
						if (card == null || c.DeckZone.IsFull)
							return;
						IPlayable entity = Entity.FromCard(c, card);
						Generic.ShuffleIntoDeck.Invoke(c, s, entity);
						Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_136e"), (IPlayable)s, entity, card.ATK, card.Health);
					}
				})
			});
			cards["CATA_136e"] = new CardDef(new Power
			{
				// Doubling = adding the card's own stats (as the Fabled copies of ); a plain Effect MUL writes NativeTags, which minion stats ignore.
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});

			// [TLC_902] Infestation - Get two 1-Cost Gorishi Stingers. Each one deals 2 damage and summons a 2/1 Grub with Rush.
			cards["TLC_902"] = new CardDef(new Power { PowerTask = new AddCardTo("TLC_630t", EntityType.HAND, 2) });
			cards["TLC_630t"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET, true), new SummonTask("TLC_903t"))
			});

			// [AV_710] Reconnaissance - Discover a Deathrattle minion from another class. It costs (2) less.
			cards["AV_710"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					CardClass own = c.HeroClass;
					M63.Discover(p => p.Type == CardType.MINION && p.Deathrattle && p.Class != own && p.Class != CardClass.NEUTRAL,
						anyClass: true, afterPick: new AddEnchantmentTask("AV_710e", EntityType.TARGET)).Process(g, c, s, t, st);
				})
			});
			cards["AV_710e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [JAIL_941] Holy Embrace - Restore 4 Health. Get a 'Dark Embrace' that deals 4 damage.
			cards["JAIL_941"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(new HealTask(4, EntityType.TARGET), new AddCardTo("JAIL_941t", EntityType.HAND))
			});
			cards["JAIL_941t"] = new CardDef(AnyTarget, new Power { PowerTask = new DamageTask(4, EntityType.TARGET, true) });

			// [WW_368] Crop Rotation - Summon four 1/1 Undead with Rush that die at the end of turn.
			cards["WW_368"] = new CardDef(new Power { PowerTask = new SummonTask("WW_368t", 4) });
			cards["WW_368t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DestroyTask(EntityType.SOURCE) }
			});

			// [WW_821] Dragon Tales - Choose One - Get two random Dragons that cost (5) or less; or Get two that cost more than (5).
			cards["WW_821"] = new CardDef(new Power());
			cards["WW_821t1"] = new CardDef(new Power { PowerTask = TwoRandomDragons(cost => cost <= 5) });
			cards["WW_821t2"] = new CardDef(new Power { PowerTask = TwoRandomDragons(cost => cost > 5) });

			// [BAR_841] Bulk Up - Give a random Taunt minion in your hand +1/+1 and copy it.
			cards["BAR_841"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable taunt = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION && p[GameTag.TAUNT] == 1).ToList());
					if (taunt == null)
						return;
					M74.Enchant(g, s, taunt, "BAR_841e");
					new CopyTask(EntityType.TARGET, Zone.HAND).Process(g, c, s, taunt, st);
				})
			});
			cards["BAR_841e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [BT_124] Corsair Cache - Draw a weapon. Give it +1/+1.
			cards["BT_124"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable weapon = M74.DrawWhere(g, c, p => p.Card.Type == CardType.WEAPON);
					if (weapon != null && weapon.Zone == c.HandZone)
						M74.Enchant(g, s, weapon, "BT_124e");
				})
			});
			cards["BT_124e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});

			// [CATA_569] Ceremonial Clash - Summon a random 3, 2, and 1-Cost minion. Overload: (1)
			cards["CATA_569"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (int cost in new[] { 3, 2, 1 })
						M63.Summon(g, c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost));
				})
			});

			// [DMF_055] Idol of Y'Shaarj - Summon a 10/10 copy of a minion in your deck.
			cards["DMF_055"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable source = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList());
					if (source == null || c.BoardZone.IsFull)
						return;
					M63.Summon(g, c, s, source.Card);
					Minion copy = c.BoardZone.LastOrDefault(m => m.Card == source.Card);
					M74.Enchant(g, s, copy, "DMF_055e");
				})
			});
			cards["DMF_055e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(10)) });

			// [EDR_531] Siphoning Growth - Destroy a friendly minion to gain 8 Armor.
			cards["EDR_531"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(new DestroyTask(EntityType.TARGET), new ArmorTask(8))
			});

			// [JAIL_315] Mystic Misdirection - Secret: When an enemy minion attacks, transform it into a 1/1 Sheep.
			cards["JAIL_315"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					FastExecution = true,
					// The transform keeps the entity (CHANGE_ENTITY); the server then sets SHOULDEXITCOMBAT and the attack is cancelled.
					SingleTask = ComplexTask.Secret(
						new TransformTask("CS2_tk1", EntityType.TARGET),
						new CustomTask((g, c, s, t, st) =>
						{
							if (t is ICharacter attacker)
								attacker.IsAttacking = false;
						}))
				}
			});

			// [JAIL_866] Lethal Recipe - Draw 2 minions. If you have 10 or more Mana, give them +3/+3.
			cards["JAIL_866"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DrawTwo(g, c, s, p => p.Card.Type == CardType.MINION, c.BaseMana >= 10 ? "JAIL_866e" : null))
			});
			cards["JAIL_866e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// [NX2_009] Cold Storage - Freeze a minion. Add a copy of it to your hand.
			cards["NX2_009"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					((Minion)t).IsFrozen = true;
					M63.AddToHand(c, s, t.Card);
				})
			});

			// [SCH_250] Wave of Apathy - Set the Attack of all enemy minions to 1 until your next turn.
			// The engine can't remove a SET effect (IntAttr.Remove), so the enchant adds the difference to 1 Attack
			// and keeps it in its script tag for the removal; Enchantment.GetInstance stores only positive values.
			cards["SCH_250"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c.Opponent))
					{
						int delta = 1 - (m._modifiedATK ?? m.Card.ATK);
						M74.Enchant(g, s, m, "SCH_250e", delta);
						m.AppliedEnchantments[m.AppliedEnchantments.Count - 1][GameTag.TAG_SCRIPT_DATA_NUM_1] = delta;
					}
				})
			});
			cards["SCH_250e"] = new CardDef(UntilCreatorsNextTurn(new Enchant(Effects.Attack_N(0)) { UseScriptTag = true }));

			// [SCH_353] Cram Session - Draw 1 cards (improved by Spell Damage).
			cards["SCH_353"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int count = Spell(s, 1);
					for (int i = 0; i < count; i++)
						Generic.Draw(c);
				})
			});

			// [TOY_354] R.C. Rampage - Summon six 1/1 Hounds. Any that can't fit give the others +1/+1.
			// Replays: one TOY_354e per hound that didn't fit, on every summoned hound.
			cards["TOY_354"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var hounds = new List<Minion>();
					for (int i = 0; i < 6 && !c.BoardZone.IsFull; i++)
					{
						M63.Summon(g, c, s, Cards.FromId("TOY_358t"));
						hounds.Add(c.BoardZone.Last());
					}
					int overflow = 6 - hounds.Count;
					foreach (Minion hound in hounds)
						for (int i = 0; i < overflow; i++)
							M74.Enchant(g, s, hound, "TOY_354e");
				})
			});
			cards["TOY_354e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TOY_716] Flash Sale - Summon a 1/2 Mech with Divine Shield and Taunt. Give your minions +1/+2.
			cards["TOY_716"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new SummonTask("CORE_GVG_085"),
					new AddEnchantmentTask("TOY_716e", EntityType.MINIONS))
			});
			cards["TOY_716e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });

			// [WW_816] Take to the Skies - Draw two Dragons. Give them +1/+1.
			cards["WW_816"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DrawTwo(g, c, s, p => M74.IsMinionOf(p, Race.DRAGON), "WW_816e"))
			});
			cards["WW_816e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CORE_EX1_197] Shadow Word: Ruin - Destroy all minions with 5 or more Attack (reprint of EX1_197).
			cards["CORE_EX1_197"] = cards["EX1_197"];
		}

		private static ISimpleTask TwoRandomDragons(Func<int, bool> cost) => new CustomTask((g, c, s, t, st) =>
		{
			for (int i = 0; i < 2; i++)
				M63.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON) && cost(p.Cost)));
		});
	}
}
