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
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Questlines (The Demon Seed, Command the Elements, Final Showdown,
	/// Find the Imposter, Rise to the Occasion, Seek Guidance, Raid the Docks), their stages, rewards and tokens.
	/// SW_322 and SW_428 are deferred. Progress may pass the total (replays: 11 → 13).
	/// </summary>
	internal static class QuestlineCardsGen
	{
		/// <summary>A stage: <paramref name="amount"/> gets the stage and the trigger target, returns the progress.</summary>
		private static CardDef Stage(TriggerType type, Func<Game, Controller, Spell, IPlayable, int> amount,
			string next, ISimpleTask reward, TriggerSource source = TriggerSource.FRIENDLY) =>
			new CardDef(new Power
			{
				Trigger = new Trigger(type)
				{
					TriggerSource = source,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Spell quest)
							M.QuestlineProgress(g, c, quest, amount(g, c, quest, t), next, reward);
					})
				}
			});

		private static CardDef PlayStage(Func<Game, Controller, Spell, IPlayable, int> amount, string next,
			ISimpleTask reward) => Stage(TriggerType.AFTER_PLAY_CARD, amount, next, reward);

		private static ISimpleTask AddToHand(string id) => new CustomTask((g, c, s, t, st) =>
			M.AddCopy(c, s, Cards.FromId(id)));

		private static ISimpleTask PlayerEnchantment(GameTag flag, string enchantment) => new CustomTask((g, c, s, t, st) =>
		{
			c[flag] = 1;
			Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, c);
		});

		private static readonly string[] SpyGizmos = { "SW_052t4", "SW_052t5", "SW_052t6", "SW_052t7", "SW_052t8_t" };

		// ---------------- progress rules ----------------

		/// <summary>The Demon Seed: damage your hero takes on your turns.</summary>
		private static int DamageOnYourTurn(Game g, Controller c, Spell q, IPlayable t) =>
			t == c.Hero && g.CurrentPlayer == c ? g.CurrentEventData?.EventNumber ?? 0 : 0;

		private static int Overload(Game g, Controller c, Spell q, IPlayable t) =>
			t != null && t.Card[GameTag.OVERLOAD] > 0 ? 1 : 0;

		/// <summary>Final Showdown: draws of one turn; the stage remembers the turn and marks the drawn cards.</summary>
		private static int DrawThisTurn(Game g, Controller c, Spell q, IPlayable t)
		{
			if (t == null)
				return 0;
			if (q[M.QuestData] != g.Turn)
			{
				q.QuestProgress = 0;
				q[M.QuestData] = g.Turn;
			}
			t[M.DrawnForQuest] = q.Id;
			return 1;
		}

		private static int Si7(Game g, Controller c, Spell q, IPlayable t) =>
			t != null && t.Card.Name.Contains("SI:7") ? 1 : 0;

		private static int Pirate(Game g, Controller c, Spell q, IPlayable t) =>
			t is Minion m && m.Card.IsRace(Race.PIRATE) ? 1 : 0;

		/// <summary>Rise to the Occasion: different 1-Cost cards (two seen cards are kept on the stage).</summary>
		private static int DifferentOneCost(Game g, Controller c, Spell q, IPlayable t)
		{
			if (!(t is Playable p) || p.PlayedManaCost != 1)
				return 0;
			int asset = t.Card.AssetId;
			if (q[M.QuestData] == asset || q[M.QuestData2] == asset)
				return 0;
			if (q[M.QuestData] == 0)
				q[M.QuestData] = asset;
			else
				q[M.QuestData2] = asset;
			return 1;
		}

		/// <summary>Seek Guidance: one card of each listed cost (a bit per cost on the stage).</summary>
		private static Func<Game, Controller, Spell, IPlayable, int> EachCost(params int[] costs) => (g, c, q, t) =>
		{
			if (!(t is Playable p))
				return 0;
			int i = Array.IndexOf(costs, p.PlayedManaCost);
			if (i < 0 || (q[M.QuestData] & (1 << i)) != 0)
				return 0;
			q[M.QuestData] |= 1 << i;
			return 1;
		};

		// ---------------- rewards ----------------

		private static ISimpleTask FinalShowdownReward => new CustomTask((g, c, s, t, st) =>
		{
			foreach (IPlayable p in c.HandZone.Where(p => p[M.DrawnForQuest] == s.Id).ToArray())
				Generic.AddEnchantmentBlock(g, Cards.FromId("SW_039te"), (IPlayable)s, p);
		});

		private static ISimpleTask RandomSpyGizmo => new CustomTask((g, c, s, t, st) =>
		{
			g.OnRandomHappened(true);
			M.AddCopy(c, s, Cards.FromId(SpyGizmos[g.Random.Next(SpyGizmos.Length)]));
		});

		private static ISimpleTask DamageRandomEnemyTwice(bool spellDmg) => ComplexTask.Create(
			ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2, spellDmg),
			ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2, spellDmg));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// ---------------- SW_091 The Demon Seed (Warlock) ----------------
			// Questline: Take 12 damage on your turns. Reward: Lifesteal. Deal $3 damage to the enemy hero.
			// The stages carry LIFESTEAL; the reward resolves from the finished stage.
			var seedReward = new DamageTask(3, EntityType.OP_HERO, true);
			cards["SW_091"] = Stage(TriggerType.TAKE_DAMAGE, DamageOnYourTurn, "SW_091t", seedReward, TriggerSource.ALL);
			cards["SW_091t"] = Stage(TriggerType.TAKE_DAMAGE, DamageOnYourTurn, "SW_091t3", seedReward, TriggerSource.ALL);
			cards["SW_091t3"] = Stage(TriggerType.TAKE_DAMAGE, DamageOnYourTurn, null, AddToHand("SW_091t4"),
				TriggerSource.ALL);
			// [SW_091t4] Blightborn Tamsin - Battlecry: For the rest of the game, damage you take on your turn
			// damages your opponent instead (redirected in Character.TakeDamage).
			cards["SW_091t4"] = new CardDef(new Power { PowerTask = PlayerEnchantment(M.Blightborn, "SW_091t5") });
			cards["SW_091t5"] = new CardDef(new Power());

			// ---------------- SW_031 Command the Elements (Shaman) ----------------
			cards["SW_031"] = PlayStage(Overload, "SW_031t", new CustomTask((g, c, s, t, st) =>
			{
				// Reward: Unlock your Overloaded Mana Crystals.
				c.OverloadLocked = 0;
				c.OverloadOwed = 0;
			}));
			cards["SW_031t"] = PlayStage(Overload, "SW_031t2", new SummonTask("SW_031t8"));
			cards["SW_031t2"] = PlayStage(Overload, null, AddToHand("SW_031t7"));
			// [SW_031t7] Stormcaller Bru'kan - Battlecry: For the rest of the game, your spells cast twice (CastSpell).
			cards["SW_031t7"] = new CardDef(new Power { PowerTask = PlayerEnchantment(M.Stormcaller, "SW_031t7e") });
			cards["SW_031t7e"] = new CardDef(new Power());
			// [SW_031t8] Living Earth - Taunt (card tag).
			cards["SW_031t8"] = new CardDef();

			// ---------------- SW_039 Final Showdown (Demon Hunter) ----------------
			// Questline: Draw 4 (then 5, 5) cards in one turn. Reward: Reduce the Cost of the cards drawn by (1).
			cards["SW_039"] = Stage(TriggerType.DRAW, DrawThisTurn, "SW_039t", FinalShowdownReward);
			cards["SW_039t"] = Stage(TriggerType.DRAW, DrawThisTurn, "SW_039t3", FinalShowdownReward);
			cards["SW_039t3"] = Stage(TriggerType.DRAW, DrawThisTurn, null, AddToHand("SW_039t3_t"));
			cards["SW_039te"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			// [SW_039t3_t] Demonslayer Kurtrus - Battlecry: For the rest of the game, cards you draw cost (2) less.
			// Replays: the player gets SW_039t3_te.
			cards["SW_039t3_t"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("SW_039t3_te", EntityType.CONTROLLER)
			});
			cards["SW_039t3_te"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("SW_039t2e", EntityType.TARGET)
				}
			});
			cards["SW_039t2e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });

			// ---------------- SW_052 Find the Imposter (Rogue) ----------------
			// Questline: Play 2 SI:7 cards. Reward: Add a Spy Gizmo to your hand.
			cards["SW_052"] = PlayStage(Si7, "SW_052t", RandomSpyGizmo);
			cards["SW_052t"] = PlayStage(Si7, "SW_052t2", RandomSpyGizmo);
			cards["SW_052t2"] = PlayStage(Si7, null, AddToHand("SW_052t3"));
			// [SW_052t3] Spymaster Scabbs - Battlecry: Add one of each Spy Gizmo to your hand.
			cards["SW_052t3"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in SpyGizmos)
						M.AddCopy(c, s, Cards.FromId(id));
				})
			});

			// [SW_052t4] Fizzflash Distractor - Return an enemy minion to its owner's hand. They can't play it next turn.
			cards["SW_052t4"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					new ReturnHandTask(EntityType.TARGET).Process(g, c, s, m);
					if (m.Zone == m.Controller.HandZone)
						m[M.DistractedUntilTurn] = g.Turn + 1;
				})
			});

			// [SW_052t5] Spy-o-matic - Battlecry: Look at 3 cards in your opponent's deck. Pick one to put on top.
			cards["SW_052t5"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> deck = c.Opponent.DeckZone.ToList();
					if (deck.Count == 0)
						return;
					var looked = new List<IPlayable>();
					while (looked.Count < 3 && deck.Count > 0)
					{
						int i = g.Random.Next(deck.Count);
						looked.Add(deck[i]);
						deck.RemoveAt(i);
					}
					g.OnRandomHappened(true);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						looked.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 == null || !g2.IdEntityDic.TryGetValue(t2[GameTag.LINKED_ENTITY], out IPlayable original) ||
							    original.Zone != c2.Opponent.DeckZone)
								return;
							c2.Opponent.DeckZone.Remove(original);
							c2.Opponent.DeckZone.Add(original);
						}));
					Choice choice = M.LastChoice(c);
					for (int i = 0; i < choice.Choices.Count; i++)
						g.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = looked[i].Id;
				})
			});

			// [SW_052t6] Noggen-Fog Generator - Give a minion +2 Attack and Stealth.
			cards["SW_052t6"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("SW_052t6e", EntityType.TARGET)
			});
			cards["SW_052t6e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.StealthEff) });

			// [SW_052t7] Hidden Gyroblade - Deathrattle: Throw this at a random enemy minion (its Attack as damage).
			cards["SW_052t7"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] enemies = c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToArray();
					if (enemies.Length == 0 || !(s is Weapon w))
						return;
					g.OnRandomHappened(true);
					Generic.DamageCharFunc.Invoke(w, enemies[g.Random.Next(enemies.Length)], w.AttackDamage, false);
				})
			});

			// [SW_052t8_t] Undercover Mole - Stealth. After this attacks, add a random card to your hand
			// (from your opponent's class).
			cards["SW_052t8_t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Card card = GoldwingMinionsCardsGen.RandomCard(g, p => p.Class == c.Opponent.HeroClass);
						if (card != null)
							M.AddCopy(c, s, card);
					})
				}
			});

			// ---------------- SW_313 Rise to the Occasion (Paladin) ----------------
			// Questline: Play 3 different 1-Cost cards.
			cards["SW_313"] = PlayStage(DifferentOneCost, "SW_313t", new WeaponTask("CS2_091"));
			cards["SW_313t"] = PlayStage(DifferentOneCost, "SW_313t2", SpecificTask.JusticarTrueheart);
			cards["SW_313t2"] = PlayStage(DifferentOneCost, null, AddToHand("SW_313t4"));
			// [SW_313t4] Lightborn Cariel - Battlecry: For the rest of the game, your Silver Hand Recruits have +2/+2.
			cards["SW_313t4"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("SW_313t4e", EntityType.CONTROLLER)
			});
			cards["SW_313t4e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.AttackHealth_N(2)) { Condition = SelfCondition.IsCardId("CS2_101t") }
			});

			// ---------------- SW_433 Seek Guidance (Priest) ----------------
			var discoverFromDeck = new CustomTask((g, c, s, t, st) => M.DiscoverFromDeck(g, c, s, p => true, null));
			cards["SW_433"] = PlayStage(EachCost(2, 3, 4), "SW_433t", discoverFromDeck);
			cards["SW_433t"] = PlayStage(EachCost(5, 6), "SW_433t2", discoverFromDeck);
			cards["SW_433t2"] = PlayStage(EachCost(7, 8), null, AddToHand("SW_433t3"));
			// [SW_433t3] Xyrella, the Sanctified - Taunt. Battlecry: Shuffle the Purified Shard into your deck.
			cards["SW_433t3"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, Cards.FromId("SW_433t3a"))))
			});
			// [SW_433t3a] Purified Shard - Destroy the enemy hero.
			cards["SW_433t3a"] = new CardDef(new Power { PowerTask = new DestroyTask(EntityType.OP_HERO) });

			// ---------------- SW_028 Raid the Docks (Warrior) ----------------
			cards["SW_028"] = PlayStage(Pirate, "SW_028t", ComplexTask.DrawFromDeck(1, SelfCondition.IsWeapon));
			cards["SW_028t"] = PlayStage(Pirate, "SW_028t2", DamageRandomEnemyTwice(true));
			cards["SW_028t2"] = PlayStage(Pirate, null, AddToHand("SW_028t5"));
			// [SW_028t5] Cap'n Rokara - Battlecry: Summon The Juggernaut!
			cards["SW_028t5"] = new CardDef(new Power { PowerTask = new SummonTask("SW_028t6") });
			// [SW_028t6] The Juggernaut - Start of Your Turn: Summon a Pirate, equip a Warrior weapon, and fire two
			// cannons that deal 2 damage!
			cards["SW_028t6"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = ComplexTask.Create(
						new CustomTask((g, c, s, t, st) =>
						{
							Card pirate = GoldwingMinionsCardsGen.RandomCard(g,
								p => p.Type == CardType.MINION && p.IsRace(Race.PIRATE));
							if (pirate != null && !c.BoardZone.IsFull)
								Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(c, pirate), -1, s);
							Card weapon = GoldwingMinionsCardsGen.RandomCard(g,
								p => p.Type == CardType.WEAPON && p.Class == CardClass.WARRIOR);
							if (weapon != null)
								new WeaponTask(weapon.Id).Process(g, c, s, null);
						}),
						DamageRandomEnemyTwice(false))
				}
			});
		}
	}
}
