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
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// family F: Discover and pools. Rules from the snapshot text and replays
	///
	/// </summary>
	internal static class DeadlyAdventurerCardsGen
	{
		private const int Fel = 7;   // SPELL_SCHOOL value (SpellSchoolMetadata)

		/// <summary>Card tag of the Paladin Aura spells (enumID 3429 in CardDefs.xml).</summary>
		private const GameTag AuraSpell = (GameTag)3429;
		/// <summary>Wild God marker of the Emerald Dream legendaries (enumID 4065).</summary>
		private const GameTag WildGod = (GameTag)4065;
		/// <summary>Entity marker: an Aura made by Gelbin's Triumph lasts an additional turn (read in Generic.AddEnchantmentBlock).</summary>
		internal const GameTag ExtraTurn = (GameTag)101003;
		/// <summary>Entity tag of a Nagaling: asset id of the spell it was taught.</summary>
		private const GameTag Taught = GameTag.TAG_SCRIPT_DATA_NUM_1;
		/// <summary>Entity tag of a spell made by Timelooper Toki: id of that Toki.</summary>
		private const GameTag TokiSpell = (GameTag)101005;

		private static readonly string[] Adventurers =
			{ "WC_034t", "WC_034t2", "WC_034t3", "WC_034t4", "WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8" };

		private static readonly CardClass[] Classes =
		{
			CardClass.DEATHKNIGHT, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE, CardClass.PALADIN, CardClass.PRIEST,
			CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR, CardClass.DEMONHUNTER
		};

		private static bool IsSpell(Card p) => p.Type == CardType.SPELL;

		/// <summary>Discover from the native pool into the hand; <paramref name="onPicked"/> gets the picked hand card.</summary>
		private static void DiscoverToHand(Game g, Controller c, IEntity s, Func<Card, bool> filter,
			Action<Game, Controller, IEntity, IPlayable> onPicked, bool anyClass = false)
		{
			Card[] offers = M64.DiscoverChoices(g, c, filter, anyClass);
			if (offers.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
				onPicked == null ? null : new CustomTask((g2, c2, s2, t2, st2) =>
					onPicked(g2, c2, s2, t2 != null && t2.Zone is HandZone ? t2 : null)));
		}

		/// <summary>Ghost Writer: a Discover of a spell, and after the pick as many more as <paramref name="more"/>.</summary>
		private static void DiscoverSpells(Game g, Controller c, IEntity s, int more) =>
			DiscoverToHand(g, c, s, IsSpell, more <= 0 ? (Action<Game, Controller, IEntity, IPlayable>)null
				: (g2, c2, s2, p) => DiscoverSpells(g2, c2, s2, more - 1));

		private static void GiveToHand(Controller c, IEntity source, Card card, params (GameTag, int)[] tags)
		{
			if (card == null || c.HandZone.IsFull)
				return;
			var data = new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } };
			foreach ((GameTag tag, int value) in tags)
				data[tag] = value;
			Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, card, data));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [YOG_507] Void Scripture - Discover a spell. If you have enough Mana to play it, cast a copy of it at a random enemy.
			// Replays: the pick stays in the hand and a copy is cast (new entity); Mana is what is left after paying for this spell.
			cards["YOG_507"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverToHand(g, c, s, IsSpell, (g2, c2, s2, picked) =>
					{
						if (picked != null && c2.RemainingMana >= picked.Cost)
							M86.CastAtEnemies(g2, c2, s2, picked.Card);
					}))
			});

			// [CATA_621] Gelbin's Triumph - Get a random Paladin Aura. It lasts an additional turn.
			// The Aura is marked (ExtraTurn); Generic.AddEnchantmentBlock adds a turn to the counter the Aura starts.
			cards["CATA_621"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card aura = M63.RandomCard(g, p => IsSpell(p) && p[AuraSpell] > 0 && Cards.IsClassCard(p, CardClass.PALADIN));
					GiveToHand(c, s, aura, (ExtraTurn, 1));
				})
			});

			// [ETC_394] Taste of Chaos - Deal $2 damage to a minion. Finale: Discover a Fel spell.
			cards["ETC_394"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					MultiKeywordCardsGen.Finale(M63.Discover(p => IsSpell(p) && p[GameTag.SPELL_SCHOOL] == Fel)))
			});

			// [REV_313] Planted Evidence - Discover a spell. It costs (2) less this turn.
			cards["REV_313"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(IsSpell, afterPick: new AddEnchantmentTask("REV_313e", EntityType.TARGET))
			});
			cards["REV_313e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) { IsOneTurnEffect = true } });

			// [TIME_040] Fading Memory - Deathrattle: Get a random 5-Cost minion from the past (the same effect as the
			// Assemble half "get a random 5-cost minion from the past").
			cards["TIME_040"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = DarkGiftCardsGen.PastPool()
						.Where(p => p.Type == CardType.MINION && p.Cost == 5).ToArray();
					if (pool.Length == 0)
						return;
					g.OnRandomHappened(true);
					M63.AddToHand(c, s, pool[g.Random.Next(pool.Length)]);
				})
			});

			// [WC_028] Meeting Stone - At the end of your turn, add a 2/2 Adventurer with a random bonus effect to your hand.
			// Replays: the Adventurers are the eight WC_034t tokens (Party Up's).
			cards["WC_028"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						g.OnRandomHappened(true);
						M63.AddToHand(c, s, Cards.FromId(Adventurers[g.Random.Next(Adventurers.Length)]));
					})
				}
			});
			foreach (string id in Adventurers)
				cards[id] = new CardDef();

			// [WORK_004] Agency Espionage - Shuffle a card from each other class into your deck. They cost (1). Draw one.
			// Replays (3 blocks, a Rogue each): ten cards, one per other class, are shuffled in with WORK_004e, and the
			// drawn card is one of those ten (7th, 10th and 10th... of the shuffled, not the top of the deck).
			cards["WORK_004"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var shuffled = new List<IPlayable>();
					foreach (CardClass cls in Classes.Where(k => k != c.HeroClass))
					{
						Card[] pool = M63.FormatPool(g).Where(p => p.Class == cls && p.Type != CardType.HERO).ToArray();
						if (pool.Length == 0 || c.DeckZone.IsFull)
							continue;
						g.OnRandomHappened(true);
						IPlayable card = Entity.FromCard(c, pool[g.Random.Next(pool.Length)],
							new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
						if (!Generic.ShuffleIntoDeck.Invoke(c, null, card))
							continue;
						M74.Enchant(g, s, card, "WORK_004e");
						shuffled.Add(card);
					}
					IPlayable pick = M74.RandomOf(g, shuffled);
					if (pick != null)
						Generic.Draw(c, pick);
				})
			});
			cards["WORK_004e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			// [TSC_052] School Teacher - Battlecry: Add a 1/1 Nagaling to your hand. Discover a spell that costs (3) or less
			// to teach it. Replays: the Discover comes first, the picked spell stays out of the hand and the Nagaling
			// arrives afterwards; the Nagaling remembers the spell and casts it (Battlecry: Cast {0}).
			cards["TSC_052"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => IsSpell(p) && p.Cost <= 3);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
							GiveToHand(c2, s2, Cards.FromId("TSC_052t"), (Taught, t2?.Card.AssetId ?? 0))));
				})
			});
			cards["TSC_052t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card spell = s[Taught] > 0 ? Cards.FromAssetId(s[Taught]) : null;
					if (spell != null)
						M69.Recast(g, c, s, spell, false);
				})
			});

			// [SCH_230] Onyx Magescribe - Spellburst: Add 2 random spells from your class to your hand.
			cards["SCH_230"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = ComplexTask.Create(
						new CustomTask((g, c, s, t, st) =>
						{
							for (int i = 0; i < 2; i++)
								M63.AddToHand(c, s, M63.RandomCard(g, p => IsSpell(p) && Cards.IsClassCard(p, c.HeroClass)));
						}),
						new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
				}
			});

			// [VAC_430] Bloodsail Recruiter - Battlecry: Discover a Pirate.
			cards["VAC_430"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(p => p.Type == CardType.MINION && p.IsRace(Race.PIRATE))
			});

			// [ETC_088] Ghost Writer - Battlecry: Discover a spell. Finale: Discover another.
			cards["ETC_088"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverSpells(g, c, s, s is Playable play && play.WasFinale ? 1 : 0))
			});

			// [EDR_888] Malorne the Waywatcher - Battlecry: Discover a Legendary Wild God. If you've Imbued your Hero
			// Power 4 times, set its Cost to (1). Replays: the Wild Gods offered are of every class; GBL_001e goes on the
			// hero power.
			cards["EDR_888"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					DiscoverToHand(g, c, s, p => p[WildGod] > 0 && p.Rarity == Rarity.LEGENDARY, null, true);
					if (c[GameTag.IMBUE_COUNT] >= 4 && c.Hero.HeroPower != null)
						M74.Enchant(g, s, c.Hero.HeroPower, "GBL_001e");
				})
			});
			cards["GBL_001e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			// [TIME_861] Timelooper Toki - Battlecry: Get 3 random spells from the past. When you play ALL 3, get another
			// Timelooper Toki. Replays: the counter TIME_861e1 sits on the player and fires on each play of one of the
			// three; the spells are of every class. The "Looping Time Target" enchantments are an entity marker here.
			cards["TIME_861"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_861e1"), (IPlayable)s, c, 3);
					Card[] pool = DarkGiftCardsGen.PastPool().Where(p => IsSpell(p) && Cards.CanGenerate(p)).ToArray();
					for (int i = 0; i < 3 && pool.Length > 0; i++)
					{
						g.OnRandomHappened(true);
						GiveToHand(c, s, pool[g.Random.Next(pool.Length)], (TokiSpell, s.Id));
					}
				})
			});
			cards["TIME_861e1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var e = (Enchantment)s;
						if (!(t is IPlayable played) || played[TokiSpell] != e.Creator.Id)
							return;
						if (--e[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						M63.AddToHand(c, e.Creator, Cards.FromId("TIME_861"));
						e.Remove();
					})
				}
			});
		}
	}
}
