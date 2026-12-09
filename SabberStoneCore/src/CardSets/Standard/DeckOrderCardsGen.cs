// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M = SabberStoneCore.CardSets.Standard.DeckMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Cards that look at, take from or reorder the deck
	/// (see <see cref="DeckMechanics"/> and the server replays).
	/// </summary>
	internal static class DeckOrderCardsGen
	{
		private const int FireSpellSchool = 2;

		/// <summary>Engine-only tags: Overplanner's pick order and source; Fizzle once per game; the owner of a packed card.</summary>
		private const GameTag OverplannerStep = (GameTag)90124;
		private const GameTag OverplannerSource = (GameTag)90125;
		private const GameTag FizzleUsed = (GameTag)90126;
		private const GameTag PackedIn = (GameTag)90127;

		internal static void AddAll(Dictionary<string, CardDef> cards)
		{
			// [WW_092] Fracking - Look at the bottom 3 cards of your deck. Draw one and destroy the others.
			// Replays: no de-duplication (two Healthstones in one choice); the pick is a real draw, the rest go to the graveyard.
			cards["WW_092"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.ShowDeckCards(g, c, s, c.DeckZone.Take(3).ToList(), (g2, c2, s2, picked, copy, others) =>
					{
						if (picked != null)
							Generic.Draw(c2, picked);
						foreach (IPlayable other in others)
							M.Destroy(c2, other);
					}))
			});

			// [SCH_259] Sphere of Sapience - At the start of your turn, look at your top card. You can put it on the bottom
			// and lose 1 Durability. Replays: options = a copy of the top card and SCH_259t, before the turn's draw.
			cards["SCH_259"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.DeckZone.IsEmpty)
							return;
						M.ShowDeckCards(g, c, s, new List<IPlayable> { c.DeckZone.TopCard },
							(g2, c2, s2, picked, copy, others) =>
							{
								if (copy.Card.Id != "SCH_259t")
									return;
								foreach (IPlayable top in others)
									M.PutOnBottom(c2, top);
								new DamageWeaponTask(false).Process(g2, c2, s2, null);
							}, Cards.FromId("SCH_259t"));
					})
				}
			});
			cards["SCH_259t"] = new CardDef(new Power());

			// [TIME_701] Waveshaping - Discover a card from your deck. The others get put on the bottom.
			cards["TIME_701"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.ShowDeckCards(g, c, s, M.DiscoverOptions(g, c), (g2, c2, s2, picked, copy, others) =>
					{
						if (picked != null)
							Generic.Draw(c2, picked);
						foreach (IPlayable other in others)
							M.PutOnBottom(c2, other);
					}))
			});

			// [SCH_428] Lorekeeper Polkelt - Battlecry: Reorder your deck from the highest Cost card to the lowest Cost card.
			// Equal costs keep their order (not visible in replays).
			cards["SCH_428"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.Reorder(c, c.DeckZone.OrderBy(p => p.Cost).ToList()))
			});

			// [TIME_061] Timeless Causality - Battlecry: Reverse the order of your deck.
			cards["TIME_061"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M.Reorder(c, c.DeckZone.Reverse().ToList()))
			});

			// [VAC_444] Overplanner - Battlecry: Choose three cards from your deck to put on top in that order.
			// Replays: three Discovers from the deck in a row; each pick waits in SETASIDE, then all go back on top,
			// the first pick on top.
			cards["VAC_444"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Overplan(g, c, s))
			});

			// [GDB_302] Blazing Accretion - Battlecry: Destroy the top 3 cards of your deck. Any Fire spells or Elementals
			// are drawn instead.
			cards["GDB_302"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3 && !c.DeckZone.IsEmpty; i++)
					{
						IPlayable top = c.DeckZone.TopCard;
						bool fire = top is Spell && top.Card[GameTag.SPELL_SCHOOL] == FireSpellSchool;
						if (fire || top is Minion && top.Card.IsRace(Race.ELEMENTAL))
							Generic.Draw(c, top);
						else
							M.Destroy(c, top);
					}
				})
			});

			// [ETC_113] Photographer Fizzle - Battlecry: Take a Snapshot of your current hand and shuffle it into your deck.
			// (Once per game). Replays: copies of the hand wait in SETASIDE (the server keeps their enchantments, the engine
			// does not), ETC_113t goes in the deck.
			cards["ETC_113"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[FizzleUsed] > 0)
						return;
					c[FizzleUsed] = 1;
					IPlayable snapshot = Entity.FromCard(c, Cards.FromId("ETC_113t"),
						new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
					// Plain copies: Generic.Copy keeps enchantments only on the way to the hand or the board, and the
					// board path (summon: false) also clones the hand card's ongoing aura (Regression:, clone hash).
					foreach (IPlayable card in c.HandZone.ToList())
						Generic.Copy(c, s, card, Zone.SETASIDE)[PackedIn] = snapshot.Id;
					Generic.ShuffleIntoDeck.Invoke(c, s, snapshot);
				})
			});
			// [ETC_113t] Fizzle's Snapshot - Add the snapshotted cards to your hand. (Once per game). Not cast in the replays.
			cards["ETC_113t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in Packed(c, s))
					{
						if (c.HandZone.IsFull)
							break;
						c.SetasideZone.Remove(card);
						card[PackedIn] = 0;
						Generic.AddHandPhase.Invoke(c, card);
					}
				})
			});
			cards["ETC_113e"] = new CardDef(new Power());

			// [VAC_935] Carry-On Grub - Battlecry: Get a 1-Cost Suitcase. Pack the top 2 cards of your deck into it.
			// Replays: the two cards leave the deck for SETASIDE; casting the suitcase gives copies of them.
			cards["VAC_935"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int count = System.Math.Min(2, c.DeckZone.Count);
					IPlayable suitcase = Entity.FromCard(c, Cards.FromId(count == 2 ? "VAC_935t" : "VAC_935t2"),
						new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
					for (int i = 0; i < count; i++)
					{
						IPlayable top = c.DeckZone.Remove(c.DeckZone.TopCard);
						top[PackedIn] = suitcase.Id;
						c.SetasideZone.Add(top);
					}
					if (!c.HandZone.IsFull)
						Generic.AddHandPhase.Invoke(c, suitcase);
				})
			});
			var unpack = new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in Packed(c, s))
						Generic.Copy(c, s, card, Zone.HAND);
				})
			};
			cards["VAC_935t"] = new CardDef(unpack);
			cards["VAC_935t2"] = new CardDef(unpack);
			cards["VAC_935e"] = new CardDef(new Power());

			// [GDB_145] Kil'jaeden - Battlecry: Replace your deck with an endless portal of Demons. Each turn, they gain an
			// additional +2/+2. (see DeckMechanics.OpenPortal)
			cards["GDB_145"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M.OpenPortal(g, c))
			});
			cards["GDB_145e"] = new CardDef(new Power());
			cards["GDB_145e2"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag });
		}

		/// <summary>The cards packed in <paramref name="container"/>, in packing order.</summary>
		private static List<IPlayable> Packed(Controller c, IEntity container) =>
			c.SetasideZone.Where(p => p[PackedIn] == container.Id).ToList();

		private static void Overplan(Game g, Controller c, IEntity source)
		{
			List<IPlayable> options = DeckMechanics.DiscoverOptions(g, c);
			if (options.Count == 0)
			{
				Finish(c, source);
				return;
			}
			M.ShowDeckCards(g, c, source, options, (g2, c2, s2, picked, copy, others) =>
			{
				int step = Planned(c2, s2).Count + 1;
				if (picked != null)
				{
					c2.SetasideZone.Add(c2.DeckZone.Remove(picked));
					picked[OverplannerStep] = step;
					picked[OverplannerSource] = s2.Id;
				}
				if (step < 3 && !c2.DeckZone.IsEmpty)
					Overplan(g2, c2, s2);
				else
					Finish(c2, s2);
			});
		}

		private static List<IPlayable> Planned(Controller c, IEntity source) =>
			c.SetasideZone.Where(p => p[OverplannerSource] == source.Id && p[OverplannerStep] > 0).ToList();

		/// <summary>The picks go back on top: the last pick first, so the first pick ends on top.</summary>
		private static void Finish(Controller c, IEntity source)
		{
			foreach (IPlayable card in Planned(c, source).OrderByDescending(p => p[OverplannerStep]))
			{
				card[OverplannerStep] = 0;
				card[OverplannerSource] = 0;
				M.PutOnTop(c, card);
			}
		}
	}
}
