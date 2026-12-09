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
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;
using P63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Location cards. The activation effect is the PowerTask
	/// (ActivateLocationTask runs it); a reopen condition is the location's Trigger, live while it is on the board;
	/// a Deathrattle resolves when the last Durability is spent (see <see cref="LocationMechanics"/>).
	/// </summary>
	internal static class LocationsCardsGen
	{
		/// <summary>The drawn card of Knickknack Shack and the turn it was drawn (server: TAG_SCRIPT_DATA_NUM_1).</summary>
		private const GameTag ShackCard = GameTag.TAG_SCRIPT_DATA_NUM_2;
		private const GameTag ShackTurn = (GameTag)90081; // engine-only

		/// <summary>Uses of Amirdrassil so far (server: TAG_SCRIPT_DATA_NUM_1 = next N).</summary>
		private const GameTag AmirdrassilUses = GameTag.TAG_SCRIPT_DATA_NUM_2;

		/// <summary>AssetId of the Dragon a Horrible Egg hatches into.</summary>
		private const GameTag EggCard = GameTag.TAG_SCRIPT_DATA_NUM_1;

		/// <summary>Card tags of build 255130 that the engine has no enum member for.</summary>
		private const GameTag Zerg = (GameTag)3457;
		private const GameTag Protoss = (GameTag)3469;

		private const int FireSpellSchool = 2;
		private const int FelSpellSchool = 7;

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			Simple(cards);
			Reopen(cards);
			NextCard(cards);
			Summons(cards);
			Hand(cards);
		}

		private static Minion Summon(Game g, Controller c, IEntity source, Card card, int atk = -1, int health = -1)
		{
			if (card == null || c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, card);
			if (atk >= 0)
			{
				minion[GameTag.ATK] = atk;
				minion[GameTag.HEALTH] = health;
			}
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion;
		}

		private static bool CastSchool(IEntity spell, int school) =>
			spell is Spell s && s.Card[GameTag.SPELL_SCHOOL] == school;

		private static void Simple(Dictionary<string, CardDef> cards)
		{
			// [REV_990] / [CORE_REV_990] Sanguine Depths - (Location) Deal 1 damage to a minion and give it +2 Attack.
			foreach (string id in new[] { "REV_990", "CORE_REV_990" })
				cards[id] = new CardDef(new Power
				{
					PowerTask = ComplexTask.Create(
						new DamageTask(1, EntityType.TARGET),
						new AddEnchantmentTask("REV_990e", EntityType.TARGET))
				});
			cards["REV_990e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });

			// [JAIL_877] Underbelly Network - (Location) Summon a 2/1 Rat with "Deathrattle: Draw a card."
			L.Untargeted("JAIL_877");
			cards["JAIL_877"] = new CardDef(new Power { PowerTask = new SummonTask("JAIL_877t") });
			cards["JAIL_877t"] = new CardDef(new Power { DeathrattleTask = new DrawTask() });

			// [SC_019] Ultralisk Cavern - (Location) Deal 1 damage to all enemies.
			// Deathrattle: Summon an 8/8 Ultralisk with Rush (SC_006).
			L.Untargeted("SC_019");
			cards["SC_019"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.ENEMIES),
				DeathrattleTask = new SummonTask("SC_006", SummonSide.DEATHRATTLE)
			});
			cards["SC_006"] = new CardDef();

			// [SC_000] Spawning Pool - (Location) Get a 1/1 Zergling.
			// Deathrattle: Your Zerg minions have Rush this turn (player enchantment SC_000te, Rush SC_000te2).
			L.Untargeted("SC_000");
			cards["SC_000"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("SC_010", EntityType.HAND),
				DeathrattleTask = new AddEnchantmentTask("SC_000te", EntityType.CONTROLLER)
			});
			cards["SC_000te"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, "SC_000te2")
				{
					Condition = new SelfCondition(p => p.Card[Zerg] == 1),
					RemoveTrigger = (TriggerType.TURN_END, null)
				}
			});
			cards["SC_000te2"] = new CardDef(new Power { Enchant = new Enchant(GameTag.RUSH, EffectOperator.SET, 1) });

			// [CATA_584] Erupting Volcano - (Location) Deal 3 damage randomly split among enemies.
			// If you've played a Fire spell this turn, deal 3 more.
			L.Untargeted("CATA_584");
			cards["CATA_584"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new EnqueueTask(3, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)),
					new CustomTask((g, c, s, t, st) =>
					{
						if (c.CardsPlayedThisTurn.Any(card =>
							    card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == FireSpellSchool))
							g.TaskQueue.Enqueue(new EnqueueTask(3, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)),
								c, s, null);
					}))
			});

			// [TOY_850] Magical Dollhouse - (Location) Gain Spell Damage +1 this turn only.
			L.Untargeted("TOY_850");
			cards["TOY_850"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TOY_850e", EntityType.CONTROLLER) });
			// A one-turn enchantment can't sit on a controller (Game.MainCleanUp looks one-turn effects up by entity
			// id), so the bonus is a controller aura removed at the end of the turn.
			cards["TOY_850e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1))
				{
					RemoveTrigger = (TriggerType.TURN_END, null)
				}
			});

			// [CATA_301] Ruby Sanctum - (Location) Your next Healing effect this turn deals damage instead.
			// The aura is consumed by the first heal it turns into damage (Character.TakeHeal).
			L.Untargeted("CATA_301");
			cards["CATA_301"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("CATA_301e", EntityType.CONTROLLER) });
			cards["CATA_301e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.HEALING_DOES_DAMAGE, EffectOperator.SET, 1))
				{
					RemoveTrigger = (TriggerType.TURN_END, null)
				}
			});

			// [REV_333] Hedge Maze - (Location) Trigger a friendly minion's Deathrattle.
			L.Targets("REV_333", (l, t) => L.IsFriendlyMinion(l, t) && ((Minion)t).HasDeathrattle);
			cards["REV_333"] = new CardDef(new Power { PowerTask = new ActivateDeathrattleTask(EntityType.TARGET) });
		}

		private static void Reopen(Dictionary<string, CardDef> cards)
		{
			// [VAC_334] Knickknack Shack - (Location) Draw a card. If you play it this turn, reopen this.
			// Replays: the reopen trigger resolves inside the drawn card's PLAY block after its POWER (after play).
			L.Untargeted("VAC_334");
			cards["VAC_334"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn != null)
					{
						s[ShackCard] = drawn.Id;
						s[ShackTurn] = g.Turn;
					}
				}),
				Trigger = L.ReopenTrigger(TriggerType.AFTER_PLAY_CARD, TriggerSource.FRIENDLY,
					(shack, played) => played != null && played.Id == shack[ShackCard] &&
					                   shack[ShackTurn] == shack.Game.Turn)
			});

			// [VAC_425] Horizon's Edge - (Location) Deal 3 damage randomly split among all enemies.
			// After a friendly minion dies, reopen this.
			L.Untargeted("VAC_425");
			cards["VAC_425"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(3, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)),
				Trigger = L.ReopenTrigger(TriggerType.DEATH, TriggerSource.MINIONS)
			});

			// [VAC_929] Dangerous Cliffside - (Location) Summon two 1/1 Pirates with Charge (VAC_926t).
			// After your hero attacks, reopen this.
			L.Untargeted("VAC_929");
			cards["VAC_929"] = new CardDef(new Power
			{
				PowerTask = new SummonTask("VAC_926t", 2),
				Trigger = L.ReopenTrigger(TriggerType.AFTER_ATTACK, TriggerSource.HERO)
			});

			// [VAC_522] Tide Pools - (Location) Discover a spell that costs (3) or less. After you cast a spell, reopen.
			L.Untargeted("VAC_522");
			cards["VAC_522"] = new CardDef(new Power
			{
				PowerTask = new DiscoverTask(CardType.SPELL, CardClass.INVALID, (GameTag.COST, RelaSign.LEQ, 3)),
				Trigger = L.ReopenTrigger(TriggerType.AFTER_CAST, TriggerSource.FRIENDLY)
			});

			// [VAC_517] Hiking Trail - (Location) Discover a Taunt minion. After you gain Armor, reopen this.
			L.Untargeted("VAC_517");
			cards["VAC_517"] = new CardDef(new Power
			{
				PowerTask = new DiscoverTask(CardType.MINION, CardClass.INVALID, (GameTag.TAUNT, RelaSign.EQ, 1)),
				Trigger = L.ReopenTrigger(TriggerType.ARMOR, TriggerSource.FRIENDLY)
			});

			// [CATA_527] Nespirah, Enthralled - (Location) Deal 1 damage (any character: a hero in the replays).
			// After you cast a Fel spell, reopen. Deathrattle: Summon Nespirah, Unshackled.
			L.Targets("CATA_527", L.IsCharacter);
			cards["CATA_527"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.TARGET),
				Trigger = L.ReopenTrigger(TriggerType.AFTER_CAST, TriggerSource.FRIENDLY,
					(l, spell) => CastSchool(spell, FelSpellSchool)),
				DeathrattleTask = new SummonTask("CATA_527t2", SummonSide.DEATHRATTLE)
			});
			// [CATA_527t2] Nespirah, Unshackled - After you cast a Fel spell, get a random non-Colossal Naga. It costs (1).
			cards["CATA_527t2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => CastSchool(p, FelSpellSchool)),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Card naga = P63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.NAGA) &&
						                                   p[GameTag.COLOSSAL] == 0 && p.Implemented);
						if (naga == null || c.HandZone.IsFull)
							return;
						IPlayable entity = Entity.FromCard(c, naga);
						entity[GameTag.DISPLAYED_CREATOR] = s.Id;
						Generic.AddHandPhase.Invoke(c, entity);
						Effects.SetCost(1).ApplyAuraTo(entity);
					})
				}
			});
		}

		private static void NextCard(Dictionary<string, CardDef> cards)
		{
			// [VAC_409] Parrot Sanctuary - (Location) Your next Battlecry minion costs (1) less.
			// After you play a Battlecry minion, reopen this.
			L.Untargeted("VAC_409");
			cards["VAC_409"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("VAC_409e", EntityType.CONTROLLER),
				Trigger = L.ReopenTrigger(TriggerType.AFTER_PLAY_MINION, TriggerSource.FRIENDLY,
					(l, m) => m is Minion minion && minion.HasBattleCry)
			});
			cards["VAC_409e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = SelfCondition.IsBattlecryMinion,
					RemoveTrigger = (TriggerType.PLAY_MINION, SelfCondition.IsBattlecryMinion)
				}
			});

			// [SC_751] Warp Gate - (Location) Your next Protoss minion costs (3) less.
			L.Untargeted("SC_751");
			var protossMinion = new SelfCondition(p => p is Minion && p.Card[Protoss] == 1);
			cards["SC_751"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("SC_751e", EntityType.CONTROLLER) });
			cards["SC_751e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
				{
					Condition = protossMinion,
					RemoveTrigger = (TriggerType.PLAY_MINION, protossMinion)
				}
			});
			// [SC_751t] Zealot - Charge (keyword only).
			cards["SC_751t"] = new CardDef();

			// [TOY_507] Fairy Tale Forest - (Location) Draw a Battlecry minion. It costs (1) less.
			L.Untargeted("TOY_507");
			cards["TOY_507"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(1, SelfCondition.IsBattlecryMinion),
					new ApplyEffectTask(EntityType.STACK, Effects.ReduceCost(1)))
			});
		}

		private static void Summons(Dictionary<string, CardDef> cards)
		{
			// [FIR_907] Amirdrassil - (Location) Summon an N-Cost minion. Gain N Armor. Draw N cards.
			// Refresh N Mana Crystals. (Improves each use!) N starts at 1.
			L.Untargeted("FIR_907");
			cards["FIR_907"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int n = s[AmirdrassilUses] + 1;
					s[AmirdrassilUses] = n;
					Summon(g, c, s, P63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == n && p.Implemented));
					g.TaskQueue.Enqueue(ComplexTask.Create(
						new ArmorTask(n),
						new DrawTask(n),
						new CustomTask((g2, c2, s2, t2, st2) => c2.UsedMana = Math.Max(0, c2.UsedMana - n))), c, s, null);
				})
			});

			// [TTN_465] Forge of Wills - (Location) Choose a friendly minion. Summon a Giant with its stats and Rush.
			L.Targets("TTN_465", L.IsFriendlyMinion);
			cards["TTN_465"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target)
						Summon(g, c, s, Cards.FromId("TTN_465t"), target.AttackDamage, target.Health);
				})
			});
			cards["TTN_465t"] = new CardDef();

			// [JAIL_511] Spire of Solitude - (Location) Summon a Demon with stats equal to your hand size.
			// It attacks a random enemy minion (Immune this turn, JAIL_511e).
			L.Untargeted("JAIL_511");
			cards["JAIL_511"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int size = c.HandZone.Count;
					Minion demon = Summon(g, c, s, Cards.FromId("JAIL_511t"), size, size);
					if (demon == null)
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_511e"), (IPlayable)s, demon, 0, 0, 0);
					List<Minion> enemies = c.Opponent.BoardZone
						.Where(m => !m.IsDead && !m.ToBeDestroyed && !m.Untouchable).ToList();
					if (enemies.Count == 0 || demon.IsDead)
						return;
					g.OnRandomHappened(true);
					Minion defender = enemies[g.Random.Next(enemies.Count)];
					EventMetaData outer = g.CurrentEventData;
					Generic.AttackBlock.Invoke(c, demon, defender, true, false);
					c.NumOptionsPlayedThisTurn--;
					g.CurrentEventData = outer;
				})
			});
			cards["JAIL_511e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } });
			cards["JAIL_511t"] = new CardDef();

			// [EDR_454] Clutch of Corruption - (Location) Choose a friendly Dragon.
			// Summon a 0/2 Egg that hatches into a copy of it (EDR_454t "Deathrattle: Summon {0}").
			L.Targets("EDR_454", (l, t) => L.IsFriendlyMinion(l, t) && t.Card.IsRace(Race.DRAGON));
			cards["EDR_454"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion dragon) || c.BoardZone.IsFull)
						return;
					var egg = (Minion)Entity.FromCard(c, Cards.FromId("EDR_454t"));
					egg[EggCard] = dragon.Card.AssetId;
					// The snapshot egg prints no DEATHRATTLE tag: the hatch is the entity's own.
					egg.HasDeathrattle = true;
					Generic.SummonBlock.Invoke(g, egg, -1, s);
				})
			});
			cards["EDR_454t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s[EggCard] > 0 && !c.BoardZone.IsFull)
						Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(c, g.ResolveCard(s[EggCard])),
							Math.Min(((Minion)s).LastBoardPosition, c.BoardZone.Count), s);
				})
			});
		}

		private static void Hand(Dictionary<string, CardDef> cards)
		{
			// [WON_103] Chamber of Viscidus - (Location) Look at 3 cards in your hand and choose one to discard.
			// Draw two cards. Replays (509 activations): the 3 are random hand cards (all of them below 3).
			L.Untargeted("WON_103");
			cards["WON_103"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<int> hand = c.HandZone.Select(p => p.Id).ToList();
					if (hand.Count == 0)
					{
						g.TaskQueue.Enqueue(new DrawTask(2), c, s, null);
						return;
					}
					if (hand.Count > 3)
					{
						g.OnRandomHappened(true);
						var shown = new List<int>(3);
						while (shown.Count < 3)
						{
							int i = g.Random.Next(hand.Count);
							shown.Add(hand[i]);
							hand.RemoveAt(i);
						}
						hand = shown;
					}
					Generic.QueueChoice(c, new Choice(c)
					{
						ChoiceType = ChoiceType.GENERAL,
						ChoiceAction = ChoiceAction.STACK,
						Choices = hand,
						SourceId = s.Id,
						AfterChooseTask = new CustomTask((cg, cc, cs, ct, cst) =>
						{
							if (ct != null && ct.Controller == cc && ct.Zone?.Type == Zone.HAND)
								Generic.DiscardBlock.Invoke(cc, ct);
							Generic.Draw(cc);
							Generic.Draw(cc);
						})
					});
				})
			});

			// [MIS_919] Puppet Theatre - (Location) Choose an enemy minion. Get a 1/1 copy of it that costs (1).
			L.Targets("MIS_919", L.IsEnemyMinion);
			cards["MIS_919"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new CopyTask(EntityType.TARGET, Zone.HAND, addToStack: true),
					new AddEnchantmentTask("MIS_919e", EntityType.STACK),
					new AddAuraEffect(Effects.SetCost(1), EntityType.STACK))
			});
			cards["MIS_919e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) });

			// [JAIL_987] Low Security Wing - (Location) Get a random Shaman minion.
			// It's locked in your hand until you play another card (JAIL_987e, LocationMechanics.IsLocked).
			L.Untargeted("JAIL_987");
			cards["JAIL_987"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = P63.RandomCard(g, p => p.Type == CardType.MINION && p.Class == CardClass.SHAMAN &&
					                                   p.Collectible && p.Implemented);
					if (card == null || c.HandZone.IsFull)
						return;
					IPlayable entity = Entity.FromCard(c, card);
					entity[GameTag.DISPLAYED_CREATOR] = s.Id;
					Generic.AddHandPhase.Invoke(c, entity);
					entity[L.LockedSince] = c.PlayHistory.Count + 1;
				})
			});
		}
	}
}
