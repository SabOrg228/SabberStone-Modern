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
	/// Hard queue, family A: Discover and pools. Rules from the card text and replays (Power.log of played games).
	/// </summary>
	internal static class FacelessLackeyCardsGen
	{
		/// <summary>Engine tag on a Stitched Toys enchantment: asset id of the third stitched minion.</summary>
		private const GameTag ThirdStitch = (GameTag)103001;

		private static readonly string[] Lackeys = { "DAL_613", "DAL_614", "DAL_615", "DAL_739", "DAL_741", "ULD_616", "DRG_052" };
		internal static readonly string[] BasicConcoctions = { "RLK_570t1", "RLK_570t2", "RLK_570t3", "RLK_570t4", "RLK_570t5" };

		private static bool IsSpell(Card p) => p.Type == CardType.SPELL;
		private static bool IsMinion(Card p) => p.Type == CardType.MINION;

		/// <summary>Number of classes in MULTIPLE_CLASSES.</summary>
		private static int ClassCount(Card p)
		{
			int bits = p[GameTag.MULTIPLE_CLASSES], n = 0;
			for (; bits != 0; bits &= bits - 1) n++;
			return n;
		}

		/// <summary>The owner's previous turn is two game turns back.</summary>
		private static bool CastSpellLastTurn(Controller c) =>
			c.PlayHistory.Any(e => e.Turn == c.Game.Turn - 2 && e.SourceCard.Type == CardType.SPELL);

		/// <summary>A friendly Undead died after the end of the owner's last turn (tags kept by the death processing).</summary>
		private static bool UndeadDiedAfterLastTurn(Controller c) =>
			c[CombatCardsGen.LastUndeadDeathTurn] > c[CombatCardsGen.LastCompletedUndeadOwnerTurn];

		/// <summary>Discover into the hand; <paramref name="onPicked"/> gets the picked hand card (null when it burned).</summary>
		private static void DiscoverToHand(Game g, Controller c, IEntity s, Func<Card, bool> filter,
			Action<Game, Controller, IEntity, IPlayable> onPicked, bool anyClass = false, IEnumerable<Card> pool = null)
		{
			Card[] offers = M64.DiscoverChoices(g, c, filter, anyClass, pool);
			if (offers.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
				onPicked == null ? null : new CustomTask((g2, c2, s2, t2, st2) =>
					onPicked(g2, c2, s2, t2 != null && t2.Zone is Model.Zones.HandZone ? t2 : null)));
		}

		/// <summary>
		/// A choice whose options stay out of the hand (ChoiceAction.STACK); the pick counts as a Discover.
		/// <paramref name="onPicked"/> gets the picked option and the other options.
		/// </summary>
		private static void DiscoverAside(Game g, Controller c, IEntity s, Card[] offers,
			Action<Game, Controller, IEntity, IPlayable, IPlayable[]> onPicked)
		{
			if (offers.Length == 0)
				return;
			Choice created = null;
			Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					c2[(GameTag)90023] = g2.Turn;   // ChoicePick skips the "discovered this turn" mark for STACK
					QuestCardsGen.OnDiscover(g2, c2);
					if (!(t2 is IPlayable picked))
						return;
					IPlayable[] others = created.Choices.Where(id => id != picked.Id)
						.Select(id => g2.IdEntityDic[id]).ToArray();
					onPicked(g2, c2, s2, picked, others);
				}));
			created = M64.LastChoice(c);
		}

		/// <summary>Dr. Stitchensew: Discover a minion of each cost in turn, then stitch the three to the doctor.</summary>
		private static void Stitch(Game g, Controller c, IEntity s, int[] costs, int step, int[] picked)
		{
			if (step == costs.Length)
			{
				if (picked[0] > 0 && s is Minion doctor && doctor.Zone?.Type == Zone.PLAY)
					AttachStitch(g, doctor, doctor, picked[0], picked[1], picked[2]);
				return;
			}
			int cost = costs[step];
			Card[] offers = M64.DiscoverChoices(g, c, p => IsMinion(p) && p.Cost == cost);
			if (offers.Length == 0)
			{
				Stitch(g, c, s, costs, step + 1, picked);
				return;
			}
			DiscoverAside(g, c, s, offers, (g2, c2, s2, pick, others) =>
			{
				picked[step] = pick.Card.AssetId;
				Stitch(g2, c2, s2, costs, step + 1, picked);
			});
		}

		private static void AttachStitch(Game g, IEntity source, Minion carrier, int next, int then, int last)
		{
			Generic.AddEnchantmentBlock(g, Cards.FromId("TOY_830e"), (IPlayable)source, carrier, next, then);
			Enchantment e = carrier.AppliedEnchantments?.LastOrDefault(x => x.Card.Id == "TOY_830e");
			if (e != null)
				e[ThirdStitch] = last;
		}

		/// <summary>Faceless Enigma: a Secret cast for <paramref name="owner"/>; a duplicate or a full zone loses it.</summary>
		private static void CastSecretFor(Game g, Controller owner, Card card)
		{
			var spell = (Spell)Entity.FromCard(owner, card);
			if (owner.SecretZone.IsFull || owner.SecretZone.Any(p => p.Card.Id == card.Id))
			{
				owner.GraveyardZone.Add(spell);
				return;
			}
			Generic.CastSpell.Invoke(owner, g, spell, null, 0);
			g.DeathProcessingAndAuraUpdate();
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TOY_830] Dr. Stitchensew - Battlecry: Discover a 5, 3, and 1-Cost minion to stitch to this. Deathrattle:
			// Summon the 5-Cost minion. Replays: three Discovers in that order, the picks stay aside; TOY_830e on the doctor
			// remembers the 5-Cost minion; its Deathrattle summons it and stitches the 3-Cost one to it (TOY_830e again),
			// which in turn carries the 1-Cost one.
			cards["TOY_830"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Stitch(g, c, s, new[] { 5, 3, 1 }, 0, new int[3]))
			});
			cards["TOY_830e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Enchantment e) || e.ScriptTag1 <= 0)
						return;
					Minion summoned = M85.Summon(g, c, s, Cards.FromAssetId(e.ScriptTag1));
					if (summoned != null && e.ScriptTag2 > 0)
						AttachStitch(g, s, summoned, e.ScriptTag2, e[ThirdStitch], 0);
				})
			});

			// [TTN_076] Mechagnome Guide - Battlecry: Discover a spell. Forge: It costs (3) less.
			cards["TTN_076"] = new CardDef(new Power { PowerTask = M63.Discover(IsSpell) });
			// [TTN_076t] Mechagnome Guide (Forged) - the pick gets TTN_076e (replay: cost 4 -> 1).
			cards["TTN_076t"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(IsSpell, afterPick: new AddEnchantmentTask("TTN_076e", EntityType.TARGET))
			});
			cards["TTN_076e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) });

			// [RLK_834] Nerubian Vizier - Battlecry: Discover a spell. If a friendly Undead died after your last turn, it
			// costs (2) less. Replay: RLK_834e on the pick, cost 3 -> 1.
			cards["RLK_834"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(IsSpell, afterPick: new CustomTask((g, c, s, t, st) =>
				{
					if (t != null && UndeadDiedAfterLastTurn(c))
						M74.Enchant(g, s, t, "RLK_834e");
				}))
			});
			cards["RLK_834e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [RLK_917] Flight of the Bronze - Discover a Dragon. Manathirst (7): Summon a 5/5 Drake with Taunt.
			cards["RLK_917"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					M63.Discover(p => IsMinion(p) && p.IsRace(Race.DRAGON)),
					new ConditionTask(EntityType.SOURCE, SelfCondition.Manathirst(7)),
					new FlagTask(true, new SummonTask("RLK_917t")))
			});
			cards["RLK_917t"] = new CardDef();

			// [TOY_514] Thistle Tea Set - Discover a spell from another class. Get a copy of it.
			// Replay: the pick goes to the hand, then a new copy of it.
			cards["TOY_514"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverToHand(g, c, s,
						p => IsSpell(p) && p.Class != CardClass.NEUTRAL && !Cards.IsClassCard(p, c.HeroClass),
						(g2, c2, s2, picked) =>
						{
							if (picked != null)
								M64.AddCopy(c2, s2, picked.Card);
						}, true))
			});

			// [BAR_081] Southsea Scoundrel - Battlecry: Discover a card in your opponent's deck. They draw theirs as well.
			// Replay: three hidden options (copies), the pick goes to the hand, then the opponent draws the original.
			cards["BAR_081"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<List<IPlayable>> groups = c.Opponent.DeckZone.GroupBy(p => p.Card.Id)
						.Select(grp => grp.ToList()).ToList();
					var originals = new List<IPlayable>();
					while (originals.Count < 3 && groups.Count > 0)
					{
						int i = g.Random.Next(groups.Count);
						originals.Add(groups[i][g.Random.Next(groups[i].Count)]);
						groups.RemoveAt(i);
					}
					if (originals.Count == 0)
						return;
					g.OnRandomHappened(true);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
						originals.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 == null)
								return;
							int linked = t2[GameTag.LINKED_ENTITY];
							t2[GameTag.LINKED_ENTITY] = 0;
							if (g2.IdEntityDic.TryGetValue(linked, out IPlayable original) && original.Zone == c2.Opponent.DeckZone)
								Generic.Draw(c2.Opponent, original);
						}));
					Choice choice = M64.LastChoice(c);
					for (int i = 0; i < choice.Choices.Count; i++)
						g.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = originals[i].Id;
				})
			});

			// [BAR_541] Runed Orb - Deal $2 damage. Discover a spell.
			cards["BAR_541"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET, true), M63.Discover(IsSpell))
			});

			// [ETC_083] Demonic Dynamics - Discover 2 Demons. Finale: Give them +1/+2.
			cards["ETC_083"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool finale = s is Playable play && play.WasFinale;
					Func<Card, bool> demon = p => IsMinion(p) && p.IsRace(Race.DEMON);
					DiscoverToHand(g, c, s, demon, (g2, c2, s2, first) =>
					{
						if (finale && first != null)
							M74.Enchant(g2, s2, first, "ETC_083e");
						DiscoverToHand(g2, c2, s2, demon, (g3, c3, s3, second) =>
						{
							if (finale && second != null)
								M74.Enchant(g3, s3, second, "ETC_083e");
						});
					});
				})
			});
			cards["ETC_083e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });

			// [TTN_484] False Disciple - Battlecry: Discover a Legendary Priest minion from the past.
			cards["TTN_484"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverToHand(g, c, s,
						p => IsMinion(p) && p.Rarity == Rarity.LEGENDARY && Cards.IsClassCard(p, CardClass.PRIEST),
						null, true, DarkGiftCardsGen.PastPool()))
			});

			// [WW_358] Farm Hand - Battlecry: Discover an Undead. Quickdraw: It costs (2) less.
			cards["WW_358"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool quickdraw = SelfCondition.IsQuickdrawActive.Eval((IPlayable)s);
					DiscoverToHand(g, c, s, p => IsMinion(p) && p.IsRace(Race.UNDEAD), (g2, c2, s2, picked) =>
					{
						if (quickdraw && picked != null)
							M74.Enchant(g2, s2, picked, "WW_358e");
					});
				})
			});
			cards["WW_358e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// [BAR_037] Warsong Wrangler - Battlecry: Discover a Beast from your deck. Give all copies of it +2/+1
			// (wherever they are). The pick is drawn; every card of the same id in hand, deck and play gets BAR_037e.
			cards["BAR_037"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.BEAST),
						(g2, c2, s2, drawn) =>
						{
							string id = drawn.Card.Id;
							foreach (IPlayable copy in c2.HandZone.Concat(c2.DeckZone).Concat(c2.BoardZone)
								.Where(p => p.Card.Id == id).ToList())
								M74.Enchant(g2, s2, copy, "BAR_037e");
						}))
			});
			cards["BAR_037e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [BT_115] Marshspawn - Battlecry: If you cast a spell last turn, Discover a spell.
			cards["BT_115"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (CastSpellLastTurn(c))
						M63.Discover(IsSpell).Process(g, c, s, t, st);
				})
			});

			// [MIS_700] Whack-A-Gnoll - Discover a Paladin weapon from the past. Give it +1/+1.
			cards["MIS_700"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverToHand(g, c, s, p => p.Type == CardType.WEAPON && Cards.IsClassCard(p, CardClass.PALADIN),
						(g2, c2, s2, picked) =>
						{
							if (picked != null)
								M74.Enchant(g2, s2, picked, "MIS_700e");
						}, true, DarkGiftCardsGen.PastPool()))
			});
			cards["MIS_700e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});

			// [RLK_569] Potion Belt - Discover 2 Concoctions. Options are the five basic Concoctions; the second one mixes
			// with the first when it enters the hand (the Concoction rule).
			cards["RLK_569"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					void Once(Game g1, Controller c1, IEntity s1, ISimpleTask after)
					{
						Card[] offers = DiscoverTask.GetChoices(new[] { BasicConcoctions.Select(Cards.FromId).ToArray() }, 3, g1.Random);
						g1.OnRandomHappened(true);
						Generic.CreateChoiceCards.Invoke(c1, s1, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, after);
					}
					Once(g, c, s, new CustomTask((g2, c2, s2, t2, st2) => Once(g2, c2, s2, null)));
				})
			});

			// [YOP_018] Keywarden Ivory - Battlecry: Discover a Dual Class spell from any class. Spellburst: Get another
			// copy. Replay: YOP_018e on Ivory, TAG_SCRIPT_DATA_NUM_1 = dbf id of the pick.
			cards["YOP_018"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverToHand(g, c, s, p => IsSpell(p) && ClassCount(p) == 2, (g2, c2, s2, picked) =>
					{
						if (picked != null && s2 is Minion ivory && ivory.Zone?.Type == Zone.PLAY)
							M74.Enchant(g2, s2, ivory, "YOP_018e", picked.Card.AssetId);
					}, true))
			});
			cards["YOP_018e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment e && e.ScriptTag1 > 0)
							M64.AddCopy(c, e.Target, Cards.FromAssetId(e.ScriptTag1));
					})
				}
			});

			// [YOD_023] Boom Squad - Discover a Lackey, Mech, or Dragon. One option of each kind, in that order.
			cards["YOD_023"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card Pick(Func<Card, bool> filter)
					{
						Card[] pool = M64.FormatPool(g).Where(p => Cards.CanGenerate(p) && IsMinion(p) && filter(p)
							&& Cards.IsClassOrNeutral(p, c.HeroClass)).ToArray();
						return pool.Length == 0 ? null : pool[g.Random.Next(pool.Length)];
					}
					Card lackey = Cards.FromId(Lackeys[g.Random.Next(Lackeys.Length)]);
					Card mech = Pick(p => p.IsRace(Race.MECHANICAL));
					Card dragon = Pick(p => p.IsRace(Race.DRAGON));
					Card[] offers = new[] { lackey, mech, dragon }.Where(p => p != null).ToArray();
					g.OnRandomHappened(true);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [TIME_860] Faceless Enigma - Battlecry: Look at 2 random Secrets. Pick one to cast for yourself. The other
			// casts for your opponent. Replay (Paladin): a Hunter and a Mage Secret, the pick is cast as a new entity in
			// the owner's SECRET zone, the other in the opponent's.
			cards["TIME_860"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = M64.FormatPool(g).Where(p => p.IsSecret && Cards.CanGenerate(p)).ToArray();
					Card[] offers = DiscoverTask.GetChoices(new[] { pool }, 2, g.Random);
					if (offers.Length == 0)
						return;
					g.OnRandomHappened(true);
					DiscoverAside(g, c, s, offers, (g2, c2, s2, picked, others) =>
					{
						CastSecretFor(g2, c2, picked.Card);
						foreach (IPlayable other in others)
							CastSecretFor(g2, c2.Opponent, other.Card);
					});
				})
			});
		}
	}
}
