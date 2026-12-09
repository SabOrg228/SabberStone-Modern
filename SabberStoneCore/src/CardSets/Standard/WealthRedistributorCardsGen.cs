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
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class WealthRedistributorCardsGen
	{
		private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
			new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

		private static CardDef Targeted(Power power, bool minion = true, bool friendly = false)
		{
			var requirements = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
			if (minion) requirements.Add(PlayReq.REQ_MINION_TARGET, 0);
			if (friendly) requirements.Add(PlayReq.REQ_FRIENDLY_TARGET, 0);
			return new CardDef(requirements, power);
		}

		private static IPlayable AddGolden(Controller c, IEntity source, Card card)
		{
			if (card == null || c.HandZone.IsFull) return null;
			IPlayable playable = Entity.FromCard(c, card);
			playable[GameTag.PREMIUM] = 1;
			playable[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, playable);
			return playable;
		}

		private static Card RandomMask(Game g, Controller c)
		{
			Card[] masks = GoldwingMinionsCardsGen.FormatPool(g)
				.Where(p => p.Id.StartsWith("DINO_", StringComparison.Ordinal) && p.Type == CardType.SPELL &&
					p.Name.IndexOf("Mask", StringComparison.OrdinalIgnoreCase) >= 0 &&
					!Cards.IsClassOrNeutral(p, c.HeroClass) && Cards.CanGenerate(p))
				.ToArray();
			return M74.RandomOf(g, masks.ToList());
		}

		private static void ResurrectByRace(Game g, Controller c, IEntity source)
		{
			var races = Enum.GetValues(typeof(Race)).Cast<Race>()
				.Where(r => r != Race.INVALID && r != Race.ALL && r != Race.BLANK).ToArray();
			var corpses = c.GraveyardZone.GetAll()
				.Where(p => p.Card.Type == CardType.MINION && p.ToBeDestroyed && p is Minion)
				.ToArray();
			var used = new HashSet<int>();
			foreach (Race race in races)
			{
				if (c.BoardZone.IsFull) break;
				List<IPlayable> candidates = corpses
					.Where(p => !used.Contains(p.Id) && p.Card.IsRace(race)).ToList();
				IPlayable corpse = M74.RandomOf(g, candidates);
				if (corpse == null) continue;
				used.Add(corpse.Id);
				Minion resurrected = Entity.FromCard(c, corpse.Card) as Minion;
				if (resurrected != null) Generic.SummonBlock.Invoke(g, resurrected, -1, source);
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["DED_500"] = Effect((g, c, s, t, st) =>
			{
				Minion[] minions = c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll())
					.Where(m => !(m is Location) && !m.ToBeDestroyed).ToArray();
				if (minions.Length < 2) return;
				Minion lowest = minions.OrderBy(m => m.AttackDamage).First();
				Minion highest = minions.OrderByDescending(m => m.AttackDamage).First();
				if (lowest == highest) return;
				int attack = lowest.AttackDamage;
				lowest.AttackDamage = highest.AttackDamage;
				highest.AttackDamage = attack;
			});

			cards["DED_506"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						Generic.Draw(c);
				}),
				Aura = new AdaptiveCostEffect(p => 3, EffectOperator.SET,
					new SelfCondition(p => p[Generic.DrawnOnTurn] > 0 && p[Generic.DrawnOnTurn] == p.Game.Turn)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.ALL,
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Playable card && card.OngoingEffect is AdaptiveCostEffect cost)
							cost.Update();
					})
				}
			});

			cards["DED_511"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.Hero.Weapon == null) return;
						int cost = c.Hero.Weapon.Card.Cost + 1;
						Card[] pool = GoldwingMinionsCardsGen.FormatPool(g)
							.Where(p => p.Type == CardType.WEAPON && p.Cost == cost && Cards.CanGenerate(p)).ToArray();
						Card replacement = M74.RandomOf(g, pool.ToList());
						if (replacement != null)
							new WeaponTask(replacement.Id).Process(g, c, s, null, st);
					})
				}
			});

			cards["DED_516"] = Effect((g, c, s, t, st) =>
			{
				IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL);
				if (drawn != null && drawn.Zone is HandZone)
					new ArmorTask(drawn.Card.Cost).Process(g, c, s, drawn, st);
			});

			cards["DED_517"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is ICharacter target)) return;
					int health = target.Health;
					int damage = Generic.SpellDamageAmount((Spell)s, 8);
					int excess = Math.Max(0, damage - health);
					// Power.log splits the damage before prevention and target-side multipliers.
					Generic.DamageCharFunc.Invoke((IPlayable)s, target, Math.Min(health, damage), false);
					if (excess <= 0 || c.BoardZone.IsFull) return;
					Minion remnant = Entity.FromCard(c, Cards.FromId("DED_517t")) as Minion;
					if (remnant == null) return;
					remnant.AttackDamage = excess;
					remnant.Health = excess;
					Generic.SummonBlock.Invoke(g, remnant, -1, s);
				})
			})
			{
				TargetingPredicate = target => target is Minion && !(target is Location)
			};

			cards["DED_519"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new EnqueueTask(2, ComplexTask.Create(
						new IncludeTask(EntityType.ENEMIES),
						new FilterStackTask(new SelfCondition(p =>
							p is ICharacter character && !character.ToBeDestroyed &&
							(p is Hero || p is Minion && !(p is Location)))),
						ComplexTask.DamageRandomTargets(1, EntityType.STACK, 2),
						new CustomTask((g, c, s, t, st) => g.DeathProcessingAndAuraUpdate())))
				}
			});

			cards["DED_522"] = new CardDef(new Power { DeathrattleTask = new WeaponTask("DED_522t") });
			cards["DED_517t"] = new CardDef();
			cards["DED_522t"] = new CardDef();

			cards["DEEP_002"] = Effect((g, c, s, t, st) =>
			{
				string[] companions = { "DEEP_002t", "DEEP_002t2", "DEEP_002t3" };
				M63.Summon(g, c, s, Cards.FromId(M74.RandomOf(g, companions.ToList())));
			});
			cards["DEEP_002t"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = new SelfCondition(p => p.Card.Type == CardType.SPELL)
				}
			});
			cards["DEEP_002t2"] = new CardDef();
			cards["DEEP_002t3"] = new CardDef();

			cards["DEEP_007"] = Effect((g, c, s, t, st) =>
			{
				if (ExcavateMechanics.Total(c) < 2) return;
				foreach (Minion minion in c.Opponent.BoardZone.GetAll().Where(m => !m.ToBeDestroyed).ToArray())
					Generic.ChangeEntityBlock(c.Opponent, minion, Cards.FromId("EX1_506a"), true);
			});

			cards["DEEP_012"] = Effect((g, c, s, t, st) =>
			{
				if (!(s is Minion skulker) || c.Hero.Weapon == null) return;
				Weapon weapon = c.Hero.Weapon;
				int attack = weapon.AttackDamage;
				int durability = weapon.Durability;
				weapon[GameTag.KEEP_ENCHANTMENTS] = 1;
				Generic.AddEnchantmentBlock(g, Cards.FromId("DEEP_012e"), skulker, skulker,
					weapon.Id, attack, weapon.Id);
				// The client stores the held weapon identity on the carrier. A copied
				// carrier returns another copy of that weapon, as shown by Power.log.
				Effects.Attack_N(attack).ApplyTo(skulker);
				Effects.Health_N(durability).ApplyTo(skulker);
				c.Hero.ClearWeapon();
				c.SetasideZone.Add(weapon);
			});
			cards["DEEP_012e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Enchantment enchantment)) return;
					if (!g.IdEntityDic.TryGetValue(enchantment.ScriptTag1, out IPlayable entity) ||
						!(entity is Weapon)) return;
					Weapon restored = (Weapon)Generic.Copy(c, s, entity, Zone.SETASIDE, copyNativeTags: true);
					c.SetasideZone.Remove(restored);
					restored[GameTag.KEEP_ENCHANTMENTS] = 0;
					restored.Card.Power?.Aura?.Activate(restored);
					restored.Card.Power?.Trigger?.Activate(restored);
					c.Hero.AddWeapon(restored);
				})
			});

			cards["DEEP_022"] = Effect((g, c, s, t, st) =>
			{
				Card[] pool = GoldwingMinionsCardsGen.FormatPool(g)
					.Where(p => p.Type == CardType.MINION && p.Collectible &&
						!Cards.IsClassOrNeutral(p, c.HeroClass) && Cards.CanGenerate(p)).ToArray();
				foreach (Race race in new[] { Race.PIRATE, Race.ELEMENTAL })
				{
					Card chosen = M74.RandomOf(g, pool.Where(p => p.IsRace(race)).ToList());
					AddGolden(c, s, chosen);
				}
			});

			cards["DEEP_031"] = Targeted(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (!(t is ICharacter target)) return;
                Generic.DamageCharFunc.Invoke((IPlayable)s, target, 6, true);
				Card chosen = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 6);
				if (chosen != null && !c.BoardZone.IsFull)
					M63.Summon(g, c, s, chosen);
				for (int i = 0; i < 6 && c.DeckZone.Count > 0; i++)
				{
					IPlayable bottom = c.DeckZone[0];
					c.DeckZone.Remove(bottom);
					c.GraveyardZone.Add(bottom);
				}
			}) }, minion: false);

			cards["DEEP_033"] = Effect((g, c, s, t, st) =>
			{
				BonusMechanics.GiveRandom(g, s, 2);
				new ExcavateTask().Process(g, c, s, t, st);
			});

			cards["DINO_403"] = Targeted(new Power
			{
				PowerTask = new AddEnchantmentTask("DINO_403e", EntityType.TARGET)
			});
			cards["DINO_403e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(8), Effects.SetMaxHealth(8), Effects.Charge)
			});

			cards["DINO_427"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => GiveMask(g, c, s, false)),
				ComboTask = new CustomTask((g, c, s, t, st) => GiveMask(g, c, s, true))
			});

			cards["DINO_430"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c,
						p => p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY && p.IsRace(Race.BEAST), true);
					if (offers.Length == 0) return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.KEEP, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked) || !(s2 is IPlayable source)) return;
							Generic.AddEnchantmentBlock(g2, Cards.FromId("DINO_430e"), source, source,
								picked.Card.ATK, picked.Card.Health, picked.Id);
						}));
				}),
				DeathrattleTask = null
			});
			cards["DINO_430e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true },
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Enchantment enchantment) || enchantment.CapturedCard == null || c.BoardZone.IsFull) return;
					Minion summoned = Entity.FromCard(c, enchantment.CapturedCard) as Minion;
					if (summoned != null) Generic.SummonBlock.Invoke(g, summoned, -1, enchantment.Target);
				})
			});

			cards["DMF_002"] = Effect((g, c, s, t, st) => ResurrectByRace(g, c, s));
		}

		private static void GiveMask(Game g, Controller c, IEntity source, bool combo)
		{
			Card mask = RandomMask(g, c);
			if (mask == null || c.HandZone.IsFull) return;
			IPlayable generated = Entity.FromCard(c, mask);
			if (combo) Effects.ReduceCost(2).ApplyTo(generated);
			generated[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, generated);
		}
	}
}
