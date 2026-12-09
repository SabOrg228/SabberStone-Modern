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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Wild Stormwind cards whose behavior is present in the pinned snapshot.</summary>
	internal static class StormwindCardsGen
	{
		private const int Fire = 2;
		private const int Nature = 4;
		private const GameTag Counter = (GameTag)125001;
		private const GameTag StoredCard = GameTag.TAG_SCRIPT_DATA_NUM_1;

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static bool IsSpell(Card card) => card != null && card.Type == CardType.SPELL;
		private static bool IsNature(Card card) => IsSpell(card) && card[GameTag.SPELL_SCHOOL] == Nature;
		private static bool IsFire(Card card) => IsSpell(card) && card[GameTag.SPELL_SCHOOL] == Fire;
		private static bool ControlsQuest(Controller controller) =>
			(controller.SecretZone.Quest != null && controller.SecretZone.Quest.Card.IsQuest) ||
			controller.SecretZone.Any(p => p.Card.IsQuest);

		private static Card[] DiscoverChoices(Game game, Controller controller, Func<Card, bool> filter)
			=> EmeraldDreamMechanics.DiscoverChoices(game, controller, filter);

		private static void DiscoverToHand(Game game, Controller controller, IEntity source, Func<Card, bool> filter,
			Action<Game, Controller, IEntity, IPlayable> afterPick = null)
		{
			Card[] choices = DiscoverChoices(game, controller, filter);
			if (choices.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
				new CustomTask((g, c, s, target, stack) => afterPick?.Invoke(g, c, s, target)));
		}

		private static IPlayable RandomFrom(Game game, IEnumerable<IPlayable> source)
		{
			List<IPlayable> list = source.ToList();
			return list.Count == 0 ? null : StrangeEnergyMinionsCardsGen.RandomOf(game, list);
		}

		private static void AddCardToHand(Controller controller, IEntity source, Card card)
		{
			if (card == null || controller.HandZone.IsFull)
				return;
			IPlayable entity = Entity.FromCard(controller, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(controller, entity);
		}

		private static void ReduceRandomHand(Game game, Controller controller, IEntity source, Func<Card, bool> filter,
			string enchantment)
		{
			IPlayable card = RandomFrom(game, controller.HandZone.Where(p => filter(p.Card)));
			if (card != null)
				StrangeEnergyMinionsCardsGen.Enchant(game, source, card, enchantment);
		}

		private static void ReduceAllHand(Game game, Controller controller, IEntity source, Func<Card, bool> filter,
			string enchantment)
		{
			foreach (IPlayable card in controller.HandZone.Where(p => filter(p.Card)).ToArray())
				StrangeEnergyMinionsCardsGen.Enchant(game, source, card, enchantment);
		}

		private static void SummonFromDeck(Game game, Controller controller, IEntity source, Func<IPlayable, bool> filter)
		{
			IPlayable card = RandomFrom(game, controller.DeckZone.Where(filter));
			if (card == null || controller.BoardZone.IsFull)
				return;
			Generic.SummonBlock.Invoke(game, (Minion)controller.DeckZone.Remove(card), -1, source);
		}

		private static void DamageWeapon(Weapon weapon)
		{
			if (weapon == null)
				return;
			weapon.Damage++;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Celestial Ink Set: each five mana spent on spells grants one spell in hand a five-mana discount.
			cards["SW_001"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Weapon weapon) || !(t is Spell spell) || spell.Controller != c)
							return;
						weapon[Counter] += Math.Max(0, spell.PlayedManaCost);
						while (weapon[Counter] >= 5)
						{
							if (weapon.ToBeDestroyed || weapon.Durability <= 0 || c.Hero.Weapon != weapon)
								break;
							weapon[Counter] -= 5;
							ReduceRandomHand(g, c, weapon, IsSpell, "SW_001e2");
							DamageWeapon(weapon);
							if (weapon.ToBeDestroyed || weapon.Durability <= 0 || c.Hero.Weapon != weapon)
								break;
						}
					})
				}
			});
			cards["SW_001e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(5)) });
			cards["SW_001e"] = cards["SW_001e2"];

			// Runed Mithril Rod: every fourth draw discounts all cards in hand and loses durability.
			cards["SW_003"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Weapon weapon))
							return;
						weapon[Counter]++;
						if (weapon[Counter] < 4)
							return;
						weapon[Counter] = 0;
						ReduceAllHand(g, c, weapon, p => true, "SW_003e");
						DamageWeapon(weapon);
					})
				}
			});
			cards["SW_003e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// Cowardly Grunt and Persistent Peddler pull a random matching minion from the deck.
			cards["SW_021"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => SummonFromDeck(g, c, s, p => p.Card.Type == CardType.MINION))
			});
			cards["SW_042"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => SummonFromDeck(g, c, s,
					p => p.Card.Id == "SW_042"))
			});

			cards["SW_027"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is ICharacter target))
						return;
					int amount = c.BoardZone.Any(m => m.IsRace(Race.PIRATE)) ? 5 : 2;
					BreakingOutMechanics.Hit(s, target, amount, true);
				})
			});

			cards["SW_036"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable card = RandomFrom(g, c.HandZone);
						if (card == null)
							return;
						g.OnRandomHappened(true);
						StrangeEnergyMinionsCardsGen.Enchant(g, s, card, g.Random.Next(2) == 0 ? "SW_036e" : "SW_036e2");
					})
				}
			});
			cards["SW_036e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			cards["SW_036e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(-1)) });

			// Prismatic Jewel Kit reacts to a friendly Divine Shield being removed.
			cards["SW_048"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable card in c.HandZone.OfType<Minion>().ToArray())
							StrangeEnergyMinionsCardsGen.Enchant(g, s, card, "SW_048e");
						if (s is Weapon weapon)
							DamageWeapon(weapon);
					})
				}
			});
			cards["SW_048e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			cards["SW_049"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DiscoverToHand(g, c, s,
					p => p.IsSecret || p.Type == CardType.WEAPON || (p.Type == CardType.MINION && p[GameTag.DIVINE_SHIELD] > 0)))
			});
			cards["SW_056"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c.Hero.TakeHeal((IPlayable)s, c.HandZone.Count))
			});
			cards["SW_059"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DiscoverToHand(g, c, s,
					p => p.Type == CardType.MINION && p.IsRace(Race.MECHANICAL),
					(g2, c2, s2, picked) =>
					{
						if (picked != null)
							StrangeEnergyMinionsCardsGen.Enchant(g2, s2, picked, "SW_003e");
					}))
			});
			cards["SW_060"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => ReduceRandomHand(g, c, s, IsNature, "SW_060t"))
				}
			});
			cards["SW_060t"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			cards["SW_067"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion minion)
						minion.HasTaunt = true;
				})
			});
			cards["SW_069"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable stored = RandomFrom(g, c.DeckZone);
						if (stored == null)
							return;
						c.SetasideZone.Add(c.DeckZone.Remove(stored));
						Generic.AddEnchantmentBlock(g, Cards.FromId("SW_069e"), (IPlayable)s, s, stored.Id);
					})
				}
			});
			cards["SW_069e"] = new CardDef(new Power
			{
				Enchant = new Enchant(),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Enchantment storedMarker) || storedMarker[StoredCard] <= 0 || c.HandZone.IsFull)
						return;
					if (!g.IdEntityDic.TryGetValue(storedMarker[StoredCard], out IPlayable stored) ||
						stored.Zone != c.SetasideZone)
						return;
					c.SetasideZone.Remove(stored);
					Generic.AddHandPhase.Invoke(c, stored);
				})
			});

			cards["SW_073"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Spell cast))
							return;
						Card[] pool = EmeraldDreamMechanics.FormatPool(g).Where(p => IsSpell(p) && p.Cost == cast.Card.Cost).ToArray();
						if (pool.Length > 0)
							AddCardToHand(c, s, pool[g.Random.Next(pool.Length)]);
					})
				}
			});
			cards["SW_074"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable original = RandomFrom(g, c.HandZone);
					if (original == null || c.HandZone.IsFull)
						return;
					IPlayable copy = Generic.Copy(c, s, original, Zone.HAND);
					if (copy != null)
						copy[GameTag.PREMIUM] = 1;
				})
			});

			cards["SW_078"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] dragons = EmeraldDreamMechanics.FormatPool(g).Where(p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON)).ToArray();
					if (dragons.Length == 0)
						return;
					foreach (IPlayable minion in c.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToArray())
					{
						int attack = minion[GameTag.ATK], health = minion[GameTag.HEALTH], cost = minion.Cost;
						Card dragon = dragons[g.Random.Next(dragons.Length)];
						g.OnRandomHappened(true);
						IPlayable transformed = Generic.ChangeEntityBlock(c, minion, dragon, true);
						if (transformed is Minion replacement)
						{
							replacement[GameTag.ATK] = attack;
							replacement[GameTag.HEALTH] = health;
							replacement.Cost = cost;
						}
					}
				})
			});

			cards["SW_080"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.TURN_START)
					{
						TriggerSource = TriggerSource.ALL,
						EitherTurn = true,
						SingleTask = new DrawTask()
					},
					new Trigger(TriggerType.TURN_END)
					{
						TriggerSource = TriggerSource.ALL,
						EitherTurn = true,
						SingleTask = new DrawTask()
					})
			});
			cards["SW_081"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion varian))
						return;
					DrawAndGrant(g, c, varian, p => p.Card.Rush, v => varian.IsRush = true);
					DrawAndGrant(g, c, varian, p => p.Card[GameTag.TAUNT] > 0, v => varian.HasTaunt = true);
					DrawAndGrant(g, c, varian, p => p.Card[GameTag.DIVINE_SHIELD] > 0, v => varian.HasDivineShield = true);
				})
			});

			cards["SW_087"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("SW_087e", EntityType.TARGET)
			});
			cards["SW_087e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => StormwindCardsGen.AddDelayedSteed(g, c, s))
			});
			cards["SW_087e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = new SummonTask("SW_087t")
				}
			});
			cards["SW_087t"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g, c, s, t, st) => AddDelayedSteed(g, c, s)) });

			cards["SW_097"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						for (int i = 0; i < 2; i++)
							Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, Cards.FromId("SW_097t")));
					})
				}
			});
			cards["SW_097t"] = new CardDef(new Power { TopdeckTask = new SummonTask("skele21") });

			cards["SW_111"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					OwnerCondition = (owner, sender) => sender is Spell spell && IsFire(spell.Card),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable card = RandomFrom(g, c.DeckZone.Where(p => p.Card.Type == CardType.SPELL));
						if (card != null)
							Generic.Draw(c, card);
					})
				}
			});
			cards["SW_305"] = new CardDef(new Power
			{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (s is Minion minion && minion.AttackDamage >= 4)
					minion.IsRush = true;
			})
			});
			cards["SW_310"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion dead = RandomFrom(g, c.GraveyardZone.OfType<Minion>().Where(m => m.Card.Deathrattle)) as Minion;
					if (dead != null)
						EmeraldDreamMechanics.AddCopy(c, s, dead.Card);
				})
			});
			cards["SW_317"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Minion source && t is Minion target)
						BreakingOutMechanics.Hit(source, target, source.AttackDamage, false);
				})
			});
			cards["SW_320"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 7; i++)
					{
						if (!c.BoardZone.IsFull)
							GoldwingMinionsCardsGen.Summon(g, c, s, Cards.FromId("SW_455t"));
						else
						{
							IPlayable rat = Entity.FromCard(c, Cards.FromId("SW_455t"));
							Generic.AddHandPhase.Invoke(c, rat);
							StrangeEnergyMinionsCardsGen.Enchant(g, s, rat, "SW_320e");
						}
					}
				})
			});
			cards["SW_320e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(4)) });

			cards["SW_400"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (ControlsQuest(c))
						DiscoverToHand(g, c, s, IsSpell);
				})
			});
			cards["SW_443"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("SW_443e", EntityType.TARGET)
			});
			cards["SW_443e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(7), Effects.TauntEff),
				DeathrattleTask = new SummonTask("SW_443t", SummonSide.DEATHRATTLE)
			});
			cards["SW_458"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("SW_458e", EntityType.TARGET)
			});
			cards["SW_458e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2),
					new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.SET, 1)),
				DeathrattleTask = new SummonTask("SW_458t", SummonSide.DEATHRATTLE)
			});
		}

		private static void DrawAndGrant(Game game, Controller controller, Minion source,
			Func<IPlayable, bool> filter, Action<Minion> grant)
		{
			IPlayable card = RandomFrom(game, controller.DeckZone.Where(filter));
			if (card == null)
				return;
			Generic.Draw(controller, card);
			grant(source);
		}

		private static void AddDelayedSteed(Game game, Controller controller, IEntity source)
		{
			Generic.AddEnchantmentBlock(game, Cards.FromId("SW_087e2"), (IPlayable)source, controller);
		}
	}
}
