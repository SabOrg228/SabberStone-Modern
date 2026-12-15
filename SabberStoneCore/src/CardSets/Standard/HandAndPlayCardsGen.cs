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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using P64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// shared primitives: a choice among hand cards, moving a card between players, and the
	/// "if you play it this turn" mark. The mark lives in engine tags of the card, so a clone keeps it.
	/// </summary>
	internal static class HandAndPlayMechanics
	{
		internal enum PlayedKind
		{
			None, DrawOriginal, OthersFromDeck, OthersFromPool, DiscoverNature, Edwin, CactusCutter, Stealth, Hataaru, Stiltstepper
		}

		private const GameTag MarkTurn = (GameTag)90551, MarkKind = (GameTag)90552, MarkSource = (GameTag)90553,
			MarkOne = (GameTag)90554, MarkTwo = (GameTag)90555;

		/// <summary>Engine-only tag: the turn on which this spell casts twice (WW_425).</summary>
		internal const GameTag TwiceOnTurn = (GameTag)90556;

		/// <summary>Engine-only tag: makes GDB_129e a removable enchantment (it carries no stats).</summary>
		internal const GameTag Stolen = (GameTag)90557;

		internal const int Nature = 4;

		internal static void Mark(Game g, IPlayable card, PlayedKind kind, IEntity source, int one = 0, int two = 0)
		{
			card[MarkTurn] = g.Turn;
			card[MarkKind] = (int)kind;
			card[MarkSource] = source.Id;
			card[MarkOne] = one;
			card[MarkTwo] = two;
		}

		internal static bool CastsTwice(Spell spell) => spell[TwiceOnTurn] > 0 && spell[TwiceOnTurn] == spell.Game.Turn;

		/// <summary>Called from PlayCard after the card resolved; fires the mark once, on the turn it was set.</summary>
		internal static void OnPlayed(Game g, Controller c, IPlayable card)
		{
			if (card[MarkTurn] == 0)
				return;
			bool thisTurn = card[MarkTurn] == g.Turn;
			var kind = (PlayedKind)card[MarkKind];
			int sourceId = card[MarkSource], one = card[MarkOne], two = card[MarkTwo];
			card[MarkTurn] = 0;
			card[MarkKind] = 0;
			if (!thisTurn)
				return;

			g.IdEntityDic.TryGetValue(sourceId, out IPlayable source);
			switch (kind)
			{
				case PlayedKind.DrawOriginal:
					if (g.IdEntityDic.TryGetValue(one, out IPlayable original) && original.Zone == c.DeckZone)
						Generic.Draw(c, original);
					break;
				case PlayedKind.OthersFromDeck:
					P64.DiscoverFromDeck(g, c, source ?? card, p => p.Id == one || p.Id == two, null);
					break;
				case PlayedKind.OthersFromPool:
					Card[] others = new[] { one, two }.Where(id => id > 0).Select(Cards.FromAssetId).ToArray();
					if (others.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, source ?? card, null, ChoiceType.GENERAL, ChoiceAction.HAND, others, null);
					break;
				case PlayedKind.DiscoverNature:
					Card[] nature = P64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Nature);
					if (nature.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, source ?? card, null, ChoiceType.GENERAL, ChoiceAction.HAND, nature, null);
					break;
				case PlayedKind.Edwin:
					if (source?.Zone?.Type == Zone.PLAY)
					{
						M74.Enchant(g, source, source, "DED_510e2");
						IPlayable next = Generic.Draw(c);
						if (next != null && next.Zone is HandZone)
							Mark(g, next, PlayedKind.Edwin, source);
					}
					break;
				case PlayedKind.CactusCutter:
					if (source?.Zone?.Type == Zone.PLAY)
						M74.Enchant(g, source, source, "WW_327e2");
					break;
				case PlayedKind.Stiltstepper:
					M74.Enchant(g, source ?? card, c.Hero, "DMF_229e");
					break;
				case PlayedKind.Hataaru:
					HataaruDiscover(g, c, source ?? card);
					break;
				case PlayedKind.Stealth:
					if (card is Minion && card.Zone?.Type == Zone.PLAY)
						M74.Enchant(g, card, card, "WC_016e2");
					break;
			}
		}

		/// <summary>
		/// GDB_136: Discover a spell and reduce its Cost by (1); if the pick is played this turn the effect repeats
		/// (replays: the pick gets "Cost - 1" and the one-turn enchantment GDB_136e).
		/// </summary>
		internal static void HataaruDiscover(Game g, Controller c, IEntity source)
		{
			Card[] choices = P64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL);
			if (choices.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2?.Zone is HandZone))
						return;
					M74.Enchant(g2, s2, t2, M74.ReduceCostOne);
					Mark(g2, t2, PlayedKind.Hataaru, s2);
				}));
		}

		/// <summary>A choice among the given hand cards; <paramref name="pick"/> gets the card if it is still in hand.</summary>
		internal static void ChooseInHand(Controller c, IEntity source, IEnumerable<IPlayable> options,
			Action<Game, Controller, IEntity, IPlayable> pick)
		{
			List<int> ids = options.Select(p => p.Id).ToList();
			if (ids.Count == 0)
				return;
			Generic.QueueChoice(c, new Choice(c)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.STACK,
				Choices = ids,
				SourceId = source.Id,
				AfterChooseTask = new CustomTask((g, cc, s, t, st) =>
				{
					if (t != null && t.Controller == cc && t.Zone?.Type == Zone.HAND)
						pick(g, cc, s, t);
				})
			});
		}

		/// <summary>Moves a card to the hand of another player; a full hand discards it.</summary>
		internal static void GiveToHand(Controller to, IPlayable card)
		{
			card.Zone.Remove(card);
			card.Controller = to;
			if (to.HandZone.IsFull)
				to.GraveyardZone.Add(card);
			else
				to.HandZone.Add(card);
		}

		/// <summary>Takes a hand card and shuffles it into its owner's deck.</summary>
		internal static void ShuffleFromHand(Controller c, IEntity source, IPlayable card)
		{
			if (c.DeckZone.IsFull)
				return;
			card.Zone.Remove(card);
			Generic.ShuffleIntoDeck.Invoke(c, source, card);
		}
	}

	/// <summary>
	/// pick a concrete card of the deck or the hand and remember it.
	/// </summary>
	internal static class HandAndPlayCardsGen
	{
		private const int Fel = 7, Shadow = 6, Frost = 3, Arcane = 1;   // SPELL_SCHOOL tag values (SpellSchoolMetadata)
		private const string Coin = "GAME_005";

		private static bool IsFelSpell(IPlayable p) => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == Fel;

		private static bool IsSpellOf(IPlayable p, int school) => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == school;

		private static readonly Race[] MinionTypes = Enum.GetValues(typeof(Race)).Cast<Race>()
			.Where(r => r != Race.INVALID && r != Race.ALL && r != Race.BLANK).ToArray();

		private static IEnumerable<Race> TypesOf(Card card) => MinionTypes.Where(card.IsRace);

		/// <summary>Battlecry: choose a Fel spell in your hand, get a copy of it.</summary>
		private static CardDef CopyFelSpell() => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
				HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone.Where(IsFelSpell), (g2, c2, s2, card) =>
				{
					if (!c2.HandZone.IsFull)
						Generic.Copy(c2, s2, card, Zone.HAND);
				}))
		});

		/// <summary>Draws three cards, then a choice among those that reached the hand.</summary>
		private static CardDef DrawThreeChooseOne(Action<Game, Controller, IEntity, IPlayable> pick) => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				var drawn = new List<IPlayable>();
				for (int i = 0; i < 3; i++)
				{
					IPlayable card = Generic.Draw(c);
					if (card != null && card.Zone is HandZone)
						drawn.Add(card);
				}
				HandAndPlayMechanics.ChooseInHand(c, s, drawn, pick);
			})
		});

		/// <summary>A Discover of cards from the pool; if the pick is played this turn, the other two are offered.</summary>
		internal static CardDef Map(Func<Game, Controller, Func<Card, bool>> filter) => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				Card[] choices = P64.DiscoverChoices(g, c, filter(g, c));
				if (choices.Length == 0)
					return;
				Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
					new CustomTask((g2, c2, s2, t2, st2) =>
					{
						if (t2?.Zone is HandZone)
						{
							int[] others = c2.Choice.Choices.Where(id => id != t2.Id)
								.Select(id => g2.IdEntityDic[id].Card.AssetId).ToArray();
							HandAndPlayMechanics.Mark(g2, t2, HandAndPlayMechanics.PlayedKind.OthersFromPool, s2,
								others.ElementAtOrDefault(0), others.ElementAtOrDefault(1));
						}
					}));
			})
		});

		/// <summary>Plays a deck card from an effect: a spell is cast, anything else enters play with its Battlecry.</summary>
		private static void PlayFromDeck(Game g, Controller c, IEntity source, IPlayable card)
		{
			ICharacter target = card.Card.MustHaveTargetToPlay ? ((Playable)card).GetRandomValidTarget() : null;
			switch (card)
			{
				case Spell spell:
					Cast(g, c, spell, target);
					break;
				case Minion minion:
					if (c.BoardZone.IsFull)
						return;
					Generic.RemoveFromZone(c, minion);
					Generic.SummonBlock.Invoke(g, minion, -1, source);
					if (minion.Card.Type == CardType.LOCATION) return;
					// The Battlecry runs before the next card (replay) and before AutoPick: a queued Discover
					// would leave its choice open into the opponent's turn (Regression:, Griftah).
					g.TaskQueue.StartEvent();
					minion.ActivateTask(PowerActivation.POWER, target);
					g.ProcessTasks();
					g.TaskQueue.EndEvent();
					AutoPick(g, c);
					break;
				case Weapon weapon:
					Generic.RemoveFromZone(c, weapon);
					c.Hero.AddWeapon(weapon);
					break;
			}
		}

		private static void Cast(Game g, Controller c, Spell spell, ICharacter target)
		{
			if (!c.SecretZone.CanAdd(spell))
				return;
			if (spell.Card.MustHaveTargetToPlay && target == null)
				return;
			Generic.RemoveFromZone(c, spell);
			Generic.CastSpell.Invoke(c, g, spell, target, 0);
			AutoPick(g, c);
		}

		private static void AutoPick(Game g, Controller c)
		{
			while (c.Choice != null)
				Generic.ChoicePick(c, g, c.Choice.Choices.Choose(g.Random));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			Quarantine(cards);
			HandChoice(cards);
			FromDeck(cards);
			FilteredDraw(cards);
			PlayedThisTurn(cards);
		}

		private static void Quarantine(IDictionary<string, CardDef> cards)
		{
			// [RLK_534] Soul Barrage - When you play or discard this, deal 5 damage randomly split among all enemies.
			// Replays: the discard is TriggerKeyword=335 on the card itself, five separate 1-damage hits. ImmuneToSpellpower.
			cards["RLK_534"] = DiscardCardsGen.OnPlayOrDiscard(
				() => new EnqueueTask(5, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)));

			// [CATA_493] Duke of Below - Rush. Has +2/+2 for each card you've discarded this game.
			cards["CATA_493"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DISCARD)
				{
					TriggerActivation = TriggerActivation.HAND_OR_PLAY,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => RefreshDuke(s))
				}
			});
			cards["CATA_493e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
		}

		// Replays show the bonus in hand. Playing or copying a buffed Duke can retain its enchantments.
		internal static void RefreshDuke(IEntity entity)
		{
			if (entity.Card.Id != "CATA_493" || !(entity is Minion duke) || duke.IsSilenced ||
				(duke.Zone?.Type != Zone.HAND && duke.Zone?.Type != Zone.PLAY))
				return;
			int applied = duke.AppliedEnchantments?.Count(e => e.Card.Id == "CATA_493e") ?? 0;
			for (int i = applied; i < duke.Controller.NumDiscardedThisGame; i++)
				M74.Enchant(duke.Game, duke, duke, "CATA_493e");
		}

		private static void HandChoice(IDictionary<string, CardDef> cards)
		{
			// [AV_308] Grave Defiler - Battlecry: Choose a Fel spell in your hand. Get a copy of it.
			cards["AV_308"] = CopyFelSpell();

			// [CATA_697] Malevolent Mutant - Battlecry: Choose a Fel spell in your hand. Get a copy of it.
			cards["CATA_697"] = CopyFelSpell();

			// [BE_566] Wormriddled Wriggler - Battlecry: Choose a card in your hand to shuffle into your deck. It costs (1) less.
			cards["BE_566"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone, (g2, c2, s2, card) =>
					{
						HandAndPlayMechanics.ShuffleFromHand(c2, s2, card);
						M74.Enchant(g2, s2, card, M74.ReduceCostOne);
					}))
			});

			// [CATA_200] Agent of the Old Ones - Battlecry: Choose a card in your hand to transform into a Coin.
			cards["CATA_200"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone, (g2, c2, s2, card) =>
						Generic.ChangeEntityBlock.Invoke(c2, card, Cards.FromId(Coin), true)))
			});

			// [CATA_209] Battlefield Blaster - Battlecry: Choose a spell in your hand to give Spell Damage +1.
			cards["CATA_209"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone.Where(p => p.Card.Type == CardType.SPELL),
						(g2, c2, s2, card) => M74.Enchant(g2, s2, card, "CATA_209e")))
			});
			cards["CATA_209e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(P64.OwnSpellDamage, EffectOperator.ADD, 1))
			});

			// [CATA_721] Sheltered Survivor - Battlecry: Choose a card in your hand to shuffle into your deck. Draw a card.
			cards["CATA_721"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone, (g2, c2, s2, card) =>
					{
						HandAndPlayMechanics.ShuffleFromHand(c2, s2, card);
						Generic.Draw(c2);
					}))
			});

			// [CATA_897] Gemstone Hoarder - Battlecry: Choose a card in your hand to discard. Deathrattle: Get it back.
			// It costs (1) less. Replay: the discard fires RLK_534's own trigger; the card back is a new entity.
			cards["CATA_897"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone, (g2, c2, s2, card) =>
					{
						s2[GameTag.TAG_SCRIPT_DATA_NUM_1] = card.Id;
						Generic.DiscardBlock.Invoke(c2, card);
					})),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int id = s[GameTag.TAG_SCRIPT_DATA_NUM_1];
					if (id <= 0 || !g.IdEntityDic.TryGetValue(id, out IPlayable discarded) || c.HandZone.IsFull)
						return;
					IPlayable back = M66.AddToHand(c, s, discarded.Card);
					M74.Enchant(g, s, back, M74.ReduceCostOne);
				})
			});

			// [JAIL_206] Dark Bribe - Draw 3 cards. Pick one to give to your opponent.
			cards["JAIL_206"] = DrawThreeChooseOne((g, c, s, card) => HandAndPlayMechanics.GiveToHand(c.Opponent, card));

			// [RLK_533] Scourge Supplies - Draw 3 cards. Choose one to discard.
			cards["RLK_533"] = DrawThreeChooseOne((g, c, s, card) => Generic.DiscardBlock.Invoke(c, card));

			// [REV_507] Dispose of Evidence - Give your hero +3 Attack this turn. Pick from 3 cards in your hand to shuffle
			// into your deck.
			cards["REV_507"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new AddEnchantmentTask("REV_507e", EntityType.HERO).Process(g, c, s, t, st);
					List<IPlayable> hand = c.HandZone.ToList();
					var offered = new List<IPlayable>();
					while (offered.Count < 3 && hand.Count > 0)
					{
						IPlayable next = M74.RandomOf(g, hand);
						hand.Remove(next);
						offered.Add(next);
					}
					HandAndPlayMechanics.ChooseInHand(c, s, offered,
						(g2, c2, s2, card) => HandAndPlayMechanics.ShuffleFromHand(c2, s2, card));
				})
			});
			cards["REV_507e"] = new CardDef(new Power { Enchant = Enchants.Enchants.GetAutoEnchantFromText("REV_507e") });
		}

		private static void FromDeck(IDictionary<string, CardDef> cards)
		{
			// [GDB_467] Quasar - Shuffle your hand into your deck. Reduce the Cost of cards in your deck by (3).
			cards["GDB_467"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in c.HandZone.ToList())
						HandAndPlayMechanics.ShuffleFromHand(c, s, card);
					foreach (IPlayable card in c.DeckZone.ToList())
						M74.Enchant(g, s, card, "GBL_004e");
				})
			});
			cards["GBL_004e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });

			// [BAR_875] Sword of the Fallen - After your hero attacks, cast a Secret from your deck.
			// A secret that can't be put in play (a repeat, or a full zone) stays in the deck, as in PlayTask.
			cards["BAR_875"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var secret = M74.RandomOf(g, c.DeckZone.OfType<Spell>().Where(p => p.IsSecret && c.SecretZone.CanAdd(p)).ToList());
						if (secret != null)
							Cast(g, c, secret, null);
					})
				}
			});

			// [LEG_CS3_028] Thrive in the Shadows - Discover a spell from your deck.
			cards["LEG_CS3_028"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.SPELL, null))
			});

			// [DEEP_026] Pendant of Earth - Discover a minion from your deck. Restore Health to your hero equal to its Cost.
			cards["DEEP_026"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.MINION, (g2, c2, s2, drawn) =>
						new HealTask(drawn.Cost, EntityType.HERO).Process(g2, c2, s2, null)))
			});

			// [GDB_451] Triangulate - Discover a different spell from your deck. Shuffle 3 copies of it into your deck.
			cards["GDB_451"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.SPELL && p.Card.Id != s.Card.Id,
						(g2, c2, s2, drawn) =>
						{
							for (int i = 0; i < 3; i++)
								Generic.ShuffleIntoDeck.Invoke(c2, s2, Entity.FromCard(c2, drawn.Card));
						}))
			});

			// [VAC_408] Birdwatching - Discover a minion from your deck. Give all copies of it +2/+1 (wherever they are).
			cards["VAC_408"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.MINION, (g2, c2, s2, drawn) =>
					{
						foreach (IPlayable copy in c2.HandZone.Concat(c2.DeckZone).Concat(c2.BoardZone)
							.Where(p => p.Card == drawn.Card).ToList())
							M74.Enchant(g2, s2, copy, "VAC_408e");
					}))
			});
			cards["VAC_408e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [TLC_438] Violet Treasuregill - Battlecry: Cast a random spell from your deck that costs (2) or less
			// (targets this if possible). Replay: POWER of the spell with Target=the Treasuregill.
			cards["TLC_438"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var spell = M74.RandomOf(g, c.DeckZone.OfType<Spell>().Where(p => p.Cost <= 2 && c.SecretZone.CanAdd(p)).ToList());
					if (spell == null)
						return;
					ICharacter target = spell.Card.MustHaveTargetToPlay
						? (s is ICharacter self && spell.IsValidPlayTarget(self) ? self : spell.GetRandomValidTarget())
						: null;
					Cast(g, c, spell, target);
				})
			});

			// [TOY_884] Crane Game - Summon copies of two Demons in your deck.
			cards["TOY_884"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> demons = c.DeckZone.Where(p => M74.IsMinionOf(p, Race.DEMON)).ToList();
					for (int i = 0; i < 2 && demons.Count > 0; i++)
					{
						IPlayable pick = M74.RandomOf(g, demons);
						demons.Remove(pick);
						M63.Summon(g, c, s, pick.Card);
					}
				})
			});

			// [EDR_031] Ohn'ahra - At the end of your turn, play the top 3 cards from your deck.
			// Replay: each card is revealed, then its POWER runs. Random targets, as for other forced casts.
			cards["EDR_031"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (var card in c.DeckZone.Reverse().Take(3).ToArray())
							if (card.Zone == c.DeckZone)
								PlayFromDeck(g, c, s, card);
					})
				}
			});
		}

		private static void FilteredDraw(IDictionary<string, CardDef> cards)
		{
			// [VAC_528] All You Can Eat - Draw three minions of different minion types.
			cards["VAC_528"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var taken = new List<Race>();
					for (int i = 0; i < 3; i++)
					{
						IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && TypesOf(p.Card).Any() &&
							!TypesOf(p.Card).Any(taken.Contains));
						if (drawn == null)
							return;
						taken.AddRange(TypesOf(drawn.Card));
					}
				})
			});

			// [TOY_882] Trinket Artist - Battlecry: Draw a Divine Shield minion and an Aura.
			// Aura is a spell with the Aura marker (tag 3429: PALADIN_AURA), not a minion with an aura effect.
			cards["TOY_882"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card[GameTag.DIVINE_SHIELD] > 0);
					M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL && p.Card[(GameTag)3429] > 0);
				})
			});

			// [WC_016] Shroud of Concealment - Draw 2 minions. Any played this turn gain Stealth for 1 turn.
			cards["WC_016"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
						if (drawn?.Zone is HandZone)
							HandAndPlayMechanics.Mark(g, drawn, HandAndPlayMechanics.PlayedKind.Stealth, s);
					}
				})
			});
			cards["WC_016e2"] = new CardDef(Power.OneTurnStealthEnchantmentPower);

			// [SW_444] Twilight Deceptor - Battlecry: If any hero took damage this turn, draw a Shadow spell.
			cards["SW_444"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.LastDamagedOnTurn == g.Turn || c.Opponent.Hero.LastDamagedOnTurn == g.Turn)
						M74.DrawWhere(g, c, p => IsSpellOf(p, Shadow));
				})
			});

			// [TOY_376] Watercolor Artist - Battlecry: Draw a Frost spell. At the start of your turns, reduce its Cost by (1).
			cards["TOY_376"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => IsSpellOf(p, Frost));
					if (drawn?.Zone is HandZone)
						M74.Enchant(g, s, drawn, "TOY_376e1");
				})
			});
			cards["TOY_376e1"] = cards["CATA_566e"];

			// [REV_310] Death Blossom Whomper - Battlecry: Draw a Deathrattle minion and gain its Deathrattle.
			cards["REV_310"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.DrawWhere(g, c, p => p is Minion && p.Card.Deathrattle);
					if (pick != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("REV_310e"), (IPlayable)s, s, -1, -1, pick.Id);
				})
			});
			cards["REV_310e"] = cards["DRG_031e"];
		}

		private static void PlayedThisTurn(IDictionary<string, CardDef> cards)
		{
			// [TLC_515] Cultist Map - Discover a card from your deck. If you play it this turn, also pick one of the others.
			cards["TLC_515"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					P64.DiscoverFromDeck(g, c, s, p => true, (g2, c2, s2, drawn) =>
					{
						int[] others = c2.Choice.Choices.Select(id => g2.IdEntityDic[id][GameTag.LINKED_ENTITY])
							.Where(id => id != drawn.Id).ToArray();
						HandAndPlayMechanics.Mark(g2, drawn, HandAndPlayMechanics.PlayedKind.OthersFromDeck, s2,
							others.ElementAtOrDefault(0), others.ElementAtOrDefault(1));
					}))
			});

			// [TLC_900] Hive Map - Discover a Fel spell. If you play it this turn, also pick one of the others.
			cards["TLC_900"] = Map((g, c) => p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Fel);

			// [TLC_435] Crypt Map - Discover a Frost Rune card. If you play it this turn, also pick one of the others.
			cards["TLC_435"] = Map((g, c) => p => p[GameTag.COST_FROST] > 0);

			// [TLC_464] Mountain Map - Discover a minion with a type you haven't played. If you play it this turn, also
			// pick one of the others.
			cards["TLC_464"] = Map((g, c) =>
			{
				var played = new HashSet<Race>(c.PlayHistory.Where(h => h.SourceCard.Type == CardType.MINION)
					.SelectMany(h => TypesOf(h.SourceCard)));
				return p => p.Type == CardType.MINION && TypesOf(p).Any() && !TypesOf(p).Any(played.Contains);
			});

			// [TTN_317] Lightning Reflexes - Discover a Nature spell. If you play it this turn, Discover another.
			cards["TTN_317"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] choices = P64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL &&
						p[GameTag.SPELL_SCHOOL] == HandAndPlayMechanics.Nature);
					if (choices.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
							new CustomTask((g2, c2, s2, t2, st2) =>
							{
								if (t2?.Zone is HandZone)
									HandAndPlayMechanics.Mark(g2, t2, HandAndPlayMechanics.PlayedKind.DiscoverNature, s2);
							}));
				})
			});

			// [DED_002] Moonlit Guidance - Discover a copy of a card in your deck. If you play it this turn, draw the original.
			cards["DED_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> originals = c.DeckZone.GroupBy(p => p.Card.Id)
						.Select(grp => grp.First()).OrderBy(_ => g.Random.Next()).Take(3).ToList();
					if (originals.Count == 0)
						return;
					g.OnRandomHappened(true);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
						originals.Select(p => p.Card).ToArray(),
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2?.Zone is HandZone)
								HandAndPlayMechanics.Mark(g2, t2, HandAndPlayMechanics.PlayedKind.DrawOriginal, s2,
									t2[GameTag.LINKED_ENTITY]);
						}));
					Choice choice = P64.LastChoice(c);
					for (int i = 0; i < choice.Choices.Count; i++)
						g.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = originals[i].Id;
				})
			});

			// [DED_510] Edwin, Defias Kingpin - Battlecry: Draw a card. If you play it this turn, gain +2/+2 and repeat this effect.
			cards["DED_510"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn?.Zone is HandZone)
						HandAndPlayMechanics.Mark(g, drawn, HandAndPlayMechanics.PlayedKind.Edwin, s);
				})
			});
			cards["DED_510e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [WW_327] Cactus Cutter - Battlecry: Draw a spell. If you cast it this turn, gain +1/+2 and Taunt.
			cards["WW_327"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL);
					if (drawn?.Zone is HandZone)
						HandAndPlayMechanics.Mark(g, drawn, HandAndPlayMechanics.PlayedKind.CactusCutter, s);
				})
			});
			cards["WW_327e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2), Effects.TauntEff) });

			// [WW_425] Stargazing - Draw a different Arcane spell. If you play it this turn, it casts twice.
			cards["WW_425"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => IsSpellOf(p, Arcane) && p.Card.Id != s.Card.Id);
					if (drawn != null)
						drawn[HandAndPlayMechanics.TwiceOnTurn] = g.Turn;
				})
			});

			// [GDB_129] Doommaiden - Battlecry: Draw a card from your opponent's deck. If you don't play it this turn, put it back.
			cards["GDB_129"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Opponent.DeckZone.Count == 0)
						return;
					IPlayable stolen = c.Opponent.DeckZone.TopCard;
					HandAndPlayMechanics.GiveToHand(c, stolen);
					if (stolen.Zone is HandZone)
						M74.Enchant(g, s, stolen, "GDB_129e");
				})
			});
			cards["GDB_129e"] = new CardDef(new Power
			{
				Enchant = new Enchant(HandAndPlayMechanics.Stolen, EffectOperator.SET, 1) { RemoveWhenPlayed = true },
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment e) || !(e.Target is IPlayable card))
							return;
						RemoveEnchantmentTask.Task.Process(g, c, e, null);
						if (!(card.Zone is HandZone) || card.Controller != c)
							return;
						card.Zone.Remove(card);
						card.Controller = c.Opponent;
						if (!Generic.ShuffleIntoDeck.Invoke(c.Opponent, s, card))
							c.Opponent.GraveyardZone.Add(card);
					})
				}
			});
		}
	}
}
