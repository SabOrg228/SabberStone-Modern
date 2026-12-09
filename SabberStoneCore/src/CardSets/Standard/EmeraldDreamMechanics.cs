// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Keyword subsystems — Temporary, Questline, Imbue, Dark Gift, Kindred.
	/// The observed behavior are taken from the replays .
	/// </summary>
	internal static class EmeraldDreamMechanics
	{
		// ------------------------------------------------------------------
		// Temporary: invisible GBL_999e, discarded at the end of the owner's turn (a real discard).
		// ------------------------------------------------------------------

		internal const string TemporaryEnchantment = "GBL_999e";

		/// <summary>Engine-only tag: Spell Damage of one spell card, added to its own damage (TLC_223e).</summary>
		internal const GameTag OwnSpellDamage = (GameTag)90065;

		internal static bool IsTemporary(IPlayable p) => p[GameTag.TEMPORARY] == 1;

		/// <summary>Locations activated without a target (see <see cref="Location.NeedsTarget"/>).</summary>
		internal static readonly HashSet<string> UntargetedLocations = new HashSet<string> { "TLC_449", "ETC_449", "WON_015" };

		internal static void MakeTemporary(Game g, IEntity source, IPlayable card)
		{
			if (card == null || IsTemporary(card))
				return;
			Generic.AddEnchantmentBlock(g, Cards.FromId(TemporaryEnchantment), (IPlayable)source, card);
		}

		/// <summary>Adds a new card to the hand and makes it Temporary; null when the hand is full.</summary>
		internal static IPlayable AddTemporary(Game g, Controller c, IEntity source, Card card)
		{
			if (card == null || c.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, entity);
			MakeTemporary(g, source, entity);
			return entity;
		}

		internal static Power TemporaryPower() => new Power
		{
			Enchant = new Enchant(GameTag.TEMPORARY, EffectOperator.SET, 1) { RemoveWhenPlayed = true },
			Trigger = new Trigger(TriggerType.TURN_END)
			{
				TriggerSource = TriggerSource.ALL,
				EitherTurn = true,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Enchantment e) || !(e.Target is IPlayable card))
						return;
					if (card.Controller != g.CurrentPlayer)
						return;
					RemoveEnchantmentTask.Task.Process(g, c, e, null);
					if (card.Zone is HandZone)
						Generic.DiscardBlock.Invoke(card.Controller, card);
				})
			}
		};

		// ------------------------------------------------------------------
		// Discover
		// ------------------------------------------------------------------

		/// <summary>Collectible cards in the current game format.</summary>
		internal static IEnumerable<Card> FormatPool(Game g) => GoldwingMinionsCardsGen.FormatPool(g);

		/// <summary>Three distinct cards: class cards of the player's class and neutrals (the engine's weighting).</summary>
		internal static Card[] DiscoverChoices(Game g, Controller c, Func<Card, bool> filter, bool anyClass = false,
			IEnumerable<Card> pool = null)
		{
			pool = (pool ?? FormatPool(g)).Where(Cards.CanGenerate);
			Card[][] sets;
			if (anyClass)
				sets = new[] { pool.Where(filter).ToArray() };
			else
			{
				CardClass cls = c.HeroClass;
				Card[] all = pool.Where(p => Cards.IsClassOrNeutral(p, cls) && filter(p)).ToArray();
				sets = new[] { all.Where(p => !Cards.IsClassCard(p, cls)).ToArray(), all.Where(p => Cards.IsClassCard(p, cls)).ToArray() };
			}
			Card[] choices = DiscoverTask.GetChoices(sets, 3, g.Random);
			if (choices.Length > 0)
				g.OnRandomHappened(true);
			return choices;
		}

		/// <summary>The choice just created by <see cref="Generic.CreateChoiceCards"/> (last in the queue).</summary>
		internal static Choice LastChoice(Controller c)
		{
			Choice choice = c.Choice;
			while (choice?.NextChoice != null)
				choice = choice.NextChoice;
			return choice;
		}

		/// <summary>
		/// Discover from the player's own deck: up to three distinct cards are shown as copies; the pick draws the
		/// original from the deck (replays of TLC_451 and EDR_856: the copies stay aside, the deck entity is drawn).
		/// </summary>
		internal static void DiscoverFromDeck(Game g, Controller c, IEntity source, Func<IPlayable, bool> filter,
			Action<Game, Controller, IEntity, IPlayable> onDrawn, Func<int, string> giftFor = null)
		{
			List<List<IPlayable>> groups = c.DeckZone.Where(filter).GroupBy(p => p.Card.Id)
				.Select(grp => grp.ToList()).ToList();
			if (groups.Count == 0)
				return;
			var picked = new List<IPlayable>();
			while (picked.Count < 3 && groups.Count > 0)
			{
				int i = g.Random.Next(groups.Count);
				List<IPlayable> grp = groups[i];
				groups.RemoveAt(i);
				picked.Add(grp[g.Random.Next(grp.Count)]);
			}
			g.OnRandomHappened(true);
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				picked.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
				{
					c2[(GameTag)90023] = g2.Turn;  // ChoicePick skips the "discovered this turn" mark for STACK
					QuestCardsGen.OnDiscover(g2, c2);
					if (!(t2 is IPlayable copy) || !g2.IdEntityDic.TryGetValue(copy[GameTag.LINKED_ENTITY], out IPlayable original))
						return;
					if (original.Zone != c2.DeckZone)
						return;
					IPlayable drawn = Generic.Draw(c2, original);
					if (drawn != null && drawn.Zone is HandZone)
					{
						string gift = copy[DarkGiftSlot] > 0 ? DarkGifts[copy[DarkGiftSlot] - 1] : null;
						if (gift != null)
							ApplyDarkGift(g2, c2, s2, drawn, gift);
						onDrawn?.Invoke(g2, c2, s2, drawn);
						MovementOfEnvyCardsGen.OnDiscovered(g2, c2, drawn);
					}
				}));
			Choice choice = LastChoice(c);
			for (int i = 0; i < choice.Choices.Count; i++)
			{
				IPlayable copy = g.IdEntityDic[choice.Choices[i]];
				copy[GameTag.LINKED_ENTITY] = picked[i].Id;
			}
			if (giftFor != null)
				AssignDarkGifts(g, choice);
		}

		// ------------------------------------------------------------------
		// Dark Gift: every option of the Discover gets its own gift (no repeats); the gift is applied to the pick.
		// ------------------------------------------------------------------

		/// <summary>Engine-only tag: 1-based index of the Dark Gift attached to a Discover option.</summary>
		private const GameTag DarkGiftSlot = (GameTag)90064;

		/// <summary>Gift pool seen in 132 replay creations (EDR_100t4 and EDR_100t10 never appear).</summary>
		internal static readonly string[] DarkGifts =
		{
			"EDR_100t", "EDR_100t1", "EDR_100t2", "EDR_100t3", "EDR_100t5",
			"EDR_100t6", "EDR_100t7", "EDR_100t8", "EDR_100t9", "EDR_100t13"
		};

		internal static Func<int, string> WithDarkGift => i => DarkGifts[i];

		/// <summary>Stores a distinct gift index (1-based, TAG_SCRIPT_DATA_NUM_5) on every option of the choice.</summary>
		internal static void AssignDarkGifts(Game g, Choice choice)
		{
			List<int> pool = Enumerable.Range(0, DarkGifts.Length).ToList();
			foreach (int id in choice.Choices)
			{
				int k = g.Random.Next(pool.Count);
				g.IdEntityDic[id][DarkGiftSlot] = pool[k] + 1;
				pool.RemoveAt(k);
			}
			g.OnRandomHappened(true);
		}

		/// <summary>A new card in the hand (DISPLAYED_CREATOR = source); null when the hand is full.</summary>
		internal static IPlayable AddCopy(Controller c, IEntity source, Card card)
		{
			if (c.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card, new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } });
			Generic.AddHandPhase.Invoke(c, entity);
			return entity;
		}

		internal static string GiftOf(IPlayable option) =>
			option[DarkGiftSlot] > 0 ? DarkGifts[option[DarkGiftSlot] - 1] : null;

		/// <summary>
		/// Discover from a card pool where every option carries a Dark Gift; the pick goes to the hand with its gift.
		/// <paramref name="afterPick"/> runs on the card in hand (source = the discover source).
		/// </summary>
		internal static void DiscoverWithDarkGift(Game g, Controller c, IEntity source, Card[] choices,
			Action<Game, Controller, IEntity, IPlayable, Choice> afterPick = null, bool gift = true)
		{
			if (choices.Length == 0)
				return;
			Choice created = null;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable picked))
						return;
					string giftId = GiftOf(picked);
					if (giftId != null && picked.Zone is HandZone)
						ApplyDarkGift(g2, c2, s2, picked, giftId);
					afterPick?.Invoke(g2, c2, s2, picked, created);
				}));
			created = LastChoice(c);
			if (gift)
				AssignDarkGifts(g, created);
		}

		/// <summary>The gift's own enchantment on the card; Sweet Dreams also puts the card on top of the deck.</summary>
		internal static void ApplyDarkGift(Game g, Controller c, IEntity source, IPlayable card, string giftId)
		{
			var creator = (IPlayable)source;
			switch (giftId)
			{
				case "EDR_100t8":
					Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_100t8e1"), creator, card);
					if (card.Zone is HandZone hand)
					{
						hand.Remove(card);
						c.DeckZone.Add(card);
					}
					break;
				default:
					Generic.AddEnchantmentBlock(g, Cards.FromId(giftId + "e"), creator, card);
					break;
			}
			card[GameTag.HAS_DARK_GIFT] = 1;
			// Wallow, the Wretched gets a copy of the gift (the gift's enchantment only).
			ShroomscavateCardsGen.OnDarkGift(g, c, creator, card, giftId == "EDR_100t8" ? "EDR_100t8e1" : giftId + "e");
		}

		/// <summary>Persisting Horror: Reborn with full Health and enchantments (the CAP_800 path in Game).</summary>
		internal static bool HasPersistingHorror(Minion m) =>
			m.AppliedEnchantments != null && m.AppliedEnchantments.Any(e => e.Card.Id == "EDR_100t9e");

		/// <summary>Living Nightmare: playing this minion summons a 2/2 copy of it (after-play phase of PlayCard).</summary>
		internal static void LivingNightmare(Game g, Minion m)
		{
			Enchantment gift = m.AppliedEnchantments?.FirstOrDefault(e => e.Card.Id == "EDR_100t5e");
			if (gift == null || m.Zone != m.Controller.BoardZone || m.Controller.BoardZone.IsFull)
				return;
			IPlayable copy = Generic.Copy(m.Controller, gift, m, Zone.PLAY);
			if (copy is Minion summoned && summoned.Zone == m.Controller.BoardZone)
				Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_100t5e5"), gift, summoned);
		}

		/// <summary>Rude Awakening: this minion's Battlecries trigger twice.</summary>
		internal static bool BattlecryTwice(Minion m) =>
			(m.AppliedEnchantments != null && m.AppliedEnchantments.Any(e => e.Card.Id == "EDR_100t7e" || e.Card.Id == "JAIL_800hp2e")) ||
			CataclysmMechanics.ConsumeXenedar(m);

		// ------------------------------------------------------------------
		// Imbue: player tag 3527 counts imbues; the first one replaces the hero power with the class Blessing.
		// ------------------------------------------------------------------

		/// <summary>Imbue classes (client CollectionDeckTray.OnCardManuallyAddedByUser_CheckNeutralImbueAdjacent).</summary>
		internal static readonly Dictionary<CardClass, string> Blessings = new Dictionary<CardClass, string>
		{
			{ CardClass.DRUID, "EDR_847p" }, { CardClass.HUNTER, "EDR_850p" }, { CardClass.MAGE, "EDR_851p" },
			{ CardClass.PALADIN, "EDR_445p" }, { CardClass.PRIEST, "EDR_449p" }, { CardClass.SHAMAN, "EDR_448p" },
			{ CardClass.ROGUE, "END_000p" }, { CardClass.DEATHKNIGHT, "END_003p" }
		};

		internal static int ImbueLevel(Controller c) => Math.Max(1, c[GameTag.IMBUE_COUNT]);

		internal static void Imbue(Game g, Controller c, int times = 1)
		{
			for (int i = 0; i < times; i++)
			{
				c[GameTag.IMBUE_COUNT] = c[GameTag.IMBUE_COUNT] + 1;
				if (!Blessings.TryGetValue(c.HeroClass, out string blessing))
					continue;
				if (c.Hero.HeroPower.Card.Id != blessing)
					new ReplaceHeroPower(Cards.FromId(blessing)).Process(g, c, c.Hero, null);
				c.Hero.HeroPower[GameTag.TAG_SCRIPT_DATA_NUM_1] = c[GameTag.IMBUE_COUNT];
			}
		}

		internal static ISimpleTask ImbueTask(int times = 1) =>
			new CustomTask((g, c, s, t, st) => Imbue(g, c, times));

		// ------------------------------------------------------------------
		// Kindred: a card played on your previous turn shares a minion type or a spell school with this one.
		// ------------------------------------------------------------------

		internal static bool Shares(Card a, Card b)
		{
			if (a.Type == CardType.MINION && b.Type == CardType.MINION)
			{
				Race[] ra = Races(a), rb = Races(b);
				if (ra.Length == 0 || rb.Length == 0)
					return false;
				return ra.Intersect(rb).Any();
			}
			if (a.Type == CardType.SPELL && b.Type == CardType.SPELL)
			{
				int sa = a[GameTag.SPELL_SCHOOL], sb = b[GameTag.SPELL_SCHOOL];
				return sa > 0 && sa == sb;
			}
			return false;
		}

		private static Race[] Races(Card card) =>
			Enum.GetValues(typeof(Race)).Cast<Race>()
				.Where(r => r != Race.INVALID && r != Race.BLANK && r != Race.ALL && card.IsRace(r))
				.ToArray();

		internal static bool KindredActive(Controller c, Card card)
		{
			int lastTurn = c.Game.Turn - 2;
			if (lastTurn < 1)
				return false;
			List<PlayHistoryEntry> history = c.PlayHistory;
			for (int i = history.Count - 1; i >= 0; i--)
			{
				PlayHistoryEntry e = history[i];
				if (e.Turn < lastTurn)
					break;
				if (e.Turn == lastTurn && e.SourceController == c.PlayerId && Shares(card, e.SourceCard))
					return true;
			}
			return false;
		}

		/// <summary>Returns the number of times the card's Kindred effect resolves and spends one repeat marker.</summary>
		internal static int KindredCount(Controller c, Card card)
		{
			if (!KindredActive(c, card))
				return 0;

			Enchantment marker = c.AppliedEnchantments?.FirstOrDefault(e => e.Card.Id == KindredTwiceEnchant);
			if (marker == null)
				return 1;

			marker.Remove();
			return 2;
		}

		/// <summary>Controller marker created by Primalfin Challenger for the next Kindred effect.</summary>
		internal const string KindredTwiceEnchant = "TLC_251e";

		// ------------------------------------------------------------------
		// Questline: on the threshold the stage goes aside, the next stage enters the secret zone with no progress,
		// then the reward resolves from the finished stage (replays of SW_091).
		// ------------------------------------------------------------------

		/// <summary>Engine-only tags of questline stages (per stage entity, so every stage starts clean).</summary>
		internal const GameTag QuestData = (GameTag)90068;
		internal const GameTag QuestData2 = (GameTag)90069;

		/// <summary>Engine-only tag of a drawn card: id of the Final Showdown stage that counted the draw.</summary>
		internal const GameTag DrawnForQuest = (GameTag)90070;

		/// <summary>Engine-only tag of a card in hand: the last turn it can't be played (Fizzflash Distractor).</summary>
		internal const GameTag DistractedUntilTurn = (GameTag)90066;

		/// <summary>Engine-only controller tags of the questline legendaries (player enchantments on the server).</summary>
		internal const GameTag Blightborn = (GameTag)90067;
		internal const GameTag Stormcaller = (GameTag)90071;

		internal static bool IsDistracted(IPlayable p) => p[DistractedUntilTurn] >= p.Game.Turn;

		/// <summary>Blightborn Tamsin: damage this hero takes on its owner's turn damages the opponent instead.</summary>
		internal static bool RedirectsDamage(Hero hero) =>
			hero.Controller[Blightborn] > 0 && hero.Game.CurrentPlayer == hero.Controller;

		/// <summary>Stormcaller Bru'kan: your spells cast twice.</summary>
		internal static bool SpellsCastTwice(Controller c) => c[Stormcaller] > 0;

		/// <summary>Adds progress to a questline stage and resolves it when the total is reached.</summary>
		internal static void QuestlineProgress(Game g, Controller c, Spell quest, int amount, string nextStage,
			ISimpleTask reward)
		{
			if (amount <= 0 || quest.Zone != c.SecretZone)
				return;
			quest.QuestProgress = quest.QuestProgress + amount;
			if (quest.QuestProgress < quest.QuestTotalProgress)
				return;

			quest.ActivatedTrigger?.Remove();
			quest.ActivatedTrigger = null;
			c.SecretZone.Remove(quest);
			quest[GameTag.REVEALED] = 1;
			c.SetasideZone.Add(quest);

			if (nextStage != null)
			{
				var stage = (Spell)Entity.FromCard(c, Cards.FromId(nextStage), new EntityData
				{
					{ GameTag.CREATOR, quest.Id },
					{ GameTag.DISPLAYED_CREATOR, quest.Id }
				});
				if (!c.SecretZone.IsFull && c.SecretZone.Quest?.Card.AssetId != stage.Card.AssetId &&
					!c.SecretZone.Any(active => active.Card.AssetId == stage.Card.AssetId))
				{
					stage.Power?.Trigger?.Activate(stage);
					c.SecretZone.Add(stage);
					stage.IsExhausted = true;
				}
				else
					c.GraveyardZone.Add(stage);
			}
			if (reward != null)
				g.TaskQueue.Enqueue(reward, c, quest, null);
		}
	}
}
