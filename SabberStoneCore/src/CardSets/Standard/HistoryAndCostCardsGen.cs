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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// family A: counters, history and cost. Rules from the snapshot text and replays
	///
	/// </summary>
	internal static class HistoryAndCostCardsGen
	{
		/// <summary>Number of times a hero lost Health on <see cref="HeroDamagedTurn"/> (Devious Coyote); the turn is stored with it.</summary>
		private const GameTag HeroDamagedCount = (GameTag)101001;
		private const GameTag HeroDamagedTurn = (GameTag)101002;

		/// <summary>Character.TakeDamage: a hero lost Health (damage soaked up by Armor alone does not count, replay 5e829c).</summary>
		internal static void OnHeroDamaged(Hero hero, int healthLost)
		{
			if (healthLost <= 0)
				return;
			Controller c = hero.Controller;
			int turn = hero.Game.Turn;
			if (c[HeroDamagedTurn] != turn)
			{
				c[HeroDamagedTurn] = turn;
				c[HeroDamagedCount] = 0;
			}
			c[HeroDamagedCount]++;
		}

		private static int HeroDamagedTimes(Controller c) => c[HeroDamagedTurn] == c.Game.Turn ? c[HeroDamagedCount] : 0;

		/// <summary>The owner's previous turn is two game turns back; a minion counts when it was played from hand.</summary>
		private static bool PlayedMinionLastTurn(Game g, Controller c) =>
			c.PlayHistory.Any(e => e.Turn == g.Turn - 2 && e.SourceCard.Type == CardType.MINION);

		// ------------------------------------------------------------------
		// Fetid Devourer: the forms are indexed by the runes of the last card played, (Blood, Frost, Unholy).
		// ------------------------------------------------------------------

		private static readonly int[][] DevourerForms =
		{
			new[] { 1, 1, 1 }, new[] { 1, 0, 0 }, new[] { 2, 0, 0 }, new[] { 3, 0, 0 }, new[] { 0, 1, 0 }, new[] { 0, 2, 0 },
			new[] { 0, 3, 0 }, new[] { 0, 0, 1 }, new[] { 0, 0, 2 }, new[] { 0, 0, 3 }, new[] { 1, 1, 0 }, new[] { 1, 0, 1 },
			new[] { 2, 1, 0 }, new[] { 2, 0, 1 }, new[] { 1, 2, 0 }, new[] { 1, 0, 2 }, new[] { 0, 1, 1 }, new[] { 0, 2, 1 },
			new[] { 0, 1, 2 }
		};

		private static string DevourerFormOf(int blood, int frost, int unholy)
		{
			for (int i = 0; i < DevourerForms.Length; i++)
			{
				int[] f = DevourerForms[i];
				if (f[0] == blood && f[1] == frost && f[2] == unholy)
					return "BE_781t" + (i + 1);
			}
			return null;
		}

		/// <summary>In hand: after the owner plays a card with runes the Devourer becomes the form of those runes (every time).</summary>
		private static Trigger DevourerTrigger => new Trigger(TriggerType.AFTER_PLAY_CARD)
		{
			TriggerSource = TriggerSource.FRIENDLY,
			TriggerActivation = TriggerActivation.HAND,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				if (!(s is IPlayable devourer) || devourer.Zone != c.HandZone || t == null)
					return;
				Card played = t.Card;
				string form = DevourerFormOf(played[GameTag.COST_BLOOD], played[GameTag.COST_FROST], played[GameTag.COST_UNHOLY]);
				if (form != null && (played[GameTag.COST_BLOOD] | played[GameTag.COST_FROST] | played[GameTag.COST_UNHOLY]) != 0)
					Generic.ChangeEntityBlock(c, devourer, Cards.FromId(form), false);
			})
		};

		/// <summary>The Battlecry of a form: destroy, draw (cost (3) less), summon, in text order. Replay BE_781t4/t17.</summary>
		private static ISimpleTask DevourerBattlecry(int destroy, int draw, int summon) => new CustomTask((g, c, s, t, st) =>
		{
			for (int i = 0; i < destroy; i++)
			{
				Minion victim = i == 0 && t is Minion chosen && chosen.Controller != c && M85.Alive(chosen) ? chosen
					: M74.RandomOf(g, M85.EnemyMinions(c));
				if (victim == null)
					break;
				victim.Destroy();
				g.DeathProcessingAndAuraUpdate();
			}
			for (int i = 0; i < draw; i++)
			{
				IPlayable drawn = Generic.Draw(c);
				if (drawn != null && drawn.Zone == c.HandZone)
					M74.Enchant(g, s, drawn, "GBL_004e");
			}
			if (summon > 0)
				for (int i = 0; i < 2; i++)
					M85.Summon(g, c, s, M85.RandomMinionOfCost(g, 3 * summon));
		});

		// ------------------------------------------------------------------
		// Cards
		// ------------------------------------------------------------------

		/// <summary>Card tag of the Paladin Aura spells (enumID 3429 in CardDefs.xml).</summary>
		private const GameTag AuraSpell = (GameTag)3429;

		private static void Armor(Game g, Controller c, IEntity s, int amount) =>
			new ArmorTask(amount).Process(g, c, s, null, null);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [MEND_043] Heartroot Stones - Draw a card and gain 3 Armor. If you didn't play a minion last turn, do it again.
			cards["MEND_043"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int times = PlayedMinionLastTurn(g, c) ? 1 : 2;
					for (int i = 0; i < times; i++)
					{
						Generic.Draw(c);
						Armor(g, c, s, 3);
					}
				})
			});

			// [DMF_519] Prize Plunderer - Combo: Deal 1 damage to a minion for each other card you've played this turn.
			// Replays: one damage instance on the chosen minion (the Coin counts as a card).
			cards["DMF_519"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_FOR_COMBO, 0 } },
				new Power
				{
					ComboTask = new CustomTask((g, c, s, t, st) =>
					{
						int amount = c.NumCardsPlayedThisTurn - 1;
						if (t != null && amount > 0)
							new DamageTask(amount, EntityType.TARGET).Process(g, c, s, t, null);
					})
				});

			// [TLC_106] Endbringer Umbra - Battlecry: Trigger the Deathrattles of 5 friendly minions that died this game.
			// Replays: five different dead minions, picked at random (not in the order of death).
			cards["TLC_106"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> dead = c.GraveyardZone.OfType<Minion>().Where(m => !(m is Location) && m.HasDeathrattle).ToList();
					for (int i = 0; i < 5 && dead.Count > 0; i++)
					{
						Minion pick = M74.RandomOf(g, dead);
						dead.Remove(pick);
						new ActivateDeathrattleTask(EntityType.TARGET).Process(g, c, s, pick, st);
					}
				})
			});

			// [TIME_019] Manifested Timeways - Battlecry: If you control an Aura, deal 3 damage to all enemies.
			// An Aura is a spell with the Aura marker (tag 3429: Acceleration, Chronological, Resistance Aura...) that is still
			// active. Replays (40 blocks): all 38 damaging ones had an Aura in the secret zone, the 2 without damage had none;
			// the engine keeps an active Aura as an enchantment of the controller created by that spell .
			cards["TIME_019"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.AppliedEnchantments != null && c.AppliedEnchantments.Any(e => e.Creator.Card[AuraSpell] > 0))
						new DamageTask(3, EntityType.ENEMIES).Process(g, c, s, null, null);
				})
			});

			// [RLK_567] Shadow of Demise - Each time you cast a spell, transform this into a copy of it.
			// The same card as CORE_RLK_567 replays show it transforming again with every spell cast.
			cards["RLK_567"] = cards["CORE_RLK_567"];

			// [BE_781] Fetid Devourer and its 19 forms (Blood = destroy, Frost = draw, Unholy = summon).
			cards["BE_781"] = new CardDef(new Power { Trigger = DevourerTrigger });
			cards["BE_781e"] = new CardDef();
			for (int i = 0; i < DevourerForms.Length; i++)
			{
				int[] f = DevourerForms[i];
				var power = new Power { Trigger = DevourerTrigger, PowerTask = DevourerBattlecry(f[0], f[1], f[2]) };
				cards["BE_781t" + (i + 1)] = f[0] > 0
					? new CardDef(ShroomscavateCardsGen.EnemyMinionIfAvailable, power)
					: new CardDef(power);
			}

			// [DED_512] Amulet of Undying - Tradeable. Resurrect N friendly Deathrattle minions; each Trade adds one
			// (TAG_SCRIPT_DATA_NUM_1: 1 on the card, 2 and 3 after trades, replays).
			cards["DED_512"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int n = Math.Max(1, s[GameTag.TAG_SCRIPT_DATA_NUM_1]);
					List<Minion> dead = c.GraveyardZone.OfType<Minion>().Where(m => !(m is Location) && m.Card.Deathrattle).ToList();
					for (int i = 0; i < n && dead.Count > 0; i++)
					{
						Minion pick = M74.RandomOf(g, dead);
						dead.Remove(pick);
						M85.Summon(g, c, s, pick.Card);
					}
				}),
				Trigger = new Trigger(TriggerType.TRADE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						s[GameTag.TAG_SCRIPT_DATA_NUM_1] = Math.Max(1, s[GameTag.TAG_SCRIPT_DATA_NUM_1]) + 1)
				}
			});

			// [TIME_047] Devious Coyote - Stealth. Costs (1) less for each time the enemy hero took damage this turn.
			cards["TIME_047"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => HeroDamagedTimes(p.Controller.Opponent))
			});

			// [VAC_414] Hot Coals - Deal 2 damage to all enemies. If your hero took damage this turn, deal 1 more.
			// Replays: the extra damage is a second pass over all enemies (own Spell Damage bonus each time).
			cards["VAC_414"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool hurt = c.Hero.LastDamagedOnTurn == g.Turn;
					new DamageTask(2, EntityType.ENEMIES, true).Process(g, c, s, null, null);
					if (hurt)
						new DamageTask(1, EntityType.ENEMIES, true).Process(g, c, s, null, null);
				})
			});

			// [END_033] Prescient Slitherdrake - Elusive. Costs (3) less if you're holding another Dragon.
			cards["END_033"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Any(h => h != p && h.Card.Type == CardType.MINION
					&& h.Card.IsRace(Race.DRAGON)) ? 3 : 0)
			});

			// [TTN_830] Flash of Lightning - Draw a card. Next turn, your Nature spells cost (1) less.
			// Replays: the enchantment on the player (TTN_830e) turns into TTN_830e2 at the start of the owner's next turn,
			// which lasts to the end of that turn.
			cards["TTN_830"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.Draw(c);
					new AddEnchantmentTask("TTN_830e", EntityType.CONTROLLER).Process(g, c, s, null, null);
				})
			});
			cards["TTN_830e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var marker = (Enchantment)s;
						Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_830e2"), marker.Creator ?? marker, c);
						marker.Remove();
					})
				}
			});
			cards["TTN_830e2"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = new SelfCondition(me => me is Spell && me.Card[GameTag.SPELL_SCHOOL] == 4),
					RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsMyTurn)
				}
			});

			// [SCH_713] Cult Neophyte - the same card as CORE_SCH_713 (DiscardFixture).
			cards["SCH_713"] = cards["CORE_SCH_713"];

			// [TLC_365] Storage Scuffle - Deal 3 damage to a minion. Costs (0) if you've Discovered this turn.
			// (GameTag)90023 is the turn of the last Discover pick (Choose.cs ChoicePick).
			cards["TLC_365"] = new CardDef(
				new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
				new Power
				{
					PowerTask = new DamageTask(3, EntityType.TARGET, true),
					Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET,
						new SelfCondition(me => me.Controller[(GameTag)90023] == me.Game.Turn))
				});
		}
	}
}
