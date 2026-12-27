// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using Recipes = SabberStoneCore.CardSets.Standard.RecipeCardsGen;

namespace SabberStoneCore.Actions
{
	/// <summary>
	/// Deckbuilding rules of rule-breaking cards . The server builds the deck before the game:
	/// Prince Renathal's deck is 40 cards, Azalina's is 20 plus 20 copies of enemy cards (created before the mulligan,
	/// DISPLAYED_CREATOR = Azalina), Commander Beatrix adds ten copies of the picked 2-Cost minion. The picks of King of
	/// the Underbelly and E.T.C. stay outside the deck until their Battlecry. The starting Health of 40 is a Start of
	/// Game step (REV_018e / TLC_835e after the mulligan), see the cards' definitions.
	/// The picks come from <see cref="Config.GameConfig.Player1DeckRuleChoices"/>; without one the pick is random,
	/// as a deck that skipped it would leave the card without its effect.
	/// </summary>
	public static class DeckRules
	{
		public const string Renathal = "REV_018";
		public const string Azalina = "JAIL_430";
		public const string Beatrix = "JAIL_397";
		public const string King = "JAIL_831";
		public const string Etc = "ETC_080";
		public const string Maestra = "SW_050";
		public const string Whizbang = "TOY_700";

		private const int AzalinaCopies = 20;
		private const int BeatrixCopies = 10;
		private const int SideboardSize = 3;

		// Sideboard cards wait in SETASIDE, marked with the asset id of the card whose pick they are.
		private const GameTag SideboardOf = GameTag.TAG_SCRIPT_DATA_NUM_2;
		// Deferred repeated sideboard discovers (e.g. E.T.C. under Brann) so pick #2 sees the updated sideboard after Take().
		private const GameTag PendingSideboardPicks = (GameTag)90491;
		private const GameTag SideboardChoiceMarker = (GameTag)90492;

		/// <summary>The deck size set by a card of <paramref name="deck"/> (DECK_RULE_MOD_DECK_SIZE), else 30.</summary>
		public static int DeckSize(IEnumerable<Card> deck)
		{
			foreach (Card card in deck)
				if (card[GameTag.DECK_RULE_MOD_DECK_SIZE] > 0)
					return card[GameTag.DECK_RULE_MOD_DECK_SIZE];
			return DeckZone.StartingCards;
		}

		// Fabled cards come with their bundle (replays: Broxigar's Axe and First Portal are in the deck from the start).
		private static readonly Dictionary<string, string[]> Bundles = new Dictionary<string, string[]>
		{
			["TIME_020"] = new[] { "TIME_020t1", "TIME_020t2" },
			["TIME_875"] = new[] { "TIME_875t", "TIME_875t1" },
			["TIME_211"] = new[] { "TIME_211t1", "TIME_211t2" },
			["TIME_009"] = new[] { "TIME_009t1", "TIME_009t2" },
			["TIME_609"] = new[] { "TIME_609t1", "TIME_609t2" },
			["TIME_890"] = new[] { "TIME_890t", "TIME_890t2" },
			["TIME_850"] = new[] { "TIME_850t", "TIME_850t1" },
			["TIME_852"] = new[] { "TIME_852t1", "TIME_852t3" },
			["TIME_209"] = new[] { "TIME_209t", "TIME_209t2" },
			["TIME_619"] = new[] { "TIME_619t", "TIME_619t2" },
			// Fabled+ Timethief Rafaam brings the nine other Rafaams into a deck of 40.
			["TIME_005"] = CardSets.Standard.RedAspectEssenceCardsGen.RafaamBundle,
		};

		/// <summary>The cards a Fabled card brings into the deck.</summary>
		public static IEnumerable<Card> Bundle(Card card) =>
			Bundles.TryGetValue(card.Id, out string[] ids) ? ids.Select(Cards.FromId) : Enumerable.Empty<Card>();

		/// <summary>
		/// Bundle cards that <see cref="Apply"/> will still add for Fabled cards listed without them (a given deck
		/// with Timethief Rafaam alone: nine Rafaams to come).
		/// </summary>
		internal static int MissingBundle(IEnumerable<Card> deck) =>
			deck.Where(card => Bundles.ContainsKey(card.Id)).Distinct()
				.Sum(card => Bundle(card).Count(part => !deck.Contains(part)));

		/// <summary>Whether a random fill may add <paramref name="candidate"/> to a deck of <paramref name="count"/> cards.</summary>
		internal static bool Fits(IReadOnlyCollection<Card> deck, int count, Card candidate)
		{
			int size = candidate[GameTag.DECK_RULE_MOD_DECK_SIZE];
			// A recipe marker replaces an explicitly constructed one-card deck at game setup.
			if (size == 1)
				return false;
			int current = DeckSize(deck);
			int taken = count + MissingBundle(deck) + Bundle(candidate).Count();
			if (size == 0)
				return taken < current;
			return (current == DeckZone.StartingCards || current == size) && taken < size;
		}

		/// <summary>Applies the deckbuilding rules to both decks once they are complete, before the game starts.</summary>
		internal static void Apply(Game game, Dictionary<string, List<Card>>[] choices)
		{
			Controller[] players = { game.Player1, game.Player2 };
			// Replacement recipes are the built decks seen by the opponent's deck rules.
			var experimental = new bool[players.Length];
			for (int i = 0; i < players.Length; i++)
			{
				Controller player = players[i];
				IPlayable marker = player.DeckZone.FirstOrDefault(card => card.Card.Id == Whizbang ||
					card.Card.Id == Recipes.Wonderful || card.Card.Id == Recipes.Evil);
				if (marker?.Card.Id == Whizbang)
				{
					ApplyWhizbang(game, player, marker);
					experimental[i] = true;
				}
				else if (marker != null)
					choices[i] = Recipes.Apply(game, player, marker);
			}
			// Azalina copies the enemy deck as it was built, not the copies the enemy gets from its own rules.
			Card[][] built = players.Select(p => p.DeckZone.Select(e => e.Card).ToArray()).ToArray();
			if (built.Any(deck => deck.Count(card => card[GameTag.OLD_GOD] > 0) > 1))
				throw new InvalidOperationException("A starting deck may contain only one Old God.");
			for (int i = 0; i < players.Length; i++)
			{
				Controller c = players[i];
				Dictionary<string, List<Card>> picks = choices[i];
				if (experimental[i])
					continue;
				// A given deck may list a Fabled card without its bundle.
				foreach (IPlayable fabled in c.DeckZone.Where(e => Bundles.ContainsKey(e.Card.Id)).ToArray())
					foreach (Card part in Bundle(fabled.Card).Where(p => c.DeckZone.All(e => e.Card != p)))
						AddToDeck(c, part, null);
				// The same rule card may be forced into the deck more than once; its effect runs once.
				IPlayable[] rules = c.DeckZone.Where(e => e.Card.Id == Azalina || e.Card.Id == Beatrix ||
					e.Card.Id == King || e.Card.Id == Etc || e.Card.Id == Maestra)
					.GroupBy(e => e.Card.Id).Select(group => group.First()).ToArray();
				foreach (IPlayable rule in rules)
				{
					switch (rule.Card.Id)
					{
						case Azalina:
							Card[] enemy = built[1 - i].ToArray();
							for (int n = 0; n < AzalinaCopies && n < enemy.Length; n++)
							{
								int k = n + game.Random.Next(enemy.Length - n);
								(enemy[n], enemy[k]) = (enemy[k], enemy[n]);
								AddToDeck(c, enemy[n], rule);
							}
							break;
						case Beatrix:
							Card minion = Pick(game, c, picks, Beatrix, 1,
								p => p.Type == CardType.MINION && p.Cost == 2 && ClassOrNeutral(c, p)).FirstOrDefault();
							for (int n = 0; minion != null && n < BeatrixCopies; n++)
								AddToDeck(c, minion, rule);
							break;
						case King:
							// Assumption: «contraband» Beasts may come from any class (replays: Shaman and Hunter Beasts).
							foreach (Card beast in Pick(game, c, picks, King, SideboardSize,
								p => p.Type == CardType.MINION && p.IsRace(Race.BEAST)))
								AddToSideboard(c, beast, rule.Card);
							break;
						case Etc:
							foreach (Card member in Band(game, c, picks, built[i]))
								AddToSideboard(c, member, rule.Card);
							break;
						case Maestra:
							Disguise(game, c, rule);
							break;
					}
				}
			}
		}

		/// <summary>Builds the selected experimental deck and removes its one-shot marker cards.</summary>
		internal static void ApplyWhizbang(Game game, Controller controller, IPlayable whizbang)
		{
			CardSets.Standard.WhizbangCardsGen.WhizbangDeck selected =
				CardSets.Standard.WhizbangCardsGen.ChooseDeck(game);

			ReplaceStartingDeck(controller, whizbang, selected.HeroClass, selected.Token.AssetId, selected.Cards);
			whizbang[GameTag.REVEALED] = 1;
			if (selected.Token.Id == "TOY_700t12")
				Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_700t12e"), whizbang, controller);
			IPlayable token = Entity.FromCard(controller, selected.Token);
			token[GameTag.CREATOR] = whizbang.Id;
			token[GameTag.REVEALED] = 1;
			token[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
		}

		internal static void ReplaceStartingDeck(Controller controller, IPlayable marker, CardClass heroClass,
			int deckId, IEnumerable<Card> recipe)
		{
			foreach (IPlayable card in controller.DeckZone.ToArray())
				controller.DeckZone.Remove(card);
			controller.DeckCards.Clear();
			foreach (Card card in recipe)
				AddToDeck(controller, card, null);

			if (marker.Zone == controller.HandZone)
				controller.HandZone.Remove(marker);
			marker[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;

			controller[GameTag.WHIZBANG_DECK_ID] = deckId;
			controller.AddHeroAndPower(Cards.HeroCard(heroClass));
			controller.BaseClass = heroClass;
		}

		private static readonly CardClass[] HeroClasses =
		{
			CardClass.DEATHKNIGHT, CardClass.DEMONHUNTER, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE,
			CardClass.PALADIN, CardClass.PRIEST, CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR
		};

		/// <summary>
		/// Maestra of the Masquerade: the game starts with the hero and Hero Power of a random other class; the Disguise
		/// on the player (SW_050e) brings the own hero back after a card of the deck's class is played (replay
		/// «…player(Warrior) »: Priest hero and Lesser Heal, back to the Rogue hero after a Rogue spell).
		/// </summary>
		private static void Disguise(Game game, Controller c, IPlayable maestra)
		{
			if (c.HeroClass != c.BaseClass)
				return;
			CardClass[] others = HeroClasses.Where(k => k != c.BaseClass).ToArray();
			c.AddHeroAndPower(Cards.HeroCard(others[game.Random.Next(others.Length)]));
			Generic.AddEnchantmentBlock(game, Cards.FromId("SW_050e"), maestra, c);
		}

		/// <summary>Ends Maestra's Disguise: the hero the deck was built for, with the Health and Armor it has now.</summary>
		internal static void Unmask(Controller c)
		{
			Hero disguise = c.Hero;
			Card own = c.SetasideZone.OfType<Hero>().LastOrDefault(h => h.Card.Class == c.BaseClass)?.Card ??
			           Cards.HeroCard(c.BaseClass);
			int baseHealth = disguise.BaseHealth, damage = disguise.Damage, armor = disguise.Armor;
			c.AddHeroAndPower(own);
			c.Hero.BaseHealth = baseHealth;
			c.Hero.Damage = damage;
			c.Hero.Armor = armor;
		}

		// TOURIST stores the destination class. Only a native Tourist can open a destination.
		private static CardClass Destination(CardClass hero, IEnumerable<Card> deck)
		{
			Card tourist = deck.FirstOrDefault(p => p[GameTag.TOURIST] != 0 && Cards.IsClassCard(p, hero));
			return tourist == null ? CardClass.INVALID : (CardClass)tourist[GameTag.TOURIST];
		}

		private static bool AllowedClass(Card card, CardClass hero, CardClass destination) =>
			Cards.IsClassOrNeutral(card, hero) ||
			(destination != CardClass.INVALID && card.Set == CardSet.ISLAND_VACATION &&
			 card[GameTag.TOURIST] == 0 && Cards.IsClassCard(card, destination));

		/// <summary>Checks class access for an imported deck, including Perils in Paradise and its mini-set.</summary>
		public static void ValidateDeckClasses(CardClass hero, IReadOnlyCollection<Card> deck)
		{
			if (deck.Any(p => p == null))
				throw new ArgumentException("Unknown card in deck.", nameof(deck));
			if (deck.Count(p => p[GameTag.TOURIST] != 0) > 1)
				throw new ArgumentException("Only one Tourist is allowed.", nameof(deck));
			CardClass destination = Destination(hero, deck);
			foreach (Card p in deck)
				if (!AllowedClass(p, hero, destination))
					throw new ArgumentException($"{p.Id} is not available to {hero}.", nameof(deck));
		}

		// Core reprints share the original's copy limit.
		private static string CopyKey(Card card) => card.Id.StartsWith("CORE_", StringComparison.Ordinal)
			? card.Id.Substring(5) : card.Id;

		private static bool AllowedInBand(Card p, CardClass hero, CardClass destination) =>
			AllowedClass(p, hero, destination) && p[GameTag.START_OF_GAME] == 0 &&
				p[GameTag.DECK_RULE_MOD_DECK_SIZE] == 0 && p[GameTag.FABLED] == 0 &&
				p[GameTag.GALAKROND_HERO_CARD] == 0 && p.Id != Etc && p.Id != Maestra &&
				p.Id != Whizbang && p.Id != Recipes.Wonderful && p.Id != Recipes.Evil &&
				!CardSets.Standard.ZilliaxCardsGen.NeedsModules(p);

		/// <summary>Resolve an imported list without silently filling missing cards or choices.</summary>
		public static List<Card> Import(Deck deck, out Dictionary<string, List<Card>> choices, bool completeWild = false)
		{
			if (completeWild && deck.Format != FormatType.FT_WILD)
				throw new ArgumentException("Only Wild decks are supported.");
			Card hero = deck.GetHero();
			if (hero == null || hero.Type != CardType.HERO || !hero.Id.StartsWith("HERO_", StringComparison.Ordinal) ||
				(hero.Class != CardClass.DEMONHUNTER && (hero.Class < CardClass.DEATHKNIGHT || hero.Class > CardClass.WARRIOR)))
				throw new ArgumentException($"Invalid hero DBF {deck.HeroDbfId}.");
			Card Resolve(int id) => Cards.FromAssetId(id) ?? throw new ArgumentException($"Unknown card DBF {id}.");
			var cards = new List<Card>();
			foreach (var pair in deck.CardDbfIds)
			{
				Card card = Resolve(pair.Key);
				if (pair.Value < 1 || pair.Value > card.MaxAllowedInDeck)
					throw new ArgumentException($"Invalid copy count for {card.Id}.");
				cards.AddRange(Enumerable.Repeat(card, pair.Value));
			}
			ValidateDeckClasses(hero.Class, cards);
			var band = deck.Band.Select(Resolve).ToList();
			if (band.Count != (cards.Any(c => c.Id == Etc) ? SideboardSize : 0))
				throw new ArgumentException("Invalid E.T.C. sideboard size.");
			CardClass destination = Destination(hero.Class, cards);
			foreach (Card card in band)
				if (!Cards.IsWildCollectible(card) || !AllowedInBand(card, hero.Class, destination))
					throw new ArgumentException($"Invalid E.T.C. member {card.Id}.");
			var all = cards.Concat(band).ToArray();
			foreach (var group in all.GroupBy(CopyKey))
				if (group.Count() > group.First().MaxAllowedInDeck)
					throw new ArgumentException($"Copy limit exceeded for {group.Key}.");
			if (all.Count(c => c[GameTag.TOURIST] != 0) > 1)
				throw new ArgumentException("Only one Tourist is allowed.");
			if (hero.Class == CardClass.DEATHKNIGHT)
			{
				var runes = DeathKnightRunes.Required(all);
				if (runes.Blood + runes.Frost + runes.Unholy > 3)
					throw new ArgumentException("Too many Death Knight runes.");
			}
			choices = band.Count == 0 ? null : new Dictionary<string, List<Card>> { [Etc] = band };
			if (!completeWild)
				return cards;

			if (cards.Where(c => c[GameTag.DECK_RULE_MOD_DECK_SIZE] > 0)
				.Select(c => c[GameTag.DECK_RULE_MOD_DECK_SIZE]).Distinct().Count() > 1)
				throw new ArgumentException("Conflicting deck sizes.");
			if (cards.Count != DeckSize(cards))
				throw new ArgumentException($"Expected {DeckSize(cards)} cards, received {cards.Count}.");
			if (cards.Count(c => c[GameTag.OLD_GOD] > 0) > 1)
				throw new ArgumentException("Only one Old God is allowed.");
			var parts = cards.SelectMany(Bundle).ToList();
			if (parts.Any(part => cards.Count(c => c == part) != 1))
				throw new ArgumentException("Missing or repeated Fabled companion.");
			foreach (Card card in cards)
			{
				if (!Cards.IsWildCollectible(card) && !parts.Contains(card))
					throw new ArgumentException($"Not a Wild deck card: {card.Id}.");
				if (card.Id == King || card.Id == Beatrix || card.Id == Azalina || card.Id == Whizbang ||
					card.Id == Recipes.Wonderful || card.Id == Recipes.Evil ||
					CardSets.Standard.ZilliaxCardsGen.NeedsModules(card))
					throw new ArgumentException($"Unsupported deck transformation or additional choices: {card.Id}.");
			}
			return cards;
		}

		private static IEnumerable<Card> Band(Game game, Controller c, Dictionary<string, List<Card>> picks, Card[] deck)
		{
			if (picks != null && picks.TryGetValue(Etc, out List<Card> chosen))
				return chosen.Take(SideboardSize);

			CardClass destination = Destination(c.BaseClass, deck);
			var copies = deck.GroupBy(CopyKey).ToDictionary(group => group.Key, group => group.Count());
			// Deckbuilding can include heroes and Titans. Start of Game and recipe cards cannot join.
			var pool = Cards.All.Where(p => Cards.IsWildCollectible(p) && p.Implemented &&
				(game.FormatType != FormatType.FT_STANDARD || Cards.StandardSets.Contains(p.Set)) &&
				AllowedInBand(p, c.BaseClass, destination) &&
				(!copies.TryGetValue(CopyKey(p), out int n) || n < p.MaxAllowedInDeck))
				.GroupBy(CopyKey).Select(group => group.First()).ToList();
			var result = new List<Card>();
			while (result.Count < SideboardSize && pool.Count > 0)
			{
				int index = game.Random.Next(pool.Count);
				Card card = pool[index];
				pool.RemoveAt(index);
				if (c.BaseClass == CardClass.DEATHKNIGHT &&
					!DeathKnightRunes.CanAdd(DeathKnightRunes.Required(deck.Concat(result)), card))
					continue;
				if (card[GameTag.TOURIST] != 0 && deck.Concat(result).Any(p => p[GameTag.TOURIST] != 0))
					continue;
				result.Add(card);
			}
			return result;
		}

		private static bool ClassOrNeutral(Controller c, Card p) => p.Class == c.BaseClass || p.Class == CardClass.NEUTRAL;

		private static IEnumerable<Card> Pick(Game game, Controller c, Dictionary<string, List<Card>> picks, string rule,
			int count, Func<Card, bool> legal)
		{
			if (picks != null && picks.TryGetValue(rule, out List<Card> chosen))
				return chosen.Take(count);
			Card[] pool = (game.FormatType == FormatType.FT_STANDARD ? Cards.AllStandard : Cards.AllWild)
				.Where(p => p.Implemented && legal(p) && p.Id != rule).ToArray();
			var result = new List<Card>();
			for (int n = 0; n < count && n < pool.Length; n++)
			{
				int k = n + game.Random.Next(pool.Length - n);
				(pool[n], pool[k]) = (pool[k], pool[n]);
				result.Add(pool[n]);
			}
			return result;
		}

		private static void AddToDeck(Controller c, Card card, IPlayable rule)
		{
			// A deck rule (Azalina, Beatrix) must not overfill the deck like the server: stop at the cap.
			if (c.DeckZone.IsFull)
				return;
			c.DeckCards.Add(card);
			IPlayable copy = Entity.FromCard(c, card);
			if (rule != null)
				copy[GameTag.DISPLAYED_CREATOR] = rule.Id;
			c.DeckZone.Add(copy, 0);
		}

		private static void AddToSideboard(Controller c, Card card, Card rule)
		{
			IPlayable entity = Entity.FromCard(c, card);
			entity[SideboardOf] = rule.AssetId;
			c.SetasideZone.Add(entity);
		}

		/// <summary>The picks of <paramref name="rule"/> still outside the deck.</summary>
		internal static List<IPlayable> Sideboard(Controller c, string rule)
		{
			int asset = Cards.FromId(rule).AssetId;
			return c.SetasideZone.Where(e => e[SideboardOf] == asset).ToList();
		}

		/// <summary>
		/// King of the Underbelly / E.T.C.: Discover one of the remaining picks (a single one is given), which leaves the
		/// sideboard; <paramref name="discount"/> is taken off its Cost. Replays: three new SETASIDE options, the pick goes
		/// to the hand; the next Battlecry offers the rest.
		/// </summary>
		internal static ISimpleTask DiscoverFromSideboard(string rule, int discount) => new CustomTask((g, c, s, t, st) =>
		{
			int ruleAsset = Cards.FromId(rule).AssetId;

			void Take(Controller owner, IPlayable picked)
			{
				if (picked == null)
					return;
				// Remove only one copy: a duplicated sideboard card can be offered more than once.
				IPlayable left = Sideboard(owner, rule).FirstOrDefault(e => e.Card == picked.Card);
				if (left != null)
					owner.SetasideZone.Remove(left);
				if (discount > 0 && picked.Zone?.Type == Zone.HAND)
					Effects.ReduceCost(discount).ApplyTo(picked);
			}

			void OpenNext(Game game, Controller owner, IEntity source)
			{
				List<IPlayable> rest = Sideboard(owner, rule);
				if (rest.Count == 0)
				{
					source[PendingSideboardPicks] = 0;
					return;
				}

				Card[] options = rest.Select(e => e.Card).Distinct().Take(SideboardSize).ToArray();
				if (rest.Count == 1 || options.Length == 1)
				{
					if (!owner.HandZone.IsFull)
					{
						IPlayable card = Entity.FromCard(owner, rest[0].Card);
						card[GameTag.DISPLAYED_CREATOR] = source.Id;
						Generic.AddHandPhase.Invoke(owner, card);
						Take(owner, card);
					}
					int rem = source[PendingSideboardPicks];
					if (rem > 0)
					{
						source[PendingSideboardPicks] = rem - 1;
						OpenNext(game, owner, source);
					}
					return;
				}

				Generic.CreateChoiceCards.Invoke(owner, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, options,
					new CustomTask((g2, c2, s2, picked, st2) =>
					{
						Take(c2, picked);
						int rem = s2[PendingSideboardPicks];
						if (rem > 0)
						{
							s2[PendingSideboardPicks] = rem - 1;
							OpenNext(g2, c2, s2);
						}
					}));

				Choice created = owner.Choice;
				while (created?.NextChoice != null)
					created = created.NextChoice;
				if (created?.Choices != null && created.Choices.Count > 0 &&
					game.IdEntityDic.TryGetValue(created.Choices[0], out IPlayable opt0))
					opt0[SideboardChoiceMarker] = ruleAsset;
			}

			bool HasOpenChoice(Choice head)
			{
				for (Choice cur = head; cur != null; cur = cur.NextChoice)
					if (cur.SourceId == s.Id && cur.Choices != null && cur.Choices.Count > 0 &&
						g.IdEntityDic.TryGetValue(cur.Choices[0], out IPlayable opt0) &&
						opt0[SideboardChoiceMarker] == ruleAsset)
						return true;
				return false;
			}

			// A repeated Battlecry (Brann, Shudderblock) fires while the first Discover is still open:
			// defer it so the next Discover is built after the first pick leaves the sideboard.
			if (c.Choice != null && HasOpenChoice(c.Choice))
			{
				s[PendingSideboardPicks] = s[PendingSideboardPicks] + 1;
				return;
			}

			OpenNext(g, c, s);
		});
	}
}
