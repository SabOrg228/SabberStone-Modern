// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// eleven Start of Game cards (Godfrey the Betrayer, Chainbreaker Hogger, Ysera Emerald Aspect,
	/// Darkbishop Benedictus, Mug'Zee, Chef Neth'rek, Souleater's Scythe, Hamuul Runetotem, Spore Empress Moldara,
	/// C'Thun the Shattered, Broxigar). The step itself is <c>Game.ResolveStartOfGame</c> (after the mulligans, deck and hand,
	/// ascending entity id); a card here only says what it does. State that has to survive <c>Game.Clone</c> lives in
	/// entity tags (engine-only numbers below), never in fields.
	/// </summary>
	internal static class StartOfGameCardsGen
	{
		/// <summary>On a card waiting in SETASIDE: the Scythe that consumed it.</summary>
		private const GameTag ConsumedBy = (GameTag)90110;
		/// <summary>On a card its own Start of Game set aside (Broxigar, C'Thun): it can reappear in the hand.</summary>
		private const GameTag Gone = (GameTag)90111;
		/// <summary>On the player: asset id of the minion the Replicating Spores summon, once one was summoned.</summary>
		private const GameTag SporeMinion = (GameTag)90112;
		/// <summary>On the player: pieces of C'Thun played so far.</summary>
		private const GameTag PiecesPlayed = (GameTag)90113;
		/// <summary>On a copy in SETASIDE: an overdrawn card Godfrey keeps for the player.</summary>
		private const GameTag Overdrawn = (GameTag)90114;

		private const int NatureSpell = 4, ShadowSpell = 6;

		private static Trigger StartOfGame(ISimpleTask task, SelfCondition condition = null) =>
			new Trigger(TriggerType.START_OF_GAME) { Condition = condition, SingleTask = task };

		/// <summary>A new card in the deck at a random position; null when the deck is full.</summary>
		private static IPlayable ToDeck(Controller c, IEntity source, Card card)
		{
			if (card == null || c.DeckZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			c.DeckZone.AddAtRandomPosition(entity);
			return entity;
		}

		/// <summary>The card leaves the deck or the hand for good, until <see cref="Reappear"/> brings it back.</summary>
		private static void SetAside(Controller c, IPlayable card)
		{
			card.Zone.Remove(card);
			card[Gone] = 1;
			c.SetasideZone.Add(card);
		}

		/// <summary>The set-aside card comes back to the hand (a fresh copy if it is not there any more).</summary>
		private static void Reappear(Controller c, IEntity source, string cardId)
		{
			IPlayable card = c.SetasideZone.FirstOrDefault(p => p[Gone] == 1 && p.Card.Id == cardId);
			if (card == null)
			{
				MinionPlayFixture.AddToHand(c, source, Cards.FromId(cardId));
				return;
			}
			c.SetasideZone.Remove(card);
			card[Gone] = 0;
			Generic.AddHandPhase.Invoke(c, card);
		}

		/// <summary>
		/// <paramref name="amount"/> single points of damage, each at a random enemy that is still alive (Eye of C'Thun,
		/// C'Thun the Shattered); the targets are chosen again for every point.
		/// </summary>
		private static void RandomSplit(Game g, Controller c, IPlayable source, int amount)
		{
			for (int i = 0; i < amount; i++)
			{
				ICharacter[] enemies = c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed && m.Health > 0)
					.Cast<ICharacter>().Append(c.Opponent.Hero).Where(e => e.Health > 0).ToArray();
				if (enemies.Length == 0)
					break;
				g.OnRandomHappened(true);
				Generic.DamageCharFunc.Invoke(source, enemies[g.Random.Next(enemies.Length)], 1, false);
			}
		}

		private static bool Spells(Controller c, System.Func<Card, bool> test) =>
			c.DeckZone.Where(p => p.Card.Type == CardType.SPELL).All(p => test(p.Card));

		// ------------------------------------------------------------------
		// Godfrey the Betrayer: the overdrawn card is kept aside (by Draw) and comes back when the hand has room.
		// ------------------------------------------------------------------

		/// <summary>
		/// Called by <c>Generic.Draw</c> for a card burned by a full hand: with Godfrey's enchantment a copy is kept aside.
		/// replay: the burned card goes to the graveyard, a copy waits in SETASIDE.
		/// </summary>
		internal static void KeepOverdrawn(Controller c, IPlayable burned)
		{
			if (c.AppliedEnchantments == null || !c.AppliedEnchantments.Any(e => e.Card.Id == "JAIL_509e"))
				return;
			IPlayable copy = Entity.FromCard(c, burned.Card);
			copy[Overdrawn] = 1;
			c.SetasideZone.Add(copy);
		}

		private static void ReturnOverdrawn(Controller c)
		{
			while (!c.HandZone.IsFull)
			{
				IPlayable kept = c.SetasideZone.FirstOrDefault(p => p[Overdrawn] == 1);
				if (kept == null)
					return;
				c.SetasideZone.Remove(kept);
				kept[Overdrawn] = 0;
				if (Generic.AddHandPhase.Invoke(c, kept))
					Effects.ReduceCost(1).ApplyTo(kept);
			}
		}

		// ------------------------------------------------------------------
		// Replicating Spore, Souleater's Scythe, C'Thun's pieces, Broxigar's Portals.
		// ------------------------------------------------------------------

		private static void CastSpore(Game g, Controller c, IEntity source)
		{
            Card minion = c[SporeMinion] > 0 ? g.ResolveCard(c[SporeMinion]) : null;
			if (minion == null)
			{
				minion = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 5);
				if (minion != null)
					c[SporeMinion] = minion.AssetId;
			}
			MinionPlayFixture.Summon(g, c, source, minion);
		}

		/// <summary>Up to three different minions of the deck, one copy of each.</summary>
		private static void Consume(Game g, Controller c, IPlayable scythe)
		{
			List<List<IPlayable>> kinds = c.DeckZone.Where(p => p.Card.Type == CardType.MINION)
				.GroupBy(p => p.Card.Id).Select(grp => grp.ToList()).ToList();
			for (int n = 0; n < 3 && kinds.Count > 0; n++)
			{
				g.OnRandomHappened(true);
				int k = g.Random.Next(kinds.Count);
				List<IPlayable> kind = kinds[k];
				kinds.RemoveAt(k);
				IPlayable minion = kind[g.Random.Next(kind.Count)];
				c.DeckZone.Remove(minion);
				minion[ConsumedBy] = scythe.Id;
				c.SetasideZone.Add(minion);
				ToDeck(c, scythe, Cards.FromId("RLK_214t"));
			}
		}

		private static ISimpleTask Piece(ISimpleTask effect) => ComplexTask.Create(effect,
			new CustomTask((g, c, s, t, st) =>
			{
				c[PiecesPlayed] = c[PiecesPlayed] + 1;
				if (c[PiecesPlayed] < 4)
					return;
				c[PiecesPlayed] = 0;
				Reappear(c, s, "DMF_254");
			}));

		private static bool IsPortal(string id) => id == "TIME_020t2" || id == "TIME_020t3" || id == "TIME_020t4" || id == "TIME_020t5";

		private static CardDef Portal(string demon) => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) => MinionPlayFixture.Summon(g, c.Opponent, s, Cards.FromId(demon)))
		});

		/// <summary>
		/// A Demon of Argus: when it dies its owner's opponent (Broxigar's player) draws a card and shuffles the next
		/// Portal into the deck; the last one brings Broxigar back instead.
		/// </summary>
		private static CardDef Demon(string nextPortal) => new CardDef(new Power
		{
			DeathrattleTask = new CustomTask((g, c, s, t, st) =>
			{
				Controller owner = c.Opponent;
				if (nextPortal == null)
				{
					Reappear(owner, s, "TIME_020");
					return;
				}
				Generic.Draw(owner);
				ToDeck(owner, s, Cards.FromId(nextPortal));
			})
		});

		// ------------------------------------------------------------------

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_509] Godfrey the Betrayer - Start of Game: Overdrawn cards return to your hand when you have space.
			// They cost (1) less.
			cards["JAIL_509"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new AddEnchantmentTask("JAIL_509e", EntityType.CONTROLLER))
			});
			// [JAIL_509e] Godfrey's Atlas - on the player; the hand gets room when a card is played (replay: the card came
			// back inside the Play block of the next card). The overdrawn copy is kept by KeepOverdrawn.
			cards["JAIL_509e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => ReturnOverdrawn(c))
				}
			});

			// [JAIL_384] Chainbreaker Hogger - Taunt. Start of Game: Duplicate all other Legendary cards in your deck.
			// Replays: only the deck; the copies are new entities in the deck, the deck is shuffled after.
			cards["JAIL_384"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable legend in c.DeckZone.Where(p => p != s && p.Card.Rarity == Rarity.LEGENDARY).ToArray())
						ToDeck(c, s, legend.Card);
				}))
			});

			// [EDR_000] Ysera, Emerald Aspect - Start of Game: Increase both players' maximum Mana by 5.
			// Battlecry: Gain 3 Mana Crystals. Replay: MAXRESOURCES 15 on both players.
			cards["EDR_000"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) =>
				{
					c[GameTag.MAXRESOURCES] = c[GameTag.MAXRESOURCES] + 5;
					c.Opponent[GameTag.MAXRESOURCES] = c.Opponent[GameTag.MAXRESOURCES] + 5;
				})),
				PowerTask = new ManaCrystalFullTask(3)
			});

			// [SW_448] Darkbishop Benedictus - Start of Game: If the spells in your deck are all Shadow, enter Shadowform.
			// Replay: the hero power becomes EX1_625t (the same steps as the card Shadowform, EX1_625).
			// Assumption: a deck without spells counts as "all Shadow".
			cards["SW_448"] = new CardDef(new Power
			{
				Trigger = StartOfGame(ComplexTask.Create(
						new ConditionTask(EntityType.SOURCE, SelfCondition.IsHeroPowerCard("EX1_625t")),
						ComplexTask.True(new ReplaceHeroPower(Cards.FromId("EX1_625t2"))),
						new FlagTask(false, new ConditionTask(EntityType.SOURCE, SelfCondition.IsHeroPowerCard("ICC_830p"))),
						ComplexTask.True(new ReplaceHeroPower(Cards.FromId("EX1_625t2"))),
						ComplexTask.False(new ReplaceHeroPower(Cards.FromId("EX1_625t")))),
					new SelfCondition(p => Spells(p.Controller, c => c[GameTag.SPELL_SCHOOL] == ShadowSpell)))
			});

			// [JAIL_800] Mug'Zee - Start of Game: If your deck has no other minions, get Mug's Hero Power. If it has no
			// spells, get Zee's! Replay: the hero power is replaced by JAIL_800hp2. Assumption: a deck with neither gets
			// both, Zee's last.
			cards["JAIL_800"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) =>
				{
					if (!c.DeckZone.Any(p => p != s && p.Card.Type == CardType.MINION))
						new ReplaceHeroPower(Cards.FromId("JAIL_800hp1")).Process(g, c, c.Hero, null);
					if (!c.DeckZone.Any(p => p.Card.Type == CardType.SPELL))
						new ReplaceHeroPower(Cards.FromId("JAIL_800hp2")).Process(g, c, c.Hero, null);
				}))
			});
			// Both powers are Passive: a requirement no board can meet keeps them out of Options().
			var passive = new Dictionary<PlayReq, int> { { PlayReq.REQ_MINIMUM_TOTAL_MINIONS, 99 } };
			// [JAIL_800hp1] Mug's Magic - Passive. Your first minion each turn costs (2) less. (Unlocks on Turn 3.)
			// Assumption: "Turn 3" is the owner's third turn; unlocking gives the player Mean Mug (JAIL_800e).
			cards["JAIL_800hp1"] = new CardDef(passive, new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var power = (IPlayable)s;
						// the card's own SCRIPT_DATA_NUM_1 is the unlock turn (3); NUM_2 counts the owner's turns
						int turns = power[GameTag.TAG_SCRIPT_DATA_NUM_2] + 1;
						power[GameTag.TAG_SCRIPT_DATA_NUM_2] = turns;
						if (turns == power.Card[GameTag.TAG_SCRIPT_DATA_NUM_1])
							Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_800e"), power, c);
					})
				}
			});
			cards["JAIL_800hp1e"] = new CardDef(new Power());
			// [JAIL_800e] Mean Mug - Your first minion each turn costs (2) less this game.
			cards["JAIL_800e"] = new CardDef(new Power
			{
				Aura = new SwitchingAura(AuraType.HAND, SelfCondition.MinionsPlayedThisTurn(0),
					TriggerType.PLAY_MINION, Effects.ReduceCost(2))
				{
					Condition = SelfCondition.IsMinion
				}
			});
			// [JAIL_800hp2] Zee's Might - Passive. Every fifth minion you play triggers its Battlecry twice.
			// The marker enchantment is read by EmeraldDreamMechanics.BattlecryTwice before the Battlecry resolves.
			cards["JAIL_800hp2"] = new CardDef(passive, new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var power = (IPlayable)s;
						int played = power[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
						if (played >= 5)
						{
							played = 0;
							Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_800hp2e"), power, t);
						}
						power[GameTag.TAG_SCRIPT_DATA_NUM_1] = played;
					})
				}
			});
			cards["JAIL_800hp2e"] = new CardDef(new Power());

			// [JAIL_860] Chef Neth'rek - Start of Game: If your deck only has cards that cost (3) or less, set your Mana
			// to 10 after five turns! Replay: JAIL_860e on the player. Assumption: the crystals are set when the fifth
			// turn of the owner ends, so the sixth turn starts with ten.
			cards["JAIL_860"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new AddEnchantmentTask("JAIL_860e", EntityType.CONTROLLER),
					new SelfCondition(p => p.Controller.DeckZone.All(d => d.Card.Cost <= 3)))
			});
			cards["JAIL_860e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var soup = (Enchantment)s;
						soup[GameTag.TAG_SCRIPT_DATA_NUM_1] = soup[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
						if (soup[GameTag.TAG_SCRIPT_DATA_NUM_1] < 5)
							return;
						// Assumption: crystals already above ten (Ysera) are not lowered.
						if (c.BaseMana < 10)
							c.BaseMana = 10;
						soup.Remove();
					})
				}
			});

			// [RLK_214] Souleater's Scythe - Start of Game: Consume 3 different minions in your deck. Leave behind Souls
			// that Discover them. Replays: the consumed cards go to SETASIDE, new cards (DISPLAYED_CREATOR = the Scythe)
			// take their place in the deck. Assumption: every Soul offers all the consumed minions (a Soul does not keep
			// one for itself), the consumed minions are random.
			cards["RLK_214"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) => Consume(g, c, (IPlayable)s)))
			});
			// [RLK_214t] Bound Soul - Discover a minion consumed by Souleater's Scythe.
			cards["RLK_214t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int scythe = s[GameTag.DISPLAYED_CREATOR];
					if (scythe == 0)
						return;
					Card[] consumed = c.SetasideZone.Where(p => p[ConsumedBy] == scythe).Select(p => p.Card).Distinct().ToArray();
					if (consumed.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, consumed, null);
				})
			});

			// [EDR_845] Hamuul Runetotem - Start of Game: If each spell in your deck is Nature, Imbue your Hero Power.
			// Repeat this every 3 spells you cast. Assumption: a deck without spells counts as "each is Nature"; the
			// repetition (EDR_845e1) is only gained together with the first Imbue.
			cards["EDR_845"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) =>
					{
						M.Imbue(g, c);
						Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_845e1"), (IPlayable)s, c);
					}),
					new SelfCondition(p => Spells(p.Controller, c => c[GameTag.SPELL_SCHOOL] == NatureSpell)))
			});
			cards["EDR_845e1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var favor = (Enchantment)s;
						favor[GameTag.TAG_SCRIPT_DATA_NUM_1] = favor[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
						if (favor[GameTag.TAG_SCRIPT_DATA_NUM_1] < 3)
							return;
						favor[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
						M.Imbue(g, c);
					})
				}
			});

			// [GDB_234] Spore Empress Moldara - Start of Game: Shuffle 7 Replicating Spores into your deck.
			// Battlecry: Cast one. (No replay: by the card text.)
			cards["GDB_234"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 7; i++)
						ToDeck(c, s, Cards.FromId("GDB_234t"));
				})),
				PowerTask = new CustomTask((g, c, s, t, st) => CastSpore(g, c, s))
			});
			// [GDB_234t] Replicating Spore - Summon a random 5-Cost minion. Your future Replicating Spores summon it as well.
			cards["GDB_234t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CastSpore(g, c, s))
			});

			// [DMF_254] C'Thun, the Shattered - Start of Game: Break into pieces. Battlecry: Deal 30 damage randomly split
			// among all enemies. (No replay: by the card text; the four pieces are shuffled into the deck, the card is set aside.)
			cards["DMF_254"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) =>
				{
					SetAside(c, (IPlayable)s);
					foreach (string piece in new[] { "DMF_254t3", "DMF_254t4", "DMF_254t5", "DMF_254t7" })
						ToDeck(c, s, Cards.FromId(piece));
				})),
				PowerTask = new CustomTask((g, c, s, t, st) => RandomSplit(g, c, (IPlayable)s, 30))
			});
			// Piece of C'Thun (@/4): after the fourth piece C'Thun is back in the hand.
			// [DMF_254t3] Eye of C'Thun - Deal $7 damage randomly split among all enemies.
			cards["DMF_254t3"] = new CardDef(new Power
			{
				PowerTask = Piece(new CustomTask((g, c, s, t, st) =>
					RandomSplit(g, c, (IPlayable)s, 7 + c.CurrentSpellPower)))
			});
			// [DMF_254t4] Heart of C'Thun - Deal $3 damage to all minions.
			cards["DMF_254t4"] = new CardDef(new Power
			{
				PowerTask = Piece(new DamageTask(3, EntityType.ALLMINIONS, true))
			});
			// [DMF_254t5] Body of C'Thun - Summon a 6/6 C'Thun's Body with Taunt.
			cards["DMF_254t5"] = new CardDef(new Power
			{
				PowerTask = Piece(new CustomTask((g, c, s, t, st) => MinionPlayFixture.Summon(g, c, s, Cards.FromId("DMF_254t5t"))))
			});
			cards["DMF_254t5t"] = new CardDef(new Power());
			// [DMF_254t7] Maw of C'Thun - Destroy a minion.
			cards["DMF_254t7"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = Piece(new DestroyTask(EntityType.TARGET))
			});

			// [TIME_020] Broxigar - Fabled, Charge. Start of Game: Disappear. Kill all 4 Demons from Argus to reappear in
			// hand. Replay: SETASIDE, then the deck is shuffled. The Axe and the First Portal come with the deck (DeckRules).
			cards["TIME_020"] = new CardDef(new Power
			{
				Trigger = StartOfGame(new CustomTask((g, c, s, t, st) => SetAside(c, (IPlayable)s)))
			});
			// [TIME_020t1] Axe of Cenarius - Lifesteal. After your hero attacks and kills a minion, draw a Portal to Argus.
			// Assumption: the Portal is the topmost one in the deck; none in the deck - nothing is drawn.
			cards["TIME_020t1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventTarget is Minion m && m.ToBeDestroyed),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable portal = c.DeckZone.LastOrDefault(p => IsPortal(p.Card.Id));
						if (portal != null)
							Generic.Draw(c, portal);
					})
				}
			});
			// [TIME_020t2..t5] Portals to Argus - Summon a 1/1, 2/1, 3/1, 4/1 Demon for your opponent.
			cards["TIME_020t2"] = Portal("TIME_020t2t");
			cards["TIME_020t3"] = Portal("TIME_020t3t");
			cards["TIME_020t4"] = Portal("TIME_020t4t");
			cards["TIME_020t5"] = Portal("TIME_020t5t");
			// Fleeing Ur'zul, Incubus, Wrathguard, Terrorguard.
			cards["TIME_020t2t"] = Demon("TIME_020t3");
			cards["TIME_020t3t"] = Demon("TIME_020t4");
			cards["TIME_020t4t"] = Demon("TIME_020t5");
			cards["TIME_020t5t"] = Demon(null);
		}
	}
}
