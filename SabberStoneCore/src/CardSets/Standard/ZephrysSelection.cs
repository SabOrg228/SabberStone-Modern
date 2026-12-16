// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCore.CardSets.Standard
{
	internal static partial class CraftHandCardsGen
	{
		private const GameTag ZephrysForecast = (GameTag)90380;

		// a deterministic approximation, not Blizzard's unpublished weights.
		// All 143 candidates compete; there is no category exclusion or random slot.
		internal static Card[] SelectZephrysCards(Game game, Controller c)
		{
			bool nested = game[ZephrysForecast] != 0;
			if (nested) game[ZephrysForecast] = 2; // A recursive wish invalidates the outer proof.
			Game forecast = nested ? null : ZephrysPublicForecast(game);
			Controller actor = forecast?.ControllerById(c.Id);
			var ranked = new List<(Card card, int cost, double value, bool lethal)>();
			foreach (Card card in ZephrysWhitelist.Select(Cards.FromId).OrderBy(p => p.Cost).ThenBy(p => p.Id, StringComparer.Ordinal))
			{
				IPlayable offer = actor == null ? null : Entity.FromCard(actor, card);
				bool fits = actor != null && !actor.HandZone.IsFull;
				if (fits) { ZephrysForecastHand(actor, offer); forecast.AuraUpdate(); }
				int cost = fits ? offer.Cost : card.Cost;
				double value = ZephrysValue(c, card, cost);
				bool lethal = fits && c == game.CurrentPlayer && !c.SecretZone.Any(p => p.IsSecret) &&
					!c.Opponent.SecretZone.Any(p => p.IsSecret) &&
					!forecast.Triggers.Any(trigger => trigger.Type == TriggerType.ZONE) &&
					cost <= c.RemainingMana && ZephrysLethalCandidate(c, card) &&
					ZephrysProvesLethal(forecast, offer.Id);
				ranked.Add((card, cost, value, lethal));
				if (fits)
				{
					offer.ActivatedTrigger?.Remove();
					actor.HandZone.Remove(offer);
					forecast.AuraUpdate();
				}
			}
			return ranked.OrderByDescending(p => p.lethal).ThenBy(p => p.lethal ? p.cost : 0)
				.ThenByDescending(p => p.lethal ? 0 : p.value).ThenBy(p => p.card.Id, StringComparer.Ordinal)
				.Take(3).Select(p => p.card).ToArray();
		}

		private static Game ZephrysPublicForecast(Game original)
		{
			Game g = original.Clone(resetRandomSeed: false);
			g[ZephrysForecast] = 1;
			Card unknown = Cards.FromId("CS2_231");
			foreach (Controller c in new[] { g.Player1, g.Player2 })
			{
				int hand = c.HandZone.Count, deck = c.DeckZone.Count;
				foreach (IPlayable p in c.HandZone.ToArray())
				{
					p.ActivatedTrigger?.Remove(); p.OngoingEffect?.Remove();
					c.HandZone.Remove(p); p.Card = unknown; c.SetasideZone.Add(p);
				}
				foreach (IPlayable p in c.DeckZone.ToArray())
				{
					p.ActivatedTrigger?.Remove(); p.OngoingEffect?.Remove();
					c.DeckZone.Remove(p); p.Card = unknown; c.SetasideZone.Add(p);
				}
				for (int i = 0; i < hand; i++) ZephrysForecastHand(c, Entity.FromCard(c, unknown));
				for (int i = 0; i < deck; i++) c.DeckZone.MoveTo(Entity.FromCard(c, unknown));
				c.DeckCards = Enumerable.Repeat(unknown, c.DeckCards.Count).ToList();
				c.OpeningHand = c.OpeningHand.Select(p => (p.Id, unknown)).ToArray();
				c.StartingHandWithCoin = Enumerable.Repeat(unknown, c.StartingHandWithCoin.Length).ToArray();
				foreach (var secret in c.SecretZone.ToArray())
				{
					if (!secret.IsSecret) continue; // Quests and other visible objectives are public.
					secret.ActivatedTrigger?.Remove(); secret.OngoingEffect?.Remove();
					c.SecretZone.Remove(secret); secret.Card = unknown; c.SetasideZone.Add(secret);
				}
				// The enclosing Zephrys play has already been counted, but its Combo
				// flag is committed only after this battlecry finishes.
				c.IsComboActive |= c.NumCardsPlayedThisTurn > 0;
			}
			g.AuraUpdate();
			return g;
		}

		// Place a forecast snapshot without inventing hand-entry events (BE_997).
		// Keep the real passive cost auras, including Giants and Razorscale.
		private static void ZephrysForecastHand(Controller c, IPlayable card)
		{
			// An over-limit hand cannot be represented by the forecast; the surplus
			// is dropped instead of throwing ZoneException.
			if (c.HandZone.IsFull)
				return;
			card.ZonePosition = c.HandZone.Count;
			c.HandZone.MoveTo(card);
			foreach (Aura aura in c.HandZone.Auras.ToArray()) aura.EntityAdded(card);
			if (card.Power?.Aura is AdaptiveCostEffect adaptive) adaptive.Activate((Playable)card);
		}

		private static bool ZephrysMinion(Minion m) => m.Card.Type == CardType.MINION && !m.Untouchable && !m.IsDead;
		private static double ZephrysThreat(Minion m) => 1.5 + Math.Max(0, m.AttackDamage) * 1.25 + m.Health * .4 +
			(m.HasTaunt ? 1 : 0) + (m.HasDivineShield ? 2 : 0) + (m.HasDeathrattle ? 1 : 0);
		private static double ZephrysBody(double attack, double health) => 1.5 + attack * .9 + health * .45;

		private static double ZephrysValue(Controller c, Card card, int cost)
		{
			Minion[] friendly = c.BoardZone.Where(ZephrysMinion).ToArray();
			Minion[] enemy = c.Opponent.BoardZone.Where(ZephrysMinion).ToArray();
			Minion[] targets = enemy.Where(m => !m.HasStealth && !m.IsImmune && !m.CantBeTargetedByOpponents &&
				(card.Type != CardType.SPELL || !m.CantBeTargetedBySpells)).ToArray();
			double incoming = enemy.Where(m => !m.IsFrozen && !m.CantAttack && !m.CantAttackHeroes)
				.Sum(m => Math.Max(0, m.AttackDamage) * (m.HasWindfury ? 2 : 1));
			if (!c.Opponent.Hero.IsFrozen && !c.Opponent.Hero.CantAttack && !c.Opponent.Hero.CantAttackHeroes)
				incoming += c.Opponent.Hero.Weapon?.AttackDamage ?? 0;
			int health = c.Hero.Health + c.Hero.Armor;
			bool urgent = health <= incoming || health <= 10;
			int spellPower = c.CurrentSpellPower;
			double Best(Func<Minion, double> evaluate) => targets.Select(evaluate).DefaultIfEmpty(0).Max();
			double Heal(int amount, bool armor = false)
			{
				int gain = armor ? amount : Math.Min(amount, c.Hero.Damage);
				return gain * (urgent ? 4 : .65) + (health <= incoming && health + gain > incoming ? 14 : 0);
			}
			double Draw(int count, bool generated = false)
			{
				int space = Math.Max(0, Controller.MaxHandSize - c.HandZone.Count);
				int drawn = Math.Min(count, generated ? count : c.DeckZone.Count);
				return Math.Min(space, drawn) * (c.HandZone.Count <= 3 ? 4 : 2) * (generated ? .7 : 1) -
					Math.Max(0, count - space) * 3 - (generated ? 0 : Math.Max(0, count - drawn) * 4);
			}
			double Hit(Minion m, int damage)
			{
				if (m.IsImmune) return 0;
				if (m.HasDivineShield) return damage > 0 ? 1.5 : 0;
				return damage >= m.Health ? ZephrysThreat(m) : Math.Min(damage, m.Health) * .6;
			}
			double Area(int damage, bool both = false, bool freeze = false)
			{
				double value = enemy.Sum(m => Hit(m, damage + spellPower) +
					(freeze && !m.IsFrozen && !m.CantAttackHeroes ? m.AttackDamage * (urgent ? 2 : .8) : 0));
				if (both) value -= friendly.Sum(m => Hit(m, damage + spellPower)) * .85;
				return value;
			}
			double Remove(Func<Minion, bool> condition, double replacement = 0) =>
				Best(m => condition(m) ? Math.Max(0, ZephrysThreat(m) - replacement) : 0);
			double Silence(Minion m) => m.IsSilenced ? 0 : Math.Max(0, ZephrysThreat(m) -
				ZephrysBody(m.Card.ATK, m.Card.Health)) + (m.HasTaunt ? 3 : 0) + (m.HasDeathrattle ? 2 : 0);
			double weapon = c.Opponent.Hero.Weapon == null ? 0 :
				c.Opponent.Hero.Weapon.AttackDamage * 1.5 + Math.Min(3, c.Opponent.Hero.Weapon.Durability);
			double value = 0;
			if (card.Type == CardType.MINION)
				value = ZephrysBody(card.ATK, card.Health) + (card.Taunt ? (urgent ? 6 : 2) : 0) +
					(card.DivineShield ? 2 : 0) + (card.Deathrattle ? 2 : 0);
			if (card.Type == CardType.WEAPON)
				value = Math.Max(0, card.ATK * 1.4 + Math.Min(3, card[GameTag.DURABILITY]) * .5 -
					(c.Hero.Weapon?.AttackDamage ?? 0) * 1.5);
			if (FaceDamage.TryGetValue(card.Id, out int direct))
			{
				if (card.Id == "EX1_539" && friendly.Any(m => m.Card.IsRace(Race.BEAST))) direct = 5;
				if (card.Id == "BT_495" && c.Hero.NumAttacksThisTurn == 0) direct = 0;
				int damage = direct + (card.Type == CardType.SPELL ? spellPower : 0);
				value += Math.Max(Best(m => Hit(m, damage)), damage *
					(c.Opponent.Hero.Health + c.Opponent.Hero.Armor <= 12 ? 1 : .15));
			}
			switch (card.Id)
			{
				case "CS2_013": value += c.BaseMana < 8 ? 13 * (1 - c.BaseMana / 10.0) : 0; break;
				case "EX1_164": value += Math.Max(c.BaseMana <= 7 ? 10 : 0, Draw(3)); break;
				case "EX1_189": value += Draw(1, true) + 2; break;
				case "NEW1_031": value += 7.5; break;
				case "CS2_007": case "CS2_089": value += Heal(8); break;
				case "EX1_192": value += Heal(5); break;
				case "CS2_088": value += Heal(6); break;
				case "EX1_354": value += Heal(8) + Draw(3); break;
				case "EX1_606": value += Heal(5, true) + Draw(1); break;
				case "NEW1_003": value += friendly.Any(m => m.Card.IsRace(Race.DEMON)) ? Heal(5) - 4 : 0; break;
				case "CS2_023": case "EX1_339": value += Draw(2, card.Id == "EX1_339"); break;
				case "CS2_077": value += Draw(4); break;
				case "EX1_096": value += Draw(1); break;
				case "CS2_004": value += (friendly.Length > 0 ? 1 : 0) + Draw(1); break;
				case "EX1_392": value += Draw(friendly.Count(m => m.Damage > 0) + (c.Hero.Damage > 0 ? 1 : 0)); break;
				case "CS2_025": value += Area(1); break;
				case "CS2_093": value = Area(2) + 1; break;
				case "CS1_112": value += Area(2) + Heal(2); break;
				case "CS2_032": value += Area(5); break;
				case "CS2_028": value += Area(2, freeze: true); break;
				case "CS2_026": value += Area(0, freeze: true) - Area(0); break;
				case "EX1_259": value += Area(3); break;
				case "BT_235": value += Area(4, true); break;
				case "CS2_062": value = Area(3, true) - (health <= 3 + spellPower ? 100 : urgent ? 8 : 1); break;
				case "CS2_064": value += Area(1, true) - (health <= 1 ? 100 : 0); break;
				case "EX1_400": value += Area(1, true); break;
				case "EX1_129": value += Area(1) + Draw(1); break;
				case "EX1_197": value += enemy.Where(m => m.AttackDamage >= 5).Sum(ZephrysThreat) - friendly.Where(m => m.AttackDamage >= 5).Sum(ZephrysThreat) * .85; break;
				case "EX1_312": case "NEW1_030":
					value += enemy.Sum(ZephrysThreat) - friendly.Sum(ZephrysThreat) * .85;
					if (card.Id == "EX1_312") value += c.Opponent.BoardZone.Count(m => m.Card.Type == CardType.LOCATION) * 4;
					else value -= c.HandZone.Count * 2;
					break;
				case "EX1_407": value += enemy.Sum(ZephrysThreat) * .65 - friendly.Sum(ZephrysThreat) * .85; break;
				case "EX1_303": value += friendly.Select(m => Area(m.AttackDamage) - ZephrysThreat(m)).DefaultIfEmpty(0).Max(); break;
				case "EX1_251": case "CS2_114": case "BT_740": case "DS1_183":
					value += enemy.Select(m => Hit(m, (card.Id == "DS1_183" ? 3 : 2) + spellPower)).OrderByDescending(x => x).Take(2).Sum() * .8;
					if (card.Id == "BT_740") value += Heal(Math.Min(4, enemy.Sum(m => m.Health)));
					break;
				case "EX1_537": value += Best(m => Hit(m, 5 + spellPower)) + Area(2) * .35; break;
				case "NEW1_007": value += Math.Max(Best(m => Hit(m, 5 + spellPower)), Area(2)); break;
				case "CS2_012": value += Area(1); break;
				case "EX1_384": value += enemy.Length == 0 ? 3 : Area(Math.Max(1, 8 / (enemy.Length + 1))) * .8; break;
				case "CS2_076": case "EX1_198": value += Remove(_ => true); break;
				case "EX1_309": value += Remove(_ => true) + Heal(3); break;
				case "CS1_113": value += Remove(_ => true) * 1.7; break;
				case "EX1_091": value += Remove(m => m.AttackDamage <= 2) * 1.7; break;
				case "EX1_622": value += Remove(m => m.AttackDamage >= 5); break;
				case "CS2_234": value += Remove(m => m.AttackDamage <= 3); break;
				case "CS2_108": value += Remove(m => m.Damage > 0); break;
				case "EX1_005": value += Remove(m => m.AttackDamage >= 7); break;
				case "EX1_002": value += Remove(m => m.HasTaunt); break;
				case "CS2_022": case "EX1_246": value += Remove(_ => true, 3); break;
				case "EX1_581": value += Remove(_ => true) * .65; break;
				case "EX1_617": value += enemy.Select(ZephrysThreat).DefaultIfEmpty(0).Average(); break;
				case "NEW1_041": value += enemy.Where(m => m.AttackDamage <= 2).Select(ZephrysThreat).DefaultIfEmpty(0).Average(); break;
				case "CS2_072": value += Best(m => m.Damage == 0 ? Hit(m, 2 + spellPower) : 0); break;
				case "CS1_130": value += Best(m => Hit(m, 3 + spellPower)); break;
				case "EX1_578": value += Best(m => Hit(m, c.Hero.AttackDamage + spellPower)); break;
				case "EX1_410": value += Best(m => Hit(m, c.Hero.Armor)); break;
				case "EX1_302": value += Best(m => Hit(m, 1 + spellPower) + (m.Health <= 1 + spellPower ? Math.Max(0, Draw(1)) : 0)); break;
				case "EX1_607": value += Best(m => m.Health <= 1 + spellPower ? Hit(m, 1 + spellPower) : 0); break;
				case "EX1_126": value += Best(m => Area(m.AttackDamage) * .6); break;
				case "EX1_332": case "CS2_203": value += Best(Silence); break;
				case "EX1_245": value += Best(m => Silence(m) + Hit(m, 1 + spellPower)); break;
				case "EX1_626": value += enemy.Sum(Silence) + Math.Max(0, Draw(1)); break;
				case "EX1_360": value += Best(m => Math.Max(0, m.AttackDamage - 1) * (urgent ? 2 : 1.2)); break;
				case "EX1_059": value += Best(m => Math.Max(0, m.AttackDamage - m.Health) * 1.5); break;
				case "EX1_066": case "EX1_558": value += weapon; if (card.Id == "EX1_558") value += Math.Max(0, Draw(c.Opponent.Hero.Weapon?.Durability ?? 0)); break;
				case "NEW1_025": value += c.Opponent.Hero.Weapon?.Durability == 1 ? weapon : weapon * .25; break;
				case "EX1_544": value += c.Opponent.SecretZone.Count(s => s.IsSecret) * 9 + Math.Max(0, Draw(1)); break;
				case "EX1_186": value += c.Opponent.SecretZone.Any(s => s.IsSecret) ? 9 : 0; break;
				case "CS2_011": value += friendly.Count(m => m.CanAttack && !m.CantAttackHeroes) * 2.5; break;
				case "CS2_046": value += friendly.Count(m => m.CanAttack && !m.CantAttackHeroes) * 3.5; break;
				case "CS2_039": case "EX1_587": value += friendly.Where(m => m.CanAttack && !m.HasWindfury && !m.CantAttackHeroes).Select(m => m.AttackDamage * .8).DefaultIfEmpty(0).Max(); break;
				case "CS2_073": case "CS2_092": case "EX1_355": case "CS1_129":
					value += friendly.Where(m => m.CanAttack).Select(m => card.Id == "EX1_355" ? m.AttackDamage * .8 : card.Id == "CS1_129" ? Math.Max(0, m.Health - m.AttackDamage) : 4).DefaultIfEmpty(0).Max(); break;
				case "CS2_009": value += friendly.Length > 0 ? (urgent ? 12 : 5) : 0; break;
				case "EX1_160": value += Math.Max(5, friendly.Length * 2); break;
				case "EX1_158": value += friendly.Length * 2; break;
				case "EX1_362": value += friendly.Count(m => !m.HasDivineShield) > 0 ? 2 : 0; break;
				case "EX1_195": case "EX1_623": value += friendly.Length > 0 ? 1 : 0; break;
				case "EX1_093": value += Math.Min(2, friendly.Length) * (urgent ? 6 : 2); break;
				case "EX1_178": value += urgent ? 7 : 3; break;
				case "EX1_165": value += urgent ? 6 : 3; break;
				case "EX1_590": value += enemy.Count(m => m.HasDivineShield) * 4 + friendly.Count(m => m.HasDivineShield); break;
				case "NEW1_017": value += Remove(m => m.Card.IsRace(Race.MURLOC)); break;
				case "DS1_070": value += friendly.Any(m => m.Card.IsRace(Race.BEAST)) ? (urgent ? 9 : 4) : 0; break;
				case "EX1_103": case "EX1_507": value += friendly.Count(m => m.Card.IsRace(Race.MURLOC)) * 2; break;
				case "NEW1_027": value += friendly.Count(m => m.Card.IsRace(Race.PIRATE)) * 2; break;
				case "EX1_043": value = ZephrysBody(card.ATK, 1 + c.HandZone.Count); break;
				case "EX1_613": value += Math.Max(0, c.NumCardsPlayedThisTurn - 1) * 2; break;
				case "EX1_014": value -= Math.Min(2, Controller.MaxHandSize - c.Opponent.HandZone.Count) * 1.5; break;
				case "EX1_319": value -= urgent ? 14 : 1; break;
				case "EX1_564": value += enemy.Concat(friendly).Select(ZephrysThreat).DefaultIfEmpty(0).Max() * .5; break;
				case "EX1_561": value += Math.Max(Heal(Math.Max(0, 15 - c.Hero.Health)), Math.Max(0, c.Opponent.Hero.Health - 15) * .5); break;
				case "EX1_323": value += 12 + (c.HandZone.Count <= 3 ? 4 : 0); break;
				case "EX1_572": value += Draw(2, true); break;
				case "EX1_608": value += c.HandZone.Count * .3; break;
				case "CS2_105": case "BT_512": value += !c.Hero.IsFrozen && !c.Hero.CantAttack ? 3 : 0; break;
				case "EX1_538": value += Math.Min(enemy.Length, 7 - c.BoardZone.Count) * 2.5; break;
			}
			if (card.Type == CardType.MINION && c.BoardZone.IsFull) value -= 60;
			int maximum = Math.Max(10, c[GameTag.MAXRESOURCES]);
			int nextMana = Math.Max(0, Math.Min(maximum, c.BaseMana + 1) - c.OverloadOwed);
			if (cost > c.RemainingMana)
				value = cost <= nextMana ? value * (health <= incoming ? .2 : .65) : value * .15 - 20 - (cost - nextMana) * 3;
			return value + (cost <= Math.Max(c.RemainingMana, nextMana) ? cost * .2 : 0);
		}

		private static bool ZephrysLethalCandidate(Controller c, Card card)
		{
			int ready = c.BoardZone.Where(m => ZephrysMinion(m) && m.CanAttack && !m.CantAttackHeroes && !m.AttackableByRush)
				.Sum(m => m.AttackDamage * (m.HasWindfury ? 2 : 1));
			int hero = c.Hero.IsFrozen || c.Hero.CantAttack ? 0 : c.Hero.AttackDamage * (c.Hero.HasWindfury ? 2 : 1);
			int extra = FaceDamage.TryGetValue(card.Id, out int damage) ? damage + c.CurrentSpellPower : 0;
			if (card.Id == "EX1_539") extra = 5 + c.CurrentSpellPower;
			if (card.Type == CardType.WEAPON) extra = card.ATK * (card.Windfury ? 2 : 1);
			if (card.Charge) extra = card.ATK;
			switch (card.Id)
			{
				case "CS2_011": extra = c.BoardZone.Count * 2 + 2; break;
				case "CS2_046": extra = c.BoardZone.Count * 3; break;
				case "CS2_105": extra = 8; break;
				case "BT_512": extra = 16; break;
				case "CS2_039": case "EX1_587": case "EX1_355": extra = ready; break;
				case "CS2_073": case "CS2_092": extra = 8; break;
				case "EX1_538": extra = c.Opponent.BoardZone.Count; break;
				case "EX1_384": extra = 8 + c.CurrentSpellPower; break;
				case "EX1_561": extra = Math.Max(0, c.Opponent.Hero.Health - 15); break;
				case "CS1_129": extra = c.BoardZone.Select(m => m.Health).DefaultIfEmpty(0).Max(); break;
			}
			if (ready + hero + extra + 3 < c.Opponent.Hero.Health + c.Opponent.Hero.Armor) return false;
			// These candidates have a direct deterministic combat role. Draws,
			// random removals and generated cards are scored, not used as proofs.
			return extra > 0 || new[] { "EX1_332", "EX1_245", "CS2_203", "CS2_022", "EX1_246", "CS2_076", "EX1_198", "EX1_309", "EX1_622", "CS2_234", "CS2_108", "EX1_002", "EX1_005", "CS2_072", "CS1_130", "EX1_578", "EX1_410", "EX1_607", "CS2_025", "CS2_032", "CS2_028", "EX1_259", "BT_235", "EX1_400", "EX1_197", "EX1_312", "EX1_360", "EX1_059", "EX1_126", "EX1_334" }.Contains(card.Id);
		}

		// at most 96 transitions per candidate, depth 12. A budget miss
		// falls back to the rating; it never claims an unverified lethal.
		private static bool ZephrysProvesLethal(Game root, int offerId)
		{
			int budget = 96;
			var visited = new HashSet<string>();
			bool Search(Game g, bool played, int depth)
			{
				if (g.CurrentPlayer.PlayState == PlayState.WON && g.CurrentOpponent.PlayState == PlayState.LOST) return played;
				if (g.State == State.COMPLETE || depth == 12 || budget <= 0 || g[ZephrysForecast] != 1) return false;
				if (!visited.Add((played ? "1" : "0") + g.Hash())) return false;
				var actions = g.CurrentPlayer.Options().Where(a =>
					(!played && a.PlayerTaskType == PlayerTaskType.PLAY_CARD && a.Source.Id == offerId) ||
					(a is HeroPowerTask power && new[] { "CS2_034", "DS1h_292", "AT_132_MAGE", "AT_132_HUNTER", "CS2_017", "AT_132_DRUID", "CS2_083b", "AT_132_ROGUE", "HERO_10bp", "HERO_10bp2", "HERO_11bp" }.Contains(power.Power.Card.Id)) ||
					((a.PlayerTaskType == PlayerTaskType.MINION_ATTACK || a.PlayerTaskType == PlayerTaskType.HERO_ATTACK) &&
					 (a.Target is Hero || a.Target is Minion m && (m.HasTaunt || g.CurrentOpponent.Hero.IsImmune))))
					.OrderBy(a => a.PlayerTaskType == PlayerTaskType.PLAY_CARD ? 0 : a.Target is Hero ? 1 : 2)
					.ThenBy(a => a.Target?.Id ?? 0).ThenBy(a => a.Source?.Id ?? 0).ToArray();
				foreach (PlayerTask action in actions)
				{
					if (--budget < 0) break;
					Game next = g.Clone(resetRandomSeed: false);
					bool random = false;
					next.RandomHappenedEvent += (_, happened) => random |= happened;
					int deck1 = next.Player1.DeckZone.Count, deck2 = next.Player2.DeckZone.Count;
					PlayerTask mapped = action;
					if (action is HeroPowerTask hp)
						mapped = HeroPowerTask.Any(next.CurrentPlayer, action.Target == null ? null : (ICharacter)next.IdEntityDic[action.Target.Id],
							action.ChooseOne, power: (HeroPower)next.IdEntityDic[hp.Power.Id]);
					if (!next.Process(mapped) || random || next.Random.HashCode() != g.Random.HashCode() ||
						deck1 != next.Player1.DeckZone.Count || deck2 != next.Player2.DeckZone.Count) continue;
					if (Search(next, played || action.PlayerTaskType == PlayerTaskType.PLAY_CARD, depth + 1)) return true;
				}
				return false;
			}
			return Search(root, false, 0);
		}
	}
}
