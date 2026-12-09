// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
	/// <summary>
	/// Effects for Void Soul (JAIL_730), Plague (TTN_736) and Concoction (RLK_568).
	/// Engine-only controller tags: 90602 Void Soul level, 90603 pending Frost Fever.
	/// </summary>
	internal static class ThirdCardsGen
	{
		private const GameTag VoidSoulLevel = (GameTag)90602;
		private const GameTag FrostFever = (GameTag)90603;

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		// ---------------- Frost Plague: the next card costs 1 more per pending Frost Fever (never above 10) ----------------

		internal static int FrostFeverCost(IPlayable p, int cost)
		{
			int fever = p.Controller[FrostFever];
			if (fever == 0 || p.Zone?.Type != Zone.HAND)
				return cost;
			return Math.Max(cost, Math.Min(10, cost + fever));
		}

		/// <summary>Called right after a card is paid for: the Frost Fever applied to that one card.</summary>
		internal static void AfterPay(Controller c)
		{
			if (c[FrostFever] != 0)
				c[FrostFever] = 0;
		}

		// ---------------- Concoctions ----------------

		// Basic Concoctions by letter: S(limy) summon, D(readful) destroy, B(ubbling) damage, H(azy) other-class card, G(leaming) draw.
		private static readonly string[] Basic = { "RLK_570t1", "RLK_570t2", "RLK_570t3", "RLK_570t4", "RLK_570t5" };
		private const string Letters = "SDBHG";

		// Mixed Concoctions: the card id and its effects in the order of the printed text.
		private static readonly (string id, string effects)[] Mixed =
		{
			("RLK_570t1t4", "SS"), ("RLK_570t1t2", "SD"), ("RLK_570t1t3", "BS"), ("RLK_570t1t1", "SH"), ("RLK_570tt1", "GS"),
			("RLK_570t2t2", "DD"), ("RLK_570t2t1", "BD"), ("RLK_570t4t1", "HD"), ("RLK_570tt4", "GD"),
			("RLK_570t3t", "BB"), ("RLK_570t4t2", "BH"), ("RLK_570tt2", "BG"),
			("RLK_570t4t3", "HH"), ("RLK_570tt3", "GH"), ("RLK_570tt5", "GG")
		};

		private static string MixedId(char a, char b) =>
			Mixed.First(m => m.effects[0] == a && m.effects[1] == b || m.effects[0] == b && m.effects[1] == a).id;

		/// <summary>AddHandPhase: a second basic Concoction entering the hand mixes with the first one on the spot.</summary>
		internal static void MixOnAdd(Controller c, IPlayable added)
		{
			int i = Array.IndexOf(Basic, added.Card.Id);
			if (i < 0 || added.Zone != c.HandZone)
				return;
			IPlayable other = c.HandZone.FirstOrDefault(p => p != added && Array.IndexOf(Basic, p.Card.Id) >= 0);
			if (other == null)
				return;
			string id = MixedId(Letters[i], Letters[Array.IndexOf(Basic, other.Card.Id)]);
			c.SetasideZone.Add(c.HandZone.Remove(other));
			c.SetasideZone.Add(c.HandZone.Remove(added));
			Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, Cards.FromId(id)));
		}

		private static void Apply(char letter, Game g, Controller c, IEntity s, ICharacter t)
		{
			switch (letter)
			{
				case 'S':
					GoldwingMinionsCardsGen.Summon(g, c, s,
						GoldwingMinionsCardsGen.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 3));
					break;
				case 'D':
				{
					List<Minion> enemies = c.Opponent.BoardZone.Where(m => !(m is Location) && !m.ToBeDestroyed && !m.Untouchable).ToList();
					if (enemies.Count == 0) return;
					g.OnRandomHappened(true);
					enemies[g.Random.Next(enemies.Count)].Destroy();
					break;
				}
				case 'B':
					if (t != null && !t.ToBeDestroyed && (t is Hero || t.Zone?.Type == Zone.PLAY))
						Generic.DamageCharFunc.Invoke((IPlayable)s, t, 3, true);
					break;
				case 'H':
				{
					Card card = GoldwingMinionsCardsGen.RandomCard(g,
						p => p.Class != CardClass.NEUTRAL && !Cards.IsClassCard(p, c.BaseClass));
					if (card == null || c.HandZone.IsFull) return;
					IPlayable entity = Entity.FromCard(c, card);
					entity[GameTag.DISPLAYED_CREATOR] = s.Id;
					Generic.AddHandPhase.Invoke(c, entity);
					Generic.AddEnchantmentBlock(g, Cards.FromId("RLK_570e3"), (IPlayable)s, entity);
					break;
				}
				case 'G':
					Generic.Draw(c);
					Generic.Draw(c);
					break;
			}
		}

		private static CardDef Concoction(string effects)
		{
			var power = new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = t as ICharacter;
					foreach (char letter in effects)
						Apply(letter, g, c, s, target);
				})
			};
			return effects.Contains('B') ? new CardDef(AnyTarget, power) : new CardDef(power);
		}

		// ---------------- Cards ----------------

		private static readonly string[] Plagues = { "TTN_450t", "TTN_450t2", "TTN_450t3" };

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_730] Stardust Scythe - After your hero attacks, get a Void Soul.
			cards["JAIL_730"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						GoldwingMinionsCardsGen.AddToHand(c, s, Cards.FromId("JAIL_732")))
				}
			});
			// [JAIL_732] Void Soul - Summon a random 1-Cost Demon. Improve your future Void Souls (+1 Cost of the Demon per cast).
			cards["JAIL_732"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cost = 1 + c[VoidSoulLevel];
					c[VoidSoulLevel]++;
					GoldwingMinionsCardsGen.Summon(g, c, s, GoldwingMinionsCardsGen.RandomCard(g,
						p => p.Type == CardType.MINION && p.IsRace(Race.DEMON) && p.Cost == cost));
				})
			});

			// [TTN_736] Staff of the Primus - After your hero attacks, shuffle a random Plague into your opponent's deck.
			cards["TTN_736"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						g.OnRandomHappened(true);
						string id = Plagues[g.Random.Next(Plagues.Length)];
						Generic.ShuffleIntoDeck.Invoke(c.Opponent, (IPlayable)s, Entity.FromCard(c.Opponent, Cards.FromId(id)));
					})
				}
			});
			// Casts When Drawn: c is the player who drew it; "the enemy hero" and "your opponent" are the one who shuffled it.
			cards["TTN_450t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.DamageCharFunc.Invoke((IPlayable)s, c.Hero, 2, false);
					c.Opponent.Hero.TakeHeal((IPlayable)s, 2);
				})
			});
			cards["TTN_450t2"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.DamageCharFunc.Invoke((IPlayable)s, c.Hero, 2, false);
					GoldwingMinionsCardsGen.Summon(g, c.Opponent, s, Cards.FromId("RLK_070t"));
				})
			});
			cards["TTN_450t3"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.DamageCharFunc.Invoke((IPlayable)s, c.Hero, 2, false);
					c[FrostFever]++;
				})
			});

			// [RLK_568] Concoctor - Battlecry: Add a random Concoction to your hand.
			cards["RLK_568"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					g.OnRandomHappened(true);
					GoldwingMinionsCardsGen.AddToHand(c, s, Cards.FromId(Basic[g.Random.Next(Basic.Length)]));
				})
			});
			for (int i = 0; i < Basic.Length; i++)
				cards[Basic[i]] = Concoction(Letters[i].ToString());
			foreach ((string id, string effects) in Mixed)
				cards[id] = Concoction(effects);
			cards["RLK_570e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });
		}
	}
}
