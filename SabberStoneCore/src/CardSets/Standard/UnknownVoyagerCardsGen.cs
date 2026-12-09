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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Effects for collectible cards from The Lost City of Un’Goro.</summary>
	internal static class UnknownVoyagerCardsGen
	{
		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_055] Unknown Voyager - After this survives damage, transform into a random 7-Cost minion.
			cards["TIME_055"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.FRENZY)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion minion) || minion.ToBeDestroyed)
							return;
						Card replacement = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 7);
						if (replacement != null)
							Generic.ChangeEntityBlock(c, minion, replacement, true);
					})
				}
			});

			// [TIME_EVENT_997] Welcome Home! - Reopen a location and give it the listed Deathrattle.
			cards["TIME_EVENT_997"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_LOCATION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Location location) || location.Zone != location.Controller.BoardZone)
						return;
					location.IsExhausted = false;
					location.ReadyTurn = g.Turn;
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_EVENT_997e"), (IPlayable)s, location);
				})
			});
			cards["TIME_EVENT_997e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M85.Summon(g, c, s, M85.RandomMinionOfCost(g, 3)))
			});

			// [TLC_256] Marshland Thresher - After you cast a spell, gain Divine Shield.
			cards["TLC_256"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.SOURCE)
				}
			});

			// [TLC_827] Grazing Stegodon - At the end of your turn, gain +1 Attack in any zone.
			// HAND_OR_DECK covers cards outside play; a second PLAY trigger is needed
			// because TriggerActivation deliberately has no HAND_OR_DECK_OR_PLAY value.
			ISimpleTask stegodonAttack = new CustomTask((g, c, s, t, st) =>
			{
				// HAND_OR_DECK triggers run against the Playable card entity, not an
				// ICharacter.  ATK is a Playable attribute, so applying the native
				// effect here preserves the +1 when the card later enters play.
				if (s is Playable playable && playable.Card.Type == CardType.MINION)
					Effects.Attack_N(1).ApplyTo(playable);
			});
			cards["TLC_827"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.TURN_END)
					{
						TriggerActivation = TriggerActivation.HAND_OR_DECK,
						SingleTask = stegodonAttack
					},
					new Trigger(TriggerType.TURN_END)
					{
						TriggerActivation = TriggerActivation.PLAY,
						SingleTask = stegodonAttack
					})
			});
			cards["TLC_827e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [TLC_840] Gorishi Tunneler - After it attacks, deal 2 damage to the enemy hero.
			cards["TLC_840"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) => M86.Hit(s, c.Opponent.Hero, 2))
				}
			});

			// [TTN_078] Observer of Myths - A larger friendly summon gives the board +1 Attack.
			cards["TTN_078"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY_EVENT_SOURCE,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion observer) || !(t is Minion summoned) || summoned is Location ||
							summoned == observer || summoned.AttackDamage <= observer.AttackDamage)
							return;
						foreach (Minion minion in M74.Row(c))
							M74.Enchant(g, s, minion, "TTN_078e");
					})
				}
			});
			cards["TTN_078e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [WW_427] Sunset Volley - Ten random-split damage, then a random 10-Cost minion.
			cards["WW_427"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					// Each DamageRandomTargets call chooses one live enemy.  Enqueue ten
					// calls to model the native random split; WW_427 is immune to
					// Spell Damage, so the one-damage pings remain one each.
					new EnqueueTask(10, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)),
					new CustomTask((g, c, s, t, st) =>
						M85.Summon(g, c, s, M85.RandomMinionOfCost(g, 10)))
				)
			});

			// Both Warmaul Challenger printings share the same Battlecry implementation.
			cards["CORE_BT_120"] = WarmaulChallenger();

			// [CORE_SW_442] Void Shard - Deal 4 spell damage (native Lifesteal metadata handles healing).
			cards["CORE_SW_442"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				PowerTask = new DamageTask(4, EntityType.TARGET, true)
			});

			// [CORE_TTN_866] Mythical Terror - Force each enemy minion to attack this at turn end.
			cards["CORE_TTN_866"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion defender) || defender.ToBeDestroyed)
							return;
						EventMetaData saved = g.CurrentEventData;
						try
						{
							// GetAll/Row is appearance order. Forced attacks intentionally
							// bypass ordinary frozen/CantAttack restrictions via skipPrePhase.
							foreach (Minion attacker in M74.Row(c.Opponent).ToList())
							{
								if (defender.ToBeDestroyed || attacker.ToBeDestroyed || attacker.Zone?.Type != Zone.PLAY)
									continue;
								Generic.AttackBlock.Invoke(c.Opponent, attacker, defender, true, false);
							}
						}
						finally
						{
							g.CurrentEventData = saved;
						}
					})
				}
			});

			// [DINO_433] Guard Duty - One random Taunt minion of each listed cost.
			cards["DINO_433"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (int cost in new[] { 6, 4, 2 })
						M85.Summon(g, c, s, M85.RandomMinionOfCost(g, cost, p => p[GameTag.TAUNT] > 0));
				})
			});

			// [DMF_532] Circus Amalgam is a pure keyword/race card; metadata supplies Taunt and all races.
			cards["DMF_532"] = new CardDef();

			// [EDR_262] Spirit Bond - Deal 3 to a minion; summon the 3/2 Rush Wolf if it dies.
			// The Emerald Dream token is the existing EDR_850pe Playful Pup used by EDR_263.
			cards["EDR_262"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || target is Location)
						return;
					M86.Hit(s, target, 3);
					bool died = target.ToBeDestroyed || target.Health <= 0;
					if (!died)
						return;
					// Resolve the death before checking board space: the spell summons
					// only after the target has actually left the board.
					g.DeathProcessingAndAuraUpdate();
					if (c.BoardZone.FreeSpace > 0)
						M85.Summon(g, c, s, Cards.FromId("EDR_850pe"));
				})
			});

			// [EDR_273] Symbiosis - Discover a Choose One card from a different class.
			cards["EDR_273"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] choices = M64.DiscoverChoices(g, c,
						p => p.ChooseOne && !Cards.IsClassCard(p, c.HeroClass),
						anyClass: true);
					if (choices.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
				})
			});

			// [EDR_491] Archdruid of Thorns - copy the deathrattles of this turn's friendly deaths.
			cards["EDR_491"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion recipient) || c.FriendlyDeathrattlesThisTurn.Count == 0)
						return;
					foreach (var deathrattle in c.FriendlyDeathrattlesThisTurn)
						CaptureDeathrattle(g, c, recipient, deathrattle);
				})
			});
			cards["EDR_491e"] = new CardDef(new Power { DeathrattleTask = ActivateCapturedDeathrattleTask.Task });

			// [EDR_495] Twisted Treant - each player loses 2 Attack from one random hand minion.
			cards["EDR_495"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller owner in new[] { c, c.Opponent })
					{
						IPlayable target = M74.RandomOf(g, owner.HandZone
							.Where(p => p.Card.Type == CardType.MINION).ToList());
						if (target != null)
							M74.Enchant(g, s, target, "EDR_495e");
					}
				})
			});
			cards["EDR_495e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(-2)) });

			// [EDR_890] Nightmare Dragonkin - reduce the right-most hand card by 2.
			cards["EDR_890"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable rightmost = c.HandZone.LastOrDefault();
					if (rightmost != null)
						M85.ReduceCost(g, s, rightmost, 2);
				})
			});

		}

		internal static CardDef WarmaulChallenger()
		{
			return new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion challenger) || !(t is Minion target) || target is Location)
						return;

					EventMetaData saved = g.CurrentEventData;
					try
					{
						while (challenger.Zone?.Type == Zone.PLAY && target.Zone?.Type == Zone.PLAY &&
								!challenger.ToBeDestroyed && !target.ToBeDestroyed)
						{
							if (challenger.AttackDamage <= 0 && target.AttackDamage <= 0)
								break;

							int challengerHealth = challenger.Health;
							int targetHealth = target.Health;
							int challengerAttack = challenger.AttackDamage;
							int targetAttack = target.AttackDamage;
							bool challengerShield = challenger.HasDivineShield;
							bool targetShield = target.HasDivineShield;
							bool challengerImmune = challenger.IsImmune;
							bool targetImmune = target.IsImmune;

							// Reactive effects can make AttackBlock complete without damage. Stop
							// when neither combatant was hurt, lost a shield, or became vulnerable.
							if (!Generic.AttackBlock.Invoke(c, challenger, target, true, false))
								break;

							bool damaged = challenger.Health < challengerHealth || target.Health < targetHealth;
							bool shieldBroken = challengerShield && !challenger.HasDivineShield ||
								targetShield && !target.HasDivineShield;
							bool madeVulnerable = challengerImmune && !challenger.IsImmune ||
								targetImmune && !target.IsImmune;
							bool gainedAttack = challengerAttack <= 0 && challenger.AttackDamage > 0 ||
								targetAttack <= 0 && target.AttackDamage > 0;
							if (!damaged && !shieldBroken && !madeVulnerable && !gainedAttack)
								break;
						}
					}
					finally
					{
						g.CurrentEventData = saved;
					}
				})
			});
		}

		private static void CaptureDeathrattle(Game g, Controller c, Minion recipient,
			(Card Effect, Card Captured, int Script1, int Script2) deathrattle)
		{
			// Keep both the effect card and its captured payload.  The tuple is
			// recorded before the death trigger removes or mutates the source.
			Enchantment copy = Enchantment.GetInstance(c, recipient, recipient, Cards.FromId("EDR_491e"),
				deathrattle.Script1, deathrattle.Script2);
			copy.CapturedCard = deathrattle.Captured;
			copy.CapturedDeathrattleCard = deathrattle.Effect;
		}

	}
}
