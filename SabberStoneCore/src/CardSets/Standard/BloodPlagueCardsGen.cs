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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// family C: combat and deck effects. Rules from the snapshot text and replays
	///
	/// </summary>
	internal static class BloodPlagueCardsGen
	{
		private static readonly string[] Plagues = { "TTN_450t", "TTN_450t2", "TTN_450t3" };

		/// <summary>Hysteria: the most attacks one cast makes (Hearthstone Wiki; replays show at most 5).</summary>
		private const int HysteriaMaxAttacks = 30;

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static void ShuffleCard(Controller owner, IEntity source, string cardId) =>
			Generic.ShuffleIntoDeck.Invoke(owner, source, Entity.FromCard(owner, Cards.FromId(cardId)));

		/// <summary>An attack made inside a spell or a trigger: no exhaustion, deaths are left to the caller.</summary>
		private static void Attack(Game g, Minion attacker, ICharacter defender, bool skipDeathPhase)
		{
			Controller owner = attacker.Controller;
			EventMetaData outer = g.CurrentEventData;
			Generic.AttackBlock.Invoke(owner, attacker, defender, true, skipDeathPhase);
			owner.NumOptionsPlayedThisTurn--;
			g.CurrentEventData = outer;
		}

		/// <summary>
		/// Hysteria: the target attacks a random minion of either side (never itself, never a mortally wounded one;
		/// Taunt and Stealth are not looked at) until it is dead. Deaths are processed once, after the last attack.
		/// </summary>
		private static void Hysteria(Game g, IPlayable target)
		{
			if (!(target is Minion attacker) || attacker.Zone?.Type != Zone.PLAY)
				return;
			for (int i = 0; i < HysteriaMaxAttacks && !attacker.IsDead; i++)
			{
				List<Minion> pool = M74.Row(attacker.Controller).Concat(M74.Row(attacker.Controller.Opponent))
					.Where(m => m != attacker && !m.IsDead && !m.Untouchable).ToList();
				if (pool.Count == 0)
					break;
				Attack(g, attacker, M74.RandomOf(g, pool), true);
			}
		}

		/// <summary>
		/// Devouring Swarm: each friendly minion attacks the target in board order until the target is dead; the minions
		/// that died come back to the hand as new cards after the deaths are processed.
		/// </summary>
		private static void DevouringSwarm(Game g, Controller c, IEntity source, IPlayable target)
		{
			if (!(target is Minion victim) || victim.Zone?.Type != Zone.PLAY)
				return;
			Minion[] attackers = M74.Row(c);
			foreach (Minion attacker in attackers)
			{
				if (victim.IsDead)
					break;
				if (attacker.IsDead || attacker.Zone?.Type != Zone.PLAY)
					continue;
				Attack(g, attacker, victim, true);
			}
			g.DeathProcessingAndAuraUpdate();
			foreach (Minion attacker in attackers)
				if (attacker.Zone?.Type == Zone.GRAVEYARD)
					M85.AddToHand(c, source, attacker.Card);
		}

		/// <summary>T.N.T. (drawn): a random card other than T.N.T. in the board, then the hand, then the deck is destroyed.</summary>
		private static void Tnt(Game g, Controller c)
		{
			M74.RandomOf(g, M74.Row(c).Where(m => !m.ToBeDestroyed).ToList())?.Destroy();
			IPlayable inHand = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Id != "WW_372t").ToList());
			if (inHand != null)
				c.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, c.HandZone.Remove(inHand)));
			IPlayable inDeck = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Id != "WW_372t").ToList());
			if (inDeck != null)
				c.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, c.DeckZone.Remove(inDeck)));
		}

		/// <summary>Kurtrus: six shots of 2 damage at random minions in the enemy hand; minions that reach 0 Health die.</summary>
		private static void Shots(Game g, Controller c)
		{
			Controller enemy = c.Opponent;
			for (int i = 0; i < 6; i++)
			{
				Minion shot = M74.RandomOf(g, enemy.HandZone.OfType<Minion>().Where(m => m.Health > 0).ToList());
				if (shot == null)
					break;
				shot.Damage += 2;
			}
			foreach (Minion dead in enemy.HandZone.OfType<Minion>().Where(m => m.Health <= 0).ToList())
			{
				enemy.GraveyardZone.Add(enemy.HandZone.Remove(dead));
				dead.Damage = 0;
			}
		}

		/// <summary>Briarspawn Drake: attack a random enemy minion; the damage beyond its Health hits the enemy hero.</summary>
		private static void DrakeAttack(Game g, Controller c, Minion drake)
		{
			List<Minion> enemies = M85.EnemyMinions(c);
			if (enemies.Count == 0 || drake.IsDead || drake.Zone?.Type != Zone.PLAY)
				return;
			Minion defender = M74.RandomOf(g, enemies);
			int excess = defender.HasDivineShield ? 0 : Math.Max(0, drake.AttackDamage - Math.Max(0, defender.Health));
			Attack(g, drake, defender, false);
			if (excess > 0)
				M85.Hit(drake, c.Opponent.Hero, excess, false);
		}

		/// <summary>Observer of Mysteries: casts two random Secrets; the enchantment remembers them (TAG_SCRIPT_DATA_NUM_1, _2).</summary>
		private static void CastSecrets(Game g, Controller c, IEntity source)
		{
			var before = new HashSet<int>(c.SecretZone.Select(s => s.Id));
			for (int i = 0; i < 2; i++)
				new CastRandomSpellTask(card => card.IsSecret).Process(g, c, source, null);
			int[] cast = c.SecretZone.Select(s => s.Id).Where(id => !before.Contains(id)).ToArray();
			Generic.AddEnchantmentBlock(g, Cards.FromId("TOY_520e"), (IPlayable)source, c,
				cast.Length > 0 ? cast[0] : -1, cast.Length > 1 ? cast[1] : -1);
		}

		/// <summary>The Secrets the Observer cast are destroyed if they are still there; the enchantment goes away.</summary>
		private static void DestroySecrets(Game g, Enchantment e)
		{
			foreach (int id in new[] { e.ScriptTag1, e.ScriptTag2 })
				if (id > 0 && g.IdEntityDic.TryGetValue(id, out IPlayable secret) && secret.Zone?.Type == Zone.SECRET)
					secret.Controller.GraveyardZone.Add(secret.Zone.Remove(secret));
			e.Remove();
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [YOP_006] Hysteria - Choose an enemy minion. It attacks random minions until it dies.
			cards["YOP_006"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Hysteria(g, t))
			});

			// [WW_372] Boomboss Tho'grun - Battlecry: Shuffle 3 T.N.T. into your opponent's deck.
			cards["WW_372"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						ShuffleCard(c.Opponent, s, "WW_372t");
				})
			});
			// [WW_372t] T.N.T. - Casts When Drawn: Destroy a random card in your hand, deck, and board (except T.N.T.).
			cards["WW_372t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) => Tnt(g, c))
			});

			// [TTN_454] Down with the Ship - Deal $3 damage. Shuffle two random Plagues into your opponent's deck.
			cards["TTN_454"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter target)
						M85.Hit(s, target, 3);
					for (int i = 0; i < 2; i++)
					{
						g.OnRandomHappened(true);
						ShuffleCard(c.Opponent, s, Plagues[g.Random.Next(Plagues.Length)]);
					}
				})
			});

			// [TTN_850] Helya - Battlecry: Shuffle all three Plagues into your opponent's deck. Plagues they draw this game are unending.
			// Replays: Blood, Frost, Unholy in that order; the enchantment on the owner shuffles one copy of every Plague
			// the opponent draws (one trigger per enchantment).
			cards["TTN_850"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string plague in new[] { "TTN_450t", "TTN_450t3", "TTN_450t2" })
						ShuffleCard(c.Opponent, s, plague);
					Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_850e1"), (IPlayable)s, c);
				})
			});
			cards["TTN_850e1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.ENEMY,
					Condition = new SelfCondition(p => Plagues.Contains(p.Card.Id)),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable drawn)
							ShuffleCard(drawn.Controller, s, drawn.Card.Id);
					})
				}
			});

			// [MAW_005] Framester - Battlecry: Shuffle 3 'Framed' cards into the opponent's deck.
			cards["MAW_005"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						ShuffleCard(c.Opponent, s, "MAW_005t");
				})
			});
			// [MAW_005t] Framed - Casts When Drawn. Overload: (2). The drawer overloads.
			cards["MAW_005t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) => Generic.OverloadBlock(c, (IPlayable)s, g.History))
			});

			// [SW_460] Devouring Swarm - Choose an enemy minion. Your minions attack it, then return any that die to your hand.
			cards["SW_460"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DevouringSwarm(g, c, s, t))
			});

			// [WW_401] Gunslinger Kurtrus - Battlecry: If your deck started with no duplicates, fire six 2 damage shots at minions in the enemy's hand.
			cards["WW_401"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (MovementOfEnvyCardsGen.DeckStartedWithoutDuplicates(c))
						Shots(g, c);
				})
			});

			// [BAR_550] Galloping Savior - Secret: After your opponent plays three cards in a turn, summon a 3/4 Steed with Taunt.
			cards["BAR_550"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.ENEMY,
					Condition = new SelfCondition(p => p.Controller.NumCardsPlayedThisTurn >= 3),
					SingleTask = ComplexTask.Secret(new SummonTask("BAR_550t"))
				}
			});
			cards["BAR_550t"] = new CardDef();

			// [EDR_453] Briarspawn Drake - At the end of your turn, attack a random enemy minion (excess damage hits the enemy hero).
			cards["EDR_453"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) => DrakeAttack(g, c, (Minion)s))
				}
			});

			// [TOY_520] Observer of Mysteries - Battlecry: Cast 2 random Secrets. At the start of your turn, destroy them.
			// Replays: the Secrets are created in the Secret zone, TOY_520e goes on the player; at the start of the owner's turn
			// the Secrets still there go to the graveyard and the enchantment with them.
			cards["TOY_520"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CastSecrets(g, c, s))
			});
			cards["TOY_520e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => DestroySecrets(g, (Enchantment)s))
				}
			});

			// [TLC_482] Slagclaw - Battlecry: Summon two 2/1 Sizzling Cinders. Kindred: Trigger your Sizzling Cinders' Deathrattles.
			// Replays: the Deathrattles go off one Cinder after the other in board order, the new ones last.
			cards["TLC_482"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						M85.Summon(g, c, s, Cards.FromId("TLC_249"));
					int count = M64.KindredCount(c, ((IPlayable)s).Card);
					if (count == 0)
						return;
					for (int repeat = 0; repeat < count; repeat++)
						foreach (Minion cinder in M74.Row(c).Where(m => m.Card.Id == "TLC_249").ToList())
							new ActivateDeathrattleTask(EntityType.TARGET).Process(g, c, s, cinder);
				})
			});

			// [EDR_813] Morbid Swarm - Choose One - Summon two 1/1 Ants; or Spend 2 Corpses to deal $4 damage to a minion.
			cards["EDR_813"] = new CardDef(new Power());
			cards["EDR_813a"] = new CardDef(new Power { PowerTask = new SummonTask("EDR_813at", 2) });
			cards["EDR_813at"] = new CardDef();
			cards["EDR_813b"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion target && c.TrySpendCorpses(2))
						M85.Hit(s, target, 4);
				})
			});
		}
	}
}
