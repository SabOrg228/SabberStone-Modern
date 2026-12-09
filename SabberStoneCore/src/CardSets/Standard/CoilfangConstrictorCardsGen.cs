// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M70 = SabberStoneCore.CardSets.Standard.CounterAndCopyMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Opponent's hand and deck, stored references, cost and form changes.</summary>
	internal static class CoilfangConstrictorCardsGen
	{
		/// <summary>Card (asset id) the Felsoul Jailer made the opponent discard.</summary>
		private const GameTag DiscardedAsset = (GameTag)90950;
		/// <summary>Entity id of the minion Najak Hexxen took, and of the hand card Acolyte of Infinity froze.</summary>
		private const GameTag StoredEntity = (GameTag)90951;
		/// <summary>1 while Murozond waits for the start of its owner's next turn.</summary>
		private const GameTag MurozondPending = (GameTag)90953;
		/// <summary>1 while the card's Cost is INFINITY (Acolyte of Infinity); read by <see cref="CoreMechanics.Cost"/>.</summary>
		internal const GameTag InfiniteCost = (GameTag)90954;
		internal const int Infinity = 1000000000;

		private static readonly Dictionary<PlayReq, int> EnemyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static bool IsMinion(IPlayable p) => p.Card.Type == CardType.MINION;

		/// <summary>Discover a Secret you do not have in play and cast it; repeated <paramref name="times"/> times in sequence.</summary>
		private static ISimpleTask DiscoverAndCastSecrets(int times) => new CustomTask((g, c, s, t, st) => OfferSecret(g, c, s, times));

		private static void OfferSecret(Game g, Controller c, IEntity source, int remaining)
		{
			if (remaining <= 0)
				return;
			Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL && p.IsSecret &&
				!c.SecretZone.Any(sz => sz.Card.Id == p.Id));
			if (offers.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, offers,
				new CustomTask((g2, c2, s2, t2, st2) => OfferSecret(g2, c2, source, remaining - 1)));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TID_744] Coilfang Constrictor - Battlecry: Look at 3 cards in your opponent's hand and choose one. It can't be played next turn.
			cards["TID_744"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M85.ChooseEnemyHandCard(g, c, s, 3, new CustomTask((g2, c2, s2, t2, st2) =>
					{
						if (t2 != null && t2.Zone is HandZone)
						{
							t2[M64.DistractedUntilTurn] = g2.Turn + 1;
							M74.Enchant(g2, s2, t2, "TID_744e");
						}
					})))
			});
			cards["TID_744e"] = new CardDef(new Power());

			// [EDR_234] Emerald Bounty - Draw 2 cards. You can't play them for 2 turns.
			// Reading: not this turn and not on your next turn (two of your turns).
			cards["EDR_234"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (drawn != null && drawn.Zone is HandZone)
						{
							drawn[M64.DistractedUntilTurn] = g.Turn + 2;
							M74.Enchant(g, s, drawn, "EDR_234e2");
						}
					}
				})
			});
			cards["EDR_234e2"] = new CardDef(new Power());

			// [TLC_810] High Cultist Herenn - Battlecry: Summon two Deathrattle minions from your deck. They fight!
			cards["TLC_810"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var summoned = new List<Minion>();
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p => IsMinion(p) && p.Card.Deathrattle).ToList());
						if (pick == null)
							break;
						Minion m = (Minion)c.DeckZone.Remove(pick);
						Generic.SummonBlock(g, m, -1, s);
						if (m.Zone?.Type == Zone.PLAY)
							summoned.Add(m);
					}
					if (summoned.Count == 2 && summoned.All(m => m.Health > 0 && !m.ToBeDestroyed))
					{
						EventMetaData outer = g.CurrentEventData;
						Generic.AttackBlock.Invoke(c, summoned[0], summoned[1], true, false);
						c.NumOptionsPlayedThisTurn--;
						g.CurrentEventData = outer;
					}
				})
			});

			// [CS3_003] Felsoul Jailer - Battlecry: Your opponent discards a minion. Deathrattle: Return it.
			cards["CS3_003"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable minion = M74.RandomOf(g, c.Opponent.HandZone.Where(IsMinion).ToList());
					if (minion == null)
						return;
					s[DiscardedAsset] = minion.Card.AssetId;
					Generic.DiscardBlock.Invoke(c.Opponent, minion);
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = s[DiscardedAsset] > 0 ? Cards.FromAssetId(s[DiscardedAsset]) : null;
					M85.AddToHand(c.Opponent, s, card);
				})
			});

			// [EDR_226] Exotic Houndmaster - Battlecry: Draw a Beast. Imbue your Hero Power.
			cards["EDR_226"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.DrawWhere(g, c, p => M74.IsMinionOf(p, Race.BEAST));
					M64.Imbue(g, c);
				})
			});

			// [TTN_481] Ra-den - Taunt. Deathrattle: Summon each other minion you've played this game that did not start in your deck.
			cards["TTN_481"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (PlayHistoryEntry e in c.PlayHistory.ToList())
					{
						if (c.BoardZone.IsFull)
							break;
						if (e.SourceCard.Type != CardType.MINION || e.SourceCard.Id == "TTN_481" ||
							c.StartingDeckIds.Contains(e.SourceId))
							continue;
						M85.Summon(g, c, s, e.SourceCard);
					}
				})
			});

			// [AV_331] Najak Hexxen - Battlecry: Take control of an enemy minion. Deathrattle: Give the minion back.
			cards["AV_331"] = new CardDef(EnemyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion stolen) || stolen.Zone?.Type != Zone.PLAY)
						return;
					new ControlTask(EntityType.TARGET).Process(g, c, s, stolen);
					if (stolen.Controller == c)
						s[StoredEntity] = stolen.Id;
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s[StoredEntity] <= 0 || !g.IdEntityDic.TryGetValue(s[StoredEntity], out IPlayable p))
						return;
					if (p is Minion stolen && stolen.Zone?.Type == Zone.PLAY && stolen.Controller == c)
						new ControlTask(EntityType.TARGET, true).Process(g, c, s, stolen);
				})
			});

			// [TIME_028] Fatebreaker - Lifesteal. Battlecry: Cast a Shred of Time from your deck to gain +3/+3.
			cards["TIME_028"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable shred = c.DeckZone.FirstOrDefault(p => p.Card.Id == "TIME_025t");
					if (shred == null || !(s is Minion self))
						return;
					c.SetasideZone.Add(c.DeckZone.Remove(shred));
					shred.Power?.PowerTask?.Process(g, c, shred, null);
					M74.Enchant(g, s, self, "TIME_028e");
				})
			});
			cards["TIME_028e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// [TIME_024] Murozond, Unbounded - Battlecry: At the start of your next turn, set this minion's Attack to INFINITY!
			// Replay END_012: ATK = 2147483647; the engine uses 10^9 so that sums with other bonuses cannot overflow.
			cards["TIME_024"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => s[MurozondPending] = 1),
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s[MurozondPending] != 1 || !(s is Minion murozond) || murozond.Zone?.Type != Zone.PLAY)
							return;
						s[MurozondPending] = 0;
						M74.Enchant(g, s, murozond, "TIME_024e");
					})
				}
			});
			cards["TIME_024e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(Infinity)) });
			cards["TIME_024e2"] = new CardDef(new Power());

			// [END_018] Acolyte of Infinity - Battlecry: Set the Cost of a random card in your hand to INFINITY! Deathrattle: Change it back.
			cards["END_018"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.HandZone.Where(p => p != s).ToList());
					if (pick == null)
						return;
					s[StoredEntity] = pick.Id;
					pick[InfiniteCost] = 1;
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s[StoredEntity] > 0 && g.IdEntityDic.TryGetValue(s[StoredEntity], out IPlayable p))
						p[InfiniteCost] = 0;
				})
			});

			// [EDR_493] Alara'shi - Battlecry: Transform minions in your hand into random Demons. (They keep their original stats and Cost.)
			cards["EDR_493"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable original in c.HandZone.Where(IsMinion).ToList())
					{
						Card demon = M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DEMON));
						if (demon == null)
							continue;
						int cost = original.Cost, atk = ((Minion)original).AttackDamage, hp = ((Minion)original).BaseHealth;
						c.HandZone.Remove(original);
						IPlayable replaced = Entity.FromCard(c, demon);
						c.HandZone.Add(replaced);
						replaced.Cost = cost;
						((Minion)replaced).AttackDamage = atk;
						((Minion)replaced).BaseHealth = hp;
					}
				})
			});
			cards["EDR_493e"] = new CardDef(new Power());
			cards["EDR_493e2"] = new CardDef(new Power());

			// [DMF_108] Deck of Lunacy - Transform spells in your deck into ones that cost (3) more. (They keep their original Cost.)
			cards["DMF_108"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> order = c.DeckZone.ToList();
					for (int i = 0; i < order.Count; i++)
					{
						IPlayable old = order[i];
						if (old.Card.Type != CardType.SPELL)
							continue;
						Card pick = M63.RandomCard(g, p => p.Type == CardType.SPELL && p.Cost == old.Card.Cost + 3);
						if (pick == null)
							continue;
						int cost = old.Cost;
						c.DeckZone.Remove(old);
						IPlayable replaced = Entity.FromCard(c, pick, null, c.DeckZone, -1, 0, s);
						replaced.Cost = cost;
						order[i] = replaced;
					}
					M68.Reorder(c, order);
				})
			});
			cards["DMF_108e"] = new CardDef(new Power());

			// [EDR_527] Ashamane - Battlecry: Fill your hand with copies of cards from your opponent's deck. They cost (3) less.
			cards["EDR_527"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> pool = c.Opponent.DeckZone.ToList();
					while (!c.HandZone.IsFull && pool.Count > 0)
					{
						IPlayable pick = pool[g.Random.Next(pool.Count)];
						pool.Remove(pick);
						IPlayable copy = M64.AddCopy(c, s, pick.Card);
						if (copy != null)
							M85.ReduceCost(g, s, copy, 3);
					}
				})
			});

			// [TIME_617] Chronochiller - You no longer draw a card at the start of your turn.
			// (Game.MainDraw asks CataclysmMechanics.ReplaceTurnDraw.)
			cards["TIME_617"] = new CardDef();

			// [TIME_057] Wizened Truthseeker - Battlecry: Set the Cost of every card in both players' hands back to their original Costs.
			cards["TIME_057"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller owner in new[] { c, c.Opponent })
						foreach (IPlayable p in owner.HandZone.ToList())
							((Playable)p).ResetCost();
				})
			});

			// [WORK_063] Portalmancer Skyla - Battlecry: Swap the Costs of the lowest and highest Cost spells in your hand.
			cards["WORK_063"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> spells = c.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToList();
					if (spells.Count < 2)
						return;
					IPlayable low = spells.OrderBy(p => p.Cost).First();
					IPlayable high = spells.OrderByDescending(p => p.Cost).First();
					if (ReferenceEquals(low, high))
						return;
					int lowCost = low.Cost, highCost = high.Cost;
					low.Cost = highCost;
					high.Cost = lowCost;
				})
			});

			// [TLC_110] City Chief Esho - Battlecry: If every minion in your deck shares a minion type, give your other minions
			// +2/+2 (wherever they are). Replay: the enchantments land on the board, hand and deck minions.
			// An empty minion set shares no type, so a deck without minions does not trigger it.
			cards["TLC_110"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> deckMinions = c.DeckZone.Where(IsMinion).ToList();
					if (deckMinions.Count == 0 ||
						!Enum.GetValues(typeof(Race)).Cast<Race>().Where(r => r != Race.INVALID && r != Race.ALL)
							.Any(r => deckMinions.All(p => p.Card.IsRace(r))))
						return;
					foreach (IPlayable p in c.BoardZone.Cast<IPlayable>().Concat(c.HandZone).Concat(c.DeckZone)
						.Where(p => IsMinion(p) && p != s).ToList())
						M74.Enchant(g, s, p, "TLC_110e");
				})
			});
			cards["TLC_110e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [GDB_144] Lumia - Lifesteal. After a hero takes damage, they become Immune for the rest of the turn.
			cards["GDB_144"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Hero hero && s is Minion lumia && lumia.Zone?.Type == Zone.PLAY)
							M74.Enchant(g, s, hero, "GDB_144e");
					})
				}
			});
			cards["GDB_144e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true }
			});

			// [BAR_321] Paralytic Poison - Give your weapon +1 Attack and "Your hero is Immune while attacking."
			cards["BAR_321"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Weapon != null)
						M74.Enchant(g, s, c.Hero.Weapon, "BAR_321e");
				})
			});
			cards["BAR_321e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.SET, 1))
			});

			// [TIME_615] Forgotten Millennium - Fill your hand with random Undead. They cost Health instead of Mana this turn.
			cards["TIME_615"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					while (!c.HandZone.IsFull)
					{
						Card undead = M63.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.UNDEAD));
						IPlayable added = undead == null ? null : M64.AddCopy(c, s, undead);
						if (added == null)
							break;
						M74.Enchant(g, s, added, "TIME_615e");
					}
				})
			});
			cards["TIME_615e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)) { IsOneTurnEffect = true }
			});

			// [TTN_302] Titanforged Traps - Discover and cast a Secret. Forge: Do it twice.
			cards["TTN_302"] = new CardDef(new Power { PowerTask = DiscoverAndCastSecrets(1) });
			cards["TTN_302t"] = new CardDef(new Power { PowerTask = DiscoverAndCastSecrets(2) });

			// [BAR_536] Living Seed (Rank 1) - Draw a Beast. Reduce its Cost by (1). (Upgrades when you have 5 Mana.)
			// [BAR_536t] Rank 2 reduces by (2) (upgrades at 10 Mana), [BAR_536t2] Rank 3 by (3).
			string[] seed = { "BAR_536", "BAR_536t", "BAR_536t2" };
			for (int rank = 0; rank < seed.Length; rank++)
			{
				int own = rank;
				cards[seed[rank]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
					{
						int amount = VolumeCardsGen.RankOf(c, own) + 1;
						IPlayable drawn = M74.DrawWhere(g, c, p => M74.IsMinionOf(p, Race.BEAST));
						if (drawn?.Zone is HandZone)
							M85.ReduceCost(g, s, drawn, amount);
					}),
					Trigger = own < 2 ? VolumeCardsGen.RankUp(seed) : null
				});
			}

			// [DMF_188] Y'Shaarj, the Defiler - Battlecry: Add a copy of each Corrupted card you've played this game to your hand.
			// They cost (0) this turn.
			cards["DMF_188"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (PlayHistoryEntry e in c.PlayHistory.ToList())
					{
						if (!MultiKeywordCardsGen.CorruptedForms.ContainsKey(e.SourceCard.Id) || c.HandZone.IsFull)
							continue;
						IPlayable copy = M64.AddCopy(c, s, e.SourceCard);
						if (copy != null && copy.Cost > 0)
							M74.Enchant(g, s, copy, "DMF_188e", copy.Cost);
					}
				})
			});
			cards["DMF_188e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true, IsOneTurnEffect = true }
			});

			// [TLC_252] Dissolving Ooze - Battlecry: Destroy a friendly minion. Spit out the Bones of its Attack and Health into your hand.
			cards["TLC_252"] = new CardDef(FriendlyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion victim) || victim == s || victim.Zone?.Type != Zone.PLAY)
						return;
					int atk = victim.AttackDamage, hp = victim.Health;
					victim.Destroy();
					IPlayable bones = M64.AddCopy(c, s, Cards.FromId("TLC_829t"));
					if (bones != null)
					{
						bones[GameTag.TAG_SCRIPT_DATA_NUM_1] = atk;
						bones[GameTag.TAG_SCRIPT_DATA_NUM_2] = hp;
					}
				})
			});
			cards["TLC_829t"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					int atk = s[GameTag.TAG_SCRIPT_DATA_NUM_1], hp = s[GameTag.TAG_SCRIPT_DATA_NUM_2];
					if (atk > 0)
						M74.Enchant(g, s, target, "TLC_829te", atk);
					if (hp > 0)
						M74.Enchant(g, s, target, "BOT_413e", hp);
				})
			});
			cards["TLC_829te"] = new CardDef(new Power { Enchant = SabberStoneCore.Enchants.Enchants.AddAttackScriptTag });
		}
	}
}
